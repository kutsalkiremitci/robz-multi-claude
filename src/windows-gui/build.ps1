# Builds Robz-Multi-Claude.exe, the window over the multi-claude command:
#
#   powershell -ExecutionPolicy Bypass -File src\windows-gui\build.ps1 [-Out <path>]
#
# The command's own files (src\windows\*.ps1, *.cs) go inside the exe as resources, so the window can
# install them. The exe's icon is made here from assets\icon.png. Only the .NET Framework 4 compiler
# that every Windows 10 and 11 has is needed; nothing is downloaded.
param([string]$Out = (Join-Path $PSScriptRoot '..\..\dist\Robz-Multi-Claude.exe'))

$ErrorActionPreference = 'Stop'
$repo   = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$engine = Join-Path $repo 'src\windows'
$csc    = 'Framework64', 'Framework' | ForEach-Object { Join-Path $env:windir "Microsoft.NET\$_\v4.0.30319\csc.exe" } | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $csc) { throw 'the .NET Framework 4 compiler (csc.exe) was not found' }

$work = Join-Path ([IO.Path]::GetTempPath()) ('robz-gui-' + [guid]::NewGuid())
New-Item -ItemType Directory -Path $work | Out-Null
try {
    # A multi-size .ico, each size a PNG (Windows Vista and later read those).
    Add-Type -AssemblyName System.Drawing
    $source = [Drawing.Image]::FromFile((Join-Path $repo 'assets\icon.png'))
    $images = foreach ($size in 16, 24, 32, 48, 64, 256) {
        $bitmap = New-Object Drawing.Bitmap $size, $size
        $g = [Drawing.Graphics]::FromImage($bitmap)
        $g.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.DrawImage($source, 0, 0, $size, $size)
        $g.Dispose()
        $stream = New-Object IO.MemoryStream
        $bitmap.Save($stream, [Drawing.Imaging.ImageFormat]::Png)
        $bitmap.Dispose()
        , @($size, $stream.ToArray())
    }
    $source.Dispose()
    $ico = Join-Path $work 'app.ico'
    $writer = New-Object IO.BinaryWriter ([IO.File]::Create($ico))
    try {
        $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$images.Count)
        $offset = 6 + 16 * $images.Count
        foreach ($image in $images) {
            $side = if ($image[0] -ge 256) { 0 } else { $image[0] }
            $writer.Write([byte]$side); $writer.Write([byte]$side); $writer.Write([byte]0); $writer.Write([byte]0)
            $writer.Write([uint16]1); $writer.Write([uint16]32); $writer.Write([uint32]$image[1].Length); $writer.Write([uint32]$offset)
            $offset += $image[1].Length
        }
        foreach ($image in $images) { $writer.Write([byte[]]$image[1]) }
    } finally { $writer.Dispose() }

    $resources = Get-ChildItem -LiteralPath $engine -File | Where-Object { $_.Extension -in '.ps1', '.cs' } |
        ForEach-Object { "/resource:$($_.FullName),engine.$($_.Name)" }
    $outDir = Split-Path $Out
    if ($outDir) { New-Item -ItemType Directory -Path $outDir -Force | Out-Null }
    $output = & $csc /nologo /target:winexe /optimize+ /codepage:65001 "/win32icon:$ico" `
        /reference:System.Drawing.dll /reference:System.Windows.Forms.dll @resources "/out:$Out" `
        (Join-Path $PSScriptRoot 'Gui.cs') (Join-Path $engine 'MultiClaude.cs')
    if ($LASTEXITCODE -ne 0) { throw "csc.exe failed: $($output -join [Environment]::NewLine)" }
    Write-Host "Built $((Resolve-Path $Out).Path)"
} finally {
    Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue
}
