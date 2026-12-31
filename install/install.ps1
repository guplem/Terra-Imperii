# Installs Terra Imperii for this user: irm https://github.com/guplem/Terra-Imperii/releases/latest/download/install.ps1 | iex
# One block, so nothing of it stays in the session of the player.
& {
$ErrorActionPreference = 'Stop'

# The whole work. It runs beside the picture, and tells its progress only in $state.
$install = {
    param($state)
    $ErrorActionPreference = 'Stop'
    # Plain .NET, because Windows PowerShell loses Get-FileHash and Expand-Archive when PowerShell 7 starts it.
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    function Get-Sha256($path) {
        $file = [IO.File]::OpenRead($path)
        try { [BitConverter]::ToString([Security.Cryptography.SHA256]::Create().ComputeHash($file)).Replace('-', '').ToLower() }
        finally { $file.Dispose() }
    }
    function Step($key, $text) {
        $state.File = $null; $state.Size = 0L; $state.Text = $text; $state.Key = $key
        $state.Steps.Enqueue($text)
    }
    # Not Invoke-WebRequest, because it does not tell the size. The picture measures the file.
    function Save-File($name) {
        $request = [Net.WebRequest]::Create("$from/$name")
        $state.Request = $request
        $answer = $request.GetResponse()
        try {
            if ($answer.ContentLength -gt 0) { $state.Size = $answer.ContentLength }
            $in = $answer.GetResponseStream()
            $state.Stream = $in
            $state.File = Join-Path $work $name
            $out = [IO.File]::Create($state.File)
            try { $in.CopyTo($out, 262144) }
            finally { $out.Dispose() }
        }
        finally { $answer.Dispose() }
    }
    # An antivirus reads new files, and the picture lists them. Windows moves no folder with an open file in it.
    # So this tries for ten seconds, like the updates of the game.
    function Wait-Free($action, $advice) {
        for ($try = 1; ; $try++) {
            try { & $action; return }
            catch {
                # Access denied, or used by another program. Any other fault, such as a full disk, keeps its own words.
                if ($_.Exception.GetBaseException().HResult -notin 0x80070005, 0x80070020, 0x80070021) { throw }
                if ($try -ge 20) { throw $advice }
            }
            [Threading.Thread]::Sleep(500)
        }
    }
    $from = if ($env:TERRA_RELEASE_URL) { $env:TERRA_RELEASE_URL } else { 'https://github.com/guplem/Terra-Imperii/releases/latest/download' }
    $root = if ($env:TERRA_INSTALL_DIR) { $env:TERRA_INSTALL_DIR } else { Join-Path $env:LOCALAPPDATA 'Programs\TerraImperii' }
    $zip = 'terra-imperii-windows-x64.zip'
    $launcher = 'terra-imperii-launcher-windows-x64.exe'
    $work = Join-Path ([IO.Path]::GetTempPath()) ('terra-' + [guid]::NewGuid())
    $state.Work = $work
    New-Item -ItemType Directory -Force $work, (Join-Path $root 'versions') | Out-Null
    Step 'list' 'Downloading the list of files'
    Save-File 'SHA256SUMS'
    $sums = Get-Content -LiteralPath (Join-Path $work 'SHA256SUMS')
    if (-not ($sums -match "  $([regex]::Escape($zip))$")) {
        # A release leaves out a system when its build failed. Then take the newest one that has it.
        $list = if ($env:TERRA_RELEASE_LIST) { $env:TERRA_RELEASE_LIST } else { 'https://api.github.com/repos/guplem/Terra-Imperii/releases?per_page=100' }
        $request = [Net.WebRequest]::Create($list)
        # GitHub refuses a program with no name.
        $request.UserAgent = 'TerraImperii'
        $state.Request = $request
        $answer = $request.GetResponse()
        try { $releases = (New-Object IO.StreamReader($answer.GetResponseStream())).ReadToEnd() }
        finally { $answer.Dispose() }
        $found = [regex]::Match($releases, '"browser_download_url": *"(http[^"]*)/' + [regex]::Escape($zip) + '"')
        if (-not $found.Success) { throw 'No release has files for this computer.' }
        $from = $found.Groups[1].Value
        Save-File 'SHA256SUMS'
        $sums = Get-Content -LiteralPath (Join-Path $work 'SHA256SUMS')
    }
    if (@($sums)[0] -notmatch '^# version (\d+\.\d+\.\d+)$') { throw 'The release has no version.' }
    $version = $Matches[1]
    $state.Version = $version
    Step 'city' 'Downloading the game'
    Save-File $zip
    Step 'launcher' 'Downloading the launcher'
    Save-File $launcher
    Step 'check' 'Checking each file'
    foreach ($name in $zip, $launcher) {
        $hash = Get-Sha256 (Join-Path $work $name)
        if ($sums -notcontains "$hash  $name") { throw "$name is damaged. Try again." }
    }
    $target = Join-Path $root "versions\$version"
    # Always a fresh copy, so this command also repairs a damaged game.
    $fresh = "$target.$([guid]::NewGuid().ToString('N')).tmp"
    Step 'unpack' 'Unpacking the game'
    $list = [IO.Compression.ZipFile]::OpenRead((Join-Path $work $zip))
    try { foreach ($entry in $list.Entries) { $state.Size += $entry.Length } }
    finally { $list.Dispose() }
    # The picture measures this folder, so the unpacking itself is the plain one of Windows.
    $state.Fresh = $fresh
    [IO.Compression.ZipFile]::ExtractToDirectory((Join-Path $work $zip), $fresh)
    Step 'place' 'Adding the game to the Start menu'
    # The old game stays complete until the new one stands in its place. The end of the script puts it back or deletes it.
    if ([IO.Directory]::Exists($target)) {
        $state.Target = $target; $state.Old = "$target.old.$([guid]::NewGuid().ToString('N')).tmp"
        Wait-Free { [IO.Directory]::Move($target, $state.Old) } 'Close Terra Imperii, then run this command again.'
    }
    Wait-Free { [IO.Directory]::Move($fresh, $target) } 'Another program, such as an antivirus, uses the new files. Wait a minute, then run this command again.'
    $program = Join-Path $root 'TerraImperii.exe'
    Wait-Free { [IO.File]::Copy((Join-Path $work $launcher), $program, $true) } 'Close Terra Imperii, then run this command again.'
    if (-not $env:TERRA_NO_SHORTCUT) {
        $menu = if ($env:TERRA_SHORTCUT_DIR) { $env:TERRA_SHORTCUT_DIR } else { [Environment]::GetFolderPath('Programs') }
        $link = (New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path $menu 'Terra Imperii.lnk'))
        $link.TargetPath = $program
        $link.WorkingDirectory = $root
        # The launcher stays in its place. An update deletes the folder of an old version.
        $link.IconLocation = "$program,0"
        $link.Save()
    }
    $state.Ready = $true
}

# `bun run installer-art` writes these lines from art/installer/frieze.txt.
$art = @'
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
'@

# Reads the art, then draws until the work ends. Each picture goes out in one piece, so nothing flickers.
$draw = {
    param($state, $job, $art)
    $escape = [string][char]27
    $upper = [string][char]0x2580; $lower = [string][char]0x2584; $full = [string][char]0x2588
    $half = [string][char]0x258C; $dots = [string][char]0x2591
    $color = -not $env:NO_COLOR
    $ink = New-Object 'string[]' 128; $paper = New-Object 'string[]' 128; $shows = New-Object 'bool[]' 128
    $hold = @{}; $pictures = @{}; $places = @(); $ends = @(); $now = $null
    foreach ($line in $art -split '\r?\n') {
        $word = $line -split ' '
        switch -CaseSensitive ($word[0]) {
            'color' {
                $rgb = (0, 2, 4 | ForEach-Object { [Convert]::ToInt32($word[2].Substring($_, 2), 16) }) -join ';'
                $at = [int][char]$word[1]
                $ink[$at] = "$escape[38;2;${rgb}m"; $paper[$at] = "$escape[48;2;${rgb}m"; $shows[$at] = $word[4] -eq '1'
            }
            'rows' { $rows = $word[1]; $tall = $rows.Length }
            'sprite' { $now = $word[1]; $hold[$now] = [int]$word[2]; $pictures[$now] = New-Object Collections.ArrayList; [void]$pictures[$now].Add((New-Object Collections.ArrayList)) }
            'place' { $places += , @($word[1], [int]$word[2], [int]$word[3], [int]$word[4], [int]$word[5]) }
            'end' { $ends += , @($word[1], [int]$word[2], [int]$word[3]) }
            '-' { [void]$pictures[$now].Add((New-Object Collections.ArrayList)) }
            default {
                # Each run of pixels: where it starts, and its letters. One copy of a run is much faster than single pixels.
                $runs = @(foreach ($run in [regex]::Matches($line, '[^.]+')) { , @($run.Index, $run.Value.ToCharArray()) })
                $all = $pictures[$now]
                [void]$all[$all.Count - 1].Add($runs)
            }
        }
    }
    function Put($name, $x, $y, $limit, $pose) {
        $all = $pictures[$name]
        foreach ($runs in $all[$pose % $all.Count]) {
            if ($y -ge 0 -and $y -lt $tall) {
                foreach ($run in $runs) {
                    $from = $x + $run[0]; $skip = 0; $count = $run[1].Length
                    if ($from -lt 0) { $skip = -$from; $count -= $skip; $from = 0 }
                    if ($from + $count -gt $limit) { $count = $limit - $from }
                    if ($count -gt 0) { [Array]::Copy($run[1], $skip, $cells[$y], $from, $count) }
                }
            }
            $y++
        }
    }
    # The last picture comes from the left, up to the column $edge.
    function Add-Scene($out, $edge) {
        $cells = @(foreach ($letter in $rows.ToCharArray()) { , ([string]$letter * $wide).ToCharArray() })
        if ($edge -lt $wide) {
            foreach ($thing in $places) {
                # One step is one pixel. A slow thing only waits for more beats, so all steps fall together.
                $steps = if ($thing[1]) { [int][Math]::Floor($beat / $thing[1]) } else { 0 }
                Put $thing[0] (($thing[3] + $steps) % $thing[2] - 60) $thing[4] $wide ([int][Math]::Floor($steps / $hold[$thing[0]]))
            }
        }
        if ($edge -gt 0) {
            for ($y = 0; $y -lt $tall; $y++) { [Array]::Copy(([string]$rows[$y] * $edge).ToCharArray(), $cells[$y], $edge) }
            foreach ($thing in $ends) { Put $thing[0] ([int][Math]::Floor($wide / 2) + $thing[1]) $thing[2] $edge 0 }
        }
        for ($y = 0; $y -lt $tall; $y += 2) {
            $top = $cells[$y]; $under = $cells[$y + 1]; $front = -1; $back = -1
            for ($x = 0; $x -lt $wide; $x++) {
                $a = [int]$top[$x]; $b = [int]$under[$x]
                if ($color) {
                    if ($b -ne $back) { [void]$out.Append($paper[$b]); $back = $b }
                    if ($a -eq $b) { [void]$out.Append(' ') }
                    else {
                        if ($a -ne $front) { [void]$out.Append($ink[$a]); $front = $a }
                        [void]$out.Append($upper)
                    }
                }
                elseif ($shows[$a]) { [void]$out.Append($(if ($shows[$b]) { $full } else { $upper })) }
                else { [void]$out.Append($(if ($shows[$b]) { $lower } else { ' ' })) }
            }
            [void]$out.Append("$plain$escape[K`n")
        }
    }
    # A part below 0 means that nobody knows the size. Then a light moves, and there is no number.
    function Get-Bar($part, $width) {
        $empty = if ($color) { ' ' } else { $dots }
        $tint = if ($color) { $ink[[int][char]'t'] + $paper[[int][char]'K'] } else { '' }
        if ($part -ge 0) {
            $on = [int][Math]::Floor($part * $width * 2)
            $whole = [int][Math]::Floor($on / 2)
            return $tint + $full * $whole + $half * ($on % 2) + $empty * ($width - $whole - $on % 2) + $plain + (' {0,3}%' -f [int][Math]::Floor($part * 100))
        }
        $at = $beat % ($width + 12) - 12
        $from = [Math]::Max(0, $at); $to = [Math]::Min($width, $at + 12)
        return $tint + $empty * $from + $full * ($to - $from) + $empty * ($width - $to) + $plain + '     '
    }
    function Get-Mega($bytes) { [string][Math]::Round($bytes / 1e6) }

    $plain = if ($color) { "$escape[0m" } else { '' }
    # Everything moves on one beat, and nothing between two beats.
    # The person chose 200 ms, because faster movement made them dizzy.
    $length = 200
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $past = New-Object Collections.Queue
    $lines = 0; $columns = 0; $unpacked = 0L; $edge = 0; $was = $false
    $beat = 0; $fresh = 0; $ended = $false; $due = 0
    $Host.UI.Write("$escape[?25l")
    while ($true) {
        # The numbers change at each fourth beat. That is calm to read.
        if ($fresh -le 0 -and -not $ended) {
            $fresh = 4
            $start = $clock.Elapsed.TotalSeconds
            # First the end, then the rest. In the other order, the last picture could show an older step.
            $ended = $job.IsCompleted
            $key = $state.Key; $file = $state.File; $size = $state.Size; $text = $state.Text
            $done = if ($file -and [IO.File]::Exists($file)) { (New-Object IO.FileInfo $file).Length } else { 0L }
            $part = -1.0; $detail = ''
            switch ($key) {
                'list' { $part = 0 }
                'city' {
                    # The speed of the last five seconds, not of one lucky moment.
                    $past.Enqueue(@($start, $done))
                    while ($start - $past.Peek()[0] -gt 5) { [void]$past.Dequeue() }
                    $first = $past.Peek()
                    $detail = if ($size) { "$(Get-Mega $done) of $(Get-Mega $size) MB" } else { "$(Get-Mega $done) MB" }
                    if ($start - $first[0] -ge 1) {
                        $pace = ($done - $first[1]) / 1e6 / ($start - $first[0])
                        $detail += '   ' + $(if ($pace -lt 9.95) { $pace.ToString('0.0', [Globalization.CultureInfo]::InvariantCulture) } else { [Math]::Round($pace) }) + ' MB/s'
                    }
                    if ($size) { $part = 0.84 * [Math]::Min(1.0, $done / $size) }
                }
                'launcher' { $part = 0.84 + $(if ($size) { 0.03 * [Math]::Min(1.0, $done / $size) } else { 0 }) }
                'check' { $part = 0.87 }
                'unpack' {
                    $part = 0.9
                    if ($state.Fresh -and $size) {
                        if ([IO.Directory]::Exists($state.Fresh)) {
                            $unpacked = 0L
                            # A file can disappear between the list and the question, when the work goes on to the next step.
                            try { foreach ($file in [IO.Directory]::GetFiles($state.Fresh, '*', 'AllDirectories')) { $unpacked += (New-Object IO.FileInfo $file).Length } }
                            catch { $unpacked = $size }
                        }
                        $done = [Math]::Min($size, $unpacked)
                        $part += 0.09 * $done / $size
                        $detail = "$(Get-Mega $done) of $(Get-Mega $size) MB"
                    }
                }
                'place' { $part = 0.99 }
            }
        }
        $width = [Console]::WindowWidth; $height = [Console]::WindowHeight
        if ($width -lt 24) { throw 'The window is too narrow.' }
        $big = $width -ge 60 -and $height -ge 18
        if ($lines -and ($width -ne $columns -or $big -ne $was)) {
            # In a narrower window, each old line can now take more than one line.
            $up = [Math]::Min($height - 1, $lines * [int][Math]::Ceiling($wide / $width))
            $Host.UI.Write("$escape[${up}A`r$escape[J")
            $lines = 0
        }
        $columns = $width; $was = $big
        $wide = [Math]::Min(120, $width - 1)
        $ready = $ended -and $state.Ready
        if ($ready) { $part = 1; $detail = ''; $text = "Terra Imperii $($state.Version) is ready. Open it from the Start menu."; $edge = if ($big) { [Math]::Min($wide, $edge + [int][Math]::Floor($wide / 9) + 1) } else { $wide } }
        $final = $ended -and (-not $ready -or $edge -eq $wide)
        # The two signs around it ask new terminals to show the whole picture at once.
        $out = New-Object Text.StringBuilder "$escape[?2026h"
        if ($lines) { [void]$out.Append("$escape[${lines}A`r") }
        if ($big) { Add-Scene $out $edge; [void]$out.Append("$escape[K`n") }
        $line = ('{0,-26} {1}' -f $text, $detail)
        # Only the last sentence may take two lines, because nothing moves above it later.
        if (-not $final -and $line.Length -gt $wide) { $line = $line.Substring(0, $wide) }
        [void]$out.Append((Get-Bar $part ($wide - 5)) + "$escape[K`n$line$escape[K`n$escape[?2026l")
        # The picture is complete before its beat. So it appears exactly on the beat.
        # A late picture waits for the next beat. It leaves out a beat, and nothing jumps.
        $now = $clock.Elapsed.TotalMilliseconds
        while ($due -le $now) { $due += $length }
        # The sleep of Windows can end 16 ms late, so the last part is a short active wait.
        if ($due - $now -gt 18) { [Threading.Thread]::Sleep([int]($due - $now - 18)) }
        while ($clock.Elapsed.TotalMilliseconds -lt $due) { [Threading.Thread]::Sleep(0) }
        # Another window size: this picture does not fit any more.
        if ([Console]::WindowWidth -ne $width) { continue }
        $Host.UI.Write($out.ToString())
        $lines = if ($big) { $tall / 2 + 3 } else { 2 }
        if ($final) { return }
        $fresh--
        # While the last picture comes in, the old one stands still.
        if (-not $ended) { $beat++ }
    }
}

$state = [hashtable]::Synchronized(@{
        Key = 'list'; Text = 'Starting'; File = $null; Size = 0L; Work = $null; Fresh = $null; Target = $null; Old = $null; Version = ''; Ready = $false; Request = $null; Stream = $null
        Steps = [Collections.Queue]::Synchronized((New-Object Collections.Queue))
    })
$worker = [PowerShell]::Create()
[void]$worker.AddScript($install.ToString()).AddArgument($state)
# The picture needs a real console that understands the signs for colors and for the cursor.
$picture = -not $env:TERRA_PLAIN -and $Host.Name -eq 'ConsoleHost' -and -not [Console]::IsOutputRedirected -and $Host.UI.SupportsVirtualTerminal
$drawing = $picture
$job = $worker.BeginInvoke()
try {
    if ($drawing) {
        try { & $draw $state $job $art }
        # The picture failed, but the work goes on.
        catch { $drawing = $false; [Console]::Write([string][char]27 + "[0m`n") }
    }
    if (-not $drawing) {
        do {
            $ended = $job.AsyncWaitHandle.WaitOne(200)
            while ($state.Steps.Count) { Write-Host "$($state.Steps.Dequeue())..." }
        } until ($ended)
    }
    try { [void]$worker.EndInvoke($job) }
    catch {
        # Only the plain words, with no "Exception calling" around them.
        $reason = $_.Exception.GetBaseException().Message + ' Terra Imperii is not installed.'
        # The words can come from a server, so no control sign goes to the terminal.
        $reason = $reason -replace '[\x00-\x1f\x7f-\x9f]', ' '
        # A program that starts this needs a real error. A player at the prompt needs only the words.
        # Never `exit`: it would close the window of the player.
        if ([Environment]::GetCommandLineArgs() -match '^[-/](c|com\w*|cwa|f|fi\w*|e|ec|en\w*)$|\|\s*(iex|Invoke-Expression)') { throw $reason }
        $Host.UI.WriteErrorLine($reason)
        return
    }
    if (-not $drawing) { Write-Host "Terra Imperii $($state.Version) is ready. Open it from the Start menu." }
}
finally {
    # Also after Ctrl+C. The colors and the cursor come back first, because the work can need a moment to stop.
    if ($picture) { [Console]::Write([string][char]27 + '[0m' + [char]27 + '[?25h') }
    if (-not $job.IsCompleted) {
        # A program that waits for the network does not hear the stop, so the connection ends too.
        # Windows PowerShell needs the first line for it, and PowerShell 7 the second.
        try { $state.Request.Abort() } catch { }
        try { $state.Stream.Dispose() } catch { }
        $worker.Stop()
    }
    $worker.Dispose()
    # Here and not in the work, because a stopped program does not always end its own cleaning.
    for ($try = 1; $try -le 20 -and $state.Old -and [IO.Directory]::Exists($state.Old) -and -not [IO.Directory]::Exists($state.Target); $try++) {
        try { [IO.Directory]::Move($state.Old, $state.Target) } catch { [Threading.Thread]::Sleep(500) }
    }
    # An old game that did not come back is the only one of the player, so it stays.
    if ($state.Old -and -not [IO.Directory]::Exists($state.Target)) { $state.Old = $null }
    foreach ($rest in $state.Work, $state.Fresh, $state.Old) {
        if ($rest -and [IO.Directory]::Exists($rest)) { try { [IO.Directory]::Delete($rest, $true) } catch { } }
    }
}
}
