# Contrato del Gateway

**Plan**: [plan.md](../plan.md) | **API**: [addresses-api.openapi.yaml](addresses-api.openapi.yaml)

El Gateway es el único punto de entrada de NetErp: `https://localhost:8443`.

## Rutas públicas

| Método y ruta | Resultado |
| :--- | :--- |
| `GET /api/v1/addresses/countries` | Se reenvía a `addresses-api` sin cambiar la ruta, el cuerpo ni los encabezados |
| `GET /api/v1/addresses/states` | Se reenvía a `addresses-api` sin cambiar la ruta, el cuerpo ni los encabezados |
| `GET /api/v1/addresses/municipalities` | Se reenvía a `addresses-api` sin cambiar la ruta, el cuerpo ni los encabezados |
| `GET /api/v1/addresses/localities` | Se reenvía a `addresses-api` sin cambiar la ruta, el cuerpo ni los encabezados |
| `GET /api/v1/addresses/settlement-types` | Se reenvía a `addresses-api` sin cambiar la ruta, el cuerpo ni los encabezados |
| `GET /api/v1/addresses/settlements` | Se reenvía a `addresses-api` sin cambiar la ruta, el cuerpo ni los encabezados |
| `GET /api/v1/addresses/streets` | Se reenvía a `addresses-api` sin cambiar la ruta, el cuerpo ni los encabezados |
| `POST /api/v1/addresses` | Se reenvía a `addresses-api` sin cambiar la ruta, el cuerpo ni los encabezados |
| `GET /api/v1/addresses/{id}` | Se reenvía a `addresses-api` sin cambiar la ruta, el cuerpo ni los encabezados |
| `GET /api/v1/addresses/health` | Se reenvía a `addresses-api` sin cambiar la ruta, el cuerpo ni los encabezados |
| `GET /openapi/addresses/v1.json` | Documento OpenAPI de Addresses |
| `GET /swagger` | Swagger UI con los documentos de todas las specs |
| `GET /scalar` | Scalar con los documentos de todas las specs |

La versión va en el segmento `/v` de la ruta. Una versión nueva de un servicio agrega sus propias rutas, por ejemplo `GET /api/v2/addresses/countries`.

Cada endpoint se registra con su propia ruta y su método HTTP; no hay rutas comodín. Una ruta sin registrar responde 404 y un método sin registrar en una ruta existente, 405; ninguno llega al servicio.

## Garantías

- Solo acepta HTTPS; no hay puerto HTTP.
- `Accept-Language` y `X-Pagination` llegan al servicio, y `X-Pagination` y `Location` llegan a quien llama.
- Ningún `Api` publica puertos fuera de la red de Docker. Cada uno escucha por HTTP en el 8080, solo para el Gateway.

## Contenedores

| Contenedor | Puerto interno | Puerto publicado | Depende de |
| :--- | :--- | :--- | :--- |
| `otel-collector` | 4317 | — | — |
| `addresses-api` | 8080 (HTTP) | — | `otel-collector` |
| `gateway` | 8443 (HTTPS) | 8443 | `addresses-api`, `otel-collector` |

`addresses-api` y `gateway` envían su telemetría a `http://otel-collector:4317` mediante la variable `Observability__OtlpEndpoint`.

`gateway` recibe el certificado con el directorio `src/infrastructure/config/certs` montado en `/https`, en solo lectura, y las variables `Kestrel__Certificates__Default__Path=/https/certificado.pfx` y `Kestrel__Certificates__Default__Password`, cuyo valor sale del secret `KerstelPassword`.

## Cómo agrega su servicio una spec nueva

1. En la configuración de YARP, un clúster, una ruta por endpoint (`Path` y `Methods`), incluido `GET /api/v1/<spec>/health`, y la ruta `GET /openapi/<spec>/v1.json`. Las rutas se agregan también a la lista de `RouteRegistrationTests`.
2. Su documento en la lista de Swagger UI y Scalar.
3. Su contenedor en Docker Compose, sin publicar puertos y con `Observability__OtlpEndpoint`.
