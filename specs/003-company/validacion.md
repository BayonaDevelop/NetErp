# Validación de Company

Recorrido de [quickstart.md](quickstart.md) del 25 de diciembre de 2026, llamando a los endpoints desde el Gateway con la base `erp` y el emulador de Azure Service Bus.

## Criterios de éxito

| Criterio | Resultado |
| :--- | :--- |
| SC-001 | Cumplido: escenarios 1, 2, 3, 9 y 15 |
| SC-002 | Cumplido: el usuario inicia sesión con los datos del alta (escenario 3) |
| SC-003 | Cumplido: las altas repetidas tras corregir la causa tuvieron éxito (escenarios 8, 10 y 15) |
| SC-004 | Cumplido: indica si se repite el RFC, el correo o ambos (escenarios 5 y 15) |
| SC-005 | Cumplido: un solo usuario, activo y administrador, aunque la petición indique otra cosa (escenarios 4 y 13) |
| SC-006 | Cumplido: 19 de 20 altas en menos de 3 segundos; mediana 1.0 s, máximo 5.6 s |
| SC-007 | Cumplido: mensajes en español, y en inglés si se pide (escenarios 5 a 7 y 11) |
| SC-008 | Cumplido: los intentos de borrar desde el Gateway responden 405 (escenario 14) |

## Combinaciones de librerías

Escenarios 1, 5, 9 y 10. Los tiempos del primer alta incluyen el arranque en frío.

| Company | Addresses e Identity | Resultado | Primer alta | Sin Addresses (503) |
| :--- | :--- | :--- | :--- | :--- |
| Wolverine | Wolverine | Correcto | 5.9 s | 10.9 s |
| MassTransit | MassTransit | Correcto | 8.1 s | 11.0 s |
| Wolverine | MassTransit | Correcto | 3.7 s | 10.5 s |
| MassTransit | Wolverine | Correcto | 8.9 s | 11.2 s |

## Estado de la base al terminar

- 41 altas completas y 26 rechazadas o revertidas. Ninguna dejó direcciones, usuarios ni mensajes pendientes.
- Los datos temporales de las altas terminadas no conservan RFC ni correos, y los registros de los servicios tampoco.

## Observaciones

- **Memoria**: los primeros intentos fallaron con 503. Quedaban unos 500 MB libres en el equipo, SQL Server se redujo a 316 MB y el emulador tardaba segundos por mensaje. Con más de 2 GB libres no volvió a ocurrir.
- **Arranque en frío**: el primer alta fallaba porque Wolverine compilaba sus manejadores con el primer mensaje. Ahora los compila al arrancar (`WolverineWarmUp`).
- **Pruebas automáticas**: pasan las 548. Se ejecutaron en un contenedor Linux con el SDK de .NET, porque Smart App Control bloquea en Windows las DLL recién compiladas.

## Empresas de prueba en `erp`

El responsable decide si se conservan o se borran. Su razón social empieza con `PRUEBA`.

| Empresa | RFC | Dirección | Usuario | Correo |
| :--- | :--- | :--- | :--- | :--- |
| 1 | PRU260101001 | 8 | `01a2b0d2-1995-7452-9677-fc805d0db4e2` | prueba.001@example.com |
| 2 | PRU260101003 | 9 | `01a2b0d2-54da-7300-9261-9be18354ba6f` | prueba.003@example.com |
| 4 | PRU260101006 | 11 | `01a2b0d2-d298-75e1-9ceb-8be28a3a421f` | prueba.006@example.com |
| 6 | PRU260101007 | 13 | `01a2b0d3-030c-7392-9bd5-a75ad3400736` | prueba.r7@example.com |
| 7 | PRU260101008 | 14 | `01a2b0df-6db7-7029-99a1-5bf6ba20148f` | prueba.008@example.com |
| 8 | PRU260101010 | 15 | `01a2b0df-788b-7cfa-a1fd-7c6605db121f` | prueba.010@example.com |
| 9 | PRU260101012 | 16 | `01a2b0df-7ce3-75ae-89d9-536788238a1d` | prueba.012@example.com |
| 10 | PRU260101014 | 17 | `01a2b0df-832c-7d6f-a6d3-4e697ef0d09f` | prueba.013@example.com |
| 12 | PRU260101013 | 19 | `01a2b0df-92c3-78d1-adce-4dcc7f9c44a2` | prueba.r14@example.com |
| 13 | PRU260101015 | 20 | `01a2b0fb-e35b-7fb2-b83a-099ff014e81e` | prueba.015@example.com |
| 14 | PRU260101017 | 21 | `01a2b0fb-f1c0-7392-9994-37502537f5b6` | prueba.017@example.com |
| 15 | PRU260101019 | 22 | `01a2b0fb-f615-7972-8709-5c66de28a32c` | prueba.019@example.com |
| 16 | PRU260101020 | 23 | `01a2b0fb-fa23-79ed-9046-03187b82f03f` | prueba.020@example.com |
| 18 | PRU260101021 | 25 | `01a2b0fc-09a2-75f3-8c8c-d06a26b6d461` | prueba.r21@example.com |
| 19 | PRU260101022 | 26 | `01a2b0fc-5965-78fc-8083-9bb05befaad3` | prueba.022@example.com |
| 20 | PRU260101023 | 27 | `01a2b0fc-5d86-75af-86f7-b293467194b9` | prueba.023@example.com |
| 21 | PRU260101024 | 28 | `01a2b0fc-6164-79bd-94d2-df2bdc7063c6` | prueba.024@example.com |
| 22 | PRU260101025 | 29 | `01a2b0fc-6559-742a-b0eb-a3be4af8c6a6` | prueba.025@example.com |
| 23 | PRU260101026 | 30 | `01a2b0fc-692e-76ae-905b-d05b637ee1c3` | prueba.026@example.com |
| 24 | PRU260101027 | 31 | `01a2b0fc-6d0a-71e2-9864-4b99170bc13c` | prueba.027@example.com |
| 25 | PRU260101028 | 32 | `01a2b0fc-70f2-7ef2-b138-e980ee76a8d0` | prueba.028@example.com |
| 26 | PRU260101029 | 33 | `01a2b0fc-74c2-746a-8fbb-ef6264972c78` | prueba.029@example.com |
| 27 | PRU260101030 | 34 | `01a2b0fc-78e0-7873-b207-54c3a41834a4` | prueba.030@example.com |
| 28 | PRU260101031 | 35 | `01a2b0fc-7cb9-7c95-b2c6-2874f8fe4ec8` | prueba.031@example.com |
| 29 | PRU260101032 | 36 | `01a2b0fc-80b0-7769-9111-10170b610d82` | prueba.032@example.com |
| 30 | PRU260101033 | 37 | `01a2b0fc-84b0-7fc5-9b1f-d9aa989e8e63` | prueba.033@example.com |
| 31 | PRU260101034 | 38 | `01a2b0fc-8866-70d4-8a85-5de364ed3c69` | prueba.034@example.com |
| 32 | PRU260101035 | 39 | `01a2b0fc-8c4d-7177-8178-f714be8553de` | prueba.035@example.com |
| 33 | PRU260101036 | 40 | `01a2b0fc-902e-7597-9077-2f007b4c04bc` | prueba.036@example.com |
| 34 | PRU260101037 | 41 | `01a2b0fc-9fde-7739-88a8-53b6005cfc48` | prueba.037@example.com |
| 35 | PRU260101038 | 42 | `01a2b0fc-aa1e-762d-a629-fb074c78949d` | prueba.038@example.com |
| 36 | PRU260101039 | 43 | `01a2b0fc-ae54-7ee8-9abb-22b36a409a3c` | prueba.039@example.com |
| 37 | PRU260101040 | 44 | `01a2b0fc-b246-77eb-95de-dba103005aeb` | prueba.040@example.com |
| 38 | PRU260101041 | 45 | `01a2b0fc-b61c-73fc-8e57-bb0980ae018b` | prueba.041@example.com |
| 39 | PRU260101042 | 46 | `01a2b0fd-e3e3-7d0f-9bd8-ab84666ee866` | prueba.042@example.com |
| 40 | PRU260101043 | 47 | `01a2b0fe-333d-73f5-aa8c-6c7ec6902c5c` | prueba.043@example.com |
| 42 | PRU260101044 | 49 | `01a2b0ff-686b-756b-8732-e41c3001ea68` | prueba.044@example.com |
| 44 | PRU260101045 | 50 | `01a2b0ff-a917-7966-8986-a6133717fd55` | prueba.045@example.com |
| 45 | PRU260101046 | 52 | `01a2b100-cb5b-7fcd-b23a-4962aa2d41c1` | prueba.046@example.com |
| 46 | PRU260101047 | 53 | `01a2b101-2edc-724e-ad8e-4ee348533454` | prueba.047@example.com |
| 47 | PRU260101048 | 55 | `01a2b102-6217-7fc5-b3cc-c45b30d2f06a` | prueba.048@example.com |
