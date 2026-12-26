# Clay, pots, and an oven that burns wood (#342)

## Steps

1. Rules: the good `Clay` and its zones, the clay pit, the potter, the pots, the oven, and one fire for all work.
2. Computer cities: they dig clay as they dig stone, and nobody waits for it for ever.
3. Play: the menu, the goals, the texts in two languages, the search for clay.
4. Models of the clay pit, the potter and the oven, with a pot and a lump of clay. The red ground, and its sign on the map.
5. Measure: `--seeds=60 --years=5`, `--starts=20`, `--costs=20` and 1,000 people, on `main` and here.

## Decisions of an agent

- **The bakery stays, as the later kitchen of stone.** The oven takes its key and its place in the goals. The bakery stands on the next page, so a city with no clay still has a way to bread. In Rome it burns wood too, because bread needs fire, but its thick walls keep the heat: one log goes twice as far.
- **Egypt changes nothing** until it can get the new goods.
- **A log burns by the clock,** as at home (`Hearth`). The work takes a new log only when the fire is out.
- **When the homes lack wood for the winter, no work gets a log,** and a home can take the logs that lie at an oven.
- **Pots never break.** A store takes 15 of them, and a home one. Then the potter helps to carry.
