# Data Model: Identity

**Fecha**: 2026-12-20 | **Plan**: [plan.md](plan.md) | **Spec**: [spec.md](spec.md)

Base SQL Server, esquema `sec`, intercalación `SQL_Latin1_General_CP1_CI_AS`. Las entidades son clases `partial` con propiedades de navegación `virtual`, nombradas en singular a partir de la tabla.

## Entidades

### `User` → `[sec].[Users]`

| Propiedad | Columna | Tipo | Reglas |
| :--- | :--- | :--- | :--- |
| `Id` | `Id` | `Guid` | Lo genera el servicio en el alta (UUID versión 7) |
| `CompanyId` | `CompanyId` | `long` | Obligatorio; columna `bigint`, sin cambios |
| `Email` | `Email` | `string` (256) | Obligatorio, sin espacios en los extremos; único en toda la base (`UQ_Users_Email`); es el nombre de usuario |
| `PasswordHash` | `PasswordHash` | `string` | Obligatorio; nunca sale del servicio |
| `IsActive` | `IsActive` | `bool` | Por defecto `true` |
| `CreatedAt` | `CreatedAt` | `DateTime` (UTC) | Lo asigna el servicio con `TimeProvider` |
| `UpdatedAt` | `UpdatedAt` | `DateTime?` | Sin uso en esta spec |
| `LoggedOutAt` | `LoggedOutAt` | `DateTime?` | Último cierre de sesión, truncado al segundo |
| `UserRoles` | — | `ICollection<UserRole>` | Navegación |
| `LoginAttempts` | — | `ICollection<LoginAttempt>` | Navegación |
| `RefreshTokens` | — | `ICollection<RefreshToken>` | Navegación |

### `Role` → `[sec].[Roles]`

| Propiedad | Columna | Tipo | Reglas |
| :--- | :--- | :--- | :--- |
| `Id` | `Id` | `int` | Identidad |
| `Name` | `Name` | `string` (100) | Único |
| `NormalizedName` | `NormalizedName` | `string?` (100) | Sin uso en esta spec |
| `UserRoles` | — | `ICollection<UserRole>` | Navegación |

### `UserRole` → `[sec].[UserRoles]`

| Propiedad | Columna | Tipo | Reglas |
| :--- | :--- | :--- | :--- |
| `UserId` | `UserId` | `Guid` | Llave compuesta con `RoleId` |
| `RoleId` | `RoleId` | `int` | — |
| `User`, `Role` | — | Navegación | — |

### `LoginAttempt` → `[sec].[LoginAttempts]`

| Propiedad | Columna | Tipo | Reglas |
| :--- | :--- | :--- | :--- |
| `Id` | `Id` | `int` | Identidad |
| `UserId` | `UserId` | `Guid?` | Vacío si la cuenta no existe |
| `Email` | `Email` | `string` (256) | Correo enviado, sin espacios en los extremos |
| `Success` | `Success` | `bool` | — |
| `AttemptedAt` | `AttemptedAt` | `DateTime` (UTC) | Lo asigna el servicio con `TimeProvider` |
| `IpAddress` | `IpAddress` | `string?` (64) | IP de origen ([R9](research.md#r9-dirección-ip-de-origen)) |
| `User` | — | Navegación | — |

### `RefreshToken` → `[sec].[RefreshTokens]`

| Propiedad | Columna | Tipo | Reglas |
| :--- | :--- | :--- | :--- |
| `Id` | `Id` | `int` | Identidad |
| `UserId` | `UserId` | `Guid` | — |
| `TokenHash` | `TokenHash` | `string` (256) | SHA-256 en hexadecimal; único |
| `ExpiresAt` | `ExpiresAt` | `DateTime` (UTC) | Creación + 7 días |
| `RevokedAt` | `RevokedAt` | `DateTime?` | Con valor: ya usado o invalidado |
| `CreatedByIp` | `CreatedByIp` | `string?` (64) | — |
| `CreatedAt` | `CreatedAt` | `DateTime` (UTC) | Lo asigna el servicio |
| `User` | — | Navegación | — |

## Validaciones

### Alta (HU1)

| Campo JSON | Reglas | Error |
| :--- | :--- | :--- |
| `email` | Obligatorio; formato de correo; hasta 256 caracteres; no repetido en ninguna empresa | 400, un mensaje por regla |
| `password` | Obligatoria; de 8 a 128 caracteres; al menos una mayúscula, una minúscula y un dígito | 400, indica la regla incumplida |
| `company_id` | Obligatorio; entero positivo dentro del rango de `bigint` | 400 |
| `role_id` | Obligatorio; entero; rol existente | 400 |
| `is_active` | Opcional; `true` por defecto | — |

### Inicio de sesión (HU2)

`email` y `password` obligatorios; `email` con formato de correo. No se pide la empresa: se obtiene del usuario. Errores de formato: 400. Credenciales que no coinciden: 401 genérico.

### Renovación (HU3)

`refresh_token` obligatorio. Vacío, desconocido, vencido, reutilizado o de un usuario inactivo: 401.

### Consultas (HU5–HU7)

- Cada usuario de HU5 incluye un rol. Si en la base tiene varios (cargados fuera del API), se devuelve el de identificador menor; si no tiene ninguno, `role` es `null`.
- `company_id` (HU5): obligatorio, entero positivo; paginación de [001 R3](../001-addresses/research.md#r3-paginación-en-x-pagination).
- `id` (HU6): UUID; si no lo es, 400 de petición mal formada; si no existe, 404.

## Estados

### Cuenta (inicio de sesión)

```text
Normal ──(3 fallos desde una IP en 10 min, sin éxito posterior desde esa IP)──► Bloqueada desde esa IP
Bloqueada ──(10 min desde el 3.er fallo)──► Normal
Normal ──(inicio exitoso desde una IP)──► Normal, contador de esa IP en cero
```

El estado es por cuenta y por IP (`LoginAttempt.IpAddress`): una cuenta bloqueada desde una IP sigue en estado Normal desde las demás.

Regla exacta en [R8](research.md#r8-bloqueo-por-intentos-fallidos).

### Token de renovación

```text
Vigente ──(renovación)──► Usado (RevokedAt) ──► se emite uno nuevo Vigente
Vigente ──(cierre de sesión o reuso detectado)──► Invalidado (RevokedAt)
Vigente ──(7 días)──► Vencido
Usado o Invalidado ──(se presenta otra vez)──► reuso: todos los Vigentes del usuario pasan a Invalidado
```

### Token de acceso

Válido desde su emisión hasta `iat + TokenTimeOut`, salvo que `iat <= LoggedOutAt` del usuario ([R7](research.md#r7-cierre-de-sesión-y-rechazo-inmediato)).

## Ajustes a la base real

Acordados en la spec (Anexo A). `CompanyId` no se modifica: sigue siendo `bigint`. El responsable del proyecto los aplica en la base de `ConnectionStrings:Identity` antes de desplegar; las pruebas crean las tablas ya ajustadas.

```sql
-- 1. Correo único en toda la base. Solo cambia algo si ya se había aplicado la versión anterior (único por empresa)
IF OBJECT_ID(N'[sec].[UQ_Users_Email]', N'UQ') IS NULL
  ALTER TABLE [sec].[Users] ADD CONSTRAINT [UQ_Users_Email] UNIQUE NONCLUSTERED ([Email]);

IF OBJECT_ID(N'[sec].[UQ_Users_Email_CompanyId]', N'UQ') IS NOT NULL
  ALTER TABLE [sec].[Users] DROP CONSTRAINT [UQ_Users_Email_CompanyId];

-- 2. Último cierre de sesión
IF COL_LENGTH(N'[sec].[Users]', N'LoggedOutAt') IS NULL
  ALTER TABLE [sec].[Users] ADD [LoggedOutAt] datetime2(7) NULL;
```

El paso 1 falla si el mismo correo ya existe en varias empresas. Antes de aplicarlo, esta consulta no debe devolver filas:

```sql
SELECT [Email], COUNT(*) AS [Total] FROM [sec].[Users] GROUP BY [Email] HAVING COUNT(*) > 1;
```

El responsable del proyecto ya cambió el tipo de `[sec].[Users].[Id]` a `uniqueidentifier`. Las tres columnas `UserId` deben tener el mismo tipo; esta consulta debe devolver `uniqueidentifier` en las cuatro filas:

```sql
SELECT TABLE_NAME, COLUMN_NAME, DATA_TYPE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_SCHEMA = N'sec'
  AND (COLUMN_NAME = N'UserId' OR (TABLE_NAME = N'Users' AND COLUMN_NAME = N'Id'));
```

Los roles se cargan directamente en `[sec].[Roles]`; esta spec no los crea.
