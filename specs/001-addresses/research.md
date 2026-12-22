# Research: Addresses (API de Direcciones)

**Fecha**: 2026-12-10 | **Plan**: [plan.md](plan.md) | **Spec**: [spec.md](spec.md)

## Comprobaciones en la máquina de desarrollo

Solo se leyó la base (metadatos y conteos); no se modificó nada.

| Comprobación | Resultado |
| :--- | :--- |
| SDK | .NET 11.0.100 |
| Docker | 29.10.1 (contenedores Linux), Compose 5.8.1 |
| SQL Server | 2025 Express (17.0), autenticación mixta, TCP en el puerto 1433 |
| `Settlement.Code` | Admite nulos: el alta de colonias nuevas es viable |
| Intercalación de la base y las columnas | `SQL_Latin1_General_CP1_CI_AS` (ignora mayúsculas, distingue acentos) |
| Registros | 250 países, 32 estados, 2,479 municipios, 996 localidades, 24 tipos, 4,711 colonias, 5 calles, 6 direcciones |
| Identificadores de estado repetidos | 0 |
| Jerarquías incompletas | 0; el caso de FR-021 solo se puede comprobar con datos de prueba |
| Colonias con mismo nombre, localidad y código postal | 12 grupos repetidos (ver R5) |
| Índices | Solo las llaves primarias; `City` no tiene ninguno |

## R1. Versiones de los paquetes

**Decision**: última versión estable de cada paquete, fijada en un solo lugar (`Directory.Packages.props`).

| Paquete | Versión | Proyecto |
| :--- | :--- | :--- |
| Microsoft.EntityFrameworkCore.SqlServer | 11.0.1 | Commons, Addresses.Infrastructure |
| FluentValidation y FluentValidation.DependencyInjectionExtensions | 12.2.0 | Commons |
| Microsoft.AspNetCore.OpenApi | 11.0.1 | Commons |
| OpenTelemetry.Extensions.Hosting, OpenTelemetry.Exporter.OpenTelemetryProtocol, OpenTelemetry.Instrumentation.AspNetCore, .Http y .SqlClient | 1.21.0 | Commons |
| Yarp.ReverseProxy | 2.3.0 | Gateway |
| Swashbuckle.AspNetCore.SwaggerUI | 11.0.1 | Gateway |
| Scalar.AspNetCore | 3.5.0 | Gateway |
| NUnit / NUnit3TestAdapter / Microsoft.NET.Test.Sdk | 5.0.0 / 6.4.0 / 18.13.0 | Pruebas |
| Microsoft.AspNetCore.Mvc.Testing | 11.0.1 | Pruebas |

Imágenes: `mcr.microsoft.com/dotnet/sdk:11.0` (solo para compilar), `mcr.microsoft.com/dotnet/aspnet:11.0`, `mcr.microsoft.com/mssql/server:2025-latest` (solo pruebas) y `otel/opentelemetry-collector:0.166.0`.

**Rationale**: corresponden a .NET 11 y evitan versiones distintas entre proyectos.

**Alternatives considered**: fijar la versión en cada proyecto; se descarta porque se desalinean.

## R2. Rutas

**Decision**: todas las rutas del servicio empiezan con `/api/v1/addresses` y el Gateway las reenvía sin transformarlas. El identificador del nivel padre va como parámetro de consulta, por ejemplo `/api/v1/addresses/states?country_id=1`.

**Versiones**: el grupo de rutas del servicio se define una sola vez (`MapGroup("/api/v1/addresses")`) y todos los endpoints cuelgan de él. Una versión futura agrega otro grupo (`/api/v2/addresses`) y su ruta en el Gateway, sin afectar a la actual. No se usa una biblioteca de versionado, porque hoy solo existe una versión.

**Rationale**: la base `api/v1/[nombre del spec]/` es una regla del proyecto. Con rutas anidadas (`/countries/{id}/states`), omitir el identificador daría un 404 y no el error de validación que pide FR-007. Usar la misma ruta dentro y fuera del Gateway hace que la documentación sea válida sin reescribirla.

**Alternatives considered**: rutas anidadas (no cumplen FR-007); prefijo que el Gateway quita (obliga a corregir las rutas de OpenAPI).

## R3. Paginación en `X-Pagination`

**Decision**: `PaginationDTO` (Commons) se lee del encabezado de la petición con enlace propio (`BindAsync`). Si el JSON es inválido o un valor no es numérico, lanza `ValidationException`; los límites los revisa un validador. La respuesta usa el mismo encabezado con `page`, `page_size`, `total_count` y `total_pages`, y el cuerpo es solo el arreglo.

**Rationale**: `[FromHeader]` convertiría un valor no numérico en "petición mal formada", y FR-003 pide un error de validación.

**Detalles**:

- El orden es por nombre y después por identificador. Sin ese desempate, los nombres repetidos podrían saltarse o duplicarse entre páginas (SC-003).
- Si la página pedida está fuera del total, se devuelve la lista vacía sin consultar los registros; así también se evita un desbordamiento con páginas muy grandes.
- En OpenAPI, el encabezado de la petición se documenta como texto con un ejemplo JSON, no como `content: application/json`. Con esta última forma Scalar 3.5.0 envía `page,1,page_size,10` en lugar del JSON, y el API lo rechaza.

## R4. Filtro por nombre sin acentos

**Decision**: aplicar la intercalación `Modern_Spanish_CI_AI` a la columna dentro de la consulta: `EF.Functions.Collate(x.Name, "Modern_Spanish_CI_AI").Contains(text)`.

**Rationale**: comprobado en la base: "juar" encuentra "Juárez" y "pena" no encuentra "Peña", como pide FR-006. No modifica las tablas.

**Alternatives considered**: `Latin1_General_CI_AI` (trata la "ñ" como "n"); columnas normalizadas (modifican la estructura); filtrar en memoria (carga tablas completas).

**Rendimiento**: la consulta recorre la tabla, pero la mayor tiene 4,711 registros. Cumple SC-006 sin índices nuevos.

## R5. Búsqueda de colonias y calles en el alta

**Decision**: comparar en SQL con la intercalación actual de las columnas y sin espacios en los extremos, mediante `CompareTo` (regla del proyecto para LINQ). Si hay varias coincidencias, se usa la de identificador menor también para la calle principal.

**Rationale**: `SQL_Latin1_General_CP1_CI_AS` ya ignora mayúsculas y distingue acentos, justo lo que pide FR-013. El desempate hace falta porque hay 12 grupos de colonias repetidas.

**Colonias y calles nuevas en la misma petición**: se conservan en memoria y se reutilizan. Esa comparación usa `string.Compare(a, b, StringComparison.OrdinalIgnoreCase) == 0`: es una excepción a la regla de `Ordinal`, porque FR-013 exige ignorar mayúsculas.

## R6. Dirección idéntica

**Decision**: SQL filtra por calle principal, A, B, código postal y números; la comparación final, que incluye las indicaciones, se hace en memoria con `string.Compare(..., StringComparison.Ordinal)`. Nulo y vacío se tratan igual.

**Rationale**: SQL ignora mayúsculas, así que "4b" coincidiría con "4B" y se devolvería una dirección distinta de la enviada, lo que incumple SC-005. FR-017 pide distinguir mayúsculas y acentos.

**Alternatives considered**: comparar todo en SQL con intercalación binaria; es menos legible y no aporta nada con tan pocos candidatos por calle.

## R7. Alta atómica

**Decision**: un solo método de `AddressRepository` abre una transacción, inserta las colonias que falten, después las calles y por último la dirección, y confirma. Si cualquier inserción falla, se revierte todo. No se usan triggers.

**Rationale**: decisión del responsable del proyecto. Todas las escrituras quedan en un lugar y la transacción que cumple FR-016 es visible en el código.

**Detalles**:

- No hay conflicto con los reintentos: EF Core no los tiene activos (R11).
- La cadena de conexión usa `MultipleActiveResultSets=True`, y con esa opción EF Core no crea puntos de guardado dentro de la transacción. No afecta, porque ante una falla siempre se revierte la transacción completa.

**Alternatives considered**: una única llamada a `SaveChangesAsync` con la transacción implícita de EF Core (equivalente, pero menos explícita); triggers (esconden lógica en la base y modifican las tablas).

## R8. Jerarquía incompleta

**Decision**: obtener la dirección y sus niveles en una sola consulta con uniones externas (`LeftJoin` de LINQ). La misma consulta obtiene los nombres de la calle principal, la colonia, el tipo de asentamiento y las calles A y B; si no existen el tipo o una calle A o B, su nombre queda nulo y no es un error. Si la dirección existe y falta algún nivel, se lanza `InconsistentDataException` (500).

**Rationale**: con las propiedades de navegación, EF Core usa uniones internas para las relaciones obligatorias; una dirección con un nivel faltante no aparecería y se respondería 404 en vez del error de FR-021. Las calles A y B son relaciones opcionales, así que su nombre se lee con la propiedad de navegación, que ya produce una unión externa.

**Alternatives considered**: que quien llama pida los nombres a los catálogos; obliga a varias peticiones y los catálogos no buscan por identificador.

## R9. Validación

**Decision**: `ValidationFilter<T>` ejecuta FluentValidation en el endpoint. Los identificadores padre se reciben como texto y se valida que sean un número dentro del rango de su tipo (`int` para el país, `long` para los demás). La existencia de la localidad y del tipo de asentamiento se comprueba con reglas asíncronas que usan consultas del Mediator.

**Rationale**:

- Con un parámetro numérico, ASP.NET Core rechaza "abc" como petición mal formada antes de validar, y FR-007 pide un error de validación. OpenAPI lo documenta como entero.
- Comprobar la existencia en el validador permite devolver todos los errores juntos (FR-009).
- El filtro se ejecuta fuera del Mediator. Si el validador consultara la base directamente, una caída daría 500 en vez de 503; al pasar por el Mediator, `QueryUnhandledExceptionHandler` la convierte en `ServiceUnavailableException` (FR-025).

**Cuerpo del alta**: un identificador no numérico impide leer el JSON, así que se responde 400 como petición mal formada, sin guardar nada. Lo mismo ocurre con un identificador no numérico en `GET /api/v1/addresses/{id}`.

**Peticiones mal formadas**: el Api activa `RouteHandlerOptions.ThrowOnBadRequest` en todos los entornos. Por defecto, ASP.NET Core solo lanza `BadHttpRequestException` en `Development`; en los contenedores respondería un 400 vacío, sin pasar por `GenericExceptionHandler` y sin mensaje traducible (FR-024).

## R10. Idiomas

**Decision**: archivos `.resx` en `es-MX` (por defecto) y `en-US`. El idioma se elige solo con `Accept-Language`; uno no soportado usa `es-MX`.

**Rationale**: FR-024 pide poder indicar el idioma, y sin un segundo idioma no se puede comprobar llamando al endpoint.

## R11. Reintentos y tiempo de espera

**Decision**: sin reintentos automáticos de EF Core. El tiempo de espera de conexión es el de SqlClient por defecto (15 segundos), porque la cadena definida en la spec no lo cambia.

**Rationale**: la spec pide responder "servicio no disponible", no reintentar. Si más adelante se necesita responder antes, basta con agregar `Connect Timeout` a la cadena, sin cambiar código.

## R12. Gateway

**Decision**: YARP con rutas en `appsettings.json`, solo HTTPS en el puerto 8443.

| Ruta del Gateway | Destino |
| :--- | :--- |
| `GET /api/v1/addresses/countries` | `http://addresses-api:8080/api/v1/addresses/countries` |
| `GET /api/v1/addresses/states` | `http://addresses-api:8080/api/v1/addresses/states` |
| `GET /api/v1/addresses/municipalities` | `http://addresses-api:8080/api/v1/addresses/municipalities` |
| `GET /api/v1/addresses/localities` | `http://addresses-api:8080/api/v1/addresses/localities` |
| `GET /api/v1/addresses/settlement-types` | `http://addresses-api:8080/api/v1/addresses/settlement-types` |
| `GET /api/v1/addresses/settlements` | `http://addresses-api:8080/api/v1/addresses/settlements` |
| `GET /api/v1/addresses/streets` | `http://addresses-api:8080/api/v1/addresses/streets` |
| `POST /api/v1/addresses` | `http://addresses-api:8080/api/v1/addresses` |
| `GET /api/v1/addresses/{id}` | `http://addresses-api:8080/api/v1/addresses/{id}` |
| `GET /api/v1/addresses/health` | `http://addresses-api:8080/api/v1/addresses/health` |
| `GET /openapi/addresses/v1.json` | `http://addresses-api:8080/openapi/v1.json` |
| `/swagger` y `/scalar` | Interfaz de documentación del propio Gateway |

**Rationale**: una ruta por endpoint, con su método, publica solo lo que está registrado, como pide `CLAUDE.md`; una spec nueva solo agrega sus rutas. El Api no publica puertos en Docker Compose, lo que cumple SC-008.

**Certificado**: se exporta el de desarrollo a `src/infrastructure/config/certs/certificado.pfx`, como pide `CLAUDE.md`; `.gitignore` ya lo excluye (`*.pfx`). Es una excepción a la regla general de `config/[nombre del contenedor]`. Su contraseña es el secret `KerstelPassword` del proyecto Gateway: 32 bytes aleatorios en base64, generados en cada equipo. Si se genera otra, hay que exportar de nuevo el certificado, porque el archivo anterior ya no se puede abrir con ella. Docker Compose monta `src/infrastructure/config/certs` en `/https`, en solo lectura, y define `Kestrel__Certificates__Default__Path=/https/certificado.pfx`.

**Contraseña en el contenedor**: Kestrel no lee la clave `KerstelPassword`. `New-EnvFile.ps1` la copia al `.env` y Docker Compose la entrega como `Kestrel__Certificates__Default__Password`, sin código adicional en el Gateway.

**OpenAPI**: el documento declara `/` como servidor, para que las pruebas desde la documentación pasen por el Gateway.

## R13. Docker Compose y secrets

**Decision**: proyecto `docker-compose.dcproj` en la raíz del repositorio, con los contenedores `otel-collector`, `addresses-api` y `gateway`. El script `New-EnvFile.ps1` genera el `.env` a partir de los secrets de usuario.

**Rationale**: el `.env` se genera desde el secret `ConnectionStrings:Addresses`, cambiando `127.0.0.1` o `localhost` por `host.docker.internal`; así no hace falta un secret aparte con la dirección vista desde el contenedor. Docker Compose no crea ningún contenedor de SQL Server. `.gitignore` ya excluye `*.env`. Los valores van entre comillas simples para que Compose no interprete el signo `$`.

**Compilación del `.dcproj`**: comprobada. `dotnet build NetErp.slnx` termina sin errores desde la línea de comandos con `docker-compose.dcproj` registrado en la solución.

## R14. Telemetría

**Decision**: trazas y métricas de ASP.NET Core, HttpClient y SqlClient, y registros, enviados por OTLP al Collector. El Collector solo los escribe en su consola (`debug`).

**Rationale**: todas las specs llevan telemetría en su Api (FR-028). La spec no pide una herramienta de visualización; agregar un destino es un cambio de configuración.

**Dirección del Collector**: en local se usa el valor por defecto de `ObservabilitySettings` (`http://localhost:4317`). En Docker Compose, `addresses-api` y `gateway` reciben `Observability__OtlpEndpoint=http://otel-collector:4317`, porque dentro de un contenedor `localhost` es el propio contenedor.

## R15. Pruebas

**Decision**: NUnit. Las reglas sin base de datos se prueban de forma unitaria. Los endpoints se prueban con `WebApplicationFactory` contra la base externa `erp-test` (secret `ConnectionStrings:AddressesTest`), con datos propios. El `[SetUpFixture]` crea el esquema y las tablas al empezar y los borra al terminar. Antes de tocar la base comprueba que su nombre termine en `-test`, que no sea la de `ConnectionStrings:Addresses` y que use la intercalación `SQL_Latin1_General_CP1_CI_AS` (decisión del responsable, 2026-12-11).

**Rationale**: los acentos, la intercalación, `LeftJoin` y la atomicidad dependen de SQL Server; un proveedor en memoria no los reproduce. Una base exclusiva permite crear jerarquías incompletas sin tocar la base real, como pide la spec.

**Commons**: no tiene proyecto ni pruebas propias, por decisión del responsable. Cada módulo lo comprueban las pruebas de los proyectos que lo usan:

| Módulo | Pruebas que lo comprueban |
| :--- | :--- |
| `Mediator` | Todas las de endpoints |
| `EndPoints`, paginación | `GetCountriesTests` (límites, errores y totales) y `CreateAddressValidationTests` |
| `ExceptionHandlers` | `GetCountriesTests` (400 y 503), `CreateAddressValidationTests` (400 y 503) y `GetAddressByIdTests` (400, 404 y 500) |
| `I18n`, `Resources` | `GetCountriesTests` y `LocalizationTests` |
| `AppServices`, `Observability` | `StartupTests`, `OpenApiContractTests` y `GatewayRoutesTests` |

**Falla a mitad del alta**: se provoca con una restricción `CHECK` en la tabla `Addresses` de la base de pruebas. No se usa un trigger porque EF Core no puede insertar en tablas con triggers sin configurarlo, y la prueba fallaría por ese motivo.

**Aislamiento de la base real**: `AddressesApiFactory` arranca el Api en el entorno `Testing` y entrega la cadena de `erp-test` con `UseSetting`. `WebApplicationFactory` usa `Development` por defecto, y en ese entorno se cargan los secrets de usuario, que apuntan a `erp`: un error de configuración haría que las pruebas escribieran en ella. `UseSetting` hace falta además porque el valor se lee mientras se registran los servicios, antes de que se aplique `ConfigureAppConfiguration`.

**Alternatives considered**: proveedor en memoria o SQLite (comportamiento distinto); la base `erp` (alteraría datos reales); SQL Server en un contenedor con Testcontainers (usado hasta el 2026-12-11; el responsable prefirió una base externa).

## R16. Registro de servicios en Commons

**Decision**:

- `RegistrationOfApplicationServices(assembly)` registra manejadores, validadores y los cuatro comportamientos del Mediator.
- `RegistrationOfInfrastructureServices<TContext>(configuration, assembly, specName)` valida `ConnectionStrings:<specName>` (aquí, `ConnectionStrings:Addresses`), registra el `DbContext` con SQL Server y las implementaciones de las interfaces de `Domain`.

**Rationale**: `CLAUDE.md` define ambos como compartidos. Validar ahí la cadena de conexión hace que todo servicio falle al arrancar si falta o está vacía (FR-026).

**Secrets**: `Addresses.Application` y `Addresses.Api` usan el mismo `UserSecretsId`: `neterp-addresses`. `CLAUDE.md` ubica la cadena en los secrets de Application, pero .NET solo carga automáticamente los del proyecto que arranca (Api).

## R17. Estructura de directorios

**Decision**: los proyectos de la spec van en `src/services/Addresses/` y los compartidos, en `src/infrastructure/`. La solución usa las mismas carpetas (`/src/services/Addresses/` y `/src/infrastructure/`).

**Rationale**: es la regla de `CLAUDE.md`. La ubicación no cambia los nombres de los proyectos, los espacios de nombres, las rutas del API ni los secrets.

**Qué depende de la ubicación**:

| Archivo | Valor |
| :--- | :--- |
| Referencia a `Commons` en `Addresses.Application` y `Addresses.Infrastructure` | `..\..\..\infrastructure\Commons\Commons.csproj` |
| `dockerfile` de `addresses-api` en `docker-compose.yml` | `src/services/Addresses/Addresses.Api/Dockerfile` |
| `dotnet publish` en el Dockerfile del Api | `src/services/Addresses/Addresses.Api/Addresses.Api.csproj` |

El contexto de compilación de Docker es la raíz del repositorio, porque el Api necesita `Commons`.

**Comprobación**: la implementación anterior (commit `5742542`), movida a esta estructura en una copia temporal, compiló y pasó sus 173 pruebas (159 de Addresses y 14 del Gateway).

**Alternatives considered**: `src/Addresses/`, la ubicación anterior; `CLAUDE.md` ya no la admite.
