#Requires -Version 7

<#
    Starts the packed mod (out/mods/CyrodiilCreative, from ./pack.ps1 -PackOnly) on a copy of a real server for some
    seconds and reads its log: the mod must say it is up, the island store must be on disk, and no line may be an
    error. It shows what no unit test can: that the server loads the mod's DLLs, its SQLite library and its config.

    A Linux server runs in Docker (the dotnet/aspnet image), a Windows one as it is.

      ./tools/smoke/run.ps1 -ServerDir <an unpacked oblivion-server-* folder>
#>

param(
    [Parameter(Mandatory)] [string] $ServerDir,
    [int] $Seconds = 25,
    [string] $Image = 'mcr.microsoft.com/dotnet/aspnet:10.0'
)

$ErrorActionPreference = 'Stop'

$modId = 'CyrodiilCreative'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$packed = Join-Path $root "out/mods/$modId"
if (-not (Test-Path $packed)) { throw "No packed mod in ${packed}: run ./pack.ps1 -PackOnly first." }

$ServerDir = (Resolve-Path $ServerDir).Path
$linux = Test-Path (Join-Path $ServerDir 'server') -PathType Leaf
if (-not $linux -and -not (Test-Path (Join-Path $ServerDir 'server.exe'))) { throw "No OblivionMP server in $ServerDir (no server or server.exe)." }

# A copy, so the run leaves nothing in the real server: no saves, no logs, no store.
$work = Join-Path ([IO.Path]::GetTempPath()) "cyrodiil-creative-smoke-$([Guid]::NewGuid().ToString('N'))"
$copy = Join-Path $work 'server'
New-Item -ItemType Directory -Force $work | Out-Null
try
{
    Copy-Item $ServerDir $copy -Recurse
    foreach ($left in 'saves', 'logs', 'creative') { Remove-Item (Join-Path $copy $left) -Recurse -Force -ErrorAction Ignore }
    Remove-Item (Join-Path $copy "mods/$modId") -Recurse -Force -ErrorAction Ignore
    Copy-Item $packed (Join-Path $copy 'mods') -Recurse

    # A server packed for both OSes carries both SQLite libraries: this one takes its own.
    Remove-Item (Join-Path $copy "mods/$modId/server/$($linux ? 'e_sqlite3.dll' : 'libe_sqlite3.so')") -ErrorAction Ignore

    $log = Join-Path $work 'run.log'
    if ($linux)
    {
        $name = "creative-smoke-$PID"
        # The clock ends the run: a server that does not stop when told is killed 5 seconds later.
        docker run --rm --name $name -v "${copy}:/srv" -w /srv $Image bash -c "chmod +x ./server; timeout -k 5 $Seconds ./server 2>&1" *> $log
    }
    else
    {
        $server = Start-Process (Join-Path $copy 'server.exe') -WorkingDirectory $copy -RedirectStandardOutput $log -RedirectStandardError "$log.err" -PassThru -NoNewWindow
        Start-Sleep -Seconds $Seconds
        if (-not $server.HasExited) { $server.Kill($true); $server.WaitForExit() }
    }

    # A Windows server writes its errors apart.
    $lines = @(Get-Content $log) + @(Get-Content "$log.err" -ErrorAction Ignore)
    $errors = @($lines | Where-Object { $_ -match ' (ERR|FTL)\]' -or $_ -match 'Unhandled exception' })
    $up = @($lines | Where-Object { $_ -match "\[$modId\] Server half up" })
    $store = Join-Path $copy 'creative/islands.sqlite'

    $problems = @()
    if ($errors) { $problems += "The server logged $($errors.Count) error line(s), the first: $($errors[0])" }
    if (-not $up) { $problems += 'The mod did not say its server half is up.' }
    if (-not (Test-Path $store)) { $problems += 'The island store was not made (creative/islands.sqlite).' }

    if ($problems)
    {
        Write-Host ($lines -join "`n")
        throw "The mod failed on the real server:`n  $($problems -join "`n  ")"
    }

    Write-Host $up[0]
    Write-Host "The mod starts on the server in $ServerDir with no error." -ForegroundColor Green

    # The server was stopped by the clock, which is how this run is meant to end.
    $global:LASTEXITCODE = 0
}
finally
{
    Remove-Item $work -Recurse -Force -ErrorAction Ignore
}
