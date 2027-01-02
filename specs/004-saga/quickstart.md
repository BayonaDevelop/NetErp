# Quickstart: validar Saga

Comprueba que nada cambió para quien llama a los endpoints y que los proyectos quedaron organizados. Los comandos son de PowerShell y se ejecutan desde la raíz del repositorio.

## 1. Requisitos

- Los servicios funcionando según el [quickstart de Company](../003-company/quickstart.md), secciones 1 a 3. Esta rama agrega el secret `ALLOWED_ORIGINS` del Gateway, incluido en esa sección 3: las URLs de los sitios que pueden llamar a los endpoints desde un navegador, separadas por `;`.
- Las secciones 5 a 7 crean en la base `erp` empresas, direcciones y usuarios reales: las colecciones de Bruno de Addresses e Identity también tienen altas. Requieren aprobación del responsable, como indica ese quickstart.

## 2. Antes de cambiar nada: guardar la referencia

En la rama, antes de la primera tarea:

```powershell
docker compose up -d --build
dotnet test NetErp.slnx
.\specs\004-saga\scripts\Save-Responses.ps1 -Output "$env:TEMP\neterp-antes"
foreach ($spec in 'addresses', 'identity', 'company') {
  docker tag "neterp-$spec-api" "neterp-$spec-api:antes"
}
```

Anota cuántas pruebas pasan en cada proyecto. El script guarda 56 respuestas, en español y en inglés: documentos de OpenAPI, salud, catálogos, errores de validación y peticiones sin sesión. Ninguna crea datos. Las imágenes `:antes` conservan la versión anterior para las secciones 6 y 7.

## 3. Pruebas automáticas (CO-004)

Con el emulador en marcha:

```powershell
dotnet test NetErp.slnx
```

Deben pasar todas las que pasaban en la sección 2, más la de los nombres de los mensajes.

## 4. Organización de los proyectos

**Directorios de `Application` (CA1, CO-001)**. Lista los directorios que no están permitidos:

```powershell
$allowed = 'Commands', 'Queries', 'Validators', 'Dto', 'Dto\Requests', 'Dto\Responses',
  'Contracts', 'Resources', 'MessageHandlers', 'Saga', 'Security', 'Common'
foreach ($spec in 'Addresses', 'Identity', 'Company') {
  $root = (Resolve-Path "src\services\$spec\$spec.Application").Path
  Get-ChildItem $root -Directory -Recurse |
    ForEach-Object { $_.FullName.Substring($root.Length + 1) } |
    Where-Object { $_ -notmatch '^(bin|obj)(\\|$)' -and $_ -notin $allowed }
}
```

No debe mostrar nada. El espacio de nombres debe coincidir con el directorio; esto lista los archivos en que no coincide, y tampoco debe mostrar nada:

```powershell
foreach ($spec in 'Addresses', 'Identity', 'Company') {
  $root = (Resolve-Path "src\services\$spec\$spec.Application").Path
  Get-ChildItem $root -Filter *.cs -Recurse | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' } | ForEach-Object {
    $expected = "$spec.Application." + $_.DirectoryName.Substring($root.Length + 1).Replace('\', '.')
    if (-not (Select-String -Path $_.FullName -SimpleMatch "namespace $expected;" -Quiet)) { $_.FullName }
  }
}
```

**Gateway y `Commons` sin mensajería (FR-004, CO-003)**:

```powershell
dotnet publish src\infrastructure\Gateway\Gateway.csproj -c Release -o "$env:TEMP\neterp-gateway"
Get-ChildItem "$env:TEMP\neterp-gateway" | Where-Object Name -match '^(Saga|MassTransit|Wolverine|JasperFx)'
Test-Path src\infrastructure\Commons\Messaging
```

La lista debe estar vacía y el último comando debe responder `False`.

**Regla (CO-002)**: con solo `CLAUDE.md` a la vista, una persona indica dónde iría un `InvoiceDTO` de respuesta, un `CreateInvoiceValidator`, un `CreateInvoiceCommandHandler` y un manejador de mensajes. Respuestas: `Dto.Responses`, `Validators`, `Commands` y `MessageHandlers`.

## 5. Endpoints iguales (SC-001, SC-002)

```powershell
docker compose up -d --build
.\specs\004-saga\scripts\Save-Responses.ps1 -Output "$env:TEMP\neterp-despues"
Get-ChildItem "$env:TEMP\neterp-antes" | Where-Object {
  (Get-FileHash $_.FullName).Hash -ne (Get-FileHash "$env:TEMP\neterp-despues\$($_.Name)").Hash
} | ForEach-Object Name
```

La comparación no debe mostrar ningún nombre: las respuestas son idénticas.

Después:

1. Ejecuta las tres colecciones de Bruno, sin modificarlas. Cada petición responde como indica su descripción.
2. Repite los [escenarios 1 a 11 de Company](../003-company/quickstart.md#6-escenarios). Mismos resultados.
3. Repite los escenarios 1, 5, 9 y 10 con las [cuatro combinaciones de librerías](../003-company/quickstart.md#7-cambiar-de-librería). Mismos resultados en todas.

## 6. Alta en curso durante el despliegue

Comprueba que una reversión empezada con la versión anterior termina con la nueva y que no se pierde ningún mensaje del outbox. Las imágenes de cada versión se eligen así:

```powershell
# Guardar la versión nueva, una sola vez
foreach ($spec in 'addresses', 'identity', 'company') { docker tag "neterp-$spec-api" "neterp-$spec-api:nueva" }

# Poner un servicio en una versión: 'antes' o 'nueva'
docker tag neterp-company-api:antes neterp-company-api:latest
docker compose up -d --no-build company-api
```

1. Pon los tres servicios en `antes`.
2. `docker compose stop addresses-api` y un alta con datos nuevos: responde 503 y la reversión queda pendiente.
3. `docker compose stop azure-service-bus` y espera un minuto: Company reintenta la reversión, pero los mensajes se quedan en el outbox. Con permiso de consulta, la suma debe ser mayor que 0:

   ```sql
   SELECT (SELECT COUNT(*) FROM [messaging].[wolverine_outgoing_envelopes])
     + (SELECT COUNT(*) FROM [messaging].[OutboxMessage]) AS [Pending];
   ```

4. `docker compose stop company-api`, para que la saga y sus mensajes queden guardados sin terminar.
5. `docker compose start azure-service-bus`, pon los tres servicios en `nueva` y espera cinco minutos, el intervalo máximo entre reintentos. La consulta del paso 3 debe dar 0.
6. Repite el alta con los mismos datos: responde 201. Si la reversión no hubiera terminado o hubiera dejado datos, el RFC o el correo aparecerían como repetidos.
7. En la base, con permiso de consulta, no debe haber filas:

```sql
SELECT [Id], [Status] FROM [messaging].[SagaInstances] WHERE [Status] IN (N'Running', N'Compensating');
```

Hazlo una vez con Company en `Wolverine` y otra en `MassTransit`: cada librería tiene su propio outbox.

## 7. Versiones mezcladas

Repite los escenarios 1 y 9 de Company, con el mismo resultado, en estos dos casos:

| Company | Addresses e Identity |
| :--- | :--- |
| `nueva` | `antes` |
| `antes` | `nueva` |

Al terminar, deja los tres servicios en `nueva` y borra las etiquetas `:antes` y `:nueva` con `docker rmi`.
