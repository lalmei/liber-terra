# Liber Terra FPS monitor

This optional client mod measures the whole game in Vintage Story 1.23.0-pre.5. It has no server component and can run without Liber Terra for comparison. It adds no blocks, items or world data.

## Compare the same scene

Install Liber Terra 0.7.3 and LiberTerraPerf 0.2.0 together in the preview client. The display commands need both ZIPs. Basic FPS logging works with just the monitor.

1. Wait for chunks to load. Face a stocked shelf, close the inventory, and run `.ltperf compare`.
2. Keep still for about 30 seconds of unpaused play. Each phase allows five seconds for meshes to rebuild before collecting ten seconds of frames. The monitor measures books visible first and hidden second, then restores your previous setting.
3. Read the result in chat. Positive FPS change means the scene ran faster with books hidden. Repeat the run if the camera, resolution or book count changed, or the room was still loading.
4. Compare the per-phase lines in `Logs/client-main.log` by searching for `Liber Terra FPS (10s)` and `Liber Terra comparison`.

Use `.ltperf books off` and `.ltperf books on` for manual testing. The switch affects shelf and pile book meshes on your client. It leaves the frames, interactions, inventories, loose items and other players alone. Rejoining starts with books visible. A manual switch ends any comparison. Use `.ltperf reset` to cancel and restore the previous setting, or `.ltperf` to check status.

Each line covers ten seconds of active frame intervals. FPS uses elapsed time between render callbacks. The p95 and p99 frame times round up to whole milliseconds. A high p99 indicates occasional slow frames even if the average FPS is good. The monitor skips paused frames and counts gaps over one second separately because loading or switching windows can interrupt play.

The resolution and counts are snapshots at the end of each interval. The monitor checks loaded Liber Terra shelf and pile inventories within 24 blocks, including empty containers and books behind the player. Counts describe nearby content, not visibility or time spent rendering it. A slowdown needs a repeatable comparison before attributing it to a mod. Use a disposable copy of a world for tests that remove content mods.

## Build separately

From the repository root, with the .NET 10 SDK and `VINTAGE_STORY` pointing to the preview app or DLL directory, run

```sh
make package-perf
```

Copy `dist/LiberTerraPerf-0.2.0.zip` into the test profile's Mods directory before starting the game. Remove the older monitor ZIP when upgrading. The main Liber Terra release does not include the monitor.
