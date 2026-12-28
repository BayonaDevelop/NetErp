# Data model: Saga

No cambia ninguna tabla. Este documento describe las piezas generales de una saga y el destino de cada clase que se mueve. Los motivos están en [research.md](research.md).

## Tablas (sin cambios)

| Tabla | Entidad | Quién la usa |
| :--- | :--- | :--- |
| `messaging.SagaInstances` | `SagaInstance` | Quien dirige una saga |
| `messaging.SagaOperations` | `SagaOperation` | Quien participa en una saga |
| Tablas de outbox de Wolverine y MassTransit | Propias de cada librería | Quien dirige una saga |

Se definen en [messaging.sql](../003-company/sql/messaging.sql), y sus campos en el [modelo de datos de Company](../003-company/data-model.md).

## Mecanismos generales de una saga

Espacio de nombres `Saga.Orchestration`.

### `ISaga<TSaga>`

| Miembro | Descripción |
| :--- | :--- |
| `SagaType` (estático) | Texto que identifica el tipo de saga en la base |
| `Restore(SagaInstance)` (estático) | Reconstruye la saga desde su registro guardado |
| `Instance` | Registro guardado |
| `Messages` | Mensajes que genera la transición actual |
| `Retry(now)` | Atiende un plazo vencido; devuelve falso si aún no vence |
| `IsReleaseStuck` | Verdadero si la reversión lleva demasiados intentos; el límite lo define la spec |
| `LogPendingRelease(ILogger)` | Escribe el aviso de reversión atascada con los identificadores de la spec, sin datos personales |

### `SagaBase<TData>`

Clase abstracta con lo que toda saga repite: `Id`, `Step`, `Status`, `Data`, `Failure`, `Messages`, y los métodos protegidos para cambiar de paso, actualizar los datos, registrar el fallo y agregar mensajes. `Data` y `Failure` se guardan como JSON, con el formato actual.

### `SagaSaveResult`

| Valor | Significado |
| :--- | :--- |
| `Saved` | Se guardó todo |
| `Conflict` | Otro proceso cambió la saga; no se guardó nada |
| `DuplicateKey` | Los datos de la spec repiten un valor único; no se guardó nada. Antes, `DuplicateCompany` |

No se guarda en la base, así que cambiar su nombre no afecta a las sagas en curso.

### `SagaFailure`

| Campo | Descripción |
| :--- | :--- |
| `Reason` | `Rejected`, `Unavailable` o `Inconsistent`; se guarda como texto |
| `Errors` | Campo y mensaje de cada error; solo con `Rejected` |

Se convierte en la excepción que ya traduce `Commons`: 400, 503 o 500.

### `SagaTimeouts`

| Campo | Descripción | Valor en Company |
| :--- | :--- | :--- |
| `Request` | Límite de toda la petición | 35 s |
| `PollingInterval` | Tiempo entre consultas a la saga | 100 ms |

Los valores los define la spec. `RegistrationTimeouts`, de Company, hereda de esta clase y agrega `UserValidation` (10 s).

### Estados

Sin cambios. Los pasos son de cada spec; los estados son generales:

```text
Running ──► Completed
   │
   ├──────► Failed                    (falla antes de que haya algo que revertir)
   └──► Compensating ──► Failed       (se reintenta hasta completar la reversión)
```

## Clases que pasan de `Commons` a `Saga`

| Origen | Destino |
| :--- | :--- |
| `Commons.Messaging.Contracts`: `ILocalizedMessage`, `ISagaMessage`, `MessageErrorDTO`, `MessageNameAttribute`, `MessageOutcome` | `Saga.Contracts` |
| `Commons.Messaging`: `AzureServiceBusSettings`, `IMessageHandler`, `IMessageOutbox`, `IMessageSender`, `MessageDispatcher`, `MessageResult`, `MessageRoute`, `MessagingBuilder`, `MessagingModelExtensions`, `MessagingProvider`, `MessagingSettings`, `QueueNames` | `Saga.Messaging` |
| `Commons.Messaging.MassTransit`: `MassTransitConsumer`, `MassTransitOutbox`, `MassTransitRegistration`, `MassTransitSender` | `Saga.Messaging.MassTransit` |
| `Commons.Messaging.Wolverine`: `MessageNameSerialization`, `WolverineHandler`, `WolverineOutbox`, `WolverineRegistration`, `WolverineSender`, `WolverineWarmUp` | `Saga.Messaging.Wolverine` |
| `Commons.Messaging.Sagas`: `SagaInstance`, `SagaInstanceConfiguration`, `SagaStatus` | `Saga.Orchestration` |
| `Commons.Messaging.Sagas`: `ISagaOperationStore`, `ISagaTransaction`, `SagaOperation`, `SagaOperationConfiguration`, `SagaOperationStore`, `SagaTransaction` | `Saga.Participation` |
| `Commons.AppServices.MessagingServicesExtensions` | `Saga.AppServices` |
| Dos textos de `Commons.Resources.CommonMessages` | `Saga.Resources.SagaMessages` |

Nuevas: `Saga.AppServices.MessageHandlersServicesExtensions` (`RegistrationOfMessageHandlers`) y `Saga.AppServices.SagaServicesExtensions` (`RegistrationOfSaga`).

## Clases que pasan de Company a `Saga`

| Hoy, en Company | En `Saga.Orchestration` | Lo que queda en Company |
| :--- | :--- | :--- |
| `CompanyRegistrationSaga` | `ISaga<TSaga>` y `SagaBase<TData>`, extraídos de ella | `CompanyRegistrationSaga`: pasos, plazos y transiciones |
| `ISagaStore` | `ISagaStore<TSaga>` | — |
| `SagaStore` (`Infrastructure`) | `SagaStore<TSaga, TContext>` | `CompanyRegistrationStore`: guarda y borra la empresa |
| `SagaWaiter` | `SagaWaiter<TSaga>` | — |
| `RegistrationTimeouts` | `SagaTimeouts`, extraída de ella | `RegistrationTimeouts`: valores del alta |
| `SagaRecovery` | `SagaRecovery<TSaga>` | — |
| `SagaRecoveryService` (`Infrastructure`) | `SagaRecoveryService<TSaga>` | — |
| `SagaSaveResult`, `SagaFailure`, `SagaFailureReason` | Mismos nombres | — |

## Destino de cada clase de `Application`

`Contracts` y `Resources` no se mueven en ningún proyecto. En los nombres con `(+Handler)` se mueven el comando o la consulta y su manejador.

### Addresses

| Destino | Clases |
| :--- | :--- |
| `Dto.Requests` | `AddressStreetDTO`, `CreateAddressDTO` |
| `Dto.Responses` | `AddressDTO`, `AddressIdDTO`, `CatalogItemDTO`, `CountryDTO`, `CreateAddressResult`, `StateDTO` |
| `Validators` | `AddressStreetValidator`, `CreateAddressValidator`, `GetCountriesQueryValidator`, `GetLocalitiesQueryValidator`, `GetMunicipalitiesQueryValidator`, `GetSettlementsQueryValidator`, `GetStatesQueryValidator`, `GetStreetsQueryValidator`, `PagedCatalogQueryValidator` |
| `Commands` | `CreateAddressCommand`, `RegisterAddressCommand`, `ReleaseAddressCommand` (+Handler) |
| `Queries` | `PagedCatalogQuery`; `GetAddressByIdQuery`, `GetCountriesQuery`, `GetLocalitiesQuery`, `GetMunicipalitiesQuery`, `GetSettlementsQuery`, `GetSettlementTypesQuery`, `GetStatesQuery`, `GetStreetsQuery`, `LocalityExistsQuery`, `SettlementTypeExistsQuery` (+Handler) |
| `MessageHandlers` | `RegisterAddressHandler`, `ReleaseAddressHandler` |
| `Common` | `AddressRegistration`, `ParentIdentifier`, `StreetResolver`, `TextExtensions` |

### Identity

| Destino | Clases |
| :--- | :--- |
| `Dto.Requests` | `CreateUserDTO`, `LoginDTO`, `RefreshTokenDTO`, `UserCredentialsDTO` |
| `Dto.Responses` | `CompanyUserDTO`, `CompanyUsersPageDTO`, `RoleDTO`, `SessionStateDTO`, `SessionTokensDTO`, `TokensDTO`, `UserDTO`, `UserIdDTO` |
| `Validators` | `CreateUserValidator`, `EmailRules`, `GetCompanyUsersQueryValidator`, `LoginValidator`, `PasswordRules`, `UserCredentialsValidator` |
| `Commands` | `CreateUserCommand`, `LoginCommand`, `LogoutCommand`, `RefreshTokenCommand`, `RegisterUserCommand`, `ReleaseUserCommand` (+Handler) |
| `Queries` | `EmailExistsQuery`, `FindRoleIdQuery`, `GetCompanyUsersQuery`, `GetLoggedOutAtQuery`, `GetRolesQuery`, `GetUserQuery`, `RoleExistsQuery` (+Handler) |
| `MessageHandlers` | `RegisterUserHandler`, `ReleaseUserHandler`, `ValidateUserHandler` |
| `Security` | Las diez que ya están ahí, más `LockoutPolicy` y `ValidatedUser` |
| `Common` | `UserRegistration` |

### Company

| Destino | Clases |
| :--- | :--- |
| `Dto.Requests` | `CompanyAddressDTO`, `CompanyAddressStreetDTO`, `CompanyUserDTO`, `RegisterCompanyDTO` |
| `Dto.Responses` | `CompanyRegisteredDTO`, `TaxRegimeDTO` |
| `Validators` | `RegisterCompanyValidator` |
| `Commands` | `RegisterCompanyCommand`, `ValidateAdministratorCommand` (+Handler) |
| `Queries` | `CompanyExistsQuery`, `GetTaxRegimeQuery` (+Handler) |
| `MessageHandlers` | `AddressRegisteredHandler`, `AddressReleasedHandler`, `UserRegisteredHandler`, `UserReleasedHandler`, `UserValidatedHandler` |
| `Saga` | `CompanyData`, `CompanyRegistrationData`, `CompanyRegistrationSaga`, `RegistrationContext`, `RegistrationServicesExtensions`, `RegistrationStep`, `RegistrationTimeouts` |
| `Common` | `TextExtensions` |
