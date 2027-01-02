namespace Terra.Sim.Saves;

/// <summary>
/// How an old save becomes a new one. The first step makes format 2 of format 1, and so on. Never change a step that a
/// release has.
/// </summary>
/// <remarks>
/// Only a change with work needs a step: a new or a lost field, or another name of a record, a field or an enum value. A new
/// component, building or good needs none: an old game does not know the name, so it says "newer" by itself.
/// </remarks>
internal static class SaveSteps
{
    public static readonly IReadOnlyList<Action<SavedWorld>> All =
    [
        // 2: the achievements of a city.
        _ => { },
        // 3: a neighbor city. An old city gets none: the player built it where no border was. All its orders are its own.
        save => save.AddField("Terra.Sim.Orders.PendingOrder", "City", _ => 0L),

        // 4: each building knows who built it. All older cities are Roman.
        saved => saved.AddField("Terra.Sim.Buildings.Building", "Builders", _ => "Rome"),

        // 5: the knowledge of a city, with its school. An old city has none until the rules are on.
        _ => { },

        // 6: the history of the city. An old city has none, so its charts begin when the player opens it.
        _ => { },

        // 7: a neighbor knows what its last visitor said. A save from before the neighbors has no relation.
        saved =>
        {
            const string Relation = "Terra.Sim.Diplomacy.Relation";
            if (saved.Kinds.Any(kind => kind.Name == Relation))
            {
                saved.AddField(Relation, "Topic", _ => "None");
            }
        },

        // 8: combat. Nobody of an old city has practice with weapons, and nobody died in a fight.
        saved =>
        {
            saved.AddField("Terra.Sim.Citizens.Skills", "Fighting", _ => 0L);
            saved.AddField("Terra.Sim.Families.CityLog", "DiedInCombat", _ => 0L);
        },

        // 9: sheep, wool and warm clothes. Nobody has practice in these two trades yet.
        saved =>
        {
            saved.AddField("Terra.Sim.Citizens.Skills", "Herding", _ => 0L);
            saved.AddField("Terra.Sim.Citizens.Skills", "Weaving", _ => 0L);
        },

        // 10: what each city sees. An old city has none of it, so it still sees all.
        _ => { },

        // 11: a people can refuse a building that it never makes.
        _ => { },

        // 12: the feet of the people wear the grass. In an old city, the paths begin when the player opens it.
        _ => { },

        // 13: a stump, a tree that falls and a young tree. The trees that people cut before left nothing.
        _ => { },

        // 14: the player can choose more or less of a kind of work. In an old city, each choice is normal.
        _ => { },

        // 15: what the player chose before the game. An old city does not know it.
        _ => { },

        // 16: a traveller says why nobody comes. An old city waits a season for the first one.
        _ => { },

        // 17: a city can build in the way of another people that taught it. Before, each order was for the own way,
        // and the history had only own buildings.
        saved =>
        {
            saved.AddField("Terra.Sim.Orders.PlaceBuilding", "Builders", _ => null);
            saved.AddField("Terra.Sim.Orders.Replace", "Builders", _ => null);

            // A save from before the history has no mark.
            const string Mark = "Terra.Sim.History.Mark";
            if (saved.Kinds.Any(kind => kind.Name == Mark))
            {
                saved.AddField(Mark, "Builders", _ => null);
            }
        },

        // 18: the practice of a person is one list by name, so a new trade needs no new field.
        // The row of a good is a table of the rules and never a part of a city, so the saves forget its name.
        saved =>
        {
            saved.GatherFields(
                "Terra.Sim.Citizens.Skills", "_practice", "Terra.Sim.Citizens.Skill",
                ["Woodcutting", "Quarrying", "Farming", "Milling", "Baking", "Building", "Fighting", "Herding", "Weaving"]);
            saved.Drop("Terra.Sim.Goods.GoodKind");
        },

        // 19: the last empty step. The games before it call each unknown name "damaged", so they need a higher number.
        _ => { },

        // 20: rain, canals and the water of each plot. An old city keeps the land where every field has enough.
        save =>
        {
            save.AddField("Terra.Sim.Farming.Plot", "Water", _ => 100L);
            save.AddField("Terra.Sim.Farming.Plot", "Kept", _ => 0L);
        },

        // 21: a known building says who told of it, and how old its claim to the land is.
        saved =>
        {
            const string Known = "Terra.Sim.Sight.KnownBuilding";
            saved.AddField(Known, "First", building => building["Id"]);
            saved.AddField(Known, "Told", _ => "Eyes");
        },

        // 22: bridges. Each older building has the size of its row.
        saved => saved.AddField("Terra.Sim.Buildings.Building", "Length", _ => 0L),

        // 23: carts. In an old city, everybody still carries by hand, and each store gets its cart when the game goes on.
        saved => saved.AddField("Terra.Sim.Work.Errand", "By", _ => 0L),

        // 24: soldiers of a neighbor who come, and the words before it. An old city has none.
        saved =>
        {
            const string Weapon = "Terra.Sim.Combat.Weapon";
            if (saved.Kinds.Any(kind => kind.Name == Weapon))
            {
                saved.AddField(Weapon, "Shorter", _ => 0L);
                saved.AddField(Weapon, "Slides", _ => 0L);
            }
        },

        // 25: zones of materials. An old land has none, so its stone never ends.
        saved =>
        {
            saved.AddField("Terra.Sim.Terrain.Land", "_zone", _ => null);
            saved.AddField("Terra.Sim.Terrain.Land", "_rich", _ => null);
            Add(saved, "Terra.Sim.Terrain.GameChoices", "Materials", "Plenty");
            Add(saved, "Terra.Sim.Diplomacy.Relation", "NextDig", 0L);
        },

        // 26: a game can have several neighbors, so the people of the one neighbor became a list.
        saved =>
        {
            const string Choices = "Terra.Sim.Terrain.GameChoices";
            if (saved.Kinds.Any(kind => kind.Name == Choices))
            {
                saved.AddField(Choices, "Neighbors", choices => saved.MakeList(
                    "Terra.Sim.Civilizations.PeopleList", "_items", choices["Neighbor"] is { } one ? [one] : []));
                saved.DropField(Choices, "Neighbor");
            }
        },

        // 27: a computer city has a skill and a plan. In an old game, it goes on as a normal one, with no plan yet.
        saved =>
        {
            Add(saved, "Terra.Sim.Terrain.GameChoices", "NeighborSkill", "Normal");
            Add(saved, "Terra.Sim.Terrain.GameChoices", "NeighborTrait", "None");
        },

        // 28: a people can have several kinds of farm. An old order places the only one.
        saved =>
        {
            Add(saved, "Terra.Sim.Orders.PlaceFarm", "Type", "Farm");

            // Two rows of tables. Only the saves of the tests have them.
            foreach (var (kind, field, role) in new[] { ("Terra.Sim.Pastimes.Pastime", "At", "Market"), ("Terra.Sim.Transport.CarrierKind", "Rest", "Store") })
            {
                if (saved.Kinds.Any(known => known.Name == kind))
                {
                    saved.DropField(kind, field);
                    saved.AddField(kind, field, _ => role);
                }
            }
        },

        // 29: a new land has a size. All lands before it were small.
        saved => Add(saved, "Terra.Sim.Terrain.GameChoices", "Scale", "Small"),

        // 30: a job is fixed or free. Each job from the player was fixed before.
        saved =>
        {
            if (saved.Kinds.Any(kind => kind.Name == "Terra.Sim.Work.Job"))
            {
                saved.AddField("Terra.Sim.Work.Job", "IsFixed", job => job["ByOrder"]);
            }
            Add(saved, "Terra.Sim.Work.Job", "Until", 0L);
            Add(saved, "Terra.Sim.Orders.AssignJob", "IsFixed", 1L);
            if (saved.Kinds.Any(kind => kind.Name == "Terra.Sim.Lives.LifeLine"))
            {
                saved.AddField("Terra.Sim.Lives.LifeLine", "Place", _ => null);
            }
        },

        // 31: a building can stand aslant. All older ones look straight to one side.
        saved =>
        {
            Add(saved, "Terra.Sim.Buildings.Building", "Slant", null);
            Add(saved, "Terra.Sim.Orders.PlaceBuilding", "Slant", null);
            Add(saved, "Terra.Sim.Orders.PlaceFarm", "Slant", null);
        },

        // 32: a walk for the home has a list of goods. Before, each walk had one good.
        saved => Add(saved, "Terra.Sim.Work.Errand", "List", null),

        // 33: the one tool for all became tools of several kinds. An old city has only axes, and its people make the others.
        saved => saved.RenameValue("Terra.Sim.Goods.Good", "Tool", "StoneAxe"),

        // 34: the row of a carrier is no record any more. Only the saves of the tests have it.
        saved =>
        {
            foreach (var name in new[] { "Terra.Sim.Transport.CarrierKind", "Terra.Sim.Transport.Puller", "Terra.Sim.Paths.Travel" }.Where(name => saved.Kinds.Any(kind => kind.Name == name)))
            {
                saved.Drop(name);
            }
        },

        // 35: the chest got the choices of the player and a memory. The switch of the coins was off in each release, so only
        // the saves of the tests have a chest.
        saved =>
        {
            foreach (var name in new[] { "Terra.Sim.Money.Chest", "Terra.Sim.Money.CoinDay", "Terra.Sim.Money.Purse", "Terra.Sim.Money.PurseDay" }.Where(name => saved.Kinds.Any(kind => kind.Name == name)))
            {
                saved.Drop(name);
            }
        },

        // 36: a floor over the ground says how people make it. All older ones have logs. A city can learn a bridge of others.
        saved =>
        {
            Add(saved, "Terra.Sim.Buildings.Deck", "Style", "Logs");
            Add(saved, "Terra.Sim.Orders.PlaceBridge", "Builders", null);
        },

        // 37: a family can cut, gather and hunt for its own home. Before, all of this work was for the city.
        saved =>
        {
            Add(saved, "Terra.Sim.Work.Errand", "ForHome", 0L);
            Add(saved, "Terra.Sim.Work.Errand", "Why", "None");
        },

        // 38: each neighbor has its own skill and character. Before, one choice counted for all of them.
        saved =>
        {
            const string Choices = "Terra.Sim.Terrain.GameChoices";
            const string Peoples = "Terra.Sim.Civilizations.PeopleList";
            if (saved.Kinds.Any(kind => kind.Name == Choices))
            {
                saved.RenameField(Choices, "Neighbors", "Peoples");
                saved.AddField(Choices, "Neighbors", choices => saved.MakeList("Terra.Sim.Terrain.NeighborList", "_items",
                    [.. ((choices["Peoples"] as SavedThing)?["_items"] as object?[] ?? []).Select(people => saved.Make(
                        "Terra.Sim.Terrain.NeighborChoice", ("People", people), ("Skill", choices["NeighborSkill"]), ("Trait", choices["NeighborTrait"])))]));
                foreach (var old in new[] { "Peoples", "NeighborSkill", "NeighborTrait" })
                {
                    saved.DropField(Choices, old);
                }
            }
            if (saved.Kinds.Any(kind => kind.Name == Peoples))
            {
                saved.Drop(Peoples);
            }
        },

        // 39: each neighbor has a place. Before, it took the first free one, and the page showed it when all was in sight.
        saved =>
        {
            const string Neighbor = "Terra.Sim.Terrain.NeighborChoice";
            Add(saved, Neighbor, "Place", 0L);
            Add(saved, Neighbor, "Luck", 0L);
            Add(saved, Neighbor, "IsSecret", 0L);
        },

        // 40: a day takes 15 minutes. Before, it took 10.
        LongerDays.Stretch,

        // 41: a visit remembers what it gave, because a temple gives more than a shrine. Before, each place of a kind gave the same.
        // The row of a pastime is no record any more, and no other record has a role. Only the saves of the tests have them.
        saved =>
        {
            const string Joy = "Terra.Sim.Pastimes.Joy";
            if (saved.Kinds.Any(kind => kind.Name == Joy))
            {
                saved.AddField(Joy, "Most", joy => joy["Cause"]?.ToString() switch { "Market" => 10L, "Feast" => 8L, _ => 15L });
            }
            foreach (var name in new[] { "Terra.Sim.Pastimes.Pastime", "Terra.Sim.Buildings.Role" }.Where(name => saved.Kinds.Any(kind => kind.Name == name)))
            {
                saved.Drop(name);
            }
        },

        // 42: each notice has its own person or place. The rules write the ones that still count again after some seconds. The city also
        // counts its weddings now, and only the lives know if there was one before.
        saved =>
        {
            OldWeddings.Count(saved);
            foreach (var old in (string[])["Terra.Sim.Notices.Notice", "Terra.Sim.Notices.NoticeKind"])
            {
                if (saved.Kinds.Any(kind => kind.Name == old))
                {
                    saved.Drop(old);
                }
            }
        },

        // 43: whom the player sent stays, for ever or for one day. Before, something urgent could call the person away, and the
        // story of the life told it. A person now also leaves a job only by another one, so that order is gone.
        saved =>
        {
            const string Job = "Terra.Sim.Work.Job";
            const string Assign = "Terra.Sim.Orders.AssignJob";
            const string Leave = "Terra.Sim.Orders.LeaveJob";
            const string Line = "Terra.Sim.Lives.LifeLine";
            if (saved.Kinds.Any(kind => kind.Name == Job))
            {
                saved.RenameField(Job, "IsFixed", "WasFixed");
                saved.AddField(Job, "IsFixed", job => (long)job["ByOrder"]! | (long)job["WasFixed"]!);
                saved.DropField(Job, "ByOrder");
                saved.DropField(Job, "WasFixed");
                saved.DropField(Job, "Until");
                saved.AddField(Job, "Until", _ => 0L);
            }
            if (saved.Kinds.Any(kind => kind.Name == Assign))
            {
                saved.DropField(Assign, "IsFixed");
                saved.AddField(Assign, "IsForADay", _ => 0L);
            }
            if (saved.Kinds.Any(kind => kind.Name == Leave))
            {
                // The same field and no harm: who is no soldier only refuses it.
                saved.RenameKind(Leave, "Terra.Sim.Orders.EndDuty");
            }
            if (saved.Kinds.Any(kind => kind.Name == Line))
            {
                OldCalls.Forget(saved);
                saved.DropField(Line, "Place");
            }
        },

        // 44: goods between cities go one time. Before, a trade went on each day, and a deal could bring goods in each season.
        OneTimeDeals.End,

        // 45: how much of a work the player wants is now how important it is. It steers who goes there, and no stock.
        saved =>
        {
            const string Effort = "Terra.Sim.Work.Effort";
            const string Choose = "Terra.Sim.Orders.ChooseEffort";
            saved.RenameField("Terra.Sim.Work.WorkChoice", "Effort", "Importance");
            saved.RenameField(Choose, "Effort", "Importance");
            saved.RenameKind(Choose, "Terra.Sim.Orders.ChooseImportance");
            saved.RenameValue(Effort, "Less", "Low");
            saved.RenameValue(Effort, "More", "High");
            saved.RenameKind(Effort, "Terra.Sim.Work.Importance");
        },

        // 46: people get paid for each thing or for the day, with a number for each work. The steps of the pay and the work that came first
        // are gone. No player had coins yet, so the work that nobody paid is of a test.
        PaidThings.Change,
        // 47: a peace has a length, one offer has one answer, and a present is a deal that asks for nothing.
        OneWindow.Open,
        // 48: the people of a square carry each deal.
        SquareDeals.Begin,
        // 49: the quarry of a Roman city is a small pit, and a temple needs blocks.
        SmallPits.Dig,
        // 50: some buildings of Rome need bricks, and the sites that stand have them.
        PaidBricks.Lay,
        // 51: each city counts what it did. An older game begins with its opening.
        LateStatistics.Begin,
        // 52: knowledge is permanent, and no person holds it.
        LastingKnowledge.Keep,
        // 53: a piece of knowledge comes from one number, and no bar, idea or load brings it.
        CountedKnowledge.Begin,
        // 54: a game can allow cheats. No older game does.
        saved => Add(saved, "Terra.Sim.Terrain.GameChoices", "Cheats", 0L),
        // 55: a season has three days. Before, it was one day.
        LongerSeasons.Begin,
        // 56: a guest knows when to go home. With 0, somebody who waits looks at the sun again.
        saved => Add(saved, "Terra.Sim.Diplomacy.Journey", "Until", 0L),
        // 57: each good has an exact price, and a store can have its own. Before, a price was cheap, normal or dear.
        ExactPrices.Set,
        // 58: each good of a place has one goal. Before, a list of orders stood beside the shelves. A number that the player kept is on its shelf already.
        OldAsks.End,
    ];

    // Not each old save has the kind.
    private static void Add(SavedWorld saved, string kind, string field, object? value)
    {
        if (saved.Kinds.Any(known => known.Name == kind))
        {
            saved.AddField(kind, field, _ => value);
        }
    }

    /// <summary>The format that this game writes.</summary>
    public static int Newest => All.Count + 1;
}
