#!/usr/bin/env bash
set -euo pipefail
umask 077
version=v1.0.0
case "$(uname -s)-$(uname -m)" in
    Linux-x86_64) rid=linux-x64; hash=09915490f153a2553ac618eb9c2da4d07e32f17b1b5335dd273438884a76184a ;;
    Darwin-arm64) rid=osx-arm64; hash=a2124d72ef924c9cffb9369c11be96f7bc7a1f3d305fceba1e62febe6c47eb73 ;;
    Darwin-x86_64) rid=osx-x64; hash=7610f7860488bef6f232b9909b82c05ff3f361977609ee13ffbb6f99b3ffffe0 ;;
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
