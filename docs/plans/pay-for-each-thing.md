# Pay for each thing, or for the day (#525)

1. **The rules** (first pull request): `PayRules` has one row for each kind of work, one number for the city (`PayBase`) and one for a place (`OwnPay`). `Wages` counts what a person did, and `WageSystem` gives the coins at the end of a task. `LoadPast` remembers where a load lay, so no loop gives coins.
2. **The screen** (second pull request): the pay in each panel, the list on the page of the chest, the control for an exact number, and who earns little and why.

Open decisions, and how to find the answer:

- The first numbers: measure what one unit cost on `main` with pay for the day, in 20 cities.
- A site counts the work of the plan, and not the units of its goods. A stone bridge has thirty times more work for each stone than a road.
- Who gets poor: the part of the families that earn less than their food and wood cost, on `main` and here.
