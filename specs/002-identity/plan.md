# Implementation Plan: Identity (API de Identidad y Seguridad)

**Branch**: `002-identity` | **Date**: 2026-12-20 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/002-identity/spec.md`

## Summary

Nuevo microservicio con siete endpoints: alta de usuarios (pública), inicio de sesión con token JWT y bloqueo tras 3 fallos, renovación de tokens con detección de reuso, cierre de sesión con rechazo inmediato de los tokens anteriores, y consultas de usuarios de una empresa, de un usuario y de roles (protegidas). Más su endpoint de salud.

Usa las tablas del esquema `sec`, con dos ajustes en `[sec].[Users]` (`CompanyId` no cambia) acordados en la spec. Reutiliza la base que creó Addresses (`Commons`, Gateway y Docker Compose); a `Commons` le agrega dos excepciones (401 y 429) y el registro del endpoint de salud.

## Technical Context

**Language/Version**: C# con .NET 11 (SDK 11.0.100)

**Primary Dependencies**: las de Addresses ([001 R1](../001-addresses/research.md#r1-versiones-de-los-paquetes)) más `Microsoft.AspNetCore.Authentication.JwtBearer`, `Microsoft.Extensions.Identity.Core` y `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore`, todos 11.0.1 ([R1](research.md#r1-paquetes-nuevos))

**Storage**: SQL Server, base `erp`, esquema `sec`; sin migraciones. Los ajustes de `[sec].[Users]` los aplica el responsable con el script de [data-model.md](data-model.md#ajustes-a-la-base-real)

**Testing**: NUnit, `WebApplicationFactory` y la base externa de `ConnectionStrings:IdentityTest`; reloj sustituible (`TimeProvider`) para el bloqueo y el vencimiento

**Target Platform**: contenedores Linux con Docker Compose; desarrollo en Windows con Visual Studio 2026

**Project Type**: microservicio web detrás del Gateway

**Performance Goals**: menos de 1 segundo en el 95 % de 20 llamadas por endpoint (SC-007). El hash de contraseña (PBKDF2, 100,000 iteraciones) cuesta decenas de milisegundos

**Constraints**: contraseñas y tokens de renovación solo como hash; ningún secreto ni dato personal en la telemetría; JSON en snake_case; mensajes traducibles; Api sin puertos publicados

**Scale/Scope**: 7 endpoints más el de salud, 5 tablas

No quedan puntos por aclarar.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principio | Antes de investigar | Después del diseño |
| :--- | :--- | :--- |
| I. Simplicidad | Cumple con excepciones justificadas en [Complexity Tracking](#complexity-tracking) | Igual. Clave simétrica en lugar de JWKS; sin servidor OAuth, caché ni lista negra de tokens |
| II. Idioma y mercado | Cumple: `es-MX` por defecto, textos en `.resx` | Cumple. Mensajes nuevos de 401 y 429 en `CommonMessages`; los propios en `IdentityMessages`. Sin importes: la moneda no aplica |
| III. Cero alcance fantasma | Cumple: los siete endpoints son HU1–HU7; salud en FR-025 | Cumple. Proteger otros servicios y agregar salud a Addresses quedan fuera ([R12](research.md#r12-endpoint-de-salud)) |
| IV. Verificable sin leer código | Cumple | Cumple: [quickstart.md](quickstart.md). El bloqueo de 10 minutos se comprueba esperando; en las pruebas automáticas, adelantando el reloj |
| V. Datos con respeto | Cumple: solo correo, contraseña, empresa y rol | Cumple. Contraseñas con PBKDF2, tokens de renovación con SHA-256; el token de acceso no lleva el correo; la telemetría no registra correos |
| VI. Secrets | Cumple: `ConnectionStrings:Identity`, `IdentityTest` y `TokenSigningKey` declarados en la spec | Cumple. Los tres en `neterp-identity`; en contenedores, desde el `.env` generado |

**Resultado**: pasa. Las excepciones están justificadas.

## Project Structure

### Documentation (this feature)

```text
specs/002-identity/
├── spec.md
├── plan.md              # Este archivo
├── research.md          # Decisiones técnicas
├── data-model.md        # Entidades, validaciones, estados y ajustes a la base
├── quickstart.md        # Guía de validación
├── contracts/
│   ├── identity-api.openapi.yaml
│   └── gateway.md
├── checklists/
│   └── requirements.md
└── tasks.md             # Lo crea /speckit-tasks
```

### Source Code (repository root)

```text
Directory.Packages.props            # + 3 paquetes (R1)
docker-compose.yml                  # + identity-api; gateway depende de él
New-EnvFile.ps1                     # + IDENTITY_CONNECTION_STRING e IDENTITY_TOKEN_SIGNING_KEY

src/
├── infrastructure/
│   ├── Commons/
│   │   ├── ExceptionHandlers/      # + UnauthorizedException (401), TooManyRequestsException (429)
│   │   ├── AppServices/            # + RegistrationOfHealthChecks; OpenApi con ejemplos 401 y 429
│   │   └── Resources/              # + mensajes 401, 429 y salud
│   ├── Gateway/                    # appsettings.json: rutas y documento de Identity
│   └── Gateway.Test/               # + pruebas de las rutas de Identity
└── services/
    └── Identity/
        ├── Identity.Domain/
        │   ├── Entities/           # User, Role, UserRole, LoginAttempt, RefreshToken
        │   └── Repositories/       # Interfaces
        ├── Identity.Application/
        │   ├── Users/              # Command de HU1; queries de HU5 y HU6
        │   ├── Session/            # Commands de HU2, HU3 y HU4; query de LoggedOutAt
        │   ├── Roles/              # Query de HU7
        │   ├── Security/           # Interfaces: emisor de tokens, hash de contraseñas, TokenSettings
        │   └── Resources/          # IdentityMessages.resx y .en-US.resx
        ├── Identity.Infrastructure/
        │   ├── Persistence/        # IdentityDbContext y configuración de entidades
        │   ├── Repositories/
        │   └── Security/           # JWT, PasswordHashService, generador de tokens de renovación
        ├── Identity.Api/
        │   ├── Endpoints/          # Un archivo por historia
        │   ├── Authentication/     # Configuración de JwtBearer (OnTokenValidated, OnChallenge)
        │   ├── Security/           # ClientAddressAccessor (lee la IP corregida por UseForwardedHeaders)
        │   ├── Program.cs
        │   └── Dockerfile
        └── Identity.Test/
            ├── Unit/
            └── Integration/        # Endpoints contra la base de IdentityTest
```

**Structure Decision**: la de `CLAUDE.md` y [001 R17](../001-addresses/research.md#r17-estructura-de-directorios): un directorio por spec en `src/services`.

**Referencias**: `Identity.Application` → `Identity.Domain`, `Commons`; `Identity.Infrastructure` → `Identity.Application`, `Commons`; `Identity.Api` → `Identity.Infrastructure`; `Identity.Test` → `Identity.Api`. Todos registrados en `NetErp.slnx`, bajo `/src/services/Identity/`.

**Secrets**: `Identity.Application` e `Identity.Api` comparten el `UserSecretsId` `neterp-identity` ([R15](research.md#r15-secrets)).

**Nombres que requieren cuidado**: `Identity` coincide con el espacio de nombres `System.Security.Principal.IIdentity` y con `Microsoft.AspNetCore.Identity`. Este último se usa por `PasswordHasher<T>`, solo en `Identity.Infrastructure/Security`; ahí se importa con un alias si hay ambigüedad.

## Phases

| Fase | Contenido | Historias |
| :--- | :--- | :--- |
| 1. Base | Proyectos de la spec, entidades, `DbContext`, `[SetUpFixture]` con el esquema `sec`, `TimeProvider`, secrets y validación de `TokenTimeOut` y `TokenSigningKey` | — |
| 2. Commons | `UnauthorizedException`, `TooManyRequestsException`, `RegistrationOfHealthChecks` y sus mensajes; endpoint de salud de Identity | FR-024, FR-025 |
| 3. Alta e inicio de sesión | Alta, emisión de JWT, intentos y bloqueo; Gateway y Docker Compose | HU1, HU2 |
| 4. Endpoints protegidos | JwtBearer con `OnTokenValidated` y `OnChallenge`; roles, usuario y usuarios de una empresa | HU7, HU6, HU5 |
| 5. Ciclo de sesión | Renovación con detección de reuso y cierre de sesión con rechazo inmediato | HU3, HU4 |
| 6. Validación | [quickstart.md](quickstart.md) completo | Todas |

Cada historia sigue TDD: primero la prueba que falla. Al aprobar este plan se actualiza `CLAUDE.md`: stack (JwtBearer, Identity.Core y HealthChecks.EntityFrameworkCore) y lista de `Commons` (las dos excepciones nuevas).

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| Una consulta a la base en cada petición protegida (`LoggedOutAt`) | Aclaración del 2026-12-20: tras el cierre, los tokens de acceso se rechazan de inmediato | Dejar que venzan solos (máximo `TokenTimeOut`) es más simple, pero el responsable lo descartó |
| Cambios en `[sec].[Users]` (índice único y `LoggedOutAt`; `CompanyId` no cambia) | El correo es único por empresa y el cierre necesita una fecha por usuario | Mantener la tabla como está contradice CA2 y la aclaración sobre el cierre |
| Cálculo del bloqueo a partir de `LoginAttempts` ([R8](research.md#r8-bloqueo-por-intentos-fallidos)) | FR-010 pide 10 minutos exactos desde el tercer fallo, también para cuentas inexistentes | Un contador en `Users` no cubre cuentas inexistentes y agrega otra columna |
| `UseForwardedHeaders` en el Api | Sin él, la IP registrada sería la del Gateway (FR-011) | — |
| Dos excepciones y el endpoint de salud nuevos en `Commons` | `CLAUDE.md` prohíbe que una spec defina su manejo de errores y exige el endpoint de salud compartido | Ponerlos en Identity contradice esas reglas |
| Hash de contraseña con una cuenta inexistente | Evita revelar por el tiempo de respuesta qué cuentas existen (FR-012) | Responder de inmediato es más simple, pero filtra información |
