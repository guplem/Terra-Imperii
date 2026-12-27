# Plan: people hunt (#343)

Two pull requests: first deer and rabbits, then wild pigs.

## Steps of the first pull request

1. `Sim/Herding/HerdKinds`: one table of herds. Sheep are its tame row. Deer and rabbits are its wild rows.
2. `Sim/Herding/WildHerd`: a wild herd has its kind, its animals, its home and one straight walk. `Herds.Spot` gives the place of each animal, so the rules and the picture agree.
3. `Sim/Hunting`: the throw, the spear that lies there, the animal that fell, the steps of a hunter, and what the camp looks for.
4. The goods: meat, a wooden spear and a stone spear for the hunt. The spear is a tool, so racks, wear and the bench work as for an axe.
5. The hunters' camp of Rome, its ground picture, its words, the click, the panel of a herd and the hand of a led person.
6. The model of the camp, the throw of a person, the fall of an animal, and the pictures of the goods.
7. The picture reads the herds of the rules.
8. Measure the first winter and 1,000 people. Then the web page, the reviews and the merge.

## Open decisions

- The young are free: hunters leave them and one grown pair.
- A spear flies, lies there, and the hunter fetches it.
- A herd that a city never saw is unknown to its hunters.
