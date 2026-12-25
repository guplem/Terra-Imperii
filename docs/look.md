# The look

Read this before you make or change something that a player sees. The person dreams of a world that is a joy to look at: warm, alive, and drawn with care.

## Compare with these pictures

- **Outside:** `site/media/people.webp`. **Rooms:** `site/media/bakery.webp`. **Light:** `site/media/dawn.webp`, `night.webp` and `winter.webp`. **Panels:** `site/media/citizen-en.webp`.
- Put your new picture beside them. A new thing must look as if the same hand drew it.

## The style

1. **Low poly, but rich.** Simple forms with many good details, not empty boxes. Flat colors on the points of the model. No image textures, and no black outlines.
2. **Soft and a little thick.** Walls of 0.3 m, round edges of about 3 cm, nothing thin or sharp.
3. **Warm light.** Shadows are brown and soft, never black. `art/buildings/kit/bake.py` paints them into the models.
4. **Calm colors with few strong accents.** Cream walls, terracotta, straw, green. One blue shutter or red cloth is enough. Take a color from the palette of the kit. A new civilization has its own palette, with the same softness.
5. **Each building tells its work from far:** one clear outline, and a few large things in front, such as sacks, logs or an oven.
6. **Rooms are full of life.** A player opens a roof to look inside, so each room has furniture, tools and food in their place. Each thing has a use there, and never only fills the room.
7. **A little irregular.** Turn and move things a bit by hand. A perfect grid looks dead. Plants and stones stand in groups: a large one, smaller ones around it, and empty ground between.
8. **The ground is calm.** It carries the picture. In autumn the trees are the feast, and the grass is only a bit dry.
9. **The size of people rules:** an adult is about 1.7 m, a door 1.1 by 2.05 m, a window about 0.8 by 0.95 m.

## Faults that the person sees at once

- **Things that float, sink or cross.** Each thing rests on something.
- **Flicker,** when two faces lie in one plane. Keep 5 mm between them.
- **Things that jump** into the picture or change their form at once.
- **Mist, snow or light that touches only some things.** Each new shader takes part in the weather (`src/Game/AGENTS.md`).
- **A tool that hits the air,** or feet that slide.

## Judge it like the person

Look from near, from the usual height and from far. Look at noon, at sunset, at night and in winter. Look at it in motion. Then ask: would somebody make a picture of this to show it to a friend? If not, improve it before the review.
