# Constitución de NetErp

NetErp es un conjunto de microservicios backend para administrar un negocio de ventas y
facturación.

## Core Principles

### I. Simplicidad ante todo

Ante dos soluciones, se elige siempre la más simple. Esta es una versión 1: no se agrega
complejidad "por si acaso" (capas, abstracciones, servicios o patrones que hoy no se necesitan).
Toda complejidad extra DEBE justificarse por escrito en el plan.

### II. Idioma y mercado

- El producto es multilenguaje. El idioma por defecto es español de México (`es-MX`).
- El producto maneja múltiples monedas. La moneda por defecto es el peso mexicano (`MXN`).
- Todo texto visible al usuario (mensajes, errores) DEBE poder traducirse; ninguno va fijo en el
  código.

### III. Cero alcance fantasma

NO se implementa ninguna funcionalidad que no esté escrita en la spec. Si surge una idea nueva,
se propone (para una spec futura), no se construye.

### IV. Verificable por una persona no técnica

Cada criterio de éxito DEBE poder comprobarse haciendo llamadas a los endpoints y viendo la
respuesta, sin leer código. Si un criterio no se puede comprobar así, se reescribe.

### V. Datos del usuario con respeto

- Se pide solo la información imprescindible para cada funcionalidad.
- NUNCA se escriben claves, contraseñas, tokens ni secretos en el código ni en el repositorio.

### VI. Conexiones mediante secrets

Los datos de conexión (bases de datos, servicios externos, credenciales) se manejan siempre como
secrets. Cada spec DEBE declarar los secrets que necesita su funcionalidad.

## Restricciones del producto

- Cada microservicio expone su funcionalidad mediante endpoints.
- Idioma `es-MX` y moneda `MXN` son los valores por defecto cuando no se indique otro.

## Flujo de trabajo

1. Spec → plan → tareas → analyze → implementación.
2. Antes de implementar, se revisa que el plan cumpla esta constitución.
3. Una funcionalidad está terminada solo cuando sus criterios de éxito se comprobaron llamando a
   los endpoints.

## Governance

- Esta constitución está por encima de cualquier otra práctica del proyecto.
- Cambiarla requiere una propuesta escrita, aprobación del responsable del proyecto y un nuevo
  número de versión.
- Versionado: MAJOR si se quita o redefine un principio; MINOR si se agrega uno o se amplía;
  PATCH si solo se aclara la redacción.
- Cada plan y cada revisión DEBEN verificar el cumplimiento de estos principios.

**Version**: 1.0.0 | **Ratified**: 2026-12-10 | **Last Amended**: 2026-12-10
