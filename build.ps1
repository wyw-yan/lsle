$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$wpf = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF'
$refs = @(
  "$wpf\PresentationFramework.dll",
  "$wpf\PresentationCore.dll",
  "$wpf\WindowsBase.dll",
  'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Xaml.dll',
  'System.dll',
  'System.Core.dll',
  'System.Drawing.dll',
  'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Web.Extensions.dll',
  'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Runtime.dll',
  'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Runtime.WindowsRuntime.dll',
  'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Runtime.InteropServices.WindowsRuntime.dll',
  'C:\Windows\System32\WinMetadata\Windows.Foundation.winmd',
  'C:\Windows\System32\WinMetadata\Windows.ApplicationModel.winmd',
  'C:\Windows\System32\WinMetadata\Windows.System.winmd',
  'C:\Windows\System32\WinMetadata\Windows.UI.winmd',
  'C:\Windows\System32\WinMetadata\Windows.Devices.winmd',
  'C:\Windows\System32\WinMetadata\Windows.Media.winmd',
  'C:\Windows\System32\WinMetadata\Windows.Storage.winmd'
)
$cscArgs = @('/nologo','/utf8output','/target:winexe','/platform:x64','/optimize+')
$cscArgs += ('/out:' + (Join-Path $root 'lsle.exe'))
$cscArgs += ('/win32icon:' + (Join-Path $root 'lsle.ico'))
$cscArgs += ('/win32manifest:' + (Join-Path $root 'app.manifest'))
foreach ($r in $refs) { $cscArgs += ('/r:' + $r) }
$cscArgs += (Join-Path $root 'lsle.cs')
& $csc $cscArgs
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Get-Item (Join-Path $root 'lsle.exe') | Select-Object FullName,Length,LastWriteTime | Format-List
