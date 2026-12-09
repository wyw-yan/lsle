param([switch]$NoStart)

$ErrorActionPreference = 'Stop'
$source = $PSScriptRoot
$dest = Join-Path $env:LOCALAPPDATA 'lsle'
$exe = Join-Path $dest 'lsle.exe'
$old = Join-Path $env:LOCALAPPDATA 'DeepSeekIsland'

Write-Host "安装目录: $dest" -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path $dest | Out-Null

Get-Process lsle, DeepSeekIsland -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 400

Copy-Item (Join-Path $source 'lsle.exe') $exe -Force
Copy-Item (Join-Path $source 'lsle.ini') (Join-Path $dest 'lsle.ini') -Force
Copy-Item (Join-Path $source 'start-lsle.cmd') (Join-Path $dest 'start-lsle.cmd') -Force
Copy-Item (Join-Path $source 'uninstall.ps1') (Join-Path $dest 'uninstall.ps1') -Force
Copy-Item (Join-Path $source 'README.md') (Join-Path $dest 'README.md') -Force

$ws = New-Object -ComObject WScript.Shell

$startup = [Environment]::GetFolderPath('Startup')
$programs = [Environment]::GetFolderPath('Programs')
Remove-Item (Join-Path $startup 'DeepSeek Island.lnk') -Force -ErrorAction SilentlyContinue
Remove-Item (Join-Path $startup 'Isle岛.lnk') -Force -ErrorAction SilentlyContinue
Remove-Item (Join-Path $programs 'DeepSeek 灵动岛.lnk') -Force -ErrorAction SilentlyContinue
Remove-Item (Join-Path $programs 'Isle岛.lnk') -Force -ErrorAction SilentlyContinue
if ($old -ne $dest -and (Test-Path $old)) { Remove-Item $old -Recurse -Force -ErrorAction SilentlyContinue }

$startupLink = Join-Path $startup 'lsle岛.lnk'
$lnk = $ws.CreateShortcut($startupLink)
$lnk.TargetPath = $exe
$lnk.Arguments = ''
$lnk.WorkingDirectory = $dest
$lnk.IconLocation = $exe + ',0'
$lnk.Description = 'lsle岛：悬停查看运行中的应用，点击切换'
$lnk.Save()

$menuLink = Join-Path $programs 'lsle岛.lnk'
$lnk2 = $ws.CreateShortcut($menuLink)
$lnk2.TargetPath = $exe
$lnk2.WorkingDirectory = $dest
$lnk2.IconLocation = $exe + ',0'
$lnk2.Description = '手动启动 lsle岛'
$lnk2.Save()

Write-Host "已安装: $exe" -ForegroundColor Green
Write-Host "开机自启: $startupLink" -ForegroundColor Green
Write-Host "开始菜单: $menuLink" -ForegroundColor Green
Write-Host "登录后 lsle岛会自己出现在屏幕顶部。" -ForegroundColor DarkGray

if (-not $NoStart) {
    Start-Process -FilePath $exe
    Write-Host "lsle岛已启动。" -ForegroundColor Green
}
