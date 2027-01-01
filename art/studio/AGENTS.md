# The opening of Triunity Studios

The logo of the studio plays a short melody on the curtain when the game starts. The person chose the logo, the movement ("Mirada") and the melody ("Trío"). Do not change them without a request.

- **`score.json` is the one source of all times.** Each beat moves a sound and a part of the logo. Change it, and run `bun run studio`.
- **`blinkSounds` and `answerSounds` in the score** turn two sounds off: those of the blink, and the small high note after the last letter.
- **`logo.svg` is a copy.** Its master and the lossless melody are in `resources/brand/` of the repository `guplem/guplem.github.io`. Change the logo there first.
- **`melody.py` starts from a fixed state of its noise.** So it gives the exact sound that the person chose. A sound that you add must come after the others, or all the others change a little.
- **The result goes to** `src/Play/Opening/studio.json` and `src/Game/Curtains/Studio/melody.ogg`. Commit both with the source.
- **Look at it in the game:** `--curtain=yes --film=folder --film-pictures=yes`, as `docs/pictures.md` says.
