# Donkeys, ox carts and the stable (#61)

This plan goes away with the merge.

1. **Rules.** `Donkey` and `OxCart` are rows of `CarrierKinds`. A `Beast` is a component of the same entity: how far the animal is from its yoke to its place in the stable, and until when it has eaten. `Yard` knows the places before and in the stable. The leader walks beside the heads of the oxen, so `Hitch` learns a side.
2. **The stable.** A building with the role `Stable`, no jobs, and room for straw. It has one donkey, two oxen and their cart. The rows of a people say which ones.
3. **The picture.** `CartsView` draws each kind. `TeamView` draws the animals with `HerdView`. Models come from `art/animals` and `art/buildings/stable.py`.
4. **Words, panel, direct control, demo, docs.**
5. **Measures.** The quarry 300 m away, 60 cities of 5 years, a tick with 1,000 people, triangles.

The places, in metres from the middle of the stable (site 10 by 6; aside goes to the right of who looks at the front, ahead goes out of the front):

| Place            | aside | ahead |
| ---------------- | ----- | ----- |
| Donkey, in stall | -3.1  | -0.7  |
| Donkey, outside  | -3.1  | 4.3   |
| Oxen, in stall   | 2.9   | -0.3  |
| Oxen, under yoke | 2.9   | 5.0   |
| Wheels of cart   | 2.9   | 7.4   |

Open decisions, all taken by an agent: the animals come with the stable, as the sheep come with the sheepfold. They never die of hunger: without straw in winter they are slow. A pair of oxen under one yoke, because that is the cart of the Romans. The computer cities build no stable yet.
