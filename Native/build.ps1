$framework = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
Push-Location $PSScriptRoot
try {
    & "$framework\csc.exe" /nologo /platform:x64 /target:winexe /out:Ghost.exe /win32icon:..\Assets\Ghost-v2.ico /resource:Window.xaml,ui /reference:"$framework\WPF\WindowsBase.dll" /reference:"$framework\WPF\PresentationCore.dll" /reference:"$framework\WPF\PresentationFramework.dll" /reference:"$framework\System.Xaml.dll" Ghost.cs
    if ($LASTEXITCODE) { throw "Compilation failed" }
} finally { Pop-Location }
