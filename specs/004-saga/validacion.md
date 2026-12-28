# Validación de Saga

Fecha: 2026-12-27. Guía: [quickstart.md](quickstart.md).

## Pruebas automáticas (CO-004)

Con el emulador en marcha y `dotnet build` con 0 advertencias en todos los pasos.

| Proyecto | Antes | Tras mover la mensajería | Tras generalizar la saga | Tras reorganizar `Application` |
| :--- | ---: | ---: | ---: | ---: |
| Gateway.Test | 37 | 37 | 37 | 37 |
| Addresses.Test | 173 | 173 | 173 | 173 |
| Company.Test | 213 | 223 | 223 | 223 |
| Identity.Test | 186 | 186 | 186 | 186 |
| **Total** | **609** | **619** | **619** | **619** |

Ninguna falla ni se omite. Las 10 de más son la prueba nueva de los nombres de los mensajes, que ya pasaba antes de moverlos.

## Resultados

| Criterio | Estado | Evidencia |
| :--- | :--- | :--- |
| SC-001 | Cumple | 56 respuestas sin altas y 25 comprobaciones del recorrido con altas y sesión, iguales con la versión anterior y con la nueva. Cubren los 20 endpoints |
| SC-002 | Cumple | 20 altas completas y todas las reversiones terminadas, con las cuatro combinaciones de librerías |
| CO-001 (CA1) | Cumple | Ningún directorio fuera de la lista y todos los espacios de nombres coinciden con su directorio |
| CO-002 | Cumple | El responsable ubicó las cuatro clases de ejemplo: `Dto.Responses`, `Validators`, `Commands` y `MessageHandlers` (T038) |
| CO-003 | Cumple | La publicación y la imagen del Gateway no incluyen `Saga`, MassTransit, Wolverine ni JasperFx |
| CO-004 | Cumple | Tabla anterior |

Bruno: los 20 endpoints del Gateway están en las tres colecciones y no sobra ninguno. No hubo que cambiar los archivos.

## Recorrido por el Gateway con la base `erp` (T037)

Aprobado por el responsable el 2026-12-27. Las peticiones de las colecciones de Bruno y los escenarios de Company se enviaron con un script, no con la aplicación de Bruno. No se midió SC-006 de la spec 003 (tiempo de 20 altas seguidas): no es un criterio de esta spec.

**Mismas respuestas**: los escenarios 1 a 11, 13 y 14 de Company, más los usuarios, roles, renovación y cierre de sesión, se hicieron con la versión anterior y con la nueva. Se compararon el código, el cuerpo y la paginación, sin tener en cuenta los valores propios de cada alta (identificadores, RFC, correos, nombre de la calle, tokens y fechas).

**Combinaciones de librerías**, con la versión nueva:

| Company | Addresses e Identity | Alta | Repetida | Sin Addresses | Repetir el alta |
| :--- | :--- | :--- | :--- | :--- | :--- |
| Wolverine | Wolverine | 201, 6.5 s | 400 | 503, 12.1 s | 201, 3.6 s |
| MassTransit | MassTransit | 201, 9.5 s | 400 | 503, 11.8 s | 201, 5.0 s |
| Wolverine | MassTransit | 201, 3.6 s | 400 | 503, 10.8 s | 201, 2.2 s |
| MassTransit | Wolverine | 201, 8.7 s | 400 | 503, 11.3 s | 201, 5.7 s |

La primera alta incluye el arranque en frío. Con la versión anterior y Wolverine tardó 7.1 s.

**Versiones mezcladas**, con Wolverine:

| Company | Addresses e Identity | Alta | Sin Addresses | Repetir el alta |
| :--- | :--- | :--- | :--- | :--- |
| Nueva | Anterior | 201 | 503 | 201 |
| Anterior | Nueva | 201 | 503 | 201 |

**Reversión en curso durante el despliegue**: con cada librería, la versión anterior dejó una saga y un mensaje en el outbox. La nueva envió el mensaje y terminó la reversión (1 s con Wolverine y 11 s con MassTransit), y el alta repetida respondió 201.

**Estado al terminar**: 0 sagas y 0 mensajes pendientes. De 40 sagas, 20 completas y 20 rechazadas o revertidas; ninguna dejó direcciones ni usuarios. Los servicios siguen con Wolverine, y no se cambiaron los secrets ni el `.env`.

## Datos de prueba en `erp`

Borrados el 2026-12-27 con aprobación del responsable, en una sola transacción: los registros de esta sección, la colonia 10036 (creada por las pruebas) y sus 6 intentos de sesión, 40 sagas y 62 operaciones de saga. Se conserva la lista como registro. La razón social empieza con `PRUEBA`; las contraseñas se generaron al azar y no se guardaron.

| Empresa | RFC | Dirección | Usuario | Correo |
| :--- | :--- | :--- | :--- | :--- |
| 54 | PRS261227001 | 62 | `01a2ba0c-5f41-7616-b557-cd7bad35cdb5` | prueba.s001@example.com |
| 55 | PRS261227003 | 64 | `01a2ba0c-9c48-720e-a882-811226fe8bca` | prueba.s003@example.com |
| 56 | PRS261227004 | 66 | `01a2ba0c-fc1f-7bab-be47-5f9517e4aa74` | prueba.s004@example.com |
| 57 | PRS261227006 | 67 | `01a2ba0d-0939-75de-a261-bd3c49d63e70` | prueba.s006@example.com |
| 58 | PRS261227007 | 68 | `01a2ba0d-706f-7761-85fd-1487c0ae8fb8` | prueba.s007@example.com |
| 59 | PRS261227009 | 70 | `01a2ba0d-b00d-70b5-9877-b73998828cc3` | prueba.s009@example.com |
| 60 | PRS261227010 | 71 | `01a2ba0e-16ea-7df6-b896-f83cf7e15413` | prueba.s010@example.com |
| 61 | PRS261227012 | 72 | `01a2ba0e-2147-7b9b-9a9c-9d7ccd75f595` | prueba.s012@example.com |
| 62 | PRS261227013 | 73 | `01a2ba0e-b103-779c-a471-8b25e63a41c7` | prueba.s013@example.com |
| 64 | PRS261227014 | 75 | `01a2ba0f-1d98-7726-abaf-84216b6dd16d` | prueba.s014@example.com |
| 65 | PRS261227015 | 76 | `01a2ba0f-7420-759f-9d14-83bb3e59eff4` | prueba.s015@example.com |
| 66 | PRS261227016 | 78 | `01a2ba0f-caf1-7139-8e54-9f7f79a8027f` | prueba.s016@example.com |
| 67 | PRS261227017 | 79 | `01a2ba10-36be-7f45-aba5-b446a8a9ce7b` | prueba.s017@example.com |
| 68 | PRS261227018 | 80 | `01a2ba10-b121-71bc-8daa-8a481b87a11e` | prueba.s018@example.com |
| 69 | PRS261227019 | 81 | `01a2ba11-4b40-7a84-84e4-770987c3acee` | prueba.s019@example.com |
| 70 | PRS261227020 | 82 | `01a2ba11-c712-7ac3-97b1-f5bce232b936` | prueba.s020@example.com |
| 71 | PRS261227021 | 83 | `01a2ba12-3399-7c21-bff9-3a9301022f4d` | prueba.s021@example.com |
| 72 | PRS261227022 | 84 | `01a2ba12-94de-7ad8-9a1b-dc5aa18e8d5f` | prueba.s022@example.com |
| 73 | PRS261227023 | 85 | `01a2ba14-1dd3-747a-a373-80d5bdc36390` | prueba.s023@example.com |
| 74 | PRS261227024 | 86 | `01a2ba15-f0b5-7da3-8e05-21b089cb6fc6` | prueba.s024@example.com |

Además:

- Usuario `01a2ba0c-67cb-76fd-986b-5da0b7cf298d` (prueba.s001.b@example.com), de la empresa 54.
- Usuario `01a2ba0d-78a0-7504-ae75-7090fec9c2c4` (prueba.s007.b@example.com), de la empresa 58.
- Direcciones 63 y 69, sin empresa.
- 20 calles nuevas, `Calle Prueba Saga …`, con identificadores del 12 al 31, en la colonia 10036.
