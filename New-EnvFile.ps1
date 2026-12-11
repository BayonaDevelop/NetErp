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
    throw "Falta el secret '$Key' en '$Id'. Consulta specs/001-addresses/quickstart.md."
  }
  return $line.Substring($prefix.Length)
}

function ConvertTo-EnvLine {
  param([string] $Name, [string] $Value)

  return "$Name='" + $Value.Replace("'", "\'") + "'"
}

$lines = @(
  ConvertTo-EnvLine 'ADDRESSES_CONNECTION_STRING' (Get-UserSecret 'neterp-addresses' 'ConnectionStrings:AddressesContainer')
  ConvertTo-EnvLine 'GATEWAY_CERTIFICATE_PASSWORD' (Get-UserSecret 'neterp-gateway' 'Kestrel:Certificates:Default:Password')
)

$path = Join-Path $PSScriptRoot '.env'
[IO.File]::WriteAllLines($path, $lines, (New-Object Text.UTF8Encoding $false))
Write-Output "Archivo generado: $path"
