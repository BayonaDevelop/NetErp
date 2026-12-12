# Implementation Plan: Addresses (API de Direcciones)

**Branch**: `001-addresses` | **Date**: 2026-12-10 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/001-addresses/spec.md`

## Summary

API con nueve endpoints: siete consultas de la jerarquía geográfica, el alta de direcciones y la consulta de una dirección. Lee y escribe en las tablas existentes del esquema `addresses`, sin modificar su estructura.

Por ser la primera spec, también crea la base común de NetErp: la solución, `Commons` (Mediator propio, idiomas, errores, endpoints, registro de servicios y telemetría), el `Gateway` y Docker Compose. Los endpoints usan la base versionada `/api/v1/addresses/` y solo son accesibles a través del Gateway y por HTTPS.

## Technical Context

**Language/Version**: C# con .NET 11 (SDK 11.0.100)

**Primary Dependencies**: ASP.NET Core (minimal APIs), EF Core 11.0.1, FluentValidation 12.2.0, YARP 2.3.0, OpenTelemetry 1.21.0, Swagger UI y Scalar en el Gateway. Lista completa en [research.md, R1](research.md#r1-versiones-de-los-paquetes)

**Storage**: SQL Server 2025 existente, base `erp`, esquema `addresses`; sin migraciones

**Testing**: NUnit 5, `WebApplicationFactory` y la base externa de pruebas `erp-test`

**Target Platform**: contenedores Linux con Docker Compose; desarrollo en Windows con Visual Studio 2026

**Project Type**: microservicio web detrás de un Gateway

**Performance Goals**: menos de 1 segundo en el 95 % de 20 llamadas por endpoint (SC-006)

**Constraints**: sin cambios en las tablas; alta atómica; Api sin puertos publicados; mensajes traducibles; JSON en snake_case; de los secrets de usuario, las pruebas solo leen `ConnectionStrings:AddressesTest` y el nombre de la base de `ConnectionStrings:Addresses`, para no usarla ([R15](research.md#r15-pruebas))

**Scale/Scope**: 9 endpoints y 8 tablas; la mayor tiene 4,711 registros

No quedan puntos por aclarar.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principio | Antes de investigar | Después del diseño |
| :--- | :--- | :--- |
| I. Simplicidad | Cumple con excepciones justificadas en [Complexity Tracking](#complexity-tracking) | Igual. Sin reintentos, caché ni índices nuevos |
| II. Idioma y mercado | Cumple: textos en `.resx`, `es-MX` por defecto | Cumple. Esta spec no maneja importes, así que la moneda no aplica |
| III. Cero alcance fantasma | Cumple: el Gateway está en FR-027 y la telemetría, que llevan todas las specs en su Api, en FR-028 | Cumple. El idioma `en-US` existe solo para poder comprobar FR-024 |
| IV. Verificable sin leer código | Cumple | Cumple: [quickstart.md](quickstart.md). La jerarquía incompleta se comprueba con datos de prueba, como acepta la spec |
| V. Datos con respeto | Cumple: solo se piden los datos de la dirección | Cumple. Las direcciones no se escriben en los registros de telemetría |
| VI. Secrets | Cumple: `ConnectionStrings:Addresses`, en los secrets que comparten Application y Api | Cumple. La spec muestra el formato sin usuario ni contraseña. El diseño agregó la contraseña del certificado del Gateway (`KerstelPassword`), que se genera al azar en cada equipo, y se declaró en la spec |

**Resultado**: pasa. Las excepciones están justificadas.

## Project Structure

### Documentation (this feature)

```text
specs/001-addresses/
├── spec.md
├── plan.md              # Este archivo
├── research.md          # Decisiones técnicas
├── data-model.md        # Entidades, validaciones y flujo del alta
├── quickstart.md        # Guía de validación
├── contracts/
│   ├── addresses-api.openapi.yaml
│   └── gateway.md
├── checklists/
│   └── requirements.md
└── tasks.md             # Lo crea /speckit-tasks
```

### Source Code (repository root)

```text
NetErp.slnx
Directory.Build.props            # .NET 11, nullable, implicit usings
Directory.Packages.props         # Versiones de los paquetes
.editorconfig                    # Sangría de 2 espacios y salto de línea final
.dockerignore
docker-compose.dcproj
docker-compose.yml
New-EnvFile.ps1                  # Genera el .env a partir de los secrets de usuario

config/
└── otel-collector/config.yaml

src/
├── infrastructure/
│   ├── config/certs/            # certificado.pfx del Gateway (fuera del repositorio)
│   ├── Commons/
│   │   ├── Mediator/
│   │   ├── I18n/
│   │   ├── Resources/           # CommonMessages.resx y CommonMessages.en-US.resx
│   │   ├── ExceptionHandlers/
│   │   ├── EndPoints/           # IEndpoint, ValidationFilter<T>, PaginationDTO
│   │   ├── AppServices/
│   │   └── Observability/
│   ├── Gateway/
│   └── Gateway.Test/
└── services/
    └── Addresses/
        ├── Addresses.Domain/
        │   ├── Entities/
        │   └── Repositories/
        ├── Addresses.Application/
        │   ├── Catalogs/            # Queries, manejadores, validadores y DTO de HU1 a HU7
        │   ├── AddressManagement/   # Command de HU8 y query de HU9
        │   └── Resources/           # AddressesMessages.resx y AddressesMessages.en-US.resx
        ├── Addresses.Infrastructure/
        │   ├── Persistence/         # AddressesDbContext y configuración de entidades
        │   └── Repositories/
        ├── Addresses.Api/
        │   ├── Endpoints/           # Un archivo por historia
        │   ├── Program.cs
        │   └── Dockerfile
        └── Addresses.Test/
            ├── Unit/
            └── Integration/         # Endpoints contra SQL Server desechable
```

**Structure Decision**: la que define `CLAUDE.md`: un directorio por spec en `src/services`, los proyectos compartidos en `src/infrastructure` y el proyecto `docker-compose` en la raíz. El detalle está en [R17](research.md#r17-estructura-de-directorios).

**Referencias**: `Application` → `Domain`, `Commons`; `Infrastructure` → `Application`, `Commons`; `Api` → `Infrastructure`; `Gateway` → `Commons`; `Addresses.Test` → `Api`; `Gateway.Test` → `Gateway`.

**Secrets**: `Addresses.Application` y `Addresses.Api` comparten el `UserSecretsId` `neterp-addresses` ([R16](research.md#r16-registro-de-servicios-en-commons)). `Gateway` usa `neterp-gateway`, donde se guarda `KerstelPassword` ([R12](research.md#r12-gateway)).

**Nombres que requieren cuidado**: `Address` no puede usarse como segmento de espacio de nombres, porque ocultaría a la entidad `Address`. Por eso el directorio se llama `AddressManagement`.

## Phases

| Fase | Contenido | Historias |
| :--- | :--- | :--- |
| 1. Base | Solución, `Commons`, entidades, `DbContext` y SQL Server de pruebas | — |
| 2. Primer recorrido completo | Países, Gateway y Docker Compose | HU1 |
| 3. Catálogos | Estados, municipios, localidades, colonias, calles y, al final, tipos de asentamiento | HU2 a HU4, HU6, HU7 y HU5 |
| 4. Direcciones | Alta y consulta | HU8, HU9 |
| 5. Validación | [quickstart.md](quickstart.md) completo | Todas |
| 6. Nombres en la consulta de una dirección (2026-12-11) | Nombres de calles, colonia y tipo de asentamiento en `GET /{id}`, en la misma consulta ([R8](research.md#r8-jerarquía-incompleta)). Sin cambios en las tablas, el alta, los paquetes ni los proyectos; la verificación de la constitución no cambia | HU9 |

Cada historia sigue TDD: primero la prueba que falla. `Commons` no lleva pruebas propias, por decisión del responsable: lo comprueban las pruebas de los proyectos que lo usan ([R15](research.md#r15-pruebas)).

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| Cinco proyectos por spec, con interfaces de repositorio | Estructura obligatoria de `CLAUDE.md` | Un solo proyecto por servicio sería más simple, pero no cumple las reglas del proyecto |
| Mediator propio con comportamientos | `CLAUDE.md` exige CQRS con Mediator propio | Llamar directamente a los servicios no cumple esa regla; MediatR está excluido |
| `CommandValidationExceptionHandler` y `QueryValidationExceptionHandler` solo dejan pasar la excepción | `CLAUDE.md` los define y el responsable decidió conservarlos | Omitirlos da el mismo resultado con menos código, pero contradice esa decisión |
| `Commons` con todos sus módulos desde la primera spec | Addresses usa cada uno: errores, idiomas, paginación, registro y telemetría | Ponerlos en Addresses obligaría a moverlos con la segunda spec |
| Comparación con `OrdinalIgnoreCase` en el alta | FR-013 exige ignorar mayúsculas entre lo creado en la misma petición | `Ordinal`, la regla general, crearía calles duplicadas |
| Transacción explícita en el alta ([R7](research.md#r7-alta-atómica)) | Decisión del responsable: un solo método hace todas las inserciones y la transacción queda visible en el código | Una única llamada a `SaveChangesAsync` ya sería atómica, pero de forma implícita |
| Base de pruebas en SQL Server (`erp-test`) | Los acentos, la intercalación y la atomicidad dependen de SQL Server | Un proveedor en memoria no los reproduce; la base real no debe alterarse |
