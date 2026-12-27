# The music and the sounds

`bun run music` builds each file in `src/Game/Audio/Music/` and `src/Game/Audio/Sounds/`. Never edit an OGG file. Change its score or its recipe, build it, measure it, and commit both together.

| Path                     | Content                                                                     |
| ------------------------ | --------------------------------------------------------------------------- |
| `scores/<civilization>/` | The pieces of a civilization. One file for each piece.                      |
| `scores/sounds/`         | Short sounds with notes: horn calls, the fanfare.                           |
| `recipes.py`             | The sounds of nature and work, and how many variations each has.            |
| `synth/`                 | The instruments, the makers of the sounds, the room and the last mix.       |
| `score.py`, `perform.py` | The first reads a score. The second plays it with small human errors.       |
| `measure.py`             | Pitch, decay, loudness, clicks, bands of frequency, and pictures of a file. |

## How to change the music without ears

1. Run `bun run music <name> --parts`. `morning` means that piece of every civilization, and `roman/morning` only one. It shows the loudness of each instrument.
2. Run `python art/music/measure.py <file.ogg> --pictures <folder>`, and open the pictures.
3. Keep a piece at -18 LUFS, with a true peak under -1 dB, no clicks, and 20 dB less energy from 2 to 5 kHz than in total.
4. Run `python art/music/measure.py instruments` after a change to an instrument.
5. Save the new version for the person with `bun run save-progress`. Only a person can say if it sounds good.

The same score always gives the same file on the same computer. The seed in the score picks the small human errors.

## The format of a score

```
title    A morning in the city
output   Music/roman/morning
mode     d dorian
tempo    63
loudness -18
seed     202
tail     7

part lyre lyre pan 0.2 level 0 space 0.34

phrase tune
  mf a4:2 g4:.5 a4:.5' | c5:1 r:1

section street 12 tempo 0.9 slow 3
  lyre  p tune r:1 mf tune^+2
silence 2
```

- **`;`** starts a comment. **`|`** marks a bar for the reader only. An indented line holds music.
- **Header:** `mode` works as a key signature: in `a dorian`, `f4` is F sharp. Use `f#4`, `bb4` or `f=4` for another note. `tempo` is in beats per minute. `tail` is the time for the last echo, in seconds.
- **`part <name> <instrument>`:** `pan` goes from -1 to 1. `level` is in dB. `space` is the share of the room, 0 to 1. The instruments are `lyre`, `kithara`, `harp`, `kinnor`, `aulos`, `flute`, `long-flute`, `clarinet`, `cornu`, `tuba`, `choir`, `voices`, `drum`, `cymbala`, `sistrum`, `hands` and `knock`.
- **Note:** `<pitch>:<beats>`. `d3+a3:4` is a chord. `r:1` is a rest. Middle C is `c4`.
- **Stroke:** `dum`, `tek`, `ka` and `roll` for the drum. `clash` and `touch` for the cymbala. `shake` for the sistrum. `wood`, `stone` and `tap` for the knock. `clap` (a group) and `pat` (one person) for the hands.
- **Mark after a note:** `'` a short note above first, `,` a short note below first, `%` a shake, `/` a slide or a slow chord, `!` stronger, `_` short.
- **Loudness:** `ppp` to `ff`. `p->f` grows until the next mark. A mark before a phrase moves the whole phrase.
- **Phrase:** write its name to play it. `tune*2` plays it twice. `tune^+2` moves it two steps of the mode. `tune~` plays it as a second player who does not follow each note (heterophony).
- **`section <name> <beats>`:** its lines play together. `tempo` multiplies the tempo. `slow` is the number of last beats that slow down.
- **Winds** play notes without a rest between them in one breath. Write a rest where a person must breathe.

## The style of each civilization

Two civilizations must never sound alike in their first ten seconds. `docs/music/` says what archaeology proves for each new one, and what we invent.

| Civilization   | Instruments                                                 | Pulse                                     |
| -------------- | ----------------------------------------------------------- | ----------------------------------------- |
| `roman`        | lyre, kithara, aulos, flute, cornu, choir                   | Calm, with a dance in seven               |
| `egyptian`     | harp, long flute, double clarinet, claps, sistrum           | Slow waves, and work songs with an answer |
| `greek`        | kithara with the tune, aulos with a held note, small voices | The feet of the verse                     |
| `carthaginian` | kinnor, aulos with a held note, frame drum, small cymbals   | Uneven bars: 3 + 3 + 2, 3 + 2 + 2 + 3     |

## A piece that a player hears for hours

- Give it one tune that a person can sing, and leave silence between its phrases.
- Begin softly, and let the end ring out. Any piece can come next, after 10 seconds of silence or more, so its key does not matter. `src/Play/Hearing/MusicOrder.cs` chooses it.
- The names mean something: `theme` opens the start menu, `morning` prefers the morning, and `evening` the evening. A new piece also needs its name in `src/Game/Audio/MusicLibrary.cs`.
- After a change to the harmony, run `python art/music/harmony.py`. It lists the half steps and tritones between two parts, with the ring of the strings. A half step of 0.9 seconds or more fails the tests. A shorter one is fine only when the tune passes through it.
