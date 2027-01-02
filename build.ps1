param([switch]$Test,[switch]$Screenshots,[switch]$NoAssets,[switch]$Installer,[string]$IsccPath)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
 if($Installer){
  if($NoAssets){throw 'The release installer requires the embedded classic artwork.'}
  if(!$IsccPath){
   $compiler=Get-Command ISCC.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
   if($compiler){$IsccPath=$compiler.Source}
   else{
    $IsccPath=@((Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),(Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe')) |
      Where-Object {Test-Path -LiteralPath $_ -PathType Leaf} | Select-Object -First 1
   }
  }
  if(!$IsccPath -or !(Test-Path -LiteralPath $IsccPath -PathType Leaf)){throw 'Install Inno Setup 6.7.4 or provide -IsccPath.'}
 }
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
 if($Installer){
  & $IsccPath (Join-Path $PSScriptRoot 'installer\VivoTWS.iss')
  if($LASTEXITCODE){throw 'Installer compilation failed'}
  Get-FileHash -LiteralPath 'bin\VivoTWS-Setup.exe' -Algorithm SHA256
 }
}finally{Pop-Location}
