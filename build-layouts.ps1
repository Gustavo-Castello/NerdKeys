# Compila os layouts de teclado do Mac (layouts\src\*.c, gerados por layouts\generate.py)
# em DLLs: layouts\bin\x64 (System32) e layouts\bin\wow64 (SysWOW64, para apps de 32 bits).
# Precisa do Visual Studio (ou Build Tools) com o C++ e o SDK do Windows (o kbd.h vem do SDK).
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $MyInvocation.MyCommand.Path
$src  = Join-Path $repo 'layouts\src'
$bin  = Join-Path $repo 'layouts\bin'

$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
if (-not (Test-Path $vswhere)) { throw 'vswhere.exe not found (Visual Studio is required to build the layouts).' }
$vs = & $vswhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if (-not $vs) { throw 'Visual Studio with the C++ tools was not found.' }
$vcvars = Join-Path $vs 'VC\Auxiliary\Build\vcvarsall.bat'

# wow64: DLL de 32 bits com ponteiros de 64 bits nas tabelas (BUILD_WOW6432), como o
# Windows espera em SysWOW64.
$targets = @(
    @{ Name = 'x64';   Arch = 'x64'; Defs = '' },
    @{ Name = 'wow64'; Arch = 'x86'; Defs = '/DBUILD_WOW6432' }
)

foreach ($t in $targets) {
    $out = Join-Path $bin $t.Name
    $obj = Join-Path $out 'obj'
    New-Item -ItemType Directory -Force $obj | Out-Null
    # Um único .cmd por arquitetura (vcvarsall roda só uma vez; são ~140 layouts).
    $lines = @('@echo off', "call `"$vcvars`" $($t.Arch) >nul || exit /b 1")
    foreach ($c in Get-ChildItem $src -Filter *.c) {
        $name = $c.BaseName
        $rc = Join-Path $src "$name.rc"
        $lines += "cl /nologo /c /O1 /GS- /Zl /W3 /utf-8 /D_WINDOWS $($t.Defs) /Fo`"$obj\$name.obj`" `"$($c.FullName)`" || (echo FAIL $name & exit /b 1)"
        $lines += "rc /nologo /fo `"$obj\$name.res`" `"$rc`" || (echo FAIL $name & exit /b 1)"
        $lines += "link /nologo /DLL /NOENTRY /NODEFAULTLIB /SUBSYSTEM:NATIVE /MERGE:.rdata=.data /MERGE:.bss=.data /MERGE:.edata=.data /RELEASE /OUT:`"$out\$name.dll`" `"$obj\$name.obj`" `"$obj\$name.res`" || (echo FAIL $name & exit /b 1)"
    }
    $script = Join-Path $obj 'build.cmd'
    Set-Content $script $lines -Encoding Ascii
    cmd /c "`"$script`""
    if ($LASTEXITCODE -ne 0) { throw "Build of the layouts ($($t.Name)) failed." }
    Write-Host "OK $($t.Name): $((Get-ChildItem $out -Filter *.dll).Count) layouts"
    Remove-Item $obj -Recurse -Force
}
