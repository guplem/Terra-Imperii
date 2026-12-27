#!/bin/sh
# Installs Terra Imperii on Linux or macOS for this user: curl -fsSL https://github.com/guplem/Terra-Imperii/releases/latest/download/install.sh | sh
# All work is in functions, and the last line starts it. So a script that arrives only in part does nothing.
set -eu
from="${TERRA_RELEASE_URL:-https://github.com/guplem/Terra-Imperii/releases/latest/download}"
root="${TERRA_INSTALL_DIR:-$HOME/.local/share/terra-imperii}"
system="$(uname -s)"
if [ "$system" = Darwin ]; then
  zip=terra-imperii-macos-arm64.zip
  launcher=terra-imperii-launcher-macos-arm64
else
  zip=terra-imperii-linux-x64.zip
  launcher=terra-imperii-launcher-linux-x64
fi
older="" work="" child="" worker="" metronome="" picture=""

# Names the work of this moment: <key> <size in bytes, or 0> <text>. The picture reads it from a file.
step() {
  if [ -z "$picture" ]; then echo "$3..."; return; fi
  echo "$*" > "$work/step.new"
  mv "$work/step.new" "$work/step"
  # When the picture fails, the plain lines come from here.
  echo "$3..." >> "$work/steps"
}

# Runs a long program so that Ctrl+C can also stop it.
run() {
  "$@" < /dev/null &
  child=$!
  wait "$child"
  child=""
}

sha256() {
  if [ "$system" = Darwin ]; then shasum -a 256 "$1"; else sha256sum "$1"; fi | cut -d' ' -f1
}

# A small app that only starts the launcher, so the game is in the applications and in Spotlight.
add_mac_app() {
  app="${TERRA_SHORTCUT_DIR:-$HOME/Applications}/Terra Imperii.app/Contents"
  mkdir -p "$app/MacOS" "$app/Resources"
  cp "$target/TerraImperiiGame.app/Contents/Resources/icon.icns" "$app/Resources/icon.icns"
  printf '#!/bin/sh\nexec "%s"\n' "$root/TerraImperii" > "$app/MacOS/start"
  chmod 755 "$app/MacOS/start"
  cat > "$app/Info.plist" << 'PLIST'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleName</key><string>Terra Imperii</string>
<key>CFBundleIdentifier</key><string>com.triunitystudios.terra-imperii.start</string>
<key>CFBundleExecutable</key><string>start</string>
<key>CFBundleIconFile</key><string>icon</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>LSArchitecturePriority</key><array><string>arm64</string></array>
<key>LSUIElement</key><true/>
</dict></plist>
PLIST
}

install_game() {
  step list 0 "Downloading the list of files"
  run curl -fsSL "$from/SHA256SUMS" -o "$work/SHA256SUMS"
  version="$(sed -n '1s/^# version \([0-9][0-9]*\.[0-9][0-9]*\.[0-9][0-9]*\)$/\1/p' "$work/SHA256SUMS")"
  [ -n "$version" ] || { echo "The release has no version." >&2; exit 1; }
  if ! grep -q "  $zip$" "$work/SHA256SUMS"; then
    # A release leaves out a system when its build failed. Then take the newest one that has it.
    [ -z "$older" ] || { echo "The release has no files for this computer." >&2; exit 1; }
    run curl -fsSL "${TERRA_RELEASE_LIST:-https://api.github.com/repos/guplem/Terra-Imperii/releases?per_page=100}" -o "$work/releases"
    older="$(tr ',' '\n' < "$work/releases" | sed -n "s|.*\"browser_download_url\": *\"\(http[^\"]*\)/$zip\".*|\1|p" | head -n 1)"
    [ -n "$older" ] || { echo "No release has files for this computer." >&2; exit 1; }
    from="$older"
    install_game
    return
  fi
  echo "$version" > "$work/version"
  step city 0 "Downloading the city"
  run curl -fsSL -D "$work/headers" "$from/$zip" -o "$work/$zip"
  step launcher 0 "Downloading the launcher"
  run curl -fsSL "$from/$launcher" -o "$work/$launcher"
  step check 0 "Checking each file"
  for name in "$zip" "$launcher"; do
    hash="$(sha256 "$work/$name")"
    grep -qx "$hash  $name" "$work/SHA256SUMS" || { echo "$name is damaged. Try again." >&2; exit 1; }
  done
  target="$root/versions/$version"
  # Always a fresh copy, so this command also repairs a damaged game.
  fresh="$target.$$.tmp"
  size="$(unzip -l "$work/$zip" | awk 'END { print $1 + 0 }')" || size=0
  step unpack "${size:-0}" "Unpacking the city"
  run unzip -q "$work/$zip" -d "$fresh"
  step place 0 "Adding the game to your applications"
  # The old game stays complete until the new one stands in its place. `tidy` puts it back or deletes it.
  if [ -e "$target" ]; then mv "$target" "$target.old.$$.tmp"; fi
  mv "$fresh" "$target"
  # Another installer was faster, so `mv` put our copy inside of its equal copy.
  rm -rf "$target/${fresh##*/}"
  install -m 755 "$work/$launcher" "$root/TerraImperii"
  if [ -n "${TERRA_NO_SHORTCUT:-}" ]; then
    :
  elif [ "$system" = Darwin ]; then
    add_mac_app
  else
    menu="${TERRA_SHORTCUT_DIR:-$HOME/.local/share/applications}"
    mkdir -p "$menu"
    # Outside the folder of the version, because an update deletes that folder later.
    cp "$target/icon.png" "$root/TerraImperii.png"
    printf '[Desktop Entry]\nType=Application\nName=Terra Imperii\nExec="%s"\nIcon=%s\nCategories=Game;\n' "$root/TerraImperii" "$root/TerraImperii.png" > "$menu/terra-imperii.desktop"
  fi
}

# Always runs at the end, also after an error or Ctrl+C.
tidy() {
  trap '' INT TERM HUP
  # A closed terminal refuses this, and the files must go away also then.
  if [ -n "$picture" ]; then printf '\033[0m\033[?25h' 2> /dev/null || :; fi
  if [ -n "$metronome" ]; then kill "$metronome" 2> /dev/null || :; fi
  if [ -n "$child" ]; then kill "$child" 2> /dev/null || :; fi
  if [ -n "$worker" ]; then
    kill "$worker" 2> /dev/null || :
    wait "$worker" 2> /dev/null || :
  fi
  for old in "$root"/versions/*.old."$$".tmp; do
    if [ -e "$old" ] && [ ! -e "${old%.old."$$".tmp}" ]; then mv "$old" "${old%.old."$$".tmp}" || :; fi
  done
  rm -rf "$work" "$root"/versions/*."$$".tmp
}

# The picture needs a terminal that moves its cursor and shows the blocks of UTF-8.
can_draw() {
  [ -z "${TERRA_PLAIN:-}" ] && [ -t 1 ] && [ "${TERM:-dumb}" != dumb ] || return 1
  case "${LC_ALL:-${LC_CTYPE:-${LANG:-}}}" in *[Uu][Tt][Ff]8* | *[Uu][Tt][Ff]-8*) ;; *) return 1 ;; esac
  command -v awk > /dev/null && { stty size < /dev/tty; } > /dev/null 2>&1
}

# The program that draws asks this at each fourth beat: <time> <bytes on the disk> <lines> <columns> <end?> <step>.
look='
read -r step < "$TERRA_WORK/step" || step="list 0 Starting"
case "$step" in
  city*) bytes=$(wc -c < "$TERRA_WORK/$TERRA_ZIP") ;;
  unpack*) bytes=$(du -sk "$TERRA_VERSIONS"/*."$TERRA_ID".tmp | cut -f1); bytes=$((${bytes:-0} * 1024)) ;;
  *) bytes=0 ;;
esac
end=0
if [ -e "$TERRA_WORK/end" ]; then read -r end < "$TERRA_WORK/end"; end="end$end"
elif ! kill -0 "$TERRA_WORKER"; then end=end1; fi
echo "$(date +%s)" ${bytes:-0} $(stty size < /dev/tty || echo 0 0) "$end" "$step"
'

# Everything moves on the beat of this clock, also when one picture needed more time.
# The person chose 200 ms, because faster movement made them dizzy. The rest of the loop needs the other 5 ms.
beats() {
  beat=0
  while kill -0 "$$" 2> /dev/null; do
    sleep 0.195 2> /dev/null || sleep 1
    beat=$((beat + 1))
    # A full disk must not stop the clock.
    { echo "$beat" > "$work/beat.new" && mv "$work/beat.new" "$work/beat"; } || :
    echo "$beat" >&4
  done
}

# The program that draws waits here for the next beat. It leaves out the beats that are over, so it never runs after them.
wait_beat='
read -r now < "$TERRA_WORK/beat" || exit
said=$now
while [ "$said" -le "$now" ]; do read -r said <&5 || exit; done
stty size < /dev/tty || echo 0 0
'

# `bun run installer-art` writes the lines between the two marks from art/installer/frieze.txt.
art() {
  cat << 'ART'
color A 355a70 24 0
color B 41697a 66 0
color C 517a84 66 0
color D 66908f 109 0
color E 86a799 108 0
color F a9bb9f 151 0
color G cfcba0 187 0
color H ecd59b 222 0
color y fff0c0 230 0
color Y ffdc8c 222 0
color W e4e2cd 188 0
color h 86a08c 108 0
color i 6f8d7c 65 0
color s 2f6c7a 24 0
color S 3d8089 30 0
color w 9fcbc2 116 1
color a 7f8c4a 107 0
color g 6c7a3f 64 0
color q 58672f 58 0
color r cfae7c 180 0
color R b48e5d 137 1
color P 8a6a43 94 0
color m f6efe0 230 1
color M d6c8ae 187 1
color n 9c8b72 138 0
color t c4572f 166 1
color T 8a3a20 88 1
color b a9773a 136 1
color o e6b45c 179 1
color k 6b4520 94 1
color K 33211a 235 0
color p a9663d 137 1
color c b02f28 124 1
color v 93a04a 143 1
color u 3b6390 25 1
color f ffb233 214 1
color x f0702a 202 1
color z fff3a8 229 1
color j b9b9a8 250 0
color X 33211a 235 1
color N 9aa0a4 248 1
color O c9b98a 144 0
color Q a99c78 101 0
color d e9c987 222 1
color e c79a5c 179 1
color I 94703f 136 0
color l 5c8440 64 1
color L 3b5f30 22 1
rows AABBCDEFGHSsSaagrrRP
sprite sun 1
..yyyy..
.yyyyyy.
yyyyyyyy
yyyyyyyy
YyyyyyyY
YYyyyyYY
sprite cloud 1
......WWWWW.........
...WWWWWWWWWWWW.....
WWWWWWWWWWWWWWWWWWWW
sprite wisp 1
...WWWWWW....
WWWWWWWWWWWWW
sprite birds 1
K...K.....
.K.K..K..K
..K....KK.
-
..........
KK.KK.K..K
..K....KK.
sprite hills 1
..................hhhhhhhhhhhhhhhhhhhhhh..................
.............hhhhhiiiiiiiiiiiiiiiiiiiiiihhhhh.............
........hhhhhiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiihhhhh........
...hhhhhiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiihhhhh...
sprite mount 1
.................hhhhh..................
..............hhhiiiiihhh...............
...........hhhiiiiiiiiiiihhh............
........hhhiiiiiiiiiiiiiiiiihhh.........
.....hhhiiiiiiiiiiiiiiiiiiiiiiihhh......
..hhhiiiiiiiiiiiiiiiiiiiiiiiiiiiiihhh...
sprite aqueduct 1
OOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOOO
QQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQQ
OQQ...QOQQ...QOQQ...QOQQ...QOQQ...QOQQ...QOQQ...QOQQ...Q
OQ.....OQ.....OQ.....OQ.....OQ.....OQ.....OQ.....OQ.....
OQ.....OQ.....OQ.....OQ.....OQ.....OQ.....OQ.....OQ.....
OQ.....OQ.....OQ.....OQ.....OQ.....OQ.....OQ.....OQ.....
OQ.....OQ.....OQ.....OQ.....OQ.....OQ.....OQ.....OQ.....
sprite ship 2
.......k........
...cccccccc.....
...mmmmmmmmm....
...cccccccccc...
...mmmmmmmmm....
...cccccccc.....
k......k.......k
kk.....k......ok
.kkbkbkbkbkbkkk.
..kkkkkkkkkkkk..
..w..w..w..w....
-
.......k........
...cccccccc.....
...mmmmmmmmm....
...cccccccccc...
...mmmmmmmmm....
...cccccccc.....
k......k.......k
kk.....k......ok
.kkbkbkbkbkbkkk.
..kkkkkkkkkkkk..
.w..w..w..w.....
sprite boat 1
...m....
..mmm...
..mmmm..
.mmmmm..
...k....
kkkkkkk.
.kkkkk..
sprite glint 2
ww......www...........ww
........................
...www.........ww.......
-
.....................www
ww.........www..........
.......ww..........www..
sprite hut 1
........o........
.......oob.......
......oooob......
.....ooboobb.....
...oooobooobbb...
..oobooobooobbb..
.oooboooboobbbbb.
...kdddddddde....
...ddkkkddddde...
...ddkKKkdddde...
...ddkKKkdddde...
sprite fire 1
.......
...f...
..ff...
..fzf..
.xfzfx.
.xzzzx.
kkkkkkk
-
...x...
.......
...f.f.
..ffz..
.xfzzf.
.xzzzx.
kkkkkkk
-
.......
..x....
...ff..
.f.zf..
.ffzfx.
.xzzzx.
kkkkkkk
sprite smoke 1
..jj..
.jj...
...j..
-
...jj.
..jj..
..j...
sprite pyramid 1
..................o..................
.................zzo.................
................zzzoo................
...............dddddee...............
.............dddddddeeee.............
............eeeeeeeeIIIII............
...........ddddddddddeeeee...........
.........ddddddddddddeeeeeee.........
........eeeeeeeeeeeeeIIIIIIII........
.......dddddddddddddddeeeeeeee.......
.....dddddddddddddddddeeeeeeeeee.....
....eeeeeeeeeeeeeeeeeeIIIIIIIIIII....
...ddddddddddddddddddddeeeeeeeeeee...
.ddddddddddddddddddddddeeeeeeeeeeeee.
sprite obelisk 1
..o..
.dde.
.dde.
.dIe.
.dde.
.dIe.
.dde.
.dIe.
.dde.
.dde.
ddeee
ddeee
sprite palm 1
..ll...ll..
.llllllll..
ll.lLlLlll.
l..lIl..lll
...lI.l...l
....I......
....I......
....II.....
.....I.....
.....I.....
.....II....
sprite temple 1
..............ttttt..............
...........ttttmmmtttt...........
.......ttttmmmmmbmmmmmtttt.......
....tttmmmmmbmmbbbmmbmmmmmttt....
ttttttttttttttttttttttttttttttttt
.mmmmmmmmmmmmmmmmmmmmmmmmmmmmmmm.
.MMMMMMMMMMMMMMMMMMMMMMMMMMMMMMM.
..mmMKKmmMKKmmMKKmmMKKmmMKKmmM...
..mmMKKmmMKKmmMkkmmMKKmmMKKmmM...
..mmMKKmmMKKmmMkkmmMKKmmMKKmmM...
..mmMKKmmMKKmmMkkmmMKKmmMKKmmM...
..mmMKKmmMKKmmMkkmmMKKmmMKKmmM...
..mmMKKmmMKKmmMkkmmMKKmmMKKmmM...
.mmmmmmmmmmmmmmmmmmmmmmmmmmmmmmm.
MMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMMM
sprite maya 1
..............c.c.c..............
.............cocococ.............
............MMMMMMMMM............
............tttKKKttt............
............tttKKKttt............
.........MMMMMmmmmmeeeee.........
.........nnnnnMMMMMIIIII.........
.......MMMMMMMmmmmmMeeeeee.......
.......nnnnnnnMMMMMnIIIIII.......
.....MMMMMMMMMmmmmmMeeeeeeee.....
.....nnnnnnnnnMMMMMnIIIIIIII.....
...MMMMMMMMMMMmmmmmMMeeeeeeeee...
...nnnnnnnnnnnMMMMMnnIIIIIIIII...
MMMMMMMMMMMMMMmmmmmMMMeeeeeeeeeee
nnnnnnnnnnnnnnMMMMMnnnIIIIIIIIIII
sprite jungle 1
....lll......
..lllllll....
.lllLllllll..
lllLLlllLlll.
.lLLlkllLLlll
..LL.k.LLkLL.
.....k...k...
.....k...k...
sprite olive 1
...lll...
.lllllll.
lllLlllll
.lLlllLl.
..LLkLL..
....k....
...kk....
sprite cypress 1
..l..
..l..
.llL.
.llL.
.llL.
lllLL
lllLL
lllLL
.lLL.
..k..
sprite column 1
mmmmM
.mmM.
.mmM.
.mmM.
.mmM.
.mmM.
.mmM.
mmmMM
sprite jar 2
.ttT.
..t..
.ttT.
.ttT.
..T..
..X..
..p..
.mmm.
.mmmp
.mmm.
.p.p.
p..p.
-
.ttT.
..t..
.ttT.
.ttT.
..T..
..X..
..p..
.mmm.
.mmmp
.mmm.
..pp.
..p..
sprite jar2 2
.bbk.
..b..
.bbk.
.bbk.
..k..
..X..
..p..
.uuu.
.uuup
.uuu.
.p.p.
p..p.
-
.bbk.
..b..
.bbk.
.bbk.
..k..
..X..
..p..
.uuu.
.uuup
.uuu.
..pp.
..p..
sprite basket 2
.bob.
kkkkk
..X..
..p..
.vvv.
.vvvp
.vvv.
.p.p.
p..p.
-
.bob.
kkkkk
..X..
..p..
.vvv.
.vvvp
.vvv.
..pp.
..p..
sprite person 2
..X..
..p..
.ccc.
.cccp
.ccc.
.p.p.
p..p.
-
..X..
..p..
.ccc.
.cccp
.ccc.
..pp.
..p..
sprite child 1
.X.
.p.
oo.
oop
p.p
-
.X.
.p.
oo.
oop
.p.
sprite dog 1
.....k.
k...kkk
.kkkk..
.k..k..
-
.....k.
k...kkk
.kkkk..
..kk...
sprite oxcart 2
....ttT.ttT.ttT..............
.....t...t...t...............
....ttT.ttT.ttT..............
....ttT.ttT.ttT.........X..X.
..kbbbbkkkbbbbbk.........XX..
..kkkkkbKbkkkkkkk.mmmmmmmmmmm
.....kbbKbbk....kmmmmmmmmmmKm
.....kKKoKKk.....mmmmmmmmmMpp
.....kbbKbbk.....mMMMMMMMM...
......kbKbk......nn.....nn...
.......kkk.......nn.....nn...
-
....ttT.ttT.ttT..............
.....t...t...t...............
....ttT.ttT.ttT..............
....ttT.ttT.ttT.........X..X.
..kbbbbkkkbbbbbk.........XX..
..kkkkkbbbkkkkkkk.mmmmmmmmmmm
.....kbKbKbk....kmmmmmmmmmmKm
.....kbbobbk.....mmmmmmmmmMpp
.....kbKbKbk.....mMMMMMMMM...
......kbbbk......n.n...n.n...
.......kkk......n...n.n...n..
sprite chariot 2
............................
....X.......................
....p...................K.K.
.cccmm.................KNNN.
ccccmppKKKKK..........KNNNNN
cc..mm......KK.......KNNNN.N
c...mm.oo...K.NNNNNNNNNNN...
..otKKKto...K.NNNNNNNNNN....
..tKKtKKtkkkkkNNNNNNNNNN....
..oKtotKo.....NN.....NNN....
...KK.KK.....NN........NNN..
....KKK.....N.............N.
-
............................
....X.......................
....p...................K.K.
.cccmm.................KNNN.
ccccmppKKKKK..........KNNNNN
cc..mm......KK.......KNNNN.N
c...mm.oo...K.NNNNNNNNNNN...
..otKKKto...K.NNNNNNNNNN....
..tKtKtKtkkkkkNNNNNNNNNN....
..oKKoKKo.....NNN...NNN.....
...K.K.K........NN.NN.......
....KKK.........N...N.......
place sun 0 240 108 4
place hills 8 240 20 6
place mount 8 240 74 4
place hills 8 240 150 6
place aqueduct 8 240 108 4
place cloud 8 240 72 1
place wisp 8 240 128 1
place cloud 8 240 176 2
place wisp 8 240 214 4
place cloud 8 240 22 0
place glint 4 240 0 10
place glint 4 240 24 10
place glint 4 240 48 10
place glint 4 240 72 10
place glint 4 240 96 10
place glint 4 240 120 10
place glint 4 240 144 10
place glint 4 240 168 10
place glint 4 240 192 10
place glint 4 240 216 10
place birds 4 240 134 0
place ship 4 240 113 2
place boat 4 240 51 5
place boat 4 240 220 5
place olive 4 240 230 8
place jungle 4 240 38 7
place maya 4 240 3 1
place cypress 4 240 63 5
place temple 4 240 69 1
place cypress 4 240 104 5
place obelisk 4 240 131 3
place pyramid 4 240 137 1
place palm 4 240 177 4
place hut 4 240 191 4
place smoke 4 240 198 2
place fire 4 240 209 9
place person 2 240 92 11
place child 2 240 101 13
place dog 2 240 107 15
place jar 2 240 142 6
place jar2 2 240 152 6
place person 2 240 184 11
place child 2 240 178 13
place oxcart 2 240 212 8
place basket 2 240 36 9
place jar 2 240 16 6
place jar2 2 240 6 6
place chariot 1 240 28 7
end hills -75 6
end mount 24 4
end sun 30 1
end ship -58 2
end boat 46 5
end column -30 8
end column 26 8
end cypress -23 5
end cypress 19 5
end temple -16 1
end jar -38 6
end person -6 11
end child 1 13
end dog 7 15
end basket 32 9
ART
}

# Reads the art, then draws until the work ends. Each picture goes out in one piece, so nothing flickers.
draw='
function hex(text, i, n) {
  n = 0
  for (i = 1; i <= length(text); i++) n = n * 16 + index("0123456789abcdef", substr(text, i, 1)) - 1
  return n
}
function code(rgb, small) {
  return rich ? "2;" hex(substr(rgb, 1, 2)) ";" hex(substr(rgb, 3, 2)) ";" hex(substr(rgb, 5, 2)) : "5;" small
}
function put(name, x, y, limit, pose, n, i, j, row, from, to, c) {
  n = name SUBSEP (pose % pictures[name])
  for (j = 0; j < high[n]; j++) {
    if (y + j < 0 || y + j >= tall) continue
    row = pixel[n, j]
    from = x < 0 ? 1 - x : 1
    to = length(row); if (x + to > limit) to = limit - x
    for (i = from; i <= to; i++) if ((c = substr(row, i, 1)) != ".") cell[y + j, x + i - 1] = c
  }
}
# The last picture comes from the left, up to the column `edge`.
function scene(edge, i, steps, x, y, a, b, out, fg, bg) {
  for (y = 0; y < tall; y++) { a = substr(rows, y + 1, 1); for (x = 0; x < wide; x++) cell[y, x] = a }
  if (edge < wide) for (i = 0; i < places; i++) {
    # One step is one pixel. A slow thing only waits for more beats, so all steps fall together.
    steps = period[i] ? int(beat / period[i]) : 0
    put(name[i], (startX[i] + steps) % loop[i] - 60, startY[i], wide, int(steps / hold[name[i]]))
  }
  if (edge > 0) {
    for (y = 0; y < tall; y++) { a = substr(rows, y + 1, 1); for (x = 0; x < edge; x++) cell[y, x] = a }
    for (i = 0; i < ends; i++) put(endName[i], int(wide / 2) + endX[i], endY[i], edge, 0)
  }
  for (y = 0; y < tall; y += 2) {
    fg = bg = ""
    for (x = 0; x < wide; x++) {
      a = cell[y, x]; b = cell[y + 1, x]
      if (!color) { out = out (shows[a] ? (shows[b] ? full : upper) : (shows[b] ? lower : " ")); continue }
      if (b != bg) { out = out "\033[48;" tint[b] "m"; bg = b }
      if (a == b) { out = out " "; continue }
      if (a != fg) { out = out "\033[38;" tint[a] "m"; fg = a }
      out = out upper
    }
    out = out (color ? "\033[0m" : "") "\033[K\n"
  }
  return out
}
function repeat(text, n, out) { while (n-- > 0) out = out text; return out }
# A part below 0 means that nobody knows the size. Then a light moves, and there is no number.
function bar(part, width, i, on, out, at) {
  if (part >= 0) {
    on = int(part * width * 2)
    out = (color ? "\033[38;" tint["t"] "m\033[48;" tint["K"] "m" : "") repeat(full, int(on / 2)) (on % 2 ? left : "")
    return out repeat(color ? " " : dots, width - int((on + 1) / 2)) (color ? "\033[0m" : "") sprintf(" %3d%%", part * 100)
  }
  at = beat % (width + 12) - 12
  if (color) out = "\033[38;" tint["t"] "m\033[48;" tint["K"] "m"
  for (i = 0; i < width; i++) out = out (i >= at && i < at + 12 ? full : (color ? " " : dots))
  return out (color ? "\033[0m" : "") "     "
}
# The size of the city, from the answer of the server. The answers before the last one only point to it.
function expected(line, n, good) {
  while ((getline line < headers) > 0) {
    sub(/\r$/, "", line); line = tolower(line)
    if (line ~ /^http\//) { split(line, word, " "); good = word[2] == 200; n = 0 }
    if (good && line ~ /^content-length:/) { sub(/^[^:]*: */, "", line); n = line + 0 }
  }
  close(headers)
  return n
}
function mega(n) { return int(n / 1000000 + 0.5) }
# Asks how far the work is, and makes the text and the part of the bar.
function ask(line, has, i, second, bytes, key, total, now, since) {
  line = ""
  look | getline line
  close(look)
  split(line, has, " ")
  if (has[5] !~ /^(0|end[0-9]+)$/) exit 1
  second = has[1]; bytes = has[2] + 0; ended = has[5]; key = has[6]; total = has[7] + 0
  size[1] = has[3] + 0; size[2] = has[4] + 0
  text = line
  for (i = 0; i < 7; i++) sub(/^[^ ]+ +/, "", text)
  part = -1; detail = ""
  if (key == "list") part = 0
  if (key == "city") {
    if (!whole) whole = expected()
    total = whole
    if (total && bytes > total) bytes = total
    # It begins when the second changes. A part of a second would show a wrong speed.
    if (first == "") first = second
    if (began == "" && second != first) { began = second; past[0] = bytes }
    # The speed of the last five seconds, not of one lucky moment.
    now = began == "" ? 0 : second - began
    # The clock of a computer can jump while it sets itself. Then the speed begins again.
    if (now < last || now > last + 60) { began = second; now = last = 0; past[0] = bytes }
    for (; last < now; last++) past[last + 1] = bytes
    since = now > 5 ? now - 5 : 0
    if (now > 0) pace = (bytes - past[since]) / (now - since)
    detail = total ? mega(bytes) " of " mega(total) " MB" : mega(bytes) " MB"
    if (now > 0) detail = detail "   " (pace < 9950000 ? sprintf("%.1f", pace / 1000000) : mega(pace)) " MB/s"
    if (total) part = 0.84 * bytes / total
  }
  if (key == "launcher") part = 0.84
  if (key == "check") part = 0.87
  if (key == "unpack") {
    if (bytes > total) bytes = total
    if (total) { part = 0.9 + 0.09 * bytes / total; detail = mega(bytes) " of " mega(total) " MB" }
  }
  if (key == "place") part = 0.99
  if (ended == "end0") {
    part = 1; detail = ""
    if ((getline version < (ENVIRON["TERRA_WORK"] "/version")) > 0) version = version " "
    text = "Terra Imperii " version "is ready. Open it from your applications."
  }
}
$1 == "color" { tint[$2] = code($3, $4); shows[$2] = $5; next }
$1 == "rows" { rows = $2; tall = length(rows); next }
$1 == "sprite" { now = $2; hold[now] = $3; pictures[now] = 1; frame = now SUBSEP 0; next }
$1 == "place" { name[places + 0] = $2; period[places + 0] = $3; loop[places + 0] = $4; startX[places + 0] = $5; startY[places++] = $6; next }
$1 == "end" { endName[ends + 0] = $2; endX[ends + 0] = $3; endY[ends++] = $4; next }
$1 == "-" { frame = now SUBSEP pictures[now]++; next }
NF == 1 && now != "" { pixel[frame, high[frame] + 0] = $1; high[frame]++ }
END {
  upper = "\342\226\200"; lower = "\342\226\204"; full = "\342\226\210"; left = "\342\226\214"; dots = "\342\226\221"
  look = ENVIRON["TERRA_LOOK"]; waiting = ENVIRON["TERRA_WAIT"]
  headers = ENVIRON["TERRA_WORK"] "/headers"
  printf "\033[?25l"
  while (1) {
    # The numbers change at each fourth beat. That is calm to read, and the work keeps the computer.
    if (!fresh && ended !~ /^end/) { ask(); fresh = 4 }
    if (size[2] < 24) exit 1
    big = size[2] >= 60 && size[1] >= 18
    if (lines && (size[2] != columns || big != was)) {
      # In a narrower window, each old line can now take more than one line.
      up = lines * int((wide + size[2] - 1) / size[2])
      if (up > size[1] - 1) up = size[1] - 1
      printf "\033[%dA\r\033[J", up
      lines = 0
    }
    columns = size[2]; was = big
    wide = columns - 1; if (wide > 120) wide = 120
    if (ended == "end0") { edge += int(wide / 9) + 1; if (edge > wide || !big) edge = wide }
    final = ended ~ /^end/ && (ended != "end0" || edge == wide)
    line = sprintf("%-26s %s", text, detail)
    # Only the last sentence may take two lines, because nothing moves above it later.
    out = (big ? scene(edge) "\033[K\n" : "") bar(part, wide - 5) "\033[K\n" (final ? line : substr(line, 1, wide)) "\033[K\n"
    # The picture is complete before its beat. So it appears exactly on the beat.
    line = "0 0"
    waiting | getline line
    close(waiting)
    split(line, now_size, " ")
    if (now_size[1] != size[1] || now_size[2] != size[2]) {
      # Another window size: this picture does not fit any more.
      size[1] = now_size[1]; size[2] = now_size[2]
      if (ended == "end0") edge -= int(wide / 9) + 1
      continue
    }
    # The two signs around it ask new terminals to show the whole picture at once.
    printf "%s", "\033[?2026h" (lines ? "\033[" lines "A\r" : "") out "\033[?2026l"
    fflush()
    lines = big ? tall / 2 + 3 : 2
    if (final) exit 0
    fresh--
    # While the last picture comes in, the old one stands still.
    if (ended !~ /^end/) beat++
  }
}
'

main() {
  # `uname -m` can say x86_64 on Apple Silicon, when the terminal runs in the translator for Intel programs.
  if [ "$system" = Darwin ] && [ "$(sysctl -n hw.optional.arm64 2> /dev/null)" != 1 ]; then
    echo "Terra Imperii needs a Mac with Apple Silicon (M1 or newer)." >&2
    exit 1
  fi
  if [ "$system" = Darwin ] && [ "$(sw_vers -productVersion | cut -d. -f1)" -lt 15 ]; then
    echo "Terra Imperii needs macOS 15 or newer. Update your Mac, and run this line again." >&2
    exit 1
  fi
  work="$(mktemp -d)"
  trap tidy EXIT
  trap 'exit 130' INT
  trap 'exit 143' TERM HUP
  mkdir -p "$root/versions"
  if can_draw && mkfifo "$work/beats" 2> /dev/null; then
    picture=1
    echo 0 > "$work/beat"
    (
      trap 'echo $? > "$work/end.new"; mv "$work/end.new" "$work/end"' EXIT
      trap 'if [ -n "$child" ]; then kill "$child"; fi; exit 143' TERM
      install_game
    ) < /dev/null > /dev/null 2> "$work/errors" &
    worker=$!
    # Open for both directions, so no side ever waits for the other one to open it.
    exec 4<> "$work/beats"
    beats < /dev/null > /dev/null 2>&1 &
    metronome=$!
    # Now only the clock can write. When it dies, the picture hears the end and the plain lines go on.
    exec 5< "$work/beats"
    exec 4>&-
    rich=0
    case "${COLORTERM:-}${WT_SESSION:+truecolor}" in *truecolor* | *24bit*) rich=1 ;; esac
    color=1
    if [ -n "${NO_COLOR:-}" ]; then color=0; fi
    if ! art | TERRA_WORK="$work" TERRA_ZIP="$zip" TERRA_VERSIONS="$root/versions" TERRA_ID="$$" TERRA_WORKER="$worker" TERRA_LOOK="exec 2> /dev/null$look" TERRA_WAIT="exec 2> /dev/null$wait_beat" LC_ALL=C \
      awk -v rich="$rich" -v color="$color" "$draw" 2> /dev/null; then
      # The picture failed, but the work goes on.
      printf '\033[0m\033[?25h\n'
      shown=0 ended=""
      while [ -z "$ended" ]; do
        # First the end, then the lines. In the other order, the last lines could be missing.
        if [ -e "$work/end" ] || ! kill -0 "$worker" 2> /dev/null; then ended=1; else sleep 1; fi
        cp "$work/steps" "$work/said" 2> /dev/null || continue
        tail -n "+$((shown + 1))" "$work/said"
        shown=$(($(wc -l < "$work/said")))
      done
      picture=""
    fi
    code=0
    wait "$worker" || code=$?
    worker=""
    if [ "$code" != 0 ]; then
      cat "$work/errors" >&2
      # On a full disk, not even the error finds a place.
      [ -s "$work/errors" ] || echo "The installer could not write into $work or $root. Is the disk full?" >&2
      echo "Terra Imperii is not installed." >&2
      exit 1
    fi
  else
    install_game
  fi
  # The last picture already says this.
  if [ -z "$picture" ]; then echo "Terra Imperii $(cat "$work/version") is ready. Open it from your applications."; fi
}

main
