# The opening of Triunity Studios

The logo of the studio plays a short melody on the curtain when the game starts. The person chose the logo, the movement ("Mirada") and the melody ("Trío"). Do not change them without a request.

- **`score.json` is the one source of all times.** Each beat moves a sound and a part of the logo. Change it, and run `bun run studio`.
- **The eye blinks with no sound, and nothing sounds after the last letter.** The person wanted it so. `blinkSounds` and `answerSounds` in the score bring these two sounds back.
- **`logo.svg` is a copy.** Its master and the lossless melody are in `resources/brand/` of the repository `guplem/guplem.github.io`. Change the logo there first.
- **`melody.py` starts from a fixed state of its noise.** So it gives the exact sound that the person chose. A sound that you add must come after the others, or all the others change a little.
- **The result goes to** `src/Play/Opening/studio.json`, `src/Game/Curtains/Studio/melody.ogg`, and the two pictures in `src/Game/Interface/Studio` for the menu and the credits. Commit both with the source.
- **Look at it in the game:** `--curtain=yes --film=folder --film-pictures=yes`, as `docs/pictures.md` says.
