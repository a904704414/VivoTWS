param([switch]$Test,[switch]$Screenshots,[switch]$NoAssets)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
 $null=New-Item -ItemType Directory -Force bin
 $fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
 $facades=Join-Path ${env:ProgramFiles(x86)} 'Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8\Facades'
 $meta=Join-Path $env:WINDIR 'System32\WinMetadata'
 $refs=@('System.IO.Compression','System.Xaml','System.Windows.Forms','System.Drawing','System.Configuration')|ForEach-Object {"/r:$_.dll"}
 $refs+=@('Devices','Storage','Foundation','Networking')|ForEach-Object {"/r:$meta\Windows.$_.winmd"}
 $refs+=@('System.Runtime','System.Runtime.InteropServices.WindowsRuntime')|ForEach-Object {"/r:$facades\$_.dll"}
 $refs+=@('PresentationCore','PresentationFramework','WindowsBase')|ForEach-Object {"/r:$fx\WPF\$_.dll"}
 $refs+="/r:$fx\System.Runtime.WindowsRuntime.dll"
 if(!(Test-Path "$facades\System.Runtime.dll")){throw 'Install .NET Framework 4.8 Developer Pack first.'}
 if(!$NoAssets){
  $bundle=(Resolve-Path -LiteralPath 'assets/VivoTWS.assets.zip').Path
  if((Get-FileHash -LiteralPath $bundle -Algorithm SHA256).Hash -ne '5dd0110e1b6828d57b6a72d4b0c77724eb8466eb4a6d217570b80112cb4b9c0b'){throw 'Use the verified 45-image bundle only. Original ZIPs must be imported in the UI.'}
  $refs+="/resource:$bundle,classic"
 }
 & "$fx\csc.exe" /nologo /utf8output /optimize+ /nowarn:1701 /target:winexe /win32icon:src\App.ico /out:bin\VivoTWS.exe $refs src\*.cs
 if($LASTEXITCODE){throw 'Build failed'}
 if($Test){
  foreach($name in 'ProtocolTests','LidTests','TrayTests','PreferencesTests'){
   $entry=$name
   & "$fx\csc.exe" /nologo /utf8output /nowarn:1701 /target:exe "/main:$entry" "/out:bin\$name.exe" $refs src\*.cs "tests\$name.cs"
   if($LASTEXITCODE){throw "Cannot compile $name"}
   & ".\bin\$name.exe"
   if($LASTEXITCODE){throw "$name failed"}
  }
 }
 if($Screenshots){
  $proc=Start-Process .\bin\VivoTWS.exe -ArgumentList proof -WindowStyle Hidden -PassThru -Wait
  if($proc.ExitCode){throw 'Preview failed. Check bin/error.txt.'}
 }
}finally{Pop-Location}
