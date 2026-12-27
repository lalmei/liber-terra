using LiberTerra.Items;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace LiberTerra.Storage;

internal static class ShelfBookShape
{
    // Both the patched and vanilla lore classes inherit the scroll mesh
    // provider. Only rolled items actually use it. Leave custom providers alone.
    public static AssetLocation? ModelFor(Item? item)
    {
        if (item is not ItemRandomLore
            || (item.GetType() != typeof(ItemLiberTerraLoreBook) && item.GetType() != typeof(ItemRandomLore))
            || item.Code?.Domain != "game" || !BookCodes.IsBook(item)
            || item.Attributes?.KeyExists("displayedShape") == true
            || item.Attributes?.KeyExists("rolledShape") == true)
        {
            return null;
        }

        return item.Shape?.Base is { Domain: "game", Path: "block/clutter/bookshelves/small-normal" } shape
            ? shape : null;
    }

    // Only substitute the stock closed book. Texture packs can still supply their
    // own cover art. Unrecognized models keep the game's normal display path.
    public static Shape? Simplify(Shape? source)
    {
        if (source?.Elements is not [{ FacesResolved.Length: 6 } root] || root.HasFaces()
            || root.Children is not [
                { Name: "pages", FacesResolved: { Length: 6 } pages },
                { Name: "cover front", FacesResolved: { Length: 6 } front, From: { Length: 3 } min },
                { Name: "cover back", FacesResolved: { Length: 6 } back, To: { Length: 3 } max },
                { Name: "back" },
                { Name: "back end", FacesResolved: { Length: 6 } spine, To: { Length: 3 } tip }
            ]
            || root.Children.Any(part => part.Children is { Length: > 0 }
                || part.RotationX != 0 || part.RotationY != 0 || part.RotationZ != 0
                || part.ScaleX != 1 || part.ScaleY != 1 || part.ScaleZ != 1))
        {
            return null;
        }

        // Use the original exterior UVs in BlockFacing order. The closed shell
        // can cull back faces, unlike the item's overlapping cover/page pieces.
        ShapeElementFace[] faces =
        [
            pages[BlockFacing.NORTH.Index], back[BlockFacing.EAST.Index],
            spine[BlockFacing.SOUTH.Index], front[BlockFacing.WEST.Index],
            pages[BlockFacing.UP.Index], pages[BlockFacing.DOWN.Index]
        ];
        if (faces.Any(face => face is not { Enabled: true, Texture: "cover" })) return null;

        var result = source.Clone();
        var parent = result.Elements[0];
        parent.Children =
        [
            new ShapeElement
            {
                Name = "shelf book",
                ParentElement = parent,
                From = (double[])min.Clone(),
                To = [max[0], max[1], tip[2]],
                FacesResolved = faces,
                RenderPass = (short)EnumChunkRenderPass.Opaque
            }
        ];
        return result;
    }
}
