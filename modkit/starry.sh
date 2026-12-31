#!/usr/bin/env bash
# The same as starry.ps1, for Linux and macOS. macOS still ships Bash 3.2, so nothing newer is used.
set -u

usage() {
    cat <<'TEXT'
Makes and tests StarryLoader mods for Fractal Space.

  bash starry.sh setup           Makes or updates the modded game on your phone, and prepares this computer.
                                 Run it again after a game update.
  bash starry.sh new MyMod       Makes a mod project in the current folder.
  bash starry.sh deploy MyMod    Builds a mod, sends it to the phone, restarts the game and shows the log.
  bash starry.sh log             Shows the log. Ctrl+C ends it.
  bash starry.sh safe            Starts the game once without mods.

  --edition Free|HD   Needed for setup if both are on the phone. The other commands use the edition of the last setup.
  --device NAME       The phone's name in "adb devices". Only needed if more than one is connected.
  --author NAME       Your name, for new.
TEXT
}

kit=$(cd "$(dirname "$0")" && pwd)
# The user's own files: the signing key, the game and what is generated from it.
files=$HOME/.starryloader
props=$files/StarryMod.props
temp_on_phone=/data/local/tmp/starryloader

color() {
    if [ -t 1 ]; then printf '\033[%sm%s\033[0m\n' "$1" "$2"; else printf '%s\n' "$2"; fi
}

fail() {
    color 31 "$1" >&2
    exit 1
}

# Programs report problems in their own way, so their output is only shown if they fail.
run() {
    local what=$1 output
    shift
    output=$("$@" 2>&1 </dev/null) || fail "$what failed.
$output"
    printf '%s\n' "$output"
}

# find_tool NAME ADVICE PLACE...
find_tool() {
    local name=$1 advice=$2 place
    shift 2
    if command -v "$name"; then return; fi
    for place in "$@"; do
        if [ -x "$place" ]; then
            printf '%s\n' "$place"
            return
        fi
    done
    fail "$name was not found. $advice"
}

find_dotnet() {
    dotnet=$(find_tool dotnet 'Install the .NET SDK, version 9 or later: https://dotnet.microsoft.com/download' \
        "$HOME/.dotnet/dotnet" /usr/local/share/dotnet/dotnet) || exit 1
}

phone() { run 'A command on the phone' "$adb" shell "$1"; }

connect_phone() {
    local phones
    adb=$(find_tool adb 'Install it with "brew install --cask android-platform-tools" on macOS, or the package "adb" or "android-tools" on Linux.' \
        "${ANDROID_HOME:-}/platform-tools/adb" "$HOME/Library/Android/sdk/platform-tools/adb" "$HOME/Android/Sdk/platform-tools/adb") || exit 1
    if [ -n "$device" ]; then export ANDROID_SERIAL=$device; fi
    phones=$(run 'Looking for the phone' "$adb" devices) || exit 1
    phones=$(printf '%s\n' "$phones" | grep "$(printf '\t')")
    if [ -n "${ANDROID_SERIAL:-}" ]; then
        phones=$(printf '%s\n' "$phones" | awk -F '\t' -v name="$ANDROID_SERIAL" '$1 == name')
    fi
    case $phones in
        '') fail 'No phone found. Turn on USB debugging in its developer options and connect it.' ;;
        *$'\n'*) fail "More than one phone is connected. Choose one with --device:
$phones" ;;
        *unauthorized*) fail 'Unlock the phone and allow USB debugging for this computer.' ;;
        *$'\t'device*) ;;
        *) fail "The phone is not ready: $phones" ;;
    esac
}

package_of() {
    case $1 in
        Free) echo com.hazegames.fractalspace ;;
        HD) echo com.hazegames.fractalspacetv ;;
    esac
}

# Prints nothing if the package is not installed.
installed_version() {
    local line
    line=$(phone "dumpsys package $1 | grep -m 1 versionCode= || true") || exit 1
    printf '%s\n' "$line" | sed -nE 's/.*versionCode=([0-9]+).*/\1/p'
}

setup_edition() {
    if [ -n "$edition" ]; then
        echo "$edition"
        return
    fi
    [ -f "$props" ] || fail 'Run "bash starry.sh setup" first.'
    sed -nE 's|.*<GameEdition[^>]*>([^<]*)<.*|\1|p' "$props"
}

game_folder() { echo "/sdcard/Android/data/$1/files/StarryLoader"; }

# On some phones a folder made from the PC belongs to adb, and the game can't look into it.
open_game_folder() { phone "find /sdcard/Android/data/$1 -type d -user shell -exec chmod a+rwx {} +" >/dev/null; }

copy_package() {
    local chosen copy version
    chosen=$(setup_edition) || exit 1
    copy=$(package_of "$chosen").starry.dev
    version=$(installed_version "$copy") || exit 1
    [ -n "$version" ] || fail 'The modded game is not on this phone. Run "bash starry.sh setup" first.'
    echo "$copy"
}

show_log() {
    local line pattern='^[^ ]+ ([^ ]+)\.[0-9]+ ([A-Z])/[^(]+\( *[0-9]+\): ?(.*)$'
    "$adb" logcat -v time "$@" StarryLoader:I AndroidRuntime:E libc:F '*:S' | while IFS= read -r line; do
        [[ $line =~ $pattern ]] || continue
        line="${BASH_REMATCH[1]}  ${BASH_REMATCH[3]}"
        case ${BASH_REMATCH[2]} in
            W) color 33 "$line" ;;
            E | F) color 31 "$line" ;;
            *) printf '%s\n' "$line" ;;
        esac
    done
}

has_marker() { [ -f "$1/source.txt" ] && [ "$(cat "$1/source.txt")" = "$2" ]; }

# Work goes into a new folder that replaces the old one at the end, so stopping halfway breaks nothing.
begin_folder() { rm -rf "$1.new" && mkdir -p "$1.new"; }

finish_folder() { printf '%s' "$2" >"$1.new/source.txt" && rm -rf "$1" && mv "$1.new" "$1"; }

select_edition() {
    local free hd
    if [ -n "$edition" ]; then
        free=$(installed_version "$(package_of "$edition")") || exit 1
        [ -n "$free" ] || fail "The $edition edition of Fractal Space is not on this phone."
        echo "$edition"
        return
    fi
    free=$(installed_version "$(package_of Free)") || exit 1
    hd=$(installed_version "$(package_of HD)") || exit 1
    if [ -n "$free" ] && [ -n "$hd" ]; then
        fail 'Both editions are on this phone. Choose one with --edition Free or --edition HD.'
    fi
    [ -n "$free$hd" ] || fail 'Fractal Space is not on this phone. Install it from Google Play first.'
    if [ -n "$free" ]; then echo Free; else echo HD; fi
}

sha256() {
    local line
    if command -v sha256sum >/dev/null; then line=$(sha256sum <"$1"); else line=$(shasum -a 256 <"$1"); fi
    printf '%s\n' "${line%% *}"
}

# send WHAT FOLDER_ON_PHONE FILE...
send() {
    local what=$1 folder=$2 attempt count file names received
    shift 2
    # A bad USB connection can change a file on the way without adb noticing.
    for attempt in 1 2 3; do
        run "$what" "$adb" push "$@" "$folder/" >/dev/null || exit 1
        names=
        for file in "$@"; do names="$names '$folder/${file##*/}'"; done
        received=$(phone "sha256sum$names") || exit 1
        # Keeps only the damaged files for the next attempt.
        count=$#
        while [ "$count" -gt 0 ]; do
            file=$1
            shift
            case $received in
                *"$(sha256 "$file")  $folder/${file##*/}"*) ;;
                *) set -- "$@" "$file" ;;
            esac
            count=$((count - 1))
        done
        [ $# -gt 0 ] || return 0
    done
    fail "$what failed: files keep arriving damaged. Try another USB cable or port."
}

# install_copy FOLDER PACKAGE ONLY_CODE
install_copy() {
    local options='-r' session id apk name result
    set -- "$1" "$2" "$3" "$1"/*.apk
    if [ "$3" = yes ]; then
        # The other parts only hold the game's own files, which stay the same until the game is updated.
        options="-r -p $2"
        set -- "$1" "$2" "$3" "$1/base.apk" "$1"/split_config.arm64*.apk
    fi
    shift 3

    trap '"$adb" shell "rm -rf $temp_on_phone" >/dev/null 2>&1 </dev/null' EXIT
    phone "rm -rf $temp_on_phone; mkdir -p $temp_on_phone" >/dev/null || exit 1
    send 'Sending the game' "$temp_on_phone" "$@"
    session=$(phone "pm install-create $options") || exit 1
    id=$(printf '%s\n' "$session" | sed -nE 's/.*\[([0-9]+)\].*/\1/p')
    [ -n "$id" ] || fail "Android did not start the installation: $session"
    for apk in "$@"; do
        name=$(basename "$apk")
        phone "pm install-write -S $(wc -c <"$apk" | tr -d ' ') $id $name $temp_on_phone/$name" >/dev/null || exit 1
    done
    # Asks for the result instead of failing, because the reasons need explaining.
    result=$(phone "pm install-commit $id 2>&1 || true") || exit 1

    case $result in
        *Success*) ;;
        *UPDATE_INCOMPATIBLE* | *'signatures do not match'* | *'signatures are inconsistent'*)
            fail "The modded game on the phone was signed with another key, probably on another computer, so this one can't update it.
Either copy $files/key.p12 from that computer, or uninstall the modded game on the phone. Uninstalling deletes its progress and mods." ;;
        *USER_RESTRICTED* | *ABORTED*)
            fail 'The phone refused. Some phones ask first, and some need "Install via USB" turned on in the developer options.' ;;
        *) fail "Android did not install the game: $result" ;;
    esac
}

setup() {
    local java dotnet chosen game copy version mine apks paths path patched code generator source assemblies old only_code data escaped
    java=$(find_tool java 'Install Java 17 or later, for example from https://adoptium.net' "${JAVA_HOME:-}/bin/java") || exit 1
    # macOS has a java command that only says Java is missing.
    "$java" -version >/dev/null 2>&1 || fail 'Install Java 17 or later, for example from https://adoptium.net'
    find_dotnet
    connect_phone
    chosen=$(select_edition) || exit 1
    game=$(package_of "$chosen")
    copy=$game.starry.dev
    version=$(installed_version "$game") || exit 1
    mine=$files/$chosen
    mkdir -p "$mine" && chmod 700 "$files" || exit 1

    apks=$mine/game
    if ! has_marker "$apks" "$version"; then
        echo 'Copying the game from the phone'
        begin_folder "$apks" || exit 1
        paths=$(phone "pm path $game") || exit 1
        for path in $paths; do
            run 'Copying the game' "$adb" pull "${path#package:}" "$apks.new/" >/dev/null || exit 1
        done
        finish_folder "$apks" "$version" || exit 1
    fi

    echo 'Making the modded game'
    patched=$mine/patched
    code=$mine/code
    # Checks the game first and stops if this version isn't supported, before anything on the phone changes.
    run 'Making the modded game' "$java" -cp "$kit/patcher/*" starry.patcher.cli.MainKt "$apks" "$patched" "$files/key.p12" "$code" >/dev/null || exit 1

    generator=$kit/generator/StarryLoader.Generator.dll
    source="$version $(sha256 "$generator" | tr a-f A-F)"
    assemblies=$mine/assemblies
    if ! has_marker "$assemblies" "$source"; then
        echo 'Generating the assemblies for mods'
        begin_folder "$assemblies" || exit 1
        run 'Generating the assemblies' "$dotnet" "$generator" "$code" >/dev/null || exit 1
        mv "$code"/assemblies/* "$assemblies.new/" && finish_folder "$assemblies" "$source" || exit 1
    fi
    rm -rf "$code"

    echo 'Installing the modded game. Your phone may ask you to allow it.'
    old=$(installed_version "$copy") || exit 1
    only_code=no
    if [ "$old" = "$version" ]; then only_code=yes; fi
    install_copy "$patched" "$copy" "$only_code"
    rm -rf "$patched"

    data=$(game_folder "$copy")
    if [ "$(phone "cat $data/interop/source.txt 2>/dev/null || true")" != "$source" ]; then
        echo 'Sending the assemblies'
        phone "rm -rf $data/interop.new; mkdir -p $data/Mods $data/interop.new" >/dev/null || exit 1
        send 'Sending the assemblies' "$data/interop.new" "$assemblies"/*
        phone "rm -rf $data/interop && mv $data/interop.new $data/interop" >/dev/null || exit 1
    fi
    open_game_folder "$copy" || exit 1

    # Projects import this file, so that they contain no paths from this computer.
    escaped=$(printf '%s' "$kit" | sed 's/&/\&amp;/g; s/</\&lt;/g; s/>/\&gt;/g; s/"/\&quot;/g')
    cat >"$props" <<XML || exit 1
<Project>
  <PropertyGroup>
    <StarryHome>\$(MSBuildThisFileDirectory)</StarryHome>
    <GameEdition Condition="'\$(GameEdition)' == ''">$chosen</GameEdition>
  </PropertyGroup>
  <Import Project="$escaped/StarryMod.props" />
</Project>
XML
    run 'Adding the project template' "$dotnet" new install "$kit/template" --force >/dev/null || exit 1

    echo
    echo 'Done. Make a mod with "bash starry.sh new MyMod".'
    echo "Keep $files/key.p12. Without it, this computer can't update the modded game."
    if [ -n "$old" ] && [ "$old" != "$version" ]; then
        color 33 'The game changed. Rebuild your mods, then look for "was not applied" in the log: it names patches whose function is gone.'
    fi
}

new_mod() {
    local dotnet
    [[ $mod =~ ^[A-Za-z_][A-Za-z0-9_]*$ ]] || fail 'Give the mod a name made of letters and digits, for example: bash starry.sh new MyMod'
    [ -f "$props" ] || fail 'Run "bash starry.sh setup" first.'
    [ ! -e "$mod" ] || fail "$mod already exists."
    find_dotnet
    set -- new starrymod --name "$mod" --output "$mod"
    if [ -n "$author" ]; then set -- "$@" --modAuthor "$author"; fi
    run 'Making the project' "$dotnet" "$@" >/dev/null || exit 1
    echo "Made $mod. Send it to the phone with: bash starry.sh deploy $mod"
}

restart_with_log() {
    local now
    now=$(phone "date '+%m-%d %H:%M:%S.000'") || exit 1
    phone "am start -n $1/com.unity3d.player.UnityPlayerActivity" >/dev/null || exit 1
    echo 'Showing the log. Ctrl+C ends it, and the game keeps running.'
    show_log -T "$now"
}

deploy() {
    local dotnet project package chosen build failed dll data name library line
    project=${mod:-.}
    [ -e "$project" ] || fail "$project does not exist."
    if [ -d "$project" ]; then
        set -- "$project"/*.csproj
        [ -e "$1" ] || fail "$project contains no project."
        [ $# -eq 1 ] || fail "$project should contain one project, but has $#."
        project=$1
    fi
    find_dotnet
    connect_phone
    package=$(copy_package) || exit 1
    chosen=$(setup_edition) || exit 1

    echo "Building $(basename "$project" .csproj)"
    failed=no
    build=$("$dotnet" build "$project" -c Release --nologo -v q "-p:GameEdition=$chosen" 2>&1 </dev/null) || failed=yes
    printf '%s\n' "$build" | grep -E ': (warning|error) ' | sed -E 's/^ +//; s/ \[[^[]*\]$//' | sort -u | while IFS= read -r line; do
        case $line in
            *': error '*) color 31 "$line" ;;
            *) color 33 "$line" ;;
        esac
    done
    [ $failed = no ] || fail 'The mod was not built.'
    dll=$(run 'Finding the built mod' "$dotnet" msbuild "$project" -p:Configuration=Release "-p:GameEdition=$chosen" -getProperty:TargetPath) || exit 1

    data=$(game_folder "$package")
    name=$(basename "$dll" .dll)
    # Sending a mod means wanting to try it, even if it was off or crashed the game last time.
    phone "am force-stop $package; mkdir -p $data/Mods; rm -f $data/startup-crashes; [ ! -f $data/disabled-mods ] || sed -i '/^$name\$/d' $data/disabled-mods" >/dev/null || exit 1
    send 'Sending the mod' "$data/Mods" "$dll"
    for library in "$(dirname "$dll")"/*.dll; do
        [ "$library" != "$dll" ] || continue
        phone "mkdir -p $data/UserLibs" >/dev/null || exit 1
        send 'Sending a library' "$data/UserLibs" "$library"
    done
    open_game_folder "$package" || exit 1
    restart_with_log "$package"
}

current_log() {
    local package process
    connect_phone
    package=$(copy_package) || exit 1
    process=$(phone "pidof $package || true") || exit 1
    if [ -n "$process" ]; then
        show_log "--pid=${process%% *}"
    else
        echo 'The game is not running. This is the log of its last run:'
        phone "cat $(game_folder "$package")/Latest.log"
    fi
}

safe() {
    local package
    connect_phone
    package=$(copy_package) || exit 1
    phone "am force-stop $package; touch $(game_folder "$package")/without-mods-once" >/dev/null || exit 1
    restart_with_log "$package"
}

command= mod= edition= device= author=
while [ $# -gt 0 ]; do
    case $1 in
        --edition | --device | --author)
            [ $# -ge 2 ] || fail "$1 needs a value."
            case $1 in
                --edition)
                    case $2 in
                        [Ff]ree) edition=Free ;;
                        [Hh][Dd]) edition=HD ;;
                        *) fail 'The edition is Free or HD.' ;;
                    esac ;;
                --device) device=$2 ;;
                --author) author=$2 ;;
            esac
            shift ;;
        -h | --help) command=help ;;
        -*) fail "Unknown option $1. See: bash starry.sh help" ;;
        *)
            if [ -z "$command" ]; then command=$1
            elif [ -z "$mod" ]; then mod=$1
            else fail "Unexpected \"$1\"."
            fi ;;
    esac
    shift
done

case ${command:-help} in
    setup) setup ;;
    new) new_mod ;;
    deploy) deploy ;;
    log) current_log ;;
    safe) safe ;;
    help) usage ;;
    *) fail "Unknown command $command. See: bash starry.sh help" ;;
esac
