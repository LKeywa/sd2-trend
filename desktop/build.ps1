$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Path build -Force | Out-Null
$csc="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /target:winexe /platform:x64 /codepage:65001 /optimize+ /out:build\SD2Trend.exe /r:System.Drawing.dll /r:System.Windows.Forms.dll App.cs Metrics.cs Link.cs
if($LASTEXITCODE -ne 0){throw 'Build failed'}
$p=Start-Process -FilePath (Resolve-Path build\SD2Trend.exe).Path -ArgumentList '--self-test' -PassThru -Wait -WindowStyle Hidden
if($p.ExitCode -ne 0){throw "Self-test failed: $($p.ExitCode)"}
'SD2Trend x64 self-test passed'
