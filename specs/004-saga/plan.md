# Implementation Plan: Saga (módulo independiente de transacciones distribuidas)

**Branch**: `004-saga` | **Date**: 2026-12-27 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/004-saga/spec.md`

## Summary

Un proyecto compartido nuevo, `src/infrastructure/Saga`, recibe toda la mensajería que hoy está en `Commons` y los mecanismos de saga de Company que no dependen de su negocio. `Commons` y el Gateway dejan de cargar Wolverine y MassTransit. Los proyectos `Application` de Addresses, Identity y Company se reorganizan por tipo de componente, con una regla en `CLAUDE.md`.

Es un cambio de organización: endpoints, mensajes, colas, tablas y configuración quedan iguales. Las pruebas actuales lo comprueban después de cada fase.

## Technical Context

**Language/Version**: C# con .NET 11 (SDK 11.0.100)

**Primary Dependencies**: las actuales; WolverineFx 7.4.3 y MassTransit 8.5.13 pasan de `Commons` a `Saga` ([R2](research.md#r2-paquetes)). Ninguna nueva

**Storage**: SQL Server, sin cambios ni scripts. Las sagas y los mensajes pendientes siguen siendo válidos ([R5](research.md#r5-sagas-y-mensajes-en-curso-al-desplegar))

**Testing**: NUnit, con las pruebas actuales de los tres servicios y del Gateway, el emulador de Azure Service Bus y las bases de `ConnectionStrings:[spec]Test` ([R11](research.md#r11-pruebas))

**Target Platform**: contenedores Linux con Docker Compose; desarrollo en Windows con Visual Studio 2026

**Project Type**: librería compartida y reorganización de tres microservicios

**Performance Goals**: los mismos de las specs 001 a 003

**Constraints**: nada visible cambia para quien llama a los endpoints ni entre servicios; versiones nuevas y anteriores deben entenderse

**Scale/Scope**: 1 proyecto nuevo; se mueven unas 35 clases de `Commons` y 8 de Company; se reorganizan 3 proyectos `Application`

No quedan puntos por aclarar.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principio | Antes de investigar | Después del diseño |
| :--- | :--- | :--- |
| I. Simplicidad | Cumple con dos excepciones pedidas por el responsable, en [Complexity Tracking](#complexity-tracking) | Igual. Solo se generaliza lo que Company ya usa; los reintentos con espera creciente se quedan en Company ([R9](research.md#r9-mecanismos-generales-de-una-saga)) |
| II. Idioma y mercado | Cumple: ningún texto cambia | Cumple. Dos textos se mueven con su traducción ([R7](research.md#r7-textos-de-la-configuración-de-mensajería)) |
| III. Cero alcance fantasma | Cumple: sin funciones nuevas | Cumple |
| IV. Verificable sin leer código | Cumple: SC-001 y SC-002 se comprueban con endpoints | Cumple. La organización de los proyectos se comprueba aparte, con CO-001 a CO-004, que no son criterios de éxito ([quickstart.md](quickstart.md)) |
| V. Datos con respeto | Cumple | Cumple. El aviso de reversión atascada sigue registrando solo identificadores |
| VI. Secrets | Cumple: ni nuevos ni cambiados | Cumple |

**Resultado**: pasa. Las excepciones están justificadas.

## Project Structure

### Documentation (this feature)

```text
specs/004-saga/
├── spec.md
├── plan.md              # Este archivo
├── research.md          # Decisiones técnicas
├── data-model.md        # Piezas generales de una saga y destino de cada clase
├── quickstart.md        # Guía de validación
├── contracts/
│   └── saga-module.md   # Lo que Saga ofrece y lo que no cambia
├── scripts/
│   └── Save-Responses.ps1  # Respuestas de referencia
├── checklists/
│   └── requirements.md
├── tasks.md
└── validacion.md        # Resultados; se crea al implementar
```

No hay archivo de Bruno: la spec no tiene endpoints. Los de las otras specs se revisan al implementar, como pide `CLAUDE.md`, y no deben cambiar.

### Source Code (repository root)

```text
NetErp.slnx                         # + Saga
.editorconfig                       # CRR0038: + Saga
CLAUDE.md                           # Regla de Application; mensajería en Saga

src/
├── infrastructure/
│   ├── Commons/                    # - Messaging/, - MessagingServicesExtensions, - 8 paquetes, - 2 textos
│   ├── Saga/                       # NUEVO → Commons
│   │   ├── AppServices/            # RegistrationOfMessaging, …OrchestratorMessaging, …MessageHandlers, …Saga
│   │   ├── Contracts/              # Contratos de uso general
│   │   ├── Messaging/              # Interfaces, configuración y nombres de colas
│   │   │   ├── MassTransit/
│   │   │   └── Wolverine/
│   │   ├── Orchestration/          # Quien dirige: estado, almacén, espera, recuperación y fallos
│   │   ├── Participation/          # Quien participa: operaciones hechas
│   │   └── Resources/              # SagaMessages.resx y .en-US.resx
│   ├── Gateway/                    # Sin cambios
│   └── Gateway.Test/               # Sin cambios
└── services/
    ├── Addresses/
    ├── Identity/
    └── Company/
        ├── [spec].Application/     # → + Saga
        │   ├── Commands/
        │   ├── Queries/
        │   ├── Validators/
        │   ├── Dto/
        │   │   ├── Requests/
        │   │   └── Responses/
        │   ├── Contracts/          # Sin cambios
        │   ├── Resources/          # Sin cambios
        │   ├── MessageHandlers/
        │   ├── Saga/               # Solo Company
        │   ├── Security/           # Solo Identity
        │   └── Common/
        ├── [spec].Infrastructure/  # → + Saga. En Company, Saga/ conserva solo CompanyRegistrationStore
        ├── [spec].Api/             # using y registro en Program.cs
        └── [spec].Test/            # using, BusNamespaces y tipos genéricos
```

El destino de cada clase está en [data-model.md](data-model.md#destino-de-cada-clase-de-application).

**Structure Decision**: `Saga` es una librería compartida junto a `Commons`, no un servicio: sin `Api`, contenedor ni rutas en el Gateway.

**Referencias**: `Saga` → `Commons`; `Application` e `Infrastructure` de los tres servicios → `Saga`, además de sus referencias actuales. `Commons` y `Gateway` nunca hacen referencia a `Saga` ([R1](research.md#r1-proyecto-saga-y-dirección-de-las-dependencias)).

**Nombre que requiere cuidado**: `Saga` es la raíz del proyecto nuevo y también el último segmento de `Company.Application.Saga` y `Company.Infrastructure.Saga`. Los `using` van siempre al inicio del archivo y no se escribe `Saga.X` dentro del código ([R3](research.md#r3-espacio-de-nombres-raíz-saga)).

**Riesgo principal**: MassTransit escribe en cada mensaje el espacio de nombres de sus interfaces. Al moverlas se fija su nombre actual, con una prueba escrita antes ([R4](research.md#r4-el-contenido-de-los-mensajes-no-debe-cambiar)).

## Phases

| Fase | Contenido | Historias |
| :--- | :--- | :--- |
| 1. Referencia | Pruebas completas con el emulador, respuestas de los endpoints e imágenes de la versión anterior, antes de cambiar nada ([quickstart](quickstart.md#2-antes-de-cambiar-nada-guardar-la-referencia)) | — |
| 2. Proyecto `Saga` | Proyecto, solución, `.editorconfig` y referencias | HU1 |
| 3. Mensajería | Prueba de los nombres de los mensajes; mover la mensajería, los paquetes y los textos desde `Commons` | HU2 |
| 4. Mecanismos de saga | Generalizar y mover los de Company | HU2 |
| 5. `Application` | Reorganizar Addresses, Identity y Company, uno por uno | HU3 |
| 6. Reglas | `CLAUDE.md` | HU3 |
| 7. Validación | [quickstart.md](quickstart.md) completo, archivos de Bruno, `specs/README.md` y `graphify update .` | Todas |

Al terminar cada fase, de la 2 a la 5, la solución se construye y pasan las mismas pruebas que en la fase 1. El código no cambia de comportamiento, así que el ciclo de TDD se aplica como refactorización: las pruebas existen antes y siguen en verde. La única prueba nueva es la de la fase 3.

`CLAUDE.md` se actualiza en la fase 6, porque su contenido es un requisito de la spec (FR-011): regla de `Application`, `Saga` en `src/infrastructure`, directorio `Messaging` y contratos de uso general, registro de los manejadores y CRR0038.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| Un proyecto compartido más, `Saga` | Lo pide el responsable (HU1) | Dejar la mensajería en `Commons` es más simple, pero el Gateway y todo servicio futuro cargarían dos librerías que no usan |
| Mecanismos de saga genéricos con un solo uso, Company | Lo pide el responsable (FR-003): dirigir una saga nueva sin copiar código | Mover solo la mensajería dejaría en Company la espera, la recuperación y el almacén, y la siguiente saga los copiaría |
