# Goods between cities go one time (#536)

1. A neighbor with a real need offers a deal: `Sim/Deals/NeedOffers.cs`. Hunger, no wood for the winter, no place to dig a material, or hungry people in the other city. One such offer in a season from each neighbor. A no makes the pause longer.
2. A load of a deal gives what the trade gave: patience (`RelationPart.Trade`) and knowledge (`Discovery.Trade`). The end of the deal gives trust.
3. `DealKind.Tribute`, `DealKind.Trade`, `Purpose.OfferTrade` and an `Agreement` with nothing owed go away. A frightened city pays one time.
4. An `Agreement` gets a last day, so no payment hangs when its carriers get lost.
5. A step of the saves ends what repeats, with no blame.
6. The texts, the page of the deals, the robot games, `docs/product.md`.

Open decisions, all of an agent: see the PR.
