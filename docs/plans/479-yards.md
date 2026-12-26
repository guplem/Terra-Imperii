# The ground around a building (#479)

One system: the model says the form of its yard, and the game draws the ground.

1. `furniture.ground` draws no plate outside a room. It remembers the outline. Each model gets the object `Yard`: the outline around its yard and around all that stands on the ground.
2. `SiteGround` (game) is the ground of one building: on flat land and below a hut, trodden earth that rises softly to the floor. Below other buildings on a slope, the stone base, with earth up to its edge stones.
3. `LandView.FloorAt` knows this ground, so feet, goods and animals stand on it.
4. A real floor keeps its faces. The alpha of its color says what it is made of, and the shader gives it a texture.
5. Tests: each floor and each foot is on the ground of its building, for all models. No large low face has no texture.

Open decisions, taken by an agent: the soft plates of all peoples go away, also the pale plazas. A yard inside walls stays a floor.
