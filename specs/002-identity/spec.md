# Feature Specification: Identity (API de Identidad y Seguridad)

**Feature Branch**: `002-identity`

**Created**: 2026-12-20

**Status**: Draft

**Input**: User description: "Especificación 002 Identity: métodos para implementar la seguridad de las API de NetErp: alta de usuarios, inicio de sesión con token JWT y bloqueo tras 3 intentos fallidos, renovación del token con detección de reuso, cierre de sesión, consulta de los usuarios de una empresa, consulta de un usuario y consulta de roles. Duración del token configurable en `TokenTimeOut` (10 minutos por defecto). Incluye la estructura de las tablas del esquema `sec`."

## Clarifications

### Session 2026-12-20

- Q: ¿Qué identifica al usuario, si la tabla `[sec].[Users]` no tiene nombre de usuario? → A: El correo es el nombre de usuario. El correo es único en toda la base (cambiado el 2026-12-22; antes era único por empresa).
- Q: ¿El bloqueo por intentos fallidos debe tomar en cuenta la dirección IP? → A: Sí. Se cuenta por cuenta y por IP de origen: 3 fallos desde una IP bloquean la cuenta solo desde esa IP.
- Q: ¿La empresa se identifica con un UUID, como decía HU1? → A: No. `CompanyId` no se modifica: sigue siendo `bigint`, así que la empresa se identifica con un número entero.
- Q: ¿Quién puede dar de alta usuarios y qué empresas puede consultar un usuario autenticado? → A: El alta es pública y cualquier usuario autenticado puede consultar cualquier empresa.
- Q: Tras cerrar sesión, ¿el token de acceso emitido antes se rechaza de inmediato? → A: Sí, se rechaza de inmediato, aunque no haya vencido.

### Session 2026-12-22

- Q: ¿El correo es único por empresa o en toda la base? → A: En toda la base: un correo pertenece a un solo usuario, sin importar la empresa. `CompanyId` se mantiene en la tabla y en el API, pero no forma parte de la restricción única. Sustituye la respuesta del 2026-12-20.
- Q: ¿Quién genera el identificador del usuario? → A: El API, al crear el usuario, como UUID; la base ya no lo genera. `[sec].[Users].[Id]` pasa de `int IDENTITY` a `uniqueidentifier`, y con él las columnas `UserId` que lo referencian. Los demás identificadores no cambian.

### Session 2026-12-27

- Q: ¿El inicio de sesión debe pedir la empresa? → A: No. Se inicia sesión solo con correo y contraseña: el correo es único en toda la base y basta para identificar al usuario. La empresa se obtiene del usuario y se sigue incluyendo en el token de acceso.

### Session 2026-12-29

- Q: ¿La respuesta del inicio de sesión debe incluir el identificador del usuario? → A: Sí, en `user_id`, junto a los tokens, para que el cliente no tenga que decodificar el token de acceso. La respuesta de la renovación (HU3) no cambia.

## User Scenarios & Testing *(mandatory)*

Los usuarios de esta API son personas o aplicaciones que necesitan llamar a endpoints restringidos de NetErp. En este documento, "HU1" a "HU7" equivalen a "User Story 1" a "User Story 7". La descripción original numeró dos historias como HU6; aquí la consulta de roles es HU7.

Términos usados:

- **Token de acceso**: credencial de corta duración (por defecto 10 minutos) que se envía en cada llamada a un endpoint protegido.
- **Token de renovación**: credencial de mayor duración que solo sirve para obtener un nuevo par de tokens (HU3).
- **Cuenta**: el correo (que es el nombre de usuario) con el que se inicia sesión.

Reglas comunes a los endpoints protegidos (HU4–HU7):

- Sin token de acceso, con un token alterado, con firma inválida, vencido o emitido antes del último cierre de sesión de su usuario, se responde "no autorizado" con un mensaje traducible, sin datos.

Endpoints públicos: HU1 (alta), HU2 (inicio de sesión) y HU3 (renovación) no requieren token. Cualquier usuario autenticado puede consultar los usuarios de cualquier empresa.

### User Story 1 - Crear un usuario (Priority: P1)

Como usuario del API, quiero crear un usuario con correo (su nombre de usuario), contraseña, identificador numérico de empresa, indicador de activo y rol, para que pueda iniciar sesión, y recibir el identificador del usuario creado.

**Why this priority**: Sin usuarios no hay inicio de sesión ni ninguna otra historia.

**Independent Test**: Crear un usuario válido sin token y verificar que se recibe su identificador; repetir el correo, en la misma empresa y en otra, y verificar el rechazo.

**Acceptance Scenarios**:

1. **(CA01)** **Given** existe el rol R, **When** se crea, sin token, un usuario con correo "jperez@empresa.mx", una contraseña válida, la empresa E y el rol R, sin indicar si está activo, **Then** el usuario queda guardado activo, con el rol R, y se recibe su identificador.
2. **(CA02)** **Given** existe en la empresa E el correo "jperez@empresa.mx", **When** se crea otro usuario con ese correo en la empresa E, aunque cambien las mayúsculas, **Then** se rechaza con un error de validación que indica que el correo ya existe.
3. **(CA03)** **Given** existe "jperez@empresa.mx" en la empresa E, **When** se crea "jperez@empresa.mx" en la empresa F, **Then** se rechaza con el mismo error de validación que CA02.
4. **Given** falta el correo, la contraseña, la empresa o el rol, **When** se intenta crear, **Then** se rechaza con un error de validación por cada dato faltante y no se guarda nada.
5. **Given** el rol enviado no existe, **When** se intenta crear, **Then** se rechaza con un error de validación que indica que el rol no existe.
6. **Given** el identificador de empresa es un número menor que 1 o el correo no tiene formato de correo, **When** se intenta crear, **Then** se rechaza con un error de validación por cada campo inválido.
7. **Given** el identificador de empresa no es numérico, **When** se intenta crear, **Then** se rechaza como petición mal formada y no se guarda nada.
8. **Given** se crea un usuario, **When** se consulta (HU6) o se lista (HU5), **Then** ninguna respuesta incluye la contraseña ni su hash.

---

### User Story 2 - Iniciar sesión (Priority: P1)

Como usuario del API, quiero iniciar sesión con mi correo y contraseña, para recibir mi identificador de usuario, un token de acceso con la duración configurada y un token de renovación.

**Why this priority**: Es la puerta de entrada a todos los endpoints protegidos.

**Independent Test**: Iniciar sesión con credenciales correctas y revisar los tokens recibidos; fallar 3 veces desde la misma IP y comprobar el bloqueo, su fin a los 10 minutos y que desde otra IP la cuenta no queda bloqueada.

**Acceptance Scenarios**:

1. **(CA04)** **Given** existe el usuario activo "jperez@empresa.mx" en la empresa E, **When** inicia sesión con su correo y su contraseña correcta, sin indicar la empresa, **Then** recibe su identificador de usuario (el mismo que se entregó al crearlo), un token de acceso que identifica a la empresa E y vence a los `TokenTimeOut` minutos (10 si no se configura), un token de renovación y el tiempo de vigencia del token de acceso.
2. **Given** la contraseña es incorrecta, el usuario no existe o está inactivo, **When** se intenta iniciar sesión, **Then** se responde "no autorizado" con el mismo mensaje genérico en los tres casos, sin indicar cuál falló.
3. **(CA05)** **Given** la cuenta tiene 3 intentos fallidos desde una IP en los últimos 10 minutos, **When** se intenta iniciar sesión otra vez desde esa IP, aun con la contraseña correcta, **Then** se rechaza indicando que la cuenta está bloqueada temporalmente, y no se entregan tokens.
4. **Given** la cuenta quedó bloqueada, **When** pasan 10 minutos desde el tercer intento fallido, **Then** se puede iniciar sesión con la contraseña correcta.
5. **Given** la cuenta tiene 2 intentos fallidos desde una IP, **When** inicia sesión correctamente desde esa misma IP, **Then** el contador de intentos fallidos de esa IP vuelve a cero.
6. **Given** la cuenta está bloqueada desde la IP A, **When** se inicia sesión con la contraseña correcta desde la IP B, **Then** se entregan los tokens.
7. **Given** se intenta iniciar sesión sin que la cuenta esté bloqueada, con éxito o sin él, **When** termina, **Then** queda registrado el intento con la cuenta, el resultado, la fecha y la dirección IP de origen.

---

### User Story 3 - Renovar el token (Priority: P1)

Como usuario del API, quiero cambiar mi token de renovación por un nuevo par de tokens, para seguir trabajando sin volver a escribir mi contraseña, y que un token de renovación robado y reutilizado se detecte.

**Why this priority**: Con tokens de acceso de 10 minutos, sin renovación habría que iniciar sesión cada 10 minutos.

**Independent Test**: Renovar con un token válido; renovar otra vez con el mismo token ya usado y comprobar que se invalidan todos los tokens de renovación del usuario.

**Acceptance Scenarios**:

1. **(CA06)** **Given** un token de renovación vigente y no usado, **When** se renueva, **Then** se recibe un nuevo token de acceso y un nuevo token de renovación, y el token enviado queda invalidado.
2. **(CA07)** **Given** un token de renovación ya usado o invalidado, **When** se intenta renovar con él (reuso), **Then** se responde "no autorizado" y se invalidan todos los tokens de renovación vigentes de ese usuario, incluido el más reciente.
3. **Given** un token de renovación vencido o que no existe, **When** se intenta renovar, **Then** se responde "no autorizado".
4. **Given** el usuario del token fue desactivado, **When** se intenta renovar, **Then** se responde "no autorizado".

---

### User Story 4 - Cerrar sesión (Priority: P1)

Como usuario autenticado, quiero cerrar sesión para que ninguno de mis tokens, de acceso o de renovación, pueda volver a usarse.

**Why this priority**: Completa el ciclo de la sesión y permite cortar el acceso ante un robo de credenciales.

**Independent Test**: Iniciar sesión dos veces (dos dispositivos), cerrar sesión desde uno y comprobar que ningún token de ese usuario, de acceso ni de renovación, sirve.

**Acceptance Scenarios**:

1. **(CA08)** **Given** el usuario tiene varias sesiones abiertas, **When** cierra sesión con un token de acceso vigente, **Then** todos sus tokens de renovación quedan invalidados y cualquier intento de renovarlos responde "no autorizado".
2. **(CA13)** **Given** el usuario cerró sesión, **When** usa en un endpoint protegido un token de acceso emitido antes del cierre, aunque no haya vencido, **Then** se responde "no autorizado".
3. **Given** el usuario cerró sesión, **When** inicia sesión de nuevo, **Then** los tokens nuevos funcionan con normalidad.
4. **Given** no se envía token de acceso, **When** se intenta cerrar sesión, **Then** se responde "no autorizado".

---

### User Story 5 - Consultar los usuarios de una empresa (Priority: P2)

Como usuario autenticado, quiero consultar los usuarios de una empresa enviando su identificador, para obtener de cada uno su identificador, correo, si está activo y su rol.

**Why this priority**: Administración de usuarios; no bloquea el flujo de sesión.

**Independent Test**: Consultar con un token válido la empresa con usuarios conocidos, con distintas páginas, y sin token.

**Acceptance Scenarios**:

1. **(CA09)** **Given** la empresa E tiene usuarios, **When** se consulta con un token válido sin indicar página, **Then** se reciben como máximo 10 usuarios de E, ordenados por correo, más la página, el tamaño de página, el total de usuarios y el total de páginas.
2. **Given** la empresa no tiene usuarios o no existe, **When** se consulta, **Then** se recibe una lista vacía con total 0.
3. **Given** el usuario autenticado pertenece a la empresa E, **When** consulta los usuarios de la empresa F, **Then** los recibe igual que los de E.
4. **Given** el identificador de empresa falta o no es un número entero positivo, **When** se consulta, **Then** se recibe un error de validación.
5. **(CA10)** **Given** no se envía token o está vencido, **When** se consulta, **Then** se responde "no autorizado" sin datos.

---

### User Story 6 - Consultar un usuario (Priority: P2)

Como usuario autenticado, quiero consultar un usuario por su identificador, para obtener su nombre de usuario (su correo) y si está activo.

**Why this priority**: Permite a otros servicios mostrar quién hizo una operación.

**Independent Test**: Consultar con un token válido un usuario existente y uno inexistente, y consultar sin token.

**Acceptance Scenarios**:

1. **(CA11)** **Given** existe el usuario U, **When** se consulta con un token válido y el identificador de U, **Then** se reciben su identificador, su correo y si está activo, solo de U.
2. **Given** no existe un usuario con ese identificador, **When** se consulta, **Then** se recibe "no encontrado" con un mensaje traducible.
3. **Given** el identificador no es un UUID, **When** se consulta, **Then** se rechaza como petición mal formada.
4. **Given** no se envía token o está vencido, **When** se consulta, **Then** se responde "no autorizado" sin datos.

---

### User Story 7 - Consultar roles (Priority: P2)

Como usuario autenticado, quiero obtener la lista de roles, para elegir el rol al crear un usuario.

**Why this priority**: Catálogo de apoyo para HU1.

**Independent Test**: Consultar con un token válido y sin token.

**Acceptance Scenarios**:

1. **(CA12)** **Given** existen roles, **When** se consultan con un token válido, **Then** se reciben todos, sin paginar, con identificador y nombre, en orden alfabético.
2. **Given** no se envía token o está vencido, **When** se consultan, **Then** se responde "no autorizado" sin datos.

---

### Edge Cases

**Alta de usuarios**

- Correo con espacios al inicio o al final: se quitan antes de validar y guardar.
- Correo que solo difiere en mayúsculas de uno existente, en cualquier empresa: se considera repetido.
- Correo de más de 256 caracteres: error de validación.
- Contraseña que no cumple la política (FR-004): error de validación que indica la regla incumplida.
- Dos altas simultáneas con el mismo correo, en la misma empresa o en empresas distintas: solo una se guarda; la otra se rechaza como repetida.
- Usuario creado con activo = falso: se guarda, pero no puede iniciar sesión.
- Alta enviada con un token de acceso, vigente o no: se atiende igual que sin token; el token se ignora.

**Sesión y tokens**

- Intentos sobre una cuenta que no existe: también se registran y también se bloquean tras 3 fallos desde una IP, para no revelar qué cuentas existen.
- Inicio de sesión que incluye `company_id`, como en la versión anterior: el dato se ignora, aunque no corresponda a la empresa del usuario.
- Petición sin dirección IP identificable: sus intentos se cuentan juntos, como si vinieran de la misma IP.
- Bloqueo desde una IP: no impide iniciar sesión a la misma cuenta desde otra IP.
- Inicio exitoso desde otra IP: no reinicia el conteo de fallos de la primera.
- Encabezado de IP enviado por quien llama: no cambia la IP con la que se cuentan los intentos; se usa la que registra el Gateway.
- Intentos rechazados por bloqueo: no se comprueba la contraseña, no se guardan como intentos fallidos y no alargan el bloqueo; quedan solo en la telemetría.
- Token de acceso usado un segundo después de vencer: se rechaza.
- `TokenTimeOut` ausente: se usan 10 minutos. `TokenTimeOut` no numérico, menor que 1 o mayor que 1440: el servicio no arranca y falla con un error de configuración.
- Token de renovación enviado vacío o con formato inválido: "no autorizado".
- Dos renovaciones simultáneas con el mismo token: solo una tiene éxito; la otra cuenta como reuso.
- Usuario desactivado con un token de acceso vigente: el token sigue valiendo hasta vencer; no puede renovar.
- Cierre de sesión con un token ya rechazado por un cierre anterior: "no autorizado".
- Token de acceso emitido en el mismo segundo que el cierre de sesión: se rechaza.

**Disponibilidad**

- La base de datos no responde durante una petición: "servicio no disponible" con mensaje traducible.
- Falta la cadena de conexión o la clave de firma al arrancar: ver FR-024.

## Requirements *(mandatory)*

### Functional Requirements

**Usuarios**

- **FR-001**: Cada historia de usuario (HU1–HU7) MUST exponerse como un endpoint propio.
- **FR-002**: El alta MUST ser pública (sin token) y exigir correo, contraseña, identificador numérico de empresa y un rol existente; el indicador de activo es opcional y por defecto verdadero. Al guardar, el API MUST generar el identificador del usuario (UUID) y devolverlo; quien llama no lo envía.
- **FR-003**: El correo es el nombre de usuario. El correo MUST ser único en toda la base, comparando sin distinguir mayúsculas y sin los espacios al inicio y al final; el mismo correo no puede repetirse, ni siquiera en empresas distintas.
- **FR-004**: La contraseña MUST tener entre 8 y 128 caracteres, con al menos una mayúscula, una minúscula y un dígito. MUST guardarse solo de forma irreversible (hash) y nunca devolverse ni registrarse en la telemetría.
- **FR-005**: Cada usuario MUST tener exactamente un rol al crearse.

**Sesión**

- **FR-006**: El inicio de sesión MUST pedir y validar solo correo y contraseña, sin pedir la empresa, y entregar el identificador del usuario (`user_id`), un token de acceso con formato JWT estándar, un token de renovación y la vigencia del token de acceso en segundos.
- **FR-007**: La vigencia del token de acceso MUST leerse en minutos del parámetro de configuración `TokenTimeOut`, modificable por variable de entorno, con 10 minutos por defecto.
- **FR-008**: Todo token de acceso vencido MUST rechazarse (ver FR-019).
- **FR-009**: El token de acceso MUST identificar al usuario, su empresa y su rol, sin incluir la contraseña ni datos personales adicionales.
- **FR-010**: Tras 3 intentos fallidos de una cuenta desde una misma dirección IP en los últimos 10 minutos, sin un inicio exitoso posterior de esa cuenta desde esa IP, el sistema MUST rechazar todo intento de esa cuenta desde esa IP hasta que pasen 10 minutos desde el tercer fallo, aun con la contraseña correcta.
- **FR-011**: Todo intento de inicio de sesión que no esté bloqueado MUST registrarse con la cuenta, el usuario si existe, el resultado, la fecha y hora UTC y la dirección IP de origen.
- **FR-012**: Los fallos por contraseña incorrecta, usuario inexistente o usuario inactivo MUST responder con el mismo mensaje genérico.
- **FR-013**: Cada token de renovación MUST servir una sola vez, vencer a los 7 días y guardarse solo de forma irreversible. Al usarse, MUST invalidarse y entregarse un nuevo par de tokens.
- **FR-014**: Si se presenta un token de renovación ya usado o invalidado, el sistema MUST invalidar todos los tokens de renovación vigentes del usuario y responder "no autorizado".
- **FR-015**: El cierre de sesión MUST invalidar todos los tokens de renovación del usuario autenticado y, de inmediato, todos sus tokens de acceso emitidos hasta ese momento, aunque no hayan vencido. Los tokens emitidos en un inicio de sesión posterior MUST funcionar con normalidad.

**Consultas**

- **FR-016**: La consulta de usuarios de una empresa MUST paginar (página 1 y 10 registros por defecto, tamaño de 1 a 100), aceptar cualquier empresa, ordenar por correo e informar la página, el tamaño, el total de registros y el total de páginas.
- **FR-017**: La consulta de un usuario MUST devolver solo su identificador, correo e indicador de activo; si no existe, "no encontrado".
- **FR-018**: La consulta de roles MUST devolver todos los roles, sin paginar, con identificador y nombre, ordenados por nombre.
- **FR-019**: HU4–HU7 MUST ser endpoints protegidos: sin un token de acceso válido, vigente y emitido después del último cierre de sesión de su usuario, responden "no autorizado". HU1, HU2 y HU3 no requieren token de acceso.

**Generales**

- **FR-020**: Los nombres de las propiedades de entrada y salida MUST estar en inglés y en snake_case (por ejemplo `email`, `company_id`, `access_token`).
- **FR-021**: Cada endpoint MUST documentar propósito, parámetros, respuestas posibles y ejemplos, y poder probarse desde la documentación, incluido el envío del token de acceso.
- **FR-022**: Todos los mensajes visibles MUST ser traducibles, con español de México por defecto, y quien llama MUST poder indicar el idioma en la petición.
- **FR-023**: Los endpoints de esta spec y su documentación MUST ser accesibles solo a través del Gateway, mediante HTTPS.
- **FR-024**: Si la base de datos no responde durante una petición, el sistema MUST responder "servicio no disponible". Si falta la cadena de conexión o la clave de firma al arrancar, el servicio MUST NOT arrancar.
- **FR-025**: El servicio MUST exponer su endpoint de salud, con la comprobación de la aplicación y de la base de datos.
- **FR-026**: El servicio MUST enviar telemetría al recolector del proyecto sin incluir contraseñas, tokens ni correos. Lo comprueban las pruebas automáticas, no una persona llamando a los endpoints.

### Secrets

- **Cadena de conexión a la base de datos**: clave `ConnectionStrings:Identity`, creada vacía y rellenada en cada equipo. En contenedores, la variable `ConnectionStrings__Identity` se carga desde el `.env` generado a partir de ese secret, cambiando `127.0.0.1` o `localhost` por `host.docker.internal`.
- **Base de pruebas automáticas**: clave `ConnectionStrings:IdentityTest`, apunta a una base exclusiva cuyo nombre termina en `-test` (por ejemplo `erp-test`); nunca a la de `ConnectionStrings:Identity`.
- **Clave de firma de los tokens**: valor aleatorio generado en cada equipo, guardado en la clave `TokenSigningKey` de los secrets y, en contenedores, cargado desde el mismo `.env`. Nunca se guarda en el código ni en el repositorio.

### Key Entities *(include if feature involves data)*

- **Usuario**: pertenece a una empresa. Identificador, empresa (número entero), correo (su nombre de usuario), hash de la contraseña, activo, fecha de creación, fecha de última actualización y fecha del último cierre de sesión.
- **Rol**: catálogo. Identificador, nombre y nombre normalizado.
- **Rol de usuario**: enlace entre un usuario y un rol.
- **Intento de inicio de sesión**: cuenta, usuario (si existe), resultado, fecha y dirección IP.
- **Token de renovación**: pertenece a un usuario. Hash del token, vencimiento, fecha de invalidación, IP de creación y fecha de creación.

La estructura de las tablas está en el [Anexo A](#anexo-a-estructura-de-las-tablas).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Los 13 criterios de aceptación (CA01–CA13) se comprueban llamando a los endpoints desde su documentación, sin leer código.
- **SC-002**: El 100 % de los tokens de acceso emitidos vence exactamente a los `TokenTimeOut` minutos de su emisión (con una tolerancia de 5 segundos), y deja de aceptarse después; cambiar `TokenTimeOut` cambia la vigencia de los tokens siguientes sin modificar código.
- **SC-003**: En el 100 % de los casos probados, el cuarto intento de inicio de sesión desde la misma IP, dentro de los 10 minutos posteriores a 3 fallos desde esa IP, se rechaza, y el primer intento correcto desde esa IP después de los 10 minutos tiene éxito.
- **SC-004**: En el 100 % de los casos probados, reutilizar un token de renovación deja sin servicio a todos los tokens de renovación del usuario.
- **SC-005**: El 100 % de las llamadas a HU4–HU7 sin token, con token alterado, vencido o emitido antes de un cierre de sesión se rechaza sin devolver datos.
- **SC-006**: En el 100 % de las llamadas probadas, ninguna respuesta contiene la contraseña ni su hash, y los tokens solo aparecen en las respuestas de inicio de sesión y renovación (HU2 y HU3).
- **SC-007**: El inicio de sesión, la renovación y las consultas responden en menos de 1 segundo en el 95 % de los casos, medido con 20 llamadas por endpoint.
- **SC-008**: Los mensajes de error se muestran en español de México cuando no se pide otro idioma.

## Assumptions

**Datos**

- Las tablas del esquema `sec` existen en la base de `ConnectionStrings:Identity`. El responsable del proyecto aplica en la base real los ajustes de `[sec].[Users]` indicados en el Anexo A; las pruebas crean las tablas ya ajustadas.
- El bloqueo de una cuenta existente se cuenta por usuario, y el de una cuenta inexistente, por correo; en ambos casos, junto con la dirección IP de origen.
- Los roles se cargan directamente en la base; esta spec no incluye alta, edición ni borrado de roles.
- No existe todavía un catálogo de empresas: cualquier número entero positivo se acepta como empresa.

**Comportamiento**

- El token de renovación dura 7 días, fijo en esta versión.
- La ventana de bloqueo (10 minutos) y el número de intentos (3) son fijos; solo `TokenTimeOut` es configurable.
- El bloqueo se aplica por cuenta y dirección IP de origen: a una cuenta existente, por su usuario; a una inexistente, por el correo enviado. 3 fallos de una cuenta desde una IP bloquean esa cuenta solo desde esa IP; desde otra IP se puede seguir intentando.
- El alta pública y la consulta de cualquier empresa son decisiones aceptadas para esta versión (Clarifications 2026-12-20): cualquiera puede crear usuarios, con cualquier rol, en cualquier empresa. Restringirlas se propondrá en una spec futura.
- El rechazo inmediato tras el cierre de sesión aplica a los endpoints protegidos de esta spec; los de otras specs lo adoptarán cuando se protejan.
- La cuenta bloqueada recibe un mensaje distinto del de credenciales inválidas, que indica que debe esperar.

**Desarrollo**

- Se sigue TDD, según las convenciones del proyecto.

**Fuera de alcance**

- Proteger los endpoints de otras specs (por ejemplo Addresses); se hará en specs futuras que usen esta.
- Edición, desactivación, borrado de usuarios y cambio o recuperación de contraseña.
- Permisos por rol más allá de los descritos en esta spec.
- Inicio de sesión con proveedores externos, doble factor e interfaz gráfica.

## Anexo A: estructura de las tablas

Referencia entregada con la descripción. Base: SQL Server, esquema `sec`.

### `[sec].[Users]` (usuarios)

Ajustes acordados sobre la estructura entregada:

- `UQ_Users_Email` (correo único en toda la base) se conserva como se entregó. El 2026-12-22 se descartó sustituirla por `UQ_Users_Email_CompanyId`.
- `Id` pasa de `int IDENTITY(1,1)` a `uniqueidentifier`, sin `IDENTITY`: el valor lo genera el API (2026-12-22). `UserId` cambia igual en `UserRoles`, `LoginAttempts` y `RefreshTokens`.
- Se agrega `LoggedOutAt`, la fecha del último cierre de sesión, para rechazar los tokens de acceso emitidos antes (FR-015).

| Columna | Tipo | Nulo | Restricciones / Claves | Default | Notas |
| :--- | :--- | :---: | :--- | :--- | :--- |
| `Id` | `uniqueidentifier` | NO | `PK CLUSTERED` | — | Identificador del usuario; lo genera el API |
| `CompanyId` | `bigint` | NO | — | — | Empresa; posible FK (no declarada). Su tipo no cambia |
| `Email` | `nvarchar(256)` | NO | `UQ NONCLUSTERED` (`UQ_Users_Email`) | — | Correo y nombre de usuario; único en toda la base |
| `LoggedOutAt` | `datetime2(7)` | SÍ | — | — | Nueva. Fecha UTC del último cierre de sesión |
| `PasswordHash` | `nvarchar(max)` | NO | — | — | Hash de la contraseña |
| `IsActive` | `bit` | NO | `DF` (`DF__Users__IsActive__0F2D40CE`) | `((1))` | Activo |
| `CreatedAt` | `datetime2(7)` | NO | `DF` (`DF__Users__CreatedAt__10216507`) | `sysutcdatetime()` | Fecha UTC de creación |
| `UpdatedAt` | `datetime2(7)` | SÍ | — | — | Fecha de última actualización |

### `[sec].[Roles]` (roles)

| Columna | Tipo | Nulo | Restricciones / Claves | Default | Notas |
| :--- | :--- | :---: | :--- | :--- | :--- |
| `Id` | `int` | NO | `PK CLUSTERED`, `IDENTITY(1,1)` | — | — |
| `Name` | `nvarchar(100)` | NO | `UQ NONCLUSTERED` (`UQ_Roles_Name`) | — | — |
| `NormalizedName` | `nvarchar(100)` | SÍ | — | — | — |

### `[sec].[UserRoles]` (enlace entre usuarios y roles)

| Columna | Tipo | Nulo | Restricciones / Claves | Default | Notas |
| :--- | :--- | :---: | :--- | :--- | :--- |
| `UserId` | `uniqueidentifier` | NO | `PK CLUSTERED` (`PK_UserRoles`), `FK` (`FK_UserRoles_Users`) | — | `[sec].[Users]([Id])`, `ON DELETE CASCADE` |
| `RoleId` | `int` | NO | `PK CLUSTERED` (`PK_UserRoles`), `FK` (`FK_UserRoles_Roles`) | — | `[sec].[Roles]([Id])`, `ON DELETE CASCADE` |

### `[sec].[LoginAttempts]` (intentos de inicio de sesión)

| Columna | Tipo | Nulo | Restricciones / Claves | Default | Notas |
| :--- | :--- | :---: | :--- | :--- | :--- |
| `Id` | `int` | NO | `PK CLUSTERED`, `IDENTITY(1,1)` | — | — |
| `UserId` | `uniqueidentifier` | SÍ | `FK` (`FK_LoginAttempts_Users`) | — | `[sec].[Users]([Id])`, `ON DELETE SET NULL` |
| `Email` | `nvarchar(256)` | NO | — | — | Cuenta del intento |
| `Success` | `bit` | NO | — | — | — |
| `AttemptedAt` | `datetime2(7)` | NO | `DF` | `sysutcdatetime()` | — |
| `IpAddress` | `nvarchar(64)` | SÍ | — | — | — |

### `[sec].[RefreshTokens]` (tokens de renovación)

| Columna | Tipo | Nulo | Restricciones / Claves | Default | Notas |
| :--- | :--- | :---: | :--- | :--- | :--- |
| `Id` | `int` | NO | `PK CLUSTERED`, `IDENTITY(1,1)` | — | — |
| `UserId` | `uniqueidentifier` | NO | `FK` (`FK_RefreshTokens_Users`) | — | `[sec].[Users]([Id])`, `ON DELETE CASCADE` |
| `TokenHash` | `nvarchar(256)` | NO | `UQ NONCLUSTERED` (`UQ_RefreshTokens_TokenHash`) | — | — |
| `ExpiresAt` | `datetime2(7)` | NO | — | — | — |
| `RevokedAt` | `datetime2(7)` | SÍ | — | — | — |
| `CreatedByIp` | `nvarchar(64)` | SÍ | — | — | — |
| `CreatedAt` | `datetime2(7)` | NO | `DF` | `sysutcdatetime()` | — |
