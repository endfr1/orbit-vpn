$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$net="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$refs=@('/r:System.Runtime.Serialization.dll','/r:System.ServiceProcess.dll',"/r:$net\WPF\PresentationFramework.dll","/r:$net\WPF\PresentationCore.dll","/r:$net\WPF\WindowsBase.dll","/r:$net\System.Xaml.dll")
New-Item -Type Directory -Force dist | Out-Null
& "$net\csc.exe" /nologo /codepage:65001 /platform:x64 /resource:Main.xaml /win32icon:Orbit.ico @refs /out:dist\Check.exe Orbit.cs Shell.cs
if($LASTEXITCODE){throw 'Test build failed'}
& .\dist\Check.exe --test
if($LASTEXITCODE){throw 'Tests failed'}
& "$net\csc.exe" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /win32manifest:app.manifest /resource:Main.xaml /win32icon:Orbit.ico @refs /out:dist\OrbitWireGuard.exe Orbit.cs Shell.cs
if($LASTEXITCODE){throw 'Build failed'}
& "$net\csc.exe" /nologo /codepage:65001 /platform:x64 /resource:Main.xaml /win32icon:Orbit.ico @refs /define:CHECK /out:dist\TestAuto.exe Auto.cs Shell.cs
if($LASTEXITCODE){throw 'Build failed'}
& .\dist\TestAuto.exe --test
if($LASTEXITCODE){throw 'Auto tests failed'}
& "$net\csc.exe" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /resource:Main.xaml /win32icon:Orbit.ico @refs /out:dist\OrbitVPN.exe Auto.cs Shell.cs
if($LASTEXITCODE){throw 'Auto build failed'}
Copy-Item VPN.html,VPN-en.html,Orbit.ico dist -Force
Compress-Archive -Force -Path dist\OrbitVPN.exe,dist\OrbitWireGuard.exe,dist\VPN.html,dist\VPN-en.html,dist\Orbit.ico,README.md,Start.cmd,preview.png -DestinationPath OrbitVPN-Windows-x64.zip




