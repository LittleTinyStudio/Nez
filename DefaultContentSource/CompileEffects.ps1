param(
    [ValidateSet('DesktopGL', 'DesktopVK', 'WindowsDX12')]
    [string]$Platform = 'DesktopGL',
    [string]$OutputDirectory
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
if (!$OutputDirectory) {
    if ($Platform -eq 'DesktopGL') {
        $OutputDirectory = Join-Path $repoRoot 'DefaultContent/MG3.8.1Effects'
    } else {
        $OutputDirectory = Join-Path $repoRoot "DefaultContent/$Platform/effects"
    }
}
$profiles = @{ DesktopGL = 'OpenGL'; DesktopVK = 'Vulkan'; WindowsDX12 = 'DirectX_12' }
$sourceRoot = Join-Path $PSScriptRoot 'effects'
Push-Location $repoRoot
try {
    foreach ($source in Get-ChildItem -LiteralPath $sourceRoot -Filter '*.fx' -Recurse) {
        $relative = [IO.Path]::GetRelativePath($sourceRoot, $source.FullName)
        $output = Join-Path $OutputDirectory ([IO.Path]::ChangeExtension($relative, '.mgfxo'))
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $output) | Out-Null
        $compilerArgs = @($source.FullName, $output, "/Profile:$($profiles[$Platform])")
        if ($Platform -ne 'DesktopGL') { $compilerArgs += '/Defines:NEZ_NATIVE' }
        & dotnet tool run mgfxc -- @compilerArgs
        if ($LASTEXITCODE -ne 0) { throw "Shader compilation failed: $relative ($Platform)" }
    }
} finally {
    Pop-Location
}
