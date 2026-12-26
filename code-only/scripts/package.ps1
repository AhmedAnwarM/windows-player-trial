# Makes both packages in one go, unsigned.
param([switch] $Testers)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$env:DOTNET_CLI_TELEMETRY_OPTOUT = 1
Set-Location (Join-Path $PSScriptRoot '..')
if (-not $IsWindows) { throw 'Only Windows can make its packages.' }

$store = Join-Path $PWD 'build/store'
if (Test-Path $store) { Remove-Item $store -Recurse }
$environment = $Testers ? @('-p:TelemetryEnvironment=staging') : @()
foreach ($cpu in 'x64', 'arm64') {
    dotnet publish . -p:OnlyWinUI=true -c Release -r "win-$cpu" -p:Platform=$cpu -p:WindowsPackageType=MSIX -p:GenerateAppxPackageOnBuild=true -p:AppxBundle=Never "-p:AppxPackageDir=$store\$cpu\" -p:AppxPackageSigningEnabled=false @environment
}
$made = Get-ChildItem $store -Recurse -Filter CodeOnly_*.msix | Move-Item -Destination $store -PassThru
if ($made.Count -ne 2) { throw "There should be two packages, there are $($made.Count)." }
$made | ForEach-Object { '{0}  {1:N0} MB' -f $_.Name, ($_.Length / 1MB) }
