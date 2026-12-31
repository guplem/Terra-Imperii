# Prepare a computer or a cloud machine

You need Git, the GitHub CLI and [Bun](https://bun.sh) 1.4.5 or newer. The script installs the rest.

```sh
bun install
bun run setup            # .NET, Godot, the export templates and Blender: about 2 GB to download
bun run setup dotnet     # enough for the rules, the scripts and `bun run check`
```

The tools go in `~/.terra-imperii/tools`, and all copies of the repository share them. Set `TERRA_TOOLS` to use another folder. The script needs no administrator, and it checks the hash of each download. `scripts/tools.json` holds the versions.

## Music

Only `bun run music` needs this. The finished music is in the repository, so the game does not need it.

- **Python 3.10 or newer with numpy:** `python -m pip install -r art/music/requirements.txt`
- **ffmpeg with libvorbis:** `winget install Gyan.FFmpeg` on Windows, `sudo apt-get install -y ffmpeg` on Linux.

`bun run check` runs the tests of the music, of the movements of combat and of the shapes of the models when it finds Python with numpy. If not, it says that it skips them.

## Maps of the real Earth

Only `bun run maps` needs this. The finished maps are in the repository.

- **Python 3.10 or newer with numpy,** as for the music. `bun run check` runs the tests of the maps with it too.
- **.NET and Godot:** the game draws the maps and the pictures of the cards.
- **Network:** `www.ngdc.noaa.gov` and `storage.googleapis.com`. The large files go in `~/.terra-imperii/sources`. Set `TERRA_SOURCES` to use another folder.

## Cloud machine

A cloud session runs on Linux. Use this as the setup script of the environment:

```sh
sudo apt-get update
sudo apt-get install -y --no-install-recommends unzip zip xvfb mesa-vulkan-drivers libegl1 clang zlib1g-dev ffmpeg python3-numpy
command -v bun || curl -fsSL https://bun.sh/install | bash
export PATH="$HOME/.bun/bin:$PATH"
bun install && bun run setup dotnet godot
```

The cloud keeps the result only when the script needs less than about 5 minutes. So it leaves out Blender and the export templates. Run `bun run setup blender` or `bun run setup templates` in the session when the task needs them.

- **Network:** add `builds.dotnet.microsoft.com` and `download.blender.org` to the allowed domains of the environment. `github.com` and `api.nuget.org` are in the default list.
- **GitHub:** `gh pr` and `gh issue` fail, because they use GraphQL. Use `gh api` with REST, or the GitHub tools of the session. Only those tools can turn a draft into a ready pull request. Without them, close the draft and open a new one from the same branch with `draft=false`.
- **Auto-merge:** run `gh api -X PUT repos/guplem/Terra-Imperii/pulls/<n>/ccr/auto_merge -f merge_method=merge`. It works only in a cloud session, and only while a check still runs: GitHub answers "clean status" when all checks have passed already. So mark the pull request as ready and turn on auto-merge directly after your last push, and not after the checks. When it fails, write "ready to merge" in the pull request, and a session on the computer of the person merges it.
- **Pictures:** the machine has no graphics card. Run `xvfb-run -s "-screen 0 1920x1080x24" bun run capture`. The processor draws the picture, so it is slow. The previews of the models in Blender need `libegl1`, and no `xvfb-run`.
- **Speed:** never measure FPS on a cloud machine. The number says nothing about the player's computer.

## macOS

A Mac with Apple Silicon can build and play the game. It needs the command line tools of Apple: run `xcode-select --install`. The setup leaves out Blender on a Mac.

**Windows on the screen:** nothing hides the windows of the game on a Mac. So `capture`, `motion`, `play-test`, `benchmark` and `bun run godot` show them. An agent asks the person before it runs one of them.

`bun run build` signs the app with no certificate. That is enough: the protection of macOS stops only files with a mark that says "downloaded", and `curl` and the updates of the game set no such mark.

## Windows

`bun run setup` also builds `OutOfSight.exe` in the tools folder, with the C# compiler of Windows. It starts a program on a hidden desktop, so the windows of the game never cover your work. `bun run play` shows its window. The person can set `TERRA_SHOW=1` to see the windows of the other commands too, for example for the Godot editor (`bun run godot -e`). An agent never sets it, because the person works on this computer.

The native launcher needs the C++ Build Tools of Visual Studio 2022. Only `bun run build` uses them.
