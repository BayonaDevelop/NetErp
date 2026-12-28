# Contrato de mensajes: alta de empresa

**Plan**: [plan.md](../plan.md) | **Decisiones**: [R4](../research.md#r4-interoperabilidad-entre-wolverine-y-masstransit), [R7](../research.md#r7-contraseña-y-datos-personales), [R8](../research.md#r8-mensajes-repetidos-y-fuera-de-orden)

Cada mensaje pertenece al participante que lo atiende o lo responde, en `Addresses.Application.Contracts` o `Identity.Application.Contracts`. Company tiene su propia copia de todos en `Company.Application.Contracts`. En `Saga.Contracts` solo están los tipos de uso general: `ISagaMessage`, `ILocalizedMessage`, `MessageOutcome`, `MessageErrorDTO` y `MessageNameAttribute`. Dentro de los mensajes, `ISagaMessage` e `ILocalizedMessage` conservan su nombre anterior, `urn:message:Commons.Messaging.Contracts:<Tipo>` ([spec 004](../../004-saga/contracts/saga-module.md)).

Sobre de MassTransit (`application/vnd.masstransit+json`), con las dos librerías. Identificador del mensaje: `urn:message:<Spec dueño>:<Tipo>`, por ejemplo `urn:message:Addresses:RegisterAddress`. Lo fija `MessageName`, no el espacio de nombres, para que las copias se reconozcan. `ContractCopiesTests` comprueba que cada copia coincide con su original.

Todos llevan `SagaId` (UUID). Los de Company a un participante llevan también `Language` (`es-MX` o `en-US`).

| Mensaje | Cola | De → a | Contenido |
| :--- | :--- | :--- | :--- |
| `ValidateUser` | `validate-user` | Company → Identity | `Email`, `Password`, `RoleName` (`ADMIN`) |
| `UserValidated` | `user-validated` | Identity → Company | `Outcome`, `Errors`, `PasswordHash`, `RoleId` |
| `RegisterAddress` | `register-address` | Company → Addresses | `Address` (`AddressDataDTO`: los datos del alta de la spec 001) |
| `AddressRegistered` | `address-registered` | Addresses → Company | `Outcome`, `Errors`, `AddressId` |
| `RegisterUser` | `register-user` | Company → Identity | `CompanyId`, `Email`, `PasswordHash`, `RoleId` |
| `UserRegistered` | `user-registered` | Identity → Company | `Outcome`, `Errors`, `UserId` |
| `ReleaseUser` | `release-user` | Company → Identity | `CompanyId` (vacío si la empresa no llegó a guardarse) |
| `UserReleased` | `user-released` | Identity → Company | — |
| `ReleaseAddress` | `release-address` | Company → Addresses | — |
| `AddressReleased` | `address-released` | Addresses → Company | — |

## Reglas

- `ValidateUser` cubre las dos consultas de FR-022: la validación del correo y la contraseña, y el identificador del rol por su nombre.
- `Outcome`: `Succeeded`, `Rejected` (hay errores de validación), `Unavailable` (la base del participante no responde) o `Failed` (error inesperado o rol inexistente). Con otro valor que `Succeeded`, los identificadores van vacíos.
- `Errors`: lista de `MessageErrorDTO` (`Field`, `Message`), ya traducidos. `Field` es relativo a la sección; Company le antepone `Address` o `User`.
- Los participantes responden aunque el mensaje llegue repetido, con el mismo resultado.
- `ReleaseUser` y `ReleaseAddress` responden con éxito aunque no haya nada que liberar. Si fallan, no responden: Company los reenvía.
- `ValidateUser` vence a los 30 segundos y no pasa por el outbox ni por la cola de mensajes fallidos. Los demás vencen en 1 hora.
- Prefijo de colas: `Messaging:QueuePrefix`, vacío salvo en las pruebas.

## Propiedades de las colas

`LockDuration` 1 minuto, `MaxDeliveryCount` 5, sin sesiones ni detección de duplicados, `DeadLetteringOnMessageExpiration` falso. Con Wolverine, la cola de mensajes fallidos está desactivada, porque usaría una cola propia que no existe; los reenvíos de la saga cubren lo perdido. `DefaultMessageTimeToLive`: 30 segundos en `validate-user` y 1 hora en las demás.
