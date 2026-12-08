# Gera dist\NerdKeys-Setup.zip (o arquivo da release no GitHub):
#   Setup.exe, LICENSE, README.md, installer\*, tools\*, publish\win-x64\NerdKeys.exe
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $MyInvocation.MyCommand.Path
& (Join-Path $repo 'build-release.ps1') | Out-Null
& (Join-Path $repo 'build-setup.ps1') | Out-Null
& (Join-Path $repo 'build-layouts.ps1')

$pay = Join-Path $repo 'dist\payload'
if (Test-Path $pay) { Remove-Item $pay -Recurse -Force }
New-Item -ItemType Directory -Force "$pay\installer", "$pay\tools\hid-probe", "$pay\publish\win-x64" | Out-Null
Copy-Item "$repo\publish\Setup.exe", "$repo\LICENSE", "$repo\README.md" $pay
Copy-Item "$repo\installer\*.ps1" "$pay\installer"
Copy-Item "$repo\tools\verify-nodriver.ps1" "$pay\tools"
Copy-Item "$repo\tools\hid-probe\patch-fn-lock.ps1" "$pay\tools\hid-probe"
Copy-Item "$repo\publish\win-x64\NerdKeys.exe" "$pay\publish\win-x64"
# Layouts de teclado do Mac (DLLs compiladas por build-layouts.ps1)
New-Item -ItemType Directory -Force "$pay\layouts\x64", "$pay\layouts\wow64" | Out-Null
Copy-Item "$repo\layouts\bin\x64\*.dll" "$pay\layouts\x64"
Copy-Item "$repo\layouts\bin\wow64\*.dll" "$pay\layouts\wow64"
Copy-Item "$repo\layouts\layouts.json" "$pay\layouts"

$zip = Join-Path $repo 'dist\NerdKeys-Setup.zip'
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path "$pay\*" -DestinationPath $zip
Get-ChildItem $pay -Recurse -File | ForEach-Object { $_.FullName.Substring($pay.Length + 1) }
"zip $((Get-Item $zip).Length) bytes  sha256 $((Get-FileHash $zip).Hash)"
