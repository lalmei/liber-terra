# Liber Terra FPS monitor

This optional client mod measures the whole game in Vintage Story 1.23.0-pre.5. It has no server component and can run without Liber Terra for comparison. It adds no blocks, items or world data.

## Compare two scenes

1. Leave the game window size, view distance, frame cap and other mods unchanged. Spend 30 seconds away from books with the inventory closed.
2. Travel to a room with loaded shelves, wait for chunks to settle and face the shelves for 30 seconds. Run `.ltperf reset` to start a fresh sample whenever you change scenes.
3. Turn away without moving, wait another 30 seconds, then try taking books, opening the creative catalog or holding a stack separately.
4. Use `.ltperf` to see the last completed sample. Search the profile's `Logs/client-main.log` and `Logs/Archive` for `Liber Terra FPS (10s)` to compare runs.

Each line covers ten seconds of active frame intervals. FPS uses elapsed time between render callbacks. The p95 and p99 frame times round up to whole milliseconds. A high p99 indicates occasional slow frames even if the average FPS is good. The monitor skips paused frames and counts gaps over one second separately because loading or switching windows can interrupt play.

The resolution and counts are snapshots at the end of each interval. The monitor checks loaded Liber Terra shelf and pile inventories within 24 blocks, including empty containers and books behind the player. Counts describe nearby content, not visibility or time spent rendering it. A slowdown needs a repeatable comparison before attributing it to a mod. Use a disposable copy of a world for tests that remove content mods.

## Build separately

From the repository root, with the .NET 10 SDK and `VINTAGE_STORY` pointing to the preview app or DLL directory, run

```sh
dotnet build tools/LiberTerraPerf -c Release
mkdir -p dist
zip -j dist/LiberTerraPerf-0.1.0.zip tools/LiberTerraPerf/bin/Release/net10.0/{modinfo.json,LiberTerraPerf.dll}
```

Copy the ZIP into the test profile's Mods directory before starting the game. Remove just that ZIP to stop monitoring. The normal Liber Terra release does not include this tool.
