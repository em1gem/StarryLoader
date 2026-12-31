<#
.SYNOPSIS
Makes and tests StarryLoader mods for Fractal Space.

.DESCRIPTION
  .\starry.ps1 setup            Makes or updates the modded game on your phone, and prepares this PC. Run it again after a game update.
  .\starry.ps1 new MyMod        Makes a mod project in the current folder.
  .\starry.ps1 deploy MyMod     Builds a mod, sends it to the phone, restarts the game and shows the log.
  .\starry.ps1 log              Shows the log. Ctrl+C ends it.
  .\starry.ps1 safe             Starts the game once without mods.

.PARAMETER Edition
Free or HD. Needed for setup if both are on the phone. The other commands use the edition of the last setup.

.PARAMETER Device
The phone's name in "adb devices". Only needed if more than one is connected.
#>
param(
    [Parameter(Position = 0)] [ValidateSet('setup', 'new', 'deploy', 'log', 'safe', 'help')] [string] $Command = 'help',
    [Parameter(Position = 1)] [string] $Mod,
    [ValidateSet('Free', 'HD')] [string] $Edition,
    [string] $Device,
    [string] $Author
)

Set-StrictMode -Version 2
$ErrorActionPreference = 'Stop'

$Packages = @{ Free = 'com.hazegames.fractalspace'; HD = 'com.hazegames.fractalspacetv' }
# The user's own files: the signing key, the game and what is generated from it.
$Files = Join-Path $env:USERPROFILE '.starryloader'
$Props = Join-Path $Files 'StarryMod.props'
$TempOnPhone = '/data/local/tmp/starryloader'

# Problems the user can solve. Anything else keeps PowerShell's own message, which says where it happened.
class Problem : Exception { Problem([string] $message) : base($message) {} }

function Stop-With([string] $message) { throw [Problem]::new($message) }

function Find-Tool([string] $name, [string[]] $places, [string] $advice) {
    $found = Get-Command $name -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($found) { return $found.Source }
    foreach ($place in $places) {
        if ($place -and (Test-Path $place)) { return $place }
    }
    Stop-With "$name was not found. $advice"
}

# Programs report problems in their own way, so their output is only shown if they fail.
function Invoke-Tool([string] $what, [string] $program, [string[]] $arguments) {
    $ErrorActionPreference = 'Continue'
    $output = & $program @arguments 2>&1 | ForEach-Object { if ($_ -is [Management.Automation.ErrorRecord]) { "$($_.TargetObject)" } else { "$_" } }
    if ($LASTEXITCODE -ne 0) { Stop-With "$what failed.`n$($output -join "`n")" }
    $output
}

function Invoke-Adb([string] $what, [string[]] $arguments) { Invoke-Tool $what $script:Adb $arguments }

function Invoke-Phone([string] $command) { Invoke-Adb 'A command on the phone' @('shell', $command) }

function Send-Files([string] $what, [string[]] $files, [string] $folder) {
    $left = $files
    # A bad USB connection can change a file on the way without adb noticing.
    foreach ($attempt in 1..3) {
        Invoke-Adb $what (@('push') + $left + "$folder/") | Out-Null
        $names = $left | ForEach-Object { "'$folder/$(Split-Path $_ -Leaf)'" }
        $received = @{}
        foreach ($line in Invoke-Phone "sha256sum $names") {
            if ("$line" -match '^(\w{64})\s+.*/(.+)$') { $received[$Matches[2]] = $Matches[1] }
        }
        $left = @($left | Where-Object { $received[(Split-Path $_ -Leaf)] -ne (Get-FileHash $_ -Algorithm SHA256).Hash })
        if ($left.Count -eq 0) { return }
    }
    Stop-With "$what failed: files keep arriving damaged. Try another USB cable or port."
}

function Connect-Phone {
    $sdk = @($env:ANDROID_HOME, "$env:LOCALAPPDATA\Android\Sdk") | Where-Object { $_ } | ForEach-Object { "$_\platform-tools\adb.exe" }
    $script:Adb = Find-Tool 'adb.exe' $sdk 'Install it with: winget install Google.PlatformTools'
    if ($Device) {
        $env:ANDROID_SERIAL = $Device
    }
    $phones = @(Invoke-Adb 'Looking for the phone' @('devices') | Where-Object { $_ -match "`t" })
    if ($env:ANDROID_SERIAL) {
        $phones = @($phones | Where-Object { $_.StartsWith("$env:ANDROID_SERIAL`t") })
    }
    if ($phones.Count -eq 0) { Stop-With 'No phone found. Turn on USB debugging in its developer options and connect it.' }
    if ($phones.Count -gt 1) { Stop-With "More than one phone is connected. Choose one with -Device:`n$($phones -join "`n")" }
    if ($phones[0] -match 'unauthorized') { Stop-With 'Unlock the phone and allow USB debugging for this PC.' }
    if ($phones[0] -notmatch "`tdevice") { Stop-With "The phone is not ready: $($phones[0])" }
}

function Get-InstalledVersion([string] $package) {
    $line = Invoke-Phone "dumpsys package $package | grep -m 1 versionCode= || true"
    if ("$line" -match 'versionCode=(\d+)') { [int] $Matches[1] }
}

function Get-SetupEdition {
    if ($Edition) { return $Edition }
    if (-not (Test-Path $Props)) { Stop-With 'Run ".\starry.ps1 setup" first.' }
    ([xml] (Get-Content $Props -Raw)).SelectSingleNode('//GameEdition').InnerText
}

function Get-GameFolder([string] $package) { "/sdcard/Android/data/$package/files/StarryLoader" }

# On some phones a folder made from the PC belongs to adb, and the game can't look into it.
function Open-GameFolder([string] $package) {
    Invoke-Phone "find /sdcard/Android/data/$package -type d -user shell -exec chmod a+rwx {} +" | Out-Null
}

function Get-CopyPackage {
    $copy = $Packages[(Get-SetupEdition)] + '.starry.dev'
    if (-not (Get-InstalledVersion $copy)) { Stop-With "The modded game is not on this phone. Run `".\starry.ps1 setup`" first." }
    $copy
}

function Start-Game([string] $package) {
    Invoke-Phone "am start -n $package/com.unity3d.player.UnityPlayerActivity" | Out-Null
}

function Show-Log([string[]] $filter) {
    $ErrorActionPreference = 'Continue'
    & $script:Adb logcat -v time @filter StarryLoader:I AndroidRuntime:E libc:F '*:S' | ForEach-Object {
        if ($_ -match '^\S+ (\S+)\.\d+ ([A-Z])/[^(]+\( *\d+\): ?(.*)$') {
            $color = switch ($Matches[2]) { 'W' { 'Yellow' } { $_ -in 'E', 'F' } { 'Red' } default { 'Gray' } }
            Write-Host "$($Matches[1])  $($Matches[3])" -ForegroundColor $color
        }
    }
}

function Test-Marker([string] $folder, [string] $marker) {
    $file = Join-Path $folder 'source.txt'
    (Test-Path $file) -and (Get-Content $file -Raw).Trim() -eq $marker
}

# Work goes into a new folder that replaces the old one at the end, so stopping halfway breaks nothing.
function Update-Folder([string] $folder, [string] $marker, [scriptblock] $fill) {
    $new = "$folder.new"
    if (Test-Path $new) { Remove-Item $new -Recurse -Force }
    New-Item $new -ItemType Directory -Force | Out-Null
    & $fill $new
    [IO.File]::WriteAllText((Join-Path $new 'source.txt'), $marker)
    if (Test-Path $folder) { Remove-Item $folder -Recurse -Force }
    Move-Item $new $folder
}

function Select-Edition {
    if ($Edition) {
        if (-not (Get-InstalledVersion $Packages[$Edition])) { Stop-With "The $Edition edition of Fractal Space is not on this phone." }
        return $Edition
    }
    $installed = @($Packages.Keys | Where-Object { Get-InstalledVersion $Packages[$_] })
    if ($installed.Count -eq 0) { Stop-With 'Fractal Space is not on this phone. Install it from Google Play first.' }
    if ($installed.Count -gt 1) { Stop-With 'Both editions are on this phone. Choose one with -Edition Free or -Edition HD.' }
    $installed[0]
}

function Install-Copy([string] $folder, [string] $package, [bool] $onlyCode) {
    # The other parts only hold the game's own files, which stay the same until the game is updated.
    $apks = @(Get-ChildItem $folder -Filter *.apk | Where-Object { -not $onlyCode -or $_.Name -match '^base\.apk$|^split_config\.arm64' })
    Invoke-Phone "rm -rf $TempOnPhone; mkdir -p $TempOnPhone" | Out-Null
    try {
        Send-Files 'Sending the game' $apks.FullName $TempOnPhone
        $options = if ($onlyCode) { "-r -p $package" } else { '-r' }
        $session = "$(Invoke-Phone "pm install-create $options")"
        if ($session -notmatch '\[(\d+)\]') { Stop-With "Android did not start the installation: $session" }
        $id = $Matches[1]
        foreach ($apk in $apks) {
            Invoke-Phone "pm install-write -S $($apk.Length) $id $($apk.Name) $TempOnPhone/$($apk.Name)" | Out-Null
        }
        # Asks for the result instead of failing, because the reasons need explaining.
        $result = "$(Invoke-Phone "pm install-commit $id 2>&1 || true")"
    } finally {
        Invoke-Phone "rm -rf $TempOnPhone" | Out-Null
    }
    if ($result -match 'Success') { return }
    if ($result -match 'UPDATE_INCOMPATIBLE|signatures (do not match|are inconsistent)') {
        Stop-With @"
The modded game on the phone was signed with another key, probably on another PC, so this PC can't update it.
Either copy $Files\key.p12 from that PC, or uninstall the modded game on the phone. Uninstalling deletes its progress and mods.
"@
    }
    if ($result -match 'USER_RESTRICTED|ABORTED') {
        Stop-With 'The phone refused. Some phones ask first, and some need "Install via USB" turned on in the developer options.'
    }
    Stop-With "Android did not install the game: $result"
}

function Invoke-Setup {
    $java = Find-Tool 'java.exe' @("$env:JAVA_HOME\bin\java.exe") 'Install Java 17 or later, for example with: winget install Microsoft.OpenJDK.21'
    $dotnet = Find-Tool 'dotnet.exe' @() 'Install the .NET SDK, version 9 or later. Visual Studio 2022 brings it.'
    Connect-Phone
    $chosen = Select-Edition
    $game = $Packages[$chosen]
    $copy = "$game.starry.dev"
    $version = Get-InstalledVersion $game
    $mine = Join-Path $Files $chosen
    New-Item $mine -ItemType Directory -Force | Out-Null

    $apks = Join-Path $mine 'game'
    if (-not (Test-Marker $apks "$version")) {
        Write-Host 'Copying the game from the phone'
        Update-Folder $apks "$version" {
            param($folder)
            Invoke-Phone "pm path $game" | ForEach-Object {
                Invoke-Adb 'Copying the game' @('pull', ($_ -replace '^package:', ''), $folder) | Out-Null
            }
        }
    }

    Write-Host 'Making the modded game'
    $patched = Join-Path $mine 'patched'
    $code = Join-Path $mine 'code'
    # Checks the game first and stops if this version isn't supported, before anything on the phone changes.
    Invoke-Tool 'Making the modded game' $java @('-cp', "$PSScriptRoot\patcher\*", 'starry.patcher.cli.MainKt', $apks, $patched, "$Files\key.p12", $code) | Out-Null

    $generator = Join-Path $PSScriptRoot 'generator\StarryLoader.Generator.dll'
    $source = "$version $((Get-FileHash $generator).Hash)"
    $assemblies = Join-Path $mine 'assemblies'
    if (-not (Test-Marker $assemblies $source)) {
        Write-Host 'Generating the assemblies for mods'
        Update-Folder $assemblies $source {
            param($folder)
            Invoke-Tool 'Generating the assemblies' $dotnet @($generator, $code) | Out-Null
            Move-Item "$code\assemblies\*" $folder
        }
    }
    Remove-Item $code -Recurse -Force

    Write-Host 'Installing the modded game. Your phone may ask you to allow it.'
    $old = Get-InstalledVersion $copy
    Install-Copy $patched $copy ($old -eq $version)
    Remove-Item $patched -Recurse -Force

    $data = Get-GameFolder $copy
    if ("$(Invoke-Phone "cat $data/interop/source.txt 2>/dev/null || true")".Trim() -ne $source) {
        Write-Host 'Sending the assemblies'
        Invoke-Phone "rm -rf $data/interop.new; mkdir -p $data/Mods $data/interop.new" | Out-Null
        Send-Files 'Sending the assemblies' (Get-ChildItem $assemblies -File).FullName "$data/interop.new"
        Invoke-Phone "rm -rf $data/interop && mv $data/interop.new $data/interop" | Out-Null
    }
    Open-GameFolder $copy

    # Projects import this file, so that they contain no paths from this PC.
    [IO.File]::WriteAllText($Props, @"
<Project>
  <PropertyGroup>
    <StarryHome>`$(MSBuildThisFileDirectory)</StarryHome>
    <GameEdition Condition="'`$(GameEdition)' == ''">$chosen</GameEdition>
  </PropertyGroup>
  <Import Project="$([Security.SecurityElement]::Escape($PSScriptRoot))\StarryMod.props" />
</Project>
"@)
    Invoke-Tool 'Adding the project template' $dotnet @('new', 'install', "$PSScriptRoot\template", '--force') | Out-Null

    Write-Host ''
    Write-Host 'Done. Make a mod with ".\starry.ps1 new MyMod", or with "StarryLoader Mod" in Visual Studio.'
    Write-Host "Keep $Files\key.p12. Without it, this PC can't update the modded game."
    if ($old -and $old -ne $version) {
        Write-Host 'The game changed. Rebuild your mods, then look for "was not applied" in the log: it names patches whose function is gone.' -ForegroundColor Yellow
    }
}

function New-Mod {
    if ($Mod -notmatch '^[A-Za-z_][A-Za-z0-9_]*$') { Stop-With 'Give the mod a name made of letters and digits, for example: .\starry.ps1 new MyMod' }
    if (-not (Test-Path $Props)) { Stop-With 'Run ".\starry.ps1 setup" first.' }
    if (Test-Path $Mod) { Stop-With "$Mod already exists." }
    $dotnet = Find-Tool 'dotnet.exe' @() 'Install the .NET SDK.'
    $options = @('new', 'starrymod', '--name', $Mod, '--output', $Mod)
    if ($Author) { $options += @('--modAuthor', $Author) }
    Invoke-Tool 'Making the project' $dotnet $options | Out-Null
    Write-Host "Made $Mod. Send it to the phone with: .\starry.ps1 deploy $Mod"
}

function Send-Mod {
    $path = if ($Mod) { $Mod } else { '.' }
    if (-not (Test-Path $path)) { Stop-With "$path does not exist." }
    $projects = @(Get-Item $path | ForEach-Object { if ($_.PSIsContainer) { Get-ChildItem $_.FullName -Filter *.csproj } else { $_ } })
    if ($projects.Count -ne 1) { Stop-With "$path should contain one project, but has $($projects.Count)." }
    $project = $projects[0].FullName
    $dotnet = Find-Tool 'dotnet.exe' @() 'Install the .NET SDK.'
    Connect-Phone
    $package = Get-CopyPackage

    Write-Host "Building $($projects[0].BaseName)"
    $edition = "-p:GameEdition=$(Get-SetupEdition)"
    $ErrorActionPreference = 'Continue'
    $build = & $dotnet build $project -c Release --nologo -v q $edition 2>&1 | ForEach-Object { "$_" }
    $failed = $LASTEXITCODE -ne 0
    $ErrorActionPreference = 'Stop'
    $build | Where-Object { $_ -match ': (warning|error) ' } | ForEach-Object { ($_ -replace ' \[[^\[]*\]$', '').Trim() } | Sort-Object -Unique |
        ForEach-Object { Write-Host $_ -ForegroundColor $(if ($_ -match ': error ') { 'Red' } else { 'Yellow' }) }
    if ($failed) { Stop-With 'The mod was not built.' }
    $dll = "$(Invoke-Tool 'Finding the built mod' $dotnet @('msbuild', $project, '-p:Configuration=Release', $edition, '-getProperty:TargetPath'))".Trim()

    $data = Get-GameFolder $package
    $name = [IO.Path]::GetFileNameWithoutExtension($dll)
    # Sending a mod means wanting to try it, even if it was off or crashed the game last time.
    Invoke-Phone "am force-stop $package; mkdir -p $data/Mods; rm -f $data/startup-crashes; [ ! -f $data/disabled-mods ] || sed -i '/^$name`$/d' $data/disabled-mods" | Out-Null
    Send-Files 'Sending the mod' $dll "$data/Mods"
    $libraries = @(Get-ChildItem (Split-Path $dll) -Filter *.dll | Where-Object { $_.FullName -ne $dll })
    if ($libraries) {
        Invoke-Phone "mkdir -p $data/UserLibs" | Out-Null
        Send-Files 'Sending libraries' $libraries.FullName "$data/UserLibs"
    }
    Open-GameFolder $package
    Restart-WithLog $package
}

function Restart-WithLog([string] $package) {
    $now = "$(Invoke-Phone "date '+%m-%d %H:%M:%S.000'")".Trim()
    Start-Game $package
    Write-Host 'Showing the log. Ctrl+C ends it, and the game keeps running.'
    Show-Log @('-T', $now)
}

function Show-CurrentLog {
    Connect-Phone
    $package = Get-CopyPackage
    $process = "$(Invoke-Phone "pidof $package || true")".Trim()
    if ($process -match '^\d+') {
        Show-Log @("--pid=$($Matches[0])")
    } else {
        Write-Host 'The game is not running. This is the log of its last run:'
        Invoke-Phone "cat $(Get-GameFolder $package)/Latest.log" | Write-Host
    }
}

function Start-Safe {
    Connect-Phone
    $package = Get-CopyPackage
    Invoke-Phone "am force-stop $package; touch $(Get-GameFolder $package)/without-mods-once" | Out-Null
    Restart-WithLog $package
}

try {
    switch ($Command) {
        'setup' { Invoke-Setup }
        'new' { New-Mod }
        'deploy' { Send-Mod }
        'log' { Show-CurrentLog }
        'safe' { Start-Safe }
        'help' { Get-Help $PSCommandPath -Detailed }
    }
} catch [Problem] {
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
}
