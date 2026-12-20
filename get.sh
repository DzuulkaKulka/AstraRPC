#!/usr/bin/env bash
set -euo pipefail
umask 077
version=v1.1.0
case "$(uname -s)-$(uname -m)" in
    Linux-x86_64) rid=linux-x64; hash=199fee07fa12f5871d46d9814b402c050f9e313dbe010d0102acd676531be954 ;;
    Darwin-arm64) rid=osx-arm64; hash=66d33afbc15449de97d4d443bb341e8ae86bd662d844010b4e0c2e618fb0a896 ;;
    Darwin-x86_64) rid=osx-x64; hash=9af87c0281ea83e41351ba7116e648b84c4abe76c0afc0da6186502814c3e795 ;;
    *) echo 'Supported builds: Linux x64 and macOS Intel or Apple Silicon.' >&2; exit 1 ;;
esac
[[ $EUID -ne 0 ]] || { echo 'Run without sudo.' >&2; exit 1; }
tmp=$(mktemp -d)
trap 'rm -rf -- "$tmp"' EXIT
cd "$tmp"
file="AstraRPC-$rid.tar.gz"
echo "Downloading AstraRPC $version for $rid..."
curl -fLsS --proto '=https' --proto-redir '=https' "https://github.com/DzuulkaKulka/AstraRPC/releases/download/$version/$file" -o "$file"
if command -v sha256sum >/dev/null; then
    actual=$(sha256sum "$file")
else
    actual=$(shasum -a 256 "$file")
fi
[[ ${actual%% *} == "$hash" ]] || { echo 'SHA-256 verification failed. Nothing was installed.' >&2; exit 1; }
tar -xzf "$file"
bash install.sh "$@"
