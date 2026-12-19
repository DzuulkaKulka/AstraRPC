#!/usr/bin/env bash
set -euo pipefail
umask 077
cd -- "$(dirname -- "$0")"
start=yes
claude=yes
for arg in "$@"; do
    case "$arg" in
        --no-start) start=no ;;
        --skip-claude) claude=no ;;
        *) echo "Usage: bash install.sh [--skip-claude] [--no-start]" >&2; exit 2 ;;
    esac
done
os=$(uname -s)
[[ ($os == Linux || $os == Darwin) && $EUID -ne 0 ]] || { echo "Run on Linux or macOS without sudo." >&2; exit 1; }
[[ -x runtime/astrarpc ]] || (command -v dotnet >/dev/null && dotnet --list-sdks | grep '^10\.' >/dev/null) || {
    echo 'Source builds require .NET SDK 10. Use the prebuilt release for an installation without an SDK.' >&2; exit 1;
}
if [[ $start == yes && $os == Linux ]]; then
    systemctl --user show-environment >/dev/null || {
        echo 'No systemd user session. Use --no-start for manual startup.' >&2; exit 1;
    }
fi
target="$HOME/.local/lib/astrarpc"
launcher="$HOME/.local/bin/astrarpc"
units="${XDG_CONFIG_HOME:-$HOME/.config}/systemd/user"
if [[ $os == Darwin ]]; then
    units="$HOME/Library/LaunchAgents"
    label=io.github.dzuulkakulka.astrarpc
    domain="gui/$(id -u)"
    if [[ $start == yes ]]; then
        launchctl print "$domain" >/dev/null || { echo 'Run from a desktop session or use --no-start.' >&2; exit 1; }
    fi
fi
build=$(mktemp -d)
trap 'rm -rf -- "$build"' EXIT
mkdir -p "$target" "$(dirname "$launcher")" "$units"
if [[ -x runtime/astrarpc ]]; then
    runtime=$(mktemp -d "$target/runtime.XXXXXXXX")
    cp -R runtime/. "$runtime/"
    "$runtime/astrarpc" --test
    printf '#!/bin/bash\numask 077\nexec %q "$@"\n' "$runtime/astrarpc" > "$build/launcher"
else
    dotnet publish linux/AstraRPC.Linux.csproj -c Release --no-self-contained -p:UseAppHost=false -o "$build"
    dotnet "$build/astrarpc.dll" --test
    for file in astrarpc.dll astrarpc.deps.json astrarpc.runtimeconfig.json; do
        install -m 600 "$build/$file" "$target/$file.new"
        mv -f "$target/$file.new" "$target/$file"
    done
    printf '#!/bin/bash\numask 077\nexec %q "$HOME/.local/lib/astrarpc/astrarpc.dll" "$@"\n' "$(type -P dotnet)" > "$build/launcher"
fi
install -m 700 "$build/launcher" "$launcher"
if [[ $os == Darwin ]]; then
    plist="$build/$label.plist"
    plutil -create xml1 "$plist"
    plutil -insert Label -string "$label" "$plist"
    plutil -insert ProgramArguments -array "$plist"
    plutil -insert ProgramArguments.0 -string "$launcher" "$plist"
    plutil -insert ProgramArguments.1 -string "--run" "$plist"
    plutil -insert RunAtLoad -bool YES "$plist"
    plutil -insert KeepAlive -dictionary "$plist"
    plutil -insert KeepAlive.SuccessfulExit -bool NO "$plist"
    plutil -insert EnvironmentVariables -dictionary "$plist"
    plutil -insert EnvironmentVariables.TMPDIR -string "$(getconf DARWIN_USER_TEMP_DIR)" "$plist"
    plutil -lint "$plist"
    install -m 600 "$plist" "$units/$label.plist"
else
    install -m 600 linux/astrarpc.service "$units/astrarpc.service"
fi
if [[ $claude == yes ]]; then "$launcher" --configure-claude; fi
if [[ $start == yes ]]; then
    "$launcher" --prepare-setup
fi
if [[ $start == yes && $os == Darwin ]]; then
    if launchctl print "$domain/$label" >/dev/null 2>&1; then
        launchctl bootout "$domain/$label"
    fi
    launchctl enable "$domain/$label"
    launchctl bootstrap "$domain" "$units/$label.plist"
    launchctl print "$domain/$label" >/dev/null
elif [[ $start == yes ]]; then
    systemctl --user daemon-reload
    systemctl --user enable astrarpc.service
    systemctl --user restart astrarpc.service
    systemctl --user is-active astrarpc.service
else
    echo "Start manually: ~/.local/bin/astrarpc --run"
fi
echo "Open Activity studio again with ~/.local/bin/astrarpc --settings"
if [[ $start == yes ]]; then "$launcher" --settings; fi
