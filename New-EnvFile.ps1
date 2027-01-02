#Requires -Version 5.1

# Genera el archivo .env de Docker Compose a partir de los secrets de usuario.
# Fuera de desarrollo, activa además los límites de los logs de consola.
param(
  [ValidateSet('Development', 'Staging', 'Production')]
  [string] $Environment = 'Development'
)

$ErrorActionPreference = 'Stop'

function Get-UserSecret {
  param([string] $Id, [string] $Key, [switch] $Optional)

  $prefix = "$Key = "
  $line = dotnet user-secrets list --id $Id |
    Where-Object { $_.StartsWith($prefix, [StringComparison]::Ordinal) } |
    Select-Object -First 1
  if (-not $line -or $line.Length -eq $prefix.Length) {
    if ($Optional) {
      return ''
    }
    throw "Falta el secret '$Key' en '$Id'. Consulta el quickstart.md de la spec."
  }
  return $line.Substring($prefix.Length)
}

# Dentro de un contenedor, 127.0.0.1 es el propio contenedor: se usa host.docker.internal.
function ConvertTo-ContainerConnection {
  param([string] $ConnectionString)

  return $ConnectionString -replace '(?i)((?:Data Source|Server)\s*=\s*(?:tcp:)?)(?:127\.0\.0\.1|localhost)(?=[,;\\]|$)', '${1}host.docker.internal'
}

# El emulador de Azure Service Bus recibe el servidor de SQL Server, no una cadena de conexión.
function Get-SqlServerName {
  param([string] $ConnectionString)

  if ($ConnectionString -notmatch '(?i)(?:^|;)\s*(?:Data Source|Server)\s*=\s*([^;]+)') {
    throw 'La cadena de conexión no indica el servidor.'
  }
  return $Matches[1].Trim()
}

# Dentro de Docker Compose, el emulador se llama azure-service-bus. Una cadena de Azure no se cambia.
function ConvertTo-ContainerBus {
  param([string] $ConnectionString)

  if ($ConnectionString -notmatch '(?i)UseDevelopmentEmulator\s*=\s*true') {
    return $ConnectionString
  }
  return $ConnectionString -replace '(?i)(Endpoint\s*=\s*sb://)(?:127\.0\.0\.1|localhost)(?=[:/;]|$)', '${1}azure-service-bus'
}

# Loki, Tempo y Mimir reciben la conservación en horas, la unidad que aceptan los tres.
function ConvertTo-Retention {
  param([string] $Days)

  if ($Days -notmatch '^[1-9][0-9]{0,3}$') {
    throw "El secret 'TelemetryRetentionDays' debe ser un número entero de días, de 1 a 9999."
  }
  return "$([int] $Days * 24)h"
}

function ConvertTo-EnvLine {
  param([string] $Name, [string] $Value)

  return "$Name='$($Value.Replace("'", "\'"))'"
}

$companyConnection = ConvertTo-ContainerConnection (Get-UserSecret 'neterp-company' 'ConnectionStrings:Company')
$bus = Get-UserSecret 'neterp-company' 'AzureServiceBus:ConnectionString'
$busAdministration = Get-UserSecret 'neterp-company' 'AzureServiceBus:AdministrationConnectionString' -Optional

$lines = @(
  ConvertTo-EnvLine 'ADDRESSES_CONNECTION_STRING' (ConvertTo-ContainerConnection (Get-UserSecret 'neterp-addresses' 'ConnectionStrings:Addresses'))
  ConvertTo-EnvLine 'IDENTITY_CONNECTION_STRING' (ConvertTo-ContainerConnection (Get-UserSecret 'neterp-identity' 'ConnectionStrings:Identity'))
  ConvertTo-EnvLine 'IDENTITY_TOKEN_SIGNING_KEY' (Get-UserSecret 'neterp-identity' 'TokenSigningKey')
  ConvertTo-EnvLine 'COMPANY_CONNECTION_STRING' $companyConnection
  ConvertTo-EnvLine 'COMPANY_MESSAGING_PROVIDER' (Get-UserSecret 'neterp-company' 'Messaging:Provider')
  ConvertTo-EnvLine 'ADDRESSES_MESSAGING_PROVIDER' (Get-UserSecret 'neterp-addresses' 'Messaging:Provider')
  ConvertTo-EnvLine 'IDENTITY_MESSAGING_PROVIDER' (Get-UserSecret 'neterp-identity' 'Messaging:Provider')
  ConvertTo-EnvLine 'AZURE_SERVICE_BUS_CONNECTION_STRING' (ConvertTo-ContainerBus $bus)
  ConvertTo-EnvLine 'AZURE_SERVICE_BUS_ADMINISTRATION_CONNECTION_STRING' (ConvertTo-ContainerBus $busAdministration)
  ConvertTo-EnvLine 'AZURE_SERVICE_BUS_SQL_SERVER' (Get-SqlServerName $companyConnection)
  ConvertTo-EnvLine 'AZURE_SERVICE_BUS_SQL_PASSWORD' (Get-UserSecret 'neterp-company' 'AzureServiceBus:EmulatorSqlPassword')
  ConvertTo-EnvLine 'GATEWAY_CERTIFICATE_PASSWORD' (Get-UserSecret 'neterp-gateway' 'KerstelPassword')
  ConvertTo-EnvLine 'GRAFANA_ADMIN_PASSWORD' (Get-UserSecret 'neterp-gateway' 'GrafanaPassword')
  ConvertTo-EnvLine 'TELEMETRY_RETENTION' (ConvertTo-Retention (Get-UserSecret 'neterp-gateway' 'TelemetryRetentionDays'))
  ConvertTo-EnvLine 'ALLOWED_ORIGINS' (Get-UserSecret 'neterp-gateway' 'ALLOWED_ORIGINS')
)

$lines += ConvertTo-EnvLine 'NETERP_ENVIRONMENT' $Environment
if ($Environment -ne 'Development') {
  $lines += ConvertTo-EnvLine 'COMPOSE_PATH_SEPARATOR' ';'
  $lines += ConvertTo-EnvLine 'COMPOSE_FILE' 'docker-compose.yml;docker-compose.limits.yml'
}

$path = Join-Path $PSScriptRoot '.env'
[IO.File]::WriteAllLines($path, $lines, (New-Object Text.UTF8Encoding $false))
Write-Output "Archivo generado: $path"
