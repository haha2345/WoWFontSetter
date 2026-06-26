$ErrorActionPreference = "Stop"

$toolDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoDir = Split-Path -Parent (Split-Path -Parent $toolDir)
$outDir = Join-Path $repoDir "_dist\WoWFontSetter"
$outExe = Join-Path $outDir "WoWFontSetter.exe"
$source = Join-Path $toolDir "Program.cs"
$assetDir = Join-Path $toolDir "assets"
$fontDir = Join-Path $toolDir "fonts"
$icon = Join-Path $assetDir "wow.ico"
$fw = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319"
$csc = Join-Path $fw "csc.exe"

if (!(Test-Path -LiteralPath $csc)) {
    throw "csc.exe not found: $csc"
}

New-Item -ItemType Directory -Path $outDir -Force | Out-Null

$localConfig = Join-Path $outDir "WoWFontSetter.ini"
if (Test-Path -LiteralPath $localConfig) {
    Remove-Item -LiteralPath $localConfig -Force
}

$iconArg = @()
if (Test-Path -LiteralPath $icon) {
    $iconArg = @("/win32icon:$icon")
}

& $csc `
    /nologo `
    /target:winexe `
    /optimize+ `
    /platform:anycpu `
    /codepage:65001 `
    /out:$outExe `
    @iconArg `
    /reference:System.dll `
    /reference:System.Core.dll `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    /reference:"$fw\WPF\WindowsBase.dll" `
    /reference:"$fw\WPF\PresentationCore.dll" `
    $source

if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

if (Test-Path -LiteralPath $assetDir) {
    $outAssetDir = Join-Path $outDir "assets"
    if (Test-Path -LiteralPath $outAssetDir) {
        Remove-Item -LiteralPath $outAssetDir -Recurse -Force
    }
    Copy-Item -LiteralPath $assetDir -Destination $outDir -Recurse -Force
}

if (Test-Path -LiteralPath $fontDir) {
    $outFontDir = Join-Path $outDir "fonts"
    if (Test-Path -LiteralPath $outFontDir) {
        Remove-Item -LiteralPath $outFontDir -Recurse -Force
    }
    Copy-Item -LiteralPath $fontDir -Destination $outDir -Recurse -Force
}

foreach ($doc in @("README.md", "UI_DESIGN.md", "FONT_SOURCES.md", "PORTABLE_USAGE.md", "使用说明.txt")) {
    $docPath = Join-Path $toolDir $doc
    if (Test-Path -LiteralPath $docPath) {
        Copy-Item -LiteralPath $docPath -Destination $outDir -Force
    }
}

Write-Host "Built $outExe"
