param(
    [Parameter(Mandatory = $true)]
    [string]$InputPath,

    [ValidateSet("kpw5", "clara", "all")]
    [string]$Device = "all",

    [string]$OutputDir = "",
    [string]$FontsDir = "",
    [string]$FontSize = "",
    [switch]$KeepOriginalFontSize,
    [switch]$AllowProxy,
    [int]$TimeoutSec = 1800
)

[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$ErrorActionPreference = "Stop"

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
if (-not $FontsDir) {
    $FontsDir = Join-Path $ScriptDir "open-fonts"
}
$UserCss = Join-Path $ScriptDir "eink-base.css"
$FontCss = Join-Path $ScriptDir "eink-fonts.css"
$FontsLink = Join-Path $ScriptDir "fonts"
$VivlioBin = Join-Path $ScriptDir "node_modules\.bin\vivliostyle.cmd"

if (-not (Test-Path $VivlioBin)) {
    Write-Error "Vivliostyle CLI not found. Run: npm install @vivliostyle/cli"
    exit 1
}
if (-not (Test-Path $UserCss)) {
    Write-Error "Missing CSS file: $UserCss"
    exit 1
}
if (-not (Test-Path $FontCss)) {
    Write-Error "Missing CSS file: $FontCss"
    exit 1
}

if ((Test-Path $FontsDir -PathType Container) -and (-not (Test-Path $FontsLink))) {
    New-Item -ItemType Junction -Path $FontsLink -Target $FontsDir | Out-Null
}

$Profiles = @{
    "kpw5" = @{
        Suffix   = "KPW5"
        Size     = "104.65mm,139.53mm"
        Margin   = "6mm 5.5mm 6mm 5.5mm"
        FontSize = "10pt"
    }
    "clara" = @{
        Suffix   = "ClaraHD"
        Size     = "90.76mm,122.60mm"
        Margin   = "5mm 4.5mm 5mm 4.5mm"
        FontSize = "9.2pt"
    }
}

$TargetDevices = if ($Device -eq "all") { @("kpw5", "clara") } else { @($Device) }

$EpubFiles = @()
if (Test-Path $InputPath -PathType Container) {
    $EpubFiles = Get-ChildItem -Path $InputPath -Filter "*.epub" -File
} elseif (Test-Path $InputPath -PathType Leaf) {
    $EpubFiles = @(Get-Item $InputPath)
} else {
    Write-Error "Input path not found: $InputPath"
    exit 1
}

Push-Location $ScriptDir
try {
    foreach ($File in $EpubFiles) {
        $TargetOutDir = if ($OutputDir) { $OutputDir } else { $File.DirectoryName }
        if (-not (Test-Path $TargetOutDir)) {
            New-Item -ItemType Directory -Path $TargetOutDir -Force | Out-Null
        }

        foreach ($DevKey in $TargetDevices) {
            $Prof = $Profiles[$DevKey]
            $OutFile = Join-Path $TargetOutDir "$($File.BaseName)_$($Prof.Suffix).pdf"

            if ($KeepOriginalFontSize) {
                $DynamicCss = "@page { margin: $($Prof.Margin); }"
            } else {
                $UseFontSize = if ($FontSize) { $FontSize } else { $Prof.FontSize }
                $DynamicCss = "@page { margin: $($Prof.Margin); } html { font-size: $UseFontSize; }"
            }

            Write-Host "`n========================================" -ForegroundColor Cyan
            Write-Host "Converting: $($File.Name) -> [$($Prof.Suffix)]" -ForegroundColor Green
            Write-Host "Output: $OutFile" -ForegroundColor Gray

            $ArgsList = @(
                "build",
                $File.FullName,
                "-s", $Prof.Size,
                "--user-style", $UserCss,
                "--style", $FontCss,
                "--css", $DynamicCss,
                "--timeout", $TimeoutSec
            )

            if (-not $AllowProxy) {
                $ArgsList += @("--proxy-server", "direct://")
            }

            $ArgsList += @("-o", $OutFile)

            & $VivlioBin @ArgsList
            if ($LASTEXITCODE -ne 0) {
                Write-Warning "Failed: $($File.Name) [$($Prof.Suffix)]"
            } else {
                Write-Host "Done: $OutFile" -ForegroundColor Yellow
            }
        }
    }
} finally {
    Pop-Location
}