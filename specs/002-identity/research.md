# Research: Identity (API de Identidad y Seguridad)

**Fecha**: 2026-12-20 | **Plan**: [plan.md](plan.md) | **Spec**: [spec.md](spec.md)

Las decisiones comunes que ya tomó la spec 001 (rutas versionadas, paginación, validación, idiomas, Gateway, Docker Compose, telemetría y pruebas) se reutilizan sin cambios; aquí se citan como [001 Rn](../001-addresses/research.md).

## R1. Paquetes nuevos

**Decision**: tres paquetes nuevos, en la versión estable más reciente (comprobada con `dotnet package search` el 2026-12-20) y fijados en `Directory.Packages.props`.

| Paquete | Versión | Proyecto | Para qué |
| :--- | :--- | :--- | :--- |
| Microsoft.AspNetCore.Authentication.JwtBearer | 11.0.1 | Identity.Infrastructure | Emitir y validar los tokens de acceso (incluye `Microsoft.IdentityModel.JsonWebTokens`) |
| Microsoft.Extensions.Identity.Core | 11.0.1 | Identity.Infrastructure | `PasswordHasher<TUser>`, solo para el hash de contraseñas |
| Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore | 11.0.1 | Commons | Comprobación `database` del endpoint de salud |
| Microsoft.Bcl.Cryptography | 11.0.1 | Commons | Agregado al implementar: fija la versión transitiva que trae `Microsoft.Data.SqlClient` (10.0.2), con una vulnerabilidad alta conocida (GHSA-jhxf-6qff-p2jg, aviso NU1903) |

El resto de paquetes son los de [001 R1](../001-addresses/research.md#r1-versiones-de-los-paquetes).

**Rationale**: son los paquetes oficiales de ASP.NET Core para cada necesidad; ninguno trae funciones que no se usen de forma obligatoria.

**Alternatives considered**: ASP.NET Core Identity completo (`Microsoft.AspNetCore.Identity.EntityFrameworkCore`): impone sus propias tablas (`AspNetUsers`, etc.) y no encaja con las del esquema `sec`. Duende IdentityServer u OpenIddict: servidores OAuth completos, muy por encima de lo que pide la spec y, en el caso de Duende, con licencia comercial.

## R2. Rutas

**Decision**: grupo `MapGroup("/api/v1/identity")`, como [001 R2](../001-addresses/research.md#r2-rutas).

| Historia | Método y ruta | Token | Respuesta correcta |
| :--- | :--- | :---: | :--- |
| HU1 | `POST /api/v1/identity/users` | No | 201 con `{"id": "0193f0a2-7c4e-7b1a-9d35-2f6e8a1c4b70"}` y `Location` |
| HU2 | `POST /api/v1/identity/login` | No | 200 con los tokens |
| HU3 | `POST /api/v1/identity/refresh-token` | No | 200 con los tokens nuevos |
| HU4 | `POST /api/v1/identity/logout` | Sí | 204 |
| HU5 | `GET /api/v1/identity/users?company_id=<número>` | Sí | 200, lista y `X-Pagination` |
| HU6 | `GET /api/v1/identity/users/{id}` | Sí | 200 |
| HU7 | `GET /api/v1/identity/roles` | Sí | 200, lista sin paginar |
| Salud | `GET /api/v1/identity/health` | No | 200 o 503 |

**Rationale**: `company_id` como parámetro de consulta, recibido como texto, permite devolver un error de validación si no es un número entero positivo ([001 R9](../001-addresses/research.md#r9-validación)). El inicio de sesión, la renovación y el cierre son `POST` porque cambian estado.

## R3. Token de acceso

**Decision**: JWT firmado con HMAC-SHA256 (`HS256`), emitido con `JsonWebTokenHandler`.

| Dato | Valor |
| :--- | :--- |
| `iss` | `neterp-identity` |
| `aud` | `neterp` |
| `sub` | Identificador del usuario (UUID) |
| `company_id` | Identificador numérico de la empresa |
| `role` | Nombre del rol |
| `jti` | UUID aleatorio |
| `iat`, `nbf`, `exp` | Emisión y vencimiento (`iat` + `TokenTimeOut`) |

- La clave de firma es el secret `TokenSigningKey`: 32 bytes aleatorios en base64, generados en cada equipo. Si falta, está vacía o mide menos de 32 bytes, el servicio no arranca (FR-024).
- Validación con `AddJwtBearer`: emisor, audiencia, firma y vigencia, con `ClockSkew = 0` para que el token deje de valer exactamente al vencer (SC-002).
- La vigencia se compara con el `TimeProvider` del servicio mediante `LifetimeValidator`, para que las pruebas puedan adelantar el reloj sin esperar.
- El token no lleva el correo (FR-009).

**Rationale**: con un solo servicio que emite y valida, una clave simétrica es lo más simple. Cuando otras specs validen tokens, compartirán el mismo secret.

**Alternatives considered**: firma asimétrica (RS256) con publicación de claves (JWKS): útil cuando muchos servicios validan sin compartir secretos; hoy solo valida Identity, así que se pospone a la spec que proteja otros servicios.

## R4. `TokenTimeOut`

**Decision**: clave de configuración de primer nivel `TokenTimeOut`, en minutos, con 10 por defecto en `appsettings.json`. Se sobrescribe con la variable de entorno `TokenTimeOut`. Se valida al arrancar (`ValidateOnStart`): entero de 1 a 1440; si no, el servicio no arranca.

**Rationale**: es el nombre que pide la spec (RF1). La validación al arrancar evita descubrir un valor erróneo con el primer inicio de sesión.

## R5. Contraseñas

**Decision**: `PasswordHasher<User>` de `Microsoft.Extensions.Identity.Core` (PBKDF2 con HMAC-SHA512, 100,000 iteraciones y sal aleatoria; formato versionado). El resultado se guarda en `PasswordHash`.

- La política de FR-004 la revisa el validador del alta.
- Si la cuenta no existe, se verifica igualmente la contraseña contra un hash fijo, para que el tiempo de respuesta no revele qué cuentas existen (FR-012).

**Alternatives considered**: `Rfc2898DeriveBytes.Pbkdf2` sin paquete: obliga a definir y versionar el formato a mano. BCrypt o Argon2: requieren paquetes de terceros sin aportar nada que pida la spec.

## R6. Token de renovación

**Decision**: 32 bytes aleatorios en base64url. Se entrega una sola vez y en la tabla solo se guarda su SHA-256 en hexadecimal (64 caracteres, cabe en `TokenHash nvarchar(256)`). Vence a los 7 días.

**Rotación**:

1. Buscar el registro por hash. Si no existe o venció: 401.
2. Si `RevokedAt` tiene valor (ya usado o invalidado): **reuso**. Se ponen en `RevokedAt` todos los tokens vigentes del usuario y se responde 401 (FR-014).
3. Si el usuario está inactivo: 401.
4. Invalidar el token con una actualización condicionada (`ExecuteUpdateAsync` con `RevokedAt IS NULL`) e insertar el nuevo, en la misma transacción. Si la actualización no afecta ninguna fila, otra petición lo usó primero: se trata como reuso (caso de dos renovaciones simultáneas).

**Rationale**: SHA-256 basta porque el token es aleatorio de 256 bits; no necesita un hash lento. La actualización condicionada resuelve la concurrencia sin bloqueos explícitos.

**Alternatives considered**: guardar una "familia" de tokens con `ReplacedByTokenId`: permitiría invalidar solo la familia afectada, pero requiere otra columna, y la spec pide invalidar todos los del usuario.

## R7. Cierre de sesión y rechazo inmediato

**Decision**: el cierre de sesión pone `Users.LoggedOutAt` en la hora actual (UTC, truncada al segundo) y pone `RevokedAt` en todos los tokens de renovación vigentes del usuario, en una transacción.

En cada petición a un endpoint protegido, el evento `OnTokenValidated` de `JwtBearer` consulta `LoggedOutAt` del usuario (búsqueda por llave primaria) mediante una query del Mediator. Si `iat <= LoggedOutAt`, el token se rechaza (401). Si el usuario ya no existe, también.

**Rationale**: es la opción B de la aclaración del 2026-12-20. Guardar una fecha por usuario es lo mínimo para invalidar todos sus tokens a la vez; no hace falta guardar cada token emitido. Comparar al segundo hace que un token emitido en el mismo segundo del cierre también se rechace, como dice la spec. Pasar por el Mediator hace que una caída de la base responda 503 y no 500 ([001 R9](../001-addresses/research.md#r9-validación)); `UseExceptionHandler` va antes de `UseAuthentication`, así que atiende esa excepción.

**Alternatives considered**: lista negra de `jti`: una fila por token cerrado, con limpieza periódica; más datos y más código. Caché en memoria de `LoggedOutAt`: menos consultas, pero con varias réplicas daría resultados distintos; SC-007 se cumple sin ella.

## R8. Bloqueo por intentos fallidos

**Decision**: antes de comprobar la contraseña se calcula si la cuenta está bloqueada, con los intentos de la tabla `LoginAttempts`:

1. La cuenta es el usuario (`UserId`) si existe para ese correo y empresa; si no existe, el correo, entre los intentos sin usuario.
2. Solo cuentan los intentos de esa cuenta desde la IP de la petición ([R9](#r9-dirección-ip-de-origen)), comparando `IpAddress`; si la petición no tiene IP identificable, cuentan los intentos con `IpAddress` vacía (aclaración del 2026-12-20).
3. Se leen los intentos fallidos posteriores al último exitoso de esa cuenta desde esa IP, y de los últimos 20 minutos.
4. Sea `F` el fallo más reciente. La cuenta está bloqueada desde esa IP si `F` ocurrió hace menos de 10 minutos y hay al menos 3 fallos en el intervalo `(F − 10 min, F]`.
5. Si está bloqueada, se responde 429 sin comprobar la contraseña y sin guardar el intento (solo un registro en la telemetría, sin la contraseña).

Ejemplo: fallos a los minutos 0, 1 y 2 → bloqueada hasta el minuto 12. Un fallo en el minuto 13 no bloquea: en `(3, 13]` solo hay uno.

**Rationale**: como los intentos bloqueados no se guardan, el último fallo guardado es siempre el tercero, y el bloqueo dura exactamente 10 minutos desde él (FR-010). La ventana de 20 minutos acota la consulta. `LoginAttempts` no tiene la empresa, por eso las cuentas existentes se cuentan por usuario (supuesto de la spec). Contar también por IP evita que un tercero bloquee a un usuario legítimo desde otra red; a cambio, un atacante puede probar 3 contraseñas por cada IP que controle. Se acepta en esta versión.

**Sin cambios en la tabla**: `LoginAttempts` ya guarda `IpAddress`.

**Status**: 429 (Too Many Requests) con un mensaje traducible distinto del de credenciales inválidas.

**Ajuste a la spec**: la spec decía que los intentos bloqueados se registraban; se cambió a "solo en la telemetría" (Edge Cases y FR-011), porque guardarlos como fallos alargaría el bloqueo y la tabla no tiene una columna para distinguirlos.

**Alternatives considered**: guardar los intentos bloqueados con otra columna (cambio de tabla innecesario); un contador en `Users` (no cubre cuentas inexistentes ni la IP); bloquear la cuenta desde cualquier IP (descartado por el responsable el 2026-12-20).

**Hora**: `AttemptedAt` se asigna con el `TimeProvider` del servicio, no con el valor por defecto de la base, para que las pruebas controlen el reloj.

## R9. Dirección IP de origen

**Decision**: el Api usa `UseForwardedHeaders` con `X-Forwarded-For` y un límite de 1 salto, confiando en la red de Docker Compose (el Api no publica puertos). El Gateway escribe en ese encabezado la IP de la conexión de quien llama, con el transform `{ "X-Forwarded": "Set" }` declarado en sus rutas de Identity. La IP se guarda en `LoginAttempts.IpAddress` y `RefreshTokens.CreatedByIp`, como máximo 64 caracteres.

**Rationale**: sin esto, la IP registrada sería siempre la del Gateway, y el bloqueo por IP ([R8](#r8-bloqueo-por-intentos-fallidos)) trataría a todos los usuarios como si vinieran de la misma IP.

**Encabezado falsificado**: quien llama puede enviar su propio `X-Forwarded-For` para evitar el bloqueo por IP. El Gateway lo descarta: el transform `{ "X-Forwarded": "Set" }` reemplaza `X-Forwarded-For` con la IP de la conexión. Se declara de forma explícita en las rutas de Identity para no depender del valor por defecto de YARP, que no se pudo confirmar en la documentación del paquete. Además, con `ForwardLimit = 1`, `UseForwardedHeaders` toma solo el último valor de la cadena, de modo que el Api tampoco usaría un valor anterior aunque llegara. `KnownNetworks` y `KnownProxies` se vacían porque el Gateway no tiene una IP fija en la red de Docker Compose, y solo él puede llegar al Api. Lo comprueban T037 (en el Api) y T068 (a través del Gateway).

**IP en Docker Desktop**: con Docker Desktop en Windows, las conexiones que entran por un puerto publicado pueden llegar al contenedor del Gateway con una IP de la red interna de Docker en lugar de la del cliente. En ese caso, en local, todos los clientes comparten IP y el bloqueo se comporta como si fuera solo por cuenta. No es un error del servicio: en un despliegue donde el Gateway recibe la IP real del cliente (o la de un balanceador de confianza), el bloqueo funciona por IP. T080 anota qué IP ve el Gateway en local.

**Registro**: `ClientAddressAccessor` vive en `Identity.Api/Security/` porque necesita `HttpContext`. `RegistrationOfInfrastructureServices` solo registra implementaciones del ensamblado de Infrastructure, así que `Program.cs` registra `AddHttpContextAccessor()` y la implementación de forma explícita.

## R10. Respuestas 401 y 429

**Decision**: dos excepciones nuevas en `Commons/ExceptionHandlers`, que `GenericExceptionHandler` traduce a `ProblemDetails` localizados:

| Excepción | Status | Uso |
| :--- | :--- | :--- |
| `UnauthorizedException` | 401 | Credenciales inválidas, token de renovación inválido o reutilizado |
| `TooManyRequestsException` | 429 | Cuenta bloqueada temporalmente |

El 401 del middleware de autenticación (sin token, token inválido, vencido o anterior al cierre) se escribe en `OnChallenge` con el mismo `ProblemDetails` localizado, en vez del 401 vacío por defecto.

**Rationale**: `CLAUDE.md` exige que las excepciones genéricas y su manejo vivan en `Commons` y que ninguna spec defina manejadores propios. `OpenApiServicesExtensions` agrega los ejemplos de 401 y 429 a su tabla de problemas.

**Pendiente al aprobar el plan**: agregar estas dos excepciones y `RegistrationOfHealthChecks` a la lista de `Commons` en `CLAUDE.md`.

## R11. Validación del alta y del inicio de sesión

**Decision**: como [001 R9](../001-addresses/research.md#r9-validación): `ValidationFilter<T>` con FluentValidation.

- `company_id` se valida como entero positivo dentro del rango de `bigint`. En la consulta (HU5) se recibe como texto, como los identificadores padre de [001 R9](../001-addresses/research.md#r9-validación). En el cuerpo JSON (HU1 y HU2) se recibe como número: un valor no numérico impide leer el cuerpo y responde 400 de petición mal formada, igual que en el alta de direcciones.
- El correo se valida con el formato de FluentValidation (`EmailAddress`) y un máximo de 256 caracteres, después de quitar los espacios.
- La existencia del rol y la unicidad del correo se comprueban con reglas asíncronas que usan queries del Mediator, para devolver todos los errores juntos.
- La unicidad también la garantiza el índice `UQ_Users_Email`: si dos altas simultáneas pasan la validación, la segunda falla al guardar. El repositorio reconoce el error de llave duplicada de SQL Server (2601 y 2627) y lanza `ValidationException` con el mensaje de correo repetido; si no, `CommandUnhandledExceptionHandler` lo convertiría en 503.
- La comparación de correos se hace en SQL con `CompareTo`, sobre la intercalación `SQL_Latin1_General_CP1_CI_AS`, que ignora mayúsculas (FR-003).

En el inicio de sesión, un correo o `company_id` con formato inválido es un error de validación (400): no revela si la cuenta existe.

**Identificador del usuario**: `CreateUserCommandHandler` lo genera con `Guid.CreateVersion7()`, sin paquetes adicionales y sin depender de la base.

## R12. Endpoint de salud

**Decision**: `RegistrationOfHealthChecks<TContext>(specName)` en `Commons/AppServices` registra las comprobaciones `self` y `database` (`AddDbContextCheck<TContext>`) y mapea `GET /api/v1/<spec>/health` como un endpoint mínimo que llama a `HealthCheckService` y responde el JSON de `CLAUDE.md`, sin descripciones ni excepciones.

**Rationale**: `MapHealthChecks` no aparece en OpenAPI, y `CLAUDE.md` exige documentarlo con sus respuestas 200 y 503. Es la primera spec que lo necesita, así que lo crea en `Commons`.

**Fuera de alcance**: agregarlo a Addresses. `CLAUDE.md` lo exige para todo `Api`, pero la spec 001 no lo incluye; se propone como tarea aparte.

## R13. Gateway y Docker Compose

**Decision**: nuevas rutas en `appsettings.json` del Gateway, como [001 R12](../001-addresses/research.md#r12-gateway):

| Ruta del Gateway | Destino |
| :--- | :--- |
| `POST /api/v1/identity/users` | `http://identity-api:8080/api/v1/identity/users` |
| `GET /api/v1/identity/users` | `http://identity-api:8080/api/v1/identity/users` |
| `GET /api/v1/identity/users/{id}` | `http://identity-api:8080/api/v1/identity/users/{id}` |
| `POST /api/v1/identity/login` | `http://identity-api:8080/api/v1/identity/login` |
| `POST /api/v1/identity/refresh-token` | `http://identity-api:8080/api/v1/identity/refresh-token` |
| `POST /api/v1/identity/logout` | `http://identity-api:8080/api/v1/identity/logout` |
| `GET /api/v1/identity/roles` | `http://identity-api:8080/api/v1/identity/roles` |
| `GET /api/v1/identity/health` | `http://identity-api:8080/api/v1/identity/health` |
| `GET /openapi/identity/v1.json` | `http://identity-api:8080/openapi/v1.json` |

Y un documento más en `ApiDocuments` para Swagger UI y Scalar. YARP reenvía el encabezado `Authorization` sin configuración adicional. Cada ruta de `/api/v1/identity` declara el transform `{ "X-Forwarded": "Set" }` ([R9](#r9-dirección-ip-de-origen)).

Docker Compose agrega `identity-api` (sin puertos publicados, depende de `otel-collector`) con:

- `ConnectionStrings__Identity: ${IDENTITY_CONNECTION_STRING}`
- `TokenSigningKey: ${IDENTITY_TOKEN_SIGNING_KEY}`
- `TokenTimeOut: ${TOKEN_TIME_OUT:-10}` (opcional)
- `Observability__OtlpEndpoint: http://otel-collector:4317`

`New-EnvFile.ps1` agrega `IDENTITY_CONNECTION_STRING` (con el cambio a `host.docker.internal`) y `IDENTITY_TOKEN_SIGNING_KEY`, leídos de los secrets `neterp-identity`. `gateway` pasa a depender también de `identity-api`.

**OpenAPI**: el documento de Identity declara el esquema de seguridad `Bearer` y lo asigna a HU4–HU7, para que Swagger UI y Scalar permitan enviar el token.

## R14. Pruebas

**Decision**: igual que [001 R15](../001-addresses/research.md#r15-pruebas): NUnit, `WebApplicationFactory` en el entorno `Testing` y la base externa de `ConnectionStrings:IdentityTest`, con las mismas tres comprobaciones antes de tocarla. El `[SetUpFixture]` crea el esquema `sec` y las cinco tablas ya ajustadas ([data-model.md](data-model.md#ajustes-a-la-base-real)) y los roles de prueba.

**Reloj**: el servicio usa `TimeProvider`. Las pruebas lo sustituyen por un reloj propio que se puede adelantar (una clase pequeña en `Identity.Test`, sin paquete), para comprobar el bloqueo de 10 minutos y el vencimiento del token sin esperar.

**Base compartida con Addresses**: si `ConnectionStrings:IdentityTest` apunta a la misma base que `AddressesTest`, no chocan: cada spec crea y borra solo las tablas de su esquema.

**Commons**: las partes nuevas las comprueban las pruebas de Identity: `UnauthorizedException`, `TooManyRequestsException` y el 401 del middleware (pruebas de HU2–HU7), y `RegistrationOfHealthChecks` (`HealthTests`, con 200 y con la base inaccesible para el 503).

## R15. Secrets

**Decision**: `Identity.Application` e `Identity.Api` comparten el `UserSecretsId` `neterp-identity` ([001 R16](../001-addresses/research.md#r16-registro-de-servicios-en-commons)), con:

| Clave | Valor |
| :--- | :--- |
| `ConnectionStrings:Identity` | Cadena a la base `erp` (se crea vacía) |
| `ConnectionStrings:IdentityTest` | Cadena a la base de pruebas, terminada en `-test` |
| `TokenSigningKey` | 32 bytes aleatorios en base64 |

## R16. Telemetría

**Decision**: la de [001 R14](../001-addresses/research.md#r14-telemetría), sin cambios. No se registran cuerpos de petición, y la instrumentación de SqlClient se registra sin capturar texto ni parámetros de las sentencias, así que ni contraseñas, ni tokens, ni correos llegan al Collector (FR-026). La prueba T074 lo comprueba en los registros y en los atributos de las trazas. Los intentos bloqueados se registran con el identificador de usuario, si existe, nunca con el correo.
