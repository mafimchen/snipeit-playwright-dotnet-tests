[CmdletBinding()]
param(
    [switch]$Headed,
    [switch]$SkipRestore,
    [switch]$SkipBrowserInstall
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repoRoot = $PSScriptRoot
$projectPath = Join-Path $repoRoot "SnipeIt.Automation.Tests\SnipeIt.Automation.Tests.csproj"
$runSettingsPath = Join-Path $repoRoot "SnipeIt.runsettings"
$nugetConfigPath = Join-Path $repoRoot "NuGet.config"
$playwrightScriptPath = Join-Path $repoRoot "SnipeIt.Automation.Tests\bin\Debug\net10.0\playwright.ps1"
$localDotnetPath = Join-Path $repoRoot ".dotnet\dotnet.exe"
$dotnetCommand = if (Test-Path $localDotnetPath) { $localDotnetPath } else { "dotnet" }
$originalEnvironment = @{}

function Set-ScopedEnvironmentVariable {
    param(
        [string]$Name,
        [AllowNull()][string]$Value
    )

    if (-not $script:originalEnvironment.ContainsKey($Name)) {
        $existingValue = Get-Item -Path "Env:$Name" -ErrorAction SilentlyContinue
        $script:originalEnvironment[$Name] = [pscustomobject]@{
            Exists = $null -ne $existingValue
            Value = if ($null -ne $existingValue) { $existingValue.Value } else { $null }
        }
    }

    if ($null -eq $Value) {
        Remove-Item -Path "Env:$Name" -ErrorAction SilentlyContinue
        return
    }

    Set-Item -Path "Env:$Name" -Value $Value
}

function Restore-Environment {
    foreach ($name in $script:originalEnvironment.Keys) {
        $savedValue = $script:originalEnvironment[$name]

        if ($savedValue.Exists) {
            Set-Item -Path "Env:$name" -Value $savedValue.Value
            continue
        }

        Remove-Item -Path "Env:$name" -ErrorAction SilentlyContinue
    }
}

function Invoke-Step {
    param(
        [string]$Name,
        [scriptblock]$Action
    )

    Write-Host ""
    Write-Host "==> $Name"
    & $Action

    if ($LASTEXITCODE -ne 0) {
        throw "Step '$Name' failed with exit code $LASTEXITCODE."
    }
}

if (-not (Test-Path $projectPath)) {
    throw "Project file was not found: $projectPath"
}

if ($dotnetCommand -eq "dotnet" -and -not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw "No .NET SDK was found. Install .NET 10 SDK or use the local SDK setup from README.md."
}

Push-Location $repoRoot

try {
    Set-ScopedEnvironmentVariable "DOTNET_CLI_HOME" $repoRoot
    Set-ScopedEnvironmentVariable "NUGET_PACKAGES" (Join-Path $repoRoot ".nuget\packages")
    Set-ScopedEnvironmentVariable "APPDATA" (Join-Path $repoRoot ".appdata")
    Set-ScopedEnvironmentVariable "PLAYWRIGHT_BROWSERS_PATH" (Join-Path $repoRoot ".playwright-browsers")
    Set-ScopedEnvironmentVariable "HEADED" $(if ($Headed) { "1" } else { $null })

    if (-not $SkipRestore) {
        Invoke-Step "Restore NuGet packages" {
            & $dotnetCommand restore $projectPath --configfile $nugetConfigPath
        }
    }

    Invoke-Step "Build test project" {
        & $dotnetCommand build $projectPath --no-restore
    }

    if (-not $SkipBrowserInstall) {
        if (-not (Test-Path $playwrightScriptPath)) {
            throw "Playwright install script was not found after build: $playwrightScriptPath"
        }

        Invoke-Step "Install Playwright Chromium" {
            powershell -NoProfile -ExecutionPolicy Bypass -File $playwrightScriptPath install chromium
        }
    }

    Invoke-Step "Run Snipe-IT tests" {
        & $dotnetCommand test $projectPath --no-build --settings $runSettingsPath `
            --logger "trx;LogFileName=snipeit-tests.trx" `
            --logger "html;LogFileName=snipeit-tests.html"
    }
}
finally {
    Restore-Environment
    Pop-Location
}
