# Plan: all notices in one list (#543)

1. `src/Sim/Notices`: each notice has one true thing. `NoticeThings.Of` finds it at the time of the click.
2. The save step drops the old notices. The rules write the ones that still count again.
3. `src/Play`: one list, one order, a short line for each kind, and the next step for the panel of the selected thing.
4. `src/Game`: the list, the click that selects and follows, and the button in the panel.
5. The camera keeps a person in the middle at the highest speed (#428).
6. Robot games, words in both languages, docs and pictures.
