#requires -Version 5.1
<#
  install-layouts.ps1 - instala (ou remove, com -Uninstall) os layouts de teclado
  "estilo Mac" do NerdKeys. Precisa de administrador (roda dentro do instalador).

  Para cada layout:
    - copia a DLL de 64 bits para System32 e a de 32 bits (WOW64) para SysWOW64;
    - registra em HKLM\SYSTEM\CurrentControlSet\Control\Keyboard Layouts\<KLID>
      (Layout File, Layout Text, Layout Id unico).
  Uma DLL em uso (layout carregado) nao pode ser sobrescrita: ela e renomeada para
  .old (o Windows deixa) e a nova e copiada no lugar; as .old sao apagadas na proxima vez.

  Uso: install-layouts.ps1 -Source <pasta com x64\ e wow64\>
       install-layouts.ps1 -Uninstall
#>
param(
    [string]$Source,
    [switch]$Uninstall
)
$ErrorActionPreference = 'Stop'

# A lista vem de layouts.json (gerado por layouts/generate.py), na pasta -Source:
# os 3 layouts proprios do NerdKeys + todos os layouts do macOS (Unicode CLDR).
# KLIDs com "a" na frente sao os de layouts instalados por programas; os 4 ultimos
# digitos sao o idioma.
function Get-LayoutList([string]$dir) {
    $json = Join-Path $dir 'layouts.json'
    if (-not (Test-Path $json)) { throw "layouts.json not found in '$dir'." }
    $items = Get-Content $json -Raw -Encoding UTF8 | ConvertFrom-Json
    return @($items | ForEach-Object {
        @{ Klid = $_.klid.ToLowerInvariant(); Dll = $_.dll; Text = "$($_.text) (NerdKeys)" }
    })
}

$root    = 'HKLM:\SYSTEM\CurrentControlSet\Control\Keyboard Layouts'
$sys64   = Join-Path $env:SystemRoot 'System32'
$sysWow  = Join-Path $env:SystemRoot 'SysWOW64'

function Remove-OldCopies([string]$dir) {
    Get-ChildItem $dir -Filter 'kbdnk*.dll.old*' -ErrorAction SilentlyContinue |
        ForEach-Object { Remove-Item $_.FullName -Force -ErrorAction SilentlyContinue }
}

function Copy-Dll([string]$from, [string]$to) {
    if (Test-Path $to) {
        $same = (Get-FileHash $from).Hash -eq (Get-FileHash $to).Hash
        if ($same) { return }
        try { Copy-Item $from $to -Force; return } catch { }
        # Em uso: renomeia a antiga e copia a nova.
        $old = "$to.old$([DateTime]::UtcNow.Ticks)"
        Rename-Item $to (Split-Path $old -Leaf) -Force
    }
    Copy-Item $from $to -Force
}

function Get-UsedLayoutIds {
    $ids = @{}
    Get-ChildItem $root | ForEach-Object {
        $v = (Get-ItemProperty $_.PSPath -Name 'Layout Id' -ErrorAction SilentlyContinue).'Layout Id'
        if ($v) { $ids[$v.ToLowerInvariant()] = $_.PSChildName.ToLowerInvariant() }
    }
    return $ids
}

if ($Uninstall) {
    # Remove tudo o que aponta para uma DLL do NerdKeys (kbdnk*.dll), sem depender da lista.
    Get-ChildItem $root | ForEach-Object {
        $file = (Get-ItemProperty $_.PSPath -Name 'Layout File' -ErrorAction SilentlyContinue).'Layout File'
        if ($file -and $file -like 'kbdnk*.dll') { Remove-Item $_.PSPath -Recurse -Force -ErrorAction SilentlyContinue }
    }
    foreach ($dir in $sys64, $sysWow) {
        Get-ChildItem $dir -Filter 'kbdnk*.dll' -ErrorAction SilentlyContinue | ForEach-Object {
            try { Remove-Item $_.FullName -Force } catch {
                # Em uso: renomeia; some no proximo reinicio/instalacao.
                try { Rename-Item $_.FullName "$($_.Name).old$([DateTime]::UtcNow.Ticks)" -Force } catch { }
            }
        }
        Remove-OldCopies $dir
    }
    return
}

if (-not $Source -or -not (Test-Path (Join-Path $Source 'x64'))) {
    throw "Layouts not found in '$Source'."
}
$layouts = Get-LayoutList $Source

Remove-OldCopies $sys64
Remove-OldCopies $sysWow
foreach ($dll in ($layouts | ForEach-Object { $_.Dll } | Select-Object -Unique)) {
    Copy-Dll (Join-Path $Source "x64\$dll") (Join-Path $sys64 $dll)
    $wow = Join-Path $Source "wow64\$dll"
    if ((Test-Path $sysWow) -and (Test-Path $wow)) { Copy-Dll $wow (Join-Path $sysWow $dll) }
}

$used = Get-UsedLayoutIds
foreach ($l in $layouts) {
    $key = Join-Path $root $l.Klid
    if (-not (Test-Path $key)) { New-Item $key -Force | Out-Null }
    $id = (Get-ItemProperty $key -Name 'Layout Id' -ErrorAction SilentlyContinue).'Layout Id'
    if (-not $id -or ($used.ContainsKey($id.ToLowerInvariant()) -and $used[$id.ToLowerInvariant()] -ne $l.Klid)) {
        # Layout Id unico (o Windows usa no HKL: F0xx). Comeca alto para nao colidir.
        $n = 0xC0
        while ($used.ContainsKey(('{0:x4}' -f $n))) { $n++ }
        $id = '{0:x4}' -f $n
        $used[$id] = $l.Klid
    }
    Set-ItemProperty $key -Name 'Layout File' -Value $l.Dll -Type String
    Set-ItemProperty $key -Name 'Layout Text' -Value $l.Text -Type String
    Set-ItemProperty $key -Name 'Layout Id'   -Value $id     -Type String
}
