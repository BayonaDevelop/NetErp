# Contrato del Gateway: cambios de Identity

**Plan**: [plan.md](../plan.md) | **API**: [identity-api.openapi.yaml](identity-api.openapi.yaml) | **Contrato base**: [001 gateway.md](../../001-addresses/contracts/gateway.md)

Identity se agrega al Gateway siguiendo los pasos de "Cómo agrega su servicio una spec nueva" del contrato base. Las garantías del contrato base no cambian.

## Rutas nuevas

| Método y ruta | Resultado |
| :--- | :--- |
| `POST /api/v1/identity/users` | Se reenvía a `identity-api` sin cambiar la ruta, el cuerpo ni los encabezados |
| `GET /api/v1/identity/users` | Se reenvía a `identity-api` sin cambiar la ruta, el cuerpo ni los encabezados |
| `GET /api/v1/identity/users/{id}` | Se reenvía a `identity-api` sin cambiar la ruta, el cuerpo ni los encabezados |
| `POST /api/v1/identity/login` | Se reenvía a `identity-api` sin cambiar la ruta, el cuerpo ni los encabezados |
| `POST /api/v1/identity/refresh-token` | Se reenvía a `identity-api` sin cambiar la ruta, el cuerpo ni los encabezados |
| `POST /api/v1/identity/logout` | Se reenvía a `identity-api` sin cambiar la ruta, el cuerpo ni los encabezados |
| `GET /api/v1/identity/roles` | Se reenvía a `identity-api` sin cambiar la ruta, el cuerpo ni los encabezados |
| `GET /api/v1/identity/health` | Se reenvía a `identity-api` sin cambiar la ruta, el cuerpo ni los encabezados |
| `GET /openapi/identity/v1.json` | Documento OpenAPI de Identity |

`/swagger` y `/scalar` muestran también el documento `Identity v1`.

## Garantías adicionales

- El encabezado `Authorization` llega al servicio sin cambios.
- En las rutas de Identity, el Gateway reemplaza `X-Forwarded-For` con la IP de la conexión de quien llama (transform `{ "X-Forwarded": "Set" }`); un encabezado enviado por quien llama se descarta. `identity-api` usa ese valor para registrar y contar los intentos de inicio de sesión ([R9](../research.md#r9-dirección-ip-de-origen)).
- El Gateway no valida tokens: cada servicio protege sus propios endpoints.

## Contenedores

| Contenedor | Puerto interno | Puerto publicado | Depende de |
| :--- | :--- | :--- | :--- |
| `identity-api` | 8080 (HTTP) | — | `otel-collector` |
| `gateway` | 8443 (HTTPS) | 8443 | `addresses-api`, `identity-api`, `otel-collector` |

`identity-api` recibe:

| Variable | Origen |
| :--- | :--- |
| `ConnectionStrings__Identity` | `.env` → `IDENTITY_CONNECTION_STRING`, desde el secret `ConnectionStrings:Identity` con `host.docker.internal` |
| `TokenSigningKey` | `.env` → `IDENTITY_TOKEN_SIGNING_KEY`, desde el secret `TokenSigningKey` |
| `TokenTimeOut` | `.env` → `TOKEN_TIME_OUT`, opcional; 10 si no existe |
| `Observability__OtlpEndpoint` | `http://otel-collector:4317` |
