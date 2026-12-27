# The page of the city chest (#354)

The switch of the coins stays off in `main`. All of this lives on the `Chest`, so a city with no chest plays as before.

## Steps

1. **Rules** (`src/Sim/Money`): `Budget` (the choices of the player), `ChooseCoins` and `HoldFeast` (the two orders), the tax of each evening, the mood from money with a floor and a ceiling, the work that goes first.
2. **Memory:** the chest keeps its last days, and each purse its last year. The forecast plays them again with another choice. It changes nothing.
3. **Words** (`src/Play/Money`): the sheet of the page, in English and Spanish.
4. **Page** (`src/Game/Money`): the ring, the controls, the open sites, the far homes, and behind the arrow the chart and the stores.
5. **Notices:** the chest falls, and the chest is full.
6. **Measure:** `measure-rules` gets the choices as options.

## Decisions of an agent

- A step of a price is a quarter, and a step of the pay is a fifth. Then each price is a whole coin, as the issue shows it: 3, 4, 5 and 6, 8, 10.
- The forecast is the last year again, with another choice. Seasons are in it, and it needs no chance.
- Pots are the first comfort. Their control shows when the city can have pots.
