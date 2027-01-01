using Terra.Sim.Actions;
using Terra.Sim.Asks;
using Terra.Sim.Buildings;
using Terra.Sim.Cities;
using Terra.Sim.Civilizations;
using Terra.Sim.Combat;
using Terra.Sim.Core;
using Terra.Sim.Deals;
using Terra.Sim.Diplomacy;
using Terra.Sim.Goods;
using Terra.Sim.History;
using Terra.Sim.Terrain;
using Terra.Sim.Work;

namespace Terra.Sim.Orders;

/// <summary>What a player asks for. It is only data, so a save, a LAN message or a test can hold it.</summary>
public abstract record Order;

/// <summary>Every building except a farm, a road and a canal. Ask <see cref="Placement"/> first to show why it does not fit.</summary>
/// <param name="Type">The type.</param>
/// <param name="Column">The most western column.</param>
/// <param name="Row">The most northern row.</param>
/// <param name="Turn">The side of the front.</param>
/// <param name="Builders">The people whose way to build it the city learned, or null for the own way. The own people means the same.</param>
/// <param name="Slant">How it leaves the grid, or null when it looks straight to a side.</param>
public sealed record PlaceBuilding(BuildingType Type, int Column, int Row, int Turn, Civilization? Builders = null, Slant? Slant = null) : Order;

/// <summary>A farm with the cells of its field. <c>Farms.Suggest</c> gives a good shape.</summary>
public sealed record PlaceFarm(int Column, int Row, int Turn, CellList Field, BuildingType Type = BuildingType.Farm, Slant? Slant = null) : Order;

/// <summary>A road, one site for each cell. It skips the cells that do not fit.</summary>
public sealed record PlaceRoad(CellList Cells) : Order
{
    public const int MostCells = 200;
}

/// <summary>
/// A canal, one site for each cell. It has no gap, and it touches the river or another canal. <c>CanalRoute</c> finds a way.
/// </summary>
public sealed record PlaceCanal(CellList Cells) : Order
{
    public const int MostCells = 200;
}

/// <summary>
/// A bridge over the water in front of a cell. The rules find its two ends, so the player only says from where and to which
/// side. <see cref="Crossings.Plan"/> shows it.
/// </summary>
public sealed record PlaceBridge(BuildingType Type, Cell From, int Turn, Civilization? Builders = null) : Order;

/// <summary>Takes a site away. It also stops a demolition.</summary>
public sealed record CancelSite(int Site) : Order;

/// <summary>People carry the goods to this site and build it before the others. It takes this place from another site, or gives it back.</summary>
public sealed record GoFirst(int Site, bool IsOn) : Order;

/// <summary>People take the building down. All its goods and half of its materials stay on the ground.</summary>
public sealed record Demolish(int Building) : Order;

/// <summary>
/// People demolish the building and then build the new type in its place. For many buildings, give one order for each:
/// a building that does not fit gets its own refusal. Ask <see cref="Demolishing.CheckReplace"/> first.
/// </summary>
/// <param name="Building">The old building.</param>
/// <param name="Type">The new type.</param>
/// <param name="Builders">The people whose way to build it the city learned, or null for the own way. The own people means the same.</param>
public sealed record Replace(int Building, BuildingType Type, Civilization? Builders = null) : Order;

/// <summary>Gives a job. When the workplace is full, a person whom the player did not choose leaves.</summary>
/// <param name="Person">The adult.</param>
/// <param name="Workplace">The building.</param>
/// <param name="IsForADay">The person chooses alone again after a day. Else the person stays until the player releases them, or the site is ready.</param>
public sealed record AssignJob(int Person, int Workplace, bool IsForADay = false) : Order;

/// <summary>Fixes a person in the job of now, or releases them. Who is released goes on until other work is more important.</summary>
public sealed record FixJob(int Person, bool IsFixed) : Order;

/// <summary>Chooses who keeps a home: an adult who lives there. With no person, the family chooses again.</summary>
public sealed record ChooseKeeper(int Home, int Person) : Order;

/// <summary>A family goes to live in another home. It takes all who live together with this person, and they stay there. With no home, the family can look for a better one again.</summary>
public sealed record MoveHome(int Person, int Home) : Order;

/// <summary>How important this work is for the city. It counts for all workplaces of the type, also for later ones.</summary>
public sealed record ChooseImportance(BuildingType Type, Importance Importance) : Order;

/// <summary>Fixes the least and the most of a good in one place. Carriers fill it to the least, and it takes no more than the most.</summary>
/// <param name="Place">A store or a workplace.</param>
/// <param name="Good">The good.</param>
/// <param name="Least">Below it, somebody brings the good.</param>
/// <param name="Most">At least the least. <see cref="ShelfRules.AsMuchAsFits"/> means the whole room.</param>
/// <param name="IsForAll">All places of the same kind in the city get the same numbers.</param>
public sealed record FixShelf(int Place, Good Good, int Least, int Most, bool IsForAll = false) : Order;

/// <summary>Gives the numbers of a good back to the city.</summary>
public sealed record FreeShelf(int Place, Good Good, bool IsForAll = false) : Order;

/// <summary>Opens a store for families, or closes it. They pay there, in a city with coins.</summary>
public sealed record SellHere(int Store, bool IsOn) : Order;

/// <summary>Sets the tax, in a city that pays.</summary>
/// <param name="Step">The number of the step. <see cref="Money.Budget.Taxes"/> has them.</param>
public sealed record ChooseTax(int Step) : Order;

/// <summary>Sets what families pay for one unit of a good, in all stores that have no price of their own.</summary>
/// <param name="Good">What families buy.</param>
/// <param name="Coins">Whole coins. 0 gives the good away.</param>
public sealed record ChoosePrice(Good Good, int Coins) : Order;

/// <summary>Sets the price of a good in one store.</summary>
/// <param name="Store">A store or a market that sells.</param>
/// <param name="Good">What families buy.</param>
/// <param name="Coins">Whole coins. 0 gives the good away.</param>
public sealed record FixPrice(int Store, Good Good, int Coins) : Order;

/// <summary>Gives the price of the city back to a good in one store.</summary>
public sealed record FreePrice(int Store, Good Good) : Order;

/// <summary>Sets what the city pays for one kind of work, at all its places that have no number of their own.</summary>
/// <param name="Work">The kind of work.</param>
/// <param name="Type">The building, for <see cref="Money.PaidWork.Place"/>. Else it is the first one.</param>
/// <param name="Rate">The numbers. The way stays the usual one.</param>
public sealed record ChoosePay(Money.PaidWork Work, BuildingType Type, Money.PayRate Rate) : Order;

/// <summary>Sets what one place or one site pays.</summary>
/// <param name="Place">The place.</param>
/// <param name="Rate">The numbers, or null to follow the city again.</param>
public sealed record ChooseOwnPay(int Place, Money.PayRate? Rate) : Order;

/// <summary>Pays a feast for the whole city from the chest.</summary>
public sealed record HoldFeast : Order;

/// <summary>Asks a place to make or to bring goods. A second one for the same good changes the line that is there.</summary>
/// <param name="Place">A workplace with several recipes, or any place that carriers can fill.</param>
/// <param name="Good">The good.</param>
/// <param name="Form">How long the place works for it.</param>
/// <param name="Amount">The units. For <see cref="AskForm.Always"/> it means nothing.</param>
public sealed record AskFor(int Place, Good Good, AskForm Form, int Amount) : Order;

/// <summary>Takes a line of the place away.</summary>
public sealed record StopAsking(int Place, Good Good, bool IsBring) : Order;

/// <summary>Sends a person to one errand, such as this tree or this site. The automatic plan goes on after it.</summary>
public sealed record Send(int Person, Errand Errand) : Order;

/// <summary>Sends a free person to a place of pleasure, such as a market or a temple. Work waits until the end of it.</summary>
public sealed record GoOut(int Person, int Building) : Order;

/// <summary>One small action. It is the way to move a body under direct control.</summary>
public sealed record Perform(int Person, Act Act) : Order;

/// <summary>The person does this after all that the player ordered before. It makes the <see cref="Chain"/> of the person longer.</summary>
/// <param name="Order">A job, an errand, a visit, a duty, a walk to a place, or a tool to take.</param>
public sealed record AddStep(Order Order) : Order;

/// <summary>Takes one step out of the chain of a person. The others stay.</summary>
/// <param name="Person">The person.</param>
/// <param name="Number">The number of the <see cref="ChainStep"/>, or 0 for an order alone that the person does now.</param>
public sealed record DropStep(int Person, int Number) : Order;

public sealed record TakeControl(int Person) : Order;

public sealed record ReleaseControl(int Person) : Order;

/// <summary>The answer to a messenger who waits. See <c>Journey.Choices</c>.</summary>
public sealed record AnswerMessenger(int Messenger, Choice Choice) : Order;

/// <summary>Ends the view that two cities share. A deal has <see cref="EndDeal"/>.</summary>
public sealed record EndAgreement(int Agreement) : Order;

/// <summary>
/// An order for a square: its people bring the goods together, and one of them walks to the other city and brings the answer home.
/// Goods for nothing are a present: our people carry them there with no question.
/// </summary>
/// <param name="City">The other city.</param>
/// <param name="Gives">What we give.</param>
/// <param name="Gets">What we want.</param>
public sealed record ProposeDeal(int City, DealParts Gives, DealParts Gets) : Order;

/// <summary>Takes an own order back, or ends an agreed deal before its time. The other side remembers only the second one.</summary>
public sealed record EndDeal(int Deal) : Order;

/// <summary>Takes an order with a yes off the list of the squares. The deal goes on.</summary>
public sealed record CloseDeal(int Deal) : Order;

/// <summary>The schools of the city practice this, or they choose alone with null.</summary>
public sealed record Study(Statistic? Statistic) : Order;

/// <summary>Gives a military job. A group gets one order for each person.</summary>
/// <param name="Person">The person.</param>
/// <param name="Kind">The kind says if the job has a place or an entity.</param>
/// <param name="Target">A person or a building, or 0 for a place.</param>
/// <param name="Route">One point, or 2 to 12 points for a patrol. It is empty for an entity.</param>
public sealed record StartDuty(int Person, DutyKind Kind, int Target, CellList Route) : Order;

/// <summary>Ends the military job. The person brings the weapons back and works again.</summary>
public sealed record EndDuty(int Person) : Order;

/// <summary>Gives the soldiers of another city what they came for: the building goes away, or the stores pay. They go home.</summary>
public sealed record GiveIn(int City) : Order;

/// <summary>Marks a person, so that the player gets news of this life and of the family. Or it takes the mark away.</summary>
public sealed record Remember(int Person, bool IsOn) : Order;

/// <summary>A cheat. <paramref name="By"/> is the name of the player in a shared city, or empty.</summary>
public sealed record Cheat(Cheats.CheatKind Kind, string By = "") : Order
{
    public const int LongestName = 40;
}

/// <summary>An order that waits for its tick. It is a component of its own entity.</summary>
/// <param name="Tick">The tick.</param>
/// <param name="Order">The order.</param>
/// <param name="City">The city that gives it. It commands only its own people and buildings.</param>
public sealed record PendingOrder(long Tick, Order Order, int City = Ownership.FirstCity);

/// <summary>An order that the rules did not accept. It stays for a few seconds, so that the screen can say why.</summary>
public sealed record RefusedOrder(long Tick, Order Order, Refusal Reason);
