# Terra Imperii: product brief

Read this file before any decision about the game. It says what the game must be, and who decided each point.

- **[P]** The person asked for it or approved it. Do not change it without the person.
- **[A]** An agent chose it. An agent can change it with a good reason. Record the reason in the issue.
- **(#12)** The part comes with that issue. While the issue is open, the line is the plan and not the game of today.

## The game in one paragraph

Terra Imperii is a city builder with the controls of a real-time strategy (RTS) game, set between 2000 BC and AD 1500, before the age of guns. The player makes an empire grow: homes, food, goods, transport, knowledge and happy citizens. War is a means, never the goal. [P]

## Goals that must not change

1. **Calm play.** The player can enjoy the game without constant battles. [P]
2. **Growth wins.** The player wins when a branch of achievements is complete, not when a rival is dead. [P]
3. **Every citizen is a person.** Each one has needs, a body, skills, an age and an inventory. [P]
4. **Fluid control.** An Age of Empires 4 player feels at home in the first minute. [P]
5. **A living, polished world.** Small events, sound, animation and feedback make the world feel alive. [P]

## What the player leads

- The player leads an imperium, like the name of the game, and not a city. Few texts on the screen say "city". [P] (#576)
- A new game has the name of the imperium. [P] The page of a new game proposes a Latin one, such as "Imperium Aurelium", and the player can write another. The curtain, the saves, the charts and the achievements show it. [A] (#576)
- "Imperium" and "imperio" name the whole: a new game, the achievements and the page of the charts. Playing together speaks of a "game" ("partida"), because the player opens, joins and closes a game, and only its help says that all lead one imperium. Most sentences need no such word: they speak of "your people", of "you", or only of the thing. A neighbor has its name, or it is "the neighbor". [A] (#576)
- "City" and "ciudad" stay for the third stage and for a real place, such as the achievement "A city of brick". `ImperiumWordTests` has the short list of these texts. "City builder" stays as the kind of game, on the web page too, because players search for it. [A] (#576)
- In this file and in the code, a city is the people of one player or of one neighbor with all that they have. A person who plays never reads this meaning. [A]

## The games that inspire it

The person loves these games and wants the best of each, not a copy. [P]

| Game                    | What to take                                                                      |
| ----------------------- | --------------------------------------------------------------------------------- |
| **Age of Empires 4**    | The controls, the shortcuts, the civilizations. Not the rush to destroy the rival |
| **Cities: Skylines**    | The joy of a city that you design, and services that people need                  |
| **Imperium Civitas II** | The Roman time, happy or unhappy people, schools, citizens with an age            |
| **0 A.D.**              | Borders around buildings, many civilizations                                      |
| **Timberborn**          | Work that depends on goods, water and good ways                                   |
| **Nova Roma, Anno 117** | The Roman mood, the chains of goods                                               |
| **Transport Fever**     | The joy to see goods travel                                                       |
| **Factorio**            | Research that uses goods                                                          |
| **Dark Souls**          | Direct combat where the right moment counts                                       |

When this file has no answer, ask how these games solve it. Then choose the calm way.

## Control of people

There are three levels. Each automatic action of a citizen must also be possible by hand. [P]

1. **Workplace.** The player builds a workplace. Free citizens take the jobs.
2. **Order.** The player selects a citizen and assigns a job.
3. **Direct control.** The player becomes a citizen, in first person or close third person. When the citizen dies, the player goes back to the normal camera.

Direct control runs at normal speed. [P] Direct work (chop, carry, store) comes first. Direct combat comes second: shield, dodge and timed attacks. Both belong to version 1. [P]

- Who leads a person sees the needs and the work of this person. The offered action belongs to the thing in view. The person can take a tool from its place and use it. [P] (#321)
- A person whom the player leads stops only at things that the player can see, and walks into an open building from each open side. [P] A house has only its door. Wheels, and people whom nobody leads, keep the way to the door. [A] (#613)
- A led person sees their needs, their work and their hands. The key acts on the one thing in the middle of the view. In the home of another family, the words say whose it is and where the own bed is. [P] for the wish, [A] for the panels. (#321)
- A thing that this person may not use says why, such as the bed of somebody else. [P] (#321)
- A very tired person walks and works slower. Nobody takes the control away from the player. [A] (#321)

### Military jobs

A job has a target. The target is a place or another entity. [P]

- **Place:** defend a position, patrol a route, advance to a point.
- **Entity:** attack, follow or escort a unit, a group or a building. The job moves with its target. It ends when the target dies, or when the soldiers lose it. [A]
- Nobody attacks a building yet: no rule says what a weapon does to a wall. Soldiers can escort one. [A]
- A soldier has no other job, but still eats, drinks and sleeps. At night the weapons lie in the training ground or in the clearing. [A]

### Combat

- The same blow does the same harm, whether a player or the game leads the person. [A]
- What counts: the moment, the distance, the direction, the breath, the body and the practice. There is only a little luck. [A]
- A shield stops a blow from the front, and costs breath. A dodge helps only in the short time in which the blow arrives. A tired person strikes weakly. [A]
- The weapons are a spear, a sword and a sling. A tool or a fist also hurts, but less. The sling throws pebbles that lie everywhere. A shield takes the hand of the tool. [A]
- Weapons live in the training ground, with room for twelve of each kind. A soldier fetches them there. The builders make the first four of each kind, from its wood and stone. After that, its people make spears, slings and shields from wood and wool at a table, before they practice. Nobody makes swords until people melt iron. [A] (#335)
- A hamlet can have simple warriors. [P] (#562) Its training clearing has a post, a man of straw and a rack for four spears of wood, with points that the fire made hard. Two of them come from the wood of the building, and with no goal of the player its people only replace those that are lost. The player can set a goal of up to four. Whoever practices takes a real spear from the rack, and brings it back when the own family needs food or wood. It is still a citizen and no soldier, so this person runs from an enemy, as all others. The place needs no knowledge. [A] (#562)
- A blow of the sword hurts most, then the spear of the town, the spear of the clearing, the stone of a sling, a hunting spear, another tool, and a fist. A soldier first takes a free spear of the town, because it reaches far, then a sword, a sling and last the spear of the clearing. In peace, a soldier brings the spear of the clearing back when the town has something better. Without a weapon, a soldier keeps the tool and takes no shield. [A] (#562)
- In 200 fights of two against two with the spear of the town, a pair with the spear of the clearing wins 41 when nobody practiced, 62 when all have a little practice (2,000 ticks), and 84 when all practiced until they work for the city again (about 11,000 ticks). The spear of the town wins 71, 110 and 115. A hunting spear wins 7 to 14, and an axe or bare hands win none. [A] (#562)
- The clearing only defends. Its spears count for no army, also when a training ground keeps them, and soldiers who go to another city leave them at home. So a hamlet threatens nobody. A computer city builds a clearing only in an open quarrel. The training ground keeps the spears of the clearing that it replaces. [A] (#562)
- People learn to fight in the training ground or in the clearing, where nobody gets hurt. A real fight teaches more. [A]
- People are afraid. Somebody with a bad wound, or alone against three, runs home, and the soldiers of the other side let this person go. So most people live after a fight. A person with no military job runs at the first wound. Who runs is no soldier any more, until the player gives a new order. [A]
- A wound heals in some days with food, sleep and a warm home. Without food, it does not heal. When the danger is over, a soldier with a bad wound also goes to bed, and then comes back to the post. [A]
- The dead leave their goods on the ground, and the family is sad. [A]
- Nobody can hurt a child, and children never fight. [A]
- An attack with no war is an incident, and not a war. The first one makes the neighbor sad, and a messenger asks for a payment. A second one before the payment, or a death, closes the doors. Then presents open them again, as for cut trees. Blows of the same city with less than a minute between them are one attack. [A]
- In a war, soldiers spare the messengers. Else nobody could offer peace. [A]
- An army comes only behind closed doors, for a wrong that is still open. First a messenger brings an ultimatum. After a refusal, or with no answer, the soldiers gather at home for two and a half minutes, and only then they come. A neighbor with much fear, with few people or with no weapons in a training ground does not come. A present that opens the doors sends the army home. [A]
- A player who answers the complaints can live for ever with no war. [A]
- An army has two to five soldiers. More than two come only when they are at most a third of the adults of the other city. It comes in the morning, and never in winter. It goes home before the night, or when more than half of it is gone. Then the neighbor has no wish for another fight for about eight days. [A]
- With several neighbors, only one threatens or sends soldiers at a time. After a fight, all of them leave us in peace for about eight days. No soldiers go from one neighbor to another one. [A]
- The player can end the war at any time on the page of the neighbor: the city gives what the soldiers came for, and they go home. [A]
- To attack is an order of its own, with its own button. In peace, no other click can begin a fight. In a war, the right button on an enemy attacks too. When the war ends, our soldiers stop at once and hold their place. They also hold it when their target runs, dies or is lost. [A]
- People with no weapon do not fight. They run home from an enemy with a weapon. A city that somebody attacks calls some of its people, and they go back to work after it. [A]
- Only free hands practice, because work comes first. The player can choose more practice at each place. [A]
- Somebody with a bad wound stays at home, and the family there helps the wound to heal. [A]
- In a body, the left button strikes, the right button holds the shield, and one key dodges. The blow goes where the person looks. A person in a body cannot strike somebody who is no enemy. [A]
- Nobody steps into the body of an enemy. Two people with shields stay 1.4 m apart, so that no shield goes into the other one. Who runs away goes around the enemy, and the winner stays. The player always sees the weapon of the enemy, except behind the own raised shield. [A]
- The screen shows no blood. A bar over the head and the movement of the body show who is hurt. [A]

## Camera and input

- The camera moves, turns and zooms freely, and it always answers at once. [P]
- The shortcuts follow Age of Empires 4: control groups, hotkeys for each action, and quick jumps. [P]
- A double click selects every visible entity of the same type. A mixed selection shows the actions that all its members share. [P]
- A single player can pause and change the speed. [P]
- Before each click, the player can know what will happen. With people selected, the words at the pointer say what a right click does. [P] They name the deed and its consequence, and say if an order counts once or from now on. [A] (#306)
- When a place offers several actions, a quick right click does the most likely one, and a hold shows all. [P] The actions stand in a list and not in a circle, because each row says its consequence. [A] (#319)
- A tree that a person cuts by order serves for something. [P] The same person carries the first load home or to a store. [A] (#306)
- With Shift, a person gets several orders, one after another, and the player sees them. [P] (#341) At most eight. Needs of the body come in between, and a step that is not possible any more is left out with its reason. An order with no Shift ends the chain. A job or a duty is always the last step. A tool that a step took stays with the person until the chain is over, and then it goes back to its store. [A]
- The key F follows a person or a thing until the player moves the camera or presses F again. [P] The zoom and the turn do not end it. [A] (#309)
- A building can stand at any angle. A tap on the key R turns it in fixed steps, and a hold turns it freely. [P] The step is 45 degrees. [A] (#324, #332)
- The first village and the computer cities turn their houses a little off the grid, at most 9 degrees, and only where it closes no more ground. [A] (#324)
- The player can change each key, the loudness of each kind of sound, and the size of the letters. [P]
- Esc, the arrows, 1 to 9 and the mouse stay as they are. A key that has another use can swap with it. [A]

## Citizens

- Needs: food, water, a place to sleep, and heat (clothes outside, fuel at home). [P]
- Body: strength, speed and fitness change what a citizen can carry, how fast they work and how they fight. Age and sex count too. [P]
- Any adult can become a soldier with enough training. [P]
- Tools, weapons and goods are real objects in an inventory. Hands are limited: a citizen with a sword cannot carry a log. [P]
- A citizen takes the tool of the job at the workplace, and leaves it there after work. [P]
- There are two ways to work. **The player sent the person:** a pin shows it, and the person stays, also when there is nothing to do here or free work elsewhere. **The person came alone,** because this work was needed, and can go again at any time. To release somebody is easy: one click, or a right click on the face. [P] (#523, and #322 before it)
- The player sends for always, or for one day as the second row of the list of a long right click. Then the person chooses alone again. A pin at a site goes away with the site. Who is released goes on until other work is more important, and the same button fixes the person again. So there is no dialog. [A] (#523)
- A fixed person never leaves for other work, also in a hunger, but eats, drinks, sleeps and gets warm. The notice about food says how many fixed people do other work. A pin in the bar at the top shows how many there are, and a click selects all. [A] (#523)
- The pin is the one sign for "I decided this": a person at a work, the keeper of a home, the numbers of a shelf, what a place always makes, and a good in the bar at the top. On a face and at a number, a right click takes it back. The person chose the drawing. [P] The other places are a choice of an agent. [A] (#523)
- The player can see what each person does, why, and where they go. Load, work, home and family are separate parts of the panel. [P] The game never invents a reason. [A] (#317)
- The reason has its number, such as "The building site still needs 4 stones". When the rules are not sure, the panel shows no reason. Soft dots on the ground show the direction of the goal and not the exact way. The story of a life has its own page beside the mood. [A] (#317)
- When the person whom the player leads dies, the message names the cause. [A] (#272)
- One person of a family keeps the home, fetches what all need, and cooks. [P] In a small village, this is only a duty of some minutes. [A] (#336, #349)
- People need fire and water to cook. [P] In the evening, the keeper cooks at the fire of the home. The keeper brings one jar from a well or a spring at most 100 m away. In the time of work, this is only for a home at most 60 m away. The keeper puts one or two foods of the home into the pot. The pot gives exactly the food that went in, so nobody pays twice. Cooking takes no time from the work, and no extra wood. When warm clothes let the keeper work longer, the adult who is free first cooks. A home that cannot cook says in its panel what is missing, with no notice. [A] (#349)
- All of the family sit down together, at the latest usual bedtime of the family. Nobody waits in real hunger: who is hungry at noon eats at noon. Nobody waits until late at night. Who comes late eats what is left. When there is no water, no fire or no keeper, the family eats as before. An order of the player always comes first. Who leaves for a long way eats before. What is left in the pot is cold food for the next day. A warm meal is worth 5 points of mood until the next evening. [A] (#349)
- From 48 years on, a person who lost the partner goes to live with a child, and only with a married one. A bed is free there, and a young couple keeps one more for a child. The home is not worse than the old one, has food and lies near the work. They are one family with one purse again. Before a family becomes too large and has to divide, the old person goes to live alone again. Who got a home from the player stays there. When the player gives the old person an own home, only this person moves. [A] (#349)
- The family chooses the keeper: first an adult without a job, then an old person, and never by sex. The player can choose another one with a long right click on the home. When the keeper dies, is ill, is a soldier, travels or is led by the player, another adult takes over at once. A keeper that the player chose comes back later. [A] (#336)
- The keeper brings all that the home lacks in one basket: food for one day, and the wood of the winter from autumn on. The city chooses somebody without a job first, so no workplace loses people. A keeper with a job goes when the workplace has nothing to do. When the home has no meal for each person, or little wood in the winter, the keeper goes before the own work. Another place near the way home is worth a second stop. When a home is hungry or cold soon and its keeper is not on the way, somebody of the nearest store brings the goods. Children from 8 years bring small things for the own home, from places near it. (#522) Other work puts the basket on the ground, and a heavy basket makes the way slower. [A] (#336)
- The keeper compares the store with the land near the home: the forest and the bushes. When no store has food or the family cannot pay, it can also hunt rabbits with stones. The way that needs clearly less time wins, so a home far from the store cuts its own firewood. An empty table comes before the wood for later. A person who is cold or hungry soon looks only at the first load. When no store has any wood, the family goes twice as far for a tree. The trees in the yards stay, and nobody begins a tree that the evening would end. The rest of the tree waits half a day for the family. Then it is for everybody. [A] (#355)
- Old people take light work first: from 48 years on, the school, the loom, the well and the home. Nobody has to leave a job for it. [A] (#336)
- A child belongs to the family of the parents until the wedding. [A] (#353)
- Not every citizen knows where each thing is. [P]
- Children grow three times faster than adults, so a child is an adult after about three hours at normal speed. A year in the life of an adult takes 40 minutes. This clock of the body does not follow the seasons, so longer days give nobody a longer childhood. [A] (#548)
- **At a building, a person works or uses it.** Work (Trabajo) is what somebody does for the city, in a place of work, and it gets pay. To build is such a work. Use (Uso) is all else: to visit a temple, to play or to enjoy something. A use can cost coins, a good or nothing, and it can give joy, a good or nothing. All of the game follows these two words, with few systems. [P] (#508)
- **Who works at a site brings its goods and builds, until it is ready.** It is one place of work. Free places fill alone, or the player sends somebody. Who the player sent stays until the end. Who came alone can leave for something more important. They build while the goods still arrive, and never more than the part that came. Then the work of the place changes: first people build the mill, and later a miller works in it. [P] Nobody else carries goods there. A site has four places, and a demolition is the same. The trees come first. For a need, people go away for a moment and come back: to eat, drink, sleep or get warm, or when the own home is hungry or cold. The cells of a road or a canal are one work, with one person in each cell. When the city lacks a good, who came alone leaves after half a minute, and who was sent waits there. At the end, all are free again. The workplaces come first. One adult in four takes no usual job, and these people build or work in a store. Children do not build. One load by an order of the player needs no place. [A] (#521)
- The tool bench has one place of work, as each other workplace. It is open only while the city lacks a tool, or while the player asks for one. Who came alone goes to other work after that, and who was sent stays. [A] (#522) To learn is a use. To teach, to carry and to practice with weapons are work. Before coins, all people in a market are visitors, also those behind the tables. [A] (#508)
- One look at the panel of a site is enough. Its name says that it is not ready, and the line below says what it needs. It has one bar with a percent and no hours, the goods as numbers, and the people who work there. The player can add people there. It takes no orders for goods. [P] A click on a plus sends the nearest free adult: first who has nothing to do, then who works without a job, then who came alone to another site. Nobody leaves a job, an order of the player, a meal or the bed for it. Workshops, homes and demolitions count their goods in the same way. Only a store keeps its bars, because the player asks how full it is. [A] (#520)
- Free people visit the market, the temple, the well and friends, and children play near home. After the work, each adult goes out once, except in winter. Then the family sits at its fire. The player can also send them with a right click. In winter, a visitor turns back in time to be home at bedtime. An order also counts at night, but only as long as the person is warm enough for the way back. [A]
- Work comes first. A visitor on the way turns around for it. Who is already at a stall or prays ends that first, for at most 18 seconds. [A]
- The joy comes from the visit and not from the building. It lasts three and a half days, so it carries a person over the winter. A market or a temple that is far from home helps less, and the mood says so. People go to the place that gives them the most joy after its walk, so they walk past the shrine to a temple. When it is full, they go to the shrine. A visit to a simple place never takes away the joy of a better one. Who prays keeps one place for the whole visit, and at a market people go from table to table. [A] (#504)
- The stalls show the bread, grain, flour, tools, water, pots, clothes and meat that the city has, and an empty table says that there is none. Before coins it is only a picture: no good leaves a store. [A] (#357)
- A very unhappy family leaves the city after a day and a half. It stays if the mood becomes bearable before that. The game always shows the reasons. [A]
- New families come only to a city with free beds, food, a good mood and about four logs for each home. So hunger and cold have a price. [A] It was two logs. Since people gather food by hand, fewer die of hunger, and more of them would come to a city whose woods are empty. (#330)
- Each person has the story of a life in a few lines: the birth, the work, the wedding, the children and the losses. Each line comes from a real event. A person keeps ten lines at most, so a save stays small. The first people have no birth in their story, because nobody saw it. [A]
- **News of a favorite stands in the list of the notices, with a small star.** The star says: this matters to you. [P] (#545) For all others, births and weddings are no news, but the first of each thing in the city is. [P] (#545)
- A favorite tells: born, grown up, each new work, married, had a child, found knowledge, hurt, thinks of leaving, leaves, died, and hunger, thirst or cold when the health falls. The family tells only birth, wedding and death, and says who it is. One event is one row. When a favorite is one of several, the row names the favorite and a click selects that person. A death by hunger, thirst, cold or a fight and a family that comes or goes are told for everybody. No rule looks at the size of the city. The news never blinks and has no sound of its own. [A] (#545)
- A death says the name and what the person did. The family walks to a grave outside the houses. The first visitor lays the stone, and the grave stays for ever. Nobody can build on it, so no grave lies in a zone of a material. Each people has its own form of a grave. [A]
- The sign of the people shows these four conditions, and each one with its repair. The page of the city adds the conditions of a birth. No text says that all is well while no family can come. [A]
- When two beds stay free for a day and nobody comes, a traveller stops at the store, says what is missing, and goes on. The next one comes two days later at the earliest. Nobody can command or hurt a traveller. [A]
- Slavery exists as a historical social status. It brings unrest and the risk of revolt, and a society can end it. [A]

## Time

- Days are longer than the 10 minutes of the first versions, so that the player has time to look at the town. [P] One day takes 15 minutes at normal speed: 10 minutes of light and 5 minutes of night. [A] (#548) Each season has three days, so a year has twelve days and takes three hours. The top bar has one mark for each day of the season, and it fills with the day. [P] (#549) `Calendar.DaysPerSeason` is the one number of this, and the game also lives with 1, 2 or 4.
- **Longer seasons make nothing slower that lives.** A young tree, a pot, a lesson, a visit and the growth of a person take the same real time as before. A fruit tree gives a harvest on each day of its season, and a berry bush every two days. What the player reads as a date follows the calendar: a peace, a feast, clothes and an achievement of a year. [A] (#549)
- **A home and a city make ready for the whole winter.** The game counts all logs from the days of a season: the room of a home, the wish of the city, the notice, the plan of the computer cities and the achievement. [P] (#549) A home wants 15 logs. A home with the logs of one day is not cold, and nobody runs for it. [A] (#549)
- **A long winter is no worse for a careless player than a short one.** Who has no fire is ill in the winter, and only the weak die of the cold. Nobody leaves the town in the snow, and the winter does not count toward the patience of a family. So there is time to build a home or to cut wood. [A] (#549)
- What a body eats, what a home burns and the pay of a day belong to the day, and do not grow with it. A walk, a piece of work and a fight keep their speed. So more work fits in a day, and life has more room. [A] (#548)
- People sleep at night. The evening is long: they go out, talk and sit at the fire until about the middle of the night, and the windows go dark one after another. So the player looks at an empty town only for a short time. In winter nothing grows, and homes burn wood. [A] (#548)
- Warm clothes only give: less cold outside and longer work in the winter evening. A first village needs none. In winter, who has them wears a cloak or a shawl of their people, so the player sees who has none. [A]
- The notice about missing clothes begins in the summer of the second year, as advice. In autumn it is a warning, but only for a city with a sheepfold or a weaver. [A]
- A shepherd leads a flock to free grass and water, and home in the evening. It eats no field. One sheepfold and one weaver dress about 60 people for two years. With no shepherd, the flock goes home alone, and no sheep dies. [A]

## From the hut to the rich city

- The start is small: two or three huts and a small farm, enough to survive. The village has few goods, and nothing that pays a large building. [P] The food lasts until the first harvest. [A] (#305)
- What the city makes at the start keeps its first people for ever, with very little extra. A hunger or a death in the first winter is no reason for much worry. [P] So the check of the start is a village where nobody gives an order. Nobody dies of hunger or thirst, and nobody goes away. The food lasts between one day and nine days, and no heap grows for ever. A city that grows can have problems, when the player sees the cause in time and has a way out. [A] (#530)
- A game begins with as little as possible, and the growth begins when the player begins: two or three homes, perhaps one family, and a small farm. No square and no deals. [P] (#528)
- Rome begins with two families of three in two huts of mud and straw, an open shelter and a field of 30 plots. It was the smallest start that lived for ever with no order and still grew well: one family alone stays at five people for the first hour. The shelter stays, because without a store nobody can bring wild food home, and that is the first lesson. Every land keeps the farm, because with only the wild food around people died of hunger on 17 of 20 lands. The 48 loaves last until the first harvest. Until then, the bar does not warn that the food is too little for a new family. [A] (#528) The goods of the start pay for the first small buildings, and all else comes from the hands: straw, small stones and logs. A neighbor of the same people begins with the same. Each people has its own first goods. [A] (#340)
- A small first building does the same work as the later one, with fewer people and less room. Nothing makes the player take it away. [A] (#340)
- The tools of the start are minimal, and none is good. From the first moment, people can easily make simple tools of wood. All work is possible with them, and who wants more output makes better tools. [P] Bare hands always work too, only slowly. A city and its neighbors begin with one stone axe and two wooden field tools. [A] (#338)
- The first buildings of almost all peoples are of mud, wood and straw. Then come brick and stone. [P] (#340)
- The materials have more than two steps. [P] Rome has five: straw and mud, timber and clay, brick, cut stone and iron, the rich city. A step of a material is a name and never a gate. [A] (#340, #346, #352, #356) The stages of the city are something else: the number of people opens them. [P] Inside an open stage, knowledge still opens single buildings. [A] (#505)
- The way is slow: the first brick house comes after about two hours, and the first tool of iron after about five to six, because a city of 50 people takes more than three. [A] (#352, #356)
- The first farm is a ploughed field with a chest or a small roof. Later farms are larger and have more land. [P] (#340) A farmhouse takes over the field of the chest and grows it to 80 plots, and nothing that grows there is lost. It stands at the nearest free place beside the field. When there is no such place, the card says it before the click. People work in the old farm until the farmhouse is ready, and only then it goes down. So a site that waits or stops costs no harvest. [A] (#346)
- A first temple can be of wood. A temple of stone takes time to earn. [P] (#346)
- The first buildings show no stone and nothing advanced. [P] (#345, #346) In the town, the house, the store, the farmhouse, the temple, the school, the mill, the weaver and the sheepfold are of timber, mud and straw. Homes have gold straw, and workshops have old gray straw. The store has a steep roof with open ends, so people find it from far. [A] (#346) The bakery, the market and the training ground still show stone or tiles. [A] The other models with plaster and tiles wait for the town of brick, and Egypt uses them. [A]
- A town burns its own bricks, and then its roofs turn red. [P] The town has the kiln, the brick house and the lined well. The city has the warehouse and the farm of the estate. Walls take bricks and logs, and little or no stone. "Fired bricks" opens the kiln and all that is of brick, except the lined well, which comes with the pulley. No store asks for bricks before the city has a kiln. [A] (#352)
- A brick house has eight beds, so two families fit in it. Two of the beds are mats. The villa of Egypt still has six. A warehouse holds 140 of each good, so a special store still keeps more of its own goods, and an estate has four jobs and up to 120 plots. [A] (#352)
- Better buildings hold more people, more goods or more work. The best ones wait for knowledge. [P] (#346, #352)
- A later building is always better or special, such as more jobs or more water in the same time, and the player sees the difference. [P] It never gives less of anything, and its card says the gain. The well has a large bucket: one pull fills two jars. 12 of them stand in a rack beside it, in place of 8. It has no second job, because water is seldom short and the job would only take a pair of hands. A temple gives +25 mood to 16 visitors, and a shrine +15 to 9. The temple of timber is between them, with +20 for 12. The same building gives the same in each people, except the home of brick. [A] (#504, #352) The lined well is 30% faster than the well of the older versions, because its pulley is part of it. So the pulley does not count again there. A dug well has no pulley. [A] (#352)

## The menu of buildings

- The types are tabs with signs at the left side, like the paper tabs of a book. The stages of the city are at the top: village, town and city. Together they work like a table. [P] (#326)
- Both are filters. The menu shows only the buildings of the open type and of the open stage. A building of another stage is not there, not even in gray. [P]
- The types are essentials, food, materials, workshops, ways, community and military. [P]
- The first type has what a city builds most. The menu opens there each time, and the stage stays as the player left it. Tab goes through the types and not through the stages. [P] A save keeps the stage. The key T changes it, and Shift with Tab or T goes back. [A] After a new stage opens, the menu stays at its page. [A] (#505)
- Nearly each kind of building has something in each stage, but not always the same building. One simple building can become several special ones. [P] A building with no better version stays in the later stages. [A]
- Each button has the sign of what the building gives in a corner. A building that is not possible yet looks locked, and the mouse over it says why. [P] The lock is only for this. A person who always works in one place has a pin. [P] (#523)
- Only one thing is gray: a building of this type and this stage that the city cannot build yet. A closed stage does not open with a click, and the mouse over it says what is missing. [P] It says "14 of 20 people", with a bar. [A] (#505) A missing material makes nothing gray, because the site waits for it. Only a material that a place must dig first, such as clay, has its picture with "!" on the button. The card says the other ones, such as the straw of the shrine. [A]
- The stages are for Rome. Other peoples can divide them in another way. [P] The village has what mud, straw and wood can make, and the simplest building of each work that the first year needs, such as the mill. In Egypt the village already has its store, well, farm and bakery. Its first temple is a large work of stone that people must learn, so it belongs to the city. [A]
- One job has one key in each stage, so the timber house has the key of the hut. The brick house stands beside it and has its own key. A key that a player changed moves with its building. When it cannot stay, the start menu says it one time. [A]
- A type with nothing in the open stage keeps its tab, but pale. So no tab ever moves. [A]
- A building that the city learned from another people stands in its own type, with the flag of its people. [A]
- The replace tool opens at the next better building for the same job, with a green sign on it, also when it is locked. [A]
- The bridge of wood stays beside the bridge of stone, because a small stream needs no arch. [A]

## Notices

- All notices stand in one list, with no groups and no signs with numbers. [P] (#543)
- Each notice belongs to one thing. A click selects it, and the camera goes there and follows it. All notices work in the same way. [P] (#543)
- The dangers come first, and then the newest. Six rows are in sight, and the others wait behind one line. [A] (#543)
- A notice about several people selects one of them: the one who suffers most, and the same person until the problem of that person is over. [A] (#543)
- A click opens no page and gives no building to the hand. The panel of the selected thing has a button for the next step. [A] (#543)
- The notices about wood and food say in their tip what helps best now, and the panel has one button that does it. The words and the button come from one answer (`WayOut`). [A] (#589)
- For wood, the ways in this order: build the first place, see its site, find a place with trees, fill the free places, and one more place. When the working woodcutters bring enough before the snow, for the homes and for the open sites, the notice says so and has no button. It counts only the trees that they can reach. With too few, it says so and asks for a new place beside a forest. When their logs lie there and nobody carries them away, it asks for people or room in a store. [A] (#589)
- When no log is free for a site of the woodcutters, its people cut one tree near it and bring the first load to the site. Before, each cold home and each older site took the logs, and a town could wait an hour for its first woodcutters. The people of other sites cut nothing, because the woodcutters work for them. The line of the site says if it needs people for this, or if no tree is near. [A] (#589)
- For food, wild plants come first only when the nearest ones move the number of the notice. For many people, a few bushes are the last answer. After a new place, the notice asks for no other one of its kind for a whole day, because a new camp or field gives nothing yet. It names the place that needs time. The top bar and the notice say the same time, such as "1.9 days". [A] (#589)
- For food, the ways in this order: ripe plants near a store, the hunt, what already waits for a mill or an oven, more people or one more place, and a deal at the square. In winter, no step sows a field, and none asks a neighbor, because nobody leaves for one then. With no true way there is no button. [A] (#589)
- The button raises the priority only when the rules do not already send people there first. When the wood is short or the city is hungry, that is so, and the button shows the place that lacks people. [A] (#589)
- The logs that the open sites still need are no winter wood in the notice. They change its words and its time, and never the work of the people. When only the sites take the logs, it is no danger. [A] (#589)
- Each messenger has a notice, from the arrival at the square, or at the store when the city has none, until the answer. [P] (#546) It names the city. [A]
- Only the first birth, the first wedding and the first death of old age of a city are notices. The lives and the page of the people have the others, and the player still reads all of a remembered person. [A] (#543)
- A problem that ended, a deal that both sides kept and a matter that solved itself are no notices. [A] (#543)
- The deaths of one cause in one day are one notice with their number. It finds the newest grave. [A] (#543)
- The families that leave in one day, and the carriers of one present, are one notice too. The end of a wood or of a quarry is news once for each place. [A] (#543)
- What is no warning goes behind the line first. [A] (#543)
- An ✕ removes a notice at once, a pin makes it stay, and not all notices last the same time. An event can remove one, such as a messenger who leaves. [P] (#544)
- There are three lengths: a minute for small and nice things, five minutes for what matters and is over and for all news of a favorite, and as long as it is true for a problem or a messenger. The time is time of play: a pause takes none, and a higher speed makes it not shorter. No bar and no number shows it. [A] (#544)
- Only a notice with a time has a pin. A pinned one stays until the player removes it, or its person or place does not exist any more. A person who died is there as a grave. [A] (#544)
- A pinned row keeps the words that it had. A row that the list keeps goes at once when its words are no longer true. [A] (#544)
- A removed problem comes back when it gets worse, or when it ended and happens again. A missing good comes back at most once in 10 minutes. The ✕ is no answer to a messenger. [A] (#544)
- A problem that ended returns after a minute at the earliest, so it does not blink. A danger returns at once. [A] (#544)
- The ✕ is always there, pale. The pin comes with the pointer and stays when it is set. A removed row stays pale under the pointer, so no other row comes below the click. [A] (#544)
- The pins and the marks are in the save. In a network game, each player has their own. [A] (#544)

## Goods and tools

- There are many goods, and several ways to the same goal, such as berries, hunting, herds and fields for food. The top bar joins the goods in groups. [P] (#325, #330, #343, #350)
- Tools have kinds, and materials: wood, stone, then iron. Better tools work faster. Somebody makes each tool, and the player can see where it comes from. [P] An axe and a pick begin with a head of stone. Tools wear out slowly, and the city makes the next one alone. [A] (#338)
- A worker with no tool makes a simple one by hand, from a log or a stone. The logs of two winters stay for the homes. At the tool bench, somebody makes tools faster, and only there people make field tools of stone. The bench keeps one spare tool for each work that people do. A better tool goes to the work alone, and the old one goes back to the store. [A] (#338)
- A long canal gets a spade, because bare hands are slow. Nobody trades tools: a people without stone buys the stone. The tool of a person whom the player leads never breaks. [A] (#338)
- Small stones are for tools, and people can gather them by hand. Large blocks for a temple need another quarry. [P] (#330, #344)
- The land gives berries and wild apples, wild food of the spring (leaves, roots and eggs), straw and small stones. The player sees them, and one click sends somebody. Bushes give fruit each year, grass grows again in a day, and stones do not come back. [A] (#330)
- The gatherers' camp has two people who bring what the city lacks most. The huts of Rome need straw, so it helps from the first day. Without a camp, the people of a site gather what it waits for, and the keeper of a home gathers food for it. [A] (#330, #522)
- Rome has two quarries. The stone pit of the village is small, costs 4 logs, has two people and gives small stones. The large quarry of the town costs 10 logs and 6 stones, has four people and gives only blocks. Both dig in the same zones. A block takes three units of the zone and about one minute of work. [A] (#344)
- A block weighs 30 kg. A person carries one, and a hand cart four. A weak person first looks for a lighter load, also far away. When only blocks are left, the person brings one slowly, so no site stops for ever. [A] (#344)
- The knowledge of wedges opens the large quarry and also makes all digging faster, as before. The texts say both. The stone temple costs 8 logs, 24 blocks and 12 bricks. Its site says that the blocks come from the large quarry and the bricks from the brick kiln, and the way to each in the menu. A neighbor opens both before its stone temple. [A] (#344, #352)
- In an old game of Rome, each quarry becomes a stone pit at the same door, and its third worker looks for other work. So it gives a third less, and a second pit costs 4 logs. A temple that stands stays. The stones of a temple that people build become blocks: those on the site, on the way, and in the stores as far as it needs them. A city that had all stones for it needs no large quarry. In the same way, the bricks lie already at each site of a temple, a brick house or a town well that an old game began. [A] (#344, #352)
- The large quarry keeps 24 blocks until the city has its first building of blocks. A neighbor also keeps them for each next one, because it saves before it builds. After that only a site asks for blocks. Without one, the people of the quarry do other work, and its panel says that no building needs blocks. A number of the player for the store still counts. [A] (#344)
- Nobody asks a neighbor for blocks, and no neighbor asks for them, before it can build with them. [A] (#344)
- Egypt keeps its quarry of small stones. A city that learns the stone temple of Rome also learns the large quarry. It has no clay for a kiln, so it buys the bricks of that temple from a neighbor. [A] (#344, #352)
- People melt metal, and make tools and weapons of it in a forge. [P] Ore lies far from the start. [A] Two people dig it in a mine on a dark hill, a mound turns logs into charcoal, a smelter makes one bar from two ore and two charcoal, and a smith makes one tool from a bar and a log. The homes get their logs before the mound. A tool of iron works 40% faster than one of stone and lasts more than twice as long. The smithy takes the place of the tool bench. Only a city builds the four, and nobody needs iron to live. A land with no ore, such as one from an old save, has no word about iron. Weapons come later. [A] (#356)
- People hunt, and better weapons hunt better. They keep pigs and cattle, and can tame the animals that allow it. [P] Hunters always leave a pair. [A] (#343, #350)
- Deer, wild pigs and rabbits live in herds on open grass, far from the houses. The rules know each animal, so the player sees the same ones that the hunters see. An animal that is hit falls and lies there as if it slept, with no blood. No wild animal attacks a person. [A] (#343)
- A hunter goes near, throws the spear, fetches it, and carries the animal home. About 5 of 10 throws hit with a point of wood, and 7 of 10 with a point of stone. Practice adds up to 2. With no spear, people catch only rabbits, with stones: 3 of 10 hit. [A] (#343)
- One meat feeds as much as two loaves. A wild pig gives 12, a deer 10, and a rabbit 2. Each village starts with deer and rabbits near it. The wild pigs live at least 100 m away from the first houses, and not everywhere. [A] (#343)
- Hunters leave the young too, and so does a person whom the player leads. Deer and wild pigs have young in spring, and rabbits in spring, summer and autumn. When the land has too few herds of a kind, a new one comes from the edge of the map in spring. [A] (#343)
- The hunters' camp is a choice. With the camp in the hand, green ground is near deer or wild pigs, and yellow ground has only rabbits. A line says how many animals live near. [A] (#343)
- A well stands only over ground water, and some dry places have it too. [P] Each start has a place near. [A] (#331)
- Ground water is near beside a river and in low ground, and some hidden spots have it, also in a desert. Over deep water, a well needs more work, and its water comes slower. A well never runs out. [A]
- With a well in the hand, the wet ground is blue: strong where the water is near, and pale where it is deep. [A]
- Bread needs flour, water and fire. [P] (#342)
- The first bread of Rome comes from an oven of clay, with one flour for eight loaves. Before #522 it was six, and other people brought the flour and the water. The oven burns about two logs in a day of work. With no fire there is no work, and the oven says "No wood for the fire". The light and the smoke are real. [A] (#342)
- The homes get their wood first. From autumn on, nobody brings logs to an oven or a kiln while a home lacks wood for the winter. In the winter, a cold home also gets the logs that lie beside an oven. [A] (#342)
- While the homes lack wood for the winter, all places for woodcutters get their people before the first digger of stone or clay and before the first potter. A site that waits for the stone or the clay, and a player who chooses more of this work, still get their digger. Nobody takes a job at an oven or a kiln that gets no log now. [A] (#342)
- A store takes only 16 sacks of flour, like the 40 of clay. The mill stops then, and the grain stays food for porridge. Flour with no free oven feeds nobody. [A] (#522)
- The bakery stays, as the later kitchen of stone. It burns wood too, and its thick walls make a log last twice as long. A people that has no clay yet keeps its old way to bread. [A] (#342)
- Clay lies only in some places. It gives pots, bricks and roof tiles. [P] (#342, #352)
- Clay is red ground on flat land near a river. Each land has a small place of it a short walk from the start. It is soft, so people dig it faster than stone. [A] (#342)
- A potter makes pots from clay and fire. One pot in a store keeps three more units of fresh food, up to four times as much as without pots. A home with a pot is a little more comfortable. [A] (#342) A pot at home breaks after about four days, and the family wants a new one. So the potter always has work. A pot in a store never breaks. [A] (#357)
- Only the material opens clay, pots and the oven, and no knowledge. Until the city has clay, these buildings are pale in the menu, and say where to look. Clay can also come by a deal. [A] (#342)
- Food never rots. A store takes only a little fresh food, and more with pots. [A] (#330, #342)
- Different foods and a warm meal make people a little happier. A home gets 4 points of mood for each kind of food after the first one, up to three kinds, for two days. No food is a duty. [A] (#330, #349)

## The forest

- A cut tree falls away from the person, and never on a house when another side is free. The trunk comes apart, and its logs roll to a pile beside it. [A]
- The stump stays for four days. Then a young tree grows there, when another tree is not farther than 40 m. It is a tree again after six warm days more, because nothing grows in winter. So a wood comes back from its edges, and never takes the open land of a city. A new house takes the young trees out of its yard. [A]
- Nothing grows again under a building, a road or a field, or where the crown would go through a roof. [A]
- The plan of a camp shows which ground is good. The game warns when the trees near a camp become few. There is no hard border around a camp, because people walk. [P] (#337)
- Green ground has a forest that grows back as fast as one camp cuts it. Yellow ground has enough trees, but many are a long walk away. The trees that this camp would cut shine, and one line says for how many days the wood lasts. The message comes when wood for about four days is left. [A]
- **When a building needs resources of the land to work, the game shows where they are,** in a gradient on the ground as for the quarry. For the gatherers, the player sees which things they will collect. [P] (#594)
- With a gatherers' camp in the hand, green ground has enough of what the people lack most, and yellow ground has only other things or little. The plants and stones that the camp would take shine. One row says how much of each is in reach, and what is not ripe is pale and names its season. A farm colors good and poor soil, a sheepfold the places with free grass and water. A selected camp makes its things shine weakly. [A] (#594)
- Without an axe, a person hits the tree with a stone. [A]

## Materials in the ground

- Some zones of the land are rich in a material, and a building that digs, such as a quarry, makes sense only there. The place is not fixed: the player chooses it inside of the zones. [P]
- The materials last very long, but they run out. Then cities want the same places, and conflicts begin. [P]
- A setting of a new game says how much there is: plenty, scarce or without an end. [P] Plenty is the first choice, and scarce is an eighth of it. [A]
- Each land has a small, poor zone of stone a short walk from the start, and larger, richer ones farther away. A famous place of the real Earth is a zone too. [A]
- A zone is rich in its heart and poor at its border. The richness changes only the speed, from about 80% to 145% of the usual one. The player reads the number before the building stands. [A]
- The zones that the city knows shine softly while such a building is in the hand, green where they are rich. [A]
- The ground shows its state: the large rocks go away one by one, and pale cuts and holes grow from the heart to the border. [A]
- A calm message comes when a fifth of a zone is left, and another one at its end. Both name the next zone where a quarry fits, and a click goes there. When we know no such zone, they say to look for one, and never tell a hidden one. The panel says what is left and for about how many years. [A]
- Nobody is stuck: a neighbor with stone sells it, and a quarry that people take down gives a part of its price back. [A]
- A neighbor chooses its place with the same rules. It speaks before it feels a wrong: it asks to dig where we dig, or for a part of the stone when we came to its zone later and little is left. With fog, it knows only the quarries that somebody saw. A messenger who finds our quarry gone goes home in peace. Its character decides the words, how much trust it needs to ask, and how soon it asks again. [A]

## Economy and logistics

- People, animals, carts and ships move goods from place to place. Nothing teleports. [P]
- Each store has one hand cart, and the player pays nothing for it. The city takes it for a large and far job, and carries the rest by hand. [A]
- A cart carries one good, about four loads of a strong person. It is slow on grass and faster on a road. It cannot go up a steep hill or through trees. It crosses a canal only on a road over it. The wooden bridge is too narrow for it, so there the people carry by hand. [A]
- A cart that nobody pulls stays there with its goods, and somebody else brings them in. [A]
- A stable has one donkey, and two oxen with a heavy cart. The city takes the best carrier for each load, and the player gives no order. [A] (#61)
- The donkey carries three loads and goes where people go. The ox cart carries twelve, needs flat ground, and is best on a road. A cart for a road brings stone from 300 m away in less than half of the time of the hands. [A]
- Somebody leads the animals and walks beside them. In the stable they eat straw, one bundle for each animal in a day. The people of a store bring it. Without straw they eat grass, and in winter they get hungry and slow. They never die of it, and today they do not grow old. [A]
- The animals come with the stable, as the sheep come with their fold. Trade and birth can come later (#350). [A]
- When something stands before the stable, the animals stay outside with their cart, and they still work. The panel says it. [A]
- Rome has all three. Egypt has the donkey and no cart, and the Maya will always carry by hand. A computer city builds a stable when it has 60 people. [A]
- A remote camp needs supplies, such as food for a quarry. [P]
- Farms and animals need water. Rain changes by region. [P]
- Each land has its rain for each season. The first land of a new player has enough. Athens and Carthage are dry in summer, and Alexandria has nearly no rain. [A]
- About one year in six is dry in a land with rain. It never comes in the first two years, and never two times in a row. The game warns in spring. [A]
- Wet ground comes from water places: the river, and the canals that people dig from it. The effect gets weaker with the distance. [P: a table of places, A: the numbers]
- A canal costs only work. It is one cell wide, and its water never climbs. People can wade through it, and a road over it is a small bridge, so it never cuts a city in two. [A]
- The first village of a dry land has a canal already, and a mayor digs one for each dry field. [A]
- Nobody drinks from a canal, there is no flood, and there are no pumps yet. [A]
- Hunger and cold can cost the player a city. [P]
- **A store has a goal for each good, and no other work.** Its own people fetch goods from the places that make them, first what the store lacks most, until the goals are met. When all goals are met, there is nothing to do there. To carry is no job of its own: each worker does it who moves goods for the own place. [P] (#522, #529)
- **Who works at a place brings what it needs, and then does the work there:** the miller the grain, the baker the flour, the woodcutter the axe. Finished goods wait where people made them, and who needs them comes for them. [P] (#522) First comes the tool, then what stops the next piece of work, and then the good that is gone soonest. A full load is worth a longer way, and who has room for one goes before the shelf is empty. A seller brings the food for the tables. [A]
- **A person with no place of work is a free person, and does not carry for others.** Free people keep their home, visit friends, learn and rest. A site or a store calls them. Before #522 they were helpers who carried for everybody, and the player could not see for which place. [P] Who has a load in the hands still brings it to a place, and somebody free makes the first pick of a new city. [A] (#522)
- **At a place that cannot work, who came alone waits for an eighth of a day and then goes to other work. Who was sent stays.** [P] A place cannot work when a good is missing, when its shelf is full, or when its field grows. For another eighth, nobody else comes alone. And nobody new comes before there is something to do: the city has the goods or somebody makes them, and a quarter of the shelf is free. The panel then says what is missing, and not that nobody works there. [A] (#522)
- The people of a store bring what lies outside as long as there is room, also over the goal. The most empty shelf goes first, and food comes before the rest when the city has little of it. Only a hungry or a cold home comes before the own store. The people of a store do nothing for other places. They bring the straw of a stable, and they bring a lost cart home. [A] (#522, #529)
- What waits for a store calls its people, and not the size of the city: a full place, goods that lie on the ground for most of a day, a full load for a shelf with room, or a home in need. Goods that nobody can reach call nobody. More goods and longer ways call more people, up to six. Only when goods wait for too long, one person leaves another job for the first store. Who works there goes on until no full load waits. Then a person stays for a quarter of a day and then takes other work. [A] (#522, #529)
- To keep a home is work, so a keeper is never sad about too little to do. Everybody else with no work for a day is a little sad, but this and plain food alone make nobody leave. [A] (#522)
- One adult in four takes no usual job. In a small village the sites and the stores take their people from this part. From 30 people on, one adult in eight stays for the sites alone. A small store has four places and a large one six, because nobody else brings goods there now. [A] (#329, #522, #529)
- When all goals of a store are met, its panel says that everything is in its place. When a goal is not met and nothing waits outside, it says that there is nothing to bring now. Both are no problem, also when a shelf is full. A full shelf is a problem only when more of the good waits outside. [A] (#529)
- The woodcutters pile the logs of each tree in a stack beside the camp, for up to 30 logs. The people of the stores take them from there. A full stack stops the axes. [A] (#329, #522)
- When a place is full for half a day although a store has room, a calm notice advises a nearer store or more people in a store. When no store has room, it names the best store for these goods. [A] (#329, #347)
- Everything has a limit: homes, stores, the places that make goods, and what a person carries. Each store has a goal for each good, and the player can change it. Before, the player could also fix a most (#323). [A] The city proposes numbers that work, so a player who never opens them has a good city. The winter wood of the homes always goes first. [A]
- Below its least, people bring a good to a store also from another store. Above its most, a place takes none, and a store gives the rest to another one. A least never holds goods back: homes, sites and workshops can always take from a store. Only another store cannot, and with coins the sale to families stops at the least too. A trade that the player accepted always finds room, also over the most. [A]
- The city works for the sum of the least numbers of its stores. The stores with the numbers of the city share what the player did not ask for elsewhere. A store with more homes near it gets a larger part. Goods go first to the store that is farthest from its goal, when it is not much farther away. When the player fixed all stores, only these numbers count. [A]
- In the open list, a good has a line with its goal as the knob and with what is there as the color. A right click on a closed bar gives the goal back to the city, or keeps the one of now. "Same everywhere" gives the goals that the player chose here to all buildings of this kind. "!" means that nobody can get the good, and a pin that the player chose it. [A]
- Some stores are for special goods, and have more room for them. [P] (#347)
- A special store has a goal for each of its goods, and its people only bring them. [P] (#347, #522)
- The builders' yard comes with the village, the granary and the armory with the town. The yard and the granary stand with the first buildings in the menu, and the armory with the buildings of the soldiers. The yard has room for 150 of each building material, also of clay. The city still works only for its goal, so nobody digs more clay. The granary has room for 200 of each dry food. It takes as much flour, pots and fresh food as a general store, because more of these helps nobody. The armory has room for 40 of each tool and weapon. Each costs less than the general store of its time. The yard and the granary have four jobs, as the shelter has, and the armory has two: the store has six. So one granary keeps more food with fewer people. The general stores stay as they were, and a town that builds only those lives well. [A] (#347)
- The armory opens with the town, also when nobody trains yet, because it keeps tools too. Its card says that it helps a town with soldiers. [A] (#347)
- A yard gives wood and stone also to a far place to live. It works for the homes of the store of food beside it. [A] (#347, #348)
- An armory takes the arms that a place to train has on top of its own rack, and the city makes eight more of each for it. The player can ask for up to 40. A soldier takes arms there as at the place to train. [A] (#347)
- In autumn, a calm notice speaks when the stores are half full and have too little room for the winter wood and the next buildings. It names the best store that the player can build now. [A] (#347)
- Only Rome has these stores. Each other people keeps its general ones until somebody makes models for it. [A] (#347)
- **Each good of a place has one goal, and the player can change it.** The panel shows the goals of all buildings in the same way: a box with a bar for each good, in which a full bar means that the goal is there. One button, "Edit", opens all of them at once, and "Done" closes them. Nothing is made only one time. [P] It replaces the list of orders ("New order") and the two marks of a store (#335, #323). A goal for one good leaves all other goods to the city, and "Automatic" gives a good back. In a place with several recipes, the good that is farthest from its goal goes first, when its materials are there. A goal of zero stops this good. [A]
- The goal of a store calls a good, and is no limit: below it, people also bring it from other stores, and what lies outside still comes in as long as there is room. So a player who asks for a little more never empties a store. Only a goal of zero keeps a good out. The goal of a workshop is a limit: the work stops there. Only a place to train makes more, for an armory below its goal. A material that the player wants somewhere calls somebody also to a workplace with nothing else to do. [A] (#335, #522)
- A city can have a second place to live, such as beside a far quarry, and goods travel between both. [P] It is no thing of its own in the game: nothing to begin, to name or to choose. It is only what the player sees when homes, a store and work stand far away. It comes from rules that hold everywhere and look at the real walk: people work, eat and sleep near their home, the player can give a family any home, and goods move between stores by their least and their most. [P] (#348)
- Each home has one nearest store by the real walk, and each store cares for the homes that are nearest to it. It wants food for four days for their people, one basket more, and its part of the wood and the other materials. With too little for this, it calls the goods from a store that has more than it needs. It counts what people carry to it already, and all kinds of food fill one gap together. When the food is short, each store gets a fair part. So bread goes to a far quarry, and stone comes back. With one store, nothing moves from store to store. A store with no home near it calls nothing alone, and keeps what it holds. Nobody walks a long way between stores for less than one load, except for the player or for a store with food for less than a day. A number of the player goes before all this. [A] (#348)
- Another store takes from a store only down to the goal that the player set there. [A] (#348)
- The home changes the work by degrees, with no border. Up to 120 m between both, as the bird flies, there is no difference. After that, each metre makes the place less attractive for this person. Who walks more than 240 m on foot to the work gives it back when somebody free lives at half of that way or less. 240 m on foot is an eighth of a day. As long as nobody free lives there, people walk, because somebody must. Whom the player sent stays. [A] (#348)
- To give a home, the player selects a person and clicks the home with the right button. The whole family moves in, and it does not look for a better home any more. The home shows the pin in the panel of the person, and a right click takes it back. Whoever has a job that the player chose keeps it, and the pointer says so when it is far. A home with too few beds says so at once. People of several families only walk there. An empty home says in one line how to give it. When a better house takes the place of a chosen home, the family sleeps near it until the house is ready, and then lives there. The choice stays. [A] (#348)
- At a wedding, the couple goes to the home that the player gave to one of them, when it has the beds. When both have one, the home of the older person counts. Else a new couple stays within 240 m of the home that it knows, when beds are free there. A family that moves alone for more comfort stays within 240 m of its work, or at most as far as before. A family that comes from outside takes only a home with food near it. [A] (#348)
- A haul from store to store begins when both ways end before the night. One that needs more than a day begins in the morning, and in winter only for an empty store. The person eats and drinks before the way back, except on an order of the player. Only a few people of a store go at the same time. [A] (#348)
- Two notices speak about a far place. One tells of homes that are far from each store, or that have no way to any. The other tells of a store with food for less than a day and a half, together with the food that people carry to it now. It says what helps: a way, somebody who works there, more people, or a farm when no other store has food to give. When people only wait for the morning or for the end of the winter, it says that. New families and births ask for the food near the home, and not for the food of all. [A] (#348)
- The computer players must work well with the new economy. [P] They live with the same goods, stages and money. [A] (#351, #358)
- A computer city leads its money with the orders of a player. A greedy one takes a tax and fills its yard. A proud one pays a fifth more. Each one first asks the forecast that the player sees, and gives up what it likes when the chest would run dry. A weak leader looks at its money seldom. A store sells to families when five homes have no other shop near. [A] (#351, #358)
- The bar at the top has three zones, so the player knows at once where each thing is. The materials stand at the left, at the edge. [P] What the city has stands at the left (goods, chest), the time in the middle, and the people, the pages and the neighbors at the right. Each zone grows away from its edge. With little room the time moves first, and in the end the right zone takes a second row. [A] (#628)
- The sign of the money is one coin with a head from the side. The person chose this drawing. [P] It is painted in gold and bronze, as a thing that is owned, and it stands in all places. [A] (#631)
- The top bar has the food in days, wood, stone, all other materials, the tools and, once a city has them, the arms. The mouse opens the goods of a group, with what came and went in the last day. A click there keeps a good in the bar, three at most, and the save remembers them. [A] (#325)
- A good that is short takes the place of the picture of its group, with a warning. Food that is ready to eat is short when it is gone in half a day and the city has a place that makes it, a building material when all sites need more than the city can give, and wood when the homes have too little for the winter. [A] (#325)
- A number in the top bar counts everything that the city has, also what people carry. A site says whether the city lacks its goods, or whether they only need to be carried. [A]
- Work follows what the city needs. New hands go first to what is short, and food comes before all. When nobody is free, people leave the least useful job. Whom the player sent always stays. [A]
- A city keeps the wood of one winter and 40 logs to build with, on top of what its sites need. Then the camps stop, and their people go to other work. A full store stops them too, but from summer on only when the homes and the sites have their logs. A stone pit stops at 40 stones and one more for each home, and a large quarry as #344 says. A clay pit stops at twice the clay of the largest building in the open stages, and a kiln at twice the bricks. These are automatic numbers. [A]
- Each kind of work has an importance for the city: low, normal or high. **It steers only the people who come alone.** Whom the player sent stays. [P] (#523)
- The word on the screen is always "Priority", and "Prioridad" in Spanish. A verb of a command has at most nine letters, and "Importancia" has eleven. [A] (#589)
- High fills its free places first. It also calls people from other work, but each other work that the city needs keeps its first person. Low fills last. Its people leave first when other work needs them, and nobody goes away without that reason. Hunger, thirst and cold come before each choice. When a site waits for the good of a low work, one person still goes there. [A] (#523)
- The importance changes no stock. The player chooses in a store how much the city keeps. So nobody comes to an important camp while the city has enough wood. [A] (#529, #523)
- The game advises another camp only when wood is low and no camp with trees has free jobs, and it never complains about a place whose work nobody needs. [A]

## The stages of the city

- The stages say how far the imperium has grown, and they keep their names: village, town and city. [P] (#576)
- A hamlet becomes a town and then a city, as the ages open in Age of Empires. The village has mud, wood and straw, the town has brick, and the city has good stone and large works. [P] (#505)
- Only the number of the people opens a stage. Knowledge never does. [P] Inside an open stage, knowledge and materials open single buildings as before. [A] A home, food, wood and a good mood bring each person, so the number proves all of them. [A]
- The town needs 20 people. [P] The city needs 50. [A] `bun run measure-rules --growing=60` measured it on 60 lands: a good player has 20 people after 59 minutes in the mean, mostly at the first spring, because no family comes in winter. A careless one has them after 45. 18 people come after 43 and 39 minutes. A good player has 50 people after about 145 minutes. No city with a player stayed closed. The numbers are in `CityStage`.
- A stage never closes again, also when people die. [A]
- Nobody meets a thing of a closed stage. A piece of knowledge that opens only such buildings is on no page, and no school, work or wish brings it. [P] It has no hidden progress. No lesson, wish or notice asks for such a building. The help of an achievement can name one, because an achievement is for the whole game. [A]
- An ally can teach such a piece before its time, and it has no effect until its stage opens. [P] The offer says from which stage it is useful, also when the neighbor begins the deal. The lesson sleeps and is never lost. On the day of its stage the city knows it. A city of the computer does not ask for a lesson that would only sleep, and nobody offers it one. [A]
- A piece that only makes the work better belongs to no stage. [A]
- In the hours before the feast, one person brings two logs to open ground near the middle of the city, where all can see them. They are free wood of the city: from a store, or from where the cutters pile it up. No home, workshop or site gives a log for it. With no free wood, there is a feast with no fire. In the evening, people put down their tools a little earlier, and the first guest lights the fire. The others stand around it and cheer, and the inner ring walks slowly around the fire. They stay until the first dark. The notice of the step says when it is, and a click goes to the place, also when somebody builds there and the feast moves. Nobody can build on the feast before the fire is out. Who is ill, cold, tired or too far away goes on with the work. In winter they wait for the first evening of spring. The step enters the story of the city. The camera does not move. [A]
- The cities of the computer have the same rule and the same numbers. [A]
- A city from an old save has each stage that its people or its best building earned, with no feast. [A]

## Knowledge

- Knowledge has no ages of its own: the stages of the city are for the buildings (#505). Technology drives the progress. [P]
- Knowledge comes from schools and research that use goods, from practice (sea work improves ships), from trade, and from captured libraries. [P]
- A civilization can learn a building of another one. An Asian city can build a Roman domus after a trade. [P]
- Each civilization has knowledge that others lack. [P]
- The player can see the whole way of the knowledge [P] (#327) of the open stages. What belongs to a later stage is not there yet. [P] (#505)
- Each people has its own book: what it can find alone, and at which number. All else comes only from a deal with others. [A]
- A learned building looks, costs and works as at home. It comes beside the own one and does not replace it. [A]
- Egypt has the shaduf, the walled garden, great stone temples and papyrus sheets. It learns writing, herbs and stone cutting for less than Rome. It has no heavy plough, fired bricks, arch, crane, turning millstones or water wheel. [A]
- Peoples can share a piece, such as bricks. A people that finds it alone builds its own house with it. A people that learns it builds the house of its inventors. When several pieces open one building, one is enough. [A]
- The gains of two peoples add up, such as the writing of Rome and the papyrus of Egypt for a school. This is the reward of a trade between different peoples. [A]
- Carriers never teach what gives nothing to a people, such as a market to people with no market. [A]
- A better building replaces the old one. Buildings do not level up. [P]
- **Replace tool:** select one or many buildings, then choose the new type. Workers demolish and build again on the same site. A building that does not fit is skipped, and the game says why. [P] Homes change one after the other. A family stays in its home until the city has all goods for the new one and a bed for each of them. Straw and small stones that the builders can gather there are no reason to wait, and goods with no way to the home do not count. Without free beds, one home at a time can change in spring and summer. No such change begins when the game expects that its house is not ready before the autumn. With few builders, a house can still be a little late. From the moment the family leaves, the goods of its house are promised to it. It keeps the place of its order before each newer site, and the older site always gets its goods first. Before the old home goes, its new house must have a place too, and the ground of a coming house stays free. A family brings its logs and its food along. The panel says what the home waits for, and the player can keep it or take it down. So a whole street can change with one order. [A] (#352)
- The key K opens the page of the knowledge. It shows the four families, and for one piece what it gives, and which number brings it or who brought it. The city knows from the first minute what it can learn. [A]
- A click on a building that waits for knowledge opens this page at its piece. A click on a message about knowledge does the same. [A]
- The hut, the field with a chest, the heap of the start, the dug well, the mill, the oven, the bakery, the clay pit, the potter and the school need no knowledge. Carpentry opens the timber house, the store, the farmhouse and the temple of timber. The kiln, the brick house, the lined well, the warehouse, the estate farm, the temple of stone and the market need other knowledge. [A] From the timber house on, knowledge opens each better building. People learn the first pieces from their work, with no school. Who cuts wood learns carpentry. [A] (#346)
- About 24 pieces in four families: earth, stone, hands and people. A piece opens a building or improves work, and the texts always show both numbers. There is no hidden bonus. [A]
- Something new comes about every 13 minutes to a player who builds a school in the first hour. The longest quiet time is about 39 minutes, and 53 with no school. With a winter of one day it was 29 and 47. All 21 pieces still come in the first five hours. [A] (#549)
- **Each piece comes from one number that the player understands,** such as "Trees cut: 128 of 160". It must be very clear what makes a piece advance. What people do brings it, the school can practice it, and only a few pieces need a school. [P] (#599) The number is the one of the page of the statistics. The page of the knowledge, the card of a closed building, the panel of the school and the page of the statistics say the same number. [A] (#599)
- There is no percent, no idea by chance and no hidden lesson from a load. [A] (#599)
- **The school practices one work, and the player chooses which one.** Each lesson counts as some of it: 8 trees, 15 sacks of the harvest, 30 jars or 1 building. [P] (#599) A piece takes about the same number of lessons, whatever its work is. With no choice, the school takes what brings the next piece with the fewest lessons. [A] (#599)
- Work and lessons are never mixed. The bar of a piece has a part for each one, and the statistics count only what truly happened. [P] (#599)
- Writing and the books of accounts count the lessons themselves, whatever the pupils practice. So "give lessons" stands in the list of the school, but nobody chooses it. [A] (#599)
- **What is done again counts again.** A field that people harvest each year and a house that they take down and build again count each time, also in the statistics. It is one simple rule. To build only for the number costs half of the goods and all of the work each time. With the smallest buildings it is cheap, and the first houses bring the same number in about 22 minutes anyway. [A] (#599)
- **The page says why a number stands still:** nobody does the work, the stores have enough, there is no more room, or the woodcutters have no trees near. The card of a closed building gives the same reason. [A] (#599)
- A number that is full waits when another piece must come first, and the page names that piece. All that comes in one moment, such as at a new stage, is one notice. [A] (#599)
- In a game from before #599, a bar that began keeps its share, without the work that the statistics counted already. The page says "from before" beside it. A wish for the school from that time goes away, and the school chooses. [A] (#599)
- A lesson uses one loaf and one log, and the teacher brings them. The school keeps the goods of eight lessons. Before #522 a lesson took three loaves and half of the time, and other people brought them. Children sit in it, and adults with nothing else to do. More pupils make it faster and not cheaper. A city gives bread to the school while it has food for three days. A hungry or cold city gives nothing, and takes back what lies there. So a school hardly slows the growth of the city. [A]
- **Nothing is forgotten.** Knowledge is permanent. It belongs to the whole imperium, and not to single people or a single town. [P] (#598) So it also stays when nobody lives there for a time. The school is there to practice what the player chooses, and not to keep what is known. [A] (#598)
- A deal gives a piece whole to the neighbor, and the giver does not lose it. [P] (#598) The window of the deal says so before the offer. [A] (#598)
- A city from an old save knows everything that it already built. A building that stands works and stays, also when the city does not know how to build another one. [A]
- Each piece keeps the name of the person who found it, how, and in which year. After a lesson of a deal, this is the teacher of the neighbor. [A] (#598)

## Money

The person wants to explore this part. [P] The coins came with #408, #353, #354 and #355. Since #357, each city has them.

- People are paid for work and pay for goods. A family shares its money. They can work at any hour. [P]
- All buildings belong to the city, and nobody owns a business. Its one chest pays the people who gather, carry and build, and the coins of each sale go back to it. Carriers do not pay for what they carry, for now. [P]
- The player chooses the prices and the pay. [P] **The player sets the exact price of each good,** with a slider or by writing the number. There is a general price as a base, and each store can have its own. [P] (#533) The page of the chest has the general prices of the goods that the city has, and the panel of a place that sells has those of this place. A price goes from 0 to five times the usual one, and with 0 the good is free. The pin marks an own price, and one click gives the general one back. One click also gives a general price its usual number back. While the knob moves, a line says how many families can pay the good for a day, and for a general price also how the chest and the mood stand in four days, against the usual price. A price that a quarter of the families can pay no more has a "!". [A] (#533)
- A family looks at the price and the way together, among the three nearest stores. A cheaper store farther away wins only when it saves more than the walk costs, and a family that can pay only the cheap one goes there. When all stores have the same prices, nothing changes. At the shelf, a family takes only what its purse can pay at the price of that moment. Who cannot pay one unit gets the food of one day or the wood of the winter for nothing, and never a comfort. [A] (#533)
- A building that replaces a store keeps its own prices and its sale. [A] (#533)
- The price of better homes moves with the price of the first comfort, a pot. The computer cities keep the usual prices. [A] (#533)
- The tax has four steps: before a click, each one says how the city stands with it after four days. [A] (#354)
- **People normally get paid for each thing that they do, and not for the day.** Slow people and people who work far away earn less, and that is a part of the game. [P] (#525)
- Each work has two numbers: one to bring the materials, and one for the product. In a store and at a market, people get paid to bring. A number begins at 0 where it would be strange. [P] A baker brings the flour, and the number for the bread has that work in it. So the number to bring counts at first only in a store and at a site. [A] (#525)
- Some work gets paid for the day: soldiers and teachers, and never for each enemy who falls. [P] Sellers too, because nobody can count that work. [A] A message has a fixed pay. [P] It is 25 coins for each walk to a neighbor and back, and 5 to bring a load into the square, and the player can change it to the day. [A] (#538) Each work begins with the way that fits it, and the player can change it to the other way. [P] A sheepfold begins with the day, because its wool comes only once a year. [A] (#525)
- Pay for the day counts the real time, with the walk in it. A longer duty earns more. [A] (#525)
- The city has one number for each kind of work, and a place can have its own one. [P] A change from one way to the other keeps the worth: a usual worker earns the same. [A] (#525)
- The numbers are whole coins for one load or one batch, such as 7 coins for 2 logs. They came from a measurement of 20 cities: a usual worker earns about 40 coins in a day, with each work. A site pays for each hour of work in its plan, and not for each stone, because a stone of a bridge needs thirty times more work than a stone of a road. [A] (#525)
- Each person gets the own part, also after leaving in the middle. A farmer gets a quarter of the pay for a sack when the field gets its seed. [A] (#525)
- No way in a circle gives coins. A store pays one time for a load from outside, and one time more when the load goes to another store. The food of a home pays nothing, and to shop for the own home does not either. To fetch an axe pays at most one time in a day. [A] (#525)
- People look for work by the importance first, and then by the pay with the walk in it. Sites have an order of their own. [A] (#525)
- The panel of each place with work shows what it pays, and what it paid yesterday. A click there opens its numbers, and the page of the chest has the numbers of the city. A pin marks a number that the player chose for one place, and one click gives the number of the city back. [P] A site shows the coins that it still costs, and not those of yesterday. The pay of soldiers is on the page only, from the first training ground on. [A] (#525)
- Who earned less than 24 coins yesterday "earns little". The game says so in the panels of the person and of the place, and on the page of the chest, always with a cause and a way out: an empty chest, a low number, a far forest, a long way or little work that got done. [A] (#525)
- The tax is optional and starts at none. [P] Its steps are none, 2%, 5% and 10% of the savings each evening. Comforts take its place: with them, a city that nobody taxes pays all of its work. [A] (#354, #357)
- High prices and low pay cost joy and new families. [P] This works through the mood. The mood compares the numbers of the player with the usual ones, and not two people. [A] For prices, each family compares what it took, so a family that buys in a cheap store is glad. [A] (#533) The mood from money has a ceiling and a floor, so money alone makes nobody very happy, and high prices and the tax alone make nobody leave. Dear goods, a low pay and a high tax also keep a part of the new families away. [A] (#354)
- **The pay matters: who earns little gets angry, and can go to other work or leave the city.** It stays soft, with warnings and always a way out. [P] (#660)
  - The worse the pay, the worse the mood: a fifth less takes 3 points, half takes 8, and a tenth of the pay 14. What counts is what the family really earned against the usual pay for the same work. So a low number and an empty chest are one thing, and who earns little because of little work is not angry. [A] (#660)
  - People get angry slowly and forgive soon. The last four days count together, but a good today and yesterday are enough. So one day with an empty chest hurts little. [A] (#660)
  - Cheap goods and no tax pay back at most about half of a low pay. Only a pay that is a little lower can stay hidden behind them. A good pay also pays back a part of a long way or of a poor home. [A] (#660)
  - Who came alone to a place that pays clearly less than other work goes to free work with a better pay after two days, and does not come back for four days while the pay stays low. Whom the player sent stays. Nobody leaves the food or the firewood for it while the city lacks them, and a work with the usual pay keeps its first person. [A] (#660)
  - A family leaves because of the pay only when it earned less than a quarter of the usual pay on two days of work, and when neither that nor its savings pay what it takes from the stores. So a city with free goods stays possible, and prices can come back without a flight. It has all the time of an unhappy family, with a notice, and it stays as soon as its work pays half. New families hear of it: when one person in four thinks of leaving because of the pay, nobody new comes. [A] (#660)
  - The slider of a pay says what the number does to its people before the player lets go. [A] (#660)
- **A chest with more than the pay of four days pays more,** up to twice the usual pay, in small steps. The numbers of each work show it, and the texts say why. A city that stopped to grow has less work, but its families still eat. Without this rule, all coins were in the chest after 40 days, and no family bought a comfort. In 24 cities over 60 days, the chest now stays between four and six days of pay, and families always buy comforts. [A] (#357)
- A full chest can pay a feast, once a year. Each family gets coins to cook, and in the evening the people go to the market and remember it for some days. After it, the chest can still pay the work of two days. [A] (#354)
- The city warns when the chest cannot pay all of the work for a day or more of the next four days, and names the two largest reasons. [A] (#354)
- Who works at a site brings its goods and builds, and both are paid. A building costs goods and coins, and each summary shows both. [P] The game says "about" before the click, and the true cost at the end. The coins of a site are its loads and its work, times the two numbers of a site. [A] (#525) Before coins exist, it shows time: the whole work of one person, and how many can build, such as "4 h of work, up to 4 builders". So two places are easy to compare, and nobody asks if a number is for one or for two. [P] (#503) One site can go first: people go there before the other sites, and also from them. An empty chest never stops a site: all earn less, daily work comes first, and each site keeps one builder. [A] (#408, #353)
- A market is a store that sells, and there can also be stores for wood or for building goods. [P] Each store has one switch, "Sells to families", and needs one seller. The market always sells food, and only the market gives joy. Workshops do not sell, but the tavern will. The least of each good is for sites, tools and the winter, and only the rest is for sale. [A] (#353)
- Nobody is hungry only because of an empty purse. A family without coins gets the plainest food and firewood first, from the same places as all others. [P] The plainest food is the one with the least joy: porridge, then greens, then bread, and last berries and meat. A family buys what it can pay completely. When its purse cannot pay a meal for each person, it keeps its coins. Two families in one home share its shelf, so it gets plain food while one of them cannot pay. The city gives the meals of one day and the wood of this winter, no comforts, and also what the player keeps with a least. A family with coins always pays, also for that. [A] (#534) Berries and greens cost 8. When a carrier brings goods to a home, the family pays at the door. Soldiers and envoys have one number together. [A] (#353)
- What lies in a home is private. [P]
- A home with no store that sells near gets the same plain food and winter wood from the city for nothing, but no comforts. [A] (#353, #534)
- The city has 400 coins for each family. When a new family leaves fewer, the city makes the difference. It never makes coins for a building. [A]
- A city must not work only because its buildings stand. The player manages it, calmly and step by step. [P]
- The city begins with a common store. Pay begins when the first market has a seller and the city has food for a day, and the sale one day later, with a small feast. The tables can still be empty then: the homes take all bread before the sale, and the seller has a day to fill them. The weights come from the work in the mill, so a town that follows the goals can build its market with no school. In 20 lands, the first pay came between minute 81 and 113. The first pay and the first purchase are each one piece of news, and a click there opens the page of the chest. [A] (#357)
- People choose between the store and the forest by distance, need and wealth. A family with no money can hunt, gather or cut its own wood. [P] Below that, the city gives plain food and winter wood. Nobody starves or freezes because of coins. [A]
- A price counts as time: with an empty purse, a coin is worth the time that earns it, as the family earned on its last days, and with savings much less. Work for the own home is not paid. When a family brings logs that it does not need to a camp or a store, the city pays that way. [A] (#355)
- **A family with savings buys comforts,** in the order of its people. For Rome that is a pot, warm clothes and meat. It keeps the coins for two days of plain food, and buys one thing after the other. Only a market or a store that sells to families has comforts. A home with no such store near gets none, and its panel says so. Before coins, the same goods go to the homes in turns, for nothing. [A] (#357)
- A pot costs 16 coins, warm clothes 40 for each person, and a leg of meat 12. These numbers are of a measurement: the comforts are between a quarter and a half of all sales, and the chest does not need a tax. [A] (#357)
- With coins, a better home also costs savings: 80 coins for a brick house. A family that can buy a pot near home does that first. A new family begins in the simplest free home, and a wedding never takes a paid home away. [A] (#357)
- Nobody is unhappy because of a simple life. A comfort only gives joy, and the joy of new clothes fades after a year. [A] (#357)
- When three families or more would buy a comfort that no store near them has, this is a wish of the people, with its number and its way out. One such wish comes at a time. [A] (#357)
- A person can have a dream, such as a warm cloak. A bar shows the savings for it, and the story of the life says when the person bought it. A family has one dream at a time, and a person has it once in a life. [A] (#357)
- When a family splits, a part of its money goes with the person who leaves. [P] This happens at the wedding. [A]
- Later there are places to eat outside of the home. [P] (#363)

## Territory and diplomacy

- Buildings create borders around them. [P]
- A player can build on foreign land. This starts an incident, not an automatic war. [P]
- A relation has several parts: trust, fear, trade, and grievances for each zone. [P]
- Deals can include peace, tribute, trade routes, land, goods, knowledge and people. [P] The person then decided that no goods repeat, neither each day nor each season: tribute and trade routes wait for the markets, which bring regular trade back. [P] (#536)
- Any civilization can attack any other. A complaint, a messenger or an ultimatum comes first in most cases, but not always. [P]
- A rival acts to reach its own goals. It attacks only when that helps the goals, or when a provocation is too large. Difficulty never means "attacks more". [P]
- The first building on free land holds the land around it: 32 m for most buildings, 40 m for a farm, 52 m for a store or a temple. A later building is a guest there. A road disturbs nobody. A building that replaces another one keeps its claim. [A]
- A guest building makes a grievance that grows, and trees that a guest cuts count too. After the building is gone, the grievance fades in some days. [A]
- Each reason of the relation has its own value. A memory loses half of its value in about 11 days. A fact, such as "your city is larger", lasts as long as it is true. [A]
- The neighbor learns an answer only when its messenger is home again. [A]
- **A messenger comes in the morning and goes home before dark.** A messenger who waits has a notice only while the messenger is in the city, and at night they go. Nobody stays half way, and our own people follow the same rule. [P] (#546) They sleep first, and leave at most half of a night before the sunrise. They arrive in the light, and start for home when the light is just long enough for the way, also with goods. So the player has at least four minutes at normal speed, and two for an offer that follows a no. Only a long detour can make it shorter. The notice says that they leave before dark, and in the last minute that they leave soon. With no answer, nobody is angry: they only come less often. After a complaint or a warning, silence is a no, as before. [A] (#546)
- **Who lives too far for one light** leaves as late in the night before as the way allows, and at dusk only when that still brings them home in the light. When nothing does, they sleep first, the time for the answer stays, and the last part of the way home is dark. A messenger who finds the way closed, or much too long, turns round at once, and we read it. When the way home closes behind them, we read that too, and they drink and eat as guests until it is open. [A] (#546)
- The steps are complaint, warning, closed doors. A neighbor that fears the city, or earns from our goods, keeps to complaints. Fear does not make trust. [A]
- Closed doors are the usual threat: no deals, no gifts and no help. No new family comes to a city when half of its neighbors or more keep their doors closed, because travellers hear of it. We chose this and not a neighbor that takes our buildings down: the game stays calm. [A]
- The player can open closed doors at any time, and waits for no messenger: first take the buildings off their land, then send presents. Presents pay for the cut trees at the price of the neighbor, and the last one opens the doors. When the land is free, the neighbor also offers peace on its own. A deal about peace opens the doors too. [A]
- **There is one system for all: the deal.** No separate messages, presents or trades. A window has two sides with simple verbs, each thing has a picture, and all goods, peace, land and knowledge fit in it. [P] (#537)
- A deal has one turn: they say yes or no. When they want something else, they send an offer of their own, and nothing calls it an answer to ours. The no and that offer arrive at almost the same time, as two things. When the light is too short for it, the offer comes on the next morning. [A] (#546) We can only accept or refuse an offer of theirs. [P] (#537)
- A no has its reason in some words, such as "they want more for their stone". Then their own offer comes at once, one for each offer of ours. After our no to it, they are silent about it for a season. No offer that they refused gets a new answer in the same season, and the window says so. The computer cities do the same with each other. [A] (#537)
- An offer that asks for nothing is a present. Goods for nothing need no answer: they come together in the square, the people of the square carry them, each load makes friends when it arrives, and nobody owes the rest. A lesson or a family for nothing is asked first, because they can have no use or no home for it. [A] (#537)
- An agreed deal stays in sight until all is done, with both sides. [P] Each good shows how much of it is there, such as "2 of 6", and what happens with it now. The number counts the goods themselves: a weak person carries two of three sacks, and somebody brings the rest. A pause, the night and the winter take the place of "they come for it". [A] (#537)
- A peace lasts a season, a year or three years. [P] A season costs a quarter of the old wrongs, and they only sleep: they come back at its end, and the doors stay open. A year costs all of them, and settles them when the price is paid. Three years cost one and a half times as much and a little more. At the end of a peace a notice says it, and that the doors stay open. A longer peace can take the place of a shorter one, and then it pays for what slept too. [A] (#537)
- **All deals of our city begin at a square:** a post with a banner on trodden earth. It is very cheap, and it is not there at the start, so building it shows the player that deals exist. The city can have several, each one is a normal place of work with several places and its own pay, and any neighbor can come to any of them. [P] (#538) It stands in the group "Community". Three people can work there. Nobody has to choose them, because they come only when there is an order or something to fetch. [A] (#538)
- **A deal is an order,** like an axe at the tool bench. A worker takes it, walks to the city, hears the answer and walks home, and only then the player reads it. Up to ten orders stand in one list, also several for one neighbor. The button of each neighbor is "+ Deal", and the panel shows how each one sees us. [P] The list belongs to the city, and each square shows it. One messenger walks to one neighbor at a time, and nobody leaves in winter or so late that the night comes on the way home. Then the order says when somebody leaves. A refused order goes away after a season. The orders of a computer city end after two days, because its needs pass. When a messenger gets lost, the order waits for the next one. The answered ones do not count for the ten. [A] (#538)
- **What we promised lies together in the square.** Only this neighbor may take it, nobody of ours uses it, and it is in no count of the city, unless the deal ends. [P] The workers bring the goods first, and then the messenger leaves. When goods are missing, the order waits and says what is missing. Only the next order of each free messenger collects goods, so ten orders never hold ten heaps. A small flag of the neighbor stands beside them. When our own people are hungry, the food of an order with no answer is free for them. [A] (#538)
- **The cross of an order** takes it back before the answer, and the goods are free. After a yes, it only closes the line. The deal itself ends on the page of the neighbor, which says the price of a broken word first. [A] (#538)
- In an exchange, each city fetches what it gets. The giver brings only a present and help. When a city has no square any more, its goods lie there as a pile, its orders wait for the next square, and agreed deals go on at the store. [A] (#538)
- **Before the first square** nobody comes only to talk, to greet or to trade. A wrong, an attack or a real need still brings a messenger to the middle of the city, and the player can always end a war. To get goods, the city needs a square, and the button says it. [A] (#538)
- Before the send, one line says what they will probably answer. In the fog it knows only what our people saw last, and it says when: "In summer they had more than enough grain". When nobody saw their stores, it says that we do not know. [A] (#537)
- Goods go one time. [P] (#536) The people of a square fetch them load by load. The news of what a city sees last one year. Peace binds both cities, whoever gives it, so it costs the same on both sides, and it opens the doors. Land is about one building on foreign land: its owner takes it away, or it can stay for ever. A lesson and a family walk there. A computer city begins no new deal while two go on with that neighbor. A deal in which only a peace or news still last does not count. The list of ten orders is the only limit of the player. (#538) [A] (#537)
- A broken deal is a grievance, and the other side owes nothing any more. All cities hear of it and trust the breaker less. A broken peace closes the doors. Nobody is guilty when the carriers of the other city did not come, or when it has no home for the family. Who did all and only waits for the other side can let the deal go with no blame. [A]
- A peace settles the old wrongs, but only a paid price keeps them settled. When somebody breaks the deal before that, or when nobody comes for the price, each wrong comes back as it was. A new wrong during the peace stays. [A]
- A deal about peace sends the soldiers of a neighbor home and ends the war. The soldiers of both cities stop their attacks at once, also with no war. A smaller deal does not. [A]
- A neighbor promises only what it can miss for all payments together, and its mayor builds only with what is over. So a small promise does not stop the city. Nobody promises one place, one lesson or one peace two times. [A]
- With fog, an attack on a neighbor breaks the peace when somebody of that city saw it, or hears of it at home. [A]
- Each part of a deal has its own last day. When one part cannot happen and it is nobody's fault, the player hears it, and the deal brings no trust. [A]
- A deal begins when the messenger is home, and only if both cities still have what they said. Else nobody broke a word. [A]
- Each free person of a square walks for a deal, one load at a time, and each load gives the deal one day more. Food and firewood go first, because hungry and cold people cannot wait. A load teaches nothing: only a lesson of a deal gives a piece, and it gives it whole. (#599) When we promise goods, the messenger says before our yes what a broken word costs. The last day waits while the goods still come. When nobody comes today, the deal says why. The carriers of a payment or of help also come only for some days, so nothing stays open for ever. [A]
- A site that is not ready pays for nothing, because the next one costs nothing. [A]
- The ultimatum of a neighbor is not a deal: its messenger threatens, and then its soldiers gather. The player ends that with a deal about peace, or gives at once what they came for. [A] (#186)
- With fog, the window of a deal tells no secret: it does not say what lies in their stores now. Who comes home from there tells what was in them. [A]
- With fog, a neighbor that proposes a deal asks only for goods that somebody of it saw. When our messenger comes, it says what we have. It offers a lesson or a family only when it shares its view with us, because nobody sees from far what our people know and who has a free home. [A]
- In a deal, news of what a city sees goes one way, once a day. The shared view of friends is more: each one sees all at once, and the neighbor offers it. Friends who share their view have no news to deal with. [A]
- A neighbor proposes a lesson, a family or a peace at most once in four days, in place of a visit. So the deals bring few messengers. [A] A frightened city pays for its peace one time, with a few loads of what it has most of. [A] (#536)
- The computer cities also make deals with each other, and the player hears nothing of them. The computer cities build a square early and follow the same rules. One difference: their own offer after a no leaves at once with anybody who is free, and its goods come together meanwhile, so it still arrives with the no. A city that never saw our square sends somebody to look for it every two days. The news name the city. [A]
- Nobody pays for nothing. When the building goes away before the messenger is home, the messenger brings the payment back. With fog, a messenger on the way home knows only what its own city knows. When that city still believes in the building, it keeps the payment. [A]
- A city with no people left has no opinion: its closed doors stop nobody. [A]
- The first excuse helps, the second one is only words, and the third one is an insult. Goods that a deal brought make the neighbor patient, but each visit takes some patience away. [A]
- An honest act (the land is free again, or a payment) repairs more than words, and old insults lose half of their weight. A broken promise costs the most. [A]
- A payment follows the size of the wrong and the value of the place. The messenger takes the first load, and carriers come for the rest. [A]
- Each neighbor has a character from the seed: patient or hot, greedy or proud, open or careful. It changes the delays, the prices, the trust and the words. The player learns it one trait after another. [A]
- A neighbor that needs something offers a deal for it: food when it is hungry, firewood from two days before the winter on, and stone or clay for its next building when it has no place to dig. It pays with goods that it can miss, and best with what we lack. Hungry people hear such an offer too, from a neighbor with full stores. [A] (#536)
- Each neighbor makes at most one such offer in a day, and it does not count for the limit below, because the need is a true cause. A city in need first offers to pay. It asks for help when it has nothing to pay with, or when it offered something a short time ago. After a no, the next offer waits some days. [A] (#536)
- A neighbor comes on its own only rarely, so the player feels a wish to begin the contact. [P] The first greeting comes between minute 12 and 20, from a far city a little later, or on a morning after the first square when it is later, and asks for nothing. A visit asks for no goods either. Then all neighbors together come at most one time in 40 minutes of play without a cause: with true news, an offer, a request or a present in autumn. Any messenger starts this time again. A wrong, a hunger, a frost, stone that both dig or an attack brings a messenger at once. People who never answer get fewer visits, and no blame. The computer cities have the same rule with each other. [A] (#308)
- Who goes to a neighbor first, with a present or an offer, has met it. This is a good start, and nobody comes only to say hello. When the city lacks a good and our people saw some to spare at a neighbor, the row of the lack has one button, such as "Ask Ostia for wood". It opens a new deal with the good in it. A missing workplace comes first. [A] (#308)
- Trust grows from visits, kept deals, help and presents. A present counts by its value, and the next one counts less. No single act is enough for a warm friend. [A]
- A friend helps when our food is short. A warm friend also has more patience, gives better prices and brings a present each autumn. [A]
- An open neighbor that needs something comes first with an offer. Without an answer, the offers come less and less often. Hungry people who can pay get an offer of food before a present. [A]
- Sometimes a neighbor has a bad harvest, or a storm takes its wood. It asks for help, and remembers for years who helped and who refused. A city with empty stores has a good excuse. The player's own city has no such bad luck yet. [A]
- Nobody takes or works in another city. A guest may drink at a well. [A]
- The neighbor has a mayor who gives the orders of a player. The town stops growing at about 70 people, because it wants to live well and not to win. Its better homes have more beds, so it can have nearly 90 in the end. [A] (#351)
- A computer city begins in mud and straw, and climbs as a player does. When it knows a better home and can pay it, it builds that one, and it changes its old homes one at a time in spring and summer. A town with all its beds full lets one family sleep outside until its house is ready. When the street is too narrow for the house of a hut, that house gets another place, and the family stays in its hut until it is ready. Other homes only change in their own place. A town with nothing else to do also changes its old wells, fields and ovens, while another one does the work. An easy neighbor climbs later. [A] (#351)
- A computer city knows its high grass. It builds beside it, and no building, field, road or canal that it orders takes the last of it. Without grass, it begins no hut before it has the straw. It does not ask a neighbor for straw yet. [A] (#588)
- The mayor plans: it gives points to each wish, looks some days ahead, and saves its goods for the wish on top. Its homes stand in rows near the wells, and roads grow where people walk. [A]
- A computer city lives by the rules of the player: the same goods at the start, no knowledge as a gift, and it loses no knowledge either. It builds a school, practices for what its next building needs, and then for what its character likes. So the two cities learn different things, and each can teach the other one in a deal. A house of timber needs a few stones too. So a neighbor with no stone in reach makes timber houses only of the stones that it brought or found, and its other homes stay huts until somebody sells it stone. [A, from the wish of the person for fair rivals]
- The player chooses the skill of each neighbor: easy, normal, hard or very hard. The skill says only how well it plans: how often it thinks, how far it looks ahead, how much it forgets and how much it builds at once. No skill gets goods for free, knows a secret or attacks more. Normal is the first choice. [A, from the wish of the person for a good intelligence]
- The character also changes what a neighbor builds first. A proud one wants its temple early, an open one its market, a greedy one its stores and its quarry, and a careful one its fields. A clear character also shows in the yard, in the tax and in the pay. A weak one does not change them, and then the words say "a little". It is a surprise, and the player can choose the clearest trait behind the arrow on the card of the neighbor. [A]
- On thin soil, the mayor plants more fields: he counts the people that the soil feeds. He stops at two times the usual farms, because more fields take too many hands. [A] (#287)
- A neighbor never starts where the land around it cannot feed a small town. A land with no such place has no neighbor. [A] (#287)
- A mark on the ground under the pointer, and a band in the panel, show whose a thing is. No flag is as large as a house. A few banners hang where a real city had them, also in our own city. [P] The mark has the color of that city, and red is only for an enemy. A label at the pointer has its flag and its name. Only the store, the temple, the market, the training ground and the square have a banner: a cloth of at most 1.2 m, under the roof or on the post. From far, one plate with the flag and the name stands over each city that we know. [A] (#360)
- The screen counts only our city. A click on a thing of another city shows a panel with no orders. [A]
- The player chooses the number of the neighbors and their civilizations. [P] Each neighbor has its own skill and its own character. [A] (#496) The computer leads up to five cities, as far as the land has room. [A] One neighbor stays the usual choice, because it is the calm start that we know best. [A]
- Each neighbor starts on flat grass near fresh water, at least 160 m from every other city. Places with good soil, stone near them and few trees come first. A land with less room says how many cities fit, and takes no more. [A]
- More neighbors do not mean more noise. The cities share the time of the player, so about two to four messengers come in four days, whatever the number of the neighbors. The one that waited the longest comes first. [A]
- The neighbors also visit each other. They sell, help, complain and close their doors with the same rules, and the page of the relation shows it. [A]
- They also ask each other for stone, or for the right to dig. An angry neighbor refuses. [A]
- Each neighbor has a flag with its own color, form and figure, on its few banners, on the map and on the panels. Its people wear that color. So a player who sees colors badly still knows whom it is. [A] The first neighbor is blue, as before. [A]
- The borders are visible while the player holds a building, looks at the relation, or selects a foreign thing. They are faint from far. A building on foreign land is yellow, and the text beside the pointer says that they will complain. [A]
- A messenger speaks in the panel of the selection, and each answer shows its likely result before the click. The time goes on. [A]
- The key N opens the page of the relation: each part with its value, its meaning and its reasons, the traits that the player learned, and the open payments. [A]

## What a city sees

- A game starts with a known map or with a map to explore, and with fog of war or with absolute vision. [P]
- The computer players must not know where things are when the fog hides them. [P]
- Unknown land is empty paper under a soft mist, as a map that nobody drew yet. Remembered land is pale and has no people and no animals. The edge is soft. A stranger goes away softly, and nobody can select the stranger from that moment. [A]
- The trees, the paths and the zones of materials also stay as they were at the last look. [A]
- Before we meet the neighbor, the screen does not tell their name. "See their city" goes to the houses that we know, and the page says when we last saw them. Nobody tells us that a city is empty before we see it. [A]
- A place is unknown, remembered or seen. A city remembers the land and the buildings as they were. It sees people, animals and goods only while somebody looks. [A]
- A known map shows the land, but not the buildings of others. [A]
- The people and the ready buildings of a city are its eyes. A person sees 64 m, in a forest 24 m, and on a hill up to 128 m. A building sees 48 m, or more on a hill. At night it is half. [A]
- A messenger or a trader tells what they saw when they are home again. A messenger of another city tells us where that city lives. [A]
- Nobody can build on unknown land, work on a hidden thing or send a present to a city that we never met. Everybody can walk into the unknown. [A]
- The game can refuse a building on remembered land, because something new stands there. [A]
- With fog, a soldier loses a stranger whom nobody of the city sees for 20 seconds, also when the soldier sleeps. [A]
- With fog, a computer player learns of others as a player does: from its own people, and from messengers and traders when they are home again. It complains about a building only when somebody saw it. [A]
- With fog, the neighbor must find us before its first messenger can come, so the first greeting can come later. Up to four people search, and each one goes from place to place. [A]
- Who searches turns back while there is enough food for the way home, and drinks on the way. [A]
- Before the mayor builds on land that nobody saw for half a day, somebody goes to look. Until then, no work begins at another place that nobody saw. When nobody can go, as in winter, the mayor trusts the old picture. [A]
- When the doors close before the messenger is home with the payment for a shared view, the payment counts as a present. [A]
- The neighbor can be wrong. A building that is gone stays a wrong until somebody looks, and it is afraid of the homes that it saw, also of empty ones. The page of the relation says who told them. [A]
- The neighbor offers a deal by what its last traveller saw in the stores. When a payment waits, a carrier goes to look again, and an empty store then costs no trust. [A]
- A friend offers to share the view for goods and for one year, and a warm friend asks half the price. Then each city sees what the other one sees. It ends after the year, when a city ends it, or with closed doors. Without fog nobody offers it. A present alone does not open the view. [A]

## Civilizations

- Civilizations are data, not separate code. They differ in units, buildings, knowledge, look, music and interface frame. [P]
- Each one has personality: it does not have access to all technologies, and it has not the same buildings and weapons. But all share the same architecture, so that a new one is easy to add. [P]
- What a people does not build does not exist for it: not in the menu, the lessons or the achievements. A branch of achievements is complete without the missing ones. [A]
- Order: Rome first, as a perfect experience from the hut to the rich city. Then the others, with the larger set of buildings and goods: a wide set from the Mediterranean, the rest of Africa, Asia with India, and the Americas. [P]
- Candidates: Egypt, Greece, Carthage, Kush, Aksum, Persia, China, Maurya India, the Celts, the Maya. [A] Mali, the Aztecs and the Mongols. [P]
- Each civilization shows its best time. In a free game, peoples who never met can be neighbors. A campaign follows history. [A, approved by the person]
- What joins them is the way of life: people, animals, water and wind move everything, and hands do the work and the fight. [A, approved by the person]
- Clothes, hair and hats show the people from far: white linen and black wigs in Egypt, folds and patterned borders in Greece, long robes and caps in Carthage. A neighbor of any people still wears the color of its flag. [A]
- **No guns and no cannons.** Early gunpowder can be the mark of a civilization that knew it, such as fire arrows or a bomb from a catapult. It is about as strong as a bow, a crossbow or a catapult. China has fireworks. [P]
- A later time is not an advantage by itself. Knowledge such as the stirrup costs work, and others can learn it. [A, approved by the person]
- No medieval Europe with knights and castles for now. It would take away the ancient mood. [A, approved by the person]
- One handbook for each candidate holds the facts and the sources. `docs/civilizations/README.md` compares all thirteen and proposes the order. [A] Mali, the Aztecs and the Mongols come last, and the Mongols after the others, because their homes move. [A, approved by the person]
- China stays the Han for the whole game. Gunpowder and fireworks are late pieces of its knowledge, and their text names the Tang and the Song. [A]

## Maps

- Three kinds: procedural, prepared, and made from a real part of the Earth. [P]
- The player chooses the size of a new land. The large one is at least twice as wide as the first lands were. [P] It is the first choice, and the page offers only sizes with 30 pictures in a second on the laptop of the person. [A] (#307)
- A large land has two rivers with a ford each few hundred metres, parts with deep woods and parts with open country, and rich stone 500 to 900 m from the start. So a second place to live makes sense later. The neighbors live half as far away again as on a small land. With twice the way, a carrier needed more than a day of 10 minutes, and the trade died in a trial. [A] (#307)
- The woods go on outside the area of play. [P] The haze hides their end. [A] (#361)
- Barcelona is one of the real maps, with its mountains, because the person comes from there. The neighbors live on the coast too, and perhaps some in the interior. [P] (#499)
- The first neighbor of Barcelona begins near Baetulo, on the coast. The others have places at the Llobregat and behind Collserola. The Llobregat ends beside Montjuïc, where an arm of it flowed in the time of Rome, and the sea has no harbor of today. [A] (#499)
- A real map can have several rivers. Each one says how many fords it has, so that the way between two cities stays short. [A] (#499)
- Real maps use ETOPO 2022 for height and RESOLVE Ecoregions 2017 for biomes. Show the credit for both in the game and in the README. [P]
- Campaigns by region on large maps: North America, South America, Europe, the Mediterranean with North Africa, Africa, and regions of Asia. Place the important cities of the time. [P]
- The page of a new game shows the land as a beautiful map drawn by hand in the ancient world, in place of a picture from above. The game draws each land by itself, also a region of the Earth that a player selects later. [P]
- A real land keeps the name of its region, such as Latium. A line of about 5 to 7 words below the name says where it is and why it is famous. [P] A random land has no line, because it has no story. [A] (#498)
- Each people draws the map in its own style, and the person likes all three. [P] Rome paints a deep sea with a red meander, and Egypt a pale sea with a running wave. A third style in brown ink waits for the map of the explored land (#278). [A]
- The map stays true: all of it comes from the data of the land. A small bright way over the river shows each ford, and stones show where the land is rich in stone. A ship and a rose of the winds stand only in empty sea. [A] A hill that stands alone with a quarry on it rises behind the stones, as Montjuïc and Vesuvius do. [A] (#499)
- The mark of a city is a small temple with a flag in the color of the city, on the true place. When it would cover something, it stands beside, and a fine line shows the true place. [A]
- A corner of the map has a small map with a view from much farther away, with a mark on the chosen land. For Rome it shows the Mediterranean from end to end, because everybody knows that form. A map in another part of the world gets a region that people know as easily. This comes in place of another name for the map. [P] (#501)
- The small map lies over the border, in the corner where it hides the least, and a mark of a city never goes below it. It has the paint of the people and no words. Its mark is larger than the true area, but its middle is the true place. Its famous straits are wider than the true ones, or the ink would close them. A land from a number is not on the Earth, so it has none. [A] (#501)
- The picture of a save stays the picture of the player's own city, because the map of a land is the same for each save. [A]
- One compressed map of the whole world is a wish. Try it after the regions work. [P]

## The start of a game

- A page sets up the game before it starts: the map, the number of players and the civilizations. [P]
- The choices about what the player sees belong there too. **A known map with fog of war is the choice at the start.** [P]
- The page shows only what works today. A new choice comes with its part of the game. The two choices of the view are behind "More". [A]
- With fog or with a map to explore, only the cities that we met have a flag in the bar and a page. Before we meet anybody, there is one gray flag with no name, so nothing tells how many there are. [A]
- A small person on a flag says that a messenger of this city waits. The key N opens the page of that city first. [A]
- Each city has its own card on this page: one is the player, and each neighbor has another one. So nobody is confused about whom a setting is for. [P] The card of the player has the name of the imperium. [A] (#576) A place without a neighbor has no settings, only a button that adds one. [P] The card of a neighbor shows its civilization, its flag and its location. [P] (#496)
- The card of a neighbor has its skill and its location in sight and its character behind an arrow, and a button that takes it away. The others then move up and keep their choices. The flag belongs to the number, so "Neighbor 2" always has the same one. What counts for the whole world stays behind "More". [A] (#496) (#497)
- A neighbor with no room on the land keeps its card, but the card says so and shows no settings. On a land with more room, it is back with its choices. [A] (#496)
- The location of a neighbor is unknown, known, or a place that the player chooses, on the card of each neighbor. It is unknown at the start, also with "See all". [P] (#497) Unknown means that chance chose the place and nothing on the page tells it. After the start, a player who sees all can go there with the camera. [P]
- Each land has up to five numbered places for a city. The numbers stand on the map as soon as it shows a neighbor, and never with only unknown ones. The flag of a neighbor stands on its number. A click on a number moves the neighbor that the player set last or whose location the player read last, and its number is gold. [A] The map shows which place it is. [P] (#497)
- The choice of the location never changes what the people know. With fog, they must still find a neighbor that the page showed. [P] (#497)
- Two neighbors never have one place. When a neighbor gets the number of another one, the two swap places. A neighbor with a known location makes room, and chance gives it another place. It stays there also when a better place becomes free. [A] (#497)
- Nothing on the map tells the place of an unknown neighbor. The mark of the player does not even make room for the places while all neighbors are unknown. [P] (#497)
- Chance takes a place up to 460 m from the player, because a neighbor farther away often never finds the player. When fewer than two such places are free, the nearest far one is possible too, so a secret is never certain while two places are free. [A] (#497) Alexandria has only two near places, and 27 of 60 new large lands too. 3 of 60 have only one. A neighbor on the next place lives well there, and the two can take long to talk. The player can still choose a far place, and the tip of its number says how long the walk is. [A] (#497)
- On a real place, chance is new in each game. The number of a new land also decides the places of its neighbors. [A] (#497)
- The page remembers unknown and known, but no number, because each land has other places. [A] (#497)
- With a map to explore, the page shows only the land around the first huts. The marks and the numbers of the neighbors then stand on empty paper. [A]
- The page remembers only a choice that is not the usual option. So a player who never chose follows a better usual option. [A]
- One click starts a good game, and the page remembers the choices of the last one. It does not remember the number of a new land, so each new game is another land. [A]
- Nobody begins a game by mistake. A double click on a land only chooses it. [P] Enter on a land or in the field of the name goes to "Start", and Enter in the field of the map code starts nothing. [A] (#494)
- A map that the game makes says so by its name, and a player changes it with no number. [P] The name is "Random map", the button is "Another map", and its number is the "Map code" behind "More", for a player who shares a map or reports a fault. [A] (#495)
- A curtain leads from the menu into a city. It enters from left to right, shows progress and a tip, and leaves in the same direction. [P] (#328)
- The same curtain comes for each change of the city: a saved game, the start menu, another language, the speed test and a game with friends. When the program starts, it is already closed. [A]
- The time of the city begins when the curtain opens. A shared city does not wait, because the other players would wait too. [A]
- When the program starts, the logo of Triunity Studios first appears on the closed curtain with its melody, and the city loads meanwhile. Then the logo fades away, and the map, the name and the tip come. The bar stays there from the first moment. [P]
- The symbol of the studio stands at the lower right corner of the start menu. Under the mouse, its name appears softly, and a click opens triunitystudios.com. The credits show the whole logo. [P]
- A click, Esc, Space or Enter ends the logo early. When the city is ready before the logo ends, the curtain opens with no map. The theme of the start menu waits for the end of the melody. [A]
- The curtain never waits for the player to read. [A] It waits for the logo of the studio, one time in each start. [A]
- The last city lives behind the start menu, and "Continue" enters it with no break. [P] Behind the menu, nobody gets hungry, no goods change and no time passes. People still walk and work there in the picture. Only the game moves this camera. After "Continue", it flies to the place that the player left, and the player can take it at once. [A] (#334, #302)
- "Surprise me" can choose a civilization. It appears when there are two or more. [A]
- Friends who play together begin a new game on the same page. [A]

## Look

- The menus look like a museum: one calm ivory sheet, one fine line, much free space, a large picture and choices without boxes. The person chose this from three directions. [P]
- The titles use Cormorant Garamond and the texts Alegreya Sans. Both come with the game. [A]
- Polished low poly with a soft, drawn cartoon look. Strong light, sunsets and night lamps. Detailed textures are not a goal. [P]
- Agents make the models with code. The person reviews the result and asks for changes. [P]
- People, and animals of one kind, share a skeleton and its animations. A free (CC0) animation library is the start. [P]
- Farms follow the shape of the land. [P]
- No floor goes over the edge of its building, and no ground is a flat plate without texture. A thing that is not necessary there goes away. [P] So an open yard is trodden earth that is one with the land, or lies on a base of stones on a slope. A yard inside the walls of a house keeps its own floor, with a texture. [A] (#479)
- Interiors are visible, with the people and the work inside. [P]
- The camera goes from the eyes of a citizen to the full map. Detail drops smoothly with distance, and nothing jumps in or out. [P]
- Nothing flickers. Two faces never lie in the same plane. [P]
- Everything makes physical sense. Nothing floats, sinks or goes through another thing. [P]
- Agents check the game in motion, with many pictures in a row, and not only in single pictures. [P]
- Costs and products are signs with numbers. Each building in the menu has a sign for its purpose. [P] Reasons and consequences stay words. [A] (#318)
- A missing good shows what the city has of it, such as "2 of 8", with a warning sign. A site shows what lies there, and on its own line what the city lacks. A workshop shows what it needs, makes and keeps, each with its limit. [A] (#318)
- The commands of a selected person or building look like a part of their panel. [P] (#333)
- Things in a room have a use. They never only fill the room. [P] (#315)
- Each light comes from a lamp or a fire that the player can see. Fires light their room. [P] (#359)
- Trees grow from a program with a seed, so no wood is a row of copies. Each land has its own kinds. [P] (#362)
- Far trees are simple shapes and not flat pictures, because pixels cost more than triangles on the computer of the person. [A]
- The ground remembers the people: many feet make the grass thin, and then a soft path. It heals in about 40 minutes when nobody uses it. [A]
- People cross deep water on a bridge, also with loads. The person wants a first bridge to be a moment to remember. [P]
- The river has low places where people cross on foot, and there they get wet. [P] (#247)
- Perhaps people swim over deep water, but never with a load. The person said "perhaps" ("quizás"), and an agent chose to do it. [P] (#247)
- A tool or a weapon goes on the back of a swimmer. Nobody swims with a shield or a cart, and a child younger than 8 does not swim. [A]
- A swim is four times slower than a walk on grass. A person swims for a work or a need when the way around is about 100 m longer or more, and only up to 24 m of water. In winter the way around must be much longer. [A]
- Nobody drowns. A person who has nothing to do in the water goes to the bank. [A]
- Nobody fights in deep water, but the water protects nobody. A soldier swims on to the bank before a fight. An order needs a way on foot, because the food and the bed are on the other side. If there is none, the game says so, and nobody goes. Where a ford is far, a soldier with no shield swims as a short cut. A patrol takes the ford, because it goes for ever. From the bank, stones and long arms meet a swimmer, and other soldiers wait at the edge. [A]
- After a ford the legs are wet, and after a swim the whole body. It dries in some hours, slower in winter and five times faster at the fire of the home. In winter wet clothes take warmth, but alone they never kill. [A]
- The work needs a way on foot, because goods must come back. A place that only a swimmer reaches gives a warning before the player builds there. [A]
- The player drags a bridge from bank to bank. It has a price for its length, and a wooden one crosses up to 20 m of water. Four builders need about 80 seconds for 12 m and about 160 for 24 m, because they carry each log and board to its place. Only grown people build it, because a log is as long as three children. A child can bring boards. [A]
- The builders push the logs out, lay the boards and hit the piles into the river, and they always stand on the floor that they made. [A]
- The look of the stone bridge, with round arches and piers with sharp ends, has the yes of the person. [P] (#379) The person asked to finish it, so it does not wait for the blocks of the large quarry. [A]
- A stone bridge is 4 m wide and carries a cart with goods. It crosses up to 24 m of water, and a city must know the arch first. [A]
- Each 2 m of a stone bridge cost 4 stones of the quarry and 1 wood. The wood only holds the arches while they are new, so all of it lies on the bank at the end. The price stays small stones also with the large quarry, because the builders lay each stone in its place, one by one. [A] (#344)
- Four builders need more than two days for a stone bridge over 16 m of water. They bring the stones on sleds, push the blocks over a floor of logs, and let them down on ropes. An arch rests on a form of wood until its last stone. The player can look at each step. [A]
- People who take a stone bridge down hang the same wood below each arch. It is their own tool, so the city does not pay for it and does not get it. [A]
- A stone bridge does not take the place of a wooden one: the player builds it beside the old one, and then takes the old one down. [A]
- A bridge crosses a river, a lake or the sea. A road already crosses a canal, so no bridge does. A canal goes around the ends of a bridge. [A]
- Nobody can take a bridge down while people or goods on the other bank have no other way back. When nobody needs that bank, the player can. [A]
- A road that the player draws at an angle looks straight at that angle, and its corner is a small curve. Only the look changes, and the road still lies on its cells. [P] A branch and a wide road are smooth too. The road stays at a free end, at a door, at a wall, at a bridge and over a canal. [A] (#595)
- A path only shows where people walk. Only a road makes a walk faster. [A]
- The world has small random events: birds leave a tree, a dolphin jumps. [P]
- Important moments get feedback: camera shake, animation and sound. An achievement feels like a reward. [P]
- A ring of light over the ground says that a work is ready. The person likes it, but not many at once. [P] So a large ring comes at most each 20 seconds, the others are small and quiet, and a neighbor gives none. [A]

## Sound

- Agents compose the music as code and render it with software. Each civilization has its own style and instruments. [P]
- The world, the buildings and the units have sound. Horns or trumpets of the civilization announce events. [P]
- The pieces come in a changing order, never the same one two times in a row, with some minutes of silence between them. [P] (#310)
- All pieces play once before one comes again. The silence is 10 to 20 seconds, and two to three minutes after each second piece. The evening piece prefers the evening, and the morning piece the morning. [A]
- The theme opens the start menu. A load or a new city of the same people does not begin the music again. A silence ends when the player goes to the start menu or turns the music on. [A]
- The music goes down under an announcement and comes back. [P] (#310) Under a fanfare it is almost silent, and under a horn about half as loud. A softer call lowers it less. [A] An announcement in the tempo of the music is a wish for later. [P] (#365)
- The pieces should be longer, and there should be more of them. [P] (#364)

## Multiplayer

- Local network first. The design must allow internet play later. [P]
- The speed is always normal in multiplayer. [P]
- First step: two to four players lead one imperium together, and all give orders to the same people. A city for each player comes later. [A]
- When two players want the same citizen, the first one leads that citizen. Nobody else can move the citizen until the citizen is free. [A]
- Only the host saves the game. When the host leaves, the game closes for all. [A]
- When a computer is late, the others wait and read its name. After one minute, the others go on without it. [A]
- A player has a Roman name first and can change it. The game never sends the name of the computer account. [A]

## Physics

Falling trees, stones and bodies use physics near the camera. Physics is only visual. The game rules decide damage and results, so computers never need to synchronize it. [P]

## Saves and achievements

- The player can save, export and import each game. [P]
- Before version 1, a new version of the game does not need to open older saves. Nobody plays yet. [P] It still says so in plain words and never breaks. [A]
- A city from before the neighbor stays without one. The player built it with no borders in mind, and a new neighbor could stand on its fields. A new game has one, or as many as the player chooses, when the land has good places for them. [A]
- Achievements exist inside a game (by branch: power, war, welfare and others) and for the whole profile. Both can be exported. [P]
- Today there are three branches: welfare, families and crafts. A new branch comes with its part of the game, so the page never shows an empty branch. [A]
- Each achievement is a count with a goal that stays possible for ever, so a mistake never closes a branch. The page always says what is missing, and no text asks the player to hurry. [A]
- A complete branch wins the game. The game says it once, and the imperium goes on. [P for the win, A for the rest]
- The achievements tell the player what to try next, and the tutorial does not. No achievement stands at the left of the screen. [P] (#590)
- The tutorial teaches the controls and each action, one small step at the moment when the player can use it. It comes only for what the player did not do yet, and then it goes away. With no lesson, nothing stands there. [P] (#591)
- A lesson never says what to build. It ends when the player does it. A quiet minute lies between two, but the first ones follow each other: the camera, a person, food or a tree, a building. While somebody starves or freezes, or during an attack, only the lessons that help then can come. [A] (#591)
- The computer of the player remembers the lessons, and no save does. The options have a list of those that the player met, and "Teach me again". The cross of the very first lesson says "I know how to play" and puts all of them away. [A] (#591)
- A button with a laurel at the top, or the key J, opens the page of the achievements while the time goes on. First come the nearest achievements, at most one of each branch, with what to do and how much of it is there. Then the player chooses one branch. The first reward points at the button, one time. The menu keeps its page with all branches. [A] (#590)
- An achievement that is only done or not, such as the first school, counts as a third when the page looks for the nearest one. So the school comes after the bread and before a dozen more workplaces. [A] (#590)
- "Wood for the winter" uses the logs of the notice about the wood: what open sites still take does not count. It counts only in autumn, for a whole winter. Before the autumn, a full bar says "In autumn". [A] (#590)
- A game that won keeps its win when a branch gets a new achievement. A branch with no win needs the new one too. [A] (#590)
- The wishes of the people are notices, and nothing stands at the left for them. [P] (#592) The row is about the person who asks, in the list with all others. A click selects this person. The button in the panel gives the building and goes to a good place for it, and the player can choose another place. When a store near them only has to sell, the button selects the store. [A]
- A wish is a row for five minutes, and the player can pin it. At most one new wish comes in ten minutes, and the same one again after thirty. It goes away when somebody begins the building, or when it is not true any more. The times are the time of the world, so a higher speed makes them shorter. [A] (#592)
- No wish comes in the first half hour, because it belongs to the lessons. In autumn and winter, nobody asks for a building while wood for the winter is missing. Nobody asks for water near home while the notice about far water is there. [A] (#592)
- A wish of the people comes from a real reason of their mood, and the rules must allow the building at a place that helps them. Hungry, cold or ill people have no such wish, because the warnings speak then. [A]
- When half of the homes that asked have it, the people nearby cheer, petals fall and a row says thank you for one minute. Only a wish that the player could read gets thanks. A wish for goods to buy gets none. [A] (#592)
- The profile is a file on the computer of the player, with no account and no internet. It keeps the first time and the imperium of each achievement, also from an old save or the save of a friend. [A]
- A choice of a new game allows cheats, and it is off for a new player. Enter opens a line that takes them, the same line as the chat (#623). [P] (#633)
- A cheat begins with `/`, in Spanish or in English. It is an order, so all computers of a shared game do the same, and all players read who used it. The first one of a game asks. [A] (#633)
- Cheats turn off the achievements of the profile. [P] From the first cheat that somebody uses, a new achievement counts only inside that game, and a load or a save of a friend does not bring it later. [A] (#633)

## Performance

- The benchmark is a fixed automatic camera trip inside the game. It also works as a trailer. It measures the frames per second (FPS). [P] It goes through a town with a grown neighbor, as in a long game. [A]
- Target: 30 FPS on the person's laptop (Intel Arc integrated graphics). 15 FPS is the minimum in the heaviest scene. [P]
- The benchmark is never a merge requirement, because work can run on a cloud machine. [P]
- The guide `docs/speed.md` uses the benchmark on a real computer to improve speed. It changes no feature and no rule of play. [P]
- The speed test is on the page of the picture settings, because there the player wants to know if the game runs well. [P]
- The game opens in full screen. [P] F11 or Alt+Enter changes to a window and back, everywhere, and the game keeps the choice. The player cannot change these two keys. [A] (#312)
- A panel opens at once. Its pictures can come later, with a gray sign in their place. [P] (#301)
- The page has few settings in plain words: one quality, full screen or window, and a limit of pictures in a second. The high quality is the full picture and the default. When a computer stays under 27 FPS, the game takes the next lower one until it closes, and says so. After two such starts in a row, the lower one stays. A choice of the player always wins. [A]
- The player can start the speed test during a game. The city is saved first, and it comes back at the same moment. [A]
- A result under 30 FPS offers the next lower quality. [A]
- CI checks limits that do not depend on the graphics card, such as the triangles and draw calls of a scene. [A]

### Pets

- Families have pets. The Romans have dogs, the Egyptians have cats, and other peoples get their own. The work for it stays reasonable. [P] (#253)
- A pet is only a picture. It costs nothing, eats nothing and never dies in front of the player. No save has it, and two computers show the same one. [A]
- About one home in three has a pet, and half in Egypt. The first family always has one, so the player sees it in the first minutes. It belongs to the family and not to the house, so it moves with them, and it stays the same after a wedding or a death. Two families in one house can have two. [A]
- A dog goes with one of its family to the work, waits there, greets who comes home, barks at a stranger and sleeps at the fire. A cat goes alone, lies on a wall in the sun, washes itself and hunts at dusk. [A]
- A pet goes around the people. The people do not know it, so it gives way and they do not. [A]
- A click says the name of the pet and its family. In direct control, the player can stroke it. No order goes to a pet. [A]
- Horses are no pets of a house. They wait for a stable, and the turkeys of the Maya and the Aztecs wait for these peoples. [A]

## The life of the imperium

- A page shows how the imperium changes over time, so the player understands a problem before it hurts. [P] Its title is the name of the imperium. [A] (#576)
- It has four pages with charts: people, food and wood, work, and mood. One sentence above each chart says how it is, how it changed and why. [A]
- The fifth page is the statistics: what the imperium did since its first day. The player can look at them only out of curiosity, and later they make clear what brings a piece of knowledge. [P] (#597, #599)
- Each number counts only what is finished, one time, in the moment when it is true. A tree counts when it falls, and a stone in a wall when its building is ready. What comes back from a site or from an old building counts nowhere. Roads, canals and bridges grow cell by cell, so they do not count. [A] (#597)
- A row comes with its first number, so nothing of a closed stage shows. Before the first one, a sentence says what will come. From the second year on, the page also has the number of this year. [A] (#597)
- A game from before the statistics counts from the moment when it opens, and the page says since when. It never guesses. [A] (#597)
- It begins with the last day, and it can show the last year or the whole game. Marks show new buildings, a hunger and a hard winter. [A]
- The key L, a button and the signs of the top bar open it. A click on a problem or a reason goes there or selects the people. [A]
- A long history keeps fewer old samples, but a total never loses a birth or a loaf. A city from an old save begins its history when it opens. [A]
- Color is never the only sign: each line also has its own dashes and dots. [A]

## Architecture

- Godot with C#. [A, approved by the person]
- The game rules are plain C# with no Godot code. Tests run them without the engine. Godot draws, plays sound and reads input. [A, approved by the person]
- The rules give the same result for the same input on each computer. LAN play, saves and tests depend on it. [A]
- Entities are made of components, such as an inventory or a weapon. [P]
- One folder for each feature, so an agent loads only what it needs. [P]

## Updates

- The game looks for a new version when it starts, at a regular interval, and on request. It checks the signature. The new version never starts during play, only with the next start or after a click of the player. [P]
- The version stands at the lower left of the start menu and at the foot of the menu of the play, and never on the screen during play. When a newer one exists, it has an "!", and a click opens a small page with "Install". Then the player sees the download, the city stands still, and the game opens again in the new version. [P] The game saves the city first. "Cancel" gives the city back during the download, because a slow network must never lock a player in. In a shared city, the player closes the shared game first. The "!" also waits in these two menus, and nothing says it during play. [A]
- In the settings, the player chooses which versions come alone: none, only repairs (the last number), or also new things (the middle number). A new first number never comes alone. [P] The first choice is "also new things". [A, from a wish of the person]
- The first number stays 0 until the person says that the game is ready to share. [P] Until then a change that breaks old saves raises the middle number, and the person starts 1.0.0 with the version in `package.json`. [A]
- The game downloads the new version during play, into its own folder. The running game does not change. [A]
- After two crashes in a row, the launcher opens the version before. [A]
- The button for a check on request is in the settings, and a click on the version leads there. [A]
- The game does not start with Windows. [A, approved by the person]
- The installer in the terminal shows moving drawings of the ancient world, a loading bar, and what it does now. [P] The bar never invents progress. [A] All drawings move on one slow common beat of 200 ms, because other movement makes a person dizzy. [P] (#311)
- The game has one mark in a classical style, also in the Windows search and on the web page. [P] It is an old gold coin with a temple and a wreath on terracotta. Below 64 pixels it is a simpler drawing with three columns. [A] (#320)
- The web page says what the game is, and it is a showcase of the features that make this game special, new or curious, or that make somebody want to play. Each has a film from the real game, made by one command. A change that makes something on the page false repairs it. From time to time, an important new feature gets a place. Small changes stay out. [P]
- Windows can show a blue SmartScreen warning. The person accepts it. The README explains it. [P]

## Reports of the players

- The start menu and the menu of the play have a way to send an idea or a problem. Few simple questions make an issue on GitHub: is it an idea or a fault, what happens, and how somebody can see the fault again. [P]
- The issue has a closed part with what helps to find a fault: the version, the computer, the last actions, the last errors, the saves, and in a city the text of F3. [P] It never has a name that the player wrote, a path or an address, because the issue is public. [A]
- The game has no key of GitHub, because a key in a public program is a published secret. So it opens the browser with the form already full, and the player sends it there with an own account. The player sees each word before. [A]
- Each issue that the person did not create gets the label `waiting-for-human-check`. No agent works on it before the person takes the label away. [P] A report from the game always gets it, also one of the person, because the form cannot know who writes. An idea of an agent waits too, although agents write with the account of the person. [A]

## Order of work

First the core of the engine and the rules of play. Then polish and looks. Last more content, such as more peoples and more music. [P]

1. **One deep city.** Rome, one beautiful map, homes, food, water, wood, stone, transport, happiness, one neighbor with basic diplomacy, and direct control for work. [P]
2. **Version 1.** Direct combat, military jobs, knowledge, more civilizations, real maps, regional campaigns, LAN play, achievements, music, benchmark. [P for direct combat, A for the rest]
3. **Later.** The world map, internet play, more campaigns. [A]

## License

People can use, change and share the game, but they cannot sell it. [P] The license is PolyForm Noncommercial 1.0.0. [A] The person, as the author, can sell the game.
