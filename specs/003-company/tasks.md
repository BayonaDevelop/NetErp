---

description: "Tareas para implementar Company (Alta de empresas)"
---

# Tasks: Company (Alta de empresas)

**Input**: Documentos de diseño en `/specs/003-company/`

**Prerequisites**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/](contracts/), [quickstart.md](quickstart.md)

**Tests**: incluidas. Las convenciones del proyecto piden TDD: la prueba se escribe primero y debe fallar antes de implementar. Lo nuevo de `Commons` se comprueba con las pruebas de Company, Addresses e Identity.

**Organization**: agrupadas por historia de usuario, en el orden de los pasos del alta. Las cinco historias son pasos de una sola operación: cada una se prueba por separado, pero un alta completa solo termina con éxito al acabar HU5. Hasta entonces, un alta válida termina en 503 y se revierte.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: se puede hacer en paralelo (archivos distintos, sin depender de tareas incompletas)
- **[Story]**: historia a la que pertenece (US1 a US5, equivalentes a HU1 a HU5)
- "R1" a "R14" son las decisiones de [research.md](research.md)

## Path Conventions

- Mensajería común: `src/infrastructure/Commons/Messaging/`
- Proyectos de la spec: `src/services/Company/`
- Todo el código sigue las convenciones de `CLAUDE.md`: nombres en inglés, una clase por archivo, sangría de 2 espacios, sufijo `Async` con `ConfigureAwait(false)`, sufijo `DTO`, collection expressions, interpolación, `string.Compare(..., StringComparison.Ordinal)` fuera de LINQ y `CompareTo` dentro
- Donde `Company` choca con el espacio de nombres, se usa `using CompanyEntity = Company.Domain.Entities.Company;`
- Las pruebas usan `CancellationToken.None`

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: paquetes, proyectos, secrets y emulador

- [X] T001 Actualizar `CLAUDE.md` con el plan aprobado: en el stack, Azure Service Bus, WolverineFx y MassTransit 8.x; en `Commons`, el directorio `Messaging`; en decisiones técnicas, la comunicación entre servicios por saga y mensajes, el esquema `messaging` y el secret `Messaging:Provider`
- [X] T002 Agregar a `Directory.Packages.props` los ocho paquetes de R1, con sus versiones exactas
- [X] T003 Agregar las referencias a esos paquetes en `src/infrastructure/Commons/Commons.csproj` (depende de T002)
- [X] T004 Crear `src/services/Company/Company.Domain/Company.Domain.csproj`, `src/services/Company/Company.Application/Company.Application.csproj`, `src/services/Company/Company.Infrastructure/Company.Infrastructure.csproj` y `src/services/Company/Company.Api/Company.Api.csproj` (`Microsoft.NET.Sdk.Web`), con las referencias de plan.md. Application y Api comparten el `UserSecretsId` `neterp-company`. Crear también un `src/services/Company/Company.Api/Program.cs` mínimo, que solo arranca, para que la solución compile; T029 lo completa
- [X] T005 Crear `src/services/Company/Company.Test/Company.Test.csproj` y `src/services/Company/Company.Test/GlobalUsings.cs` siguiendo `src/services/Identity/Identity.Test/`. Incrustar como recursos `Integration/Schema.sql`, creado vacío y que T021 completa, y, mediante enlace, `specs/003-company/sql/messaging.sql`
- [X] T006 Registrar los cinco proyectos en `NetErp.slnx`, en la carpeta `/src/services/Company/` (depende de T004 y T005)
- [X] T007 Crear con valor vacío, solo si no existen, los secrets de R11 en `neterp-company`, `neterp-addresses` y `neterp-identity`, más `ConnectionStrings:Company` y `ConnectionStrings:CompanyTest` en `neterp-company`, con los comandos de la sección 3 de `specs/003-company/quickstart.md`. No mostrar ni cambiar valores existentes
- [X] T008 [P] Crear `config/azure-service-bus/Config.json` con el espacio `sbemulatorns` y las diez colas de contracts/messages.md, con sus propiedades
- [X] T009 Agregar a `docker-compose.yml` el contenedor `azure-service-bus`, con la imagen, puertos, variables (incluida `ACCEPT_EULA`) y `extra_hosts` de R11 y contracts/gateway.md. Usa el SQL Server de `localhost`; no agregar otro (depende de T008)
- [X] T010 Agregar a `New-EnvFile.ps1` las variables de contracts/gateway.md y una función que cambie `localhost` o `127.0.0.1` por `azure-service-bus` en las cadenas del bus con `UseDevelopmentEmulator=true`. El servidor de `AZURE_SERVICE_BUS_SQL_SERVER` se obtiene de `ConnectionStrings:Company` con `ConvertTo-ContainerConnection`
- [X] T011 **Requiere aprobación del responsable**, porque el emulador usa `sa` en el servidor real, y que antes haya rellenado los secrets de T007. Comprobar que `dotnet build NetErp.slnx` termina sin advertencias y que `docker compose up -d azure-service-bus` deja el emulador en marcha con las colas de `config/azure-service-bus/Config.json`. Anotar en R11 las bases que el emulador crea en el servidor y comprobar que `erp` no cambia. **Detenerse si el emulador no funciona con ese servidor** y consultar la alternativa con el responsable (depende de T001 a T010)

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: mensajería común, tablas de sagas, entidades y entorno de pruebas

**⚠️ CRITICAL**: ninguna historia puede empezar antes de terminar esta fase

### Contratos y configuración

- [X] T012 [P] Crear en `src/infrastructure/Commons/Messaging/Contracts/` los diez mensajes de contracts/messages.md como registros no anidados, uno por archivo, más `MessageOutcome`, `MessageErrorDTO`, `AddressDataDTO` y `AddressStreetDataDTO`
- [X] T013 [P] Crear en `src/infrastructure/Commons/Messaging/` `MessagingProvider`, `MessagingSettings` y `AzureServiceBusSettings`, con validación al arrancar: `Messaging:Provider` ausente o desconocido, o cadena del bus vacía, impiden arrancar con un mensaje de `src/infrastructure/Commons/Resources/CommonMessages.resx` y `CommonMessages.en-US.resx`
- [X] T014 [P] Crear `src/infrastructure/Commons/Messaging/QueueNames.cs`: nombre de cola en kebab-case a partir del tipo, con `Messaging:QueuePrefix`
- [X] T015 [P] Crear las interfaces `IMessageHandler<TMessage>`, `IMessageSender` (envío inmediato) e `IMessageOutbox` (encolar y confirmar junto con el `DbContext`) en `src/infrastructure/Commons/Messaging/`, y `MessagingBuilder`, donde cada servicio declara los mensajes que atiende y los que envía

### Tablas de sagas

- [X] T016 [P] Crear `SagaStatus` y la entidad `SagaInstance` con su configuración de EF Core en `src/infrastructure/Commons/Messaging/Sagas/`, según data-model.md: `SagaInstance.Id`, `SagaInstance.SagaType`, `SagaInstance.Status`, `SagaInstance.Step`, `SagaInstance.Data`, `SagaInstance.Failure`, `SagaInstance.Language`, `SagaInstance.Attempts`, `SagaInstance.CreatedAt`, `SagaInstance.StepStartedAt`, `SagaInstance.NextAttemptAt`, `SagaInstance.RowVersion`
- [X] T017 [P] Crear la entidad `SagaOperation` con su configuración de EF Core en `src/infrastructure/Commons/Messaging/Sagas/`, según data-model.md: `SagaOperation.SagaId`, `SagaOperation.Operation`, `SagaOperation.ResourceId`, `SagaOperation.IsNew`, `SagaOperation.CreatedAt`, `SagaOperation.ReleasedAt`

### Entidades de Company y entorno de pruebas

- [X] T018 [P] Crear la entidad `Company` en `src/services/Company/Company.Domain/Entities/Company.cs` según data-model.md: `Company.Id`, `Company.AddressId`, `Company.Rfc`, `Company.Curp`, `Company.LegalName`, `Company.CommercialName`, `Company.TaxRegime`, `Company.Status`, `Company.Regime`
- [X] T019 [P] Crear la entidad `TaxRegime` en `src/services/Company/Company.Domain/Entities/TaxRegime.cs` según data-model.md: `TaxRegime.Code`, `TaxRegime.Description`, `TaxRegime.AppliesToIndividuals`, `TaxRegime.AppliesToLegalEntities`, `TaxRegime.Companies`
- [X] T020 Crear `CompanyDbContext` en `src/services/Company/Company.Infrastructure/Persistence/CompanyDbContext.cs` y la configuración de `Company` y `TaxRegime` en `src/services/Company/Company.Infrastructure/Persistence/Configurations/`, con `SagaInstance` y las tres entidades del outbox de MassTransit en el esquema `messaging` (depende de T016, T018 y T019)
- [X] T021 Completar `src/services/Company/Company.Test/Integration/Schema.sql` (tablas del Anexo A de spec.md, con `Rfc` único, y los 19 regímenes de `specs/003-company/sql/tax-regimes.sql`), y `SqlServerFixture.cs`, `TestDatabaseLock.cs`, `TestData.cs`, `ApiTestBase.cs` y `ApiResponse.cs` en el mismo directorio, siguiendo los de Identity. El `[SetUpFixture]` ejecuta `messaging.sql` por lotes `GO` y al final borra tablas, procedimientos y el tipo `EnvelopeIdList` (depende de T005 y T020)

### Las dos librerías

- [X] T022 Escribir las pruebas de interoperabilidad en `src/services/Company/Company.Test/Integration/Broker/InteroperabilityTests.cs`, categoría `Broker`, y su base `BrokerTestBase.cs` (prefijo de colas único, borrado al terminar y fallo con mensaje claro si no hay emulador). Las cuatro combinaciones de emisor y receptor: acentos, nulos, objetos anidados, `Guid` y listas llegan iguales. Deben fallar (depende de T012 a T015 y T021)
- [X] T023 Escribir las pruebas del outbox en `src/services/Company/Company.Test/Integration/Broker/OutboxTests.cs`, categoría `Broker`, para cada librería, dentro y fuera de un manejador: lo confirmado se envía; lo revertido, no; una violación de clave única dentro del manejador permite confirmar otra transición después. Deben fallar (depende de T022)
- [X] T024 [P] Implementar MassTransit en `src/infrastructure/Commons/Messaging/MassTransit/`: `MassTransitConsumer<TMessage>`, `MassTransitSender` (con `IBus`, para no pasar por el outbox), `MassTransitOutbox<TContext>` y `MassTransitRegistration`, con una cola por mensaje, sin temas, cola de mensajes fallidos nativa y outbox de EF Core solo para quien orquesta (R4, R5) (depende de T022)
- [X] T025 [P] Implementar Wolverine en `src/infrastructure/Commons/Messaging/Wolverine/`: `WolverineHandler<TMessage>`, `WolverineSender`, `WolverineOutbox<TContext>` y `WolverineRegistration`, con `UseMassTransitInterop`, `DefaultIncomingMessage`, `ProcessInline`, `SystemQueuesAreEnabled(false)`, `TypeLoadMode.Dynamic`, `AutoCreate.None` y esquema `messaging`; `ValidateUser` y los participantes, sin outbox (R4, R5, R7) (depende de T022)
- [X] T026 Crear `RegistrationOfMessaging` en `src/infrastructure/Commons/AppServices/MessagingServicesExtensions.cs`: elige la librería según `Messaging:Provider`, registra los `IMessageHandler<TMessage>` y aplica el idioma del mensaje antes de cada manejador. T022 y T023 deben pasar (depende de T024 y T025)
- [X] T027 [P] Limitar `MapHealthEndpoint` a `self` y `database` en `src/infrastructure/Commons/AppServices/HealthChecksServicesExtensions.cs` y agregar las fuentes `Wolverine` y `MassTransit` en `src/infrastructure/Commons/Observability/ObservabilityExtensions.cs` (R14)

### Arranque del Api

- [X] T028 Crear `CompanyApiFactory.cs`, `StartupTests.cs` y `HealthTests.cs` en `src/services/Company/Company.Test/Integration/`: el servicio no arranca sin cadena de conexión, sin cadena del bus o con un `Messaging:Provider` desconocido; salud 200 y 503, solo con `self` y `database`, con cada librería. La fábrica sustituye `IMessageSender` e `IMessageOutbox` por dobles y no se conecta al bus. Deben fallar (depende de T021 y T026)
- [X] T029 Crear `CompanyMessages.cs`, `CompanyMessages.resx` y `CompanyMessages.en-US.resx` en `src/services/Company/Company.Application/Resources/`, y completar `Program.cs` y crear `appsettings.json` y `Properties/launchSettings.json` en `src/services/Company/Company.Api/`, siguiendo los de Addresses. T028 debe pasar (depende de T028)

**Checkpoint**: las dos librerías se comunican entre sí y el Api de Company arranca

---

## Phase 3: User Story 1 - Validar que la empresa no exista (Priority: P1)

**Goal**: rechazar una empresa repetida o con datos inválidos, sin crear nada

**Independent Test**: con una empresa cargada en la base de pruebas, enviar un alta con su RFC y comprobar el 400; enviar cada dato inválido y comprobar su error

### Tests for User Story 1

- [X] T030 [P] [US1] Escribir `src/services/Company/Company.Test/Unit/RegisterCompanyValidatorTests.cs`: escenarios 3 a 6 de HU1 y casos límite de datos de spec.md (RFC de 12 y 13, espacios y minúsculas, régimen 626 con ambos tipos, CURP vacía con persona moral, RFC inválido). Deben fallar
- [X] T031 [P] [US1] Escribir `src/services/Company/Company.Test/Integration/RegisterCompanyValidationTests.cs`: RFC existente con otras mayúsculas y espacios, secciones faltantes, régimen inexistente o de otro tipo de persona, varios errores juntos, y ninguna fila nueva en `Company`. Deben fallar

### Implementation for User Story 1

- [X] T032 [P] [US1] Crear `RegisterCompanyDTO`, `CompanyAddressDTO`, `CompanyAddressStreetDTO`, `CompanyUserDTO` y `CompanyRegisteredDTO` en `src/services/Company/Company.Application/Registration/`, según contracts/company-api.openapi.yaml; RFC y CURP se normalizan al asignarse, y los textos vacíos pasan a nulo
- [X] T033 [P] [US1] Crear `ICompanyRepository` e `ITaxRegimeRepository` en `src/services/Company/Company.Domain/Repositories/` y sus implementaciones en `src/services/Company/Company.Infrastructure/Repositories/`
- [X] T034 [US1] Crear `CompanyExistsQuery` y `GetTaxRegimeQuery` con sus manejadores en `src/services/Company/Company.Application/Registration/` (depende de T033)
- [X] T035 [US1] Crear `RegisterCompanyValidator` en `src/services/Company/Company.Application/Registration/RegisterCompanyValidator.cs`, que aplica al alta las reglas de data-model.md para `Company.Rfc`, `Company.Curp`, `Company.LegalName` y `Company.TaxRegime`, con mensajes en `CompanyMessages`. T030 debe pasar (depende de T032 y T034)
- [X] T036 [US1] Crear `RegisterCompanyEndpoint` en `src/services/Company/Company.Api/Endpoints/RegisterCompanyEndpoint.cs` y `RegisterCompanyCommand` con su manejador en `src/services/Company/Company.Application/Registration/`; el manejador lanza `ServiceUnavailableException` hasta T044. T031 debe pasar (depende de T035)

**Checkpoint**: las empresas repetidas o inválidas se rechazan

---

## Phase 4: User Story 2 - Validar que el correo del usuario no exista (Priority: P1)

**Goal**: rechazar un correo repetido o una contraseña inválida antes de crear nada, junto con los errores de la empresa

**Independent Test**: en Identity, enviar `ValidateUser` con un correo existente y comprobar la respuesta; en Company, simular esa respuesta y comprobar que los errores llegan junto con los de la empresa

### Tests for User Story 2

- [X] T037 [P] [US2] Escribir `src/services/Identity/Identity.Test/Integration/ValidateUserTests.cs`: correo existente con otras mayúsculas, contraseña inválida, ambos errores en el idioma del mensaje, usuario válido con hash e identificador de `ADMIN`, rol inexistente (`Failed`), base inaccesible (`Unavailable`, sin excepción) y ningún usuario guardado. Deben fallar
- [X] T038 [P] [US2] Escribir `src/services/Company/Company.Test/Unit/CompanyRegistrationSagaTests.cs` con las transiciones desde `ValidatingUser` de data-model.md, incluidas la respuesta repetida y la de otro paso. Deben fallar
- [X] T039 [P] [US2] Escribir `src/services/Company/Company.Test/Integration/UserValidationTests.cs`: errores de empresa y usuario en una respuesta, con `user.email` y `user.password`; Identity sin responder → 503; bus inaccesible al enviar → 503; rol inexistente → 500; la contraseña no aparece en `SagaInstances`, en el outbox ni en la telemetría. Deben fallar

### Implementation for User Story 2

- [X] T040 [US2] Extraer las reglas de contraseña de `CreateUserValidator` a `src/services/Identity/Identity.Application/Users/PasswordRules.cs`, sin cambiar su comportamiento: las pruebas actuales de Identity deben seguir pasando
- [X] T041 [US2] Crear `ValidateUserHandler` y su validador en `src/services/Identity/Identity.Application/Registration/`, y la búsqueda del rol por `Name` o `NormalizedName` en `src/services/Identity/Identity.Domain/Repositories/IRoleRepository.cs` y `src/services/Identity/Identity.Infrastructure/Repositories/RoleRepository.cs`. Atrapa cualquier error y responde `Failed` (R7) (depende de T040)
- [X] T042 [US2] Registrar la mensajería en `src/services/Identity/Identity.Api/Program.cs` y adaptar `src/services/Identity/Identity.Test/Integration/IdentityApiFactory.cs` para no conectarse al bus. T037 y las pruebas anteriores de Identity deben pasar (depende de T026 y T041)
- [X] T043 [US2] Crear en `src/services/Company/Company.Application/Registration/Saga/` `CompanyRegistrationData`, `SagaFailure`, `RegistrationStep`, `CompanyRegistrationSaga` (transiciones, sin dependencias de librerías), `ISagaStore` y `UserValidatedHandler`; y `SagaStore` en `src/services/Company/Company.Infrastructure/Saga/SagaStore.cs`, que guarda la transición y los mensajes en una transacción con `IMessageOutbox` y descarta conflictos de `RowVersion`. T038 debe pasar (depende de T016 y T020)
- [X] T044 [US2] Crear `ValidateAdministratorCommand` y `SagaWaiter` en `src/services/Company/Company.Application/Registration/`: crea la saga, envía `ValidateUser` con `IMessageSender` y espera la respuesta, con un máximo de 35 segundos para toda el alta. Usarlo en `RegisterCompanyValidator` y continuar la misma saga en el manejador del command, que responde en cuanto la saga pasa a `Compensating`, `Failed` o `Completed` y traduce `SagaFailure` a 400, 500 o 503. Un fallo o vencimiento al enviar `ValidateUser` se convierte en `ServiceUnavailableException` (R3, R6, R10). T039 debe pasar (depende de T043)

**Checkpoint**: ningún alta con datos de empresa o usuario inválidos crea nada

---

## Phase 5: User Story 3 - Registrar la dirección de la empresa (Priority: P1)

**Goal**: registrar la dirección por mensaje y poder revertirla sin afectar a otras empresas

**Independent Test**: en Addresses, enviar `RegisterAddress`, consultar la dirección por el API, enviar `ReleaseAddress` y comprobar el 404

### Tests for User Story 3

- [X] T045 [P] [US3] Escribir `src/services/Addresses/Addresses.Test/Integration/RegisterAddressTests.cs`: dirección nueva, idéntica existente, inválida con errores traducidos y sus campos, y mensaje repetido con el mismo resultado y sin otra fila. Deben fallar
- [X] T046 [P] [US3] Escribir `src/services/Addresses/Addresses.Test/Integration/ReleaseAddressTests.cs`: borra la que creó; conserva la que ya existía, la que usa otra saga y las colonias y calles; liberación repetida; liberación antes que el alta, que después se rechaza; alta y liberación simultáneas de la misma dirección. Deben fallar
- [X] T047 [P] [US3] Ampliar `src/services/Company/Company.Test/Unit/CompanyRegistrationSagaTests.cs` con las transiciones desde `RegisteringAddress` y `Releasing`, y escribir `src/services/Company/Company.Test/Integration/AddressStepTests.cs`: errores con prefijo `address.` y dirección rechazada sin empresa guardada. Deben fallar

### Implementation for User Story 3

- [X] T048 [US3] Agregar `SagaOperation` a `src/services/Addresses/Addresses.Infrastructure/Persistence/AddressesDbContext.cs`, su tabla a `src/services/Addresses/Addresses.Test/Integration/Schema.sql` y su borrado a `SqlServerFixture.cs` del mismo directorio (depende de T017)
- [X] T049 [US3] En `src/services/Addresses/Addresses.Infrastructure/Repositories/AddressRepository.cs`, hacer que `AddAsync` use la transacción en curso si la hay, y agregar el borrado, la consulta de operaciones y el bloqueo con `sp_getapplock` (R9), con sus firmas en `src/services/Addresses/Addresses.Domain/Repositories/IAddressRepository.cs` (depende de T048)
- [X] T050 [US3] Crear `RegisterAddressHandler` y `ReleaseAddressHandler` en `src/services/Addresses/Addresses.Application/AddressManagement/Registration/`, que reutilizan `CreateAddressValidator` y `CreateAddressCommand` y guardan `SagaOperation` en la misma transacción (R8). T045 y T046 deben pasar (depende de T049)
- [X] T051 [US3] Registrar la mensajería en `src/services/Addresses/Addresses.Api/Program.cs` y adaptar `src/services/Addresses/Addresses.Test/Integration/AddressesApiFactory.cs`. Las pruebas anteriores de Addresses deben pasar (depende de T026 y T050)
- [X] T052 [US3] Crear `AddressRegisteredHandler` y `AddressReleasedHandler` en `src/services/Company/Company.Application/Registration/Saga/` y ampliar `CompanyRegistrationSaga`. T047 debe pasar (depende de T044)

**Checkpoint**: la dirección se registra y se revierte por mensajes

---

## Phase 6: User Story 4 - Guardar la empresa (Priority: P1)

**Goal**: guardar la empresa con su dirección y revertir todo de forma segura si algo falla

**Independent Test**: simular la respuesta de Addresses y comprobar la fila en `Company`; hacer fallar el paso siguiente y comprobar que la fila desaparece y que se ordena la reversión

### Tests for User Story 4

- [X] T053 [P] [US4] Escribir `src/services/Company/Company.Test/Integration/SaveCompanyTests.cs`: datos guardados, `Status` 1, opcionales nulos, dirección asignada, y dos altas simultáneas con el mismo RFC, de las que una se rechaza con el error de empresa existente y libera su dirección. Deben fallar
- [X] T054 [P] [US4] Escribir `src/services/Company/Company.Test/Integration/CompensationTests.cs`: borrar la empresa, pasar a `Compensating` y encolar `ReleaseUser` y `ReleaseAddress` ocurre todo o nada (forzando un error al encolar); el mismo RFC se acepta después; el endpoint responde sin esperar a que los participantes confirmen la reversión; `Data` queda solo con identificadores al terminar. Deben fallar
- [X] T055 [P] [US4] Escribir `src/services/Company/Company.Test/Integration/SagaRecoveryTests.cs` con reloj sustituible: reenvíos y vencimientos de R6, saga abandonada en `ValidatingUser`, y registro de nivel `Error` al quinto intento, con identificadores y sin datos personales. Deben fallar

### Implementation for User Story 4

- [X] T056 [US4] Guardar la empresa y encolar `RegisterUser` al recibir la dirección, en `src/services/Company/Company.Application/Registration/Saga/AddressRegisteredHandler.cs` y `src/services/Company/Company.Infrastructure/Repositories/CompanyRepository.cs`; los errores 2601 y 2627 llevan a `Releasing` con el error de empresa existente. T053 debe pasar (depende de T052)
- [X] T057 [US4] Implementar la compensación en una sola transacción en `src/services/Company/Company.Application/Registration/Saga/CompanyRegistrationSaga.cs` y `src/services/Company/Company.Infrastructure/Saga/SagaStore.cs`, y el borrado de datos personales al terminar (R3, R7). T054 debe pasar (depende de T056)
- [X] T058 [US4] Crear `SagaRecoveryService` en `src/services/Company/Company.Infrastructure/Saga/SagaRecoveryService.cs` y registrarlo en `src/services/Company/Company.Api/Program.cs`. T055 debe pasar (depende de T057)

**Checkpoint**: la empresa se guarda, y toda reversión iniciada termina

---

## Phase 7: User Story 5 - Crear el usuario administrador (Priority: P1) 🎯 MVP

**Goal**: completar el alta con un usuario `ADMIN` que puede iniciar sesión

**Independent Test**: dar de alta una empresa con los tres servicios y el emulador, e iniciar sesión con el usuario creado

### Tests for User Story 5

- [X] T059 [P] [US5] Escribir `src/services/Identity/Identity.Test/Integration/RegisterUserTests.cs`: usuario activo con el rol y la empresa indicados que puede iniciar sesión, correo repetido, mensaje repetido, liberación que borra solo el usuario de esa saga y esa empresa, liberación repetida y liberación antes que el alta. Deben fallar
- [X] T060 [P] [US5] Escribir `src/services/Company/Company.Test/Integration/RegisterCompanyTests.cs`: 201 con los tres identificadores; rol, empresa y activo enviados por quien llama se ignoran; fallo o silencio de Identity revierte todo; el alta repetida tras corregir la causa tiene éxito; desconexión de quien llama no detiene la saga. Deben fallar
- [X] T061 [P] [US5] Escribir `src/services/Company/Company.Test/Integration/Broker/RegistrationTests.cs`, categoría `Broker`: la saga completa y una reversión, con participantes de prueba, para las cuatro combinaciones de librerías de la sección 7 de quickstart.md. Deben fallar

### Implementation for User Story 5

- [X] T062 [US5] Agregar `SagaOperation` a `src/services/Identity/Identity.Infrastructure/Persistence/IdentityDbContext.cs`, su tabla a `src/services/Identity/Identity.Test/Integration/Schema.sql` y su borrado a `SqlServerFixture.cs` del mismo directorio (depende de T017)
- [X] T063 [US5] Crear `RegisterUserHandler` y `ReleaseUserHandler` en `src/services/Identity/Identity.Application/Registration/`, con el borrado y las operaciones en `src/services/Identity/Identity.Domain/Repositories/IUserRepository.cs` y `src/services/Identity/Identity.Infrastructure/Repositories/UserRepository.cs`, y registrarlos en `src/services/Identity/Identity.Api/Program.cs`. Reciben el hash, no la contraseña (R7, R8). T059 debe pasar (depende de T042 y T062)
- [X] T064 [US5] Crear `UserRegisteredHandler` y `UserReleasedHandler` en `src/services/Company/Company.Application/Registration/Saga/`, completar `CompanyRegistrationSaga` y responder 201 en `RegisterCompanyEndpoint`. T060 y T061 deben pasar (depende de T058)

**Checkpoint**: el alta completa funciona con cualquiera de las dos librerías

---

## Phase 8: Polish & Cross-Cutting Concerns

**Purpose**: publicación, documentación y validación

- [X] T065 [P] Escribir en `src/infrastructure/Gateway.Test/RouteRegistrationTests.cs`, `GatewayRoutesTests.cs` y `DocumentationTests.cs` las pruebas de las tres rutas de Company, y comprobar que ninguna ruta publica operaciones internas (SC-008). Deben fallar
- [X] T066 Registrar en `src/infrastructure/Gateway/appsettings.json` las rutas, el clúster y el documento de contracts/gateway.md. T065 debe pasar (depende de T065)
- [X] T067 [P] Crear `src/services/Company/Company.Api/Dockerfile`, sin HTTPS y en el puerto 8080, siguiendo el de Identity
- [X] T068 Agregar `company-api` a `docker-compose.yml` y completar `addresses-api`, `identity-api` y `gateway` con las variables, dependencias y `restart: on-failure` de contracts/gateway.md y R11 (depende de T009, T010 y T067)
- [X] T069 [P] Escribir `OpenApiContractTests.cs`, `LocalizationTests.cs`, `SensitiveDataTests.cs` y `ServiceUnavailableTests.cs` en `src/services/Company/Company.Test/Integration/`: el documento coincide con contracts/company-api.openapi.yaml, los mensajes salen en los dos idiomas, la base y el bus inaccesibles responden 503, y ni la telemetría ni los registros incluyen contraseñas, correos, RFC, CURP o direcciones, con cada librería. Corregir lo que falle
- [X] T070 [P] Escribir `src/services/Company/Company.Test/Integration/MessagingScriptTests.cs`: `messaging.sql` se ejecuta dos veces sin error y coincide con el esquema que esperan Wolverine y el modelo de MassTransit, para detectar cambios al actualizar versiones
- [ ] T071 Aplicar a `src/services/Company/Company.Test/` la mitigación de CRR0054 de `CLAUDE.md`: toda llamada asíncrona se espera con `await` en un método `async Task`, sin descartes ni desactivar la regla. Comprobar que no quedan llamadas sin esperar y, con CodeRush en Visual Studio, que no hay avisos CRR0054 — **Avance**: sin llamadas pendientes de esperar; falta confirmar los avisos en Visual Studio
- [X] T072 Ejecutar `dotnet build NetErp.slnx` y `dotnet test NetErp.slnx` sin advertencias ni fallos, y actualizar el grafo de `graphify-out/` con `graphify update .` — **Resultado**: compila sin advertencias, pasan las 548 pruebas en un contenedor Linux y el grafo ya incluye Company
- [X] T073 **Requiere aprobación del responsable**: aplicar `specs/003-company/sql/tax-regimes.sql` y `specs/003-company/sql/messaging.sql` en la base real, según la sección 2 de `specs/003-company/quickstart.md`
- [X] T074 **Requiere aprobación del responsable**, porque da de alta empresas en `erp`: recorrer `specs/003-company/quickstart.md` completo, con las cuatro combinaciones de librerías, y anotar los resultados de SC-001 a SC-008 y los identificadores creados, para que el responsable decida si los conserva o los borra (depende de T066, T068 y T073)
- [X] T075 Actualizar el estado de Company en `specs/README.md` (depende de T074)
- [ ] T076 Mover los contratos de `src/infrastructure/Commons/Messaging/Contracts/` que no son de uso general (T012) a `src/services/Addresses/Addresses.Application/Contracts/` y `src/services/Identity/Identity.Application/Contracts/`, con una copia propia en `src/services/Company/Company.Application/Contracts/`. Darles un nombre fijo con `MessageNameAttribute`, que Wolverine escribe con `MessageNameSerialization`, y comprobar las copias en `src/services/Company/Company.Test/Unit/ContractCopiesTests.cs`
- [X] T077 [P] Generar `specs/003-company/contracts/company.bruno.json` con los endpoints de Company publicados en el Gateway, según las consideraciones de exportación a `Bruno` de `CLAUDE.md`

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)** → **Foundational (Phase 2)** → historias → **Polish (Phase 8)**
- La fase 2 bloquea todas las historias: incluye lo más incierto, la interoperabilidad de las dos librerías

### User Story Dependencies

```text
US1 → US2 → US3 → US4 → US5
```

- Las historias son pasos consecutivos de una misma saga, así que en Company van en orden
- El trabajo de los participantes es independiente y puede adelantarse: Identity (T037, T040 a T042, T059, T062 y T063) y Addresses (T045, T046, T048 a T051) solo necesitan la fase 2

### Within Each User Story

- Las pruebas se escriben y fallan antes de implementar
- Domain → Application → Infrastructure → Api

### Parallel Opportunities

- Fase 2: T012 a T019 casi por completo; T024 y T025, una librería cada una
- Tras la fase 2, tres frentes: Company, Addresses e Identity
- En cada historia, todas las pruebas marcadas [P]

---

## Parallel Example: después de la fase 2

```bash
# Tres frentes, en proyectos distintos:
Task: "T030 a T036: validación de la empresa en src/services/Company/"
Task: "T045, T046, T048 a T051: participante de Addresses"
Task: "T037, T040 a T042: participante de Identity"
```

---

## Implementation Strategy

### MVP

El MVP son las cinco historias. HU1 sola rechaza empresas inválidas, pero no da de alta ninguna: el valor aparece al terminar HU5 (T064).

### Incremental Delivery

1. Fases 1 y 2: comprobar el emulador con el SQL Server de `localhost`, y que Wolverine y MassTransit se entienden. **Detenerse si T011, T022 o T023 no pasan**: todo lo demás depende de ellas
2. HU1 y HU2: rechazos completos, sin crear nada
3. HU3 y HU4: dirección y empresa, con su reversión
4. HU5: alta completa
5. Fase 8: publicación en el Gateway y validación

---

## Notes

- Confirmar cambios (commit) después de cada tarea o grupo lógico, en la rama `003-company`
- `messaging.sql` contiene DDL generado por las librerías: no editar sus secciones 1 y 2 a mano
- Tocan el servidor o la base real, y requieren aprobación del responsable: T011 (el emulador usa `sa`), T073 (scripts en `erp`) y T074 (altas de prueba en `erp`)
