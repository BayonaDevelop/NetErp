# Feature Specification: Addresses (API de Direcciones)

**Feature Branch**: `001-addresses`

**Created**: 2026-12-10

**Status**: Draft

**Input**: User description: "Especificación 001 Addresses: API que administra las direcciones usadas en toda la aplicación: consulta de países, estados, municipios, localidades, tipos de asentamiento, colonias y calles, y alta y consulta de direcciones. Incluye la estructura de las tablas existentes del esquema `addresses`."

## Clarifications

### Session 2026-12-05

- Q: ¿Esta spec incluye endpoints para dar de alta localidades, colonias y calles? → A: No. Solo se da de alta la dirección (HU8); si su colonia o su calle no existen, el alta las crea.
- Q: ¿Cómo se envían la calle principal y la calle A en el alta? → A: Por nombre, junto con el nombre de su colonia, el tipo de asentamiento y la localidad; si no existen, se crean.
- Q: ¿Qué formato tienen los nombres de las propiedades de entrada y salida? → A: En inglés y en snake_case (por ejemplo `zip_code`).
- Q: ¿Qué valor guarda el código de una colonia nueva creada por el alta? → A: Ninguno; la colonia se crea sin código.
- Q: ¿Qué pasa si se guarda una dirección exactamente igual a una ya guardada? → A: No se crea otra; se devuelve el identificador de la existente, con una respuesta de éxito distinta de la de "creada".
- Q: Si la colonia ya existe en la localidad con otro código postal, ¿se usa la existente o se crea otra? → A: Se crea otra: la colonia se reconoce por nombre, localidad y código postal (un código postal vacío solo coincide con una colonia sin código postal).
- Q: ¿Qué código postal se usa para buscar o crear la colonia de la calle de referencia A? → A: Ninguno: se busca solo por nombre y localidad.
- Q: Si a la jerarquía de la calle de una dirección le falta un nivel, ¿qué responde la consulta? → A: Un error del servidor por datos inconsistentes, con un mensaje traducible genérico.

### Session 2026-12-10

- Q: ¿Quien consulta puede elegir el tamaño de página? → A: Sí, de 1 a 100 registros; si no lo indica, son 10.
- Q: ¿Qué se entrega si la página pedida es mayor que las existentes? → A: Una lista vacía con el total real, no un error.
- Q: ¿Cuándo se crea el punto de entrada único (Gateway)? → A: Con esta spec, por ser la primera.
- Q: ¿"Juarez" y "Juárez" son el mismo nombre? → A: Solo en los filtros de búsqueda; en el alta son nombres distintos. Una calle es única por su nombre y el identificador de su colonia (`SettlementId`).
- Q: ¿La consulta de colonias debe incluir el código postal en cada resultado? → A: No; solo identificador y nombre.
- Q: ¿La consulta de una dirección debe incluir la calle de referencia A? → A: Sí, su identificador (vacío si no tiene); lo mismo aplica para la calle B.
- Q: ¿El alta debe permitir enviar también la calle de referencia B? → A: Sí, opcional y con las mismas reglas que la calle A; cada una se puede enviar sin la otra.
- Q: ¿El tipo de asentamiento se envía en el alta por identificador o por nombre? → A: Por identificador, obtenido en HU5.

### Session 2026-12-11

- Q: ¿Qué nombres debe incluir la consulta de una dirección, además de los identificadores? → A: El de la calle principal, los de las calles de referencia A y B (vacíos si no tiene), el de la colonia y el del tipo de asentamiento.

## User Scenarios & Testing *(mandatory)*

Los usuarios de esta API son otros servicios de NetErp y una interfaz gráfica que queda fuera del alcance. Las consultas siguen la jerarquía geográfica: país → estado → municipio → localidad → colonia → calle → dirección. En este documento, "HU1" a "HU9" equivalen a "User Story 1" a "User Story 9".

Reglas comunes a las consultas de listas paginadas (HU1–HU4, HU6 y HU7):

- Quien consulta puede indicar el número de página y el tamaño de página (de 1 a 100). Si no los indica, recibe la primera página con 10 resultados como máximo.
- Junto con los resultados se informan la página, el tamaño de página, el total de registros que cumplen el filtro y el total de páginas.

Reglas comunes a todas las consultas de lista (HU1–HU7):

- El filtro por nombre es opcional, busca el texto en cualquier parte del nombre y no distingue mayúsculas de minúsculas ni letras con y sin acento ("Juar" encuentra "Juárez"). La "ñ" sí se distingue de la "n".
- Los resultados se ordenan alfabéticamente por nombre.
- Si no hay datos que cumplan el filtro, se entrega una lista vacía, no un error.

### User Story 1 - Consultar países (Priority: P1)

Como usuario del API, quiero consultar los países, filtrando opcionalmente por parte del nombre, para obtener de cada uno su identificador, nombre y bandera.

**Why this priority**: El país es la raíz de la jerarquía; sin él no se puede navegar al resto de la dirección.

**Independent Test**: Llamar al endpoint de países sin parámetros, con un fragmento de nombre y con distintas páginas, y revisar la respuesta.

**Acceptance Scenarios**:

1. **(CA01)** **Given** existen países registrados, **When** se consultan sin parámetros, **Then** se reciben como máximo 10 países de la primera página, cada uno con identificador, nombre y bandera (vacía si no está registrada), más el total de países.
2. **(CA02)** **Given** existe el país "México", **When** se consultan los países con el texto "Méx", **Then** la respuesta incluye "México" y solo países cuyo nombre contiene ese texto.
3. **Given** ningún país contiene el texto "zzz", **When** se consultan los países con "zzz", **Then** se recibe una lista vacía y un total de 0.
4. **Given** existen más de 10 países, **When** se pide la página 2 sin indicar tamaño, **Then** se reciben los países del 11 al 20 en orden alfabético.
5. **Given** existen más de 25 países, **When** se pide la página 1 con tamaño 25, **Then** se reciben los primeros 25 países en orden alfabético.

---

### User Story 2 - Consultar estados de un país (Priority: P1)

Como usuario del API, quiero consultar los estados de un país, enviando su identificador y opcionalmente parte del nombre del estado, para obtener de cada uno su identificador, nombre y escudo de armas.

**Why this priority**: Segundo nivel de la jerarquía, necesario para capturar cualquier dirección.

**Independent Test**: Llamar al endpoint de estados con el identificador de un país conocido, con y sin fragmento de nombre.

**Acceptance Scenarios**:

1. **(CA03)** **Given** el país X tiene estados, **When** se consultan sin filtro de nombre, **Then** se reciben como máximo 10 estados de ese país con identificador, nombre y escudo de armas (vacío si no está registrado).
2. **(CA04)** **Given** el país X tiene el estado "Jalisco", **When** se consultan sus estados con el texto "Jal", **Then** la respuesta incluye "Jalisco" y solo estados de ese país cuyo nombre contiene el texto.
3. **Given** no se envía el identificador del país, **When** se consultan los estados, **Then** se recibe un error de validación que indica que el país es obligatorio.
4. **Given** el identificador de país no existe, **When** se consultan sus estados, **Then** se recibe una lista vacía.

---

### User Story 3 - Consultar municipios de un estado (Priority: P1)

Como usuario del API, quiero consultar los municipios de un estado, enviando su identificador y opcionalmente parte del nombre del municipio, para obtener de cada uno su identificador y nombre.

**Why this priority**: Tercer nivel de la jerarquía.

**Independent Test**: Llamar al endpoint de municipios con el identificador de un estado conocido, con y sin fragmento de nombre.

**Acceptance Scenarios**:

1. **(CA05)** **Given** el estado Y tiene municipios, **When** se consultan sin filtro de nombre, **Then** se reciben como máximo 10 municipios de ese estado con identificador y nombre.
2. **(CA06)** **Given** el estado Y tiene el municipio "Zapopan", **When** se consultan con el texto "Zap", **Then** la respuesta incluye "Zapopan" y solo municipios de ese estado cuyo nombre contiene el texto.
3. **Given** no se envía el identificador del estado, **When** se consultan los municipios, **Then** se recibe un error de validación que indica que el estado es obligatorio.

---

### User Story 4 - Consultar localidades de un municipio (Priority: P1)

Como usuario del API, quiero consultar las localidades de un municipio, enviando su identificador y opcionalmente parte del nombre de la localidad, para obtener de cada una su identificador y nombre.

**Why this priority**: Cuarto nivel de la jerarquía; la localidad es obligatoria para guardar una dirección.

**Independent Test**: Llamar al endpoint de localidades con el identificador de un municipio conocido, con y sin fragmento de nombre.

**Acceptance Scenarios**:

1. **(CA07)** **Given** el municipio Z tiene localidades, **When** se consultan sin filtro de nombre, **Then** se reciben como máximo 10 localidades de ese municipio con identificador y nombre.
2. **(CA08)** **Given** el municipio Z tiene una localidad cuyo nombre contiene "Centro", **When** se consultan con el texto "Centro", **Then** la respuesta incluye esa localidad y solo localidades de ese municipio cuyo nombre contiene el texto.
3. **Given** no se envía el identificador del municipio, **When** se consultan las localidades, **Then** se recibe un error de validación que indica que el municipio es obligatorio.

---

### User Story 5 - Consultar tipos de asentamiento (Priority: P2)

Como usuario del API, quiero consultar los tipos de asentamiento (por ejemplo "Colonia", "Fraccionamiento", "Barrio"), filtrando opcionalmente por parte del nombre, para obtener de cada uno su identificador y nombre.

**Why this priority**: Catálogo de apoyo para clasificar colonias; no bloquea la navegación principal.

**Independent Test**: Llamar al endpoint de tipos de asentamiento con y sin fragmento de nombre.

**Acceptance Scenarios**:

1. **(CA09)** **Given** existen tipos de asentamiento, **When** se consultan sin parámetros, **Then** se reciben todos, sin paginar, con identificador y nombre, en orden alfabético.
2. **(CA10)** **Given** existe el tipo "Fraccionamiento", **When** se consultan con el texto "Frac", **Then** la respuesta incluye "Fraccionamiento" y solo tipos cuyo nombre contiene el texto.
3. **Given** ningún tipo contiene el texto "zzz", **When** se consultan con "zzz", **Then** se recibe una lista vacía.

---

### User Story 6 - Consultar colonias de una localidad (Priority: P1)

Como usuario del API, quiero consultar las colonias de una localidad, enviando su identificador y opcionalmente parte del nombre de la colonia, para obtener de cada una su identificador y nombre.

**Why this priority**: Quinto nivel de la jerarquía.

**Independent Test**: Llamar al endpoint de colonias con el identificador de una localidad conocida, con y sin fragmento de nombre.

**Acceptance Scenarios**:

1. **(CA11)** **Given** la localidad L tiene colonias, **When** se consultan sin filtro de nombre, **Then** se reciben como máximo 10 colonias de esa localidad con identificador y nombre.
2. **(CA12)** **Given** la localidad L tiene la colonia "Americana", **When** se consultan con el texto "Amer", **Then** la respuesta incluye "Americana" y solo colonias de esa localidad cuyo nombre contiene el texto.
3. **Given** no se envía el identificador de la localidad, **When** se consultan las colonias, **Then** se recibe un error de validación que indica que la localidad es obligatoria.

---

### User Story 7 - Consultar calles de una colonia (Priority: P1)

Como usuario del API, quiero consultar las calles de una colonia, enviando su identificador y opcionalmente parte del nombre de la calle, para obtener de cada una su identificador y nombre.

**Why this priority**: Último nivel antes de la dirección; la calle es obligatoria para guardar una dirección.

**Independent Test**: Llamar al endpoint de calles con el identificador de una colonia conocida, con y sin fragmento de nombre.

**Acceptance Scenarios**:

1. **(CA13)** **Given** la colonia C tiene calles, **When** se consultan sin filtro de nombre, **Then** se reciben como máximo 10 calles de esa colonia con identificador y nombre.
2. **(CA14)** **Given** la colonia C tiene la calle "Av. Juárez", **When** se consultan con el texto "Juár", **Then** la respuesta incluye "Av. Juárez" y solo calles de esa colonia cuyo nombre contiene el texto.
3. **Given** no se envía el identificador de la colonia, **When** se consultan las calles, **Then** se recibe un error de validación que indica que la colonia es obligatoria.

---

### User Story 8 - Guardar una dirección (Priority: P1)

Como usuario del API, quiero guardar una dirección con código postal, número interior, número exterior, indicaciones, la calle principal y, opcionalmente, las calles de referencia A y B, para que el resto de la aplicación tenga direcciones válidas. Cada calle se envía con su nombre, el nombre de su colonia, el identificador del tipo de asentamiento de la colonia y el identificador de la localidad. Si la colonia o la calle no existen, se crean junto con la dirección.

**Why this priority**: Es la única operación de escritura y el propósito final del servicio.

**Independent Test**: Guardar una dirección válida sobre una calle existente y otra sobre una calle nueva, y verificar que se recibe su identificador; enviar una inválida y verificar que se rechaza con los motivos.

**Acceptance Scenarios**:

1. **(CA15)** **Given** la localidad L tiene la colonia "Americana" (código postal "44160") con la calle "Av. Juárez", **When** se guarda una dirección con esa calle, esa colonia, el identificador del tipo de asentamiento "Colonia", el de la localidad L, código postal "44160", número exterior "123", número interior "4B" e indicaciones "Portón negro", **Then** la dirección queda guardada sobre la calle existente, sin crear otra calle ni otra colonia, y se recibe su identificador.
2. **Given** la colonia "Americana" (código postal "44160") no tiene la calle "Libertad", **When** se guarda una dirección con esa calle, esa colonia y ese código postal, **Then** se crea la calle en esa colonia, se guarda la dirección sobre ella y se recibe su identificador.
3. **Given** la localidad L solo tiene la colonia "Americana" con código postal "44160", **When** se guarda una dirección en "Americana" con código postal "44170", **Then** se crea otra colonia "Americana" con código postal "44170" en la localidad L, con su calle y la dirección.
4. **Given** la localidad L no tiene la colonia "Nueva Esperanza", **When** se guarda una dirección con calle "Roble", esa colonia y tipo de asentamiento T, **Then** se crean la colonia (con tipo T y el código postal de la dirección), la calle y la dirección, y se recibe el identificador de la dirección.
5. **Given** se envía la calle de referencia A, la B o ambas, cada una con su colonia, tipo y localidad, **When** se guarda, **Then** la colonia de cada una se busca por nombre y localidad sin tener en cuenta el código postal, la calle se busca o se crea en ella y la dirección queda guardada con las calles de referencia enviadas.
6. **Given** falta el nombre de la calle, el nombre de la colonia, el tipo de asentamiento o la localidad de la calle principal, **When** se intenta guardar, **Then** se rechaza con un error de validación por cada dato faltante y no se guarda nada.
7. **Given** la localidad o el tipo de asentamiento enviados no existen, **When** se intenta guardar, **Then** se rechaza con un error de validación que indica cuál no existe y no se crea nada.
8. **Given** el código postal tiene más de 15 caracteres, o el número interior o exterior más de 10, **When** se intenta guardar, **Then** se rechaza con un error de validación por cada campo inválido y no se guarda nada.
9. **Given** ya existe una dirección idéntica (FR-017), **When** se guarda otra vez, **Then** no se crea otra y se recibe el identificador de la existente, con una respuesta de éxito distinta de la de creación.
10. **Given** el cuerpo enviado no es una petición bien formada, **When** se intenta guardar, **Then** se rechaza como petición mal formada y no se guarda nada.

---

### User Story 9 - Obtener una dirección (Priority: P1)

Como usuario del API, quiero obtener una dirección por su identificador para usarla en otros servicios, y recibir los identificadores de la dirección, país, estado, municipio, localidad, colonia, tipo de asentamiento, calle principal y calles de referencia A y B (vacíos si no tiene), los nombres de la colonia, del tipo de asentamiento, de la calle principal y de las calles de referencia A y B (vacíos si no tiene), además del código postal, número interior, número exterior e indicaciones.

**Why this priority**: Permite a los demás servicios usar las direcciones guardadas; completa el ciclo alta → consulta.

**Independent Test**: Consultar por su identificador una dirección existente y comparar los datos recibidos con los registrados.

**Acceptance Scenarios**:

1. **(CA16)** **Given** existe la dirección D guardada sobre la calle S, **When** se consulta D por su identificador, **Then** se reciben todos los campos indicados, con los identificadores de la colonia, el tipo de asentamiento, la localidad, el municipio, el estado y el país a los que pertenece la calle S, y los nombres de la calle S, su colonia y su tipo de asentamiento.
2. **Given** no existe una dirección con el identificador enviado, **When** se consulta, **Then** se recibe "no encontrado" con un mensaje traducible.
3. **Given** existe una dirección guardada con calle de referencia A y sin calle B, **When** se consulta, **Then** se reciben el identificador y el nombre de la calle A, y los de la calle B vacíos.
4. **Given** existe la dirección D pero a la jerarquía de su calle principal le falta un nivel, **When** se consulta D, **Then** se recibe un error del servidor por datos inconsistentes con un mensaje traducible genérico.

---

### Edge Cases

**Consultas de lista**

- Número de página menor que 1 o no numérico: error de validación.
- Tamaño de página menor que 1, mayor que 100 o no numérico: error de validación.
- Número de página mayor que las existentes: lista vacía con el total real.
- Identificador del nivel padre ausente, no numérico o demasiado grande para ser un identificador: error de validación.
- Identificador del nivel padre que no existe: lista vacía con total 0.
- Texto de búsqueda vacío o solo con espacios: equivale a no enviar filtro.
- Texto de búsqueda sin acento ("Mexico"): encuentra también los nombres con acento ("México"), y al revés.
- Colonias con el mismo nombre y distinto código postal en una localidad (HU6): aparecen como resultados separados, cada una con su identificador y nombre, sin el código postal.

**Alta de direcciones**

- Campos opcionales enviados vacíos: se guardan sin valor.
- Calle A o B igual a la calle principal, o iguales entre sí: se acepta.
- Calle B enviada sin calle A: se acepta.
- Misma calle o colonia nueva repetida en la petición: se crea una sola vez y se reutiliza; las calles se procesan en el orden principal, A y B.
- Identificador de localidad o de tipo de asentamiento no numérico: se rechaza la petición y no se guarda nada.
- Calle A o B enviada con datos incompletos: error de validación por cada dato faltante.
- Nombre de calle o colonia con espacios al inicio o al final: se quitan antes de buscar o crear.
- Nombre de calle o colonia que solo difiere en mayúsculas o minúsculas de uno existente: se usa el existente.
- Nombre de calle o colonia que difiere en acentos de uno existente ("Av. Juarez" y "Av. Juárez"): son distintos y se crea uno nuevo.
- Calle con el mismo nombre en otra colonia: es otra calle; no se reutiliza.
- Alta sin código postal: la colonia de la calle principal se busca solo entre las que no tienen código postal; si no hay, se crea una sin código postal.
- Colonia de la calle A o B repetida en la localidad con distintos códigos postales: se usa la de identificador menor.
- Colonia de la calle A o B inexistente en la localidad: se crea sin código postal.
- Colonia existente enviada con otro tipo de asentamiento: se usa la existente y conserva su tipo; el tipo enviado debe existir de todos modos.
- Falla a mitad del alta: no queda nada guardado.
- Dos altas idénticas simultáneas: pueden crear dos registros; se acepta en esta versión.

**Consulta de una dirección**

- Identificador no numérico: se rechaza como petición mal formada, con un mensaje traducible.
- Calle de referencia A o B asignada que no existe en la tabla de calles: se devuelve su identificador con el nombre vacío.
- Tipo de asentamiento de la colonia que no existe en su tabla: se devuelve su identificador con el nombre vacío.

**Disponibilidad**

- La base de datos no responde durante una petición: "servicio no disponible" con mensaje traducible.
- Falta la cadena de conexión al arrancar, o está vacía: el servicio no arranca y falla con un error de configuración.

## Requirements *(mandatory)*

### Functional Requirements

**Consultas de lista**

- **FR-001**: Cada historia de usuario (HU1–HU9) MUST exponerse como un endpoint propio.
- **FR-002**: HU1–HU7 y HU9 MUST ser de solo lectura. La única operación de escritura es el alta de direcciones (HU8), que puede crear colonias y calles como parte de ella.
- **FR-003**: Las consultas de países, estados, municipios, localidades, colonias y calles MUST paginar, aceptar el número de página (por defecto 1) y el tamaño de página (de 1 a 100, por defecto 10), y rechazar valores fuera de esos límites o no numéricos.
- **FR-004**: Las consultas paginadas MUST informar la página, el tamaño de página, el total de registros que cumplen el filtro y el total de páginas.
- **FR-005**: La consulta de tipos de asentamiento MUST devolver todos los resultados sin paginar.
- **FR-006**: Todas las consultas de lista MUST aceptar un filtro opcional por parte del nombre, sin distinguir mayúsculas de minúsculas ni letras con y sin acento (la "ñ" sí se distingue de la "n"), y ordenar por nombre.
- **FR-007**: Las consultas de estados, municipios, localidades, colonias y calles MUST exigir el identificador de su nivel padre (país, estado, municipio, localidad y colonia, respectivamente) y rechazar la petición si falta, no es numérico o es demasiado grande para ser un identificador.
- **FR-008**: Cada resultado MUST contener: país → identificador, nombre y bandera; estado → identificador, nombre y escudo de armas; municipio, localidad, tipo de asentamiento, colonia y calle → identificador y nombre.

**Alta de direcciones**

- **FR-009**: El sistema MUST validar toda la petición antes de guardar y, si falla, devolver todos los errores encontrados sin guardar nada.
- **FR-010**: La calle principal MUST ser obligatoria e incluir nombre de la calle, nombre de la colonia, identificador del tipo de asentamiento e identificador de la localidad. Las calles de referencia A y B son opcionales e independientes entre sí; cada una que se envíe MUST incluir los mismos datos.
- **FR-011**: El sistema MUST rechazar una localidad o un tipo de asentamiento que no existan, indicando cuál.
- **FR-012**: Código postal (máximo 15 caracteres), número interior (máximo 10), número exterior (máximo 10) e indicaciones (sin límite) MUST ser opcionales.
- **FR-013**: Los nombres de calle y colonia MUST compararse en el alta sin distinguir mayúsculas de minúsculas y sin los espacios al inicio y al final, pero distinguiendo los acentos.
- **FR-014**: El sistema MUST buscar la colonia de la calle principal por nombre, localidad y código postal de la dirección (un código postal vacío solo coincide con una colonia sin código postal), y la de las calles A y B solo por nombre y localidad (si hay varias, la de identificador menor). Si no existe, MUST crearla con el nombre, la localidad y el tipo de asentamiento enviados, sin código de colonia, y con el código postal de la dirección solo si es la de la calle principal.
- **FR-015**: Una calle MUST ser única por la combinación de su nombre y el identificador de su colonia (`SettlementId`). El sistema MUST buscar cada calle por esa combinación y, si no existe, crearla en esa colonia.
- **FR-016**: El alta MUST ser atómica: colonias, calles y dirección se guardan completas o no se guarda nada.
- **FR-017**: Antes de guardar, el sistema MUST buscar una dirección idéntica: misma calle principal, calle A, calle B, código postal, número interior, número exterior e indicaciones, comparados sin los espacios al inicio y al final; un dato vacío solo coincide con otro vacío, y las mayúsculas y los acentos sí se distinguen ("4b" y "4B" son distintos). Si existe, MUST devolver su identificador sin crear otra, con una respuesta de éxito distinta de la de creación.
- **FR-018**: Al guardar una dirección válida, el sistema MUST devolver el identificador asignado.

**Consulta de una dirección**

- **FR-019**: La consulta MUST devolver los campos listados en HU9, incluidos los identificadores y los nombres de las calles de referencia A y B (vacíos si no tiene), y obtener los identificadores geográficos, la colonia y el tipo de asentamiento, con sus nombres, a partir de la calle principal.
- **FR-020**: La consulta de una dirección inexistente MUST responder "no encontrado".
- **FR-021**: Si falta la calle, colonia, localidad, municipio, estado o país de la jerarquía, la consulta MUST responder un error del servidor por datos inconsistentes, con un mensaje genérico que no indica qué nivel falta. El tipo de asentamiento y las calles de referencia A y B no se revisan aparte.

**Generales**

- **FR-022**: Los nombres de las propiedades de entrada y salida MUST estar en inglés y en snake_case (por ejemplo `zip_code`, `internal_number`).
- **FR-023**: Cada endpoint MUST documentar propósito, parámetros, respuestas posibles y ejemplos, y poder probarse desde la documentación.
- **FR-024**: Todos los mensajes visibles MUST ser traducibles, con español de México por defecto, y quien llama MUST poder indicar el idioma en la petición.
- **FR-025**: Si la base de datos no responde durante una petición, el sistema MUST responder "servicio no disponible".
- **FR-026**: Si falta la cadena de conexión al arrancar, o está vacía, el servicio MUST NOT arrancar y MUST fallar con un error de configuración.
- **FR-027**: Esta spec MUST crear el punto de entrada único de NetErp (Gateway). Los endpoints de HU1–HU9 y su documentación MUST ser accesibles solo a través de él y mediante conexión segura (HTTPS).
- **FR-028**: El servicio y el Gateway MUST enviar telemetría (trazas, métricas y registros) al recolector del proyecto, sin incluir los datos de las direcciones.

### Secrets

- **Cadena de conexión a la base de datos** (servidor, base, usuario y contraseña): se lee de la clave `ConnectionStrings:Addresses`, que se crea vacía y se rellena en cada equipo, y nunca se guarda en el código ni en el repositorio.
  - **En local**: apunta al SQL Server de desarrollo (`127.0.0.1`, base `erp`, usuario SQL) y se guarda en los secrets del proyecto Application, que el proyecto Api comparte. Formato, con el usuario y la contraseña solo en los secrets:

    ```text
    Data Source=127.0.0.1;Initial Catalog=erp;Persist Security Info=True;User ID=<usuario>;Password=<contraseña>;Pooling=True;MultipleActiveResultSets=True;Encrypt=False;TrustServerCertificate=True;
    ```

  - **En contenedores**: la variable `ConnectionStrings__Addresses` se carga desde un archivo `.env` (fuera del repositorio), generado a partir del secret `ConnectionStrings:Addresses` del mismo proyecto, cambiando `127.0.0.1` por `host.docker.internal`, porque dentro del contenedor `127.0.0.1` es el propio contenedor.
  - **Pruebas automáticas**: el secret `ConnectionStrings:AddressesTest`, del mismo proyecto, apunta a la base `erp-test` del mismo servidor, exclusiva para las pruebas, que crea el responsable del proyecto. Las pruebas borran y crean sus tablas, así que nunca debe apuntar a `erp`.
- **Contraseña del certificado HTTPS del Gateway**: es un valor aleatorio en base64, generado en cada equipo, que se guarda en la clave `KerstelPassword` de los secrets del proyecto Gateway y, en contenedores, se carga desde el mismo archivo `.env`. El archivo del certificado tampoco se guarda en el repositorio.

### Key Entities *(include if feature involves data)*

- **País**: raíz de la jerarquía. Identificador, código, ISO2, ISO3, nombre, expresión del código postal, expresión del registro SAT, región, escudo de armas y bandera.
- **Estado**: pertenece a un país. Identificador, código, ISO, nombre y escudo de armas.
- **Municipio**: pertenece a un estado. Identificador, código, ISO y nombre.
- **Localidad**: pertenece a un municipio. Identificador, código, nombre, urbana o rural, latitud y longitud.
- **Tipo de asentamiento**: clasifica colonias. Identificador y nombre.
- **Colonia**: pertenece a una localidad y tiene un tipo de asentamiento. Identificador, código (opcional), nombre y código postal (opcional).
- **Calle**: pertenece a una colonia. Identificador y nombre. Única por nombre y colonia.
- **Dirección**: pertenece a una calle principal y, opcionalmente, a calles de referencia A y B. Identificador, código postal, número interior, número exterior e indicaciones.

La estructura exacta de las tablas existentes está en el [Anexo A](#anexo-a-estructura-de-las-tablas-existentes).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Los 16 criterios de aceptación (CA01–CA16) se comprueban llamando a los endpoints desde su documentación y revisando la respuesta, sin leer código.
- **SC-002**: Una persona que no conoce el API llega de un país conocido a una calle concreta, por los 6 niveles, en menos de 2 minutos usando solo la documentación.
- **SC-003**: El 100 % de las páginas contiene como máximo el tamaño de página pedido (10 si no se indica), y la suma de los elementos de todas las páginas coincide con el total informado.
- **SC-004**: El 100 % de las direcciones inválidas probadas se rechaza sin quedar guardada, con un mensaje por cada campo inválido.
- **SC-005**: En el 100 % de los casos probados, una dirección guardada y consultada después devuelve los valores enviados en los campos de HU9, con los identificadores geográficos y los nombres de calles, colonia y tipo de asentamiento correctos.
- **SC-006**: Las consultas y el alta responden en menos de 1 segundo en el 95 % de los casos con los datos reales del proyecto, medido con 20 llamadas por endpoint.
- **SC-007**: Los mensajes de error se muestran en español de México cuando no se pide otro idioma.
- **SC-008**: El 100 % de los intentos de llamar a los endpoints sin pasar por el Gateway falla.

## Assumptions

**Datos**

- Las tablas ya existen y contienen el catálogo; esta spec no crea ni modifica su estructura.
- El código de colonia (`Settlement.Code`) admite nulos en la base real (ajustado el 2026-12-05), aunque el Anexo A, tomado de la estructura de referencia, lo marca como obligatorio. El alta de colonias nuevas depende de esto.
- El identificador de los estados se asume único, aunque su tabla no declara llave primaria.
- Municipios y tipos de asentamiento no tienen escudo de armas, así que solo devuelven identificador y nombre.
- Los nombres geográficos se devuelven como están guardados y no se traducen.

**Comportamiento**

- Los nombres que devuelve la consulta de una dirección son los guardados en los catálogos: si la colonia ya existía con otro tipo de asentamiento, se recibe el suyo, no el enviado en el alta.
- El caso de jerarquía incompleta se comprueba con datos de prueba; no se alteran datos de la base real para provocarlo.

**Desarrollo**

- Se sigue TDD, según las convenciones del proyecto: cada historia incluye pruebas escritas antes de la implementación.

**Fuera de alcance**

- Cuentas de usuario, autenticación y autorización.
- Endpoints propios para dar de alta localidades, colonias o calles. Las localidades no se crean en ningún caso.
- Edición y borrado de direcciones.
- Consulta de direcciones por criterios distintos al identificador.
- Interfaz gráfica.

## Anexo A: estructura de las tablas existentes

Referencia entregada con la descripción. Base: SQL Server, esquema `addresses`. Todas las tablas están en el grupo de archivos `PRIMARY` (`TEXTIMAGE_ON [PRIMARY]`). La única llave foránea declarada es la de `City` a `Country`; las demás relaciones existen solo por sus columnas de identificador.

### `[addresses].[Country]` (países)

Llave primaria: `pk_country` (`Id`, `CLUSTERED`, sin `IDENTITY`).

| Columna | Tipo de dato | Nulabilidad | Notas |
| :--- | :--- | :--- | :--- |
| `Id` | `int` | `NOT NULL` | Llave primaria |
| `Code` | `int` | `NOT NULL` | — |
| `Iso2` | `nvarchar(5)` | `NULL` | — |
| `Iso3` | `nvarchar(5)` | `NULL` | — |
| `Name` | `nvarchar(max)` | `NOT NULL` | — |
| `ZipCodeRegex` | `nvarchar(max)` | `NULL` | — |
| `SatRegistrationRegex` | `nvarchar(max)` | `NULL` | — |
| `Region` | `nvarchar(120)` | `NULL` | — |
| `CoatOfArms` | `nvarchar(max)` | `NULL` | — |
| `Flag` | `nvarchar(max)` | `NULL` | — |

### `[addresses].[City]` (estados, a pesar del nombre)

Sin llave primaria declarada. Llave foránea: `fk_cicy_country` (`CountryId` → `[addresses].[Country].[Id]`).

| Columna | Tipo de dato | Nulabilidad | Notas |
| :--- | :--- | :--- | :--- |
| `CountryId` | `int` | `NOT NULL` | Llave foránea a `Country` |
| `Id` | `bigint` | `NOT NULL` | — |
| `Code` | `int` | `NOT NULL` | — |
| `Iso` | `nvarchar(10)` | `NULL` | — |
| `Name` | `nvarchar(max)` | `NOT NULL` | — |
| `CoatOfArms` | `nvarchar(max)` | `NULL` | — |

### `[addresses].[Municipality]` (municipios)

Llave primaria: `PK_Municipality` (`Id`, `CLUSTERED`).

| Columna | Tipo de dato | Nulabilidad | Notas |
| :--- | :--- | :--- | :--- |
| `CityId` | `bigint` | `NOT NULL` | Referencia a `City`, sin llave foránea |
| `Id` | `bigint` | `NOT NULL` | Llave primaria, `IDENTITY(1,1)` |
| `Code` | `int` | `NOT NULL` | — |
| `Iso` | `nvarchar(10)` | `NULL` | — |
| `Name` | `nvarchar(max)` | `NOT NULL` | — |

### `[addresses].[Locality]` (localidades)

Llave primaria: `PK_Locality` (`Id`, `CLUSTERED`).

| Columna | Tipo de dato | Nulabilidad | Notas |
| :--- | :--- | :--- | :--- |
| `MunicipalityId` | `bigint` | `NOT NULL` | Referencia a `Municipality`, sin llave foránea |
| `Id` | `bigint` | `NOT NULL` | Llave primaria, `IDENTITY(1,1)` |
| `Code` | `int` | `NOT NULL` | — |
| `Name` | `nvarchar(max)` | `NOT NULL` | — |
| `IsUrban` | `bit` | `NOT NULL` | — |
| `Latitude` | `decimal(16, 8)` | `NULL` | — |
| `Longitude` | `decimal(16, 8)` | `NULL` | — |

### `[addresses].[SettlementType]` (tipos de asentamiento)

Llave primaria: `PK_SettlementType` (`Id`, `CLUSTERED`).

| Columna | Tipo de dato | Nulabilidad | Notas |
| :--- | :--- | :--- | :--- |
| `Id` | `int` | `NOT NULL` | Llave primaria, `IDENTITY(1,1)` |
| `Name` | `nvarchar(max)` | `NOT NULL` | — |

### `[addresses].[Settlement]` (colonias)

Llave primaria: `PK_Settlement` (`Id`, `CLUSTERED`).

| Columna | Tipo de dato | Nulabilidad | Notas |
| :--- | :--- | :--- | :--- |
| `SettlementTypeId` | `int` | `NOT NULL` | Referencia a `SettlementType`, sin llave foránea |
| `LocalityId` | `bigint` | `NOT NULL` | Referencia a `Locality`, sin llave foránea |
| `Id` | `bigint` | `NOT NULL` | Llave primaria, `IDENTITY(1,1)` |
| `Code` | `int` | `NOT NULL` | En la base real admite nulos (ver Assumptions) |
| `Name` | `nvarchar(max)` | `NOT NULL` | — |
| `ZipCode` | `nvarchar(20)` | `NULL` | — |

### `[addresses].[Street]` (calles)

Llave primaria: `PK_Street` (`Id`, `CLUSTERED`).

| Columna | Tipo de dato | Nulabilidad | Notas |
| :--- | :--- | :--- | :--- |
| `SettlementId` | `bigint` | `NOT NULL` | Referencia a `Settlement`, sin llave foránea |
| `Id` | `bigint` | `NOT NULL` | Llave primaria, `IDENTITY(1,1)` |
| `Name` | `nvarchar(max)` | `NOT NULL` | — |

### `[addresses].[Addresses]` (direcciones)

Llave primaria: `PK_Addresses` (`Id`, `CLUSTERED`).

| Columna | Tipo de dato | Nulabilidad | Notas |
| :--- | :--- | :--- | :--- |
| `StreetId` | `bigint` | `NOT NULL` | Calle principal; referencia a `Street`, sin llave foránea |
| `StreetAId` | `bigint` | `NULL` | Calle de referencia A, sin llave foránea |
| `StreetBId` | `bigint` | `NULL` | Calle de referencia B, sin llave foránea |
| `Id` | `bigint` | `NOT NULL` | Llave primaria, `IDENTITY(1,1)` |
| `ZipCode` | `nvarchar(15)` | `NULL` | — |
| `InternalNumber` | `nvarchar(10)` | `NULL` | — |
| `ExternalNumber` | `nvarchar(10)` | `NULL` | — |
| `Indications` | `nvarchar(max)` | `NULL` | — |
