using System.Diagnostics;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace LiberTerraPerf;

public sealed class MonitorSystem : ModSystem
{
    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Client;

    public override void StartClientSide(ICoreClientAPI api)
    {
        var monitor = new FrameMonitor(api);
        api.Event.RegisterRenderer(monitor, EnumRenderStage.Before, "LiberTerraPerf");
        api.ChatCommands.Create("ltperf")
            .WithDescription("Show frame times and nearby book counts.")
            .HandleWith(_ => TextCommandResult.Success(monitor.Status))
            .BeginSubCommand("books")
                .WithDescription("Show or hide shelf and pile books locally.")
                .WithArgs(api.ChatCommands.Parsers.Word("on|off"))
                .HandleWith(args => monitor.Books(args[0]?.ToString()?.ToLowerInvariant()))
            .EndSubCommand()
            .BeginSubCommand("compare")
                .WithDescription("Compare visible and hidden books over 30 seconds. Stand still.")
                .HandleWith(_ => monitor.Compare())
            .EndSubCommand()
            .BeginSubCommand("reset")
                .WithDescription("Cancel a comparison and start a fresh sample.")
                .HandleWith(_ => monitor.Reset())
            .EndSubCommand();
    }
}

internal sealed class FrameMonitor(ICoreClientAPI api) : IRenderer
{
    private const int Radius = NearbyBooks.Radius;
    private const string Waiting = "Waiting for ten seconds of play.";
    private const string Missing = "Book controls require Liber Terra 0.7.3 or newer.";
    private readonly FrameWindow window = new();
    private long previous;
    private double settleMs;
    private bool visible = true;
    private bool retryRefresh;
    private Comparison? comparison;
    private string lastReport = Waiting;
    public string Status => comparison == null ? lastReport
        : $"Comparing books {Mode}. Keep the camera still. Use .ltperf reset to cancel.";
    private string Mode => visible ? "on" : "off";
    public double RenderOrder => 0;
    public int RenderRange => 0;

    private Action<bool>? Control =>
        api.ObjectCache.TryGetValue("liberterra:set-books-visible-v1", out var control) ? control as Action<bool> : null;

    public TextCommandResult Books(string? mode)
    {
        if (mode is not ("on" or "off")) return TextCommandResult.Error("Use .ltperf books on or .ltperf books off");
        if (Control is null) return TextCommandResult.Error(Missing);
        comparison = null;
        return SetVisibility(mode == "on")
            ? TextCommandResult.Success($"Shelf and pile books {Mode}. Inventories unchanged.")
            : TextCommandResult.Error("Could not refresh all book displays. See the client log.");
    }

    private View CurrentView()
    {
        var pos = api.World.Player.Entity.Pos;
        return new View(pos.X, pos.Y, pos.Z, pos.Yaw, pos.Pitch, pos.Dimension, api.Render.FrameWidth, api.Render.FrameHeight);
    }

    public TextCommandResult Compare()
    {
        if (comparison != null) return TextCommandResult.Error(Status);
        if (Control is null) return TextCommandResult.Error(Missing);
        if (api.World.Player?.Entity == null) return TextCommandResult.Error("Enter a world first.");
        comparison = new Comparison(visible, CurrentView());
        if (!SetVisibility(true)) return TextCommandResult.Error(Abort());
        return TextCommandResult.Success("Keep still for 30 seconds. Measuring books on, then off. Use .ltperf reset to cancel.");
    }

    public TextCommandResult Reset()
    {
        if (comparison is { } active)
        {
            comparison = null;
            if (!SetVisibility(active.OriginalVisibility))
                return TextCommandResult.Error("Could not restore all displays. Use .ltperf books on to retry.");
        }
        else StartWindow(0);
        api.Logger.Notification("Liber Terra FPS sample reset");
        return TextCommandResult.Success($"Sample reset. Books {Mode}.");
    }

    private string Abort()
    {
        var restored = Reset();
        return "Comparison stopped. " + restored.StatusMessage;
    }

    // Already drawn books are part of chunk meshes. Queue one rebuild per affected
    // loaded chunk, including distant ones, without changing any blocks or slots.
    private bool SetVisibility(bool show)
    {
        var control = Control;
        if (control == null) return false;
        StartWindow(5000);
        if (visible == show && !retryRefresh) return true;
        try
        {
            var world = api.World;
            var accessor = world.BlockAccessor;
            var positions = new List<BlockPos>();
            foreach (var index in world.LoadedChunkIndices)
            {
                if (accessor.GetChunk(index)?.BlockEntities is not { } entities) continue;
                foreach (var entity in entities.Values)
                {
                    if (entity is not IBlockEntityContainer container || entity.Pos == null
                        || container.InventoryClassName is not ("liberterra-clutterbookshelf" or "liberterra-bookpile")) continue;
                    positions.Add(entity.Pos.Copy());
                    break;
                }
            }
            retryRefresh = true;
            control(show);
            visible = show;
            foreach (var pos in positions) accessor.MarkBlockDirty(pos);
            retryRefresh = false;
            api.Logger.Notification("Liber Terra book display {0}, refreshing {1} chunks.", Mode, positions.Count);
            return true;
        }
        catch (Exception ex)
        {
            api.Logger.Warning("Liber Terra display refresh failed: {0}", ex);
            return false;
        }
    }

    public void OnRenderFrame(float deltaTime, EnumRenderStage stage)
    {
        if (stage != EnumRenderStage.Before) return;
        if (api.IsGamePaused || api.World.Player?.Entity is not { } player)
        {
            previous = 0;
            return;
        }
        var now = Stopwatch.GetTimestamp();
        var start = previous;
        previous = now;
        if (start == 0) return;
        var elapsed = Stopwatch.GetElapsedTime(start, now).TotalMilliseconds;
        comparison?.Observe(CurrentView());
        if (settleMs > 0)
        {
            if (elapsed <= 1000) settleMs -= elapsed;
            return;
        }
        if (!window.Add(elapsed)) return;

        string nearby;
        var books = -1;
        try
        {
            var counts = CountNearby(api.World.BlockAccessor, player.Pos.AsBlockPos);
            nearby = counts.ToString();
            books = counts.Books;
        }
        catch (Exception ex)
        {
            nearby = $"snapshot unavailable ({ex.GetType().Name})";
        }
        lastReport = $"{window.Summary()}, {api.Render.FrameWidth}x{api.Render.FrameHeight}, {nearby}, display={Mode}";
        api.Logger.Notification("Liber Terra FPS (10s): {0}", lastReport);
        if (comparison is not { } active)
        {
            window.Reset();
            return;
        }

        var result = active.FinishSample(window, books);
        if (result == null)
        {
            if (!SetVisibility(false)) api.ShowChatMessage(Abort());
            return;
        }
        comparison = null;
        if (!SetVisibility(active.OriginalVisibility)) result += " Display refresh failed. Use .ltperf books on.";
        lastReport = result;
        api.Logger.Notification("Liber Terra comparison: {0}", result);
        api.ShowChatMessage(result);
    }

    private static NearbyBooks CountNearby(IBlockAccessor accessor, BlockPos center)
    {
        var counts = new NearbyBooks(center);
        var size = GlobalConstants.ChunkSize;
        for (var x = (center.X - Radius) / size; x <= (center.X + Radius) / size; x++)
        for (var y = (center.InternalY - Radius) / size; y <= (center.InternalY + Radius) / size; y++)
        for (var z = (center.Z - Radius) / size; z <= (center.Z + Radius) / size; z++)
        {
            if (accessor.GetChunk(x, y, z)?.BlockEntities is not { } entities) continue;
            foreach (var entity in entities.Values) counts.Include(entity);
        }
        return counts;
    }

    private void StartWindow(int warmup)
    {
        previous = 0;
        lastReport = Waiting;
        settleMs = warmup;
        window.Reset();
    }

    public void Dispose()
    {
        comparison = null;
        if (!visible) Control?.Invoke(true);
        StartWindow(0);
    }
}
