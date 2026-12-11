# Estado del producto

NetErp es un conjunto de microservicios para administrar un negocio de ventas y facturación. Todos se usan a través del Gateway, en `https://localhost:8443`.

| Spec | Qué ofrece | Estado |
| :--- | :--- | :--- |
| [001 Addresses](001-addresses/spec.md) | Consulta de países a calles y tipos de colonia; alta y consulta de direcciones | Implementada. Falta validar el alta en la base `erp` y medir su tiempo ([tareas T088 y T089](001-addresses/tasks.md)) |

Para levantar y validar el sistema, sigue el [quickstart de Addresses](001-addresses/quickstart.md).
