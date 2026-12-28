# Contrato: módulo `Saga`

Lo que `Saga` ofrece a los servicios y lo que no puede cambiar entre ellos. No hay endpoints nuevos: los contratos HTTP y las colecciones de Bruno de las specs [001](../../001-addresses/contracts), [002](../../002-identity/contracts) y [003](../../003-company/contracts) siguen vigentes sin cambios.

## Quién puede depender de `Saga`

| Proyecto | Depende de `Saga` |
| :--- | :--- |
| `[spec].Application` e `[spec].Infrastructure` de un servicio que dirige una saga o participa en ella | Sí, directamente |
| `[spec].Api` y `[spec].Test` de ese servicio | A través de los anteriores |
| `Commons`, `Gateway`, `Gateway.Test` y los proyectos `Domain` | No |

Ningún servicio usa Wolverine ni MassTransit directamente.

## Servicio que participa en una saga

| Necesita | Usa |
| :--- | :--- |
| Registrar sus manejadores | `RegistrationOfMessageHandlers(Assembly)` |
| Declarar los mensajes que atiende y envía | `RegistrationOfMessaging<TContext>(configuration, configure)` |
| Atender un mensaje | `IMessageHandler<TMessage>` |
| Responder | `IMessageSender` y `MessageResult<TValue>` |
| No repetir una operación | `ISagaOperationStore` |
| Mapear su tabla | `ModelBuilder.AddSagaParticipation()` |

## Servicio que dirige una saga

Además de sus manejadores de respuestas:

| Necesita | Usa |
| :--- | :--- |
| Declarar los mensajes y el outbox | `RegistrationOfOrchestratorMessaging<TContext>(configuration, specName, configure)` |
| Mapear sus tablas | `ModelBuilder.AddSagaOrchestration()` |
| Definir pasos, transiciones y plazos | Una clase que hereda de `SagaBase<TData>` e implementa `ISaga<TSaga>` |
| Guardar sus propios datos con la saga | Una clase que hereda de `SagaStore<TSaga, TContext>` y redefine `ApplyChangesAsync` |
| Registrar el almacén, la espera y la recuperación | `RegistrationOfSaga<TSaga, TStore>()` |
| Indicar cuánto espera una petición | `SagaTimeouts`, registrado por la spec |

Garantías de `SagaStore.SaveAsync`:

- La saga, los datos de la spec y los mensajes se guardan juntos o no se guarda nada.
- Devuelve `Conflict` si otro proceso cambió la saga desde que se leyó, y `DuplicateKey` si los datos repiten un valor único. En ambos casos no se guarda nada.

## Lo que se mantiene igual

| Elemento | Valor |
| :--- | :--- |
| Nombres y contenido de los mensajes | Los de [messages.md](../../003-company/contracts/messages.md) |
| Interfaces que MassTransit escribe en cada mensaje | `urn:message:Commons.Messaging.Contracts:ISagaMessage` y `urn:message:Commons.Messaging.Contracts:ILocalizedMessage`. Son nombres fijos: no siguen a la clase |
| Colas | Nombre del mensaje en kebab-case, con el prefijo de `Messaging:QueuePrefix` |
| Tablas | Las del esquema `messaging`, sin scripts nuevos |
| Configuración | `Messaging:Provider`, `Messaging:QueuePrefix`, `AzureServiceBus:ConnectionString` y `AzureServiceBus:AdministrationConnectionString` |
