# Data Model: Company (Alta de empresas)

**Plan**: [plan.md](plan.md) | **Spec**: [spec.md](spec.md) | **Scripts**: [tax-regimes.sql](sql/tax-regimes.sql), [messaging.sql](sql/messaging.sql)

Todas las entidades son clases `partial` con propiedades de navegación `virtual`.

## Company (`[business].[Company]`)

| Campo | Tipo C# | Columna | Reglas |
| :--- | :--- | :--- | :--- |
| `Company.Id` | `long` | `bigint IDENTITY` | Clave; la genera la base |
| `Company.AddressId` | `long?` | `bigint NULL` | El alta siempre lo guarda |
| `Company.Rfc` | `string` | `varchar(13)`, único | Obligatorio. Sin espacios y en mayúsculas. Formato `^[A-ZÑ&]{3,4}\d{6}[A-Z0-9]{3}$`: 12 caracteres, persona moral; 13, física |
| `Company.Curp` | `string?` | `nvarchar(18) NULL` | Opcional, solo para persona física. Sin espacios y en mayúsculas. Formato `^[A-Z]{4}\d{6}[HMX][A-Z]{5}[A-Z0-9]\d$` |
| `Company.LegalName` | `string` | `nvarchar(max)` | Obligatorio; solo espacios cuenta como faltante |
| `Company.CommercialName` | `string?` | `nvarchar(max) NULL` | Opcional; vacío se guarda como nulo |
| `Company.TaxRegime` | `string?` | `nvarchar(3) NULL`, FK a `TaxRegimes` | Obligatorio en el alta. Existe en el catálogo y aplica al tipo de persona |
| `Company.Status` | `int` | `int`, por defecto 1 | Siempre 1 (activa); no se pide |
| `Company.Regime` | `TaxRegime?` | — | Navegación |

El nombre de la restricción única de `Rfc` se consulta en la base real; el código reconoce la violación por el número de error (2601 o 2627), no por el nombre.

## TaxRegime (`[sat].[TaxRegimes]`)

| Campo | Tipo C# | Columna | Reglas |
| :--- | :--- | :--- | :--- |
| `TaxRegime.Code` | `string` | `nvarchar(3)` | Clave; 3 dígitos |
| `TaxRegime.Description` | `string` | `nvarchar(200)` | Obligatorio |
| `TaxRegime.AppliesToIndividuals` | `bool` | `bit` | Aplica a personas físicas |
| `TaxRegime.AppliesToLegalEntities` | `bool` | `bit` | Aplica a personas morales |
| `TaxRegime.Companies` | `ICollection<Company>` | — | Navegación |

Solo lectura para el servicio.

## SagaInstance (`[messaging].[SagaInstances]`)

Genérica: la usa quien orquesta una saga. Vive en `Commons`.

| Campo | Tipo C# | Columna | Reglas |
| :--- | :--- | :--- | :--- |
| `SagaInstance.Id` | `Guid` | `uniqueidentifier` | Clave; UUID v7 generado por el servicio |
| `SagaInstance.SagaType` | `string` | `varchar(100)` | `company.registration` en esta spec |
| `SagaInstance.Status` | `string` | `varchar(20)` | `Running`, `Compensating`, `Completed` o `Failed` |
| `SagaInstance.Step` | `string` | `varchar(100)` | Paso actual, con el nombre que defina cada saga |
| `SagaInstance.Data` | `string?` | `nvarchar(max)`, JSON | Datos de la saga; al terminar, solo identificadores |
| `SagaInstance.Failure` | `string?` | `nvarchar(max)`, JSON | Motivo y errores de validación |
| `SagaInstance.Language` | `string` | `varchar(10)` | Idioma de la petición |
| `SagaInstance.Attempts` | `int` | `int`, por defecto 0 | Reenvíos del paso actual |
| `SagaInstance.CreatedAt` | `DateTime` | `datetime2(7)` | UTC |
| `SagaInstance.StepStartedAt` | `DateTime` | `datetime2(7)` | UTC; inicio del paso actual |
| `SagaInstance.NextAttemptAt` | `DateTime?` | `datetime2(7) NULL` | Próxima revisión; nulo al terminar |
| `SagaInstance.RowVersion` | `byte[]` | `rowversion` | Control de concurrencia |

## SagaOperation (`[messaging].[SagaOperations]`)

Genérica: la usa cada participante para reconocer mensajes repetidos o fuera de orden. Vive en `Commons`.

| Campo | Tipo C# | Columna | Reglas |
| :--- | :--- | :--- | :--- |
| `SagaOperation.SagaId` | `Guid` | `uniqueidentifier` | Clave, con `Operation` |
| `SagaOperation.Operation` | `string` | `varchar(100)` | `addresses.register-address` o `identity.register-user` |
| `SagaOperation.ResourceId` | `string?` | `varchar(64) NULL` | Identificador de lo creado o usado, como texto |
| `SagaOperation.IsNew` | `bool` | `bit` | Verdadero si esta saga creó el recurso |
| `SagaOperation.CreatedAt` | `DateTime` | `datetime2(7)` | UTC |
| `SagaOperation.ReleasedAt` | `DateTime?` | `datetime2(7) NULL` | UTC; con valor, la operación está revertida |

## Estados de la saga `company.registration`

```mermaid
stateDiagram-v2
  [*] --> ValidatingUser: ValidateUser
  ValidatingUser --> Failed: errores o vencimiento
  ValidatingUser --> RegisteringAddress: válido / RegisterAddress
  RegisteringAddress --> RegisteringUser: guarda la empresa / RegisterUser
  RegisteringAddress --> Releasing: error, vencimiento o RFC repetido
  RegisteringUser --> Completed: usuario creado
  RegisteringUser --> Releasing: error o vencimiento, borra la empresa
  Releasing --> Failed: usuario y dirección liberados
  Completed --> [*]
  Failed --> [*]
```

| `Step` | `Status` | Orden enviada | Al vencer |
| :--- | :--- | :--- | :--- |
| `ValidatingUser` | `Running` | `ValidateUser` | `Failed`; no hay nada que revertir |
| `RegisteringAddress` | `Running` | `RegisterAddress` | `Releasing` |
| `RegisteringUser` | `Running` | `RegisterUser` | `Releasing` |
| `Releasing` | `Compensating` | `ReleaseUser` y `ReleaseAddress`, las que falten | Se reenvían |
| `Completed` | `Completed` | — | — |
| `Failed` | `Failed` | — | — |

Cada transición guarda la saga, el cambio en `Company` y los mensajes salientes en una sola transacción.

Una dirección rechazada pasa también por `Releasing`: liberar algo que no se creó responde con éxito, y así hay un solo camino de reversión.

**`Data`** (`CompanyRegistrationData`): empresa, dirección, correo, hash de la contraseña, identificador del rol, identificadores de dirección, empresa y usuario, y qué se ha liberado ya.

**`Failure`** (`SagaFailure`): `Reason` (`Rejected` → 400, `Unavailable` → 503, `Inconsistent` → 500) y los errores por campo.

## Cambios en entidades existentes

Ninguno en las tablas de Addresses ni de Identity. `AddressesDbContext` e `IdentityDbContext` agregan `SagaOperation`; `CompanyDbContext`, `SagaInstance` y las entidades del outbox de MassTransit.
