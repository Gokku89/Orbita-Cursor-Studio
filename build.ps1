Set-Location $PSScriptRoot
$fx='C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
& "$fx\csc.exe" /nologo /target:winexe /platform:anycpu /optimize+ /win32manifest:app.manifest /out:Orbita.exe /r:System.IO.Compression.dll /r:System.Windows.Forms.dll /r:"$fx\WPF\PresentationCore.dll" /r:"$fx\WPF\PresentationFramework.dll" /r:"$fx\WPF\WindowsBase.dll" /r:System.Xaml.dll Orbita.cs


if ($LASTEXITCODE -ne 0) { throw "Compilation failed" }
