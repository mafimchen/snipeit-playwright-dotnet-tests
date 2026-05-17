# Snipe-IT Playwright Automation

This project automates the Snipe-IT demo flow with .NET 10 LTS, NUnit, and Playwright for .NET 1.59.0.

## Prerequisites

- Install the .NET 10 SDK. A runtime-only installation is not enough to restore, build, or run the tests.
- Internet access to `https://demo.snipeitapp.com`.

To use a local SDK without changing the system installation:

```powershell
Invoke-WebRequest -Uri https://dot.net/v1/dotnet-install.ps1 -OutFile .\.dotnet-install.ps1
powershell -ExecutionPolicy Bypass -File .\.dotnet-install.ps1 -Channel 10.0 -Quality ga -InstallDir .\.dotnet
$env:PATH = "$(Join-Path (Get-Location).Path ".dotnet");$env:PATH"
$env:DOTNET_CLI_HOME = (Get-Location).Path
$env:NUGET_PACKAGES = Join-Path (Get-Location).Path ".nuget\packages"
$env:APPDATA = Join-Path (Get-Location).Path ".appdata"
$env:PLAYWRIGHT_BROWSERS_PATH = Join-Path (Get-Location).Path ".playwright-browsers"
```

## Run

Run commands from the repository root.

For the first run, use the full script. It restores packages, builds the test project, installs Chromium into the repo-local browser folder, and runs the NUnit test.

```powershell
powershell -ExecutionPolicy Bypass -File .\run-tests.ps1
```

For later runs, after packages and Chromium are already installed:

```powershell
powershell -ExecutionPolicy Bypass -File .\run-tests.ps1 -SkipRestore -SkipBrowserInstall
```

For a headed first run:

```powershell
powershell -ExecutionPolicy Bypass -File .\run-tests.ps1 -Headed
```

For later headed runs:

```powershell
powershell -ExecutionPolicy Bypass -File .\run-tests.ps1 -Headed -SkipRestore -SkipBrowserInstall
```

## Optional Configuration

The demo URL and credentials are loaded from `demo.env`:

```ini
SNIPEIT_BASE_URL=https://demo.snipeitapp.com
SNIPEIT_USERNAME=admin
SNIPEIT_PASSWORD=password
```

Environment variables with the same names override `demo.env`, which is useful for CI or temporary local runs.

In real projects, environment files that contain credentials should be added to `.gitignore` to avoid committing sensitive information. In this exercise, the Snipe-IT demo username and password are public demo credentials, so `demo.env` is intentionally included and not ignored.

## Public Demo Notes

This test targets the public Snipe-IT demo because the exercise asks for it. The demo is shared and reset/changed by other users, so occasional failures can come from external data or availability. For CI, point `demo.env` or environment variables at a dedicated Snipe-IT test instance.

The tests avoid generic `networkidle` waits and instead wait for visible page states such as the Dashboard header, create result alert, asset table row, asset detail header, and History tab content.

## Debug Artifacts

Use `.\run-tests.ps1 -Headed` if you want to watch the browser run locally.

Each run writes test reports to `TestResults`:

- `snipeit-tests.html` is a browser-friendly HTML report.
- `snipeit-tests.trx` is the standard Visual Studio / `dotnet test` report.

Open the HTML report with:

```powershell
start .\TestResults\snipeit-tests.html
```

On failure, screenshots and Playwright traces are saved under `playwright-artifacts` in the test output directory.

Open a trace with:

```powershell
powershell -ExecutionPolicy Bypass -File .\SnipeIt.Automation.Tests\bin\Debug\net10.0\playwright.ps1 show-trace .\SnipeIt.Automation.Tests\bin\Debug\net10.0\playwright-artifacts\<test-name>.trace.zip
```
