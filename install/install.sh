#!/bin/sh
# Installs Terra Imperii for this user: curl -fsSL https://github.com/guplem/Terra-Imperii/releases/latest/download/install.sh | sh
set -eu
from="${TERRA_RELEASE_URL:-https://github.com/guplem/Terra-Imperii/releases/latest/download}"
root="${TERRA_INSTALL_DIR:-$HOME/.local/share/terra-imperii}"
zip=terra-imperii-linux-x64.zip
launcher=terra-imperii-launcher-linux-x64
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
mkdir -p "$root/versions"
echo "Downloading Terra Imperii..."
for name in SHA256SUMS "$zip" "$launcher"; do curl -fsSL "$from/$name" -o "$work/$name"; done
version="$(sed -n '1s/^# version \([0-9.]*\)$/\1/p' "$work/SHA256SUMS")"
[ -n "$version" ] || { echo "The release has no version." >&2; exit 1; }
for name in "$zip" "$launcher"; do
  hash="$(sha256sum "$work/$name" | cut -d' ' -f1)"
  grep -qx "$hash  $name" "$work/SHA256SUMS" || { echo "$name is damaged. Try again." >&2; exit 1; }
done
target="$root/versions/$version"
# Always a fresh copy, so this command also repairs a damaged game.
fresh="$target.$$.tmp"
unzip -q "$work/$zip" -d "$fresh"
rm -rf "$target"
mv "$fresh" "$target"
install -m 755 "$work/$launcher" "$root/TerraImperii"
if [ -z "${TERRA_NO_SHORTCUT:-}" ]; then
  menu="${TERRA_SHORTCUT_DIR:-$HOME/.local/share/applications}"
  mkdir -p "$menu"
  # Outside the folder of the version, because an update deletes that folder later.
  cp "$target/icon.png" "$root/TerraImperii.png"
  printf '[Desktop Entry]\nType=Application\nName=Terra Imperii\nExec="%s"\nIcon=%s\nCategories=Game;\n' "$root/TerraImperii" "$root/TerraImperii.png" > "$menu/terra-imperii.desktop"
fi
echo "Terra Imperii $version is ready. Open it from your applications."
