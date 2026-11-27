$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$framework = Split-Path $compiler
if (!(Test-Path -LiteralPath $compiler)) { throw '.NET Framework 4.x is required (included in Windows 10/11).' }
New-Item -ItemType Directory -Force -Path "$PSScriptRoot\dist" | Out-Null
$references = @('System.dll','System.Core.dll','System.Xml.dll','System.Drawing.dll','System.Windows.Forms.dll','Microsoft.CSharp.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll','System.Xaml.dll')
$arguments = @('/nologo','/target:winexe','/optimize+','/platform:anycpu',"/win32manifest:$PSScriptRoot\src\app.manifest", "/out:$PSScriptRoot\dist\NovaDesktop.exe")
foreach ($reference in $references) { $arguments += "/reference:$(Join-Path $framework $reference)" }
$arguments += @(Get-ChildItem "$PSScriptRoot\src\*.cs" | ForEach-Object { $_.FullName })
& $compiler $arguments
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
Write-Host "Built $PSScriptRoot\dist\NovaDesktop.exe"
