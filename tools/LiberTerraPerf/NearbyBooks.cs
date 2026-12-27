using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace LiberTerraPerf;

internal sealed class NearbyBooks(BlockPos center)
{
    public const int Radius = 24;
    private int shelves, piles, books;
    public int Books => books;

    public void Include(BlockEntity entity)
    {
        if (entity is not IBlockEntityContainer container || entity.Pos is null
            || entity.Pos.DistanceTo(center) > Radius) return;

        switch (container.InventoryClassName)
        {
            case "liberterra-clutterbookshelf": shelves++; break;
            case "liberterra-bookpile": piles++; break;
            default: return;
        }
        var slots = container.Inventory;
        for (var i = 0; i < slots.Count; i++)
            if (slots[i]?.Empty == false) books++;
    }

    public override string ToString() => $"within {Radius} blocks: shelves={shelves}, piles={piles}, books={books}";
}
