---

description: "Tareas para implementar Identity (API de Identidad y Seguridad)"
---

# Tasks: Identity (API de Identidad y Seguridad)

**Input**: Documentos de diseño en `/specs/002-identity/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md)

**Tests**: incluidas. Las convenciones del proyecto piden TDD: en cada grupo, la prueba se escribe primero y debe fallar antes de implementar. Las partes nuevas de `Commons` se comprueban con las pruebas de Identity.

**Organization**: agrupadas por historia de usuario. El orden sigue las dependencias reales, no solo la prioridad: HU1 (crear usuarios) y HU2 (obtener tokens) van primero, porque las demás historias necesitan un usuario y un token. HU7 va antes que HU6 y HU5 porque introduce la validación del token, y HU3 y HU4 cierran el ciclo de sesión.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: se puede hacer en paralelo (archivos distintos, sin depender de tareas incompletas)
- **[Story]**: historia a la que pertenece (US1 a US7, equivalentes a HU1 a HU7)
- "R1" a "R16" son las decisiones de [research.md](research.md); "001 Rn", las de [la spec 001](../001-addresses/research.md)

## Path Conventions

- Proyectos compartidos: `src/infrastructure/`
- Proyectos de la spec: `src/services/Identity/`
- Todo el código sigue las convenciones de `CLAUDE.md`: nombres en inglés, una clase por archivo, sangría de 2 espacios, salto de línea final, sufijo `Async` con `ConfigureAwait(false)`, sufijo `DTO`, collection expressions, interpolación en lugar de concatenación, `string.Compare(..., StringComparison.Ordinal)` fuera de LINQ y `CompareTo` dentro, y sin espacios de nombres sin usar
- Las pruebas usan `CancellationToken.None`

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: crear los proyectos de la spec y registrar los paquetes nuevos

- [X] T001 Agregar a `Directory.Packages.props` los paquetes de R1: `Microsoft.AspNetCore.Authentication.JwtBearer`, `Microsoft.Extensions.Identity.Core` y `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore`, versión 11.0.1
- [X] T002 Crear los proyectos `src/services/Identity/Identity.Domain/Identity.Domain.csproj`, `src/services/Identity/Identity.Application/Identity.Application.csproj`, `src/services/Identity/Identity.Infrastructure/Identity.Infrastructure.csproj` (con JwtBearer e Identity.Core) y `src/services/Identity/Identity.Api/Identity.Api.csproj` (`Microsoft.NET.Sdk.Web`), con las referencias de plan.md y la ruta a `Commons` de 001 R17. Application y Api comparten el `UserSecretsId` `neterp-identity` (R15)
- [X] T003 Crear en los secrets `neterp-identity` las claves `ConnectionStrings:Identity`, `ConnectionStrings:IdentityTest` y `TokenSigningKey` con valor vacío, solo si no existen (R15)
- [X] T004 Crear `src/services/Identity/Identity.Test/Identity.Test.csproj` (NUnit, NUnit3TestAdapter, Microsoft.NET.Test.Sdk, Mvc.Testing; referencia a `Identity.Api`; `Integration/Schema.sql` como recurso incrustado) y `GlobalUsings.cs`, siguiendo `src/services/Addresses/Addresses.Test/`. CRR0038 ya lo cubre `.editorconfig`; CRR0054 se resuelve en T081
- [X] T005 Agregar a `Commons` el paquete `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` en `src/infrastructure/Commons/Commons.csproj`
- [X] T006 Registrar los cinco proyectos en `NetErp.slnx`, en la carpeta `/src/services/Identity/`, y comprobar que `dotnet build NetErp.slnx` termina sin advertencias (depende de T001 a T005)

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: entidades, acceso a datos, entorno de pruebas, piezas de `Commons` y arranque del Api

**⚠️ CRITICAL**: ninguna historia puede empezar antes de terminar esta fase

### Entidades y acceso a datos

Las restricciones de cada campo están en [data-model.md](data-model.md); cada tarea cita los campos que implementa. T007 a T011 crean clases `partial` con sus propiedades de navegación `virtual`.

- [X] T007 [P] Crear la entidad `User` en `src/services/Identity/Identity.Domain/Entities/User.cs` según data-model.md: `User.Id`, `User.CompanyId` (`long`, columna `bigint` sin cambios), `User.Email`, `User.PasswordHash`, `User.IsActive`, `User.CreatedAt`, `User.UpdatedAt`, `User.LoggedOutAt`, `User.UserRoles`, `User.LoginAttempts`, `User.RefreshTokens`
- [X] T008 [P] Crear la entidad `Role` en `src/services/Identity/Identity.Domain/Entities/Role.cs` según data-model.md: `Role.Id`, `Role.Name`, `Role.NormalizedName`, `Role.UserRoles`
- [X] T009 [P] Crear la entidad `UserRole` en `src/services/Identity/Identity.Domain/Entities/UserRole.cs` según data-model.md: `UserRole.UserId`, `UserRole.RoleId`, `UserRole.User`, `UserRole.Role`
- [X] T010 [P] Crear la entidad `LoginAttempt` en `src/services/Identity/Identity.Domain/Entities/LoginAttempt.cs` según data-model.md: `LoginAttempt.Id`, `LoginAttempt.UserId`, `LoginAttempt.Email`, `LoginAttempt.Success`, `LoginAttempt.AttemptedAt`, `LoginAttempt.IpAddress`, `LoginAttempt.User`
- [X] T011 [P] Crear la entidad `RefreshToken` en `src/services/Identity/Identity.Domain/Entities/RefreshToken.cs` según data-model.md: `RefreshToken.Id`, `RefreshToken.UserId`, `RefreshToken.TokenHash`, `RefreshToken.ExpiresAt`, `RefreshToken.RevokedAt`, `RefreshToken.CreatedByIp`, `RefreshToken.CreatedAt`, `RefreshToken.User`
- [X] T012 Crear `IdentityDbContext` en `src/services/Identity/Identity.Infrastructure/Persistence/IdentityDbContext.cs` y una configuración por entidad en `src/services/Identity/Identity.Infrastructure/Persistence/Configurations/`, con el esquema `sec`, los nombres de tablas y restricciones del Anexo A de spec.md (incluidos `UQ_Users_Email_CompanyId` y `LoggedOutAt`) y las longitudes de data-model.md (depende de T007 a T011)

### Entorno de pruebas

- [X] T013 Crear `src/services/Identity/Identity.Test/Integration/Schema.sql` con el esquema `sec` y las cinco tablas del Anexo A de spec.md, ya con los ajustes de data-model.md ("Ajustes a la base real"), y `RefreshTokens`/`LoginAttempts` con sus llaves foráneas
- [X] T014 Crear `src/services/Identity/Identity.Test/Integration/SqlServerFixture.cs` (`[SetUpFixture]`), siguiendo el de Addresses (R14): lee `ConnectionStrings:IdentityTest` (sustituible por `ConnectionStrings__IdentityTest`); falla sin tocar la base si su nombre no termina en `-test`, si es la de `ConnectionStrings:Identity` o si la intercalación no es `SQL_Latin1_General_CP1_CI_AS`; en `[OneTimeSetUp]` borra las tablas de `sec` que hayan quedado, crea el esquema y las tablas; en `[OneTimeTearDown]` las borra
- [X] T015 [P] Crear `src/services/Identity/Identity.Test/Integration/MutableTimeProvider.cs`: un `TimeProvider` cuyo `GetUtcNow` se puede fijar y adelantar (R14)
- [X] T016 Crear `src/services/Identity/Identity.Test/Integration/IdentityApiFactory.cs` (entorno `Testing`; cadena de pruebas, `TokenSigningKey` de prueba y `TokenTimeOut` con `UseSetting`; sustituye `TimeProvider` por `MutableTimeProvider`), `IdentityApiFactory` acepta un `TokenTimeOut` opcional en su constructor, 10 por defecto; `TestData.cs` (carga de roles "Administrador" y "Vendedor", y limpieza de usuarios, intentos y tokens entre pruebas) y `ApiTestBase.cs` (cliente, envío de JSON, `Accept-Language` y lectura de `ProblemDetails`) (depende de T013 a T015)

### Commons

- [X] T017 [P] Crear `UnauthorizedException` en `src/infrastructure/Commons/ExceptionHandlers/UnauthorizedException.cs` y `TooManyRequestsException` en `src/infrastructure/Commons/ExceptionHandlers/TooManyRequestsException.cs`, con una clave de mensaje traducible como `NotFoundException` (R10)
- [X] T018 Agregar a `GenericExceptionHandler` en `src/infrastructure/Commons/ExceptionHandlers/GenericExceptionHandler.cs` los casos 401 y 429; a `CommonMessages.resx` y `CommonMessages.en-US.resx` en `src/infrastructure/Commons/Resources/` sus títulos y detalles, y sus claves a `src/infrastructure/Commons/I18n/CommonMessages.cs`; y a la tabla `Problems` de `src/infrastructure/Commons/AppServices/OpenApiServicesExtensions.cs` los ejemplos de 401 y 429 (depende de T017)

### Arranque del Api

Las pruebas T019 y T020 se escriben primero y deben fallar; pasan al terminar T024.

- [X] T019 Escribir `src/services/Identity/Identity.Test/Integration/HealthTests.cs`: 200 con `self` y `database` en `Healthy` con la base disponible, y 503 con `database` en `Unhealthy` con una cadena a una base inaccesible; ninguna respuesta incluye la cadena ni mensajes de excepción. Debe fallar
- [X] T020 Escribir `src/services/Identity/Identity.Test/Integration/StartupTests.cs`: el servicio no arranca sin `ConnectionStrings:Identity`, sin `TokenSigningKey`, con una clave de menos de 32 bytes, ni con `TokenTimeOut` en "abc", 0 o 1441 (FR-024, Edge Cases). Debe fallar
- [X] T021 [P] Crear `IdentityMessages.resx` e `IdentityMessages.en-US.resx` con su clase de acceso en `src/services/Identity/Identity.Application/Resources/` (001 R10)
- [X] T022 [P] Crear `TokenSettings` en `src/services/Identity/Identity.Application/Security/TokenSettings.cs` con `TokenTimeOut` (minutos, 10 por defecto, de 1 a 1440) y `TokenSigningKey` (base64 de al menos 32 bytes), validado al arrancar con `ValidateOnStart` (R3, R4); mensaje traducible si falla
- [X] T023 Crear `RegistrationOfHealthChecks<TContext>` en `src/infrastructure/Commons/AppServices/HealthChecksServicesExtensions.cs` y el mapeo del endpoint `GET /api/v1/<spec>/health` como endpoint mínimo que usa `HealthCheckService` y responde el JSON en snake_case de `CLAUDE.md`, sin descripciones ni excepciones, documentado con 200 y 503 y sus ejemplos (R12). Los DTO de la respuesta van en archivos propios en `src/infrastructure/Commons/AppServices/` con sufijo `DTO`
- [X] T024 Crear `src/services/Identity/Identity.Api/Program.cs` como el de Addresses (`SpecName = "Identity"`, observabilidad `identity-api`, JSON en snake_case, `AddExceptionHandling`, `RegistrationOfI18n`, `RegistrationOfOpenApi`, `RegistrationOfApplicationServices`, `RegistrationOfInfrastructureServices<IdentityDbContext>`, `RegistrationOfHealthChecks<IdentityDbContext>`), más `TimeProvider.System`, `TokenSettings`, `UseForwardedHeaders` con `X-Forwarded-For` y un salto (R9), y `RouteHandlerOptions.ThrowOnBadRequest` (001 R9). Orden: `UseForwardedHeaders`, `UseRequestLocalization`, `UseExceptionHandler`. Agregar `appsettings.json` con `TokenTimeOut: 10`. T019 y T020 deben pasar (depende de T012, T018, T021 a T023)
- [X] T025 Crear `src/services/Identity/Identity.Api/Dockerfile` como el de Addresses, con la ruta `src/services/Identity/Identity.Api/Identity.Api.csproj` (001 R17); expone el puerto 8080 sin HTTPS

**Checkpoint**: el servicio arranca, valida su configuración y responde `GET /api/v1/identity/health`

---

## Phase 3: User Story 1 - Crear un usuario (Priority: P1) 🎯 MVP

**Goal**: dar de alta usuarios sin token, con correo único por empresa y un rol

**Independent Test**: `POST /api/v1/identity/users` con datos válidos devuelve 201 y el identificador; un correo repetido en la misma empresa devuelve 400 (CA01 a CA03)

### Tests for User Story 1

> Escribir primero; deben fallar antes de implementar

- [X] T026 [P] [US1] Escribir `src/services/Identity/Identity.Test/Unit/CreateUserValidatorTests.cs`: política de contraseña de data-model.md (`password`: longitud de 8 a 128, mayúscula, minúscula y dígito), formato y longitud de `email`, `company_id` menor que 1 y `role_id` faltante, con un error por regla
- [X] T027 [P] [US1] Escribir `src/services/Identity/Identity.Test/Integration/CreateUserTests.cs`: CA01 (201, `Location`, activo por defecto y rol guardado en `UserRoles`), CA02 (mismo correo en mayúsculas y con espacios en la misma empresa → 400), CA03 (otra empresa → 201), escenarios 4 a 7 de HU1 (faltantes, rol inexistente, `company_id` 0, `company_id` "abc" → 400 mal formada sin guardar nada), `is_active: false` guardado y `PasswordHash` distinto de la contraseña
- [X] T028 [P] [US1] Escribir en `src/services/Identity/Identity.Test/Integration/CreateUserConcurrencyTests.cs` dos altas simultáneas con el mismo correo y empresa: una 201 y otra 400 de correo repetido, nunca 503 (R11)

### Implementation for User Story 1

- [X] T029 [P] [US1] Crear las interfaces `IUserRepository` y `IRoleRepository` en `src/services/Identity/Identity.Domain/Repositories/` con los métodos que use esta historia (alta con su rol, existencia de correo y empresa, existencia de rol)
- [X] T030 [P] [US1] Crear `IPasswordHashService` en `src/services/Identity/Identity.Application/Security/IPasswordHashService.cs` (hash y verificación) y su implementación `PasswordHashService` en `src/services/Identity/Identity.Infrastructure/Security/PasswordHashService.cs` sobre `PasswordHasher<User>` de Identity.Core (R5). El nombre evita confundirla con `Microsoft.AspNetCore.Identity.IPasswordHasher<TUser>`
- [X] T031 [US1] Implementar `UserRepository` y `RoleRepository` en `src/services/Identity/Identity.Infrastructure/Repositories/`: el alta guarda `User` y `UserRole` en una sola llamada a `SaveChangesAsync`, asigna `User.CreatedAt` con `TimeProvider`, quita los espacios de `User.Email`, y traduce los errores 2601 y 2627 de SQL Server en `ValidationException` de correo repetido (R11). La búsqueda de correo usa `CompareTo` (depende de T012, T029)
- [X] T032 [US1] Crear en `src/services/Identity/Identity.Application/Users/` el command `CreateUserCommand`, su `CreateUserCommandHandler` (hash de la contraseña y alta) y el DTO de entrada `CreateUserDTO` (`email`, `password`, `company_id`, `role_id`, `is_active` opcional con `true` por defecto) según data-model.md "Validaciones > Alta (HU1)" (depende de T030, T031)
- [X] T033 [US1] Crear `CreateUserValidator` en `src/services/Identity/Identity.Application/Users/CreateUserValidator.cs` con las reglas de data-model.md para `User.Email`, `password`, `User.CompanyId` (entero positivo) y `role_id`; existencia del rol y unicidad de correo y empresa con queries del Mediator (`RoleExistsQuery`, `EmailExistsQuery` y sus manejadores, en archivos propios) para que una caída de la base dé 503 (001 R9). Mensajes en `IdentityMessages`
- [X] T034 [US1] Crear el endpoint `POST /api/v1/identity/users` en `src/services/Identity/Identity.Api/Endpoints/CreateUserEndpoint.cs`: público, con `ValidationFilter<CreateUserDTO>`, 201 con `{"id": ...}` y `Location`; documentado según `contracts/identity-api.openapi.yaml` (`CreateUser`)

**Checkpoint**: se pueden crear usuarios y T026 a T028 pasan

---

## Phase 4: User Story 2 - Iniciar sesión (Priority: P1)

**Goal**: entregar un token de acceso con la vigencia de `TokenTimeOut` y un token de renovación, y bloquear la cuenta tras 3 fallos

**Independent Test**: un inicio correcto devuelve los dos tokens con `expires_in` = `TokenTimeOut` × 60; tres fallos bloquean 10 minutos desde el tercero (CA04, CA05)

### Tests for User Story 2

- [X] T035 [P] [US2] Escribir `src/services/Identity/Identity.Test/Unit/LockoutPolicyTests.cs` con la regla de R8: fallos a los minutos 0, 1 y 2 bloquean hasta el 12; un fallo al minuto 13 no bloquea; 0, 9 y 12 no bloquean; un éxito posterior reinicia el conteo; solo se consideran los últimos 20 minutos. La política recibe los intentos ya filtrados por cuenta e IP
- [X] T036 [P] [US2] Escribir `src/services/Identity/Identity.Test/Integration/LoginTests.cs`: CA04 (200; `token_type` Bearer; `expires_in` 600; el JWT decodificado tiene `iss`, `aud`, `sub`, `company_id`, `role`, `jti` y `exp` = `iat` + 600, sin el correo), `TokenTimeOut` = 1 da `expires_in` 60 (CA3 de la spec; con una factory propia, creada y desechada en la prueba), contraseña errónea, correo inexistente y usuario inactivo dan el mismo 401 y el mismo mensaje, formato inválido de `email` → 400, y cada intento queda en `LoginAttempts` con `UserId` (o vacío), `Email`, `Success`, `AttemptedAt` e `IpAddress` tomada de `X-Forwarded-For`
- [X] T037 [P] [US2] Escribir `src/services/Identity/Identity.Test/Integration/LoginLockoutTests.cs` con `MutableTimeProvider`: CA05 (3 fallos → 4.º intento con la contraseña correcta da 429 y no guarda el intento), a los 9:59 desde el tercer fallo sigue bloqueada, a los 10:00 permite entrar, 2 fallos y un éxito desde la misma IP reinician el conteo, un éxito desde otra IP no reinicia el de la primera, una cuenta inexistente también se bloquea, la cuenta bloqueada desde una IP (`X-Forwarded-For`) puede iniciar sesión desde otra IP, y con `X-Forwarded-For: 1.2.3.4, 10.0.0.5` el intento se registra y se cuenta con `10.0.0.5` (el último valor; R9), de modo que cambiar el primer valor no evita el bloqueo; mensajes en `es-MX` y en `en-US`

### Implementation for User Story 2

- [X] T038 [P] [US2] Crear `LockoutPolicy` en `src/services/Identity/Identity.Application/Session/LockoutPolicy.cs`: función pura que recibe los fallos posteriores al último éxito de los últimos 20 minutos y la hora actual, y decide si la cuenta está bloqueada (R8)
- [X] T039 [P] [US2] Crear `IAccessTokenIssuer` en `src/services/Identity/Identity.Application/Security/IAccessTokenIssuer.cs` y su implementación `AccessTokenIssuer` en `src/services/Identity/Identity.Infrastructure/Security/AccessTokenIssuer.cs` con `JsonWebTokenHandler`, HS256 y los datos de R3, usando `TokenSettings` y `TimeProvider`
- [X] T040 [P] [US2] Crear `IRefreshTokenGenerator` en `src/services/Identity/Identity.Application/Security/IRefreshTokenGenerator.cs` y su implementación en `src/services/Identity/Identity.Infrastructure/Security/RefreshTokenGenerator.cs`: 32 bytes aleatorios en base64url y su SHA-256 en hexadecimal para `RefreshToken.TokenHash` (R6)
- [X] T041 [US2] Crear `IClientAddressAccessor` en `src/services/Identity/Identity.Application/Security/IClientAddressAccessor.cs` y su implementación en `src/services/Identity/Identity.Api/Security/ClientAddressAccessor.cs`, que lee `HttpContext.Connection.RemoteIpAddress` (ya corregida por `UseForwardedHeaders`) y la corta a 64 caracteres para `LoginAttempt.IpAddress` y `RefreshToken.CreatedByIp` (R9). Registrar en `src/services/Identity/Identity.Api/Program.cs` `AddHttpContextAccessor()` e `IClientAddressAccessor` → `ClientAddressAccessor` como `Scoped`, porque `RegistrationOfInfrastructureServices` solo registra implementaciones del ensamblado de Infrastructure
- [X] T042 [US2] Crear las interfaces `ILoginAttemptRepository` y `IRefreshTokenRepository` en `src/services/Identity/Identity.Domain/Repositories/`, y sus implementaciones en `src/services/Identity/Identity.Infrastructure/Repositories/`: buscar un usuario por correo y empresa con su rol, leer los fallos de la cuenta desde la IP de la petición, de los últimos 20 minutos posteriores al último éxito de esa cuenta desde esa IP (cuenta: por `LoginAttempt.UserId` si existe; si no, por `LoginAttempt.Email` entre los intentos sin usuario; IP: `LoginAttempt.IpAddress` igual, y una IP vacía solo coincide con otra vacía; R8), guardar un intento con `LoginAttempt.AttemptedAt` del `TimeProvider`, y guardar un `RefreshToken` con `RefreshToken.ExpiresAt` = creación + 7 días
- [X] T043 [US2] Crear en `src/services/Identity/Identity.Application/Session/` el command `LoginCommand`, su manejador, `LoginDTO` y `TokensDTO` (`access_token`, `token_type`, `expires_in`, `refresh_token`). El manejador: calcula el bloqueo y lanza `TooManyRequestsException` sin verificar la contraseña ni guardar el intento (solo un registro de telemetría con el `UserId` si existe, nunca el correo; R16); verifica la contraseña, también contra un hash fijo si la cuenta no existe (R5); guarda el intento; ante cualquier fallo lanza `UnauthorizedException` con el mismo mensaje; si tiene éxito emite y guarda los tokens (depende de T038 a T042)
- [X] T044 [US2] Crear `LoginValidator` en `src/services/Identity/Identity.Application/Session/LoginValidator.cs` según data-model.md "Validaciones > Inicio de sesión (HU2)"
- [X] T045 [US2] Crear el endpoint `POST /api/v1/identity/login` en `src/services/Identity/Identity.Api/Endpoints/LoginEndpoint.cs`, documentado con 200, 400, 401, 429 y 503 según el contrato (`Login`)

**Checkpoint**: se puede iniciar sesión y el bloqueo funciona; T035 a T037 pasan

---

## Phase 5: User Story 7 - Consultar roles (Priority: P2)

**Goal**: primer endpoint protegido; introduce la validación del token de acceso

**Independent Test**: `GET /api/v1/identity/roles` con un token válido devuelve los roles por nombre; sin token, alterado o vencido devuelve 401 (CA12)

### Tests for User Story 7

- [X] T046 [P] [US7] Escribir `src/services/Identity/Identity.Test/Integration/GetRolesTests.cs`: CA12 (todos los roles, sin paginar, por nombre), y 401 con `ProblemDetails` localizado y sin datos cuando no hay token, el token tiene la firma alterada, otro emisor o audiencia, o ya venció (adelantando `MutableTimeProvider` hasta `exp` exacto; SC-002)

### Implementation for User Story 7

- [X] T047 [US7] Configurar `JwtBearer` en `src/services/Identity/Identity.Api/Authentication/JwtAuthenticationExtensions.cs`: emisor, audiencia, firma con `TokenSigningKey`, `ClockSkew = 0` y `LifetimeValidator` con el `TimeProvider` del servicio (R3); `OnChallenge` escribe el `ProblemDetails` 401 localizado de `Commons` en vez del 401 vacío (R10). Registrarlo en `Program.cs` con `UseAuthentication` y `UseAuthorization` después de `UseExceptionHandler`
- [X] T048 [P] [US7] Agregar el esquema de seguridad `Bearer` al documento OpenAPI de Identity en `src/services/Identity/Identity.Api/Authentication/BearerSecuritySchemeTransformer.cs`, aplicado solo a los endpoints que requieren autorización (R13)
- [X] T049 [US7] Crear en `src/services/Identity/Identity.Application/Roles/` la query `GetRolesQuery`, su manejador y `RoleDTO` (`id`, `name`), ordenados por `Role.Name`; agregar el método de lista a `IRoleRepository` y `RoleRepository`
- [X] T050 [US7] Crear el endpoint `GET /api/v1/identity/roles` en `src/services/Identity/Identity.Api/Endpoints/GetRolesEndpoint.cs` con `RequireAuthorization`, documentado según el contrato (`GetRoles`)

**Checkpoint**: la validación del token funciona y T046 pasa

---

## Phase 6: User Story 6 - Consultar un usuario (Priority: P2)

**Goal**: obtener correo y estado de un usuario por su identificador

**Independent Test**: `GET /api/v1/identity/users/{id}` con token devuelve `id`, `email` e `is_active`; inexistente → 404 (CA11)

### Tests for User Story 6

- [X] T051 [P] [US6] Escribir `src/services/Identity/Identity.Test/Integration/GetUserTests.cs`: CA11 (solo `id`, `email` e `is_active`; sin contraseña ni hash), 404 traducible, identificador "abc" → 400 mal formada, y 401 sin token

### Implementation for User Story 6

- [X] T052 [US6] Crear en `src/services/Identity/Identity.Application/Users/` la query `GetUserQuery`, su manejador y `UserDTO` (`id`, `email`, `is_active`) según data-model.md (`User.Id`, `User.Email`, `User.IsActive`); lanza `NotFoundException` con mensaje de `IdentityMessages` si no existe
- [X] T053 [US6] Crear el endpoint `GET /api/v1/identity/users/{id}` en `src/services/Identity/Identity.Api/Endpoints/GetUserEndpoint.cs` con `RequireAuthorization`, documentado según el contrato (`GetUser`)

**Checkpoint**: T051 pasa

---

## Phase 7: User Story 5 - Consultar los usuarios de una empresa (Priority: P2)

**Goal**: lista paginada de usuarios de cualquier empresa

**Independent Test**: `GET /api/v1/identity/users?company_id=E` con token devuelve como máximo 10 usuarios por correo y `X-Pagination` con los totales (CA09, CA10)

### Tests for User Story 5

- [X] T054 [P] [US5] Escribir `src/services/Identity/Identity.Test/Integration/GetCompanyUsersTests.cs`: CA09 con 12 usuarios (10 en la página 1, 2 en la página 2; `total_count` 12 y `total_pages` 2; orden por correo), empresa sin usuarios → lista vacía con totales 0, página mayor que las existentes → lista vacía con el total real, `page_size` 0, 101 o "abc" → 400, `company_id` faltante, "abc" o 0 → 400, un usuario de la empresa E consulta la F → 200, cada elemento con `role` (`id`, `name`), y CA10 (401 sin token)

### Implementation for User Story 5

- [X] T055 [US5] Crear en `src/services/Identity/Identity.Application/Users/` la query `GetCompanyUsersQuery` (empresa y `PaginationDTO` de `Commons`), su manejador, su validador (`company_id` recibido como texto, entero positivo dentro del rango de `bigint` según data-model.md `User.CompanyId`; 001 R9) y `CompanyUserDTO` (`id`, `email`, `is_active`, `role` con el `RoleDTO` del rol de identificador menor); orden por `User.Email` y después por `User.Id` (001 R3); agregar el método paginado a `IUserRepository` y `UserRepository`
- [X] T056 [US5] Crear el endpoint `GET /api/v1/identity/users` en `src/services/Identity/Identity.Api/Endpoints/GetCompanyUsersEndpoint.cs` con `RequireAuthorization`, que lee y escribe `X-Pagination` con `Commons`, documentado según el contrato (`GetCompanyUsers`), con el encabezado de la petición como texto con ejemplo JSON

**Checkpoint**: T054 pasa

---

## Phase 8: User Story 3 - Renovar el token (Priority: P1)

**Goal**: cambiar un token de renovación por un par nuevo, detectando el reuso

**Independent Test**: renovar devuelve tokens nuevos; volver a usar el mismo token invalida todos los del usuario (CA06, CA07)

### Tests for User Story 3

- [X] T057 [P] [US3] Escribir `src/services/Identity/Identity.Test/Integration/RefreshTokenTests.cs`: CA06 (200 con tokens nuevos; el anterior queda con `RevokedAt`; `CreatedByIp` guardada), CA07 (reusar el anterior → 401 y el más reciente también deja de servir), token vencido (adelantar el reloj 7 días) → 401, token inexistente, vacío o mal formado → 401, usuario desactivado → 401, y dos renovaciones simultáneas con el mismo token → una 200 y otra 401
- [X] T058 [P] [US3] Escribir en `src/services/Identity/Identity.Test/Integration/RefreshTokenStorageTests.cs` que `RefreshTokens.TokenHash` nunca es igual al token entregado y que el token no aparece en ninguna columna

### Implementation for User Story 3

- [X] T059 [US3] Agregar a `IRefreshTokenRepository` y su implementación: buscar por `RefreshToken.TokenHash` con su usuario, invalidar uno con `ExecuteUpdateAsync` condicionado a `RevokedAt IS NULL` (devuelve si afectó la fila), invalidar todos los vigentes de un usuario, y rotar (invalidar y guardar el nuevo) en una transacción (R6)
- [X] T060 [US3] Crear en `src/services/Identity/Identity.Application/Session/` el command `RefreshTokenCommand`, su manejador y `RefreshTokenDTO` (`refresh_token`), con el flujo de R6: inexistente o vencido → `UnauthorizedException`; ya invalidado o actualización sin fila → invalidar todos los del usuario y `UnauthorizedException`; usuario inactivo → `UnauthorizedException`; si no, emitir el par nuevo con `TokensDTO` (depende de T059)
- [X] T061 [US3] Crear el endpoint `POST /api/v1/identity/refresh-token` en `src/services/Identity/Identity.Api/Endpoints/RefreshTokenEndpoint.cs`, público, documentado según el contrato (`RefreshToken`)

**Checkpoint**: T057 y T058 pasan

---

## Phase 9: User Story 4 - Cerrar sesión (Priority: P1)

**Goal**: invalidar todos los tokens del usuario, de acceso y de renovación, de inmediato

**Independent Test**: tras `POST /api/v1/identity/logout`, los tokens de renovación y los de acceso emitidos antes responden 401 (CA08, CA13)

### Tests for User Story 4

- [X] T062 [P] [US4] Escribir `src/services/Identity/Identity.Test/Integration/LogoutTests.cs`: CA08 (dos sesiones; cierre con la A → 204; renovar con la B → 401), CA13 (el token de acceso de B, no vencido, en `GET /roles` → 401), token emitido en el mismo segundo del cierre → 401, nuevo inicio de sesión después del cierre → sus tokens funcionan, cierre sin token → 401, y cierre con un token ya rechazado por un cierre anterior → 401
- [X] T063 [P] [US4] Escribir en `src/services/Identity/Identity.Test/Integration/LogoutAvailabilityTests.cs` que, con la base inaccesible, una petición protegida con token válido responde 503 y no 500 (R7)

### Implementation for User Story 4

- [X] T064 [US4] Agregar a `IUserRepository` y su implementación: leer `User.LoggedOutAt` por identificador, y cerrar sesión (asignar `User.LoggedOutAt` truncado al segundo y poner `RevokedAt` en todos los tokens de renovación vigentes) en una transacción (R7)
- [X] T065 [US4] Crear en `src/services/Identity/Identity.Application/Session/` la query `GetLoggedOutAtQuery` con su manejador, y el command `LogoutCommand` con su manejador (depende de T064)
- [X] T066 [US4] Completar `OnTokenValidated` en `src/services/Identity/Identity.Api/Authentication/JwtAuthenticationExtensions.cs`: consulta `GetLoggedOutAtQuery` con el Mediator y rechaza el token si el usuario no existe o si `iat <= LoggedOutAt` (R7)
- [X] T067 [US4] Crear el endpoint `POST /api/v1/identity/logout` en `src/services/Identity/Identity.Api/Endpoints/LogoutEndpoint.cs` con `RequireAuthorization`, que toma el usuario de `sub` y responde 204, documentado según el contrato (`Logout`)

**Checkpoint**: las siete historias funcionan; T062 y T063 pasan

---

## Phase 10: Gateway y Docker Compose

**Purpose**: publicar Identity a través del Gateway (FR-023), según [contracts/gateway.md](contracts/gateway.md). Puede hacerse en cuanto termine la Phase 3

- [X] T068 Escribir en `src/infrastructure/Gateway.Test/GatewayRoutesTests.cs` las pruebas de las rutas de Identity: `/api/v1/identity/{**resto}` y `/openapi/identity/v1.json` llegan a `identity-api` sin cambios, con `Authorization` y `X-Forwarded-For`; si quien llama envía su propio `X-Forwarded-For: 1.2.3.4`, a `identity-api` le llega solo la IP real de la conexión, sin `1.2.3.4` (R9); y el documento `Identity v1` aparece en Swagger UI y Scalar. Deben fallar
- [X] T069 Agregar a `src/infrastructure/Gateway/appsettings.json` las rutas `identity-v1` (con el transform `{ "X-Forwarded": "Set" }`, para que el Gateway reemplace `X-Forwarded-For` con la IP de la conexión; R9) e `identity-v1-openapi`, el clúster `identity` (`http://identity-api:8080`) y el documento `identity-v1` en `ApiDocuments` (R13) (depende de T068)
- [X] T070 Agregar a `docker-compose.yml` el servicio `identity-api` (sin puertos publicados; variables de R13; `extra_hosts` con `host.docker.internal`; depende de `otel-collector`) y agregar `identity-api` a `depends_on` de `gateway`
- [X] T071 Agregar a `New-EnvFile.ps1` `IDENTITY_CONNECTION_STRING` (con `ConvertTo-ContainerConnection`) e `IDENTITY_TOKEN_SIGNING_KEY`, leídos de los secrets `neterp-identity`

**Checkpoint**: `docker compose up -d --build` levanta `identity-api` y sus endpoints responden solo a través de `https://localhost:8443`

---

## Phase 11: Polish & Cross-Cutting Concerns

**Purpose**: comprobaciones transversales y validación final

- [X] T072 [P] Escribir `src/services/Identity/Identity.Test/Integration/OpenApiContractTests.cs`: el documento generado tiene los siete endpoints y el de salud con sus respuestas, el esquema `Bearer` solo en HU4–HU7, `X-Pagination` como texto con ejemplo JSON, `Accept-Language` en todos y propiedades en snake_case, como en `contracts/identity-api.openapi.yaml`
- [X] T073 [P] Escribir `src/services/Identity/Identity.Test/Integration/LocalizationTests.cs`: los mensajes de 400, 401, 404 y 429 salen en `es-MX` sin `Accept-Language` y en inglés con `en-US` (SC-008, FR-022)
- [X] T074 [P] Escribir `src/services/Identity/Identity.Test/Integration/SensitiveDataTests.cs`: con un `ILoggerProvider` propio de la prueba (`src/services/Identity/Identity.Test/Integration/CapturingLoggerProvider.cs`, registrado en la factory, sin paquetes nuevos) y un `ActivityListener` para las trazas, ninguna entrada de registro ni atributo de traza producidos durante el alta, el inicio de sesión (correcto, fallido y bloqueado) y la renovación contiene la contraseña, los tokens ni el correo (FR-026). Además, las respuestas de HU1 y HU5 a HU7 no contienen la contraseña, su hash ni tokens (SC-006)
- [X] T075 [P] Escribir `src/services/Identity/Identity.Test/Integration/ServiceUnavailableTests.cs`: con la base inaccesible, alta, inicio de sesión, renovación y consultas responden 503 con mensaje traducible (FR-024)
- [X] T076 Ejecutar `dotnet build NetErp.slnx` sin advertencias, y `dotnet test` de `Identity.Test`, `Addresses.Test` y `Gateway.Test`, con las conexiones a la base de pruebas cerradas antes; todas deben pasar
- [X] T077 Ejecutar `graphify update .` para actualizar el grafo del proyecto
- [X] T078 Actualizar `specs/README.md` con la fila de Identity y su estado
- [x] T079 Confirmar con el responsable del proyecto que aplicó en `erp` los [ajustes a la base real](data-model.md#ajustes-a-la-base-real) y cargó los roles. Si pide que se apliquen desde aquí, ejecutar el script solo con su aprobación explícita, porque modifica la base real
- [ ] T080 Recorrer [quickstart.md](quickstart.md) completo, de la sección 1 a la 7, y anotar los resultados (SC-001 a SC-008). Anotar también qué IP registra `LoginAttempts.IpAddress` en local: si es una IP de la red interna de Docker y no la del equipo, la fila "desde otro equipo" del quickstart queda marcada como no verificable en local (R9), y el comportamiento por IP se da por comprobado con T037
- [ ] T081 Aplicar en `src/services/Identity/Identity.Test/` y `src/services/Addresses/Addresses.Test/` la mitigación del código CRR0054 de CodeRush de `CLAUDE.md`. **Decidido por el responsable** (2026-12-25): `await` obligatorio en métodos `async Task`, con la regla activa. Una búsqueda de texto no encontró llamadas sin esperar en ninguno de los dos; falta confirmar en Visual Studio, con CodeRush, que no hay avisos CRR0054 y corregir los que aparezcan

## Phase 12: Correo único en toda la base (cambio del 2026-12-22)

**Purpose**: el correo deja de ser único por empresa y pasa a serlo en toda la base (FR-003); `CompanyId` se mantiene. Sustituye lo que dicen al respecto T012, T027 y T033

- [X] T082 Ajustar las pruebas de `Identity.Test`: `UserConfigurationTests`, `CreateUserValidatorTests`, `CreateUserTests` (CA03 → 400), `GetCompanyUsersTests` y `Schema.sql` (`UQ_Users_Email`)
- [X] T083 Dejar `UQ_Users_Email` solo sobre `Email` en `UserConfiguration` y quitar la empresa de `EmailExistsQuery`, su manejador, `IUserRepository.EmailExistsAsync` y `CreateUserValidator`; ajustar los mensajes (depende de T082)
- [x] T084 Ejecutar las pruebas de `Identity.Test/Integration` con `ConnectionStrings:IdentityTest` configurada (depende de T083)

## Phase 13: Identificador del usuario generado por el API (cambio del 2026-12-22)

**Purpose**: `User.Id` pasa de `int IDENTITY` a UUID generado en el alta (FR-002). Sustituye lo que dicen al respecto T007, T009 a T011 y T051

- [X] T085 Escribir `CreateUserCommandHandlerTests` y ajustar las pruebas y `Schema.sql` al nuevo tipo
- [X] T086 Cambiar a `Guid` `User.Id`, los `UserId`, los DTO, las queries, los repositorios y la lectura de `sub`, y generar el valor en `CreateUserCommandHandler` (depende de T085)
- [x] T087 Comprobar en `erp` que `UserId` es `uniqueidentifier` en `UserRoles`, `LoginAttempts` y `RefreshTokens` ([consulta](data-model.md#ajustes-a-la-base-real))

## Phase 14: Inicio de sesión sin empresa (cambio del 2026-12-27)

**Purpose**: `POST /login` pide solo correo y contraseña (FR-006); la empresa se obtiene del usuario y sigue en el token. Sustituye lo que dicen al respecto las tareas de la Phase 4 (US2). No cambia las tablas

- [X] T088 Ajustar las pruebas de `Identity.Test` (`TestData`, `ApiTestBase`, `LoginTests`, `LoginLockoutTests`, `LocalizationTests`, `ServiceUnavailableTests`) y agregar la prueba de que la empresa sale del usuario y no de la petición. Deben fallar
- [X] T089 Quitar la empresa de `LoginDTO`, `LoginValidator`, `LoginCommandHandler`, `LoginEndpoint` e `IUserRepository.FindByEmailAsync`; ajustar el mensaje `InvalidCredentials` en los dos idiomas (depende de T088)
- [X] T090 Actualizar `contracts/identity-api.openapi.yaml`, `contracts/identity.bruno.json` y las referencias al inicio de sesión de `specs/003-company`
- [X] T091 Ejecutar las pruebas de `Identity.Test`, `Company.Test` y `Gateway.Test` (depende de T089)
- [ ] T092 Reconstruir el contenedor `identity-api` y comprobar CA04 a través del Gateway

## Phase 15: Identificador del usuario en el inicio de sesión (cambio del 2026-12-29)

**Purpose**: la respuesta de `POST /login` incluye `user_id` (FR-006). La de `POST /refresh-token` no cambia. Sustituye lo que dice T043 sobre la respuesta. No cambia las tablas

- [X] T093 Ajustar la prueba de CA04 en `LoginTests` para comprobar `user_id`. Debe fallar
- [X] T094 Crear `LoginResponseDTO` en `Identity.Application/Dto/Responses/` y usarlo en `LoginCommand`, su manejador y `LoginEndpoint`; ajustar `LoginDescription` en los dos idiomas (depende de T093)
- [X] T095 Actualizar `contracts/identity-api.openapi.yaml` y `contracts/identity.bruno.json`
- [X] T096 Ejecutar las pruebas de `Identity.Test` (depende de T094)
- [ ] T097 Reconstruir el contenedor `identity-api` y comprobar CA04 a través del Gateway

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: sin dependencias
- **Foundational (Phase 2)**: depende de Setup; bloquea todas las historias
- **US1 (Phase 3)**: depende de Foundational
- **US2 (Phase 4)**: depende de US1 (necesita usuarios)
- **US7 (Phase 5)**: depende de US2 (necesita tokens); introduce la validación del token
- **US6 y US5 (Phases 6 y 7)**: dependen de US7; independientes entre sí
- **US3 (Phase 8)**: depende de US2; puede hacerse en paralelo con US7, US6 y US5
- **US4 (Phase 9)**: depende de US3 (comprueba la renovación tras el cierre) y de US7 (validación del token)
- **Gateway y Docker Compose (Phase 10)**: depende de Foundational y US1; puede avanzar en paralelo con las historias
- **Polish (Phase 11)**: depende de todas las anteriores

### User Story Dependencies

```text
US1 ──► US2 ──┬──► US7 ──┬──► US6
              │          ├──► US5
              │          └──────────┐
              └──► US3 ─────────────┴──► US4
```

### Within Each User Story

- Las pruebas se escriben primero y deben fallar
- Interfaces de `Domain` antes que repositorios; repositorios antes que commands y queries; estos antes que los endpoints
- La historia termina cuando pasan sus pruebas

### Parallel Opportunities

- Phase 2: las cinco entidades (T007 a T011), `MutableTimeProvider` (T015), las excepciones de `Commons` (T017), las pruebas de arranque y salud (T019, T020), los recursos (T021) y `TokenSettings` (T022)
- US2: `LockoutPolicy`, `AccessTokenIssuer` y `RefreshTokenGenerator` (T038 a T040)
- Tras US7: US6 y US5 en paralelo; US3 en paralelo con ellas
- Phase 10 en paralelo con las historias desde el fin de US1
- Phase 11: T072 a T075

---

## Parallel Example: User Story 2

```bash
# Pruebas primero, en paralelo:
Task: "LockoutPolicyTests en src/services/Identity/Identity.Test/Unit/LockoutPolicyTests.cs"
Task: "LoginTests en src/services/Identity/Identity.Test/Integration/LoginTests.cs"
Task: "LoginLockoutTests en src/services/Identity/Identity.Test/Integration/LoginLockoutTests.cs"

# Piezas independientes, en paralelo:
Task: "LockoutPolicy en src/services/Identity/Identity.Application/Session/LockoutPolicy.cs"
Task: "AccessTokenIssuer en src/services/Identity/Identity.Infrastructure/Security/AccessTokenIssuer.cs"
Task: "RefreshTokenGenerator en src/services/Identity/Identity.Infrastructure/Security/RefreshTokenGenerator.cs"
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Phase 1 y Phase 2
2. Phase 3 (US1): alta de usuarios
3. **Validar**: CA01 a CA03 llamando al endpoint
4. Para tener algo útil de punta a punta, seguir con US2 (inicio de sesión): con US1 y US2 ya se emiten tokens

### Incremental Delivery

1. Base → salud del servicio
2. US1 → alta de usuarios
3. US2 → tokens y bloqueo
4. US7, US6 y US5 → consultas protegidas
5. US3 y US4 → ciclo completo de sesión
6. Gateway, Docker Compose y quickstart

---

## Notes

- [P] = archivos distintos y sin dependencias pendientes
- Cada historia se puede comprobar por separado al terminar su fase
- Confirmar en git al terminar cada tarea o grupo lógico
- T079 modifica la base real: no se ejecuta sin aprobación explícita
