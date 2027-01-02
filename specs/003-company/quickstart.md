# Quickstart: validar Company

**Contratos**: [API](contracts/company-api.openapi.yaml), [mensajes](contracts/messages.md), [Gateway](contracts/gateway.md)

Los comandos son de PowerShell y se ejecutan desde la raíz del repositorio.

## 1. Requisitos

- Addresses e Identity funcionando según sus quickstart ([001](../001-addresses/quickstart.md), [002](../002-identity/quickstart.md)).
- Docker Desktop. Al levantar el emulador de Azure Service Bus se acepta su licencia.
- El SQL Server de `localhost`, el mismo de Addresses e Identity, con la base `erp`, TCP habilitado, autenticación de SQL Server y la cuenta `sa` activa: el emulador se conecta con ella.
- Una base de pruebas terminada en `-test`, con intercalación `SQL_Latin1_General_CP1_CI_AS`.

## 2. Preparar la base

Con aprobación del responsable, ejecuta con SSMS o `sqlcmd` en la base `erp`:

1. [tax-regimes.sql](sql/tax-regimes.sql): debe terminar mostrando 19.
2. [messaging.sql](sql/messaging.sql). Basta una vez: los tres servicios usan `erp`.

Comprueba el rol; debe devolver una fila:

```sql
SELECT [Id], [Name], [NormalizedName] FROM [sec].[Roles] WHERE [Name] = N'ADMIN' OR [NormalizedName] = N'ADMIN';
```

## 3. Secrets

```powershell
$bus = 'Endpoint=sb://localhost;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true;'
$busAdmin = 'Endpoint=sb://localhost:5300;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true;'
foreach ($id in 'neterp-company', 'neterp-addresses', 'neterp-identity') {
  dotnet user-secrets set --id $id 'Messaging:Provider' 'Wolverine'
  dotnet user-secrets set --id $id 'AzureServiceBus:ConnectionString' $bus
  dotnet user-secrets set --id $id 'AzureServiceBus:AdministrationConnectionString' $busAdmin
}
dotnet user-secrets set --id neterp-company 'ConnectionStrings:Company' '<cadena de localhost con la base erp, como en Addresses e Identity>'
dotnet user-secrets set --id neterp-company 'ConnectionStrings:CompanyTest' '<cadena de la base de pruebas>'
dotnet user-secrets set --id neterp-company 'AzureServiceBus:EmulatorSqlPassword' '<contraseña de sa en el SQL Server de localhost>'
dotnet user-secrets set --id neterp-gateway 'GrafanaPassword' '<contraseña para el usuario admin de Grafana>'
dotnet user-secrets set --id neterp-gateway 'TelemetryRetentionDays' '30'
dotnet user-secrets set --id neterp-gateway 'ALLOWED_ORIGINS' 'http://localhost:4000/'
```

Rellena todos los valores antes de seguir: `New-EnvFile.ps1` se detiene si falta alguno.

`SAS_KEY_VALUE` es literal: es la clave fija del emulador. En Azure se usa la cadena real y la de administración se deja vacía.

## 4. Pruebas automáticas

```powershell
.\New-EnvFile.ps1
docker compose up -d azure-service-bus
dotnet test NetErp.slnx
```

Sin el emulador: `dotnet test NetErp.slnx --filter TestCategory!=Broker`.

## 5. Levantar todo

```powershell
docker compose up -d --build
```

`https://localhost:8443/api/v1/company/health` debe responder 200. Las llamadas siguientes se hacen desde `https://localhost:8443/scalar`, documento `Company v1`.

Los logs, las trazas y las métricas de los servicios se consultan en Grafana, `http://localhost:3000`, con el usuario `admin` y la contraseña del secret `GrafanaPassword`.

Se conservan los días que indica el secret `TelemetryRetentionDays`. Para cambiarlos:

```powershell
dotnet user-secrets set --id neterp-gateway 'TelemetryRetentionDays' '<días>'
.\New-EnvFile.ps1
docker compose up -d
```

## 6. Escenarios

| # | Acción | Resultado esperado | Criterio |
| :--- | :--- | :--- | :--- |
| 1 | Alta válida, con el ejemplo de la documentación y una localidad existente | 201 con `id`, `address_id` y `user_id` | CA1, CA2, CA3 |
| 2 | `GET /api/v1/addresses/{address_id}` | La dirección enviada | CA1 |
| 3 | Iniciar sesión en Identity con el correo y la contraseña | Tokens; el `company_id` del token de acceso es `id` | CA3, SC-002 |
| 4 | Con el token, consultar los usuarios de la empresa | Un solo usuario, activo y `ADMIN` | SC-005 |
| 5 | Repetir el alta sin cambios | 400 con errores en `rfc` y en `user.email` | HU1, HU2, SC-004 |
| 6 | RFC nuevo, régimen `612` con un RFC de 12 caracteres, CURP y contraseña `abc` | 400 con errores en `tax_regime`, `curp` y `user.password`, juntos | FR-003, FR-004, FR-008 |
| 7 | RFC y correo nuevos con `locality_id` inexistente | 400 con error en `address.street.locality_id` | HU3 |
| 8 | Repetir 7 con la localidad corregida | 201 | SC-003 |
| 9 | `docker compose stop addresses-api` y alta con datos nuevos | 503 en menos de 20 segundos | CA4, FR-019 |
| 10 | `docker compose start addresses-api`, esperar un minuto y repetir el alta de 9 | 201 | SC-003 |
| 11 | Alta con `Accept-Language: en-US` y contraseña `abc` | Mensajes en inglés | FR-017 |
| 12 | 20 altas válidas distintas | 19 o más en menos de 3 segundos | SC-006 |
| 13 | Alta válida que agrega `role_id`, `company_id` e `is_active: false` dentro de `user`; después, repetir 3 y 4 con esa empresa | 201; el usuario queda activo, en la empresa nueva y como `ADMIN` | SC-005 |
| 14 | `DELETE https://localhost:8443/api/v1/addresses/{address_id}` y `DELETE https://localhost:8443/api/v1/identity/users/{user_id}`; revisar los tres documentos en `/scalar` | 404 o 405, y ninguna operación interna documentada | SC-008 |
| 15 | Dos altas a la vez con el mismo correo y RFC distintos; después, repetir la rechazada con otro correo | Una responde 201 y la otra 400 en `user.email`; la repetición, 201 | CA4, SC-003 |

Los mensajes de los escenarios 5 a 7, sin `Accept-Language`, deben estar en español (SC-007).

En el escenario 15, la segunda alta puede rechazarse en la validación o al crear el usuario, según la coincidencia; el resultado visible es el mismo. La reversión de una empresa ya guardada, en ese punto exacto, la comprueban las pruebas automáticas, igual que el borrado de la dirección.

**Datos de prueba**: con la base `erp`, estas altas son reales y no hay un endpoint para borrarlas. Requieren aprobación del responsable; usa una razón social que empiece con `PRUEBA` y anota los identificadores recibidos, para que decida si los conserva o los borra.

## 7. Cambiar de librería

Repite los escenarios 1, 5, 9 y 10 con cada combinación:

| Company | Addresses | Identity |
| :--- | :--- | :--- |
| `Wolverine` | `Wolverine` | `Wolverine` |
| `MassTransit` | `MassTransit` | `MassTransit` |
| `Wolverine` | `MassTransit` | `MassTransit` |
| `MassTransit` | `Wolverine` | `Wolverine` |

```powershell
dotnet user-secrets set --id neterp-addresses 'Messaging:Provider' 'MassTransit'
.\New-EnvFile.ps1
docker compose up -d
```

Los resultados deben ser iguales en todas.
