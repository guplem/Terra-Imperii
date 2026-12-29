# The square (#538)

A place of work where the city deals with its neighbors. This plan goes away before the merge.

## Shape

- One list for the city: each order is a `Deal` with the new state `Waiting`. It becomes `Offered` when the messenger leaves, and then `Agreed` or `Refused`. So there is no second kind of order.
- `Squares` says which goods lie there for which deal. It counts them again from the deals and the stock, so nothing can go out of step. `Gathered` on each square says how much it calls for.
- `SquareWork` sends the workers: with an order, for goods that a neighbor owes us, or with a present. `Journey` moves them, as before.
- Who gets something fetches it (`Purpose.Fetch`). Who gives a present brings it (`Purpose.BringGift`). Both cities have the same rule. `Agreement` stays only for debts.

## Steps

1. Sim: building, list, goods, journeys, pay, computer cities, saves, network.
2. Play and Game: words, panel of the square, "+ Tratar", the deal window, the flag at the stack.
3. Model, sounds, menu picture.
4. Docs, robot games, pictures, measurements.

## Decisions of an agent

- The list belongs to the city and each square shows it. So a square that is taken down loses no order.
- "✕" on a row takes the order back before the answer. After a yes it only closes the row, and the deal itself ends on the page of the neighbor, with its price first.
- A messenger who gets lost does not end the order. It waits for the next morning.
- A refused order leaves the list alone after a season.
- The pay is for each trip: 25 coins, and 5 to bring a load to the square. The player can change it to the day.
- A computer city that never saw our square sends somebody to look at our city every two days.
