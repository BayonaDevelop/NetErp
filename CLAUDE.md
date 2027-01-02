# NetErp

Conjunto de microservicios backend para administrar un negocio de ventas y facturación.

## Stack

- **Tecnologías activas**:
  - Net Core 11
  - Sql Server
  - EF Core
  - FluentValidation
  - OpenApi
  - Swagger UI
  - Scalar
  - OpenTelemetry
  - Serilog: registro de logs estructurados en los proyectos `Application`
  - Loki: almacena los logs de todos los servicios, en su propio contenedor
  - Tempo: almacena las trazas de todos los servicios, en su propio contenedor
  - Mimir: almacena las métricas de todos los servicios, en su propio contenedor
  - Grafana: interfaz única para consultar logs, trazas y métricas, en su propio contenedor
  - AspNet Core
  - Yarp
  - NUnit
  - Docker
  - Docker compose
  - Kerstel
  - JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer`): emisión y validación de tokens de acceso
  - `Microsoft.Extensions.Identity.Core`: solo `PasswordHasher<T>` para el hash de contraseñas
  - Azure Service Bus: administrador de mensajes; en local, su emulador en Docker Compose
  - WolverineFx y MassTransit 8.x (la 9 es comercial): envío y recepción de mensajes, intercambiables
  - Health Checks con EF Core (`Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore`)

- **Decisiones técnicas vigentes**:
  - Se implementará la arquitectura CQRS
  - Componentes genéricos, estos se definirán en el proyecto `Commons`
  - Cada Spec utilizará los siguientes proyectos:
    - **Domain:** Solo contiene la definición de las entidades y las interfaces para su manejo
    - **Application:** Tiene referencia al proyecto `Domain` y `Commons`, maneja la implementación de CQRS</br> mediante comandos y queries, se utilizará el Mediator definido en `Commons`
      - También hace referencia a `Saga`, igual que `Infrastructure`, si la spec dirige una saga o participa en ella
      - Sus clases se organizan por tipo de componente (ver las consideraciones para organizar el proyecto `Application`)
      - La cadena de conexión MUST ir en los secrets del proyecto, dentro de la sección `ConnectionStrings`,</br> en una propiedad con el nombre del spec (por ejemplo, `ConnectionStrings:Addresses`)
      - La propiedad se crea con un valor vacío; cada spec rellena el valor
      - En los mismos secrets MUST existir la propiedad `ConnectionStrings:[spec]Test` (por ejemplo, `ConnectionStrings:AddressesTest`),</br> con la cadena de la base de las pruebas automáticas, externa a Docker Compose (por ejemplo, `erp-test`)
      - `New-EnvFile.ps1` genera el `.env` de Docker Compose desde `ConnectionStrings:[spec]` y cambia `127.0.0.1` o `localhost` por `host.docker.internal`,</br> porque dentro de un contenedor `127.0.0.1` es el propio contenedor
    - **Infrastructure:** Tiene referencia al proyecto `Application` y `Commons`, aquí se hace la implementación de las interfaces definidas en `Domain`
    - **Api:** Tiene referencia al proyecto `Infrastructure`, aquí irán los endpoints del spec
    - **Test:** Aquí van todas las pruebas del spec
  - Seguridad (spec `002-identity`):
    - El servicio `Identity` emite los tokens de acceso como JWT firmados con HS256; la clave va en el secret `TokenSigningKey`
    - La vigencia del token de acceso se lee en minutos del parámetro `TokenTimeOut` (10 por defecto, de 1 a 1440)
    - Contraseñas con `PasswordHasher<T>`; tokens de renovación guardados solo como SHA-256
  - Mensajería (specs `003-company` y `004-saga`):
    - La mensajería, el outbox y los mecanismos generales de las sagas van en el proyecto `Saga` (`src/infrastructure/Saga`)
    - Los servicios se comunican entre sí con mensajes de Azure Service Bus; las operaciones que abarcan varios usan una saga orquestada, con reversión completa si algo falla
    - Los contratos de mensajes propios de un spec MUST ir en su proyecto `Application`, en el directorio `Contracts` (espacio de nombres `[spec].Application.Contracts`, por ejemplo `Addresses.Application.Contracts`)
      - `Saga.Contracts` solo contiene los contratos de uso general: los que no dependen del negocio de ningún spec (por ejemplo `ISagaMessage`, `ILocalizedMessage`, `MessageOutcome` y `MessageErrorDTO`)
      - Que otro servicio envíe o reciba un mensaje no lo convierte en uso general: ese servicio MUST tener su propia copia en su `Contracts`, sin hacer referencia al proyecto `Application` del otro
      - Todo mensaje MUST llevar `[MessageName("[spec]:[mensaje]")]` con el spec dueño (por ejemplo `Addresses:RegisterAddress`), igual en todas las copias; sin él, los servicios no se reconocen los mensajes
      - MassTransit también escribe en cada mensaje el nombre de `ISagaMessage` y de `ILocalizedMessage`; por eso lo llevan fijo, con `[MessageUrn]`, y MUST NOT cambiarse
      - El proyecto `Test` del spec que copia contratos MUST comprobar que cada copia coincide con su original; solo para eso y para simular a los participantes puede hacer referencia al `Application` del otro spec
    - Los mensajes usan el sobre de MassTransit y una cola por mensaje, para que Wolverine y MassTransit se entiendan
    - El secret `Messaging:Provider` (`Wolverine` o `MassTransit`) elige la librería de cada servicio; la conexión va en `AzureServiceBus:ConnectionString`
    - Las tablas de mensajería y de sagas son genéricas y van en el esquema `messaging` (`specs/003-company/sql/messaging.sql`)

No asumas lenguaje, framework, ni base de datos adicionales: se deciden en el `plan.md` de cada feature.
Al aprobar un plan, actualiza esta sección.

## Arrancar y probar en local

- Lo primero es crear una solución de Visual Studio 2026 con el nombre `NetErp`
- Crear los directorios `config`, `src`, `src/infrastructure` y `src/services`
- `src/infrastructure` contiene los proyectos compartidos: `Commons`, `Saga`, `Gateway` y `Gateway.Test`
- `Gateway` en sus secrets dene contener una propiedad llamada "KerstelPassword" con el valor generado aleatoriamente y almacenado en una cadena base64
- El proyecto `docker-compose` MUST ir en la raíz del repositorio, junto a la solución
- A continuación se creará el proyecto `Commons` dentro del directorio `src/infrastructure`
- Dentro del directorio `src/services`, se creará un directorio con el nombre del spec, donde irán los proyectos del spec
- Los proyectos MUST nombrarse siguiendo la estructura: `[spec].[proyecto]`

| Segmento | Descripción | Formato / Reglas | Ejemplo |
| :--- | :--- | :--- | :--- |
| **`[spec]`** | Nombre del spec, sin número | `PascalCase`, sin espacios ni caracteres especiales. | `Addresses`, `Business` |
| **`[proyecto]`** | Módulo dentro de ese spec. | Valores fijos, no cambian. | `Domain`, `Application`, `Infrastructure`, `Api`, `Test` |

- Todo proyecto `Api` MUST exponerse como contenedor de `Docker` sin `HTTPS`, con el puerto `8080`
- Todo proyecto `Api` MUST usar por defecto el entorno de desarrollo (`ASPNETCORE_ENVIRONMENT=Development`), en su `Properties/launchSettings.json` y en su `Dockerfile`
  - Para otro entorno MUST indicarse de forma explícita: `New-EnvFile.ps1 -Environment Production` (o `Staging`) en `Docker Compose`, o la variable `ASPNETCORE_ENVIRONMENT` al desplegar la imagen
- Una vez creados todos los proyectos del spec hacer lo siguiente:
  - Comprobar si existe el proyecto `Gateway` en el directorio `src/infrastructure`. Si no existe, crearlo junto con `Gateway.Test`
  - Utilizando `Yarp` registrar en el `Gateway` los endpoints del proyecto `Api`
  - Comprobar si existe el proyecto `docker-compose` en la raíz del repositorio
    - Cualquier configuración necesaria para un contenedor MUST estar en el directorio `config`/[nombre del contenedor]
      - Excepción: el certificado del `Gateway` va en `src/infrastructure/config/certs`
    - Si no existe crearlo
      - Registrar `Loki`, `Tempo` y `Mimir`
      - Registrar un `OpenTelemetry Collector` e indicarle que depende de `Loki`, `Tempo` y `Mimir`
      - Registrar `Grafana` e indicarle que depende de `Loki`, `Tempo` y `Mimir`
      - Registrar el `Api` del spec e indicarle que depende del `OpenTelemetry Collector`
    - Si ya existe
      - Registrar `Loki`, `Tempo`, `Mimir` y `Grafana` si faltan, con las mismas dependencias
      - Registrar el `Api` del spec e indicarle que depende del `OpenTelemetry Collector`
    - `Loki`, `Tempo`, `Mimir` y `Grafana` MUST tener cada uno su propio contenedor, con una versión fija de la imagen, su configuración en `config/loki`, `config/tempo`, `config/mimir` y `config/grafana`, y sus datos en un volumen propio
    - `Loki`, `Tempo` y `Mimir` MUST NOT publicar sus puertos fuera de la red de `Docker Compose`; se consultan solo desde `Grafana`
- Certificado Kerstel
  - Proyecto `Gateway`
    - mkdir -p src/infrastructure/config/certs
    - dotnet dev-certs https -ep ./src/infrastructure/config/certs/certificado.pfx -p "ContraseñaSegura" --trust
      - `ContraseñaSegura` debe ser reemplazado por el valor de "KerstelPassword" dentro de `secrets` del proyecto `Gateway`
    - Crear un certificado de Kerstel si no existe en el directorio `src/infrastructure/config/certs`
    - Verificar que se de confianza con el siguiente comando: dotnet dev-certs https --check --trust


## Convenciones

- Flujo Spec Kit: `/speckit-specify` → `/speckit-clarify` → `/speckit-plan` → `/speckit-tasks` → `/speckit-analyze` → `/speckit-implement`.
- Todos los proyectos MUST registrarse en la solución
- `OpenApi` solo generará el archivo json en cada proyecto `Api`
- `Gateway` Utilizara `Swagger UI` y `Scalar` para exponer los json generados en los proyectos `Api` ya que se manejara distribuido
- Todos los nombres de clases, métodos, variables y constantes MUST estar en inglés
- No se puede definir mas de una clase por archivo
- Las clases generadas MUST NOT incluir espacios de nombre que no utilicen
- Todas las clases generadas MUST tener un carácter de enter al final
- Al inicializar una colección Utilizar: Collection expressions
- Al unir cadenas de texto no utilizar concatenación, en su lugaar usar interpolación
- Hacer que todos los proyectos ignoren los códigos CRR0030 y CRR0035 de CodeRush
- Hacer que todos los proyectos `Test`, `Commons` y `Saga` ignoren el código CRR0038 de CodeRush
- En todos los proyectos de `Test` mitigar el código CRR0054 de CodeRush (método asíncrono llamado sin esperar su tarea) con `await` obligatorio:
  - Toda prueba o método auxiliar que llame a un método asíncrono MUST ser `async Task` (o `async Task<T>`) y esperar la llamada con `await`; varias tareas simultáneas se esperan con `await Task.WhenAll(...)`
  - MUST NOT descartarse la tarea (`_ = MetodoAsync()`), usarse `async void`, `.Result`, `.Wait()` ni `GetAwaiter().GetResult()`
  - MUST NOT desactivarse la regla en `.editorconfig`
- Consideraciones para las entidades de bases de datos:
  - Las clases MUST ser de tipo `partial`
  - Los nombres de las entidades MUST basarse en el nombre de las tablas, en inglés y en singular (por ejemplo, la tabla `Addresses` corresponde a la entidad `Address`)
  - MUST incluirse las propiedades de navegación en modo `virtual`
- Consideraciones para métodos asíncronos:
  - Todos MUST contener el sufijo `Async` en el nombre
  - Todo método que incluya `Task` en su tipo de retorno MUST quedar marcado como `async`
  - Toda operación `await` MUST establecer `ConfigureAwait` en `false`
- Consideraciones para pruebas:
  - Toda prueba que invoque métodos asíncronos MUST utilizar `CancellationToken.None` como valor para el parámetro `CancellationToken`
  - Las pruebas que usan base de datos MUST conectarse a la base externa de `ConnectionStrings:[spec]Test`; MUST NOT crear contenedores de `SQL Server`
    - La base la crea el responsable del proyecto, exclusiva para las pruebas automáticas y con la intercalación `SQL_Latin1_General_CP1_CI_AS`
    - El `[OneTimeSetUp]` del `[SetUpFixture]` borra las tablas que hayan quedado, crea el esquema y las tablas; el `[OneTimeTearDown]` las borra
    - Antes de tocar la base, las pruebas MUST fallar si su nombre no termina en `-test`, si es la misma base de `ConnectionStrings:[spec]` o si la intercalación es otra
    - La cadena se puede sustituir con la variable de entorno `ConnectionStrings__[spec]Test`
    - Antes de ejecutar las pruebas asegurarse de que la bd a la que apunta `ConnectionStrings__[spec]Test` tenga todas las conexiones cerradas
- Consideraciones para los endpoints:
  - MUST existir en la documentación de `OpenApi`
  - MUST utilizar como base la ruta `api/v1/[nombre del spec]/`, con el nombre del spec en minúsculas (por ejemplo, `api/v1/addresses/countries`)
  - La versión de los endpoints MUST indicarse en el segmento `/v` de la base de la ruta (`v1`, `v2`, ...)
  - MUST aceptar el encabezado `Accept-Language` para seleccionar el idioma; el valor por defecto es `es-MX`
  - Los nombres de las propiedades JSON de peticiones y respuestas MUST estar en inglés y en snake_case (por ejemplo `zip_code`, `internal_number`)
  - Si el endpoint maneja paginado, MUST documentar el encabezado `X-Pagination` en `OpenApi`
    - En `OpenApi`, el encabezado de la petición MUST documentarse como texto (`type: string`) con un ejemplo JSON (`{"page":1,"page_size":10}`), y su descripción MUST indicar los campos y sus límites
    - MUST NOT documentarse el encabezado de la petición con `content: application/json`: `Scalar` enviaría `page,1,page_size,10` en lugar del JSON y el `Api` lo rechazaría
- Consideraciones para la exportación a `Bruno`:
  - Cada spec MUST generar el archivo `specs/[directorio de la spec]/contracts/[nombre del spec].bruno.json`, con el nombre del spec en minúsculas (por ejemplo, `specs/001-addresses/contracts/addresses.bruno.json`)
  - MUST ser una colección en el formato JSON de `Bruno`, importable sin cambios, con el nombre `NetErp - [spec]`
  - MUST incluir todos los endpoints del spec registrados en el `Gateway`, también `health`, agrupados en carpetas; el documento `/openapi/<spec>/v1.json` no se incluye
  - Las peticiones MUST ir al `Gateway` mediante la variable `{{base_url}}` del entorno `Local` (`https://localhost:8443`), nunca directamente al `Api`
  - Cada petición MUST incluir su descripción, el encabezado `Accept-Language` y, si aplica, un cuerpo de ejemplo, `X-Pagination` y el token `Bearer` con `{{access_token}}`
  - MUST NOT contener contraseñas, tokens ni otros secretos: sus variables van vacías y con `"secret": true`
  - Al agregar, cambiar o quitar un endpoint MUST actualizarse el archivo en la misma spec; el `tasks.md` de cada spec MUST incluir la tarea de generarlo
  - Cada vez que se ejecute `/speckit-implement`, antes de darlo por terminado, MUST actualizarse los archivos de `Bruno` de todas las specs, no solo el de la spec en curso:
    - Comparar cada archivo con las rutas del `Gateway` y los endpoints de su `Api`: agregar los que falten, corregir los que hayan cambiado y quitar los que ya no existan
    - Si a una spec con `Api` le falta el archivo, crearlo; si un archivo ya está al día, no modificarlo
    - Conservar las variables, los ejemplos y los scripts que sigan siendo válidos
    - Indicar en el resumen final qué archivos cambiaron
- Consideraciones para la salud de la aplicación:
  - Todo proyecto `Api` MUST exponer el endpoint `GET api/v1/[nombre del spec]/health` (por ejemplo, `api/v1/addresses/health`), accesible desde el `Gateway` como los demás
  - MUST comprobar la aplicación (`self`) y la base de datos de `ConnectionStrings:[spec]` (`database`), usando los Health Checks de ASP.NET Core
  - Responde 200 si todo está bien y 503 si falla alguna comprobación, con JSON en snake_case: `{"status": "Healthy", "checks": [{"name": "self", "status": "Healthy"}, {"name": "database", "status": "Healthy"}]}`
  - La respuesta MUST NOT incluir cadenas de conexión, mensajes de excepciones ni otros datos internos
  - MUST existir en la documentación de `OpenApi`, con sus respuestas 200 y 503 y sus ejemplos
  - Las pruebas MUST comprobar la respuesta 200 con la base disponible y la 503 con la base inaccesible
- Consideraciones para los logs:
  - Todos los proyectos `Application` MUST registrar sus logs con `Serilog`; las clases escriben mediante `ILogger<T>`, sin usar directamente `Serilog.Log` ni `Console`
  - Los paquetes y la configuración de `Serilog` van solo en `Commons`; cada `Application` los obtiene por su referencia a `Commons` y ninguna spec define una configuración propia
  - Los logs son distribuidos: cada servicio los envía por OTLP al `OpenTelemetry Collector` y este los reenvía a `Loki`; los servicios MUST NOT conectarse directamente a `Loki` ni guardar logs en archivos
  - Cada log MUST enviarse una sola vez: `Serilog` sustituye a `WithLogging` de OpenTelemetry
  - Cada log MUST incluir el nombre del servicio (`service.name`) y, dentro de una petición o mensaje, su `TraceId` y `SpanId`, para seguir una operación entre varios servicios
  - Los mensajes MUST ser plantillas estructuradas en inglés (`"The saga {SagaId} failed"`); MUST NOT armarse con interpolación. Es la excepción a la regla de unir cadenas
  - Los niveles mínimos se configuran en la sección `Serilog:MinimumLevel` de cada `appsettings.json`; por defecto `Information`, y `Warning` para `Microsoft.AspNetCore` y `Microsoft.EntityFrameworkCore`. En desarrollo se registra todo (ver las consideraciones para la observabilidad)
  - Los logs MUST NOT contener contraseñas, tokens, cadenas de conexión ni otros secretos, ni el cuerpo completo de peticiones o mensajes
  - Si `Loki` o el `OpenTelemetry Collector` no responden, el servicio MUST seguir funcionando; los logs también se escriben en la consola del contenedor
- Consideraciones para la observabilidad:
  - Los servicios envían logs, trazas y métricas por OTLP solo al `OpenTelemetry Collector`, que los reparte: logs a `Loki`, trazas a `Tempo` y métricas a `Mimir`; los servicios MUST NOT conectarse directamente a ninguno de ellos
  - `Tempo` y `Mimir` MUST ejecutarse en modo monolítico (un solo proceso) y guardar sus datos en su volumen, igual que `Loki`
  - Los días que se conservan los logs, las trazas y las métricas MUST ir en el secret `TelemetryRetentionDays` del proyecto `Gateway` (30 por defecto, el mismo valor para los tres); MUST NOT ir fijos en `config` ni en el `docker-compose`
    - `New-EnvFile.ps1` los copia al `.env` en horas (`TELEMETRY_RETENTION`), y `Loki`, `Tempo` y `Mimir` los leen de esa variable
  - `Grafana` es la única interfaz para consultar la telemetría:
    - `Loki`, `Tempo` y `Mimir` MUST registrarse como fuentes de datos con archivos de aprovisionamiento en `config/grafana`, no a mano; `Mimir` se registra con el tipo `prometheus`, porque usa esa misma API
    - MUST poder pasarse de un log a su traza, y de una traza a sus logs, mediante el `TraceId`
    - Su puerto MUST publicarse solo en el equipo local (`127.0.0.1:3000`) y MUST NOT registrarse en el `Gateway`
    - MUST pedir inicio de sesión; la contraseña de administrador va en el secret `GrafanaPassword` del proyecto `Gateway`, y `New-EnvFile.ps1` la copia al `.env`
  - En desarrollo (`ASPNETCORE_ENVIRONMENT=Development`) MUST registrarse el 100% de los eventos de logs, trazas y métricas:
    - Logs: nivel mínimo `Verbose` para todas las categorías, sin excepciones por espacio de nombres, en el `appsettings.Development.json` de cada `Api` y del `Gateway`
    - Trazas: muestreo del 100% (`AlwaysOnSampler`), aunque la petición recibida indique que su traza no se muestrea
    - Métricas: todas las de la instrumentación registrada, sin vistas ni filtros que las descarten
    - El `OpenTelemetry Collector` MUST NOT muestrear, filtrar ni descartar eventos
    - Los contenedores de los `Api` y del `Gateway` MUST tener `ASPNETCORE_ENVIRONMENT` con el valor `${NETERP_ENVIRONMENT:-Development}` en el `docker-compose`
    - Los logs de consola de los contenedores MUST NOT limitarse en desarrollo; en los demás entornos MUST limitarse a 3 archivos de 10 MB por contenedor, en `docker-compose.limits.yml`, donde MUST registrarse todo contenedor nuevo
    - Las reglas sobre contraseñas, tokens y otros secretos también aplican en desarrollo; MUST NOT activarse `EnableSensitiveDataLogging` de EF Core
  - Las trazas y las métricas MUST NOT contener contraseñas, tokens, cadenas de conexión ni otros secretos
  - Si algún contenedor de observabilidad no responde, los servicios MUST seguir funcionando
- Consideraciones para seguridad
  - Se utilizará `Kerstel`
  - Las tablas necesarias para el spec `Identity` ya existen en la base de datos
- Consideraciones para la paginación:
  - Los datos de paginación MUST enviarse y recibirse en el encabezado `X-Pagination`, como JSON en snake_case:
    - Petición: `{"page": 1, "page_size": 10}`. Ambos son opcionales; por defecto, página 1 y 10 registros
    - Respuesta: `{"page": 1, "page_size": 10, "total_count": 57, "total_pages": 6}`
      - MUST incluir siempre los cuatro valores: la página, el tamaño de página, el total de registros que cumplen el filtro (`total_count`) y el total de páginas (`total_pages`)
      - `total_pages` es `total_count` entre `page_size`, redondeado hacia arriba; si no hay registros, ambos totales son 0
      - Las pruebas de cada endpoint paginado MUST comprobar `total_count` y `total_pages`
  - El encabezado se lee y se escribe mediante un `DTO` definido en `Commons`, el mismo para todos los proyectos `Api`
  - Un número de página menor que 1 o no numérico es un error de validación.
  - Un tamaño de página menor que 1, mayor que 100 o no numérico es un error de validación.
  - Si no hay datos que cumplan el filtro, se entrega una lista vacía con total 0, no un error.
  - Si la página pedida es mayor que las existentes, se entrega una lista vacía con el total real, no un error.
- Consideraciones para el proyecto `Commons`:
  - MUST NOT tener pruebas propias; se comprueba con las pruebas de los proyectos que hacen referencia a él
  - Tendrá los siguientes directorios:
    - **Mediator:** Mediador propio para CQRS que usan todos los proyectos `Application` de las specs:
      - Comandos y consultas (`ICommand<TResult>`, `IQuery<TResult>`) con sus manejadores (`ICommandHandler`, `IQueryHandler`);</br> `IMediator` (`SendAsync` para comandos, `QueryAsync` para consultas) y `IPipelineBehavior`, la interfaz de los comportamientos.
    - **I18n:** soporte multilenguaje que usan todas las specs:
      - `AddMultiLanguageSupport`: configura el soporte multilenguaje; lo llama `AppServices.RegistrationOfI18n`.
      - `ResxLocalizer`: obtiene los textos traducibles de los archivos `.resx`.
    - **Resources**: textos traducibles comunes:
      - Solo los `.resx` de mensajes comunes; los textos propios de cada spec van en su proyecto Application.
    - **ExceptionHandlers**: manejo de errores que usan todas las specs; ninguna spec define manejadores de errores propios:
      - `CommandUnhandledExceptionHandler`: comportamiento del Mediator que envuelve a los manejadores de comandos ante errores no controlados.
      - `CommandValidationExceptionHandler`: comportamiento del Mediator que envuelve a los manejadores de comandos ante errores de validación.
      - `QueryUnhandledExceptionHandler`: comportamiento del Mediator que envuelve a los manejadores de consultas ante errores no controlados.
      - `QueryValidationExceptionHandler`: comportamiento del Mediator que envuelve a los manejadores de consultas ante errores de validación.
      - Los dos comportamientos `…ValidationExceptionHandler` no validan: dejan pasar la `ValidationException`. La validación la hace `ValidationFilter<T>` en el endpoint
      - Los dos comportamientos `…UnhandledExceptionHandler` convierten una `DbException`, sola o envuelta por EF Core (p. ej. en una `InvalidOperationException` de fallo transitorio), en `ServiceUnavailableException`.
      - `ValidationExceptionHandler`: atiende la validación con FluentValidation (`ValidationException` → 400).
      - `GenericExceptionHandler`: traduce las excepciones genéricas y las peticiones mal formadas a `ProblemDetails` localizados (`NotFoundException` → 404, `UnauthorizedException` → 401, `TooManyRequestsException` → 429, `InconsistentDataException` → 500, `ServiceUnavailableException` → 503, `BadHttpRequestException` → 400, cualquier otra → 500).
      - Excepciones genéricas que usan todas las specs: `NotFoundException`, `UnauthorizedException`, `TooManyRequestsException`, `InconsistentDataException` y `ServiceUnavailableException`.
      - Los cuatro comportamientos del Mediator se usan en el proyecto Application de cada spec al crear sus commands y queries.
  - **EndPoints:** definición de endpoints que usan todas las specs; ninguna spec define su propio filtro de validación:
    - `IEndpoint`: interfaz que implementa cada endpoint de una spec.
    - Extensión de `IEndpointRouteBuilder`: registra todos los `IEndpoint`.
    - `ValidationFilter<T>`: filtro genérico que aplica FluentValidation antes de cada endpoint.
  - **AppServices:** registro de servicios que usan todas las specs:
    - `RegistrationOfApplicationServices`: registra los servicios del proyecto Application de la spec.
    - `RegistrationOfInfrastructureServices`: registra los servicios del proyecto Infrastructure de la spec.
    - `RegistrationOfI18n`: registra el soporte multilenguaje en el proyecto Api llamando a `I18n.AddMultiLanguageSupport`.
    - `RegistrationOfHealthChecks`: registra las comprobaciones de salud de la aplicación y de la base de datos, y el endpoint `health` de cada `Api`.
    - `RegistrationOfOpenApi`: registra OpenAPI de forma compartida. Solo genera el documento JSON de cada servicio, sin interfaz;</br> el Gateway lo publica en `/openapi/<spec>/v1.json` y lo muestra con Swagger UI y Scalar.
  - **Observability:** directorio con la telemetría de OpenTelemetry que usan todas las specs; cada `Api` y el `Gateway` la registran con `ObservabilityExtensions`:
    - `ObservabilitySettings`: clase sellada con la configuración; la constante `SectionName = "Observability"`, la propiedad `OtlpEndpoint` (por defecto `"http://localhost:4317"`) y la propiedad `ServiceVersion` (por defecto `"1.0.0"`).
    - `ObservabilityExtensions`: clase estática que registra OpenTelemetry y `Serilog` usando `ObservabilitySettings`; los logs van al mismo `OtlpEndpoint` que las trazas y las métricas.
- Consideraciones para el proyecto `Saga`:
  - Contiene toda la mensajería, el outbox y los mecanismos generales de las sagas; ninguna spec usa Wolverine ni MassTransit directamente
  - Hace referencia a `Commons`; `Commons`, `Gateway` y los proyectos `Domain` MUST NOT hacer referencia a `Saga` ni a las librerías de mensajería
  - Solo lo usan `Application` e `Infrastructure` de las specs que dirigen una saga o participan en ella
  - MUST NOT tener pruebas propias ni conocer el negocio de ninguna spec; se comprueba con las pruebas de los proyectos que hacen referencia a él
  - Como `Saga` también es el nombre de un directorio de `Application` e `Infrastructure`, MUST usarse con `using` al inicio del archivo, nunca escribiendo `Saga.X` dentro del código
  - Tendrá los siguientes directorios:
    - **Contracts:** solo los contratos de uso general; los propios de cada spec van en `[spec].Application/Contracts`
    - **Messaging:** envío y recepción de mensajes, con sus implementaciones en `MassTransit` y `Wolverine`:
      - `IMessageHandler<TMessage>`, `IMessageSender` (envío inmediato) e `IMessageOutbox` (envío junto con el `DbContext`)
      - `MessageResult<TValue>`: convierte el resultado de una operación, o su excepción, en la respuesta a un mensaje
    - **Orchestration:** lo que usa quien dirige una saga; la spec aporta los pasos, los datos y los plazos:
      - `SagaInstance` (estado guardado), `ISaga<TSaga>` y `SagaBase<TData>`, de las que parte cada saga
      - `SagaStore<TSaga, TContext>`: guarda en una transacción la saga, los datos de la spec y los mensajes
      - `SagaWaiter<TSaga>` (espera el resultado), `SagaRecovery<TSaga>` (reintenta las vencidas) y `SagaFailure` (clasifica los fallos)
    - **Participation:** lo que usa quien participa en una saga: `SagaOperation` (lo que hizo) e `ISagaOperationStore`
    - **AppServices:** registro de servicios en cada `Api`:
      - `RegistrationOfMessageHandlers`: registra los manejadores de mensajes del proyecto Application de la spec
      - `RegistrationOfMessaging` para quien participa y `RegistrationOfOrchestratorMessaging` para quien dirige
      - `RegistrationOfSaga<TSaga, TStore>`: registra una saga que dirige la spec
    - **Resources:** textos traducibles de la mensajería
- Consideraciones para organizar el proyecto `Application`, en todas las specs actuales y futuras:
  - Las clases se organizan por tipo de componente; los directorios y espacios de nombres MUST NOT llevar el nombre de una funcionalidad (por ejemplo `Registration` o `Users`), tampoco como subdivisión (`Commands.Registration`)
  - La lista es cerrada; cada clase MUST ir en uno de estos espacios de nombres:

| Espacio de nombres | Contenido |
| :--- | :--- |
| `Dto.Requests` | DTO con datos de entrada, también los de uso interno |
| `Dto.Responses` | DTO con un resultado, también los de uso interno, y toda clase cuyo nombre termine en `Result` |
| `Validators` | Validadores y las reglas que solo usan ellos |
| `Commands` | Cada `Command` con su `Handler` |
| `Queries` | Cada `Query` con su `Handler` |
| `Contracts` | Mensajes entre servicios y los DTO que forman parte de ellos (única excepción a `Dto`) |
| `MessageHandlers` | Manejadores de los mensajes recibidos de otros servicios |
| `Saga` | Pasos, datos y plazos de las sagas que dirige la spec |
| `Security` | Tokens, contraseñas y bloqueo de cuentas |
| `Resources` | Textos traducibles |
| `Common` | Utilidades y clases de apoyo; solo si ninguno de los anteriores corresponde |

  - Si dos clases del mismo espacio de nombres coinciden en el nombre, se renombra una
- **TDD:** primero la prueba que falla, luego el mínimo código que la pasa, luego refactorizar.
- **CQRS:** la lógica de Application se expresa como commands y queries del Mediator de Commons; no se usa MediatR.
- **DTO's:** Toda clase que defina un DTO MUST tener el sufijo `DTO`
- **Clean Code:** nombres claros, funciones pequeñas, sin código muerto ni comentarios redundantes.
- **Sangría:** todas las clases usan 2 espacios por nivel de sangría.
- **Comparación de cadenas:** las cadenas se comparan con `string.Compare(a, b, StringComparison.Ordinal) == 0` (o `!= 0`) en lugar de `==` o `!=`;</br> acepta nulos y compara carácter por carácter, sin depender del idioma. Excepción: dentro de las consultas LINQ de EF Core (las que se traducen a SQL) se usa `CompareTo`.
- Consideraciones del Gateway:
  - MUST generarse con la primera spec; las specs siguientes solo registran en él los endpoints de su `Api`
  - Los endpoints de cada spec MUST registrarse individualmente en el `Gateway`: una ruta de `Yarp` por endpoint, con su ruta (`Path`) y su método HTTP (`Methods`)
    - MUST NOT usarse rutas comodín que publiquen todo el `Api` (por ejemplo, `/api/v1/addresses/{**resto}`); un endpoint sin registrar no es accesible desde el `Gateway`
    - Incluye el endpoint `health` y el documento `/openapi/<spec>/v1.json`
  - MUST generar un proyecto `Gateway.Test` para las pruebas
  - MUST exponerse como contenedor de `Docker` y admitir solo el protocolo `HTTPS`
  - Los endpoints de un `Api` MUST NOT ser accesibles directamente; siempre se accede a ellos desde el `Gateway`
  - CORS: las respuestas de todos los endpoints MUST incluir `Access-Control-Allow-Origin` cuando el origen de la petición esté permitido:
    - Se configura solo en el `Gateway`, con el middleware de CORS de ASP.NET Core y una única política para todas sus rutas; los `Api` MUST NOT configurar CORS, para no duplicar el encabezado
    - Los orígenes permitidos MUST leerse del secret `ALLOWED_ORIGINS` del proyecto `Gateway`: una lista de URLs separadas por `;` (`http://localhost:4000/` por defecto); MUST NOT ir fijos en el código, en `appsettings.json` ni en el `docker-compose`
      - `New-EnvFile.ps1` lo copia al `.env` con el mismo nombre, y el `docker-compose` lo pasa al contenedor del `Gateway`
      - La diagonal final de cada URL MUST quitarse al leerla: el navegador envía el origen sin ella (`http://localhost:4000`) y de otro modo no coincidiría
    - El encabezado MUST contener solo el origen de la petición; MUST NOT usarse `*`. Si el origen no está en la lista, el encabezado no se envía
    - MUST aceptar los métodos de los endpoints registrados y los encabezados `Authorization`, `Content-Type`, `Accept-Language` y `X-Pagination`, y exponer `X-Pagination` en las respuestas (`Access-Control-Expose-Headers`)
    - `Gateway.Test` MUST comprobar un origen permitido, uno no permitido y la petición previa (`OPTIONS`)
- Solo se construye lo que está en la spec; las ideas nuevas se proponen para una spec futura.
- Entre dos soluciones, la más simple; la complejidad extra se justifica en el plan.
- Textos visibles al usuario traducibles, nunca fijos en el código. Por defecto: `es-MX` y `MXN`.
- Conexiones y credenciales siempre como secrets, declarados en la spec; nunca en el repositorio.
- Terminado = criterios de éxito comprobados llamando a los endpoints.
- Specs y documentación en español.
- Ramas:
  - `master` es la principal; `develop` es la base de las ramas de las specs.
  - Al crear una spec MUST crearse también su rama de git, a partir de `develop`, antes de escribir sus archivos.
  - La rama MUST llamarse igual que el directorio de la spec (por ejemplo, `specs/001-addresses` → rama `001-addresses`).
  - Todo el trabajo de la spec se hace en su rama.

Las reglas de producto viven en .specify/memory/constitution.md y el estado del producto en specs/README.md

## graphify

This project has a knowledge graph at graphify-out/ with god nodes, community structure, and cross-file relationships.

Rules:
- When graphify-out/graph.json exists, use the graph before your first grep, search or source-file read for a codebase question, and put this rule in every subagent prompt that explores code. For a precise structural lookup, run a terse `file:line` command — `graphify def NAME`, `graphify callers NAME` / `graphify callees NAME` (add `--depth 3` for callers of callers), `graphify chain FROM TO`, `graphify importers FILE`, `graphify tests NAME`, or `graphify outline FILE`; `callers` already cross-checks with rg, so do not grep again to confirm. Use `graphify query "<question>"` for a broad question about how a feature spans files. Read raw files only for the lines these commands point to. Use `graphify path "<A>" "<B>"` for relationships and `graphify explain "<concept>"` for focused concepts. When the answer is under a Markdown heading, `graphify section "<heading>"` prints that section's text, so the .md need not be opened. These return a scoped subgraph, usually much smaller than GRAPH_REPORT.md or raw grep output.
- If graphify-out/wiki/index.md exists, use it for broad navigation instead of raw source browsing.
- Read graphify-out/GRAPH_REPORT.md only for broad architecture review or when query/path/explain do not surface enough context.
- After modifying code, run `graphify update .` to keep the graph current (AST-only, no API cost).
- A committed graphify-out/graph.json is rewritten whole on every build, so a large diff to it in a pull request is expected. Do not flag it as churn or suggest skipping the graph rebuild or its hooks.
