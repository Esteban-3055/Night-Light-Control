param([string]$OutputDirectory = 'dist')
$ErrorActionPreference = 'Stop'
$exe = (Resolve-Path -LiteralPath (Join-Path $OutputDirectory 'NightLightControl/NightLightControl.exe')).Path
$probe = New-Item -ItemType Directory -Path (Join-Path $OutputDirectory ('wpf-exit-' + [Guid]::NewGuid().ToString('N')))
$previousExtract = $env:DOTNET_BUNDLE_EXTRACT_BASE_DIR
$extract = Join-Path $probe.FullName 'extract'
$runtime = Join-Path $probe.FullName 'runtime'
$env:DOTNET_BUNDLE_EXTRACT_BASE_DIR = $extract
$process = $null
try {
    $process = Start-Process -FilePath $exe -ArgumentList ('--test-wpf-shutdown "' + $runtime + '"') -WindowStyle Hidden -PassThru
    $deadline = [Diagnostics.Stopwatch]::StartNew()
    while (!(Test-Path -LiteralPath (Join-Path $runtime 'ready'))) {
        if ($process.HasExited -or $deadline.Elapsed.TotalSeconds -gt 15) { throw 'WPF probe did not start.' }
        Start-Sleep -Milliseconds 50
    }
    $dll = @(Get-ChildItem -LiteralPath $extract -Recurse -File -Filter '*_cor3.dll')
    if ($dll.Count -ne 5) { throw 'Expected five WPF DLLs in the isolated bundle cache.' }
    foreach ($file in $dll) { Remove-Item -LiteralPath $file.FullName }
    New-Item -ItemType File -Path (Join-Path $runtime 'proceed') | Out-Null
    if (!$process.WaitForExit(15000) -or $process.ExitCode -ne 0) { throw 'WPF did not exit cleanly.' }
    if (@(Get-ChildItem -LiteralPath $extract -Recurse -File -Filter '*_cor3.dll').Count -ne 0 -or @(Get-ChildItem -LiteralPath $runtime -Recurse -File -Filter '*_cor3.dll').Count -ne 5) {
        throw 'The probe did not exercise the independent WPF runtime cache.'
    }
    Write-Output 'PASS: WPF pen event, rendering and clean exit without five temporary WPF libraries.'
}
finally {
    if ($process) {
        if (!$process.HasExited) { $process.Kill(); $process.WaitForExit(5000) | Out-Null }
        $process.Dispose()
    }
    $env:DOTNET_BUNDLE_EXTRACT_BASE_DIR = $previousExtract
    $parent = (Resolve-Path -LiteralPath $OutputDirectory).Path
    $target = (Resolve-Path -LiteralPath $probe.FullName).Path
    if ([IO.Path]::GetDirectoryName($target) -eq $parent -and [IO.Path]::GetFileName($target) -match '^wpf-exit-[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $target -Recurse -Force
    }
}
