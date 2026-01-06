Write-Host "🔄 Updating ApiGateway routing..."

$root = Split-Path -Parent $MyInvocation.MyCommand.Definition
$modulesPath = "$root/../../src/Modules"
$gateway = "$root/../../src/ApiGateway/appsettings.json"

$routes = ""
$clusters = ""

$portBase = 5100

$modules = Get-ChildItem $modulesPath -Directory

foreach ($m in $modules) {
    $api = Get-ChildItem "$modulesPath/$m" -Directory | Where-Object { $_.Name -like "*.API" }

    if ($api) {
        $name = $m.Name.ToLower()
        $portBase++

        $routes += @"
      "${name}-route": {
        "ClusterId": "$name",
        "Match": { "Path": "/$name/{**catch-all}" }
      },
"@

        $clusters += @"
      "$name": {
        "Destinations": { "d1": { "Address": "http://localhost:$portBase" } }
      },
"@
    }
}

$json = @"
{
  "ReverseProxy": {
    "Routes": {
$routes
    },
    "Clusters": {
$clusters
    }
  }
}
"@

Set-Content $gateway $json -Encoding utf8

Write-Host "✔ ApiGateway updated!"
