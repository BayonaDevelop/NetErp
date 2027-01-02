# Feature Specification: Saga (módulo independiente de transacciones distribuidas)

**Feature Branch**: `004-saga`

**Created**: 2026-12-27

**Status**: Draft

**Input**: User description: "Separar los componentes de transacciones SAGA en un módulo independiente: crear el proyecto `Saga` en `src/infrastructure`, mover a él todo lo relacionado con el patrón outbox de saga y crear una regla en CLAUDE.md para reorganizar el proyecto `Application` de todas las specs por tipo de componente (`Dto.Requests`, `Dto.Responses`, `Validators`, `Commands`, `Queries`), sin espacios de nombres por funcionalidad y sin afectar el funcionamiento de las specs."

## Clarifications

### Session 2026-12-27

- Q: ¿Se mueve a `Saga` solo la saga y su outbox, o toda la mensajería de `Commons`? → A: Toda la mensajería: envío y recepción, contratos de uso general, outbox, sagas y las dos librerías.
- Q: ¿Los mecanismos de Company que no dependen de su negocio (esperar la respuesta de la saga, reintentar las vencidas y clasificar sus fallos) se mueven a `Saga`? → A: Sí, se generalizan y se mueven. En Company quedan solo los pasos y datos del alta de una empresa.
- Q: ¿En qué espacios de nombres van las clases de `Application` que no son DTO, validador, comando ni consulta? → A: En una lista cerrada: `Contracts`, `Resources`, `MessageHandlers`, `Saga`, `Security` y `Common`.

## User Scenarios & Testing *(mandatory)*

Los usuarios de esta spec son los responsables de los servicios de NetErp que usan transacciones distribuidas: hoy Company, que las dirige, y Addresses e Identity, que participan en ellas. Quien llama a los endpoints no debe notar ningún cambio. En este documento, "HU1" a "HU3" equivalen a "User Story 1" a "User Story 3".

Términos usados:

- **Saga**: operación que abarca varios servicios y que se revierte por completo si algo falla.
- **Outbox**: registro que guarda los mensajes junto con los datos, para que se envíen solo si los datos se guardaron.
- **Funcionalidad**: lo que el servicio hace para el negocio, por ejemplo `Registration`, `Session`, `Users`, `Roles`, `Catalogs` o `AddressManagement`.
- **Tipo de componente**: el papel técnico de una clase, por ejemplo comando, consulta, validador o DTO.

### User Story 1 - Contar con un módulo `Saga` propio (Priority: P1)

Como responsable de un servicio que usa transacciones distribuidas, quiero un proyecto `Saga` en `src/infrastructure`, separado de `Commons`, para que solo dependan de él los servicios que lo necesitan.

**Why this priority**: Es el destino de los componentes de HU2; sin él no hay nada que separar.

**Independent Test**: Comprobar que el proyecto aparece en la solución y en `src/infrastructure/Saga`, y que la solución completa se construye.

**Acceptance Scenarios**:

1. **Given** la solución `NetErp`, **When** se abre, **Then** contiene el proyecto `Saga`, ubicado en `src/infrastructure/Saga`.
2. **Given** un servicio que no usa transacciones distribuidas, como el Gateway, **When** se revisan sus dependencias, **Then** no depende de `Saga`, ni directa ni indirectamente.

---

### User Story 2 - Reunir en `Saga` los componentes de las transacciones distribuidas (Priority: P1)

Como responsable de un servicio que usa transacciones distribuidas, quiero que toda la mensajería, el outbox y los mecanismos generales de las sagas estén en `Saga`, para encontrarlos y mantenerlos en un solo lugar y poder dirigir una saga nueva sin copiar código de Company.

**Why this priority**: Es el objetivo de la spec.

**Independent Test**: Dar de alta una empresa a través del Gateway, con éxito y con un fallo que obligue a revertir, y obtener los mismos resultados que antes del cambio.

**Acceptance Scenarios**:

1. **Given** la mensajería, el outbox y las sagas están hoy en `Commons`, **When** termina el cambio, **Then** están en `Saga` y no queda en `Commons` ninguna copia.
2. **Given** los tres servicios en ejecución, **When** se da de alta una empresa con datos válidos, **Then** se crean la empresa, su dirección y su usuario administrador, con la misma respuesta que antes.
3. **Given** los tres servicios en ejecución, **When** un paso del alta falla, **Then** se revierte todo y la respuesta es la misma que antes.
4. **Given** cualquiera de las dos librerías de mensajería admitidas en cada servicio, **When** se repiten los escenarios 2 y 3, **Then** el resultado es el mismo.
5. **Given** un participante no responde durante el alta de una empresa, **When** vence el plazo, **Then** los mensajes se reenvían o el alta se revierte, con los mismos plazos y la misma respuesta que antes.
6. **Given** Company, **When** se revisa lo que conserva de la saga, **Then** solo contiene los pasos, los datos y los mensajes del alta de una empresa.

---

### User Story 3 - Organizar `Application` por tipo de componente (Priority: P2)

Como responsable de un servicio, quiero una regla en `CLAUDE.md` que organice el proyecto `Application` por tipo de componente, y que los proyectos actuales la cumplan, para encontrar cada clase igual en todas las specs.

**Why this priority**: Mejora el orden de todos los servicios, pero el módulo `Saga` aporta valor sin ella.

**Independent Test**: Revisar los nombres de los directorios de cada proyecto `Application` y comprobar que todos están en la lista de FR-006 a FR-009.

**Acceptance Scenarios**:

1. **(CA1)** **Given** los proyectos `Application` de Addresses, Identity y Company, **When** se revisan sus directorios y espacios de nombres, **Then** todos son de la lista de FR-006 a FR-009 y ninguno lleva el nombre de una funcionalidad.
2. **Given** `CLAUDE.md`, **When** se consulta cómo organizar un proyecto `Application`, **Then** la regla indica dónde va cada tipo de componente y que aplica a las specs actuales y futuras.
3. **Given** el cambio terminado, **When** se llama a cada endpoint de los tres servicios, **Then** responde igual que antes.

---

### Edge Cases

- Alta de empresa en curso al desplegar la versión nueva: debe terminar o revertirse como cualquier otra, sin perder el estado guardado ni los mensajes pendientes en el outbox.
- Un servicio actualizado y otro con la versión anterior: deben seguir entendiéndose, porque los nombres y el contenido de los mensajes no cambian.
- DTO que forman parte de un mensaje entre servicios (`AddressDataDTO` y `AddressStreetDataDTO`): se quedan en `Contracts` con su mensaje. Es la única excepción a FR-006.
- DTO que no se recibe ni se entrega en un endpoint, por ser de uso interno: va en `Dto.Requests` si lleva datos de entrada de una operación, y en `Dto.Responses` si lleva su resultado.
- Clase cuyo nombre termina en `Result` pero no en `DTO`, como `CreateAddressResult`: va en `Dto.Responses`.
- Clase que no es DTO, validador, comando ni consulta: va en el espacio de nombres de FR-009 que corresponda a su papel técnico; `Common` solo se usa si ningún otro le corresponde.
- Dos clases que hoy tienen el mismo nombre en funcionalidades distintas del mismo proyecto: se renombra una para que ambas quepan en el mismo espacio de nombres.

## Requirements *(mandatory)*

### Functional Requirements

**Módulo `Saga`**

- **FR-001**: MUST existir el proyecto `Saga` en `src/infrastructure/Saga`, registrado en la solución.
- **FR-002**: `Saga` MUST contener toda la mensajería que hoy está en `Commons`: envío y recepción de mensajes, contratos de uso general, outbox, estado de las sagas, registro de operaciones de los participantes, configuración y registro de las dos librerías.
- **FR-003**: Los mecanismos de Company que no dependen de su negocio MUST generalizarse y moverse a `Saga`, para que cualquier spec que dirija una saga los use: guardar y recuperar la saga, esperar su resultado, reintentar las vencidas y clasificar sus fallos. Los pasos, los datos y los plazos propios del alta de una empresa MUST quedarse en Company.
- **FR-004**: Solo MUST depender de `Saga` los servicios que dirigen una transacción distribuida o participan en ella. `Commons` MUST NOT depender de `Saga` ni de las librerías de mensajería.
- **FR-005**: En `Commons` MUST NOT quedar ningún componente trasladado, ni duplicado ni como acceso de compatibilidad.

**Organización de `Application`**

- **FR-006**: Los DTO MUST estar en `Dto.Requests` si llevan datos de entrada, o en `Dto.Responses` si llevan un resultado. Las clases cuyo nombre termina en `Result` MUST ir en `Dto.Responses`.
- **FR-007**: Los validadores MUST estar en `Validators`.
- **FR-008**: Los comandos y sus manejadores MUST estar en `Commands`; las consultas y sus manejadores, en `Queries`.
- **FR-009**: Las demás clases MUST estar en uno de estos espacios de nombres, según su papel técnico. La lista es cerrada y MUST figurar en la regla de `CLAUDE.md`:
  - `Contracts`: mensajes entre servicios y los DTO que forman parte de ellos.
  - `Resources`: textos traducibles.
  - `MessageHandlers`: manejadores de los mensajes recibidos de otros servicios.
  - `Saga`: pasos, datos y plazos de las sagas que dirige la spec.
  - `Security`: tokens, contraseñas y bloqueo de cuentas.
  - `Common`: utilidades y clases de apoyo que no corresponden a ninguno de los anteriores ni a FR-006, FR-007 o FR-008.
- **FR-010**: Los espacios de nombres y directorios de un proyecto `Application` MUST NOT llevar el nombre de una funcionalidad, tampoco como subdivisión de los anteriores (por ejemplo, `Commands.Registration`).
- **FR-011**: `CLAUDE.md` MUST incluir la regla de FR-006 a FR-010, aplicable a todas las specs actuales y futuras, y MUST actualizar lo que hoy dice de la mensajería, las sagas y el outbox en `Commons`, incluidos sus espacios de nombres. Las excepciones de análisis de código que hoy tiene `Commons` MUST aplicarse también a `Saga` si el código trasladado depende de ellas.
- **FR-012**: Los proyectos `Application` de Addresses, Identity y Company MUST reorganizarse en esta spec para cumplir la regla.

**Sin cambios de funcionamiento**

- **FR-013**: Las rutas, peticiones, respuestas, códigos de estado y textos de todos los endpoints MUST quedar iguales, igual que sus documentos publicados y las colecciones de Bruno.
- **FR-014**: Los nombres y el contenido de los mensajes, las colas, las tablas y la configuración de cada servicio MUST quedar iguales.
- **FR-015**: Las pruebas automáticas de los tres servicios y del Gateway MUST seguir pasando. Solo MUST cambiar en ellas lo necesario para encontrar las clases en su nueva ubicación, no lo que comprueban.

### Secrets

Las sagas no necesitan secrets nuevos ni cambian los existentes.

A petición del responsable (2026-12-27), esta rama incluye también la regla de CORS de `CLAUDE.md`, con un secret nuevo en el proyecto `Gateway`:

- `ALLOWED_ORIGINS`: URLs de los sitios que pueden llamar a los endpoints desde un navegador, separadas por `;`. Por defecto, `http://localhost:4000/`.

Es la única excepción a FR-013: las respuestas a esos sitios agregan los encabezados de CORS. Lo demás queda igual.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: El 100 % de los endpoints de los tres servicios responde igual que antes del cambio a las mismas peticiones, llamándolos a través del Gateway.
- **SC-002**: El alta de una empresa termina bien, y se revierte por completo cuando falla un paso, en el 100 % de los casos probados y con las cuatro combinaciones de librerías de mensajería validadas en la spec 003.

### Comprobaciones de organización

No son criterios de éxito, porque no se ven llamando a un endpoint (principio IV de la constitución). Comprueban requisitos y aceptación de esta spec, y también deben cumplirse para darla por terminada:

- **CO-001** (FR-012, CA1): los tres proyectos `Application` tienen 0 directorios fuera de la lista de FR-006 a FR-009 y, por tanto, ninguno con nombre de funcionalidad. Se comprueba mirando la lista de directorios, sin leer código.
- **CO-002** (FR-011): una persona encuentra en `CLAUDE.md` dónde va cualquier clase nueva de `Application` sin consultar otra fuente.
- **CO-003** (FR-004): el Gateway no incluye ningún componente de sagas ni de mensajería.
- **CO-004** (FR-015): el 100 % de las pruebas automáticas que pasaban antes del cambio sigue pasando después.

## Assumptions

- `src/infrastructura`, en la descripción original, se refiere al directorio existente `src/infrastructure`.
- HU3 pide la regla y CA1 exige que ningún proyecto `Application` la incumpla; por eso la reorganización de los tres proyectos actuales forma parte de esta spec, y no solo la regla.
- `Saga` es un proyecto compartido, como `Commons`: no es un servicio, así que no tiene endpoints, contenedor, rutas en el Gateway, colección de Bruno ni proyectos `Domain`, `Application`, `Infrastructure` y `Api`.
- `Saga` no tiene pruebas propias, igual que `Commons`: se comprueba con las pruebas de los servicios que lo usan.
- Generalizar los mecanismos de Company no agrega opciones ni comportamientos nuevos: solo dejan de depender del alta de una empresa. Hoy Company es la única spec que los usa.
- Las tablas de mensajería y sagas ya existen y no cambian; no hay que ejecutar ningún script.

**Fuera de alcance**

- Cambiar el comportamiento de las sagas, los tiempos de espera o los reintentos.
- Reorganizar los proyectos `Domain`, `Infrastructure`, `Api` y `Test`, más allá de adaptar sus referencias.
- Agregar transacciones distribuidas nuevas o cambiar de librería de mensajería.
