# Estado del producto

NetErp es un conjunto de microservicios para administrar un negocio de ventas y facturación. Todos se usan a través del Gateway, en `https://localhost:8443`.

| Spec | Qué ofrece | Estado |
| :--- | :--- | :--- |
| [001 Addresses](001-addresses/spec.md) | Consulta de países a calles y tipos de colonia; alta y consulta de direcciones | Implementada. Falta que una persona haga el recorrido de país a calle, y con aprobación, validar las altas en la base `erp` y medir su tiempo ([tareas T088 a T091](001-addresses/tasks.md)) |
| [002 Identity](002-identity/spec.md) | Alta de usuarios, inicio de sesión con JWT y bloqueo por intentos, renovación con detección de reuso, cierre de sesión, y consulta de usuarios y roles | Implementada; sus pruebas pasan. Los [ajustes a la base](002-identity/data-model.md#ajustes-a-la-base-real) ya están aplicados en `erp`. Falta recorrer el [quickstart](002-identity/quickstart.md) con Docker Compose y definir la mitigación de CRR0054 ([tareas T080 y T081](002-identity/tasks.md)) |

Para levantar y validar el sistema, sigue los quickstart de [Addresses](001-addresses/quickstart.md) y de [Identity](002-identity/quickstart.md).
