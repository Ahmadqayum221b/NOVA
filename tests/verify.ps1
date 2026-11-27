$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot
$executable = Join-Path $projectRoot 'dist\NovaDesktop.exe'
if (!(Test-Path -LiteralPath $executable)) { & (Join-Path $projectRoot 'build.ps1') }
foreach ($check in @(@('--self-test','test-output'),@('--ui-test','test-ui'))) {
    $testProcess = Start-Process -FilePath $executable -ArgumentList $check[0] -WindowStyle Hidden -Wait -PassThru
    $resultPath = Join-Path $projectRoot "dist\$($check[1])\results.txt"
    $result = Get-Content -LiteralPath $resultPath
    $result | Write-Output
    if ($testProcess.ExitCode -ne 0 -or ($result | Where-Object { $_ -notlike 'PASS *' })) { throw "Verification failed: $($check[0])" }
}
