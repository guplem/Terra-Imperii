# Plan: comforts, and the switch of the coins (#357)

The steps, each with a failing test first:

1. **Rules of buying** (`Sim/Money/Comforts`). `PeopleKind.Comforts` is a list in order: pots, warm clothes, meat. A family buys the next one when it still has savings for two days of food. Homes far from a store that sells get none.
2. **Things wear out.** A pot at home breaks after a year. Clothes already last for two. So the demand never ends, and the potter and the weaver keep their work.
3. **The market** has pots and clothes on its tables. The order "Sells to families" of a store sells them too.
4. **A better home** costs savings, and needs one comfort first.
5. **The dream** (`Dream` on a person): who has no warm clothes saves for them. The panel has a bar, and the life gets a line.
6. **The wish of the people:** one at a time, with its count.
7. **Measure** 60 lands for 5 and for 15 years, then set the prices.
8. **Turn the switch on,** with the first sale as news, the texts of the page and `docs/product.md`.

Open decisions, all of an agent: the prices, two days of food, one year for a pot, and the price of a better home.
