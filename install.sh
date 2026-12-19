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
        *) echo "Użycie: bash install.sh [--skip-claude] [--no-start]" >&2; exit 2 ;;
    esac
done
[[ $(uname -s) == Linux && $EUID -ne 0 ]] || { echo "Uruchom na Linuksie bez sudo." >&2; exit 1; }
command -v dotnet >/dev/null && dotnet --list-sdks | grep '^10\.' >/dev/null || {
    echo 'Potrzebny jest .NET SDK 10. Sprawdź dotnet --list-sdks.' >&2; exit 1;
}
if [[ $start == yes ]]; then
    systemctl --user show-environment >/dev/null || {
        echo 'Brak sesji systemd użytkownika. Możesz użyć --no-start.' >&2; exit 1;
    }
fi
target="$HOME/.local/lib/astrarpc"
launcher="$HOME/.local/bin/astrarpc"
units="${XDG_CONFIG_HOME:-$HOME/.config}/systemd/user"
build=$(mktemp -d)
trap 'rm -rf -- "$build"' EXIT
dotnet publish linux/AstraRPC.Linux.csproj -c Release --no-self-contained -p:UseAppHost=false -o "$build"
dotnet "$build/astrarpc.dll" --test
mkdir -p "$target" "$(dirname "$launcher")" "$units"
for file in astrarpc.dll astrarpc.deps.json astrarpc.runtimeconfig.json; do
    install -m 600 "$build/$file" "$target/$file.new"
    mv -f "$target/$file.new" "$target/$file"
done
printf '#!/usr/bin/env bash\numask 077\nexec %q "$HOME/.local/lib/astrarpc/astrarpc.dll" "$@"\n' "$(type -P dotnet)" > "$build/launcher"
install -m 700 "$build/launcher" "$launcher"
install -m 600 linux/astrarpc.service "$units/astrarpc.service"
if [[ $claude == yes ]]; then "$launcher" --configure-claude; fi
if [[ $start == yes ]]; then
    systemctl --user daemon-reload
    systemctl --user enable astrarpc.service
    systemctl --user restart astrarpc.service
    systemctl --user is-active astrarpc.service
else
    echo "Uruchom ręcznie: ~/.local/bin/astrarpc --run"
fi
echo "Ustawienia i stan: ~/.local/bin/astrarpc --status"
