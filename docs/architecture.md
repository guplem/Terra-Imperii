# How the project works

Read this before a change that touches more than one folder of `src`.

## The parts

```
src/Sim    the rules: the truth of the game. Whole numbers, no Godot, no clock of the computer.
src/Play   what a player can do and read. It knows Sim. No Godot, so tests need no screen.
src/Net    the messages between computers that share one city. It knows only Sim. No Godot.
src/Game   Godot: draws, plays sound, reads input. It knows Sim, Play and Net.
src/Updates, src/Launcher   the new versions. They know nothing about the game.
```

`Sim` never knows `Play`, and `Play` never knows `Game`. Ask three questions to find the place of new code:

1. Must two computers agree on it? Put it in `Sim`.
2. Can a test check it with no screen? Put it in `Play`.
3. Only then put it in `Game`.

A new part needs its test project in the list of `scripts/lib/check-plan.ts`. Without that line, its tests never run.

## From a click to the picture

1. `Game/Play/Controls` gets the mouse, and `Pointer` finds the thing under it. A left click only selects. `Shortcuts` gets the keys, and `Play/Keys` says which action each one is. Both call `PlayState`, which has one method for each thing that a player can do.
2. A command becomes an **order**, which is only data (`Sim/Orders/Order.cs`). `Play/Orders` chooses the order that fits, such as "chop this tree". The screen never changes the world in another way. The same function answers before the click: `DeedWords` makes the words from the orders, and `Preview` says when they come. `SmartClick.All` has every action of a place, and `DeedMenu` is the list of a long right click. So a new answer needs its words in `DeedWords.Rows`. With Shift, `AddStep` puts the same order into the `Chain` of the person (`Sim/Orders/Chains.cs`). `PlanSystem` begins each step as the order alone, so only the step of now keeps goods and room. `Plan` in `Play/Orders` adds the clicks that still wait for their tick.
3. In the next tick, `OrderCheck` accepts or refuses it. A refusal has a reason, and the player reads that reason.
4. The world runs ten ticks in a second. Its **systems** run one after another and change **components** of entities.
5. `GameClock` keeps the last two ticks. The views (`CityView`, `PeopleView`, `GoodsView`) draw a moment between both, so movement is smooth. People move in each picture. The other views look at `world.Revision<T>()` and work only after a change.
6. The panels read the world, and `Play/Words` makes their texts.

**`Sim/Core/Calendar.DaysPerSeason` says how long a season is.** A rule that means a season or a winter says `TicksPerSeason`. A rule that nobody must wait longer for counts in days or in `Calendar.FourDays`. A save of an older calendar goes through `Saves/LongerSeasons`: when the number changes again, that step needs a new one after it.

`Sim/Village.cs` holds the first village. `Game/Play/Demo.cs` makes the cities of the pictures.

## The history of the city

`Sim/History` keeps the past of the first city, as two components of the land. `GoodsLog` counts each good that appears or goes away, at the place where it happens. `HistorySystem` takes a `Sample` in each quarter of a day. All its counts are totals since the start, so a chart takes the difference of two samples. `Play/History` makes the charts and the sentences, and `Game/History` draws them. A new value of the charts is a new field of `Sample`: it needs a step in `Sim/Saves/SaveSteps.cs`.

`Statistics` counts what each city finished since its first tick, also the computer cities. It stands at the entity of the city, and at the land for the first one. `GoodsLog` is no such count: its `Made` also has what comes back from a site or an old building. To add a statistic:

1. `Sim/History/Statistic.cs`: its name, at the place where the page shows it. When people make, dig, gather or eat the thing, a row in `StatisticKinds` with the deed and the goods counts it. For all others, call `Statistics.Add` where the thing is finished.
2. `Play/Words/en.json` and `es.json`: `statistic.<name>` and `statistic.<name>.help`, which says what counts.
3. `Game/History/StatisticSigns.cs`: its picture.
4. When it shall bring knowledge: `Practice.OfLesson` says what one lesson counts for, and the words are `practice.<name>`, `lesson.<name>`, `counted.<name>` and `idle.<name>`. `PieceCount.Works` says who does this work.

The saves keep the names, so a new one needs no step.

## The notices

`Sim/Notices` finds the problems of the first city, and `News.Report` tells what happened at the place where it happens. Each `Notice` keeps the number of its person or place, the neighbor and the piece of knowledge. `NoticeThings.Of` says what is true at the moment of the click, because somebody can die or go away: first the thing, then the second one, then the school or the store. `NoticeRules` says which notices join. `Play/Words/RuleNotices` makes the words, `WayOut` finds what helps against a lack of wood or food, for the words and for the button. `Remarks` adds what a building waits for, and `NoticeList` gives the order and the rows in sight. A new kind needs its thing, a `notice.` and a `short.` text in both languages, and a look at `RuleNotices.LengthOf`. `NoticeListTests` goes through all kinds.

## The story of a life

`Sim/Lives/LifeBook` writes a line at the place where the event happens, such as `LifeSystem` for a birth. A line keeps names as `Named`, because the other person can be dead. `Play/Stories` makes the words at the moment of reading. `StoryNews` takes the news of a favorite and of the family from the same lines, the graves and the wounds, so the rules keep no list of it. `FavoriteRows` says which notice of the rules is about a favorite, and which events it tells already. `Favorites` knows who is family. A new event needs a value in `LifeEvent`, its words, and a line in the tests of both.

A dead person becomes an entity with a `Grave` and the same `Life`. `Graveyard` finds the place, `GraveSystem` invites the family, and `Game/Graves` draws it.

## What a building costs

`Sim/Costs/CostEstimates` says the work of a building before anybody begins it: to carry, to build and to cut the trees. The pointer, the menu and the sites ask it, and a mind of a computer city can ask it too. It changes nothing in the world. Goods that somebody already brings are not missing. `SitePlanSystem` keeps the plan of each new site before the first carrier leaves. `SiteWorkSystem` counts the true work of each site in ticks of the people, and the ready building keeps it as `SiteWork`, beside the plan. A cell of a road or a canal has no plan and forgets its work. `Play/Words/WorkWords` says the ticks as the whole work of one person. Coins (#353) are the same ticks in other words, so they need no second count.

`bun run measure-rules --costs=20` plays 20 cities and compares the plan with the truth. Do it after a change of the walks, of the carriers or of the builders, and correct the constants of `CostEstimates`.

`FirstSite` marks the one site that the player wants before all others. `SiteOrder.IsBefore` says which site gets its goods first. `SiteCalls`, the estimate and the words of a site ask it.

## Who builds

`Crews` in `Sim/Work` has the people of a site. A site and a demolition are places of work, so their people have a `Job` there, as in a mill. `SiteCalls` says how many people have something to do at each site, also when the goods still lie in a store. `HireSystem` gives them a place through `Openings`, as for each other workplace. The `TaskBoard` offers the work of a site only to its people: the trees, then to build with the goods that are there, then the next load. When a site is ready, `Crews.Finish` frees them. In a road or a canal they go on with the next cell. `Waits` marks a person who found nothing to do there. Who came alone leaves after half a minute.

## The money

`Sim/Money` has all rules of the coins, in hundredths and in whole numbers. `MoneySystem` gives each city its `Chest`, also in an old save. Before the first market has a seller, all of these rules do nothing.

- **One chest, and one `Purse` for each family.** The purse is a component of the head of the family (`FamilyUnits.HeadOf`). `Purses` is the only place that moves its coins. Change a family inside `Purses.Marry` or `Purses.Bury`, or its coins get lost.
- **`PayRules` says what a work pays.** `BuildingKind.Pay` has the usual numbers of a place, and `PayRules` those of a site and of a soldier. `PayBase` is the choice of the player for the city, and `OwnPay` for one place. So a new building needs one more property in its row.
- **`Wages` counts what a person did:** units on a shelf, a part of a batch or a part of a wall. The actions call it at the moment of the work. `LoadPast` says where a load lay before, and `PaidGoods` which units of a place already had their pay. A new way to move goods must call both, or a circle gives coins. `PayLoopTests` has one test for each circle.
- **`WageSystem` pays** at the end of a task, for what `Wages` counted or for the ticks since the last pay. `PlaceParts` in `Sim/Work` takes the words "work" and "use" of the panels from the same rule. A new `ErrandKind` or `Deed` needs its line in `PlacePartTests`. `Stint` keeps the task with its rate, and the work that nobody paid yet, `SitePay` the coins of a site, and `Till` the cost, the sales and the units of a place. A place has no money of its own.
- **`Shops` says who sells,** and `Sales` moves the coins when goods change hands. The needs, the keeper and the task board ask `Terms` where a family may take a good. A home with no open store near takes it from each store, for nothing. `Terms.IsGiven` says when the city gives a good for nothing. Then `KeeperPlan.Wishes` limits what the home gets from everybody, also from a carrier, and `NeedPlan.Plainest` chooses the food.
- **`Comforts` says what a family buys with its savings:** `PeopleKind.Comforts` is the ordered list of a people, `Good.IsComfort` puts a good in the group of the comforts, and `HomePrice` is the price of a better home. `Terms.Next` gives the one thing that the family buys now. `Dreams` gives a person a `Dream`, and `Crockery` breaks the pot of a home after a year. A new comfort is a good with a price, and one more word in the list of a people.
- **`PriceRules.At` says what a good costs in a place.** `Budget` has the `Prices` of the city and the step of the tax, and the component `Prices` has those of one store. Only prices that are not the usual ones are there. The orders are `ChoosePrice`, `FixPrice`, `FreePrice` and `ChooseTax`. `Terms.ShopFor` chooses between two stores with other prices. It counts with the way that `NearShops` keeps, so it never searches one. In a city where no store has an own price, it does nothing. `Payers` says how many families can live with a price.
- **`CoinMood` is the only place that says what the money adds to the mood.** `FeltPay` is its part about the pay: it compares what a family earned with the usual pay, and `FeltPay.IsUnpaid` says who thinks of leaving because of it. `BetterPay` in `Sim/Work` sends people to better paid work, and its `PayWish` says why. With the usual numbers it does nothing. `CityFeast` is the feast from the chest, with the order `HoldFeast`.
- **`CoinYear` is the look into the future.** The chest keeps its last days in `Past`, and each purse its last days at usual prices (`PurseDay.AtBase` for each good, and `AtOwn` for what came from a store with its own price), with the pay that the numbers of the player promise. `CoinYear` plays this year again with another `Budget`. It changes nothing and uses no chance. New families, and what people then do in another way, are not in it.
- **The page** is `ChestPanel` in `Game/Money`. `Play/Money/CoinSheet` has all of its words and numbers, `CoinReasons` says why the chest falls, and `OpenSites` what the sites still cost. `PriceSheet` has the prices, and `PricePart` draws them there and in the panel of a store.
- **The pay on the screen:** `PaySheet` in `Play/Money` gives one row for each work of the city or for one place, and `PayWords` its words. `PayLine` draws the row in the panel of a place, and `PayNumbers` the controls, there and on the page. `NumberSlider` in `Game/Interface` is the control for an exact number. It knows nothing about coins, so another number can use it.
- **`PayMood` says what a pay does to people,** below the slider and in the panels. **`LowPay` says why a person earns little.** A new cause needs its line there, and the words for the cause and for what helps.
- **`MoneySystem` is slow:** it begins the pay and the sale, takes the tax in the evening, strikes coins for new families, sets the part of the pay that the chest can give, and finds the near stores of each home.

A coin must come from somewhere and go somewhere. `CoinTests` counts all of them for a year, and `measure-rules --seeds` stops when they do not add up.

## The least and the most of a place

`Sim/Buildings/Shelves.cs` has one rule for all places. `ShelfRules.Of` gives the least and the most of a good in a store, a workshop, a site or a home. `Storage.Limit` is the most, and `Storage.Wants` compares with the least. The component `Shelves` exists only when a player fixed a number. Without it, a store has its part of the goal of the city (`Supply.Part`), and a workshop asks until it is full.

`Supply.Goal` is the sum of the least numbers of the stores. `StoreNeeds` moves goods between stores: `HomeSystem` writes the nearest store of each home (`NearStore`), and each store with homes near it keeps the least that they need (`StoreNeed`). A far place to live has no object of its own, so ask these two and never make one. `LongHaul` says when a walk from store to store begins and for how much, and why a store with little food gets none now. The warning reads the same answer, so its words stay true. `TaskBoard` makes four kinds of offers from the numbers. A place below its least calls for a good. A store wants each good up to its most, which is its goal: only its own people see this offer (`TaskBoardGoals`). Goods that lie outside go to a store, and one that is far from its goal seems nearer. A store over its most gives the rest away. Goods go from store to store only for a number of the player or for the homes near a store, and never below the number of the other store. So two stores cannot push the same goods back and forth.

A new wish for goods is one of these two numbers, and never a second system. `Play/Goods/ShelfRows` makes the numbers of a panel, and `Game/Interface/ShelfList` draws them: bars in a store and for an open good, and counts in a workshop.

## What the player asks a place for

`Sim/Asks` holds the list of a place: `AskList`, with at most six lines. A line makes a number once, keeps a number, never stops, or calls people who bring a good. `BuildingKind.Recipes` says what people can make. A building with one recipe has no line to make goods, because its shelf already says when it stops. With several, `Making` holds the good of now and the materials that people bring. Ask `AskRules.Now` for the recipe of a place, and never the row. With no line, `AskRules` takes what the city lacks most.

- **Keep** has no number of its own: it is the most of the shelf.
- **Bring** is an offer of `TaskBoard` for so many units. Each `Put` into the place counts.
- **The arms** in the hands of soldiers keep their place, so nobody makes others for them (`AskRules.RoomToMake`).
- **A place to train** has a `Drill` in its row: how many people practice there, the arms that the builders make, the room for each arm, and if its arms can go to another city. `BuildingKind.HasChoice` is true for it also with one recipe, so its people take what the city lacks (`Storage.ArmsWanted`).

`Play/Asks/AskRows` makes the lines of the panel, and `Game/Interface/AskTable` draws them. A new workshop with several goods is only a row with several recipes.

## Pick-up points and the people of a store

A pick-up point is a place that makes goods, with its own shelf: the stack of a wood camp, the stones of a quarry, the sacks of a farm. `BuildingKind.Gathers` with `OutputLimit` makes one, and `Storage.Offers` opens it for everybody. `OwnWork` brings the logs of a tree to the stack, and `TaskBoard` leaves them to the cutters until the pile is old. `PickUps` knows which places are full and since when.

At each place of work that is no site and no store, its people bring what it needs before their work. `Planner.BeforeTheWork` asks: first the own home in need, and then `TaskBoard.ForOwn` for the next load. It asks before the first piece of work, and again between two batches. The numbers are those of `Storage.Wants` and of the list of the player, so a new workplace needs no line for it.

`WorkGoods.AreThere` says if a place has something to work with, and `Openings.HasWork` sends nobody to a place without it. Who has nothing to do there gets the component `Waits`, and `HireSystem` ends the job after `LongPatience`. The words use the same question, so an empty mill with no grain says "waits for grain".

`StoreLook` looks at what waits for each store every ten seconds. `StoreWork` keeps the answer in the component `StoreCall`: how many people the store calls, if goods wait for too long, and what the panel says. `Openings` reads it. The size of the city counts only for `LeastFree`: how many people take no usual job. Only the people of a store and of a site ask `TaskBoard.Best`. Its offers are the goals of the store, a home in need (`Keepers.Brings` is false), the straw of a stable and a lost cart. So a new kind of transport is an offer of the board, and never a second plan. A person with no job gets no offer: `Planner.Choose` looks only at the own home. In the texts, the words are: works in the store, free person, keeper of the home (#336). A new kind of store gets its goals and its people with no new code.

## The keeper of a home

`Keepers` in `Homes/` chooses one adult for each home and writes the component `Keeper` on the building. `KeeperPlan` makes the walk: an errand `Fetch` with a `List` of goods. The goods lie in the component `Basket` of the person, and never in `Hands`. So each place that counts the goods in the hands must count the baskets too. `TaskBoard` leaves the wishes of a home to a keeper with time (`Keepers.Brings`), until `Pantry.Hurry` says that the home is hungry or cold soon. A new food needs nothing here: the walk reads `GoodKind.Home`.

`OwnHands` is one more place for the keeper: the trees, the bushes and the small animals near the home. It compares two times, and `Money/Thrift` makes time of a price. Such an errand has `ForHome` and the reason `Why`, so nobody pays it (`WageSystem.Of`), its load goes home, and the panel says the true reason. `OwnLogs` on a pile keeps the rest of the tree for the family.

## Carts, animals and boats

`Sim/Transport/CarrierKinds.cs` has one row for each carrier, and `PeopleKind.Carriers` says who has it. The rows are the hand cart, the donkey and the ox cart. `Carrier` is the component of all: it holds the load, the leader and the place of the poles. Nobody else keeps a copy, so nothing can get lost when the leader dies. An errand names its carrier in `By`, and the same `Haul`, `Take` and `Put` work with hands and with a cart. `Haulage` chooses between both. `Ways.For(Travel.Wheels)` is a second map of the same land, where steep ground, trees and houses are closed. Ground beside a wall or a tree costs more there, because a long cart needs room to turn. `Hitch` moves the wheels behind the leader, and the screen uses it too for the person whom the player leads (`Puppet.Wheels`).

**Animals.** A carrier with an animal has a `Beast` too: how far the animals are from the yoke on their way to the stall, and until when they have eaten. `Yard` knows the places before and in the stable, from the `Stall` of the row and `art/buildings/stable.py`: change both together. The leader brings the cart straight before its stall and lets go. Then `TransportSystem` puts it exactly on its place, and the animals walk into the stall. `TakePoles` lasts until they are back at the yoke. With no free ground before the stable, they wait beside the cart. The leader walks beside the animals, so the carrier does not point at the leader: ask `Hitch.At` and `CartPose.Front` for a point of it. They eat the `Fodder` of the stable in `Beasts.Eat`.

`Game/Transport` draws it: `CartForm` has the form of each kind, `Team` draws the animals with `HerdView` and ties the rope, `CartMesh` is the hand cart, `CartPose` puts both wheels on the ground, and `CartLoad` places the goods. The hands hold the poles at one place, and `CartMesh.Hand` and `POLE` in `art/people/moves/daily.py` have the same numbers. The rope is at `ROPE` there and in `CartsView.HandOf`. `Porter` shows the way of each load between the heap and the bed, and `CarrierKind.Carry` is its time. `CartSteps` brings a long cart straight to a door. The rules let people walk through a cart, and `PeopleView.BesideCarts` makes room on the screen.

## Swimmers and wet clothes

`Sim/Swimming` has both. The map of the costs (`Paths/CostMap`) knows only ways on foot, so each errand has a way back with a load. At the start of a walk, `SwimRules.On` compares that way with a swim: a walk to a bank, a straight line of `SwimPlaces`, and a walk on. The person keeps the choice as a `Swim`. `SwimRules.Check` says who can swim, also for direct control. `WetSystem` gives a `Wet` to people in a ford, a canal or deep water, and takes it away again.

In `Game`, `Play/PeopleViewWater.cs` puts the body at the height of the water and makes the clothes dark, `Play/Waders.cs` draws the waves, and `Life/Drips.cs` the drops. `art/people/moves/water.py` has the two clips. Its `SURFACE` and `Swimmers.Surface` have the same number.

## The growth of the city

`Sim/Families/Growth` has the conditions of a new family and of a birth. The rules (`MigrationSystem`, `LifeSystem`) and the screen (`Play/Words/GrowthWords`) read the same ones. So a new condition goes there, with its words and its repair in `GrowthWords`, and its sign in `Game/Interface/GrowthSigns`. A `Traveller` is a person with no needs and with an `Owner` that is no city.

## The forest

One entity has the whole life of a tree (`Sim/Forests`): `Tree`, then `Stump` with `Falling`, then `Sapling`, then `Tree` again. `ForestSystem` looks at one stump and one young tree in two seconds, so a large forest costs nothing. `Game/Falls` shows the fall from the clock of the rules, with the curve of `Play/Falls/TreeFall.cs`. The logs roll to `Fells.PilePlace`, and `LoosePiles` gives the place of each log, so the pile of the rules takes their place with no jump. The sound (`falling_tree` in `art/music/synth/work.py`), the curve and `Falling.Ticks` have the same moments: change them together. `Game/Land/Regrowth.cs` draws the stumps and the young trees.

A thing that people gather by hand is one entity with a `Wild` (`Sim/Wilds`): a row of `WildKinds` says the good, the amount, the seasons and how it comes back. In a year of twelve days, a plant gives its amount three times: a fruit tree on each day of its one season, and a berry bush every two days of its two. No system runs for it. `WildRules` finds what is left from the clock and the last harvest, so many of them cost nothing. `WildStage` puts them on a new land with the noise of the land. `Foraging` finds the next one for a person. `Game/Land/WildView.cs` draws each one in parts, and a part goes away with each unit.

A tree has seven details and two simple shapes for its shadow (`Game/Land/TreeMeshes.cs`), and `ForestView` has their distances. It draws them in four layers with tiles of their own size: near trees, far trees and the shadows of both. The card gets only the copies that somebody can see: `ViewSpace` has the space of the picture and the larger one of the shadows, `SeenCopies` chooses the copies in it, and `LowGround` says where a shadow ends (`Play/Details`). The two nearest ones have many leaves, from `NearLeaves`: one row says the form of the leaves of each kind. The leaves lie on the faces of the crown. The second detail has about half of them, at the same places and in a simple form. So the outline stays the same when the detail changes. A dense wood is near the limit of triangles in `scripts/capture.ts`: when a near tree gets more, the second detail must get less. `TreeTests` checks the sum. A tree that falls asks `ForestView.DetailOf` for the detail that it had.

## The wild animals and the hunt

A herd is one entity with a `WildHerd` (`Sim/Herding`): the kind, one bit for each animal, the home, and one straight walk with its first and last tick. `Herds.At` and `Herds.Spot` find the place of the herd and of each animal from the clock, so a herd costs nothing between two walks. `WildHerdSystem` gives each herd a thought in a second, and less often when nobody is near. `OpenLand` says where grass is free. A new wild animal is a row in `HerdKinds`, a row in `Game/Life/HerdLook`, its models and its fall in `art/animals`, its load in `art/people/bodies/hunting.py` and `Load`, its place near the first village in `HerdStage`, and its words.

`Sim/Hunting` has the throw. `HuntRules.Throw` decides at once if the spear hits. It puts two piles on the ground: one with the spear (`FlyingSpear`), and one with the meat (`Prey`) when an animal falls. Their ticks say when the spear lands. A stone is a `FlyingStone`, and nobody fetches it. A person with a `Carries` has a whole animal in the hands. `HuntPlan` finds the work of a camp, and `HuntSteps` finds the next action of a hunter.

`Play/Herding/WildGroup` leads each animal of the picture to its place in the rules, on its own legs and around the trunks. `Game/Life/WildHerdsView` draws the herds around the camera, `WildPack` one herd with its fallen animals, and `Game/Goods/SpearsView` the spears. `GoodsView` leaves both kinds of piles out. The throw has the same moments in three places: `HuntRules.ThrowTicks`, `PeopleViewHunt.ThrowTicks` and `art/people/moves/hunt.py`. With fog, `Veil` keeps a `HerdTrack`: how many animals the city saw at the last look. A city knows a herd when it looked at its home since the herd came there (`WildHerd.Settled`).

## The line of a road

The rules build a road cell by cell. `Play/Roads` says where the player sees it. `RoadShape` pulls each road tight like a string between its fixed cells (`RoadRun`). A cell moves at most 0.6 of its width, so a stair becomes a line and the walkers stay on the stones. A crossing goes to the line of the road through it. `RoadLine` is the surface of some of these cells: how deep a place is inside, the strips for the plants, and the cell at a place. Where roads lie side by side, the side is the mean of the cells around it. `RoadCity` reads the world. It holds the road at doors, bridges and canals, and keeps it away from walls, fields and water. All roads of a city are one shape, ready or not, so nothing moves while people build. After a change, only the roads near it are made again.

## The paths in the grass

`Sim/Trails` remembers where people walk, as a component of the land. Once in a second, `TrailSystem` adds a little to the cell of each walker with an aim, or to the worn cell beside it, so that many equal ways become one path. The squares heal in turns. A path never makes a walk faster: each change of the speed would repair the ways of everybody. Only the computer cities read it, for the places of their buildings and roads. `Play/Trails` makes one picture of the whole map, and `Game/Land/TrailView` gives it to the shaders. `worn_at` in `common.gdshaderinc` is the wear of a place. With fog, `Veil` keeps the paths as they were at the last look.

`Sim/Herding` knows only the place of a flock and its wool. `Play/Herding` makes twelve sheep from it: they follow the trail of the shepherd, go through the gate one after another, and keep out of walls, fields and water. No rule reads them and no save has them. `Game/Life/FlockView` draws them. `Pen` has the plan of `art/buildings/sheepfold.py` in numbers: change them together.

## The pets

No rule knows a pet. `Play/Pets/PetList` finds the pets of a world from its families and from the `Pets` row of each people, so every computer finds the same ones. The number of a pet is below zero, and it is the one of the mother who founded the family. Her husband, her children and her grave know this number for ever, so nothing that happens to other families, and no fog, changes a pet. Only the first family of the city of the player always has one. The lot decides for all others. `Kind.Of` knows it as `Thing.Pet`, and no order takes it.

- **The mind:** `DogMind` and `CatMind` give a wish and a way. They read only a `PetScene`: the hour, the home, the family, the strangers and where the ground is free. So a test needs no picture.
- **The body:** `PetBody` goes over the way, turns, jumps and falls. `PetHabit` finds the acts between, so a dog that lies sits before it stands.
- **The people:** `GiveWay` puts a corner into the way of a pet when it would meet somebody.
- **The fire:** `Game/Pets/FirePlaces` finds free places beside the fire of each model, away from the beds, the seats and the stock.
- **The walls:** `ClimbMap` reads the triangles of a building once and finds where a cat can lie, with a way of steps and jumps. `Game/Pets/PetHouses` does that beside the picture. A new building needs nothing.
- **The picture:** `Game/Pets/PetsView` gives the people and the houses to the minds and draws the nearest 16 of each kind.
- **The hand:** `Game/Play/DirectControlPets` offers to stroke a pet after all real work. The rules get no act.

`--robot` knows `pet`, `pet:Cat:high` and `dog-friend` as places, and `tell` lists all pets.

## Buildings at any angle

A `Building` stands on the grid with one of four turns. A building at another angle also has a `Slant`: the degrees after the turn, and the exact middle in millimetres. `Building.Degrees` is the full angle, where 0 looks to the south.

- **Two questions:** `Covers(cell)` and `Cells()` say which cells the building closes, with a small edge around its walls. `Holds(position)` says what is really between the walls. Use `Holds` for people and things, and `Covers` for the grid.
- **The shape:** `WallBox` has the true walls and changes a place in the world to a place in the building. `Compass` has the sines in whole numbers. `TurnedGround` keeps the cells of each building.
- **The door:** `Doorway` brings a body through the true door of the model. `Doors` says where that door is along the front, and `DoorTests` says the number of a new model.
- **The people at the walls:** `CostMapSlants` tells the map of the ways which cells have a slanted wall. `WaysAtWalls` keeps a walker away from it, and `StrideAtWalls` lets a wheel or a fighter slide along it. A place with only straight buildings pays nothing.
- **The body that the player leads** sees no box. `Solids` has the solid parts of each model, and `StrideAtSolids` lets the body slide along them, in straight buildings too. `bun run solids` reads them from the models, and `SolidTests` compares them.
- **The hand:** `Play/Build/TurnHand` changes a tap or a hold of the key into degrees, and it snaps to the house next to it.
- **The computer:** `Leaning` turns the houses of the first village and of the computer cities a little.

## The ground of a building

The land is never flat, and the things around a building need one floor. `Game/Buildings/SiteGround` makes that floor from the outline `Yard` of the model, the places of the goods and the places of work (`YardForm`). A new building needs nothing.

- **Trodden earth** rises softly from the land to the floor. The first buildings (stage 1) always have it, and all others have it while their land drops less than 0.8 m. It goes at most 0.35 m over the cells of the building, because a neighbor can stand wall to wall. Only before the door it goes farther.
- **A base of stones** (`Masonry`) carries the other buildings on a slope. Its top is earth, and its edge stones close it on each side.
- **The feet:** `LandView.FloorAt` knows this ground through `RaisedGround`. Use it for each thing that stands there. `GroundAt` is the same without the holes of a canal. `SiteGround.Beside` moves the goods of builders off the edge. `HeapAt` leaves out the ground of a building that goes away.
- **The texture:** `trodden` in `Land/common.gdshaderinc` draws the earth of yards, bases and rooms, so it is one ground. `SiteGroundTests` finds a floor or a foot lower than 0.25 m that goes over the edge, for each building that a player can have.

## Bridges and other floors over the ground

A bridge is a building with a `Deck` in its row of `BuildingKinds`, and with a `Length` in the world. No rule asks for the type, so a new kind of bridge is a new row with a model. `Crossings.Plan` finds the banks from any cell before the water. The order, the plan at the pointer and the tests all use it.

- **The ways**: `CostMap.Pave` puts the floor in the map of the ways. Two bits of each cell say along which axis its floor goes, so people come on it only at its ends. The third value of these bits is free for the floor of a city wall (#248).
- **The height**: `Floors.HeightAt` in the rules. On the screen, use `LandView.FloorAt` for the feet, and `WaterAt` for the water below a bridge.
- **The work**: in the rules, the builders stand on the first cell and only count work. On the screen, `Play/Build/DeckPlan` has one job for each log, pile and group of boards, and `DeckCrew` gives the jobs to the people. `BridgeView` gives the crew as much time as the rules say. A job goes backwards when people take the bridge down. Nothing moves without a person who holds it, and `DeckCrewTests` keep it so. When you change a job, change the work in `BuildingKinds` too, or the people run.
- **The two kinds of work**: `Deck.Style` says it. `LogPlan` is for wood. `ArchPlan` is for stone: `ArchStones` knows the place of each stone, and `ArchStoneTests` compares it with the model. A stone in the model is one closed thing, and `Stones` finds it by the middle of its box. The forms, the floor of logs and the sleds are loose: they have no last place in the bridge. `DeckGround` is the height of the feet while the floor of stone is not ready.
- **The model** has pieces and no fixed size. `Game/Buildings/DeckPieces` bends them along the bridge, and it moves only the points. So a long thing in the model needs many points along its length.
- **The river**: `LandView.StirAt` makes the foam at a thing that stands in the water.

`--scene=crossing` shows a bridge with homes on the other bank, and `--bridge=400` stops the work there. `--bridge-type=StoneBridge` takes the other bridge.

## Combat

`Sim/Combat` has the rules of a fight. A player and the automatic fighter start the same three deeds, `Strike`, `Guard` and `Dodge`, with the same checks in `ActionRules`. So a new rule for the body goes there, and never into `FightSystem`. `CombatSystem` first finds all hits of the tick and then applies them, so nobody wins because of a lower number.

- The orders are `StartDuty` and `EndDuty`. To give a job to a group, send one order for each person. A neighbor uses them too: `OrderSystem.Give(world, order, city: neighbor)`.
- `Wars.Begin` starts a war. Only then do soldiers fight on their own against another city. `Raids` in `Sim/Diplomacy` calls it: a `Raid` goes through a plan, soldiers who gather and soldiers who march. `RaidSystem` leads them, and also the people of a neighbor who defend their own city. A peace deal ends the raid and the war.
- The times of each attack are in `AttackTimes`, in milliseconds. The animations use the same ones. It also has the distance at which each movement reaches a body.
- `Play/Fights/FightPoses` turns the rules into one `FightPose` for each picture: the movement, how far it is, and where the body leans. It only reads the rules, so nothing on the screen can change a fight. A blow knows its target before it lands, so the weapon stops at the body or at the shield. `Game/Play/FightView` only shows that, with the sounds, the stones in the air and the people who fall.
- `Play/Direct/FightHand` says what the hand of a led fighter can do now. `--duel` shows one movement between two people, for a picture of it.

## The computer cities

`MayorSystem` gives the orders of a player for each city that has no player. `Mayors` has one row of numbers for each version, and the last four rows are the skills. `Sim/Cities/Planning` decides in this order:

1. `Prospect` says how the city is in some days: people, food, winter wood, the forest and the way to the water. A `Fear` is a number from 0 to 100.
2. `PlanTable` gives the points of each `Wish`. A fear or the character of the city makes a wish louder. Nothing asks for a mill or a bakery by name. See "Add a wish of a computer city".
3. `CityPlanner` takes the wish on top. When the goods are not there, it saves for it: `CityPlan` keeps the goal in the state. It also chooses what the school practices: first for what a closed wish needs, then for what the character likes.
4. `Places` compares some allowed places by the walks of the people. `StrawGround` keeps the high grass free. `Paving` puts roads on the worn paths.
5. `Treasurer` looks at the money one time in some days: prices, tax, pay and the stores that sell.

## The deals

`Sim/Deals` has the deals between two cities. A `Deal` has two lists of `DealPart`. After a yes, each part becomes a `Promise`, and the deal ends when all promises are kept. `DealJudge` says what a neighbor thinks of a deal and what it wants in its place. `DealJudge.Guess` is the same judge with the stores that our people saw last, and the window asks it. `DealTalks` leads the talk: `Propose` puts an order in the list, `Hear` gives the answer, and an `OwnOffer` waits until somebody can bring what they want in its place. `Peaces` has the lengths and prices of a peace, and `Presents` sends our people with goods for nothing. `Proposals` has the wishes of the neighbor for a lesson, a family or a peace, and `NeedOffers` has the deals of goods for goods when a city needs something. An `Agreement` is a debt: the loads that carriers still bring or fetch for a promise, a payment or help. Nothing repeats: a debt ends with its last load or its last day. An `OldWrong` keeps a grievance as it was before a peace settled it, until the price is paid.

An order is a `Deal` too: it is `Waiting`, then `Offered` while its messenger walks, and then `Agreed` or `Refused`. `Squares` reads the list of a city: how many are open, which one is next for each neighbor, and the `Bundle` of goods that lies there for each deal. `SquareWork` gives the workers of a square something to do: bring goods, leave with an order, or fetch what a neighbor promised. What lies in a square is in no count of the city, because `Storage.Offers` and `Pantry.Count` leave it out. `Gathered` says for how much of it a deal calls, and the rest is free for the city. `Play/Diplomacy/SquareRows` has the words of the panel, `Game/Interface/SquarePart` draws it, and `Game/Goods/StackFlags` puts the flag of the neighbor beside its goods.

In `Play/Diplomacy`, `DealDraft` is the deal that the player puts together, `DealBoard` has what can still go on a side, `DealGuess` says the probable answer, `DealWords` names each thing, and `DealRows` says what goes on. `Game/Interface/DealPage` is the one window: it shows our draft or their offer. `RelationDeals` draws what goes on, on the page of the neighbor.

To add a kind of part:

1. `DealKind` and its row in `DealKinds`: how often it comes and what a broken one costs.
2. `DealRules.CanGive` and the beginning, the look and the end in `Promises`.
3. Its value in `DealJudge`, for both sides.
4. The words `deal.card.*`, `deal.part.*`, `deal.their.*`, `deal.help.*`, `deal.state.*` and `deal.done.*`, its place on the board in `Play/Diplomacy/DealBoard`, and its picture in `Game/Interface/DealParts`.
5. A test for "agreed", "kept" and "broken" for both sides in `test/unit/Sim/Deals/PromiseTests.cs`, and its bytes in `Net/Messages/OrderFormat` when it has a new field.

`Session.Rules` turns on the knowledge with `--knowledge=1`, so that a robot game can learn by a deal before a player can.

## Water

`Sim/Water` says how much water the ground has. `Climate` is a component of the land: the rain of each season and the dry years. `WaterPlaces` is a table of places that make the ground wet, with the way of filling and the distance. A new place, such as a pond with a pump, is one more row there.

- A canal is one building of one cell, and it lies open like a road. `Canals` finds the height of its water from the river. `CanalRoute` finds the way for a drag of the player and for a mayor. `WaterSystem` keeps the result: the `Channel` of each canal and the water of each `Plot`.
- The growth stays a rule of the clock. A plot remembers what it grew before its water changed (`Kept`).
- `Play/Water/ChannelShape` makes soft lines from the cells, with the height of the bed and the water. A test proves that the water has no step.
- `Game/Water` draws it. The mesh of the land never changes: the shader leaves out the ground of a ditch, and `CanalView` puts the ditch there. `Play/Water/ChannelLines` makes the soft line of a canal from its cells, only for the picture. `ChannelShape` gives the form around it to the mesh, to the feet of the people and to `DitchMap`, the small picture of the distance that the shaders read. `Play/Water/CanalCity` says when something at a canal changed, so a house far away makes nothing new. `CanalTimes` says when each cell got its hole and its water, `CanalPlants` puts the reeds and stones on the banks, and `FurrowMesh` brings the water into a field. `WetGround` gives the wetness to the shaders of the ground.

## What each city sees

`Sim/Sight` knows what each city sees now, what it remembers and what it never saw. `Vision` holds the two choices of a game: a known map or a map to explore, and fog of war or absolute vision. A game without it has a known map with absolute vision.

**Ask `Sights`, and never read the things of another city from the world.** `Sights.Of(world, viewer, place or thing)` gives `Unknown`, `Remembered` or `Seen`. `Sights.Remembered` gives the buildings of others as they were at the last look, also those that are gone now. `Sights.LastLook` says how old the news is, and `Sights.Knows` says if a city knows where another one lives.

A viewer is the number of a city, or of a person on the way to another city. `SightMap` is a component of the viewer. The one of the first city is on the land. The city hears the story of a traveller who comes home, and then the map of that person goes away. So a map on a person always means a story that the city waits for. For #23, `SightMap` and `Sights.Of` work for each citizen, but the map that a citizen keeps needs its own component, or `SightSystem` takes it away.

**The screen has one gate: `Play/Sight/Veil`.** It makes the world of `GameClock.Shown` from the whole one, with only what the first city sees and remembers. All views, panels, sounds and the pointer read `Shown`, so a new view cannot tell a secret by mistake. With absolute vision there is no gate, and it costs nothing.

- A stranger is in `Shown` only while somebody looks, and for two seconds more, while the picture gets pale (`Veil.Linger`).
- A building of others keeps its form, its site and its field from the last look. It has no goods, no fire and no people.
- A stranger in sight has no `Resident` and no `Job` while nobody looks at the house. A reader of `Shown` must not expect that a target is there.
- The trees, the paths and the zones of materials also stay as they were. We know a zone also when we dig there. A save keeps only the houses of others, and if each one was ready. So an opened game begins with the trees, the paths, the fields and the progress of the sites of now. A house from the story of a traveller also begins so.
- `GameClock.Whole` has everything. A save reads it, and so do the page of the relation, the window of a deal (`Interface/DealPage`) and their buttons, because the relation is no secret. They ask `Play/Diplomacy/NeighborNews` for the name, the place, the empty houses and the age of our news, and it tells no secret.
- An order for a remembered building that is gone gets the answer `Gone`. No button gives such an order today. A future one, such as an attack, needs another answer there.

**The shaders read one picture of the land:** `Play/Sight/SightPicture` paints how well each place is seen and known, before and after the last look, and `Game/Land/SightView` gives it to `World/air.gdshaderinc`. `air_at` lays the fog over each thing. Use `drawn(root)` for a plant or a rock, and `is_out_of_sight` for an animal.

**The mind of a computer city asks `Outlook`,** and never the world, about another city. `Outlook` gives its known buildings, the people whom it believes to live there, and the stores as its last traveller saw them (`StoreNews`). With absolute vision it gives the true world. `OneDoorTests` reads the text of the files of the mind and fails when it finds a usual way to look past `Outlook`. It has a list of these files and of each look at the truth that is right, with its reason. It cannot find each possible way, so a new file of the mind or a new kind of question needs its line there.

- `KnownBuilding.Told` says who told the city about a building first: its own eyes, a messenger, a trader, a scout, a guest or a friend. `Rumors` gives it to the page of the relation.
- `Scouts` sends people to look for the other city, at an old wrong, and at land where the mayor wants to build.
- `KnownBorders` gives the borders that a city knows. `Territory` alone gives the true ones, for the player's rules and the picture.
- `SharedView` is the agreement of two friends to see what the other one sees. `SightSystem` adds the eyes of the friend. It ends after its time, by the order `EndAgreement`, or when the doors close.
- What happens at the door of the other city is true, because the messenger stands there. What the own city knows changes only when that person is home.

A new game has a known map with fog of war, because the picture and the mind of the neighbor both follow the fog. A test and `bun run capture` have absolute vision without an option. `GameChoices.Land(12) with { Vision = new(IsMapKnown: true, HasFog: true) }` turns the fog on in a test, and `--vision=fog` in the game.

## From one city to another

A new city is a new scene. The node `Passage` (`Game/Curtains`) is outside of the scenes, with the curtain. The music is outside of them too. It does this:

1. The curtain comes in. Another thread opens or makes the world, while the old city still lives. A bad save ends here, and the old city stays.
2. The old city saves itself and goes away in pieces.
3. `Main.Build` gives the new city as a list of `WorkStep`. `StepRun` (`Play/Loading`) does as many steps as fit into one picture. A step can wait for a task of another thread.
4. The parts of the city wake one after another, so the graphics card prepares a few materials in each picture.
5. The clock of the rules starts (`GameClock.Release`), and the curtain leaves.

A robot, a capture, a measure and a video run the same list at once and have no curtain. So there is one way to build a city, and the rules never know about the curtain. `LoadingBar` remembers how long each part took the last times.

The first curtain of a program shows the logo of the studio (`Game/Curtains/Studio`), and the work gets less time in each picture meanwhile. `StudioMotion` in `Play/Opening` says where each part of the logo is at a time, and `StudioRun` keeps that time with the sound. `bun run studio` writes the times of the picture and the melody from one score, so they always fit.

"Continue" needs no new scene, because the city of the save already lives behind the start menu (`GameViewMenu`). Its clock stays held, so the rules never run there. The menu adds the panels and the controls with the same `GameView.AddPlay` as a normal game, in steps of a few milliseconds, and they sleep until the click. `CalmWalk` (`Play/Time`) lets people walk in the picture only: a copy of the rules says once where they go, so the picture and the rules meet again after the click. A save that is not behind the menu goes through the curtain.

## Play together

`src/Net` sends only orders, never the world. `GameClock` gets its orders from an `ITurns` (`Sim/Orders`), and it runs a tick only when all orders of the tick are here. `Host` and `Guest` in `Net/Sharing` are the two kinds of `ITurns`. `Game/Net/Together` keeps the connection from one scene to the next one. Each other change of the scene ends it, and so does the start menu.

Three things are different in a shared city (`GameClock.IsShared`): the speed is always normal, an order needs 200 ms, and only the host saves. So a new panel must not trust that an order is in the world at once: ask `GameClock.Waiting`.

## The start of a game

`GameChoices` in `src/Sim` holds all that somebody chose before a game. `NewGame.Create` takes it, and nothing else begins a game: the page, the options of the program, the tests and a shared city all fill it. The land keeps it, so a rule can read it with `GameChoices.Of(world)`, and each save has it.

`GameChoices.Scale` is the size of a new land. `LandDraft.Scale` gives it to each stage of the generator: the number of rivers and fords, the hills, the woods and the far zones of a material. A small land never changes, because its number must always give the same land. The page offers fewer sizes than the rules know, and `GameSetup` says why. Before you offer a larger one, measure it with `bun run benchmark --measure=8 --land=verylarge --neighbor=3 --scene=town --citizens=100 --view=1536,1536,900,0,60`.

To add a choice:

1. A field of `GameChoices`, and what it does in `NewGame` or in a system. The field needs a step in `Sim/Saves/SaveSteps.cs`, with a good value for the older games.
2. `Play/Setup/GameSetup.cs`: one row with its options. `SetupPart` says if it stands on a card or behind "More". The page, the keyboard and the memory of the last game then work.
3. `Play/Words/en.json` and `es.json`: `setup.<key>`, and `setup.<key>.<option>` with `.help` for each option. A test names the missing ones.
4. `test/play/choose-people.txt`: change it, start, and look at the world.

A choice for one neighbor is a field of `NeighborChoice`, and a row in `GameSetup.OfNeighbor`. `CityCard` shows it on the card of each neighbor, and `GameSetup.Remove` moves it up with the others.

**Where a neighbor lives:** `NeighborSite` finds the places of a land in a fixed order, and `NeighborSeats` gives each neighbor one of them. The game and the page both ask it. The seats go first to the chosen numbers, then to the known neighbors and then to the secret ones, so a secret one never moves something that the player sees. `Play/Setup/MapMarks.cs` has all that the map shows of the cities. `MarkPlaces` finds the room for the mark of the player, and `NumberPlaces` for the numbers. Show a place in no other way, because a test proves there that a secret leaves no trace.

## Add a map of a real place

1. `art/maps/recipes/<name>.json`: the rectangle of the Earth, the city, the rivers and the hills. Read `art/maps/AGENTS.md`.
2. `src/Play/Words/en.json` and `es.json`: `place.<name>`, `place.<name>.famous` (one line of 4 to 8 words, at most 45 characters and with no period, that says where it is and why it is famous) and `place.<name>.help`.
3. `bun run maps <name>` writes `src/Sim/Terrain/Maps/<name>.map` and its pictures in each style of a people, `src/Play/Maps/Pictures/<name>-<style>.webp` and `<name>-<style>-small.webp`. The page of a new game finds them by the name, so the page needs no other code. The `region` of the recipe gives the place its small map in the corner (`src/Play/Maps/Drawing/RegionDrawing.cs`).
4. `src/Play/Maps/LandCharacter.cs` and `src/Play/Maps/WaterLook.cs`: a row with the colors of the place. Without one, it looks like the middle of Italy.
5. `src/Sim/Water/Climate.cs`: the rain of the place. Without a row, it has enough rain. Then play some years with no player, because a dry land can starve a village.
6. `bun run capture <file.png> --map=<name>`: look at it.

## A building that needs something from the land

`Sim/Buildings/LandGifts` answers what a place gives: a reason why the building cannot stand there, the speed of the work in percent, and the work to build it. `Placement`, the mayor, `ActionRules` and the words ask it.

1. Ground that stays the same, such as the water below a well: a pure function of the land, as `Sim/Water/GroundWater`. Then no save changes.
2. Things that the people use up, such as trees: count them as `Sim/Work/WoodNear` does. Such a building fits everywhere, and the words say how much is near.
   Each building that lives from the land shows it while the player holds it, and `LandSourceTests` goes through all of them. The ground says where, the things that shine say what, and for a gatherers' camp one row at the pointer says how much (`Sim/Wilds/WildNear`, which finds the same things as the people: `Foraging`).

3. `Play/Build/GiftPicture`: a value of `LandWish` and its picture, from 0 to 255 for each place. `Game/Land/GiftView` has its two colors, and `gifts.gdshaderinc` draws them on the ground.
4. `Play/Words/LandWords`: the line for the pointer and the panel.

## Add a material in the ground

A zone is a `Deposit` in `src/Sim/Deposits`: its good, what is left and its heart. The land knows the zone and the richness of each corner (`Land.ZoneAt`, `Land.RichnessAt`). `Digging` answers all questions about a place: how fast, how much, and where next. `DigRights` says which zones a city can use, and `DigTalks` what a neighbor asks. Both know only the quarries of others that somebody saw.

1. `Sim/Deposits/MaterialKinds.cs`: one row with the good, the ground that shows it, where nature puts it, and the sizes of its zones.
2. A building with a recipe of the deed `Dig` for this good ("Add a building"). Then the shining ground, the texts of the plan and the panel, and the end of a zone work.
   A place can give another good than the ground has: `DigsFrom` in its row names the material, and `GroundForOne` how much of it one piece takes. The large quarry cuts blocks out of the zones of stone this way. `Rock` says how far a leader of a body can walk into its cut.
3. A ground with another look: `Ground` in `Sim/Terrain`, and its color in `Game/Land/terrain.gdshaderinc` \*.
4. Its sign on the drawn map: `Material` and `MaterialOf` in `Play/Maps/Drawing/MaterialZone.cs`, and its form in `LandHand.cs`. Then `bun run maps --pictures`.
5. The talks look at each row of `MaterialKinds`. A city always asks for stone, and for any other material only when it found no own place (`DigTalks.Needs`). A computer city opens a place for the good that its plans lack (`CityPlanner`). The old `MayorSystem` knows only stone, and its rows never change \*.
6. The words of an empty place and its notice name the good that the building digs.
7. A row with `IsFar` has no zone near the start, and its first zones lie farther on a larger land. A building that is useless without the material has it in `LandNeeds`: then no menu, no piece of knowledge and no computer city speaks of it on a land without it.

A real place can name its famous zones in its recipe (`art/maps/AGENTS.md`).

## Add a carrier

1. `Sim/Transport/CarrierKinds.cs`: the name, at the end, and its row. A new ground, such as water, is a new `Travel` with its costs in `Sim/Paths/CostMap.cs`. An animal needs its `Stall`, its food and its number, and a place in the model of the stable. A new kind of puller needs its rules in `TransportSystem` \*.
2. The list of each people that has it, in `Sim/Civilizations/Peoples`.
3. `Play/Words/en.json` and `es.json`: `cart.<Name>`. Any other text of a cart can have its own form, such as `goes.Park.<Name>`: `CartWords.Key` finds it. An animal needs `cart.hungry.<Name>`.
4. `Game/Transport/CartForm.cs`: its mesh, its wheels and its beds. An animal also needs its model in `Team.NameOf` \*, and the measures of its rope \*.

## Add a good

The rules read a good from its row, and a test names each place that is missing. A rule about one special thing still names it, such as the fire and its wood.

1. `Sim/Goods/Good.cs`: the name at the end of the list, and its row. The row says the group (food, building, raw material, tools or arms: the top bar and the stores show it there, and the number of the tools is the sum of that group without the clothes), the weight, the price, how much it feeds, the mood of the meal, how homes keep it, which peoples grow it, and if people wear it or fight with it. A meal with a new mood needs a `MoodCause` in `Sim/Moods/Mood.cs` and its `mood.*` words. A weapon needs its numbers in `Sim/Combat/Weapons.cs`. A tool needs its work, its speed and its days in `Tool`, and a better one for the same work is one more row before the old one. `test/unit/Goods` adds such a row and plays with it.
2. `Play/Words/en.json` and `es.json`: `good.*` and `units.*`, `life.chart.*` for food, and `tool.*` for a tool. A people can have another word, such as `good.Bread@Egypt` in its own file `en/egypt.json`.
3. `Game/Goods/GoodLooks.cs`: its row, with the form, the pile, the load of a person, the sound and the picture of the buttons. A people can have its own row.
4. Each model of a building that keeps it needs a marker with its form, such as `StockBread_4x2x2` (`art/buildings/AGENTS.md`). A good that a market shows is also in `StockPlaces.OnStalls`, and each market has a marker for it. A good that a family buys also has its `HomePrice`.

A people whose crop is not grain also needs its own words for the sentences that name grain, such as `about.Farm@Egypt`. `CivilizationKinds.CropWords` lists them, and each missing one is a gap of that people. Its field still looks like grain, because `Game/Farms/FieldView.cs` and `crop.gdshader` have only one form. It also needs its own way to bread. The mill takes only grain (`Sim/Buildings/BuildingKinds.cs`).

## Add a civilization

The rules ask for a work, such as "a store", and never for a Roman store. So the rules do not change. A people is data:

1. `Sim/Civilizations/Civilization.cs`: the name, at the end.
2. `Sim/Civilizations/Peoples/<Name>.cs`: the list of what they build, the names of their towns, and their book: what they learn and how. See "Add a piece of knowledge". Add its line to `PeopleKinds`. A building that is not in the list does not exist for them.
3. `Play/Civilizations`: one definition for the look and the names, and the list of its gaps.
4. `Play/Words/en/<name>.json` and `es/<name>.json`: its words. `Texts.Load` joins them with the shared ones.
5. The markers in each model: where its goods, beds and seats are. `StockPlaces` and `HomePlaces` in `Game` read them.

Three rules keep the systems few:

- **Same work, better building:** another type with the same `Role` and a higher `Stage`. See "Add a building".
- **Same work, other look:** the same type and the same good, with another model and word. Maize is `Grain` with the word and the form of maize.
- **Same work, other way:** the same type, and its entry changes the shared row. This people grinds and cooks in the market: `{ BuildingType.Market, shared => shared with { Jobs = 1, Recipes = [...] } }`.
- **New work:** a new type with a new `Role`, or a new good. The others do not have it, and their files do not change.

`PeopleKind.FoodChain` finds the roles from the field to the meal in the recipes. The mayor, the notices and the achievements ask it, and never for a mill or a bakery. `PeopleTests` says what each people needs: a building for each of these roles: home, store, wood, stone, farm, water and road. `test/unit/Sim/Civilizations/MaizePeople.cs` is a whole example.

What the parts do:

- `Culture` is the component of the city, and `Building.Builders` says who built a building. Make each new building with `Culture.Plan`, so that it has the look and the size of the city.
- Each city has its own `Culture`, also a neighbor. Ask for the one of a city, or with `Culture.OfThing` for the one of a person or a building. `Culture.PeopleOf` gives what the people of a city build, with their prices.
- `Play/Cities/CityFlag.cs` holds the color, the form and the figure of the flag of each neighbor, and `Game/People/Livery.cs` the clothes. `NeighborNews.FlagOfThing` says whose a thing is, for the mark, the label and the panel. A sixth neighbor needs a new entry in both, and a higher `GameChoices.MostNeighbors`.
- `Sim/Diplomacy/DayTrip.cs` has the hours of everybody who walks to another city: when they can leave, and when a guest goes home. The rules and the words ask the same function.
- `Sim/Diplomacy/Rhythm.cs` says when a city may speak: all neighbors share the time of the player. `Replies.cs` alone answers the messengers at a computer city. `MayorAnswers.cs` answers only when a mayor leads the city of the player, in the rival games.
- `Play/Setup/GameSetup.cs` offers each civilization with no gap on the page of a new game.
- `Game/Shell/CityLook.cs` gives the definition to the screen when a scene begins.

`docs/civilizations/README.md` has the checklist of all parts.

## Add a building

**Each building has a role, a stage and its materials.** They are columns of its row:

- **`Role`** says what it is for the city, such as `Home`, `Store` or `Farm`. The rules, the texts and the planner of the computer cities ask for the role: `building.Role`, `people.All(role)` and `people.First(role)`. So a role can have many buildings, and a second farm is only a row. `RoleTests` refuses a rule that names one building.
- **`Stage`** is the step of its material, from 1 to 5. In Rome: straw and mud, timber and clay, brick, cut stone and iron, the rich city. It opens nothing. It only puts the simplest building of a role first. The first village uses the simplest one, and a computer city takes the best one that it can pay.
- **The stage of the city** is another thing, and no column: village, town and city in the table `PeopleKind.Stages` of each people (`Sim/Civilizations/CityStage`). `StageRules.Of` says with which one a building comes in a city on its land. `StageRules.IsOpen` says if the city reached it. `StageSystem` counts the people and writes `StageReached` at the entity of the city, and a stage never closes. A world with no such component has all stages open, as most small worlds of the tests. `KnowledgeRules.Check` asks for the stage before the knowledge and answers `LaterStage`, so each order, plan, goal and wish has the rule. `Sleepers` says which pieces of knowledge are hidden until then. `StageFeast` is the evening of the step. Its fire closes one cell in `CostMap`, and `StageFires` in `Game/Moments` draws it.
- **`Cost`** has the materials. The people must make each good of it, or `PeopleTests` fails.
- A home has `Home` with its beds and its comfort. A temple and a market have `Reach`, in metres. A farm has `MostPlots`. A store has `ShelfLimit`, and `BuildersShelfLimit` for the goods of the builders.
- **A special store has `Keeps`,** the groups of goods that it takes. The rows are in `StoreKinds`. It has the role of each other store, so all rules of the stores hold for it. Ask `BuildingKind.Stores(good)` before you look for room, and `StoreWork.WithFood` for the stores where a family finds food. `GoodKind.Shelf` puts a good with another group than its own, such as the pots with the food. `PeopleKind.First(Role.Store)` is always a general store. `Sim/Combat/Racks` moves the arms from the places to train to an armory. The cards and the advice ask `Play/Build/StoreChoice` for the best open store of a good.
- The goods of the start are no part of a row. `PeopleKind.Start` has them, for the store and for each first home.

**One role gathers or makes one good.** A clay pit is no `Role.Stone`, because the city counts its stone there. So it has `Role.Clay`. Only a farm can have another crop, and then it does not count for the food.

**A second building for an old role** needs steps 1 to 4 and no change in `src/Sim` outside of the tables. `test/unit/Goods` adds a farm, a store and a home in this way, and a city lives with them. A road and a canal are different: their orders name no building, so the city makes the simplest one \*.

**A building that makes something from logs,** such as the mound of charcoal, has them in its recipe. `WorkFire.TakesLogs` finds it, so the homes come first there too.

**A building that burns wood** has `LogTicks` in its row: how long one log burns. `WorkFire` does all else: the logs that carriers bring, the fire that goes out, the state "No wood for the fire" and the homes that come first. The model needs the part `Flame` and the marker `Smoke`.

To see all places, search for `BuildingType.Bakery`, and for a new role also for `Role.Kitchen`.

1. `Sim/Buildings/BuildingType.cs`: the name. `Sim/Buildings/BuildingKinds.cs`: its row, with a `Role` and a `Stage`. The row of a place that digs is in `DigKinds.cs`. A new role that gathers a good also needs its line in `Supply.Of` \*, so that people go there when the good is short. A new kind of work also needs a `Deed` in `Sim/Actions/Act.cs`, and a movement in `Game/Play/Motions.cs` \*. Then add it to the list of each people that builds it, in `Sim/Civilizations/Peoples`, and to one stage: `CityStage.Shared`, or the own `Stages` of the people.
2. `Play/Build/BuildMenu.cs`: its type and its cell. A better building goes into the cell of the simpler one, after it. Two buildings for one job in the same stage need two cells. Its sign comes from its recipe or its role (`MenuSigns`). Then `Models` in `Play/Civilizations/Rome.cs`. Each other people with this building and no own model has a gap: add it to the list in `CivilizationKindTests`. A people that starts to work in an old building, such as cooks in a market, needs the texts of the work too: `goes.Craft.*` and `does.Craft.*`, and `job.*` and `state.*` with the end `@<Name>`. Without them, the cook is called "Free".
3. `Play/Words/en.json` and `es.json`: the keys of `building.Bakery` and all others that end with `.Bakery`. `about.Bakery` says only the purpose: the card in the menu takes each number from the rules (`Play/Build/BuildingCards`). A new role needs `card.where.<Role>` when its place matters, and a building with a better one of the same role needs `than.<Building>`. A test names the missing ones, but not `goes.Craft.*`, `does.Craft.*` and `hand.*` \*.
4. `art/buildings/<name>.py` and its model. When its door is not in the middle of the front, `DoorTests` says the row for `Sim/Buildings/Doors.cs`. `bun run solids` writes what stops a led body. The size must fit the cells of the row in `BuildingKinds`. It needs a marker for each good that it keeps, and a home also for its mats, seats and smoke (`art/buildings/AGENTS.md`). Add it to `STREET` in `preview.py` \*.
5. Its sound \* (`art/music/recipes.py`, `Game/Audio/Sound.cs`). A new `Deed` needs its sound in `Game/Audio/WorkSounds.cs`, and a test names a missing one. A place that sounds all the time goes in `Play/Hearing/TownEar.cs`. Then add its place in the pictures \* (`Demo.cs`), and the web page when it is a large feature \*.

6. If the city must learn it first: `Opens` in a row of `PieceKinds`. See the next part.

## Add a place for the free time

People visit it when nothing needs them, and the visit makes them happier.

1. `Sim/Pastimes/Pastime.cs`: one row in `Shared` for all peoples. For one people, such as the baths of Rome, set `Pastimes` in its file of `Sim/Civilizations/Peoples`. The row says what they do and how often they choose it. `Guests` in the row of the building says how many fit in and how much joy they get, so a temple can give more than a shrine. The card and the row "Use" of the panel come from it.
2. The reason of the mood: `Sim/Moods/Mood.cs`, one for near and one for far. Add them at the end.
3. A new movement needs a `Deed` in `Sim/Actions/Act.cs`, a clip in `art/people/moves/` and a line in `Game/Play/Motions.cs` \*.
4. The model needs the marker `Work1`, `Work2` and so on, one for each visitor. `IndoorsTests` proves that a body can walk to each one and that nobody stands in another one. A place where people also work needs own places for the workers.
5. `Play/Words/en.json` and `es.json`: `mood.*`, `goes.*`, `does.*`, `order.out.*` and `hand.*`.

`Sim/Pastimes/PastimePlan.cs` decides who goes where. The rules only know that a visitor is in the building. `Game/Play/VisitorView.cs` walks the body between the tables.

## Add a piece of knowledge

1. `Sim/Knowledge/Piece.cs`: the name, at the end of the list.
2. `Sim/Knowledge/PieceKinds.cs`: what it gives, in one row for all peoples. `Opens` is a list, so one piece can open several buildings. `Opens = [BuildingType.Market]` opens the market of each people. `Opens = [new(BuildingType.Temple, Civilization.Rome)]` also says who invented it. A people with this piece in its own book builds its own temple. A city that heard of it from others builds the Roman one. So peoples can share bricks and the arch, and a building opens with any of its pieces.
3. The book of each people that can find it alone, such as `Sim/Knowledge/RomanBook.cs`: its statistic, its number and the pieces that come first. The statistic must be one that a school can practice (`Practice.OfLesson`), so no city has a dead end. `bun run measure-rules --pace=20` shows when each piece comes.
4. A new kind of gain: `Gain` in `Piece.cs`, `Gains.Shown` (the number that the player reads), and the rule that uses it. For a kind of work, `Gains.OfWork` is that rule. `Gains.IsFor` says which peoples have a use for it. Its text is `gain.<Name>` in `en.json` and `es.json`.
5. `Play/Words/en.json` and `es.json`: its name, such as `piece.Mortar`. The files of a people, such as `en/rome.json`, have `learned.<People>.<Type>` for its building. The rest of its text comes from the table (`Play/Knowledge/KnowledgeWords.cs`).

`Headway` says how far a city is: the work from `Statistics`, the lessons from `CityKnowledge.School`, and what an old save had. Nothing keeps a bar. `Discovery.Settle` looks after each count which pieces are there now, and one notice names all of them.

A piece that is not in the book of a people comes to it only from a deal. Then it has the row of the people that it comes from: `Books.Row` finds it. `BookTests` finds a dead end, and it also refuses a row that gives nothing to its people.

**A learned building** is a `Design`: a type and the people whose building it is. Ask `BuildingWords.Name` for its name and `Culture.Plan` for the building. The city keeps its own building of the same type, and the learned one has a cell in the last row of its type. An order has the people in `Builders`. The own people and null mean the same: the own way.

## Add a lesson

`Play/Tutorial` teaches one action at a time. `LessonRows` is the table, `Tutor` chooses the lesson of this moment, and `LessonMemory` keeps what the player knows on the computer and not in the save.

1. `Play/Tutorial/LessonRows.cs`: a row with its moment (`Begins`, or `Place` for a building) and what ends it (`Order`, or `Done` for the screen). The plate has no case of its own for a lesson. A new kind of moment is a new field of `LessonMoment`.
2. `Play/Words/en.json` and `es.json`: `tutorial.<name>.title` and `tutorial.<name>`. Do what the words say in the game, because a lesson must be true.
3. `TutorTests`: it begins, it ends, and it does not come when the player did it before. `test/play/lessons.txt` does it with real clicks.

## Add a wish of the people

`Play/Wishes` finds what the people wish for. A wish changes nothing in the world, so it is not a rule. `WishList` looks for the wishes beside the picture. `WishTelling` says when one is told, makes its row for `NoticeList`, and writes what the save keeps in the header: when each wish was told, and the whole wish until its thanks.

1. `Play/Wishes/PeopleWishes.cs`: a row in `Kinds` (the role, the reason of the mood that it gives, and how many homes must ask), its line in `Has` and in `Helps`. The search asks `Placement.Check`, so a people never wishes for a building that it does not know.
2. `Play/Words/en.json` and `es.json`: `wish.<building>` for the row, `.words` for its tip, `.thanks`, and `step.<building>` for the button. `PeopleWishTests` names a missing one.

## Add a wish of a computer city

A computer city builds only what its table asks for. `CityPlannerTests` fails when a people has a building with no wish.

- **A building:** one row in `Sim/Cities/Planning/PlanTable.cs`, such as `new(Role.Temple, 48) { From = 30 }`. The number is its points. `From` is the number of people, and `PeopleForOne` gives a larger city more of them.
- **A better building for an old role** needs no row. When the city wants a new building for the role, it takes the best one that it knows and can pay. It replaces its homes, and a building by one with a larger `Reach`, such as a shrine by a temple. A town with nothing else to do replaces the others too, while a second building of the same work is open.
- **A good:** one row such as `new(Good.Clothes, 22) { From = 55 }`. The city then builds each workplace from the first step on, so the steps need no rows.
- **A good that only a building costs** needs no row. The city builds its workplaces when it wants that building. A good for each day, such as oil, does need a row.
- **A home** needs no row. The city takes the home with the highest `Stage` that it knows and can spare the goods for. The row `Want.BetterHome` changes the old ones, one at a time.
- **A building that waits for knowledge** needs nothing more. Its school practices for this piece, the wish with the most points first.
- **A character:** `Taste` names the trait that wants it more and earlier.
- **A new kind of place,** such as a harbor, needs a line in `Places.Find`. A workplace on stone finds its place already.

Then play `bun run rivals mayor-7-normal` and `bun run rivals skills`: each new building takes hands from the food.

## Add an achievement

1. `Sim/Achievements/Achievement.cs`: the name, inside its branch, where the easy ones come first. `AchievementKinds.cs`: its row at the same place, with a count and a goal that never close for ever. A count that is true only in one season gives `IsTime`, and needs `.later` and `.when` in the texts. Never make a branch of easy first steps, because a complete branch wins the game. `Names` lists each building of its goal and its text. A people that lacks one does not have the achievement, and can still complete the branch. Never change a name that a release has, because the saves and the profiles keep the name.
2. `Play/Words/en.json` and `es.json`: `achievement.<name>`, `.help`, `.done`, and `.progress` when the goal is more than one. A test names the missing ones.
3. `Game/Achievements/AchievementSigns.cs`: its picture on the page, a building, a good or a sign.
4. A new branch also needs a name in both files, and a look at the page at 1280x720 \*.
