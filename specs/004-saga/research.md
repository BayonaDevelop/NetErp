# Research: Saga

Decisiones técnicas de [plan.md](plan.md). Los nombres de clases y su destino están en [data-model.md](data-model.md).

## R1. Proyecto `Saga` y dirección de las dependencias

**Decisión**: `Saga` es una librería de clases en `src/infrastructure/Saga` que hace referencia a `Commons`. La usan `Application` e `Infrastructure` de Addresses, Identity y Company. `Commons` y `Gateway` no la conocen.

**Motivo**: la mensajería usa las excepciones y los textos localizados de `Commons` (`MessageResult`, `SagaFailure`), así que la dependencia solo puede ir en ese sentido. El Gateway hace referencia a `Commons` y hoy carga MassTransit y Wolverine sin usarlos; al separarlos deja de hacerlo (CO-003).

**Alternativas**:
- Que `Saga` no dependa de `Commons`: obligaría a duplicar las excepciones genéricas.
- Dos proyectos, uno de mensajería y otro de sagas: el responsable pidió uno, y ningún servicio usa la mensajería sin sagas.

## R2. Paquetes

**Decisión**: pasan de `Commons.csproj` a `Saga.csproj`, con las mismas versiones: `MassTransit`, `MassTransit.Azure.ServiceBus.Core`, `MassTransit.EntityFrameworkCore`, `WolverineFx`, `WolverineFx.AzureServiceBus`, `WolverineFx.EntityFrameworkCore`, `WolverineFx.RuntimeCompilation` y `WolverineFx.SqlServer`. No hay paquetes nuevos.

`Microsoft.Bcl.Cryptography` se queda en `Commons`: corrige una vulnerabilidad de una dependencia de `Microsoft.Data.SqlClient`, no de la mensajería ([002, research](../002-identity/research.md)).

## R3. Espacio de nombres raíz `Saga`

**Decisión**: el espacio de nombres raíz es `Saga`, igual que el proyecto. Los archivos lo usan solo mediante `using` al inicio, antes de la declaración del espacio de nombres; nunca con el nombre completo dentro del código.

**Motivo**: `Company.Application.Saga` y `Company.Infrastructure.Saga` también terminan en `Saga`. Un `using Saga.Contracts;` al inicio del archivo se resuelve desde la raíz y no se confunde; un `Saga.Contracts.X` escrito dentro del código sí lo haría.

**Comprobado** en un proyecto de prueba con las versiones del repositorio:
- Una clase de `Company.Application.Saga` usa `Saga.Contracts` sin ambigüedad.
- Wolverine compila en ejecución y atiende un mensaje con un manejador de `Saga.Messaging.Wolverine`, aunque la librería tiene su propio tipo `Wolverine.Saga`.

**Alternativas**: otra raíz, como `Sagas` o `Commons.Saga`. Evita el cuidado con los `using`, pero el espacio de nombres deja de coincidir con el proyecto que pidió el responsable.

## R4. El contenido de los mensajes no debe cambiar

**Decisión**: `ISagaMessage` e `ILocalizedMessage` llevan un nombre fijo con el atributo `MessageUrn` de MassTransit: `Commons.Messaging.Contracts:ISagaMessage` y `Commons.Messaging.Contracts:ILocalizedMessage`, los que tienen hoy. Una prueba nueva compara los nombres de los mensajes con esos valores.

**Motivo**: MassTransit escribe en cada mensaje el nombre de su tipo y también el de sus interfaces. El del tipo ya es fijo (`[MessageName]`), pero el de las interfaces sale de su espacio de nombres: al moverlas cambiaría, contra FR-014.

**Comprobado** en el mismo proyecto de prueba: sin el atributo, el nombre pasa a ser `Saga.Contracts:ISagaMessage`; con él, conserva el actual.

**Alternativas**: aceptar el cambio. Los consumidores reconocen el mensaje por el tipo, así que probablemente seguiría funcionando, pero FR-014 lo prohíbe y conservarlo cuesta dos líneas.

**Cambio que sí ocurre**: Wolverine usa el nombre del ensamblado como nombre de servicio en sus diagnósticos, que pasa de `Commons` a `Saga`. Ningún código del repositorio lo lee. `service.name`, el que usan los logs, las trazas y las métricas, lo define `Commons` y no cambia.

## R5. Sagas y mensajes en curso al desplegar

**Decisión**: no hace falta migración, pausa ni orden de despliegue.

**Motivo**: lo que se guarda no depende de los espacios de nombres que cambian:

| Dato guardado | De qué depende | Cambia |
| :--- | :--- | :--- |
| `SagaInstances.SagaType` | Constante `company.registration` | No |
| `SagaInstances.Data` y `Failure` | Nombres de las propiedades del JSON | No |
| `SagaInstances.Step` y `Status` | Constantes de texto | No |
| `SagaOperations` | Constantes de cada participante | No |
| Outbox de Wolverine y de MassTransit | Nombre fijo y contenido del mensaje; los contratos siguen en `[spec].Application.Contracts` | No |
| Colas | Nombre corto del tipo del mensaje | No |

La validación incluye una reversión y un mensaje del outbox pendientes, creados con la versión anterior ([quickstart, sección 6](quickstart.md#6-alta-en-curso-durante-el-despliegue)).

## R6. Registro de los manejadores de mensajes

**Decisión**: `RegistrationOfApplicationServices`, en `Commons`, deja de buscar `IMessageHandler<>`. `Saga` ofrece `RegistrationOfMessageHandlers(Assembly)`, que cada `Program.cs` llama a continuación.

**Motivo**: `Commons` no puede conocer `IMessageHandler<>` (FR-004). Una extensión aparte no cambia la firma de `RegistrationOfMessaging`, que las pruebas del bus llaman con manejadores propios.

**Alternativas**: pasar a `Commons` la lista de interfaces que buscar. Agrega un parámetro que solo usaría la mensajería.

## R7. Textos de la configuración de mensajería

**Decisión**: `MessagingProviderInvalid` y `ServiceBusConnectionStringMissing` pasan de `CommonMessages` a `SagaMessages`, con sus propios `.resx` en `es-MX` y `en-US`. Los textos no cambian.

**Motivo**: solo los usa `MessagingSettings`; dejarlos en `Commons` incumpliría FR-005.

## R8. Fuentes de trazas `Wolverine` y `MassTransit`

**Decisión**: se quedan en `ObservabilityExtensions`, en `Commons`.

**Motivo**: son dos nombres de texto, no una dependencia ni un componente de mensajería, y la regla de `CLAUDE.md` pone la telemetría común en `Commons`. Moverlos obligaría a que cada servicio agregue sus fuentes por separado y cambiaría la telemetría del Gateway, que una prueba comprueba.

## R9. Mecanismos generales de una saga

**Decisión**: en `Saga.Orchestration`, con el tipo de la saga como parámetro:

| Pieza | Qué hace | Qué aporta la spec |
| :--- | :--- | :--- |
| `ISaga<TSaga>` | Lo que los demás mecanismos necesitan de una saga: tipo, estado, mensajes, reintento y aviso | — |
| `SagaBase<TData>` | Estado, datos, fallo y mensajes; cambio de paso y conversión a JSON | Pasos, transiciones y plazos |
| `ISagaStore<TSaga>` y `SagaStore<TSaga, TContext>` | Guarda en una transacción la saga, los datos de la spec y los mensajes; recupera y lista las vencidas | `ApplyChangesAsync`, que se redefine para guardar los datos propios |
| `SagaWaiter<TSaga>` | Espera a que la saga avance | `SagaTimeouts` |
| `SagaRecovery<TSaga>` y `SagaRecoveryService<TSaga>` | Reintentan cada segundo las vencidas | `Retry` y el aviso de la saga |
| `SagaFailure` y `SagaFailureReason` | Clasifican el fallo y lo convierten en excepción | La sección a la que pertenece el error |

**Motivo**: son las piezas que Company ya tiene, separadas de lo que sabe de empresas. Los tres puntos en que dependían de su negocio se resuelven así:

1. **Guardar y borrar la empresa** en la misma transacción: `CompanyRegistrationStore` hereda de `SagaStore` y redefine `ApplyChangesAsync`.
2. **RFC duplicado**: `SagaSaveResult.DuplicateCompany` pasa a `DuplicateKey`. Company sigue interpretándolo como empresa duplicada en `AddressRegisteredHandler`.
3. **Aviso de reversión atascada**, que registra los identificadores de empresa, dirección y usuario: la saga lo escribe en `LogPendingRelease(ILogger)`, con la misma plantilla y las mismas propiedades. Así los logs y las consultas de Grafana no cambian.

El intervalo entre reintentos, los plazos y el número de intentos antes del aviso se quedan en `CompanyRegistrationSaga` (FR-003).

`RegistrationTimeouts` hereda de `SagaTimeouts` y conserva sus valores. `SagaTimeouts` se resuelve a partir de `RegistrationTimeouts`, para que las pruebas que lo sustituyen sigan funcionando sin cambios.

**Alternativas**:
- Usar las sagas nativas de Wolverine o MassTransit: se descartó en la spec 003, porque la lógica se escribiría dos veces.
- Generalizar también los reintentos con espera creciente: nadie más los usa; se hará si aparece una segunda saga que los necesite.

## R10. Clasificación de las clases dudosas de `Application`

**Decisión**: la mayoría se clasifica por su sufijo. Las demás:

| Clase | Destino | Motivo |
| :--- | :--- | :--- |
| `PagedCatalogQuery<TItem>` | `Queries` | Es la base de las consultas de catálogos |
| `EmailRules`, `PasswordRules` | `Validators` | Son reglas de FluentValidation que solo usan los validadores |
| `ParentIdentifier` | `Common` | La usan los validadores y también las consultas |
| `StreetResolver` | `Common` | Apoya a un comando, pero no es comando ni manejador |
| `TextExtensions` | `Common` | Utilidad |
| `AddressRegistration`, `UserRegistration` | `Common` | Nombre y bloqueo de la operación que comparten los comandos de alta y de liberación. No van en `Saga`: estos servicios participan en una saga, no la dirigen |
| `LockoutPolicy` | `Security` | Bloqueo de cuentas |
| `ValidatedUser` | `Security` | Lleva el hash de la contraseña y no es un DTO ni termina en `Result` |
| `UserCredentialsDTO` | `Dto.Requests` | DTO interno de entrada |
| `SessionStateDTO`, `SessionTokensDTO` | `Dto.Responses` | DTO internos de resultado |
| `RegistrationContext`, `RegistrationTimeouts`, `RegistrationStep`, `CompanyData`, `CompanyRegistrationData`, `RegistrationServicesExtensions` | `Saga` (Company) | Pasos, datos, plazos y registro de la saga que dirige Company |

No hay clases con el mismo nombre dentro de un mismo proyecto `Application`: no se renombra ninguna. Los nombres de los DTO tampoco cambian, porque son los nombres de los esquemas en los documentos de OpenAPI.

`Resources` y `Contracts` no se mueven: los textos se buscan por el nombre completo de la clase, y los mensajes guardados en el outbox llevan el del contrato.

## R11. Pruebas

**Decisión**: las pruebas actuales son la red de seguridad. Antes de mover nada se ejecutan todas, con el emulador, y se anota cuántas pasan; después de cada fase deben pasar las mismas.

En ellas solo cambian:
- Los `using` y los tipos que ahora son genéricos (`SagaRecovery<CompanyRegistrationSaga>`, por ejemplo).
- `BusNamespaces`, en los tres `BusServicesExtensions.cs`: `Commons.Messaging` pasa a `Saga.Messaging`. Sin esto, las pruebas intentarían conectarse al bus al arrancar. `SagaRecoveryService` queda en `Saga.Orchestration`, fuera de ese prefijo, porque `CompanyApiFactory` ya lo quita por separado.

Se agrega una sola prueba, en `Company.Test`: los nombres que MassTransit escribe en los diez mensajes (R4). Se escribe antes de mover los contratos, con los valores actuales.

`Saga` no tiene pruebas propias, igual que `Commons`.

## R12. Solución, análisis de código y contenedores

**Decisión**:
- `NetErp.slnx`: `Saga` se agrega a la carpeta `/src/infrastructure/`.
- `.editorconfig`: la excepción de CRR0038 que hoy tienen `Test` y `Commons` se extiende a `Saga`, porque el código que se mueve ya dependía de ella. Se refleja en `CLAUDE.md`.
- Los `Dockerfile` copian todo el repositorio y publican el `Api`: no cambian. Tampoco `docker-compose.yml` ni los secrets.
