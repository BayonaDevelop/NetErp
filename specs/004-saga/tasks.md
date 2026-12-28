---

description: "Tareas para implementar Saga (módulo independiente de transacciones distribuidas)"
---

# Tasks: Saga (módulo independiente de transacciones distribuidas)

**Input**: Documentos de diseño en `/specs/004-saga/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/saga-module.md](contracts/saga-module.md), [quickstart.md](quickstart.md)

**Tests**: las actuales son la red de seguridad (FR-015); solo se agrega una, la de los nombres de los mensajes (R4). En las pruebas solo cambian los `using`, los tipos que pasan a ser genéricos y `BusNamespaces`, nunca lo que comprueban.

**Organization**: agrupadas por historia de usuario. HU1 y HU2 son P1; HU3 es P2.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: se puede hacer en paralelo (archivos distintos, sin depender de tareas incompletas)
- **[Story]**: historia a la que pertenece (US1 a US3, equivalentes a HU1 a HU3)
- "R1" a "R12" son las decisiones de [research.md](research.md)

## Path Conventions

- Módulo nuevo: `src/infrastructure/Saga/`
- Servicios: `src/services/[spec]/`
- Los archivos se mueven con `git mv`, para conservar su historial, y mantienen sus finales de línea. El espacio de nombres sigue al directorio
- Los `using` van al inicio del archivo; nunca se escribe `Saga.X` dentro del código (R3). No quedan `using` sin usar
- Todo el código sigue las convenciones de `CLAUDE.md`

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: guardar cómo funciona todo antes de cambiar nada

- [X] T001 Con el emulador en marcha, ejecutar `dotnet build NetErp.slnx` y `dotnet test NetErp.slnx`, y anotar en `specs/004-saga/validacion.md` las advertencias y cuántas pruebas pasan, fallan y se omiten en cada proyecto. **Detenerse si algo falla**: sin una referencia en verde no se puede comprobar CO-004. Cero pruebas descubiertas suele ser una DLL bloqueada por Smart App Control, no un éxito
- [X] T002 Con todos los contenedores en marcha, guardar las respuestas de los endpoints con `specs/004-saga/scripts/Save-Responses.ps1` y las imágenes `:antes`, según la sección 2 de `specs/004-saga/quickstart.md`. Ejecutar el script dos veces y comprobar que da lo mismo: si no, la comparación de T036 no serviría

**Checkpoint**: hay una referencia con la que comparar

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: proteger el contenido de los mensajes antes de mover sus interfaces

- [X] T003 Crear `src/services/Company/Company.Test/Unit/MessageNamesTests.cs`: para los diez mensajes de `Company.Application.Contracts`, los nombres que escribe MassTransit (`MessageTypeCache<T>.MessageTypeNames`) son el fijo del mensaje, `urn:message:Commons.Messaging.Contracts:ISagaMessage` y, en los que tienen idioma, `urn:message:Commons.Messaging.Contracts:ILocalizedMessage`. Los valores se escriben como texto, no se calculan. Debe pasar ya con el código actual (R4)

**Checkpoint**: la prueba nueva pasa sin haber movido nada

---

## Phase 3: User Story 1 - Contar con un módulo `Saga` propio (Priority: P1)

**Goal**: el proyecto `Saga` existe, separado de `Commons`

**Independent Test**: `Saga` aparece en la solución, la solución se construye y el Gateway no depende de él

- [X] T004 [US1] Crear `src/infrastructure/Saga/Saga.csproj` (`Microsoft.NET.Sdk`), con referencia a `src/infrastructure/Commons/Commons.csproj`
- [X] T005 [US1] Registrar `Saga` en la carpeta `/src/infrastructure/` de `NetErp.slnx` (depende de T004)
- [X] T006 [P] [US1] Extender a `Saga` la excepción de CRR0038 en `.editorconfig` (R12)
- [X] T007 [US1] Agregar la referencia a `Saga` en `[spec].Application.csproj` y `[spec].Infrastructure.csproj` de `src/services/Addresses/`, `src/services/Identity/` y `src/services/Company/` (depende de T004)
- [X] T008 [US1] Comprobar que `dotnet build NetErp.slnx` no agrega advertencias a las de T001, y que `src/infrastructure/Commons/Commons.csproj` y `src/infrastructure/Gateway/Gateway.csproj` no hacen referencia a `Saga` (depende de T005 a T007)

**Checkpoint**: HU1 terminada; `Saga` está vacío

---

## Phase 4: User Story 2 - Reunir en `Saga` los componentes de las transacciones distribuidas (Priority: P1)

**Goal**: toda la mensajería y los mecanismos generales de saga están en `Saga`, y Company conserva solo lo propio del alta

**Independent Test**: un alta de empresa, con éxito y con reversión, da los mismos resultados que antes, y no queda mensajería en `Commons`

### Mover la mensajería

La solución no se construye hasta terminar T017: estas tareas forman un solo cambio.

- [X] T009 [US2] Mover a `src/infrastructure/Saga/Contracts/` las cinco clases de `src/infrastructure/Commons/Messaging/Contracts/`. En `ISagaMessage` e `ILocalizedMessage`, agregar `[MessageUrn]` con su nombre actual y un comentario que diga por qué es fijo (R4)
- [X] T010 [US2] Mover a `src/infrastructure/Saga/Messaging/`, con sus subdirectorios `MassTransit/` y `Wolverine/`, las clases que indica [data-model.md](data-model.md#clases-que-pasan-de-commons-a-saga)
- [X] T011 [US2] Mover de `src/infrastructure/Commons/Messaging/Sagas/` a `src/infrastructure/Saga/Orchestration/` y `src/infrastructure/Saga/Participation/` las clases que indica la misma tabla. Las tablas, columnas y conversiones no cambian
- [X] T012 [US2] Crear `SagaMessages.cs`, `SagaMessages.resx` y `SagaMessages.en-US.resx` en `src/infrastructure/Saga/Resources/` con `MessagingProviderInvalid` y `ServiceBusConnectionStringMissing`, sin cambiar los textos; quitarlos de `src/infrastructure/Commons/I18n/CommonMessages.cs` y de los dos `.resx` de `src/infrastructure/Commons/Resources/`; usarlos en `src/infrastructure/Saga/Messaging/MessagingSettings.cs` (R7)
- [X] T013 [US2] Mover `src/infrastructure/Commons/AppServices/MessagingServicesExtensions.cs` a `src/infrastructure/Saga/AppServices/`, y crear ahí `MessageHandlersServicesExtensions.cs` con `RegistrationOfMessageHandlers(Assembly)`. Quitar `IMessageHandler<>` de `src/infrastructure/Commons/AppServices/ApplicationServicesExtensions.cs` (R6)
- [X] T014 [US2] Pasar los ocho paquetes de R2 de `src/infrastructure/Commons/Commons.csproj` a `src/infrastructure/Saga/Saga.csproj`. `Microsoft.Bcl.Cryptography` se queda en `Commons`
- [X] T015 [P] [US2] Adaptar Addresses en `src/services/Addresses/`: `using` en `Application`, `Infrastructure` y `Test`; `RegistrationOfMessageHandlers` en `Addresses.Api/Program.cs`, después de `RegistrationOfApplicationServices`; y `BusNamespaces` con `Saga.Messaging` en `Addresses.Test/Integration/BusServicesExtensions.cs` (depende de T009 a T014)
- [X] T016 [P] [US2] Lo mismo en `src/services/Identity/`: `using`, `Identity.Api/Program.cs` e `Identity.Test/Integration/BusServicesExtensions.cs` (depende de T009 a T014)
- [X] T017 [P] [US2] Lo mismo en `src/services/Company/`: `using`, `Company.Api/Program.cs` y `Company.Test/Integration/BusServicesExtensions.cs` (depende de T009 a T014)
- [X] T018 [US2] Comprobar que no existe `src/infrastructure/Commons/Messaging/`, que en `src/infrastructure/Commons/` solo quedan de las librerías los nombres de `Observability/ObservabilityExtensions.cs` (R8), y que `dotnet test NetErp.slnx` da los resultados de T001 más la prueba de T003 (depende de T015 a T017)

### Generalizar los mecanismos de Company

La solución no se construye de T019 a T026: estas tareas también forman un solo cambio.

- [X] T019 [US2] Mover `SagaFailure`, `SagaFailureReason` y `SagaSaveResult` de `src/services/Company/Company.Application/Registration/Saga/` a `src/infrastructure/Saga/Orchestration/`. Cumplen `SagaFailure.Reason` y `SagaFailure.Errors` de [data-model.md](data-model.md#sagafailure), con el mismo JSON; `DuplicateCompany` pasa a `DuplicateKey` según `SagaSaveResult` de [data-model.md](data-model.md#sagasaveresult) (depende de T018)
- [X] T020 [US2] Crear `ISaga.cs` y `SagaBase.cs` en `src/infrastructure/Saga/Orchestration/`, con los miembros de `ISaga<TSaga>` y `SagaBase<TData>` de [data-model.md](data-model.md#mecanismos-generales-de-una-saga), extraídos de `CompanyRegistrationSaga` (depende de T019)
- [X] T021 [US2] Adaptar `src/services/Company/Company.Application/Registration/Saga/CompanyRegistrationSaga.cs`: hereda de `SagaBase<CompanyRegistrationData>` e implementa `ISaga<CompanyRegistrationSaga>`. Conserva pasos, transiciones, plazos, reintento con espera creciente y `AlertAttempts`; `LogPendingRelease` usa la plantilla y las propiedades que hoy escribe `SagaRecovery` (R9) (depende de T020)
- [X] T022 [US2] Crear `SagaTimeouts.cs` en `src/infrastructure/Saga/Orchestration/`, con `SagaTimeouts.Request` y `SagaTimeouts.PollingInterval` de [data-model.md](data-model.md#sagatimeouts), y hacer que `src/services/Company/Company.Application/Registration/Saga/RegistrationTimeouts.cs` herede de ella con sus valores actuales (depende de T018)
- [X] T023 [US2] Mover a `src/infrastructure/Saga/Orchestration/`, con la saga como parámetro de tipo, `ISagaStore`, `SagaWaiter` y `SagaRecovery` desde `src/services/Company/Company.Application/Registration/Saga/`, y `SagaRecoveryService` desde `src/services/Company/Company.Infrastructure/Saga/`. Mismos intervalos y mismos textos de log (depende de T020 y T022)
- [X] T024 [US2] Mover `src/services/Company/Company.Infrastructure/Saga/SagaStore.cs` a `src/infrastructure/Saga/Orchestration/SagaStore.cs` como `SagaStore<TSaga, TContext>`, con `ApplyChangesAsync` redefinible y el mismo orden dentro de la transacción: saga, datos de la spec, mensajes y confirmación. Crear en su lugar `CompanyRegistrationStore.cs`, que guarda y borra la empresa (depende de T023)
- [X] T025 [US2] Crear `src/infrastructure/Saga/AppServices/SagaServicesExtensions.cs` con `RegistrationOfSaga<TSaga, TStore>()`: almacén, espera, recuperación y su servicio en segundo plano. Usarlo en `src/services/Company/Company.Api/Program.cs`, al final del registro como hoy, y quitar esos registros de `src/services/Company/Company.Application/Registration/RegistrationServicesExtensions.cs`, que registra `SagaTimeouts` a partir de `RegistrationTimeouts` (depende de T024)
- [X] T026 [US2] Adaptar a los tipos genéricos los manejadores de `src/services/Company/Company.Application/Registration/` y las pruebas de `src/services/Company/Company.Test/`, sin cambiar lo que comprueban. `AddressRegisteredHandler` sigue tratando `DuplicateKey` como empresa duplicada (depende de T025)
- [X] T027 [US2] Ejecutar `dotnet test NetErp.slnx` con el emulador: mismos resultados que en T018. Comprobar que ningún archivo de `src/infrastructure/Saga/` menciona empresas, direcciones ni usuarios (depende de T026)
- [X] T028 [US2] Comprobar que el Gateway publicado no incluye `Saga`, MassTransit, Wolverine ni JasperFx, con los comandos de la sección 4 de `specs/004-saga/quickstart.md` (depende de T027)

**Checkpoint**: HU2 terminada; el módulo `Saga` está completo y las pruebas siguen en verde

---

## Phase 5: User Story 3 - Organizar `Application` por tipo de componente (Priority: P2)

**Goal**: una regla en `CLAUDE.md` y los tres proyectos `Application` cumpliéndola

**Independent Test**: los comandos de la sección 4 de `specs/004-saga/quickstart.md` no muestran directorios fuera de la lista ni espacios de nombres que no coincidan

El destino de cada clase está en [data-model.md](data-model.md#destino-de-cada-clase-de-application). Ninguna clase cambia de nombre; `Contracts` y `Resources` no se tocan.

- [X] T029 [P] [US3] Reorganizar `src/services/Addresses/Addresses.Application/` y adaptar los `using` de `Addresses.Api/Endpoints/`, `Addresses.Infrastructure/` y `Addresses.Test/` (depende de T018)
- [X] T030 [P] [US3] Reorganizar `src/services/Identity/Identity.Application/` y adaptar los `using` de `Identity.Api/` (`Endpoints/`, `Authentication/` y `Program.cs`), `Identity.Infrastructure/` e `Identity.Test/` (depende de T018)
- [X] T031 [US3] Reorganizar `src/services/Company/Company.Application/` y adaptar los `using` de `Company.Api/`, `Company.Infrastructure/` y `Company.Test/` (depende de T027)
- [X] T032 [US3] Ejecutar los dos comandos de directorios y espacios de nombres de la sección 4 de `specs/004-saga/quickstart.md`, borrar los directorios vacíos y comprobar que `dotnet test NetErp.slnx` da los resultados de T027 sin advertencias nuevas (depende de T029 a T031)
- [X] T033 [US3] Actualizar `CLAUDE.md` (FR-011), conservando los cambios sin confirmar que ya tiene:
  - Regla de organización de `Application` con FR-006 a FR-010, la lista cerrada de FR-009 y la excepción de los DTO de `Contracts`, para specs actuales y futuras
  - `Saga` entre los proyectos de `src/infrastructure`, y quién puede depender de él, según `specs/004-saga/contracts/saga-module.md`
  - Decisiones de mensajería: `Saga.Contracts` en lugar de `Commons.Messaging.Contracts`, y los nombres fijos de sus interfaces
  - Quitar `Messaging` de los directorios de `Commons` y describir los de `Saga`, con sus métodos de registro y su falta de pruebas propias
  - CRR0038 también para `Saga`

**Checkpoint**: HU3 terminada; CA1 cumplido

---

## Phase 6: Polish & Cross-Cutting Concerns

**Purpose**: validar contra la referencia y dejar la documentación al día

- [X] T034 [P] Comparar los archivos de Bruno de `specs/001-addresses/contracts/`, `specs/002-identity/contracts/` y `specs/003-company/contracts/` con las rutas del Gateway y los endpoints de cada `Api`, como pide `CLAUDE.md`. No deben necesitar cambios por esta spec
- [X] T035 [P] Actualizar el grafo de `graphify-out/` con `graphify update .`
- [X] T036 Reconstruir los contenedores y comprobar que las respuestas son idénticas a las de T002, según la sección 5 de `specs/004-saga/quickstart.md` (depende de T032)
- [X] T037 **Requiere aprobación del responsable**, porque crea empresas, direcciones y usuarios en `erp`: recorrer las secciones 5 a 7 de `specs/004-saga/quickstart.md` (colecciones de Bruno, escenarios de Company, cuatro combinaciones de librerías, reversión y outbox pendientes, y versiones mezcladas) y anotar en `specs/004-saga/validacion.md` los resultados de SC-001, SC-002 y CO-001 a CO-004 y los identificadores creados (depende de T036)
- [X] T038 El responsable comprueba CO-002: con solo `CLAUDE.md`, indica dónde van las cuatro clases de ejemplo de la sección 4 de `specs/004-saga/quickstart.md` (depende de T033)
- [X] T039 [P] Actualizar en `specs/003-company/contracts/messages.md` el espacio de nombres de los contratos de uso general, de `Commons.Messaging.Contracts` a `Saga.Contracts`, y decir que `ISagaMessage` e `ILocalizedMessage` conservan el nombre anterior dentro del mensaje
- [X] T040 Agregar Saga y su estado a `specs/README.md` (depende de T037 y T038)

---

## Dependencies & Execution Order

### Phase Dependencies

- **Fase 1** → **Fase 2** → **US1** → **US2** → **US3** → **Fase 6**
- La fase 1 no se puede hacer después: una vez movido el código, ya no hay con qué comparar

### User Story Dependencies

- **US1**: solo necesita las fases 1 y 2
- **US2**: necesita US1, porque `Saga` es su destino
- **US3**: no depende de US2 por lo que hace, pero toca los mismos archivos. En Addresses e Identity puede empezar después de T018; en Company, después de T027

### Within Each User Story

- En US2, primero mover (T009 a T018) y después generalizar (T019 a T028), con las pruebas en verde entre ambos
- Un servicio a la vez en US3 si trabaja una sola persona

### Parallel Opportunities

- US1: T006
- US2: T015, T016 y T017, un servicio cada una
- US3: T029 y T030, mientras en Company se hacen T019 a T027
- Fase 6: T034, T035 y T039

---

## Parallel Example: después de T018

```bash
# Tres frentes, en servicios distintos:
Task: "T019 a T027: generalizar los mecanismos de saga de Company"
Task: "T029: reorganizar src/services/Addresses/Addresses.Application/"
Task: "T030: reorganizar src/services/Identity/Identity.Application/"
```

---

## Implementation Strategy

### MVP

US1 y US2 juntas (T001 a T028). US1 sola deja un proyecto vacío; el objetivo de la spec se cumple al terminar US2, y el Gateway ya no carga la mensajería.

### Incremental Delivery

1. Fases 1 y 2: la referencia. **Detenerse si T001 o T003 no pasan**
2. US1 y T009 a T018: la mensajería cambia de lugar, sin cambiar de forma
3. T019 a T028: mecanismos generales de saga
4. US3: un servicio por vez, con sus pruebas
5. Fase 6: comparación con la referencia

---

## Notes

- Hacer un commit después de cada bloque en verde, en la rama `004-saga`, solo cuando el responsable lo pida. La solución no se construye entre T009 y T017 ni entre T019 y T026: en esos tramos no se hace commit
- Requieren al responsable: T037 (altas de empresas, direcciones y usuarios de prueba en `erp`) y T038 (comprobación de `CLAUDE.md`)
- Las pruebas crean y borran tablas solo en las bases de `ConnectionStrings:[spec]Test`; antes de ejecutarlas, esas bases no deben tener conexiones abiertas
- Una prueba que falle después de mover código indica un cambio de comportamiento: se corrige el código, no la prueba
