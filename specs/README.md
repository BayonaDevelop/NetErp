# Estado del producto

NetErp es un conjunto de microservicios para administrar un negocio de ventas y facturación. Todos se usan a través del Gateway, en `https://localhost:8443`.

| Spec | Qué ofrece | Estado |
| :--- | :--- | :--- |
| [001 Addresses](001-addresses/spec.md) | Consulta de países a calles y tipos de colonia; alta y consulta de direcciones | Implementada. Falta que una persona haga el recorrido de país a calle, y con aprobación, validar las altas en la base `erp` y medir su tiempo ([tareas T088 a T091](001-addresses/tasks.md)) |
| [002 Identity](002-identity/spec.md) | Alta de usuarios, inicio de sesión con JWT y bloqueo por intentos, renovación con detección de reuso, cierre de sesión, y consulta de usuarios y roles | Implementada; sus pruebas pasan. Los [ajustes a la base](002-identity/data-model.md#ajustes-a-la-base-real) ya están aplicados en `erp`. Falta recorrer el [quickstart](002-identity/quickstart.md) con Docker Compose y confirmar en Visual Studio que no hay avisos CRR0054 ([tareas T080 y T081](002-identity/tasks.md)) |
| [003 Company](003-company/spec.md) | Alta de una empresa con su dirección y su usuario administrador, con reversión completa si algo falla | Implementada y [validada](003-company/validacion.md) con las cuatro combinaciones de librerías. Falta confirmar en Visual Studio que no hay avisos CRR0054 ([tarea T071](003-company/tasks.md)) |
| [004 Saga](004-saga/spec.md) | Reúne la mensajería y las sagas en un proyecto propio y organiza `Application` por tipo de componente. No agrega endpoints | Implementada y [validada](004-saga/validacion.md) con las cuatro combinaciones de librerías |

Para levantar y validar el sistema, sigue los quickstart de [Addresses](001-addresses/quickstart.md) y de [Identity](002-identity/quickstart.md).
