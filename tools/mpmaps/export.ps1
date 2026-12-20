param([ValidateRange(1,14)][int[]]$Mission = (1..14))

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot/../..").Path
$desktop = "$root/apps/OpenIGI.Desktop"
$build = "$root/bin/mpmaps-build"
$data = (New-Item -ItemType Directory -Force -Path "$root/bin/mpmaps-live").FullName
dotnet build $desktop -c Release -o $build
if ($LASTEXITCODE -ne 0) { throw 'Desktop build failed' }

foreach ($number in $Mission) {
    Write-Host "Exporting mission $number"
    $target = "$data/m$number"
    $arguments = @('-title', 'igi1', '-window', '-size', '640x480', '-mission', $number,
                   '-nosave', '-frames', '2000', '+mp_mapshot', ('"{0}"' -f $target))
    $started = [DateTime]::UtcNow
    $job = Start-Process -FilePath "$build/OpenIGI.Desktop.exe" -WorkingDirectory $build `
        -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
    if ($job.ExitCode -ne 0 -or !(Test-Path "$target.json") -or
        (Get-Item "$target.json").LastWriteTimeUtc -lt $started -or
        (Get-Content "$target.json" -Raw | ConvertFrom-Json).mission -ne "$number") {
        throw "Failed to export mission $number. Check the OpenIGI runtime log."
    }
}
