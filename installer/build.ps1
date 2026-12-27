<#
.SYNOPSIS
    BarKeys のインストーラの作成
.PARAMETER Version
    バージョン(例: 1.2.3)。省略時はプロジェクトの値
.PARAMETER IsccPath
    Inno Setup のコンパイラ。省略時は既定のインストール先
#>
[CmdletBinding()]
param(
    [ValidatePattern('^$|^\d+\.\d+\.\d+$')]
    [string]$Version,

    [string]$IsccPath
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src\BarKeys\BarKeys.csproj'
$outputDir = Join-Path $root 'artifacts'
$appDir = Join-Path $outputDir 'app'

if (-not $Version) {
    $Version = (dotnet msbuild $project -getProperty:Version).Trim()
}

if (-not $IsccPath) {
    $IsccPath = "${env:ProgramFiles(x86)}", $env:ProgramFiles, "$env:LOCALAPPDATA\Programs" |
        ForEach-Object { Join-Path $_ 'Inno Setup 6\ISCC.exe' } |
        Where-Object { Test-Path $_ } |
        Select-Object -First 1
}

if (-not $IsccPath) {
    throw 'Inno Setup 6 が見つかりません。'
}

if (Test-Path $appDir) {
    Remove-Item $appDir -Recurse -Force
}

dotnet publish $project -c Release -r win-x64 --self-contained -p:Version=$Version -p:DebugType=none -o $appDir
if ($LASTEXITCODE -ne 0) {
    throw 'アプリのビルドに失敗しました。'
}

& $IsccPath /Qp "/DAppVersion=$Version" "/DSourceDir=$appDir" "/DOutputDir=$outputDir" (Join-Path $PSScriptRoot 'BarKeys.iss')
if ($LASTEXITCODE -ne 0) {
    throw 'インストーラの作成に失敗しました。'
}
