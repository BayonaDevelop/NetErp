# Feature Specification: Company (Alta de empresas)

**Feature Branch**: `003-company`

**Created**: 2026-12-25

**Status**: Draft

**Input**: User description: "Especificación Company: crear una empresa y asignarle una dirección y un usuario administrador. Valida que la empresa y el correo del usuario no existan, registra la dirección con el spec `001-addresses`, guarda la empresa y crea el usuario `ADMIN` con el spec `002-identity`; si algún paso falla, se revierte todo el proceso. Incluye la estructura de la tabla `[business].[Company]`."

## Clarifications

### Session 2026-12-25

- Q: ¿La base impide repetir el RFC, si la estructura entregada no lo indica? → A: Sí. La columna `Rfc` ya es única en la base de datos.
- Q: ¿Existe el rol `ADMIN` en el catálogo de roles? → A: Sí, ya está registrado en la base de datos.
- Q: ¿Cómo se comprueba el correo y se obtiene el rol `ADMIN`, si Identity no lo ofrece sin token? → A: Se agregan a Identity dos consultas de uso interno, que no se publican en el Gateway. Ambas se resuelven con un solo mensaje, `ValidateUser`.
- Q: ¿Qué abarca la reversión, si Addresses e Identity no permiten eliminar? → A: Todo. Se agrega a ambos una eliminación de uso interno, que no se publica en el Gateway. Una dirección que ya existía nunca se elimina.
- Q: ¿Se rechaza una contraseña inválida antes de guardar nada? → A: Sí. Identity valida el correo y la contraseña antes de crear nada, y sus errores se informan junto con los de la empresa. Los de la dirección se informan en el paso siguiente.
- Q: ¿Es obligatorio el régimen fiscal? → A: Sí. Además debe existir en el catálogo de regímenes fiscales del SAT y corresponder al tipo de persona (física o moral).
- Q: ¿Cómo se trata la CURP según el tipo de persona? → A: Es opcional para una persona física; en una persona moral se rechaza con un error de validación.
- Q: ¿Dónde se guarda el catálogo de regímenes fiscales? → A: En la tabla nueva `[sat].[TaxRegimes]`, relacionada con `[business].[Company]`.
- Q: ¿Cómo se llama el esquema de las tablas de mensajería? → A: `messaging`.
- Q: ¿Qué versión de MassTransit se usa? → A: La 8.5.13.
- Q: ¿Qué SQL Server y qué base se usan? → A: El de `localhost` con la base `erp`, como las demás specs. El emulador de Azure Service Bus usa ese mismo servidor.

## User Scenarios & Testing *(mandatory)*

El usuario de esta API es toda persona que quiera dar de alta su empresa. En este documento, "HU1" a "HU5" equivalen a "User Story 1" a "User Story 5", y "CA1" a "CA4" son los criterios de aceptación de la descripción original.

Las cinco historias son los pasos de una sola operación, el **alta de empresa**, que se hace con una sola petición y en este orden:

1. Validar la petición y que la empresa no exista (HU1).
2. Validar el correo y la contraseña del usuario, y que el correo no exista (HU2). Sus errores se informan junto con los del paso 1.
3. Registrar la dirección y obtener su identificador (HU3).
4. Guardar la empresa con ese identificador de dirección (HU4).
5. Crear el usuario administrador de la empresa (HU5).

Si los pasos 1 o 2 encuentran errores, no se crea nada. Si un paso posterior falla, no se ejecutan los siguientes y se revierten los anteriores (CA4).

La petición tiene los datos de la empresa y dos secciones: una para la dirección y otra para el usuario.

### User Story 1 - Validar que la empresa no exista (Priority: P1)

Como persona que da de alta su empresa, quiero que se rechace una empresa ya registrada, para que no haya empresas duplicadas.

**Why this priority**: Una empresa duplicada afectaría a toda la facturación posterior.

**Independent Test**: Dar de alta una empresa y repetir el alta con el mismo RFC, otro correo y otra dirección; comprobar el rechazo.

**Acceptance Scenarios**:

1. **Given** no existe una empresa con el RFC "ABC010203AB1", **When** se envía el alta con ese RFC y el resto de los datos válidos, **Then** la validación de la empresa se supera y el alta continúa.
2. **Given** ya existe una empresa con el RFC "ABC010203AB1", **When** se envía otra alta con ese RFC, aunque cambien las mayúsculas o tenga espacios al inicio o al final, **Then** se rechaza con un error de validación que indica que la empresa ya existe, y no se crea ninguna dirección, empresa ni usuario.
3. **Given** falta el RFC, la razón social o el régimen fiscal, o el RFC, la CURP o el régimen fiscal no tienen un formato válido, **When** se envía el alta, **Then** se rechaza con un error de validación por cada campo inválido y no se guarda nada.
4. **Given** falta la sección de la dirección o la del usuario, **When** se envía el alta, **Then** se rechaza con un error de validación que indica la sección faltante y no se guarda nada.
5. **Given** el régimen fiscal no existe en el catálogo del SAT, o no corresponde al tipo de persona del RFC (por ejemplo, 601, exclusivo de personas morales, con un RFC de 13 caracteres), **When** se envía el alta, **Then** se rechaza con un error de validación que indica cuál de los dos casos ocurrió y no se guarda nada.
6. **Given** el RFC es de una persona moral (12 caracteres), **When** se envía el alta con una CURP, **Then** se rechaza con un error de validación que indica que la CURP solo aplica a personas físicas, y no se guarda nada.

---

### User Story 2 - Validar que el correo del usuario no exista (Priority: P1)

Como persona que da de alta su empresa, quiero saber si el correo del administrador ya está registrado, para usar otro.

**Why this priority**: El correo es único en toda la aplicación (spec 002); con un correo repetido no se puede crear el administrador.

**Independent Test**: Enviar un alta con un RFC nuevo y el correo de un usuario existente; comprobar el rechazo y que, al corregir solo el correo, el alta tiene éxito.

**Acceptance Scenarios**:

1. **Given** ningún usuario tiene el correo "ana@empresa.mx", **When** se envía un alta válida con ese correo, **Then** la validación del correo se supera y el alta continúa.
2. **Given** ya existe un usuario con el correo "ana@empresa.mx", en cualquier empresa, **When** se envía un alta con ese correo, aunque cambien las mayúsculas, **Then** se rechaza con un error de validación que indica que el correo ya existe, y no se crea ninguna dirección, empresa ni usuario.
3. **Given** el alta se rechazó por el correo repetido, **When** se envía de nuevo con los mismos datos y un correo disponible, **Then** el alta tiene éxito.

---

### User Story 3 - Registrar la dirección de la empresa (Priority: P1)

Como persona que da de alta su empresa, quiero enviar su dirección en la misma petición, para que quede asignada a la empresa sin registrarla aparte.

**Why this priority**: La empresa se guarda con el identificador de su dirección.

**Independent Test**: Dar de alta una empresa y consultar en Addresses la dirección con el identificador recibido; comprobar que coincide con la enviada.

**Acceptance Scenarios**:

1. **(CA1)** **Given** los datos de la dirección son válidos, **When** se envía el alta, **Then** la dirección queda registrada mediante el alta de direcciones de la spec 001, se obtiene su identificador y se incluye en la respuesta.
2. **Given** ya existe una dirección idéntica (FR-017 de la spec 001), **When** se envía el alta, **Then** se usa el identificador de la existente y el alta continúa.
3. **Given** la dirección no es válida, por ejemplo porque su localidad no existe, **When** se envía el alta, **Then** se rechaza con los errores de validación de la dirección, señalados dentro de su sección, y no se crea la empresa ni el usuario.
4. **Given** el servicio de direcciones no responde, **When** se envía el alta, **Then** se responde "servicio no disponible" y no se crea la empresa ni el usuario.

---

### User Story 4 - Guardar la empresa (Priority: P1)

Como persona que da de alta su empresa, quiero que se guarden sus datos fiscales y su dirección, para poder operar con ella en NetErp.

**Why this priority**: Es el objetivo de la spec.

**Independent Test**: Enviar un alta válida y comprobar que la respuesta contiene el identificador de la empresa.

**Acceptance Scenarios**:

1. **(CA2)** **Given** la petición es válida y la dirección ya tiene identificador, **When** se guarda la empresa, **Then** queda registrada, activa, con los datos enviados y el identificador de la dirección, y se obtiene su identificador.
2. **Given** no se envían la CURP ni el nombre comercial, **When** se envía el alta con los demás datos válidos, **Then** la empresa se guarda sin esos datos.
3. **(CA4)** **Given** la empresa no se puede guardar, **When** falla este paso, **Then** no se crea el usuario, se revierte la dirección según FR-013 y se responde con un error.

---

### User Story 5 - Crear el usuario administrador (Priority: P1)

Como persona que da de alta su empresa, quiero que se cree mi usuario administrador, para iniciar sesión inmediatamente después del alta.

**Why this priority**: Sin un usuario, nadie puede entrar a la empresa creada.

**Independent Test**: Dar de alta una empresa e iniciar sesión en Identity con el correo, la contraseña y el identificador de empresa recibido.

**Acceptance Scenarios**:

1. **(CA3)** **Given** la empresa quedó guardada, **When** se crea el usuario mediante el alta de usuarios de la spec 002 y esta confirma la creación (201), **Then** el alta termina con éxito y se reciben los identificadores de la empresa, la dirección y el usuario.
2. **Given** el alta terminó con éxito, **When** el usuario inicia sesión con su correo, su contraseña y el identificador de la empresa, **Then** recibe sus tokens.
3. **Given** el alta terminó con éxito, **When** se consultan los usuarios de la empresa, **Then** aparece solo el usuario creado, activo y con el rol `ADMIN`.
4. **Given** la petición incluye un rol, un identificador de empresa o un indicador de activo para el usuario, **When** se envía el alta, **Then** esos datos se ignoran: el usuario se crea activo, con el rol `ADMIN` y en la empresa nueva.
5. **Given** la contraseña no cumple la política de la spec 002, **When** se envía el alta, **Then** se rechaza con los errores de validación del usuario, señalados dentro de su sección y junto con los de la empresa si los hay, y no se crea ninguna dirección, empresa ni usuario.
6. **(CA4)** **Given** la dirección y la empresa ya se guardaron, **When** la creación del usuario falla por cualquier motivo, **Then** se elimina la empresa, se revierte la dirección según FR-013 y se responde con un error; al repetir el alta con el mismo RFC, una vez corregida la causa, tiene éxito.

---

### Edge Cases

**Datos**

- RFC con espacios al inicio o al final, o en minúsculas: se quitan los espacios y se guarda en mayúsculas. Igual con la CURP.
- RFC de 12 caracteres (persona moral) o 13 (persona física): ambos son válidos.
- Régimen fiscal que el SAT permite a personas físicas y morales (por ejemplo, 626): se acepta con ambos tipos de RFC.
- RFC inválido: se revisan el formato de la CURP y que el régimen fiscal exista en el catálogo, pero no se comparan con el tipo de persona.
- Razón social formada solo por espacios: se considera faltante.
- CURP o nombre comercial vacíos: se guardan como no indicados, así que una CURP vacía no causa error en una persona moral. Régimen fiscal vacío: se considera faltante.
- Errores a la vez en la empresa, la dirección y el usuario: los de la empresa, los del usuario y las secciones faltantes se informan juntos; los de la dirección se informan cuando los demás ya están corregidos, sin que se haya creado nada.

**Concurrencia**

- Dos altas simultáneas con el mismo RFC: solo una tiene éxito; la otra se rechaza porque la empresa ya existe y se revierte lo que haya creado.
- Dos altas simultáneas con el mismo correo y RFC distintos: solo una tiene éxito; la otra se revierte completa.
- El correo se registra entre su validación (HU2) y la creación del usuario (HU5): se rechaza con el error de correo existente y se revierte.

**Fallos y reversión**

- La dirección ya existía antes del alta: la reversión nunca la elimina, porque puede estar en uso.
- Otra alta simultánea usa la dirección recién creada por un alta que se revierte: la dirección se conserva.
- Las colonias y calles que creó el alta de la dirección: no se eliminan al revertir; son catálogo compartido.
- El servicio de usuarios no responde a tiempo y no se sabe si creó el usuario: se trata como fallo y se revierte según FR-013.
- La reversión misma falla: quien llama ya recibió un error, no un éxito. La reversión se reintenta hasta terminar, y desde el quinto intento queda un aviso en la telemetría con los identificadores afectados.
- El alta se repite antes de que termine la reversión: puede rechazarse porque el correo todavía existe; al terminar la reversión, se acepta.
- Quien llama cancela la petición o pierde la conexión a mitad del alta: el proceso termina completo o se revierte; nunca queda a medias.
- No existe el rol `ADMIN` en el catálogo de roles: el alta falla con un error del servidor antes de crear nada.

## Requirements *(mandatory)*

### Functional Requirements

**Petición y validación**

- **FR-001**: El alta de empresa MUST hacerse con una sola petición a un único endpoint, público (sin token de acceso).
- **FR-002**: La petición MUST contener los datos de la empresa, una sección para la dirección y otra para el usuario; ambas secciones son obligatorias (RF1).
- **FR-003**: Los datos de la empresa MUST ser: RFC, razón social y régimen fiscal, obligatorios; nombre comercial, opcional; CURP, opcional y solo para personas físicas. Una CURP enviada para una persona moral MUST rechazarse con un error de validación. El estatus no se pide: toda empresa nueva queda activa (valor 1).
- **FR-004**: El sistema MUST validar el formato del RFC (12 o 13 caracteres), de la CURP (18 caracteres, solo si se envía) y del régimen fiscal (3 dígitos). El régimen fiscal MUST existir en el catálogo de regímenes fiscales del SAT y estar permitido para el tipo de persona, que se obtiene de la longitud del RFC: 12, moral; 13, física.
- **FR-005**: El RFC MUST ser único entre todas las empresas, sin distinguir mayúsculas y sin los espacios al inicio y al final, incluso ante altas simultáneas. Un RFC existente se rechaza antes de crear nada.
- **FR-006**: La sección de la dirección MUST aceptar los mismos datos y reglas que el alta de direcciones de la spec 001.
- **FR-007**: La sección del usuario MUST pedir solo el correo y la contraseña, con las reglas de la spec 002.
- **FR-008**: El sistema MUST comprobar, antes de crear nada, que el correo y la contraseña cumplan las reglas de la spec 002, que el correo no esté registrado y que exista el rol `ADMIN`, mediante las operaciones internas de FR-022. Los errores del correo y de la contraseña MUST informarse como errores de validación, en la misma respuesta que los de la empresa.

**Proceso**

- **FR-009**: El sistema MUST registrar la dirección con el alta de direcciones de la spec 001 y guardar su identificador en la empresa, tanto si la dirección es nueva como si ya existía.
- **FR-010**: El sistema MUST crear el usuario con el alta de usuarios de la spec 002, activo, en la empresa recién creada y siempre con el rol `ADMIN` (RF2), sin importar lo que envíe quien llama.
- **FR-011**: El alta MUST considerarse exitosa solo si se obtuvo el identificador de la dirección, se guardó la empresa y se confirmó la creación del usuario. La respuesta MUST incluir los identificadores de la empresa, la dirección y el usuario.
- **FR-012**: Si falla cualquier paso, el sistema MUST revertir todo el proceso (CA4): no queda la empresa, ni su usuario, ni la dirección creada por esa alta, y el mismo RFC y el mismo correo pueden volver a enviarse. El error se responde en cuanto la reversión queda registrada, sin esperar a que termine; una reversión registrada MUST completarse aunque algún servicio tarde en volver.
- **FR-013**: La reversión MUST eliminar la dirección solo si la creó esa misma alta y ninguna otra empresa la usa; MUST NOT eliminar una dirección que ya existía. Si no se sabe si el usuario se creó, MUST eliminarlo en caso de que exista, y solo si pertenece a la empresa que se revierte.
- **FR-014**: Los errores de validación que devuelvan los servicios de direcciones y de usuarios MUST llegar a quien llama, señalando el campo dentro de su sección. Cualquier otro fallo de esos servicios MUST informarse con un mensaje genérico, sin datos internos.

**Generales**

- **FR-015**: Los nombres de las propiedades de entrada y salida MUST estar en inglés y en snake_case (por ejemplo `legal_name`, `tax_regime`).
- **FR-016**: El endpoint MUST documentar propósito, parámetros, respuestas posibles y ejemplos, y poder probarse desde la documentación.
- **FR-017**: Todos los mensajes visibles MUST ser traducibles, con español de México por defecto; quien llama MUST poder indicar el idioma, y ese idioma MUST aplicarse también a los errores de la dirección y del usuario.
- **FR-018**: El endpoint y su documentación MUST ser accesibles solo a través del Gateway, mediante HTTPS.
- **FR-019**: Si la base de datos, el servicio de direcciones, el de usuarios o el administrador de mensajes no responde, el sistema MUST responder "servicio no disponible". Si falta la cadena de conexión al arrancar, el servicio MUST NOT arrancar.
- **FR-020**: El servicio MUST exponer su endpoint de salud, con la comprobación de la aplicación y de la base de datos.
- **FR-021**: El servicio MUST enviar telemetría al recolector del proyecto sin incluir contraseñas, correos, RFC, CURP ni datos de la dirección. Lo comprueban las pruebas automáticas.

**Cambios en otras specs**

- **FR-022**: Identity (spec 002) MUST ofrecer, solo para uso interno, la validación del correo y la contraseña de un usuario nuevo (con las mismas reglas que su alta, incluido si el correo ya está registrado, y sin guardar nada), la obtención del identificador de un rol por su nombre y la eliminación de un usuario de una empresa.
- **FR-023**: Addresses (spec 001) MUST ofrecer, solo para uso interno, la eliminación de una dirección por su identificador, sin eliminar sus colonias ni calles.
- **FR-024**: Las operaciones de FR-022 y FR-023 MUST NOT ser accesibles desde el Gateway ni aparecer en la documentación publicada. Eliminar algo que ya no existe MUST NOT ser un error, para que la reversión pueda repetirse.
- **FR-025**: Los endpoints existentes de las specs 001 y 002 MUST conservar su comportamiento.

### Secrets

- **Cadena de conexión a la base de datos**: clave `ConnectionStrings:Company`, creada vacía y rellenada en cada equipo; apunta a `localhost` con la base `erp`, como las demás specs. En contenedores, la variable `ConnectionStrings__Company` se carga desde el `.env` generado a partir de ese secret.
- **Base de pruebas automáticas**: clave `ConnectionStrings:CompanyTest`, apunta a una base exclusiva cuyo nombre termina en `-test`; nunca a la de `ConnectionStrings:Company`.
- **Librería de mensajería**: clave `Messaging:Provider`, con el valor `Wolverine` o `MassTransit`, en los secrets de Company, Addresses e Identity. Cada servicio puede usar una distinta.
- **Azure Service Bus**: claves `AzureServiceBus:ConnectionString` y, solo para el emulador local, `AzureServiceBus:AdministrationConnectionString`, en los secrets de los tres servicios.
- **Contraseña de `sa` para el emulador**: clave `AzureServiceBus:EmulatorSqlPassword`, en los secrets de Company. Es la de la cuenta `sa` del SQL Server de `localhost`; solo para desarrollo.

### Key Entities *(include if feature involves data)*

- **Empresa**: identificador, RFC, CURP, razón social, nombre comercial, régimen fiscal, estatus e identificador de su dirección. La estructura de las tablas está en el [Anexo A](#anexo-a-estructura-de-las-tablas).
- **Régimen fiscal**: catálogo del SAT. Clave de 3 dígitos, descripción y tipos de persona a los que aplica.
- **Dirección**: pertenece a la spec 001; la empresa solo guarda su identificador.
- **Usuario administrador**: pertenece a la spec 002; guarda el identificador de la empresa y tiene el rol `ADMIN`.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Los criterios CA1 a CA4 se comprueban llamando a los endpoints desde su documentación, sin leer código. CA4 se comprueba con un fallo de la dirección y con dos altas simultáneas con el mismo correo.
- **SC-002**: Una persona da de alta su empresa con una sola petición e inicia sesión con el usuario creado, sin ningún paso intermedio.
- **SC-003**: En el 100 % de los casos probados en que falla un paso, repetir el alta con el mismo RFC y el mismo correo, corregida la causa y terminada la reversión, tiene éxito.
- **SC-004**: El 100 % de las altas con un RFC o un correo ya registrados se rechaza con un mensaje que indica cuál de los dos existe.
- **SC-005**: El 100 % de los usuarios creados por el alta tiene el rol `ADMIN` y pertenece a la empresa creada, aunque la petición indique otra cosa.
- **SC-006**: El alta responde en menos de 3 segundos en el 95 % de los casos, medido con 20 llamadas.
- **SC-007**: Los mensajes de error se muestran en español de México cuando no se pide otro idioma.
- **SC-008**: El 100 % de los intentos de llamar a las operaciones internas desde el Gateway falla.

## Assumptions

**Datos**

- La empresa se identifica por su RFC: "la empresa ya existe" significa que ese RFC ya está registrado. La razón social puede repetirse.
- La tabla `[business].[Company]` existe en la base de `ConnectionStrings:Company`, y su columna `Rfc` ya es única, aunque la estructura entregada no lo indique. Las pruebas crean la tabla con esa misma restricción.
- `AddressId` admite nulos en la tabla, pero esta alta siempre lo guarda.
- El catálogo de regímenes fiscales es el oficial del SAT para CFDI 4.0 (`c_RegimenFiscal`), que indica si cada régimen aplica a personas físicas, morales o ambas. Es una copia propia que el responsable del proyecto actualiza cuando el SAT lo cambie; el alta no consulta al SAT.
- No se comprueba ante el SAT que el RFC exista ni que tenga asignado ese régimen, ni la CURP ante RENAPO.
- `TaxRegime` admite nulos en la tabla, pero esta alta siempre lo guarda.
- El responsable del proyecto crea `[sat].[TaxRegimes]`, carga el catálogo y agrega la relación en la base real con el script [tax-regimes.sql](sql/tax-regimes.sql), en la misma base de `ConnectionStrings:Company`. Las pruebas crean ambas tablas.
- El responsable del proyecto crea en la base real las tablas de mensajería, en el esquema `messaging`, con el script [messaging.sql](sql/messaging.sql). Son genéricas: las usarán también las specs futuras que se comuniquen por mensajes.
- `Status` igual a 1 significa activa; esta spec no define otros valores.
- El rol `ADMIN` ya está registrado en el catálogo de roles de la base real. Las bases creadas con el quickstart de la spec 002, que carga "Administrador" (`ADMINISTRADOR`), necesitan agregarlo.

**Comportamiento**

- El alta es pública, como la de usuarios (spec 002): quien da de alta su empresa todavía no tiene usuario.
- La creación del usuario es el último paso, porque necesita el identificador de la empresa.

**Dependencias**

- Alta de direcciones (`/api/v1/addresses`, spec 001) y alta de usuarios (`/api/v1/identity/users`, spec 002), ambas implementadas.
- Esta spec amplía las specs 001 y 002 con las operaciones internas de FR-022 y FR-023, que se piden mediante mensajes (ver [plan.md](plan.md)).

**Desarrollo**

- Se sigue TDD, según las convenciones del proyecto.

**Fuera de alcance**

- Consulta, edición, desactivación y borrado de empresas.
- Consulta y administración del catálogo de regímenes fiscales mediante endpoints.
- Alta de más usuarios o más direcciones para una empresa.
- Verificación del correo, límites de altas por persona y protección contra altas automatizadas.
- Restringir el alta pública de usuarios de la spec 002.

## Anexo A: estructura de las tablas

Base: SQL Server. La tabla `[business].[Company]` se entregó con la descripción; `[sat].[TaxRegimes]` es nueva y se acordó el 2026-12-25.

### `[business].[Company]` (empresas)

| Columna | Tipo | Nulo | Restricciones / Claves | Default | Notas |
| :--- | :--- | :---: | :--- | :--- | :--- |
| `AddressId` | `bigint` | SÍ | — | — | Dirección de la spec 001; sin FK declarada |
| `Id` | `bigint` | NO | `PK CLUSTERED` (`pk_Company`), `IDENTITY(1,1)` | — | — |
| `Rfc` | `varchar(13)` | NO | Único | — | RFC de la empresa; único en la base real |
| `Curp` | `nvarchar(18)` | SÍ | — | — | — |
| `LegalName` | `nvarchar(max)` | NO | — | — | Razón social |
| `CommercialName` | `nvarchar(max)` | SÍ | — | — | Nombre comercial |
| `TaxRegime` | `nvarchar(3)` | SÍ | `FK` (`FK_Company_TaxRegimes`), nueva | — | `[sat].[TaxRegimes]([Code])` |
| `Status` | `int` | NO | `DF` (`DF__Company__Status__540C7B00`) | `((1))` | 1 = activa |

Almacenamiento: datos y texto (`TEXTIMAGE_ON`) en el filegroup `PRIMARY`; `pk_Company` con `ALLOW_ROW_LOCKS = ON` y `ALLOW_PAGE_LOCKS = ON`.

La estructura entregada no incluía la restricción única de `Rfc`; el responsable del proyecto confirmó el 2026-12-25 que ya existe en la base. Su nombre se consulta en la base al planear.

### `[sat].[TaxRegimes]` (regímenes fiscales)

Copia del catálogo `c_RegimenFiscal` del SAT, con sus 19 regímenes.

| Columna | Tipo | Nulo | Restricciones / Claves | Default | Notas |
| :--- | :--- | :---: | :--- | :--- | :--- |
| `Code` | `nvarchar(3)` | NO | `PK CLUSTERED` (`PK_TaxRegimes`), `CK` (`CK_TaxRegimes_Code`) | — | Clave del SAT, 3 dígitos |
| `Description` | `nvarchar(200)` | NO | — | — | Descripción oficial |
| `AppliesToIndividuals` | `bit` | NO | `CK` (`CK_TaxRegimes_PersonType`) | — | Aplica a personas físicas |
| `AppliesToLegalEntities` | `bit` | NO | `CK` (`CK_TaxRegimes_PersonType`) | — | Aplica a personas morales; al menos uno de los dos es verdadero |
