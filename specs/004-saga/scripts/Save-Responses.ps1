<#
.SYNOPSIS
Guarda las respuestas del Gateway que no crean datos, para compararlas antes y después del cambio.
#>
param([Parameter(Mandatory)][string]$Output)

$gateway = 'https://localhost:8443'
$requests = @(
  'GET /openapi/addresses/v1.json'
  'GET /openapi/identity/v1.json'
  'GET /openapi/company/v1.json'
  'GET /api/v1/addresses/health'
  'GET /api/v1/identity/health'
  'GET /api/v1/company/health'
  'GET /api/v1/addresses/countries'
  'GET /api/v1/addresses/settlement-types'
  'GET /api/v1/addresses/0'
  'GET /api/v1/identity/roles'
  'GET /api/v1/identity/users?company_id=1'
  'GET /api/v1/identity/users/00000000-0000-0000-0000-000000000000'
  'POST /api/v1/addresses'
  'POST /api/v1/identity/login'
  'POST /api/v1/identity/refresh-token'
  'POST /api/v1/identity/logout'
  'POST /api/v1/identity/users'
  'POST /api/v1/company'
)
$parents = [ordered]@{
  'states' = 'country_id'; 'municipalities' = 'state_id'; 'localities' = 'municipality_id'
  'settlements' = 'locality_id'; 'streets' = 'settlement_id'
}
foreach ($catalog in $parents.Keys) {
  $requests += "GET /api/v1/addresses/$catalog"
  $requests += "GET /api/v1/addresses/${catalog}?$($parents[$catalog])=1"
}

New-Item -ItemType Directory -Force $Output | Out-Null
foreach ($request in $requests) {
  $method, $path = $request -split ' ', 2
  foreach ($language in 'es-MX', 'en-US') {
    $name = ("$method$path-$language" -replace '[^A-Za-z0-9-]+', '_') + '.txt'
    $file = Join-Path $Output $name
    $arguments = @('-sk', '-X', $method, "$gateway$path", '-H', "Accept-Language: $language", '-o', $file,
      '-w', '%{http_code} %{content_type} %header{x-pagination}')
    # Un cuerpo vacío siempre falla la validación: ninguna de estas peticiones guarda datos.
    if ($method -eq 'POST') { $arguments += '-H', 'Content-Type: application/json', '-d', '{}' }
    $status = & curl.exe @arguments
    if ($LASTEXITCODE -ne 0) { throw "El Gateway no respondió a $request (curl $LASTEXITCODE)." }

    # El identificador de la traza es distinto en cada petición.
    $body = if (Test-Path $file) { [IO.File]::ReadAllText((Resolve-Path $file)) } else { '' }
    $body = $body -replace '"trace_?id"\s*:\s*"[^"]*"', '"traceId":""'
    [IO.File]::WriteAllText($file, "$status`n$body")
  }
}
"$((Get-ChildItem $Output).Count) respuestas guardadas en $Output"
