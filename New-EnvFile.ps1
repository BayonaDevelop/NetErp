#Requires -Version 5.1

# Genera el archivo .env de Docker Compose a partir de los secrets de usuario.
$ErrorActionPreference = 'Stop'

function Get-UserSecret {
  param([string] $Id, [string] $Key)

  $prefix = "$Key = "
  $line = dotnet user-secrets list --id $Id |
    Where-Object { $_.StartsWith($prefix, [StringComparison]::Ordinal) } |
    Select-Object -First 1
  if (-not $line -or $line.Length -eq $prefix.Length) {
    throw "Falta el secret '$Key' en '$Id'. Consulta el quickstart.md de la spec."
  }
  return $line.Substring($prefix.Length)
}

# Dentro de un contenedor, 127.0.0.1 es el propio contenedor: se usa host.docker.internal.
function ConvertTo-ContainerConnection {
  param([string] $ConnectionString)

  return $ConnectionString -replace '(?i)((?:Data Source|Server)\s*=\s*(?:tcp:)?)(?:127\.0\.0\.1|localhost)(?=[,;\\]|$)', '${1}host.docker.internal'
}

function ConvertTo-EnvLine {
  param([string] $Name, [string] $Value)

  return "$Name='$($Value.Replace("'", "\'"))'"
}

$lines = @(
  ConvertTo-EnvLine 'ADDRESSES_CONNECTION_STRING' (ConvertTo-ContainerConnection (Get-UserSecret 'neterp-addresses' 'ConnectionStrings:Addresses'))
  ConvertTo-EnvLine 'IDENTITY_CONNECTION_STRING' (ConvertTo-ContainerConnection (Get-UserSecret 'neterp-identity' 'ConnectionStrings:Identity'))
  ConvertTo-EnvLine 'IDENTITY_TOKEN_SIGNING_KEY' (Get-UserSecret 'neterp-identity' 'TokenSigningKey')
  ConvertTo-EnvLine 'GATEWAY_CERTIFICATE_PASSWORD' (Get-UserSecret 'neterp-gateway' 'KerstelPassword')
)

$path = Join-Path $PSScriptRoot '.env'
[IO.File]::WriteAllLines($path, $lines, (New-Object Text.UTF8Encoding $false))
Write-Output "Archivo generado: $path"
