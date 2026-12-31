$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot\.."
try {
    $sdk=Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\makeappx.exe" |
        Sort-Object {[version]$_.Directory.Parent.Name} -Descending | Select-Object -First 1
    if(!$sdk){throw 'Install the Windows SDK with MakeAppx.'}
    [xml]$manifest=Get-Content Package\AppxManifest.xml -Raw
    $version=$manifest.Package.Identity.Version
    $out="dist\Ghost-AutoTyper-$version-x64.msix"
    $stage="build\msix-$([guid]::NewGuid())"
    New-Item -ItemType Directory -Force $stage,dist | Out-Null
    Copy-Item Package\AppxManifest.xml $stage
    Copy-Item Package\Assets "$stage\Assets" -Recurse
    Copy-Item Native\Ghost.exe "$stage\GhostAutoTyper.exe"
    & $sdk.FullName pack /d $stage /p $out /o
    if($LASTEXITCODE){throw 'MSIX packaging failed'}
    & $sdk.FullName unpack /p $out /d "$stage-check" /o
    if($LASTEXITCODE){throw 'MSIX extraction failed'}
    foreach($file in Get-ChildItem $stage -Recurse -File){
        $relative=$file.FullName.Substring((Resolve-Path $stage).Path.Length)
        if((Get-FileHash $file.FullName).Hash -ne (Get-FileHash "$stage-check$relative").Hash){throw "Mismatch $relative"}
    }
    Get-Item $out | Select-Object Name,Length
} finally {Pop-Location}
