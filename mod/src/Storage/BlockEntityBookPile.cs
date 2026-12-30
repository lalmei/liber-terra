using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

namespace LiberTerra.Storage;

public class BlockEntityBookPile : BlockEntityDisplay
{
    private readonly InventoryGeneric inventory;
    private BookPileLayoutConfig layoutConfig = BookPileLayoutConfig.CreateDefault();
    private Cuboidf[] colBoxes = [BookPileUtil.CollisionForCount([], 1)];
    private bool clientsideFirstPlacement;
    private BookPileLayoutMode layoutMode = BookPileLayoutMode.Messy;
    private float sourceRotationX;
    private float sourceRotationY;
    private float sourceRotationZ;
    private float sourceOffsetX;
    private float sourceOffsetY;
    private float sourceOffsetZ;
    private ItemSlot? processingSlot;
    private CollectibleObject? processingBook;

    public BlockEntityBookPile()
    {
        inventory = new InventoryGeneric(BookPileUtil.Capacity, null, null, (_, inv) => new ItemSlot(inv));
        foreach (var slot in inventory)
        {
            slot.StorageType |= EnumItemStorageFlags.Backpack;
        }
    }

    internal LiberTerraModSystem? ClientMod { get; set; }
    public override int DisplayedItems => ClientMod?.HideDisplayedBooks == true ? 0 : base.DisplayedItems;
    public override InventoryBase Inventory => inventory;
    public override string InventoryClassName => "liberterra-bookpile";
    public override string AttributeTransformCode => "groundStorageTransform";
    public override string ClassCode => "liberterrabookpile";

    public BookPileLayoutMode LayoutMode => layoutMode;

    public int BookCount
    {
        get
        {
            var count = 0;
            foreach (var slot in inventory)
            {
                if (!slot.Empty)
                {
                    count++;
                }
            }

            return count;
        }
    }

    public Cuboidf[] GetCollisionBoxes() => colBoxes;
    public Cuboidf[] GetSelectionBoxes() => colBoxes;

    public override void Initialize(ICoreAPI api)
    {
        ClientMod = api is ICoreClientAPI ? api.ModLoader.GetModSystem<LiberTerraModSystem>() : null;
        base.Initialize(api);
        LoadLayout(api);
        RegenCollision();
    }

    private void LoadLayout(ICoreAPI api)
    {
        try
        {
            var asset = api.Assets.TryGet(BookPileUtil.LayoutConfig);
            if (asset is null)
            {
                return;
            }

            var config = asset.ToObject<BookPileLayoutConfig>();
            if (config is not null)
            {
                layoutConfig = config;
            }
        }
        catch (Exception exception)
        {
            api.Logger.Warning("Liber Terra book pile layout failed to load: {0}", exception.Message);
        }
    }

    public void SetLayoutMode(BookPileLayoutMode mode)
    {
        if (layoutMode == mode)
        {
            return;
        }

        layoutMode = mode;
        RegenCollision();
        MarkMeshesDirty();
        MarkDirty(true);
        Api?.World.BlockAccessor.MarkBlockDirty(Pos);
    }

    /// <summary>Empty-handed layout change, sent by <see cref="BookPileLayoutHotkey"/>.</summary>
    public const int PacketIdSetLayout = 5001;

    public override void OnReceivedClientPacket(IPlayer fromPlayer, int packetid, byte[] data)
    {
        if (packetid != PacketIdSetLayout)
        {
            base.OnReceivedClientPacket(fromPlayer, packetid, data);
            return;
        }

        if (data is not { Length: >= 4 }
            || !Api.World.Claims.TryAccess(fromPlayer, Pos, EnumBlockAccessFlags.BuildOrBreak))
        {
            // Bounce our real state back, so the sender's optimistic change does not stick.
            MarkDirty(true, fromPlayer);
            return;
        }

        SetLayoutMode(BookPileUtil.ClampLayoutMode(BitConverter.ToInt32(data, 0)));
    }

    public void MarkClientsideFirstPlacement()
    {
        clientsideFirstPlacement = true;
    }

    public bool OnPlayerInteract(IPlayer byPlayer, BlockSelection blockSel)
    {
        var hotbar = byPlayer.InventoryManager.ActiveHotbarSlot;
        // ShiftKey is the mouse modifier; Sneak is the crouch motion. Ground storage reads the
        // same flag here, and reading the other one desyncs put/take from the aim the click starts.
        var sneaking = byPlayer.Entity.Controls.ShiftKey;

        if (sneaking && !BookPileUtil.CanFillPile(hotbar.Itemstack) && TryStartProcessing(byPlayer, blockSel))
        {
            return true;
        }

        bool ok;
        if (sneaking && !hotbar.Empty && BookPileUtil.CanFillPile(hotbar.Itemstack))
        {
            ok = TryPut(byPlayer);
        }
        else if (!sneaking)
        {
            ok = TryTake(byPlayer);
        }
        else
        {
            ok = false;
        }

        if (ok)
        {
            RegenCollision();
            MarkDirty(true);
            if (inventory.Empty && !clientsideFirstPlacement)
            {
                Api.World.BlockAccessor.SetBlock(0, Pos);
                Api.World.BlockAccessor.TriggerNeighbourBlockUpdate(Pos);
            }
        }

        return ok;
    }

    /// <summary>
    /// Ground processing: Some Disassembly Required puts vanilla's GroundStoredProcessable on books,
    /// and the pile offers its top book to it. Only the recipe is read off the behavior. Its own
    /// handlers take different parameters on 1.22 and 1.23, and on 1.23 they turn away anything but
    /// vanilla ground storage.
    /// </summary>
    private bool TryStartProcessing(IPlayer byPlayer, BlockSelection blockSel)
    {
        processingSlot = null;
        processingBook = null;

        var slot = LastFilledSlot();
        if (GetProcessable(slot) is not { } recipe || !HasTool(byPlayer, recipe))
        {
            return false;
        }

        processingSlot = slot;
        processingBook = slot!.Itemstack!.Collectible;
        PlayProcessingSound(recipe.ProcessingSound, byPlayer, blockSel);

        // Vanilla clears this on mouse-up; until then BlockBookPile ignores the held button, so one
        // click never runs on into the next book.
        if (Api.Side == EnumAppSide.Client)
        {
            BlockGroundStorage.IsUsingContainedBlock = true;
        }

        return true;
    }

    public bool OnProcessingStep(float secondsUsed, IPlayer byPlayer, BlockSelection blockSel)
    {
        if (ActiveProcessable() is not { } recipe
            || !HasTool(byPlayer, recipe)
            || !byPlayer.Entity.Controls.ShiftKey)
        {
            return false;
        }

        if (Api.Side == EnumAppSide.Client && recipe.ProcessingAnimationCode is { } animation)
        {
            byPlayer.Entity.StartAnimation(animation);
        }

        if (Api.World.Rand.NextDouble() < 0.05)
        {
            PlayProcessingSound(recipe.ProcessingSound, byPlayer, blockSel);
        }

        return secondsUsed < recipe.ProcessTime;
    }

    public void OnProcessingStop(float secondsUsed, IPlayer byPlayer, BlockSelection blockSel)
    {
        var slot = processingSlot;
        var recipe = ActiveProcessable();
        EndProcessing(byPlayer);

        // The same small allowance vanilla makes for the client and server clocks disagreeing.
        if (Api.Side != EnumAppSide.Server
            || slot is null
            || recipe is null
            || !HasTool(byPlayer, recipe)
            || secondsUsed <= recipe.ProcessTime - 0.05f)
        {
            return;
        }

        slot.Itemstack = null;
        slot.MarkDirty();

        foreach (var output in recipe.ProcessedStacks ?? [])
        {
            GiveOrDrop(output.GetNextItemStack(1f), byPlayer);
        }

        // Ground storage leaves this one where the book lay. A pile holds only books.
        GiveOrDrop(recipe.RemainingItem?.ResolvedItemstack?.Clone(), byPlayer);

        if (recipe.Tool.HasValue)
        {
            var hotbar = byPlayer.InventoryManager.ActiveHotbarSlot;
            var wear = JsonObject.FromJson(recipe.propertiesAtString)["toolDurabilityCost"].AsInt(1);
            hotbar.Itemstack?.Collectible.DamageItem(Api.World, byPlayer.Entity, hotbar, wear);
        }

        PlayProcessingSound(recipe.CompletionSound ?? recipe.ProcessingSound, byPlayer, blockSel);
        Api.World.Logger.Audit(
            "{0} Processed a book from Liber Terra book pile at {1}.",
            byPlayer.PlayerName,
            Pos);

        RegenCollision();
        MarkDirty(true);
        if (inventory.Empty)
        {
            Api.World.BlockAccessor.SetBlock(0, Pos);
            Api.World.BlockAccessor.TriggerNeighbourBlockUpdate(Pos);
        }
    }

    public void OnProcessingCancel(IPlayer byPlayer)
    {
        EndProcessing(byPlayer);
    }

    /// <summary>Null once the book has been taken, or swapped for another, under the player's hands.</summary>
    private CollectibleBehaviorGroundStoredProcessable? ActiveProcessable()
    {
        return processingBook is not null && processingSlot?.Itemstack?.Collectible == processingBook
            ? GetProcessable(processingSlot)
            : null;
    }

    /// <summary>Recipes tied to a surface are left out: a book in a pile rests on other books.</summary>
    private static CollectibleBehaviorGroundStoredProcessable? GetProcessable(ItemSlot? slot)
    {
        return slot?.Itemstack?.Collectible.GetBehavior<CollectibleBehaviorGroundStoredProcessable>() is
            { RequiredSurfaceMaterials: null } recipe
            && (recipe.ProcessedStacks is not null || recipe.RemainingItem is not null)
                ? recipe
                : null;
    }

    private static bool HasTool(IPlayer byPlayer, CollectibleBehaviorGroundStoredProcessable recipe)
    {
        return !recipe.Tool.HasValue || byPlayer.InventoryManager.ActiveTool == recipe.Tool;
    }

    private void EndProcessing(IPlayer byPlayer)
    {
        if (processingBook?.GetBehavior<CollectibleBehaviorGroundStoredProcessable>()?.ProcessingAnimationCode is { } code)
        {
            byPlayer.Entity.StopAnimation(code);
        }

        processingSlot = null;
        processingBook = null;
    }

    private void GiveOrDrop(ItemStack? stack, IPlayer byPlayer)
    {
        if (stack is not null && !byPlayer.InventoryManager.TryGiveItemstack(stack, true))
        {
            Api.World.SpawnItemEntity(stack, Pos.ToVec3d().Add(0.5, 0.5, 0.5));
        }
    }

    private void PlayProcessingSound(AssetLocation? sound, IPlayer byPlayer, BlockSelection blockSel)
    {
        if (sound is not null)
        {
            Api.World.PlaySoundAt(
                sound, blockSel.Position.X + 0.5, blockSel.Position.InternalY, blockSel.Position.Z + 0.5, byPlayer);
        }
    }

    public WorldInteraction[] GetProcessingHelp()
    {
        if (GetProcessable(LastFilledSlot()) is not { } recipe)
        {
            return [];
        }

        return
        [
            new WorldInteraction
            {
                ActionLangCode = JsonObject.FromJson(recipe.propertiesAtString)["interactionHelpCode"]
                    .AsString("blockhelp-processable-process"),
                MouseButton = EnumMouseButton.Right,
                HotKeyCode = "shift",
                Itemstacks = recipe.Tool is { } tool ? ObjectCacheUtil.GetToolStacks(Api, tool) : null
            }
        ];
    }

    public bool TryPut(IPlayer byPlayer)
    {
        var hotbar = byPlayer.InventoryManager.ActiveHotbarSlot;
        if (hotbar.Empty || BookCount >= BookPileUtil.Capacity)
        {
            return false;
        }

        var bulk = byPlayer.Entity.Controls.CtrlKey;
        var maxTake = bulk ? BookPileUtil.BulkTransferQuantity : BookPileUtil.TransferQuantity;
        maxTake = Math.Min(maxTake, BookPileUtil.Capacity - BookCount);

        // One book at a time, debiting the hand only once its slot has taken the book. Nothing can
        // then come out of a held stack and find nowhere to go, whatever the free slot count says.
        var placed = 0;
        while (placed < maxTake)
        {
            var empty = FirstEmptySlot();
            if (empty is null)
            {
                break;
            }

            var remaining = BookPileUtil.TakeBooksFromHeld(Api, hotbar, 1, out var taken);
            if (taken.Count == 0)
            {
                break;
            }

            hotbar.Itemstack = remaining;
            empty.Itemstack = taken[0];
            empty.MarkDirty();
            placed++;
        }

        if (placed == 0)
        {
            return false;
        }

        hotbar.MarkDirty();

        Api.World.PlaySoundAt(
            BookPileUtil.PlaceSound.Clone().WithPathPrefixOnce("sounds/"),
            Pos.X + 0.5,
            Pos.InternalY,
            Pos.Z + 0.5,
            byPlayer,
            0.9f + (float)Api.World.Rand.NextDouble() * 0.2f,
            16);

        (byPlayer as IClientPlayer)?.TriggerFpAnimation(EnumHandInteract.HeldItemInteract);
        Api.World.Logger.Audit(
            "{0} Put {1} book(s) into Liber Terra book pile at {2}.",
            byPlayer.PlayerName,
            placed,
            Pos);

        return true;
    }

    public bool TryTake(IPlayer byPlayer)
    {
        if (BookCount == 0)
        {
            return false;
        }

        var bulk = byPlayer.Entity.Controls.CtrlKey;
        var takeCount = bulk ? BookPileUtil.BulkTransferQuantity : BookPileUtil.TransferQuantity;
        takeCount = Math.Min(takeCount, BookCount);

        var taken = new List<ItemStack>(takeCount);
        for (var i = 0; i < takeCount; i++)
        {
            var slot = LastFilledSlot();
            if (slot is null)
            {
                break;
            }

            taken.Add(slot.TakeOut(1)!);
            slot.MarkDirty();
        }

        if (taken.Count == 0)
        {
            return false;
        }

        foreach (var book in taken)
        {
            if (!byPlayer.InventoryManager.TryGiveItemstack(book, true))
            {
                Api.World.SpawnItemEntity(book, Pos.ToVec3d().Add(0.5, 0.5, 0.5));
            }
        }

        Api.World.PlaySoundAt(
            BookPileUtil.PlaceSound.Clone().WithPathPrefixOnce("sounds/"),
            Pos.X + 0.5,
            Pos.InternalY,
            Pos.Z + 0.5,
            byPlayer,
            0.9f + (float)Api.World.Rand.NextDouble() * 0.2f,
            16);

        (byPlayer as IClientPlayer)?.TriggerFpAnimation(EnumHandInteract.HeldItemInteract);
        Api.World.Logger.Audit(
            "{0} Took {1} book(s) from Liber Terra book pile at {2}.",
            byPlayer.PlayerName,
            taken.Count,
            Pos);

        return true;
    }

    private ItemSlot? FirstEmptySlot()
    {
        foreach (var slot in inventory)
        {
            if (slot.Empty)
            {
                return slot;
            }
        }

        return null;
    }

    private ItemSlot? LastFilledSlot()
    {
        for (var i = inventory.Count - 1; i >= 0; i--)
        {
            if (!inventory[i].Empty)
            {
                return inventory[i];
            }
        }

        return null;
    }

    /// <summary>
    /// Replaces a vanilla decorative book prop with the actual books it depicted. The old clutter
    /// transform is retained so rows on shelves and rotated ruin piles stay where the schematic put
    /// them. This is intentionally an initialization path rather than a player transfer: nothing is
    /// removed from a hand, no placement sound plays, and every generated book is persisted at once.
    /// </summary>
    public void PopulateFromClutter(
        IReadOnlyList<ItemStack> books,
        BookPileLayoutMode mode,
        float rotationX,
        float rotationY,
        float rotationZ,
        float offsetX,
        float offsetY,
        float offsetZ)
    {
        for (var i = 0; i < inventory.Count; i++)
        {
            inventory[i].Itemstack = i < books.Count ? books[i].Clone() : null;
            inventory[i].MarkDirty();
        }

        layoutMode = mode;
        sourceRotationX = rotationX;
        sourceRotationY = rotationY;
        sourceRotationZ = rotationZ;
        sourceOffsetX = offsetX;
        sourceOffsetY = offsetY;
        sourceOffsetZ = offsetZ;

        RegenCollision();
        MarkMeshesDirty();
        MarkDirty(true);
        Api.World.BlockAccessor.MarkBlockDirty(Pos);
    }

    public void RegenCollision()
    {
        var box = BookPileUtil.CollisionForCount(layoutConfig.ForMode(layoutMode), Math.Max(1, BookCount));
        box.Y2 = Math.Clamp(box.Y2 + sourceOffsetY, 0.125f, 1f);
        colBoxes = [box];
    }

    protected override float[][] genTransformationMatrices()
    {
        var layout = layoutConfig.ForMode(layoutMode);
        var matrices = new float[BookPileUtil.Capacity][];
        for (var i = 0; i < BookPileUtil.Capacity; i++)
        {
            var pose = i < layout.Length ? layout[i] : new BookPileSlotTransform { X = 0.5f, Y = i * 0.05f, Z = 0.5f };
            matrices[i] = new Matrixf()
                .Translate(0.5f + sourceOffsetX, 0.5f + sourceOffsetY, 0.5f + sourceOffsetZ)
                .RotateX(sourceRotationX)
                .RotateY(sourceRotationY)
                .RotateZ(sourceRotationZ)
                .Translate(-0.5f, -0.5f, -0.5f)
                .Translate(pose.X, pose.Y, pose.Z)
                .RotateYDeg(pose.YawDeg)
                .RotateXDeg(pose.PitchDeg)
                .RotateZDeg(pose.RollDeg)
                .Translate(-0.5f, 0, -0.5f)
                .Values;
        }

        return matrices;
    }

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        tree.SetInt("layoutMode", (int)layoutMode);
        tree.SetFloat("sourceRotationX", sourceRotationX);
        tree.SetFloat("sourceRotationY", sourceRotationY);
        tree.SetFloat("sourceRotationZ", sourceRotationZ);
        tree.SetFloat("sourceOffsetX", sourceOffsetX);
        tree.SetFloat("sourceOffsetY", sourceOffsetY);
        tree.SetFloat("sourceOffsetZ", sourceOffsetZ);
    }

    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldForResolving)
    {
        base.FromTreeAttributes(tree, worldForResolving);
        clientsideFirstPlacement = false;
        layoutMode = BookPileUtil.ClampLayoutMode(tree.GetInt("layoutMode", (int)BookPileLayoutMode.Messy));
        sourceRotationX = tree.GetFloat("sourceRotationX");
        sourceRotationY = tree.GetFloat("sourceRotationY");
        sourceRotationZ = tree.GetFloat("sourceRotationZ");
        sourceOffsetX = tree.GetFloat("sourceOffsetX");
        sourceOffsetY = tree.GetFloat("sourceOffsetY");
        sourceOffsetZ = tree.GetFloat("sourceOffsetZ");
        RegenCollision();
        RedrawAfterReceivingTreeAttributes(worldForResolving);
    }

    /// <summary>Distinct titles listed before the "and N more" line folds the rest away.</summary>
    private const int MaxListedTitles = 5;

    public override void GetBlockInfo(IPlayer forPlayer, StringBuilder dsc)
    {
        base.GetBlockInfo(forPlayer, dsc);
        dsc.AppendLine(Lang.Get("liberterra:blockinfo-bookpile-count", BookCount, BookPileUtil.Capacity));
        dsc.AppendLine(Lang.Get(
            "liberterra:blockinfo-bookpile-layout-" + layoutMode.ToString().ToLowerInvariant()));

        if (BookCount == 0)
        {
            return;
        }

        if ((Api as ICoreClientAPI)?.Settings.Bool["extendedDebugInfo"] == true)
        {
            AppendSlotDetail(dsc);
            return;
        }

        AppendTitleSummary(dsc);
    }

    /// <summary>
    /// Newest first, since that is the order books come back off the pile, with repeats folded
    /// into a count so a pile of sixteen duplicates does not bury the HUD.
    /// </summary>
    private void AppendTitleSummary(StringBuilder dsc)
    {
        var counts = new Dictionary<string, int>();
        var order = new List<string>();

        for (var i = inventory.Count - 1; i >= 0; i--)
        {
            if (inventory[i].Empty)
            {
                continue;
            }

            var name = inventory[i].Itemstack!.GetName();
            if (counts.TryGetValue(name, out var seen))
            {
                counts[name] = seen + 1;
                continue;
            }

            counts[name] = 1;
            order.Add(name);
        }

        var accounted = 0;
        for (var i = 0; i < order.Count && i < MaxListedTitles; i++)
        {
            var name = order[i];
            var count = counts[name];
            dsc.AppendLine(count > 1 ? $"• {name} ×{count}" : "• " + name);
            accounted += count;
        }

        if (BookCount > accounted)
        {
            dsc.AppendLine(Lang.Get("liberterra:blockinfo-bookpile-more", BookCount - accounted));
        }
    }

    /// <summary>
    /// Extended debug info: every book against its layout slot, so a pose in
    /// config/bookpile-layout.json can be matched to the book actually sitting there.
    /// </summary>
    private void AppendSlotDetail(StringBuilder dsc)
    {
        dsc.AppendLine(Lang.Get("liberterra:blockinfo-bookpile-slots"));

        var layout = layoutConfig.ForMode(layoutMode);
        for (var i = 0; i < inventory.Count; i++)
        {
            if (inventory[i].Empty)
            {
                continue;
            }

            var stack = inventory[i].Itemstack!;
            var height = i < layout.Length ? layout[i].Y.ToString("0.###") : "?";
            dsc.AppendLine($"  [{i,2}] y={height,-6} {stack.GetName()}  ({stack.Collectible.Code})");
        }

        dsc.AppendLine(Lang.Get("liberterra:blockinfo-bookpile-height", colBoxes[0].Y2.ToString("0.###")));
    }

    public ItemStack[] GetContentStacks()
    {
        var stacks = new List<ItemStack>(BookCount);
        foreach (var slot in inventory)
        {
            if (!slot.Empty)
            {
                stacks.Add(slot.Itemstack!.Clone());
            }
        }

        return stacks.ToArray();
    }
}
