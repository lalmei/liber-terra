using System.Diagnostics;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Config;

namespace LiberTerraPerf;

public sealed class MonitorSystem : ModSystem
{
    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Client;

    public override void StartClientSide(ICoreClientAPI api)
    {
        var monitor = new FrameMonitor(api);
        api.Event.RegisterRenderer(monitor, EnumRenderStage.Before, "LiberTerraPerf");
        api.ChatCommands.Create("ltperf")
            .WithDescription("Show the last ten seconds of FPS and nearby book counts.")
            .HandleWith(_ => TextCommandResult.Success(monitor.LastReport))
            .BeginSubCommand("reset")
                .WithDescription("Start a fresh ten-second sample.")
                .HandleWith(_ =>
                {
                    monitor.Reset();
                    api.Logger.Notification("Liber Terra FPS sample reset");
                    return TextCommandResult.Success("Started a fresh sample. Use .ltperf in ten seconds.");
                })
            .EndSubCommand();
    }
}

internal sealed class FrameMonitor(ICoreClientAPI api) : IRenderer
{
    private const int Radius = NearbyBooks.Radius;
    private readonly FrameWindow window = new();
    private long previous;
    private const string Waiting = "Waiting for ten seconds of play.";
    public string LastReport { get; private set; } = Waiting;
    public double RenderOrder => 0;
    public int RenderRange => 0;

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
        if (start == 0 || !window.Add(Stopwatch.GetElapsedTime(start, now).TotalMilliseconds)) return;

        // A chunk may be unloaded during the snapshot. Never interrupt rendering for diagnostics.
        string nearby;
        try
        {
            nearby = CountNearby(api.World.BlockAccessor, player.Pos.AsBlockPos);
        }
        catch (Exception ex)
        {
            nearby = $"snapshot unavailable ({ex.GetType().Name})";
        }
        LastReport = $"{window.Summary()}, {api.Render.FrameWidth}x{api.Render.FrameHeight}, {nearby}";
        window.Reset();
        api.Logger.Notification("Liber Terra FPS (10s): {0}", LastReport);
    }

    // Sample only loaded block entities at the end of a window. No block scans or chunk loads.
    private static string CountNearby(IBlockAccessor accessor, BlockPos center)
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
        return counts.ToString();
    }

    public void Reset()
    {
        previous = 0;
        LastReport = Waiting;
        window.Reset();
    }

    public void Dispose() => Reset();
}
