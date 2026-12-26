# Contrato del Gateway: cambios de Company

**Plan**: [plan.md](../plan.md) | **API**: [company-api.openapi.yaml](company-api.openapi.yaml) | **Contrato base**: [001 gateway.md](../../001-addresses/contracts/gateway.md)

Company se agrega siguiendo los pasos del contrato base, cuyas garantías no cambian.

## Rutas nuevas

| Método y ruta | Resultado |
| :--- | :--- |
| `POST /api/v1/company` | Se reenvía a `company-api` sin cambiar la ruta, el cuerpo ni los encabezados |
| `GET /api/v1/company/health` | Se reenvía a `company-api` sin cambiar la ruta, el cuerpo ni los encabezados |
| `GET /openapi/company/v1.json` | Documento OpenAPI de Company |

`/swagger` y `/scalar` muestran también el documento `Company v1`.

Las operaciones internas de Addresses e Identity (FR-022 y FR-023) son mensajes, no endpoints: no tienen ruta en el Gateway ni en los servicios.

## Contenedores

| Contenedor | Puerto interno | Puerto publicado | Depende de |
| :--- | :--- | :--- | :--- |
| `azure-service-bus` | 5672 y 5300 | 5672 y 5300, solo en `127.0.0.1` | — (usa el SQL Server del equipo) |
| `company-api` | 8080 (HTTP) | — | `otel-collector`, `azure-service-bus` |
| `addresses-api`, `identity-api` | 8080 (HTTP) | — | se agrega `azure-service-bus` |
| `gateway` | 8443 (HTTPS) | 8443 | se agrega `company-api` |

`azure-service-bus` y `company-api` llevan `extra_hosts` con `host.docker.internal:host-gateway`, como las demás Api, para llegar al SQL Server del equipo.

| Variable | Servicios | Origen en `.env` |
| :--- | :--- | :--- |
| `ConnectionStrings__Company` | company | `COMPANY_CONNECTION_STRING` |
| `Messaging__Provider` | los tres | `COMPANY_`, `ADDRESSES_` e `IDENTITY_MESSAGING_PROVIDER`: cada uno del secret de su servicio |
| `AzureServiceBus__ConnectionString` | los tres | `AZURE_SERVICE_BUS_CONNECTION_STRING`, de `neterp-company`, con `localhost` cambiado por `azure-service-bus` |
| `AzureServiceBus__AdministrationConnectionString` | los tres | `AZURE_SERVICE_BUS_ADMINISTRATION_CONNECTION_STRING`, igual |
| `SQL_SERVER` | `azure-service-bus` | `AZURE_SERVICE_BUS_SQL_SERVER`: el servidor de `ConnectionStrings:Company`, con `localhost` o `127.0.0.1` cambiado por `host.docker.internal` |
| `ACCEPT_EULA` | `azure-service-bus` | Valor fijo `Y`, no va en `.env` |
| `MSSQL_SA_PASSWORD` | `azure-service-bus` | `AZURE_SERVICE_BUS_SQL_PASSWORD`, del secret `AzureServiceBus:EmulatorSqlPassword` |
