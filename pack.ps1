#Requires -Version 7

<#
    Builds the mod into out/mods/CyrodiilCreative (the page, the client half and the server half) and, given a server,
    puts it into <server>/mods. A deployed server/config.json is kept.

    The server is -ServerDir, or OBLIVIONMP_SERVER, or the newest oblivion-server-* folder next to this script. With a
    server, its sdk/ folder must hold the SDK of the repository's .sdk/, which the mod compiles against.

      ./pack.ps1 -PackOnly       only build the mod into out/mods
      ./pack.ps1                 build and install into the server
      ./pack.ps1 -Test           run the tests first
      ./pack.ps1 -ServerDir D:\other-server
#>

param(
    [string] $Configuration = 'Release',
    [string] $ServerDir = $env:OBLIVIONMP_SERVER,
    [switch] $Test,
    [switch] $PackOnly
)

$ErrorActionPreference = 'Stop'

$modId = 'CyrodiilCreative'
$root = $PSScriptRoot
$outMods = Join-Path $root 'out/mods'
$out = Join-Path $outMods $modId
$publish = Join-Path $root 'out/publish/server'
$sdkFeed = Join-Path $root '.sdk'

function Write-Step([string] $text) { Write-Host "`n== $text" -ForegroundColor Cyan }

function Invoke-Checked([string] $what, [scriptblock] $command)
{
    & $command
    if ($LASTEXITCODE -ne 0) { throw "$what failed (exit code $LASTEXITCODE)." }
}

function Find-SdkVersion([string] $folder)
{
    $common = Get-ChildItem $folder -Filter 'ReadyM.SDK.Oblivion.Common.*.nupkg' -ErrorAction Ignore
    if ($common) { $common.BaseName -replace '^ReadyM\.SDK\.Oblivion\.Common\.', '' }
}

# Either OS's server: a Linux one can be packed for on Windows.
function Find-ServerBinary([string] $server)
{
    'server', 'server.exe' | ForEach-Object { Join-Path $server $_ } | Where-Object { Test-Path $_ -PathType Leaf } | Select-Object -First 1
}

function Find-NewestServer
{
    Get-ChildItem $root -Directory -Filter 'oblivion-server-*' |
        Where-Object { Find-ServerBinary $_.FullName } |
        Sort-Object { (Get-Item (Find-ServerBinary $_.FullName)).LastWriteTimeUtc } |
        Select-Object -Last 1 -ExpandProperty FullName
}

# The new mod is put together beside mods/, where the server does not look, with the deployed server/config.json
# copied in as it is, then swapped in whole. Until the swap the deployed folder stays as it was.
function Install-Mod([string] $from, [string] $mods, [string] $staging)
{
    $name = Split-Path $from -Leaf
    $target = Join-Path $mods $name
    $fresh = Join-Path $staging $name
    $previous = Join-Path $staging "$name.previous"
    if (Test-Path $previous)
    {
        throw "$previous is left by a deploy that stopped half way: it is the mod deployed before, with its server/config.json. Take what $target needs from it, delete it and deploy again."
    }

    if (Test-Path $fresh) { Remove-Item $fresh -Recurse -Force }
    New-Item -ItemType Directory -Force $staging | Out-Null
    Copy-Item $from $fresh -Recurse

    $config = Join-Path $target 'server/config.json'
    $kept = Test-Path $config
    if ($kept) { Copy-Item $config (Join-Path $fresh 'server/config.json') -Force }

    if (Test-Path $target) { Move-Item $target $previous }
    try
    {
        Move-Item $fresh $target
    }
    catch
    {
        if (Test-Path $previous) { Move-Item $previous $target }
        throw
    }

    if (Test-Path $previous) { Remove-Item $previous -Recurse -Force }
    if (-not (Get-ChildItem $staging -Force)) { Remove-Item $staging }
    if ($kept) { Write-Host "  $name/server/config.json kept" }
}

if (-not $ServerDir -and -not $PackOnly) { $ServerDir = Find-NewestServer }
if ($ServerDir)
{
    $ServerDir = (Resolve-Path $ServerDir).Path
    if (-not (Find-ServerBinary $ServerDir)) { throw "No OblivionMP server in $ServerDir (no server or server.exe)." }
    Write-Host "Server: $ServerDir" -ForegroundColor Green

    # A mod compiled against one SDK must not be deployed to a server built with another.
    $theirs = Find-SdkVersion (Join-Path $ServerDir 'sdk')
    $ours = Find-SdkVersion $sdkFeed
    if ($theirs -and $ours -ne $theirs)
    {
        throw "The server in $ServerDir is built with SDK $theirs and the repository's .sdk/ holds $($ours ?? 'none'). Use the server package of that SDK, or put the server's sdk/*.nupkg into .sdk/."
    }
}
elseif (-not $PackOnly)
{
    throw "No server to install into: unpack one as oblivion-server-* next to this script, give -ServerDir, or run with -PackOnly."
}

# The running server holds the mod's DLLs, and a half copied mod is worse than none.
if (-not $PackOnly)
{
    $running = Get-Process server -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith($ServerDir, [StringComparison]::OrdinalIgnoreCase) }
    if ($running) { throw "The server in $ServerDir is running (pid $($running.Id -join ', ')). Stop it first." }
}

Write-Step 'Page'
Push-Location (Join-Path $root 'ui')
try
{
    if (-not (Test-Path 'node_modules')) { Invoke-Checked 'npm ci' { npm ci --no-audit --no-fund } }
    if ($Test) { Invoke-Checked 'The page tests' { npx vitest run } }
    Invoke-Checked 'The page build' { npm run build }
}
finally { Pop-Location }

if ($Test)
{
    Write-Step 'Tests'
    Invoke-Checked 'The C# tests' { dotnet test (Join-Path $root 'tests/CyrodiilCreative.Tests') --nologo }
}

Write-Step "Mod into $out"
if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }
Invoke-Checked 'The server publish' { dotnet publish (Join-Path $root 'src/CyrodiilCreative.Server') -c $Configuration -o $publish --nologo }
Invoke-Checked 'The client build' { dotnet build (Join-Path $root 'src/CyrodiilCreative.Client') -c $Configuration --nologo }

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
$client = Join-Path $out 'client'
$server = Join-Path $out 'server'
New-Item -ItemType Directory -Force $client, $server | Out-Null

Copy-Item (Join-Path $root 'mod/manifest.json') $out

$clientBuild = Join-Path $root "src/CyrodiilCreative.Client/bin/$Configuration/net10.0"
Copy-Item (Join-Path $clientBuild 'CyrodiilCreative.Client.dll'), (Join-Path $clientBuild 'CyrodiilCreative.Common.dll') $client
Copy-Item (Join-Path $root 'ui/dist') (Join-Path $client 'web') -Recurse

# The SDK and what it is built on come with the server: a second copy in the mod's folder is one too many.
$withServer = 'ReadyM.*', 'OblivionMP.*', 'OblivionMp.*', 'Friflo.*', 'LiteNetLib*', 'DryIoc*', 'Serilog*', 'Superpower*', 'Microsoft.Extensions.*'
Get-ChildItem $publish -Filter '*.dll' |
    Where-Object { $name = $_.Name; -not ($withServer | Where-Object { $name -like $_ }) } |
    Copy-Item -Destination $server
Copy-Item (Join-Path $publish 'config.json') $server

# SQLite's own library. The server loads a mod's files from its server/ folder alone, so the library lies there beside
# the DLL that calls it, not under runtimes/ where a publish puts it. For a known server only its OS's library goes in
# (a Linux server warns about a Windows one it cannot read), otherwise both do.
$natives = 'win-x64/native/e_sqlite3.dll', 'linux-x64/native/libe_sqlite3.so'
if ($ServerDir)
{
    $isWindowsServer = (Find-ServerBinary $ServerDir) -like '*.exe'
    $natives = $natives | Where-Object { ($_ -like 'win-*') -eq $isWindowsServer }
}

foreach ($native in $natives)
{
    $file = Join-Path $publish "runtimes/$native"
    if (-not (Test-Path $file)) { throw "The publish holds no ${native}: the SQLite package's layout changed, and the mod would start without its store." }
    Copy-Item $file $server
}

if ($PackOnly)
{
    Write-Host "`nPacked: $out" -ForegroundColor Green
    return
}

$mods = Join-Path $ServerDir 'mods'
Write-Step "Mod into $mods"
Install-Mod $out $mods (Join-Path $ServerDir 'mods-staging')
Write-Host "`nReady: $(Join-Path $mods $modId)" -ForegroundColor Green
