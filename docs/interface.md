# The language of the panels

Read this before you make or change a panel, a menu or a tip. `docs/look.md` says how the world looks. This file says how the interface speaks.

**Each panel answers the same four questions in the same places:** who is it, what happens now, how much, and what can I do. So a player who understands one panel understands the next one.

## The eleven parts

Each part has one meaning, one place, one color rule and one sign. Use these parts and no others. The one exception is the text of F3 (`InspectView`): it is for the agents who read a screenshot, so it is plain text on a dark ground. Its second step adds colored shapes in the world (`InspectShapes`), and the text says what each color means.

1. **Head.** _Who is it._ It stands at the top left: the picture, the name, and the age as a number. A click on the picture goes there. A thing of another city has a thin band in the color of that city over its head, and its flag in the head.
2. **Now line** (`StateLine`). _What happens, and is something wrong._ It stands below the name, on one line, with at most five words. Only a site has six, which are the words of the person. After it comes a link to the place that can help. Dark is normal. Amber with "!" waits. Red with a triangle is a danger. When there is nothing to say, there is no line.
3. **Meter** (`Meter`). _How far, or how full._ It has fixed columns: picture, bar, "!", numbers. Only a work, a need, a dream and the goal of a good have a bar. Goods and work have the color of clay. Only the needs of people are green, amber or red. A bar of a good is full when its goal is there. A paler part is on the way, and a goal of up to five has one part for each unit. The bar of a piece of knowledge (`CountBar`) has a part for each source: clay for the work, blue with stripes for the school, and bronze for what an old game had. Below it, each part has a sample and its number (#599).
4. **Count** (`CountPart`). _An amount or a price._ It is a picture and a number. In a panel, its name stands between them, and a limit is words: "Wood 0 of 2". More than six counts together have no names, and the tips say them. A check mark says that all of it is there. The hammer is the time of a work, and the coin is money. Amber with "!" is missing.
5. **Tile** (`Tile`). _A person, a place or a thing in the hands._ The line around it says: click me, I lead there. An empty tile is a free place, a free bed or an empty hand. With a plus, a click sends the nearest free person to work there. A plus means nothing else in a panel. The name and the kin are in its tip.
6. **Pin** (`Tile.HasPin`, `Sign.Pin`). _I decided this._ It is a small pin on the corner of a tile, or at the number of a good. The player sent this person, chose this keeper, set this number or wants this always. No sign means that the city decides. A right click on a face, on the tile of the work or on the bar of a good gives the choice back, or takes it. The tip says it. Below a person with work stands one row: the pin, why the person is there, and "Release" or "Pin". For several people and for the people of a place, it is a command. A flag means only a city, and a lock means only "not possible yet".
7. **Steps** (`Steps`). _One of a few._ It is one strip, and the chosen step is gold. It has at most five steps. A step that is not possible yet has a lock and takes no click. Its tip must say what is missing (#505). A longer choice is a list. When the words of the steps do not say what they choose, a name stands above them, such as "Priority".
8. **Command** (`CommandRow`). _What I can do._ It is the last row of the panel, below a line: a sign, one verb and its key. The same verb always has the same order and the same key. What takes something away stands alone at the right end. It is red when something is lost.
9. **Reason.** _Why._ It is a green triangle up or a red triangle down, and at most four words. The strongest one comes first. A panel shows only the bad ones, and at most two.
10. **Tip and "more".** _The details._ A tip has a fixed order: name and key, one sentence, counts, reasons. A building of the menu has a card, see below. It never covers the panel of the selection. The arrow at the top right of a panel opens the rest.
11. **Number** (`NumberSlider`). _Exactly so much._ It is for a number that the player chooses freely, such as a pay: the name at the left, then a slider, and at the right a field to write the number. It goes from 0 up to a highest number, which the tip says. The change counts when the player lets go or leaves the field. A small mark below the line can show the usual number, and the knob stops there. A line below can say what the number would mean while the knob moves. Never use steps for such a number, and never use this part for a choice between a few things.

**The list of a person** (`SelectionPanelSteps.cs`) stands above the card and takes the place of its now line. The first row is the action of now: gold, and larger. What comes next stands below it, and only when the game knows it. A cross stands at each order of the player, and what the person chose alone has none. An order has a number, and the same number stands on the ground where it happens. Only a job at the end has the pin. The list shows four rows and "3 more". It never covers a lesson, and with no room above the card it stands beside it (#341).

**A notice, a wish and a row of a list are not new parts.** A notice is a tile with a now line. A wish is a notice about the person who asks.

**The next step** stands above the commands when the selected thing has a notice with a way out. It is one button with a picture and two or three words, such as "Build a hut" or "See the deal". So a click on a notice always does the same, and the player finds the way out in the panel. `NextSteps` in `src/Play/Words` chooses it. A step can also select what helps, such as a site or ripe plants, or raise the priority of a work. Its tip and the notice say the same.

**The bar at the top has three zones** (#628, `BarZones`). "What we have" stands at the left edge: the goods, then the chest. "When" stands in the middle of the screen: the date and the speed. "Who" stands at the right edge: the people, the mood and the pages, and the neighbors. Each zone grows away from its edge, and between two zones there is clearly more room than between two plates. On a narrow screen the time moves first, then there is less air, then the bar gets a little smaller, and then the right zone takes a second row.

**The version of the game** stands at the lower left corner of the start menu, and at the foot of the menu of the play (`VersionMark`), small and quiet. It is never on the screen during play. [P] A newer one makes it light, with the amber "!" of a thing that waits.

**A place to write** is white with a thin line, and its question stands above it: one line (`Style.Field`) or a few (`Style.Area`). Only a menu has one, such as the form for ideas and problems (`ReportPage`), and the line of the cheats.

**The symbol of the studio** stands at the lower right corner of the start menu (`StudioMark`). It is only the logo, with no plate. [P] Under the mouse, the name "Triunity Studios" comes out from behind it. A click opens the web page. The page of credits has the whole logo.

**The date of the top bar has one mark for each day of the season** (`SeasonPills`). A past day is full, today fills with the day, and the others are empty. A text that names a time to wait for says the day too: "Autumn, day 2, year 1".

## The menu of buildings

It is a table, so it has two rows of steps: the types at its side and the stages at its top. `BuildMenu` and `OpenMenu` in `src/Play/Build` have its rules, and `CommandCard` draws it.

- **Only this menu has tabs at its side** (`TypeTabs`). They are the paper tabs of a book: a drawn sign, the open one gold and a little farther out. The name of the open type is the title.
- **One grid of edges.** The title and the first button have one left edge, and the cross and the last button have one right edge. The card above has the same edges. All gaps between the buttons are equal.
- **The building fills its button,** and the signs lie over it. `PhotoRoom` cuts each photo to what the camera sees, for all panels. Below each building lies a piece of pale earth, so that a camp of a few posts is clear too.
- **What the city cannot build yet has no color at all** (`gray.gdshader`). A pale red roof looks like another building.
- **A closed stage has a lock,** and its tip says first what opens it: the sign of a person, "14 of 20 people" and a bar of clay. What the stage will bring is below, in soft ink. The tip is as narrow as its words. It stands right above its step and points to it, and the name of the step gets dark.
- **No tab and no button ever moves.** A type with nothing in the open stage is pale, and an empty cell stays empty.
- **Each corner of a button has one meaning** (`BuildingSlot`): what the building gives at the top left, what is missing at the top right, whose it is or that it is the better one at the bottom left, and its key at the bottom right.
- **At the top right** stands a lock for a missing knowledge, or a wide amber plate with "!" and the picture of a material. It is not the plate of what the building gives, so nobody reads it as a second gift. It comes only for a material that a place must dig first, such as clay, while the city has none and no such place. All other missing goods are in the card. Only the lock makes the button gray, because a site can wait for its material.
- **At the bottom left** stands the flag of a people whose building it is, or the green triangle of the better building in the replace tool. No building ever has both.
- **The sign of what it gives** comes from the rules (`MenuSigns`): the good that its people make, or the sign of its role.

## The card of a building

Before the click, the card says what a building is for, what it needs, how long it takes and what it gives. The person asked for a simple word before each part, because a sign alone was not clear. `BuildingCards` in `src/Play/Build` makes it from the rules, and `CardRows` draws it.

- **The order is fixed:** name and key, the reason that blocks it (amber with "!"), what it is for, the rows, and what happens after the click.
- **The rows, in this order:** Needs, To build, Makes, Gives, Work, Use, Where, Advantage. A row with nothing to say is not there.
- **Work is who works there. Use is who uses it,** such as pupils and visitors. Never count a person in both. The panel has the same two rows, see below.
- **Advantage (Ventaja) compares with the simpler building of the same role.** It has at most eight words and the name of that building, in each language: "twice as much water as the dug well". `Advantage` makes it. Who lives there or comes there can read two gains. For all others it says the one that matters most, because the card has a row for the jobs. A number that is a maximum says "up to". The word "Mejora" was not clear: it can mean that a building that stands gets better. `AdvantageTests` holds each sentence, and a test finds a later building with no gain.
- **A building that waits for knowledge says which number brings it:** "Trees cut: 16 of 48", and what must come first. The page of the knowledge, the list of the school and the page of the statistics show the same number. There is never a percent (#599).
- **Where says how near the homes must be:** a temple counts for homes that are less than 100 m away, and a shrine for less than 60 m.
- **The name of the good stands beside its picture,** because the mouse cannot reach a tip.

Take the same words and the same order in the panels.

## The people of a building

Each panel of a building has at most two rows about people, in this order (`PlacePeople` in `src/Play/Panels`, drawn by `PeopleRows.cs`):

- **Working here** (Trabajan aquí): who does something for the city there. This is the Work of the card, and each panel has this title. A city with coins pays for it.
- **Use** (Uso): who does something for itself there. At the right end stands what the use gives, such as knowledge or joy. When a use gets a price, it stands there too.

Each row has the same form: the word, how many of how many ("2 of 4"), a tile for each person, and an empty tile for each free place. A row that has no places is not there: nobody works in a temple, and to drink at a well has no limit.

- **Each free place of work has a plus.** A place of use has none, because people choose their free time alone.
- **A site is a place of work** while people build it. The same people bring its goods, so they stand in one row. A small picture on the tile says who brings something now.
- **Who works at a site reads so everywhere,** such as "Builder at the farm", also on the way with a log. Whom the player sent has the pin until the site is ready.
- **Who works somewhere for some hours reads so too,** such as a person whom the player leads to a site. The own job comes behind it, and as a small picture on the corner of the tile.
- **Never decide alone if something is work.** `PlaceParts` in `src/Sim/Work` says it, from the same rule that pays the coins.
- **A home has no such row.** Its tiles are the people who live there.

## The goals of a place

Each building with goods has the same part (`GoalTable`): the title "Goals", the button "Edit", and below both a box with the bars. [P] The box holds them together, because without it the title and the button did not seem to belong to the bars.

- **They bring** and **They make** are its two groups. With both, they stand beside each other.
- **"Edit" opens all goods at once.** Each has one row: what happens now, a line with the goal as its knob and with what is there as its color, the number with "-" and "+", and "Automatic". [P]
- **"Automatic" is gold while the city chooses.** Another number turns it off, and a click gives the good back.
- **A change counts at once.** "Done" only closes the rows. A row that the player changed has a warm ground until then.
- **"!" means that nobody can get it,** and the row says why. A pin means that the player chose it.

## What a place pays

A city with coins shows it in the panel of each place with work (`PayLine`), in one line: the coin, "Pays 7 coins for 2 logs", and "Paid yesterday: 14" at the right end. A place that sells has its own count of the day below it.

- **A click opens the numbers of this place:** one for the product, one to bring a load, and the two steps "Each thing" and "The day".
- **The pin means that the player chose the numbers here.** "General pay", or a right click on the line, gives the common number back.
- **The page of the chest has one number for each work that the city has** (`PayNumbers` makes both). The number to bring is there only for stores and sites.
- **Say the coins for a load or a batch,** and never for one loaf, because one loaf is worth less than one coin.
- **Who earns little says why** (`LowPay`): in the panel of the person, in the panel of the place, and on the page of the chest. It names a cause and a way out.
- **A site has this line behind its arrow,** because its panel stays small.

## What a good costs

The prices are a row of counts (`PricePart`) below the word "Prices" with its coin: a picture with a number for each good (#533). Each one has the thin line of a button, because a number alone reads as an amount in stock. The open one is gold.

- **On the page of the chest** they are the general prices in three groups: food, firewood and comforts. Only goods that the city has are there.
- **In the panel of a place that sells** they are the prices of this place. The pin means that the player chose one here. "General price", or a right click on the count, gives the general one back. Only what lies there, bread when the city has some, and what has its own price are in the row, in the order of the page of the chest.
- **A click opens the number of this good,** one at a time. Below it stands who can pay it, while the knob moves. The page of the chest says also how the chest and the mood stand in four days, compared with the usual price. So the words stay true after the click. "Usual price" gives that one back, and the knob stops at its mark.
- **In the panel of a place, the number opens above the prices.** That panel stands on its lower edge, so no price moves below the mouse.
- **"!" means too dear:** a quarter of the families could pay the usual price for a day, and cannot pay this one. The panel of the place says it in its reasons too.

## The panel of a site

One look must be enough. The person decided its parts (#520):

- **The name says that it is not ready:** "Hut (being built)".
- **The now line says what stops the work:** materials and workers, only workers, the goods that its people bring now, the good that the city lacks, or nothing when all goes well and at night (`BuildingNow`).
- **One bar:** the hammer and a percent. It has no hours and no tip. The hours stand on the card, before the click, and behind the arrow.
- **The goods are counts.** The coins of a city that pays are one more count, and never a sign alone.
- **Below them stand the people, and then the commands.** A site takes no orders for goods.

A demolition has the same panel. Its counts are what comes back.

## The sign of a lack

A place that stands still for want of a good has one sign over it (`LackSigns`): the picture of the good with one thin ink line through it, on a small light plate with a point. It is never red, because it does not forbid. The tip says why, and a click selects the place. It comes and goes softly, at most five are in the picture, and places near each other share one. In a chain, only the first cause has it (`LackWatch`).

## The order

- **In a panel:** head and now line, then meters and counts, then tiles and steps, then commands. "More" is always at the top right.
- **Each panel of a selection has the same width,** so nothing jumps between two selections. The bottom row stays in its place.
- **The right corner has only "Build".** It never moves, and its menu opens there.
- **A page opens at the top left,** and it uses the parts of a panel (`PageFrame.cs`). It has the same width as the other pages. It shows first what a player needs to decide, and the arrow opens the rest. When it has parts to choose, the now line stands below them. So the choice never moves below the mouse. The wheel over a page never moves the world.
- **A page can have one picture that explains,** such as a chart or the ring of the coins (`RingView`). It is no control: its numbers are counts, and its words are in its tip. The map of a new game is the one exception: the numbers on it are buttons, and they do the same as the row "Location" on the card of a neighbor.
- **The page of the statistics is only counts,** one below the other, with one column for this year and one for the total. The names of the columns stay in sight while the wheel moves the rows. Below a name stands how far the next piece of knowledge is, such as "128 of 160 for the frame saw" (#599). It is the number of the page of the knowledge, so it has the lessons too, and the total beside it has none. A count whose total is still zero has no row. The number of this year can be zero.
- **The page of the achievements shows first what is near** (`AchievementPanel`): for each of at most three, its picture, its name, what to do, and a meter. Below a line, the steps choose the branch, with how many are done. Its list has a medal or an empty place, the name and the count, and the tip says the rest (#590).
- **The time of a chart stands at the right end of its title,** because it is a choice for the chart and not for the page.
- **A menu has the same strips** (`ChoiceStrip.cs`): the topic at the left, the choices at the right, one line for each. A sentence about a choice is in its tip.
- **A page that sets up several cities has a card for each one** (`CityCard.cs`): the head, then its strips. A line in the color of the city stands along the whole left side of its card, also of the own one, so each row shows its owner when the head is out of sight. The card has no box and no band. The arrow in the head opens the rest, and the cross at the right end takes the city away. The room between two cards is larger than the room inside one. The button with "+" for one more stands below the last card, and one sentence with the reason takes its place when nobody else fits.
- **A long list has groups** as steps, such as "Next", "Known" and "Later". A chart shows one thing at a time, and a row of steps chooses it.
- **All notices stand in one list, with no groups** (`NoticeList`, `NoticeStack`). The dangers come first and are red, and then the newest. At most six rows are in sight, and the others wait behind "and 4 more". What is no warning goes there first, and of that what matters for a shorter time. A danger, a messenger and a favorite never go there. The news of a favorite or of the family has a small star before the words, and the star is the sign of a favorite everywhere. Each row is about one thing. A click selects it, the camera goes there, and it follows a person. A row with no true thing has no arrow. Below the mouse, the list stands still. Each row has a pale ✕, and a row with a time has a pin that comes with the pointer (`NoticeMark`). The time of a row is time of play.

## The window of a deal

Each deal with a neighbor has the same window (`DealPage.cs`): a new offer of ours, a present, a peace and an offer of theirs. The person liked its mockup (#537), so a later part goes into this window and gets no page of its own.

- **Two sides with simple verbs:** "You offer" and "You ask for", or "They offer" and "They ask for". What we give stands at the left in our window, and what they give stands at the left in theirs. An agreed deal says "We give" and "They give". The two arrows stand between the sides.
- **Each thing is a card:** a picture, one or two words, and which one it is below them. A good has "−", its number and "+". All others have a small cross. A peace has its length as steps below its card.
- **"+ Add" is an empty place with dashes.** A click opens the board below both sides, and the place is gold. The board has the question "What do you offer?" and a tile for each thing that can go on this side now. A click on a tile puts it in and closes the board. While the board is open, the buttons are away. Esc closes the board first and then the window.
- **One line says the probable answer,** with a face, and below it what our people saw.
- **Two large buttons end the window.** The gold one does it, and its second line says what happens then or why it is not possible: "A messenger leaves the square", "A square is necessary". Goods that the city lacks do not stop the button, because the order waits for them. A panel has one gold button for each deal.
- **On the page of the neighbor,** each thing that goes on is a box: their messenger with "See", our orders for them (`OrderBox.cs`), and each agreed deal with both sides (`DealSides.cs`). A box with a cross can go away.
- **The panel of a square** (`SquarePart.cs`) has three parts below its people. "They came to deal" has each waiting messenger with "See". "Neighbors" has one row for each one: flag, name, a face with how they see us, and the gold "+ Deal". "Orders 3 of 10" is a list with the same boxes as on the page of the neighbor. The first line of a box is the flag, the name and the deal. The second one is its state with one sign: the feet for a messenger, the picture and the bar of a good that comes together, a green tick or a red cross. The list scrolls when it is longer than about three short boxes. An empty list has an empty place with dashes and the words that say how to fill it. After "Order", the window closes and this panel shows the order.

## The panel of a school

"What do they practice?" is the question of the panel (`SchoolPart`, from `SchoolSheet`). It is a longer choice, so it is a list and no steps (#599).

- **One line for each work:** its picture, its name, its number, the bar, and "Leads to:" with the next piece. The line of now is gold. A click on the own choice, also with the right button, gives it back. The right button does nothing on the line that the school chose. The tip says what came from work and what from the school. The list shows only whole lines.
- **At the end of the title** stands who chose: the pin with "You chose", or "The school chooses".
- **The last line says one lesson:** its goods, and what it counts for now.
- **The order never changes,** so no line moves below the mouse. A work that leads to nothing more goes away.
- **On the page of the knowledge,** "Practice" stays gray at its place when no practice helps the piece. So "Build" never moves.
- **"Give lessons" takes no click,** because each lesson counts as one. It stands there so that the player sees what the lessons bring.

## A led body

The player who leads a person sees two plates (`HandPrompt`).

- **The body, at the lower left** (`BodyPlate`): name, work, the four needs as meters, and the hands with their weight.
- **The deeds, in the lower middle, a little to the right** (`DeedRows`): the name of the one thing in front, why this person may not use it, and one row for each deed. The strong row has the key, and the wheel moves it. A thin line parts the deeds of the thing from those of the own body. While the body works, only the bar of the work stays.
- **One soft mark** in the world shows the thing. It does not move and does not blink.

## The words

- **A sentence may be only** a first lesson, the sentence of a tip, a question of a messenger, the story of a life, the purpose on the card of a building, or the result at the pointer.
- **A word must stay for** the name of a thing, the now line and the verb of a command. A beginner cannot guess these from a sign.
- **A sign with a number says** goods, limits, time, people, beds, distance, price and change.
- **Only a tip says** the kin, the weight, the skill, why somebody does a step, and the parts of a work.
- **Leave out what says nothing,** such as "Nothing", "No reasons yet" or "the same as yesterday". Leave out what a sign beside it already says.
- **A verb of a command has at most nine letters,** in each language. A test checks it.
- **For a screen reader,** each sign keeps its whole sentence as `AccessibilityName`.

## The signs

There are two families, and a player tells them apart at once:

- **A thing that you own or can hold is painted,** in its own colors and in the light of the world: goods, tools, buildings, faces, animals. The pictures come from `IconStudio`. A group of goods is a painted thing too, such as the basket for all food.
- **An action or an information is a drawn sign,** as if carved in a seal: commands, needs, moods, people, beds, time, warnings, arrows. It has two tones of one color, the dark form and its side in the light. The drawings are in `SignArt.cs`, with true curves. Never give such a sign colors of its own, because then it looks like a good. The pin is the one exception, because the person chose it with its colors (#523): `Glyph` gives them only where something is fixed.

**Money is a thing that the city and the families own, so the coin is painted** (`Sign.Coin`): one coin of gold and bronze with a head from the side, a light from the top left and a dark edge (#631). It stands in all places, large and small. It does not take the color of a state, so the number and the "!" say a problem.

How to draw a sign:

- **Take a thing for an idea,** and not a letter or a symbol of a computer: a signpost to go, an eye to follow, a broken house to demolish.
- **Use one large form that fills the square,** with an edge of at least 1.6 of 24. A sign for less than 16 pixels stays simple, such as a triangle or a lock.
- **Look at it beside all others** with `bun run capture signs.png --signs=all`: large, in a command, chosen, pale and small.
- **One sign has one meaning.** Look in `Sign.cs` before you draw a new one.
- **A state always has its own form too:** "!" in a circle, a triangle, or a face. A chosen thing is gold and has a border. Nothing uses only red against green.
- **A new thing takes the old parts.** An order to a place is a meter with steps. A carrier is a tile. A price is a row of counts. When a panel seems to need a new part, look for the question that it answers.

## It must hold

- The smallest canvas is 1066x600, with very large letters in Spanish. Land stays free around the panel.
- A list with many goods shows first those with a problem, then those with a pin, then the fullest. "More" opens the rest.
- All colors come from the palette of the civilization. The signs stay the same.
