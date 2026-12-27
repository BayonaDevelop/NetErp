# Implementation Plan: Company (Alta de empresas)

**Branch**: `003-company` | **Date**: 2026-12-25 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/003-company/spec.md` y las consideraciones técnicas del responsable del 2026-12-25 (SAGA, Azure Service Bus, Wolverine y MassTransit intercambiables, tablas genéricas en el esquema `messaging`)

## Summary

Nuevo microservicio con un endpoint público, `POST /api/v1/company`, que da de alta una empresa con su dirección y su usuario administrador. Más su endpoint de salud.

Company coordina a Addresses e Identity con una **saga orquestada**: los tres servicios se comunican solo por mensajes de Azure Service Bus, sin llamadas HTTP entre ellos. Si un paso falla, Company borra la empresa y ordena la compensación en una sola transacción, y la reintenta hasta completarla. El endpoint responde cuando la saga termina o cuando la reversión queda guardada, sin esperar a que se complete.

La mensajería va en `Commons`, con dos implementaciones intercambiables, Wolverine y MassTransit, que usan los mismos mensajes y las mismas colas. Un secret elige cuál usa cada servicio.

## Technical Context

**Language/Version**: C# con .NET 11 (SDK 11.0.100)

**Primary Dependencies**: las de Addresses e Identity más WolverineFx 7.4.3 y MassTransit 8.5.13 con sus paquetes de Azure Service Bus y EF Core ([R1](research.md#r1-paquetes-nuevos))

**Storage**: SQL Server, base `erp`: esquemas `business` y `sat` (Company) y `messaging` (mensajería, común a las specs). Sin migraciones: el responsable aplica [tax-regimes.sql](sql/tax-regimes.sql) y [messaging.sql](sql/messaging.sql)

**Testing**: NUnit, `WebApplicationFactory` y la base externa de `ConnectionStrings:CompanyTest`; las pruebas con mensajes reales usan el emulador de Docker Compose ([R12](research.md#r12-pruebas))

**Target Platform**: contenedores Linux con Docker Compose; desarrollo en Windows con Visual Studio 2026

**Project Type**: microservicio web detrás del Gateway, con mensajería asíncrona

**Performance Goals**: alta en menos de 3 segundos en el 95 % de 20 llamadas (SC-006)

**Constraints**: la contraseña nunca se guarda ni pasa por el outbox; ningún dato personal en la telemetría; JSON en snake_case; mensajes traducibles; Api sin puertos publicados

**Scale/Scope**: 1 endpoint más el de salud, 2 tablas propias, 10 mensajes, 3 servicios

No quedan puntos por aclarar.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principio | Antes de investigar | Después del diseño |
| :--- | :--- | :--- |
| I. Simplicidad | Cumple con excepciones pedidas por el responsable, en [Complexity Tracking](#complexity-tracking) | Igual. La lógica de la saga se escribe una sola vez; cada librería solo transporta mensajes |
| II. Idioma y mercado | Cumple: `es-MX` por defecto | Cumple. El idioma de la petición viaja en cada mensaje, para que Addresses e Identity traduzcan sus errores. Sin importes: la moneda no aplica |
| III. Cero alcance fantasma | Cumple: solo el alta de HU1 a HU5 | Cumple. Las tablas genéricas las pidió el responsable; no se crea nada para specs que aún no existen |
| IV. Verificable sin leer código | Cumple | Cumple: [quickstart.md](quickstart.md). Los fallos se provocan deteniendo un contenedor |
| V. Datos con respeto | Cumple | Cumple. La contraseña viaja en un solo mensaje, con 30 segundos de vida, y no se guarda. Los datos de la saga se borran al terminar ([R7](research.md#r7-contraseña-y-datos-personales)) |
| VI. Secrets | Cumple | Cumple. Secrets nuevos declarados en la spec |

**Resultado**: pasa. Las excepciones están justificadas.

## Project Structure

### Documentation (this feature)

```text
specs/003-company/
├── spec.md
├── plan.md              # Este archivo
├── research.md          # Decisiones técnicas
├── data-model.md        # Entidades, validaciones y estados de la saga
├── quickstart.md        # Guía de validación
├── contracts/
│   ├── company-api.openapi.yaml
│   ├── messages.md      # Mensajes y colas
│   └── gateway.md
├── sql/
│   ├── tax-regimes.sql  # Catálogo del SAT
│   └── messaging.sql    # Wolverine, MassTransit y sagas
├── checklists/
│   └── requirements.md
└── tasks.md
```

### Source Code (repository root)

```text
Directory.Packages.props            # + paquetes de R1
docker-compose.yml                  # + azure-service-bus y company-api
New-EnvFile.ps1                     # + variables de Company y de mensajería
config/azure-service-bus/Config.json

src/
├── infrastructure/
│   ├── Commons/
│   │   ├── AppServices/            # + RegistrationOfMessaging; salud limitada a self y database
│   │   ├── Messaging/
│   │   │   ├── Contracts/          # Solo tipos de uso general y MessageNameAttribute
│   │   │   ├── Sagas/              # SagaInstance, SagaOperation y su configuración de EF Core
│   │   │   ├── MassTransit/        # Consumidor, emisor, outbox y registro
│   │   │   ├── Wolverine/          # Manejador, emisor, outbox y registro
│   │   │   └── *.cs                # Interfaces, MessagingSettings, QueueNames
│   │   └── Observability/          # + fuentes de Wolverine y MassTransit
│   ├── Gateway/                    # + rutas y documento de Company
│   └── Gateway.Test/
└── services/
    ├── Addresses/                  # + RegisterAddress y ReleaseAddress por mensaje
    ├── Identity/                   # + ValidateUser, RegisterUser y ReleaseUser por mensaje
    └── Company/
        ├── Company.Domain/
        │   ├── Entities/           # Company, TaxRegime
        │   └── Repositories/
        ├── Company.Application/
        │   ├── Contracts/          # Copia propia de los 10 mensajes
        │   ├── Registration/       # Command, validador y DTO del alta
        │   ├── Registration/Saga/  # Estado, transiciones y manejadores de respuestas
        │   └── Resources/          # CompanyMessages.resx y .en-US.resx
        ├── Company.Infrastructure/
        │   ├── Persistence/        # CompanyDbContext y configuración de entidades
        │   ├── Repositories/
        │   └── Saga/               # Almacén y servicio de recuperación
        ├── Company.Api/
        │   ├── Endpoints/
        │   ├── Program.cs
        │   └── Dockerfile
        └── Company.Test/
            ├── Unit/
            └── Integration/        # Contra la base de CompanyTest, sin bus
                └── Broker/         # Contra el emulador
```

**Structure Decision**: la de `CLAUDE.md`: un directorio por spec en `src/services`. Los contratos de los mensajes van en `Contracts`, dentro del proyecto `Application` de su spec, y Company tiene su propia copia; en `Commons` solo quedan los de uso general ([R4](research.md#r4-interoperabilidad-entre-wolverine-y-masstransit)).

**Referencias**: `Company.Application` → `Company.Domain`, `Commons`; `Company.Infrastructure` → `Company.Application`, `Commons`; `Company.Api` → `Company.Infrastructure`; `Company.Test` → `Company.Api`, `Addresses.Application`, `Identity.Application`. Solo las pruebas hacen referencia a los otros servicios, para comparar los contratos y simular a los participantes.

**Secrets**: `Company.Application` y `Company.Api` comparten el `UserSecretsId` `neterp-company` ([R11](research.md#r11-secrets-y-docker-compose)).

**Nombre que requiere cuidado**: dentro de los proyectos de la spec, `Company` es el espacio de nombres raíz y también la entidad. Los archivos que usan la entidad declaran `using CompanyEntity = Company.Domain.Entities.Company;`.

## Phases

| Fase | Contenido | Historias |
| :--- | :--- | :--- |
| 1. Preparación | Paquetes, proyectos, secrets y emulador en Docker Compose | — |
| 2. Mensajería | Contratos, `Messaging` en `Commons` con las dos librerías, tablas de sagas y pruebas de interoperabilidad | — |
| 3. Validación de la empresa | Entidades, validador y endpoint | HU1 |
| 4. Validación del usuario | `ValidateUser` en Identity y su espera en Company | HU2 |
| 5. Dirección | `RegisterAddress` y `ReleaseAddress` en Addresses | HU3 |
| 6. Empresa | Guardado, compensación y recuperación | HU4 |
| 7. Administrador | `RegisterUser` y `ReleaseUser` en Identity; alta completa | HU5 |
| 8. Validación | Gateway, Docker Compose y [quickstart.md](quickstart.md) con las dos librerías | Todas |

Cada historia sigue TDD: primero la prueba que falla. Al aprobar este plan se actualiza `CLAUDE.md`: stack (Azure Service Bus, WolverineFx, MassTransit) y directorio `Messaging` de `Commons`.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| Saga con mensajes para un alta síncrona | Lo pide el responsable (consideración 1) | Llamadas HTTP y compensación en memoria son más simples, pero una caída a mitad del alta dejaría datos sin revertir |
| Dos librerías de mensajería intercambiables | Lo pide el responsable (consideración 3) | Con una bastaría. El costo se limita a cuatro clases por librería en `Commons` |
| Interfaces propias de mensajería en `Commons` | Sin ellas, la saga se escribiría dos veces, una por librería | Usar las sagas nativas de cada una duplica la lógica y da estados incompatibles al cambiar de librería |
| Tablas `SagaInstances` y `SagaOperations` | La compensación debe sobrevivir a una caída, y cada participante debe reconocer un mensaje repetido o fuera de orden | El outbox de las librerías garantiza el envío, no el resultado |
| `Messaging:QueuePrefix` | Las pruebas usarían las mismas colas que los contenedores y se quitarían mensajes entre sí | Exigir que Docker Compose esté detenido es frágil |
