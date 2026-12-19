#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
temp=$(mktemp -d /tmp/astrarpc.XXXXXXXX)
trap 'rm -rf -- "$temp"' EXIT
export HOME="$temp/home" XDG_RUNTIME_DIR="$temp/run" XDG_CONFIG_HOME="$temp/home/.config"
export XDG_DATA_HOME="$HOME/.local/share" CODEX_HOME="$HOME/.codex"
mkdir -p "$HOME/.claude" "$XDG_RUNTIME_DIR" "$CODEX_HOME/sessions"
echo '{}' > "$HOME/.claude/settings.json"
bash install.sh --no-start
app="$HOME/.local/bin/astrarpc"
grep -q statusLine "$HOME/.claude/settings.json"
"$app" --set project off
"$app" --set both on
"$app" --set limit off
cp "$HOME/.claude/settings.json" "$temp/claude-before.json"
bash install.sh --no-start
cmp "$HOME/.claude/settings.json" "$temp/claude-before.json"
"$app" --status | grep '"Limit": false'
"$app" --set limit on
"$app" --status
test -x "$app"
if [[ $(uname -s) == Darwin ]]; then
    plist="$HOME/Library/LaunchAgents/io.github.dzuulkakulka.astrarpc.plist"
    plutil -lint "$plist"
    [[ $(plutil -extract ProgramArguments.0 raw "$plist") == "$app" ]]
    [[ $(plutil -extract ProgramArguments.1 raw "$plist") == --run ]]
    export TMPDIR="$XDG_RUNTIME_DIR/"
    unset XDG_RUNTIME_DIR
else
    unit="$XDG_CONFIG_HOME/systemd/user/astrarpc.service"
    test -f "$unit"
    # Verify the installed unit without requiring a logged-in user manager in CI.
    sed "s|%h|$HOME|g" "$unit" > "$temp/astrarpc.service"
    systemd-analyze verify "$temp/astrarpc.service"
fi
cp /bin/sleep "$temp/codex"
python3 linux/test_ipc.py "$temp/codex" "$app"
