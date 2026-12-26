# Research: Company (Alta de empresas)

**Plan**: [plan.md](plan.md) | **Spec**: [spec.md](spec.md)

"001 Rn" y "002 Rn" son decisiones de [Addresses](../001-addresses/research.md) y de [Identity](../002-identity/research.md).

Lo marcado como **comprobado** se probó el 2026-12-25 con un programa desechable en .NET 11, el emulador de Azure Service Bus 2.0.1 y SQL Server 2022, no solo con la documentación.

## R1. Paquetes nuevos

- **Decision**:

  | Paquete | Versión | Licencia |
  | :--- | :--- | :--- |
  | `WolverineFx`, `.AzureServiceBus`, `.EntityFrameworkCore`, `.SqlServer`, `.RuntimeCompilation` | 7.4.3 | MIT |
  | `MassTransit`, `.Azure.ServiceBus.Core`, `.EntityFrameworkCore` | 8.5.13 | Apache 2.0 |

- **Rationale**: ambos conjuntos funcionan juntos en .NET 11 (**comprobado**). `RuntimeCompilation` es necesario porque Wolverine 7 no genera sus manejadores en ejecución por omisión y no arranca sin él (**comprobado**).
- **Confirmado por el responsable** (2026-12-25): MassTransit 8.5.13.
- **Riesgo aceptado**: MassTransit 9 es comercial y su editor solo compromete correcciones de la versión 8 hasta el final de 2026. Conviene que el responsable decida antes de producción si compra la licencia o deja solo Wolverine; cambiar es modificar un secret.
- **Alternatives considered**: MassTransit 9.3.1, descartado por la licencia.

## R2. Saga orquestada por Company

- **Decision**: Company dirige la saga y guarda su estado. La lógica es una clase propia en `Company.Application`, que recibe una respuesta y decide el siguiente paso; no usa las sagas nativas de Wolverine ni de MassTransit.
- **Rationale**: las sagas nativas obligarían a escribir la lógica dos veces y guardarían estados incompatibles. Así, un alta que empezó con una librería puede terminar con la otra.
- **Alternatives considered**: coreografía (cada servicio reacciona a eventos), descartada: nadie sabría cuándo responder al usuario ni qué compensar.

## R3. Reversión atómica

- **Decision**: la atomicidad se garantiza por tramos:
  1. En una sola transacción de Company se borra la empresa, la saga pasa a `Compensating` y se guardan en el outbox las órdenes `ReleaseUser` y `ReleaseAddress`. Ocurre todo o nada.
  2. Cada participante deshace lo suyo y lo registra en una sola transacción de su base.
  3. Si falta una respuesta, Company reenvía la orden hasta recibirla (R6).
- **Rationale**: ninguna transacción puede abarcar tres servicios. Lo que sí se garantiza es que una reversión iniciada siempre termina completa. El usuario se crea al final, así que nadie puede entrar a una empresa a medias.
- **Respuesta del endpoint**: responde en cuanto la saga pasa a `Compensating`, con el motivo de `SagaFailure` (400, 500 o 503). No espera a los participantes: si el que falló está detenido, la reversión no termina hasta que vuelve.
- **Límite conocido**: durante la reversión, que normalmente dura menos de un segundo, la dirección y el usuario pueden existir todavía. Un reintento inmediato con el mismo correo puede rechazarse.
- **Alternatives considered**: transacción distribuida (MSDTC), descartada: no existe en contenedores Linux ni con Azure Service Bus.

## R4. Interoperabilidad entre Wolverine y MassTransit

- **Decision**: formato de sobre de MassTransit (`application/vnd.masstransit+json`) en todas las colas. Wolverine lo lee y escribe con `UseMassTransitInterop`. Cada participante define sus mensajes en `[spec].Application.Contracts` y Company tiene su propia copia, así ningún servicio depende del código de otro.
- **Reglas que impone** (**comprobadas** en ambos sentidos, con acentos y objetos anidados):
  - Una cola por tipo de mensaje: Wolverine no deduce el tipo del sobre de MassTransit y lo toma de la cola (`DefaultIncomingMessage<T>()`).
  - Solo colas, sin temas: `ConfigureConsumeTopology = false` en MassTransit y `SystemQueuesAreEnabled(false)` en Wolverine.
  - Sin petición y respuesta de las librerías: la respuesta es otro mensaje, a una cola fija, con el identificador de la saga.
  - Todo servicio con Wolverine debe escuchar al menos una cola; si no, falla al enviar.
  - Con Wolverine no se debe usar `RegisterInteropMessageAssembly`: nombraría todos los mensajes con su interfaz común, `ISagaMessage`, y los leería como un solo tipo (**comprobado**; lo vigila `OutboxPersistenceTests`).
  - Wolverine compila cada manejador con su primer mensaje y tarda varios segundos, así que la primera alta vencía. `WolverineWarmUp` los compila al arrancar (**comprobado**).
  - Las copias están en espacios de nombres distintos, así que cada mensaje lleva un nombre fijo, `MessageName` (`Addresses:RegisterAddress`). MassTransit lo reconoce porque hereda de `MessageUrnAttribute`. Wolverine siempre escribe el espacio de nombres: `MessageNameSerialization` lo sustituye en el sobre. Sin ello, MassTransit no atiende lo que envía Wolverine (**comprobado**; lo vigila `InteroperabilityTests`).
  - Cambiar un `MessageName` obliga a desplegar a la vez los servicios que lo usan, con las colas vacías.
- **Alternatives considered**: JSON sin sobre en ambas, descartado: pierde identificador, vencimiento y seguimiento, y pide serializadores propios. Contratos compartidos en `Commons`, descartado por el responsable: solo admite los de uso general. Que Company haga referencia a los proyectos `Application` de los participantes, descartado: dependería de su código interno.

## R5. Outbox y tablas en el esquema `messaging`

- **Decision**: solo quien orquesta usa el outbox de la librería: `IDbContextOutbox<T>` en Wolverine y el outbox de EF Core en MassTransit. Los participantes no lo necesitan: procesan el mensaje y luego lo confirman; si caen antes de responder, el mensaje se entrega otra vez y contestan lo mismo (R8).
- **Rationale**: lo que se revierte en la base no se envía, y lo guardado sin enviar se recupera (**comprobado** con las dos librerías).
- **Tablas genéricas**: las tablas de ambas librerías guardan cualquier mensaje. Las dos propias, `SagaInstances` y `SagaOperations`, usan `SagaType`, `Operation` y JSON, sin columnas de una spec concreta.
- **Un solo esquema para varias aplicaciones**: la documentación de Wolverine recomienda uno por aplicación, porque comparten la recuperación de mensajes. Aquí es seguro porque no se usa su inbox duradero (se escucha con `ProcessInline`) y porque todos los servicios registran las mismas colas. **Comprobado**: con dos aplicaciones en el esquema, una envía el mensaje que la otra dejó pendiente al apagarse. Una spec futura no debe activar `UseDurableInbox` sin revisar este punto.
- **Sin creación automática**: `AutoBuildMessageStorageOnStartup = AutoCreate.None`. Las tablas las crea el responsable con [messaging.sql](sql/messaging.sql), generado por las propias librerías. **Comprobado**: se puede ejecutar dos veces y coincide con lo que espera Wolverine.
- **Nombre del esquema**: `messaging`, en la base `erp`, confirmado por el responsable.

## R6. Tiempos, reintentos y espera del endpoint

- **Decision**:

  | Situación | Valor |
  | :--- | :--- |
  | Tiempo máximo de cada paso de ida | 10 segundos; al vencer, se compensa |
  | Reenvío de un paso de ida sin respuesta | cada 3 segundos (`ValidateUser` no se reenvía: R7) |
  | Reenvío de una compensación sin respuesta | 5 segundos, y se duplica hasta un máximo de 5 minutos; sin límite de intentos |
  | Aviso en la telemetría | nivel `Error` desde el quinto intento de compensación, con los identificadores de saga, empresa, dirección y usuario |
  | Espera del endpoint | hasta que la saga pasa a `Completed`, `Failed` o `Compensating`, con un máximo de 35 segundos, más que los tres pasos de ida juntos (30); consulta el estado cada 100 ms |
  | Envío directo de `ValidateUser` | máximo 10 segundos; si el bus falla o no responde, `ServiceUnavailableException` (503) |

- **Rationale**: consultar la tabla funciona aunque la respuesta la procese otra instancia, y no necesita otro componente. Un servicio en segundo plano (`SagaRecoveryService`) atiende los vencimientos. Si quien llama se desconecta, la saga continúa.
- **Alternatives considered**: mensajes programados de cada librería, descartados: usan mecanismos distintos y no interoperan.

## R7. Contraseña y datos personales

- **Decision**: `ValidateUser` lleva la contraseña a Identity, que la valida y devuelve su hash. A partir de ahí solo se usa el hash. Ese mensaje no pasa por el outbox, vence a los 30 segundos, no se reenvía y su manejador atrapa cualquier error, para que nunca acabe en la cola de mensajes fallidos.
- Al terminar la saga, `SagaInstances.Data` conserva solo los identificadores de empresa, dirección y usuario.
- **Límite conocido**: la contraseña está unos milisegundos en el bus. En Azure viaja y se guarda cifrada; en el emulador, no sale del equipo.
- **Alternatives considered**: calcular el hash en Company, descartado: duplicaría las reglas de Identity. Cifrar el campo con otra clave compartida, descartado por complejidad.

## R8. Mensajes repetidos y fuera de orden

- **Decision**: cada participante guarda en `SagaOperations` qué hizo por cada saga, en la misma transacción que el cambio.
  - Mensaje repetido: devuelve el resultado guardado sin repetir el trabajo.
  - Liberación que llega antes que el alta: guarda la fila ya liberada; el alta que llegue después se rechaza.
  - Liberación repetida: responde con éxito.
- Company descarta la respuesta que no corresponde al paso actual, y `RowVersion` evita que dos respuestas avancen la misma saga.

## R9. Direcciones compartidas

- **Decision**: Addresses decide si borra: solo si esa saga creó la dirección (`IsNew`) y ninguna otra operación vigente la usa. `RegisterAddress` y `ReleaseAddress` toman un bloqueo de aplicación (`sp_getapplock`) dentro de su transacción.
- **Rationale**: cubre dos altas simultáneas con la misma dirección (FR-013). Consultar a Company desde Addresses crearía una dependencia circular.
- **Límite conocido**: si alguien registra la misma dirección con `POST /api/v1/addresses` justo durante la reversión, recibe un identificador que se borra después. La spec solo protege a otras empresas.
- **Límite conocido**: si dos altas comparten una dirección nueva y ambas se revierten, la dirección puede quedar sin empresa: la primera la conserva porque la segunda la usa, y la segunda no la creó. No afecta a altas posteriores, que la reutilizan.

## R10. Errores de la empresa y del usuario en una respuesta

- **Decision**: el validador del alta comprueba los datos de la empresa y envía el command `ValidateAdministratorCommand`, que crea la saga, envía `ValidateUser` y espera la respuesta. `ValidationFilter<T>` devuelve todos los errores juntos. El manejador del command continúa esa misma saga.
- Los errores se prefijan con su sección: `user.email`, `address.street.name`.
- Si falta la sección del usuario, no se envía el mensaje. Si Identity no responde, el resultado es 503, aunque haya errores de la empresa.
- Una saga cuya validación falla queda en `ValidatingUser` hasta que el servicio de recuperación la cierra, a los 10 segundos, y borra sus datos.

## R11. Secrets y Docker Compose

- **Decision**: en `neterp-company`, `neterp-addresses` y `neterp-identity`:

  | Clave | Contenido |
  | :--- | :--- |
  | `Messaging:Provider` | `Wolverine` o `MassTransit`. Obligatoria; otro valor impide arrancar |
  | `AzureServiceBus:ConnectionString` | Cadena de conexión del bus |
  | `AzureServiceBus:AdministrationConnectionString` | Solo para el emulador, que administra las colas en otro puerto. En Azure se deja vacía |

  En `neterp-company`, además, `AzureServiceBus:EmulatorSqlPassword`: la contraseña de `sa` en el SQL Server de `localhost`. `ConnectionStrings:Company` apunta a `localhost` con la base `erp`, como en las demás specs.
- Contenedor: `azure-service-bus` (`mcr.microsoft.com/azure-messaging/servicebus-emulator:2.0.1`), con los puertos 5672 y 5300 solo en `127.0.0.1`. Las colas están en `config/azure-service-bus/Config.json`.
- **SQL Server del emulador**: el de `localhost`, por decisión del responsable; no se agrega otro contenedor. `New-EnvFile.ps1` toma el servidor de `ConnectionStrings:Company` y lo convierte a `host.docker.internal`.
- **Comprobado en T011** (2026-12-25): el emulador funciona con ese servidor. Crea sus propias bases, `SbGatewayDatabase` y `SbMessageContainerDatabase00001`, y `erp` no cambia. Al arrancar borra y vuelve a crear `SbGatewayDatabase`. Escribe la contraseña de `sa` en los registros del contenedor: no se deben compartir.
- `New-EnvFile.ps1` cambia `localhost` por `azure-service-bus` en las cadenas del bus. Dentro de Docker Compose las direcciones usan los puertos del contenedor, que son los mismos.
- Si el bus tarda en arrancar, Wolverine reintenta 20 veces antes de rendirse (**comprobado** que reintenta); los tres servicios usan `restart: on-failure`.
- El emulador no conserva los mensajes al reiniciarse: los reenvíos de R6 lo cubren.
- Levantarlo implica aceptar la licencia del emulador (`ACCEPT_EULA`).

## R12. Pruebas

- **Decision**:
  - **Unitarias**: transiciones de la saga y validadores.
  - **Integración**: contra las bases `-test`, sin bus. Un doble de `IMessageSender` y de `IMessageOutbox` hace de participante. `OutboxPersistenceTests` y `SensitiveDataTests` usan el outbox real de cada librería. Los tres servicios comparten la tabla `messaging.SagaOperations`, así que sus pruebas esperan turno con un bloqueo común.
  - **Broker** (categoría `Broker`): contra el emulador de Docker Compose, con colas de prefijo único (`Messaging:QueuePrefix`) que se borran al terminar. Prueban las cuatro combinaciones de emisor y receptor, y el alta completa con cada librería.
- **Rationale**: `CLAUDE.md` prohíbe que las pruebas creen contenedores de SQL Server; el emulador se levanta aparte. Si no está disponible, esas pruebas fallan con un mensaje que lo indica.

## R13. Catálogo de regímenes fiscales

- **Decision**: tabla `[sat].[TaxRegimes]`, consultada por clave en cada alta, sin caché.
- **Rationale**: son 19 filas y el alta es poco frecuente.

## R14. Salud y telemetría

- **Decision**: el endpoint de salud informa solo `self` y `database`. MassTransit agrega su propia comprobación, así que `MapHealthEndpoint` filtra por nombre.
- La telemetría agrega las fuentes `Wolverine` y `MassTransit`, que registran tipos e identificadores, no el contenido de los mensajes.
