# The crowd

- The crowd knows nothing about the rules. It moves each person from the last `Crowd.Show` to the newest one.
- In a game, `Play/PeopleView.cs` calls `Show` for each picture, so nothing is late. Only `PeopleDemo` without a parade calls it at each tick.
- A tool hits at each whole number of `Progress`. The other clips begin at their most clear moment.
- **A fighter:** `Gear` draws the armor and the thing in the left hand. The armor is a second mesh with the row of its person, so it costs nothing for the others. `PersonView.Tool` and `PersonView.Left` choose the arms (`CutRight` or `CutRightSpear`).
- `--people=270 --parade=fight` shows each movement of combat. `--parade=CutRight,Fall` shows only some, and `--eyes=1` shows them from the eyes of the first person. `--aside=2.5` shows this person from the side, and `--person=9` takes the ninth one. Each row has 10 people.
- **Another people:** `Look.Clothes` chooses the model file. The crowd reads it when the first person of that people comes, so a city pays only for the Romans and its own peoples. The clothes and the colors are data in `Wardrobes.cs`. `WearRules` says what goes away below a hat, a helmet or armor. A test checks that nobody wears a thing that the models do not have.
- **The way of a person** comes from the table in `Manners.cs`, and stays the same until the age changes it. `Manners.Hurry` mixes the brisk walk into the calm one when the person is too fast for calm steps. A test limits the steps in a second at the speeds of `Body.Pace`.
- `--people=30 --parade=street` shows a street with the speeds of the rules on grass, and `--on=road` with those of a road.
- **Looks:** `CrowdGaze.cs` says who is near a person, `Play/Gaze/Attention` chooses whom to look at and for how long, and `Play/Gaze/NeckTurn` turns the eyes and the head. A new movement keeps its own head until `Person.IsHeadFree` has it. `--people=2 --parade=meet` shows two people who meet, and `--at=370,420` puts them away from the village.
- `--people=60 --looks=greece` (or egypt, carthage, people) shows any people in a picture.
- The models come from `art/people`. Run `bun run people` to make them again.
