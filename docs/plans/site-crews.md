# A site is a place of work (#521)

1. `Money/Shops.Jobs` says four for a site and for a demolition, and one for a cell of a road or a canal. `Job` holds a site as it holds a workshop.
2. `Work/Crews.cs`: the people of a site, the next cell of the same work, the end of the work.
3. `TaskBoard` gives the work of a site only to its people: trees, build when goods are there, else fetch. The search for the goods stays the one of the board.
4. `Openings` calls people to sites, from the free helpers and from places with nothing to do. One at least stays free to carry for the others.
5. Who came alone and found nothing for a minute leaves (`Waits`). Who the player sent waits beside the site.
6. One click: work here. One row of people in the panel. True words for who waits.
7. Measure, then correct `CostEstimates`.
