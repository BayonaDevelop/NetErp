# Quickstart: validar Identity

**Plan**: [plan.md](plan.md) | **Contratos**: [API](contracts/identity-api.openapi.yaml), [Gateway](contracts/gateway.md) | **Datos**: [data-model.md](data-model.md)

Los comandos son de PowerShell y se ejecutan desde la raíz del repositorio. Se asume que ya se siguió el [quickstart de Addresses](../001-addresses/quickstart.md) (certificado del Gateway y base `erp-test`).

## Requisitos

- Los de Addresses: SDK de .NET 11, Docker y SQL Server con la base `erp`.
- El esquema `sec` en `erp`, con los [ajustes a la base real](data-model.md#ajustes-a-la-base-real) aplicados.
- Al menos dos roles en `[sec].[Roles]`, por ejemplo:

  ```sql
  INSERT INTO [sec].[Roles] ([Name], [NormalizedName]) VALUES (N'Administrador', N'ADMINISTRADOR'), (N'Vendedor', N'VENDEDOR');
  ```

- Un usuario SQL con lectura en el esquema `sec`, inserción en `Users`, `UserRoles`, `LoginAttempts` y `RefreshTokens`, y actualización en `Users` y `RefreshTokens`.

## 1. Guardar los secrets

Sustituye `<usuario>` y `<contraseña>`. `Identity.Application` e `Identity.Api` comparten los mismos secrets.

```powershell
$application = "src/services/Identity/Identity.Application"

dotnet user-secrets set "ConnectionStrings:Identity" "Data Source=127.0.0.1;Initial Catalog=erp;Persist Security Info=True;User ID=<usuario>;Password=<contraseña>;Pooling=True;MultipleActiveResultSets=True;Encrypt=False;TrustServerCertificate=True;" --project $application
dotnet user-secrets set "ConnectionStrings:IdentityTest" "Data Source=127.0.0.1;Initial Catalog=erp-test;Persist Security Info=True;User ID=<usuario>;Password=<contraseña>;Pooling=True;MultipleActiveResultSets=True;Encrypt=False;TrustServerCertificate=True;" --project $application

$bytes = New-Object byte[] 32
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
dotnet user-secrets set "TokenSigningKey" ([Convert]::ToBase64String($bytes)) --project $application | Out-Null
```

Si se genera otra `TokenSigningKey`, los tokens emitidos antes dejan de valer.

## 2. Ejecutar las pruebas

Cierra antes las conexiones a la base de `IdentityTest`.

```powershell
dotnet test src/services/Identity/Identity.Test
dotnet test src/infrastructure/Gateway.Test
```

**Resultado esperado**: todas pasan. Crean el esquema `sec` en `erp-test` al empezar y lo borran al terminar; no tocan `erp`.

## 3. Levantar los contenedores

```powershell
./New-EnvFile.ps1
docker compose up -d --build
```

**Resultado esperado**: `docker compose ps` muestra `otel-collector`, `addresses-api`, `identity-api` y `gateway` en ejecución, y solo `gateway` con un puerto publicado.

## 4. Validar desde la documentación

Abre `https://localhost:8443/scalar` (o `/swagger`) y elige el documento **Identity v1**. Usa una empresa inventada, por ejemplo `1` (E), y otra para F, por ejemplo `2`. Para los endpoints protegidos, pega el `access_token` en la autenticación `Bearer` de la documentación.

| Criterio | Llamada | Resultado esperado |
| :--- | :--- | :--- |
| Salud | `GET /api/v1/identity/health` | 200, `self` y `database` en `Healthy` |
| CA01 | `POST /users` con correo, contraseña válida, E y un `role_id` de HU7, sin `is_active` | 201 con `id` (UUID); HU6 muestra `is_active: true` |
| CA02 | Repetir CA01 con el correo en mayúsculas | 400, correo repetido |
| CA03 | Repetir CA01 con la empresa F | 400, correo repetido |
| HU1 | `POST /users` con `company_id` 0, sin contraseña y `role_id` 9999 | 400 con un error por campo |
| HU1 | `POST /users` con `company_id` "abc" | 400 de petición mal formada; no se guarda nada |
| CA04 | `POST /login` con el correo y la contraseña de CA01, sin empresa | 200; `user_id` es el `id` que devolvió CA01; el `company_id` del token, decodificado, es E; `expires_in` 600; el `exp` del token, decodificado, es `iat` + 600 |
| CA05 | 3 `POST /login` con contraseña errónea y un 4.º con la correcta, todos desde el mismo equipo | 401, 401, 401 y 429 |
| HU2 | Con la cuenta bloqueada, iniciar sesión con la contraseña correcta desde otro equipo (otra IP) | 200. Con Docker Desktop, el Gateway puede ver la misma IP interna para todos los equipos; en ese caso responde 429 y esta fila no se puede verificar en local (ver [R9](research.md#r9-dirección-ip-de-origen)) |
| HU2 | Con la cuenta bloqueada, enviar al Gateway la contraseña correcta con el encabezado `X-Forwarded-For: 1.2.3.4` | 429: el Gateway descarta el encabezado enviado y cuenta la IP real de la conexión |
| SC-006 | Revisar las respuestas de HU1, HU5, HU6 y HU7 de esta tabla | Ninguna contiene `password`, un hash ni tokens; solo `login` y `refresh-token` devuelven tokens |
| HU2 | Esperar 10 minutos desde el 3.er fallo y volver a iniciar sesión | 200 |
| HU2 | `POST /login` con un correo inexistente y con contraseña errónea | El mismo 401, con el mismo mensaje |
| CA06 | `POST /refresh-token` con el `refresh_token` de CA04 | 200 con tokens nuevos |
| CA07 | Repetir CA06 con el mismo `refresh_token`; después, renovar con el más reciente | 401 y 401 |
| CA08 | Iniciar sesión dos veces (A y B); `POST /logout` con el token de A; renovar con el `refresh_token` de B | 204 y 401 |
| CA13 | Llamar a `GET /roles` con el `access_token` de B, emitido antes del cierre | 401 |
| CA09 | Crear 12 usuarios en E; `GET /users?company_id=E` | 10 usuarios por correo; `X-Pagination` con `total_count` 12 (o el total real) y `total_pages` 2 |
| HU5 | `GET /users?company_id=F` con un usuario de E | 200 con los usuarios de F |
| CA10 | `GET /users?company_id=E` sin token | 401 sin datos |
| CA11 | `GET /users/{id}` del usuario de CA01 | 200 con `id`, `email` e `is_active` |
| HU6 | `GET /users/0193f0a2-7c4e-7b1a-9d35-2f6e8a1c4b70` (UUID que no existe) | 404 |
| CA12 | `GET /roles` | 200, roles por nombre |
| SC-008 | Repetir CA05 sin `Accept-Language` y con `en-US` | Mensajes en español y en inglés |

## 5. Comprobar `TokenTimeOut`

```powershell
"TOKEN_TIME_OUT='1'" | Add-Content .env
docker compose up -d identity-api
```

**Resultado esperado**: un inicio de sesión nuevo devuelve `expires_in` 60, y el token responde 401 en `GET /roles` pasado un minuto. Quita la línea de `.env` y repite el segundo comando para volver a 10 minutos.

## 6. Comprobar que no hay datos sensibles

Revisa la salida del Collector durante los pasos anteriores:

```powershell
docker compose logs otel-collector | Select-String -Pattern 'Secreta123|refresh_token|access_token|@empresa.mx'
```

**Resultado esperado**: sin coincidencias (FR-026; también lo comprueban las pruebas automáticas).

## 7. Rendimiento

Con el mismo método de Addresses, 20 llamadas a `login`, `refresh-token`, `users` y `roles`. **Resultado esperado**: el 95 % responde en menos de 1 segundo (SC-007). Para `login`, usa una cuenta distinta en cada lote de 3 errores, o solo contraseñas correctas, para no provocar el bloqueo.
