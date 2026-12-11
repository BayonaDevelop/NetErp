# Quickstart: validar Addresses

**Plan**: [plan.md](plan.md) | **Contratos**: [API](contracts/addresses-api.openapi.yaml), [Gateway](contracts/gateway.md)

Los comandos son de PowerShell y se ejecutan desde la raíz del repositorio.

## Requisitos

- SDK de .NET 11 y Docker con contenedores Linux, en ejecución.
- SQL Server local con TCP en el puerto 1433 y la base `erp`.
- Un usuario SQL con permiso de lectura en el esquema `addresses` y de inserción en `Settlement`, `Street` y `Addresses`.

## 1. Guardar los secrets

Sustituye `<usuario>`, `<contraseña>` y `<contraseña-certificado>`. No se guardan en el repositorio. `Addresses.Application` y `Addresses.Api` comparten los mismos secrets.

```powershell
$application = "src/Addresses/Addresses.Application"
$gateway = "src/infrastructure/Gateway"

dotnet user-secrets set "ConnectionStrings:Addresses" "Data Source=127.0.0.1;Initial Catalog=erp;Persist Security Info=True;User ID=<usuario>;Password=<contraseña>;Pooling=True;MultipleActiveResultSets=True;Encrypt=False;TrustServerCertificate=True;" --project $application
dotnet user-secrets set "ConnectionStrings:AddressesContainer" "Data Source=host.docker.internal;Initial Catalog=erp;Persist Security Info=True;User ID=<usuario>;Password=<contraseña>;Pooling=True;MultipleActiveResultSets=True;Encrypt=False;TrustServerCertificate=True;" --project $application
dotnet user-secrets set "Kestrel:Certificates:Default:Password" "<contraseña-certificado>" --project $gateway
```

## 2. Exportar el certificado del Gateway

```powershell
dotnet dev-certs https --trust
dotnet dev-certs https -ep config/gateway/https/gateway.pfx -p "<contraseña-certificado>"
```

## 3. Ejecutar las pruebas

```powershell
dotnet test src/Addresses/Addresses.Test
dotnet test src/infrastructure/Gateway.Test
```

**Resultado esperado**: todas pasan. Usan un SQL Server desechable en Docker; no tocan la base `erp`.

## 4. Levantar los contenedores

```powershell
./New-EnvFile.ps1
docker compose up -d --build
```

**Resultado esperado**: `docker compose ps` muestra `otel-collector`, `addresses-api` y `gateway` en ejecución, y solo `gateway` con un puerto publicado.

## 5. Validar desde la documentación

Abre `https://localhost:8443/swagger` o `https://localhost:8443/scalar`.

| Comprobación | Llamada | Resultado esperado |
| :--- | :--- | :--- |
| CA01 | `GET /api/v1/addresses/countries` | 200, hasta 10 países y `X-Pagination` con `total_count` |
| CA02 y acentos | `GET /api/v1/addresses/countries?name=mex` | Incluye "México" |
| Tamaño de página | Encabezado `X-Pagination: {"page": 1, "page_size": 25}` | 25 países |
| Página fuera de rango | `{"page": 9999}` | 200, lista vacía y el total real |
| Página inválida | `{"page": 0}`, `{"page": "x"}` o `{"page_size": 101}` | 400 |
| CA03 a CA14 | Recorrer estados, municipios, localidades, colonias y calles, con y sin `name` | 200, solo resultados del padre enviado |
| Padre ausente o no numérico | `GET /api/v1/addresses/states` y `?country_id=abc` | 400 con el error en `country_id` |
| CA09 y CA10 | `GET /api/v1/addresses/settlement-types`, con y sin `name=Frac` | 200, sin paginar |
| Idioma | Una petición inválida con `Accept-Language: en-US` y otra sin él | Mensajes en inglés y en español de México |

### Alta y consulta (escriben en la base `erp`)

Estas llamadas agregan registros reales y el API no permite borrarlos. Usa nombres reconocibles, como "Prueba 001".

| Comprobación | Llamada | Resultado esperado |
| :--- | :--- | :--- |
| CA15 | `POST /api/v1/addresses` con una calle y colonia existentes | 201 con `id`; no se crea otra calle |
| Colonia y calle nuevas | `POST /api/v1/addresses` con nombres nuevos | 201; ambas aparecen en las consultas |
| Dirección idéntica | Repetir el mismo `POST` | 200 con el mismo `id` |
| Calle B sin calle A | `POST /api/v1/addresses` con `street` y `street_b` | 201 |
| Alta inválida | Sin `street.name`, con `zip_code` de 16 caracteres y `locality_id` inexistente | 400 con los tres errores; no se guarda nada |
| CA16 | `GET /api/v1/addresses/{id}` con el `id` recibido | 200 con los datos enviados y los identificadores de la jerarquía |
| No encontrada | `GET /api/v1/addresses/999999999` | 404 |
| Petición mal formada | `POST /api/v1/addresses` con un JSON incompleto, y `GET /api/v1/addresses/abc` | 400 con mensaje en español; no se guarda nada |

La jerarquía incompleta (500) solo se comprueba en las pruebas automáticas, con datos de prueba.

## 6. Validar el acceso y las fallas

| Comprobación | Cómo | Resultado esperado |
| :--- | :--- | :--- |
| SC-008 | Abrir `http://localhost:8080/api/v1/addresses/countries` | No hay conexión |
| Solo HTTPS | Abrir `http://localhost:8443/api/v1/addresses/countries` | Falla |
| FR-025 | Detener el servicio de SQL Server y consultar países | 503 en unos 15 segundos |
| FR-028 | `docker compose logs otel-collector` después de varias llamadas | Trazas del Api y del Gateway, sin datos de direcciones |
| FR-026 | Arrancar el Api sin `ConnectionStrings:Addresses` o con el valor vacío | No arranca y muestra el error de configuración |

## 7. Medir el tiempo de respuesta (SC-006)

```powershell
$t = 1..20 | ForEach-Object {
  (Measure-Command { Invoke-WebRequest "https://localhost:8443/api/v1/addresses/countries" -UseBasicParsing }).TotalMilliseconds
}
($t | Sort-Object)[18]
```

**Resultado esperado**: menos de 1000 ms. Se repite con cada endpoint; las altas se miden solo si se aceptan 20 registros de prueba en la base.

### Resultados del 2026-12-10

20 peticiones por endpoint a través del Gateway, con los contenedores y la base `erp` en el mismo equipo. El valor es el 19.º de los 20 tiempos ordenados.

| Endpoint | Tiempo (ms) |
| :--- | ---: |
| `/countries` | 6 |
| `/states` | 5 |
| `/municipalities` | 5 |
| `/localities` | 5 |
| `/settlements` | 13 |
| `/streets` | 6 |
| `/settlement-types` | 6 |
| `GET /{id}` | 4 |
| `POST` (alta) | Pendiente de aprobación |

La primera petición después de arrancar tardó unos 1300 ms y no está incluida.

## 8. Detener

```powershell
docker compose down
```
