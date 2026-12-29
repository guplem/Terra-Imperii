using Terra.Sim.Buildings;
using Terra.Sim.Core;
using Terra.Sim.Goods;
using Terra.Sim.Orders;
using Terra.Sim.Tests.Living;

namespace Terra.Sim.Tests.Homes;

// A flat land with homes and a store in the middle, and the same far to the east.
internal sealed class FarPlace
{
    public FarPlace(int cells = 120, params (Good, int)[] goods)
    {
        Town = new((2 * cells) + 80);
        Column = cells + 40;
        Store = Town.Building(BuildingType.Store, Column, Column - 6, 0, goods);
        Town.Building(BuildingType.Well, Column + 6, Column - 4);
        for (var i = 0; i < 4; i++)
        {
            Town.Building(BuildingType.Hut, Column - 8 + (i * 6), Column + 8, 2);
        }
        FarColumn = Column + cells;
        FarStore = Town.Building(BuildingType.Store, FarColumn, Column - 6);
        Town.Building(BuildingType.Well, FarColumn + 6, Column - 4);
        FarHut = Town.Building(BuildingType.Hut, FarColumn - 4, Column + 8, 2);
        SecondHut = Town.Building(BuildingType.Hut, FarColumn + 3, Column + 8, 2);
    }

    public SmallTown Town { get; }

    public World World => Town.World;

    public int Column { get; }

    public int FarColumn { get; }

    public Entity Store { get; }

    public Entity FarStore { get; }

    public Entity FarHut { get; }

    public Entity SecondHut { get; }

    public void Give(Order order)
    {
        Town.Order(order);
        Town.Run(1);
    }

    /// <summary>Couples in the middle, and one that the player gives a far home.</summary>
    public ((Entity Woman, Entity Man)[] Old, (Entity Woman, Entity Man) Far) Settle(int old)
    {
        var couples = Enumerable.Range(0, old).Select(i => Town.Couple(Column - 4 + (i * 2), Column)).ToArray();
        var far = Town.Couple(FarColumn, Column);
        Give(new MoveHome(far.Woman.Id, FarHut.Id));
        Town.Run(100);
        return (couples, far);
    }
}
