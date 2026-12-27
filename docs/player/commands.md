# Liber Terra Commands

| Command | Description |
| ------- | ----------- |
| `/liberterra list` | List volumes |
| `/liberterra give <code>` | Give a complete volume (e.g. `beowulf`, `songofroland-vol1`) |
| `/liberterra giveall <baseCode>` | Give every volume of a work (e.g. `songofroland`) |

## Optional FPS monitor

On Vintage Story 1.23.0-pre.5, install Liber Terra 0.7.3 and the separate LiberTerraPerf 0.2.0 client ZIP. These commands start with a dot.

| Command | Effect |
| --- | --- |
| `.ltperf` | Show the latest sample or comparison status. |
| `.ltperf books off` | Temporarily hide shelf and pile books on your client. The frames, collision and inventory slots remain. |
| `.ltperf books on` | Show the books again. |
| `.ltperf compare` | Measure ten seconds with books visible and ten with them hidden, allowing five seconds to settle before each measurement. Restore the starting setting. |
| `.ltperf reset` | Cancel a comparison and restart sampling. |

Face a loaded shelf and keep still until the report appears in chat. A positive change means FPS rose with books hidden. The test measures drawing the books in this scene. The mod still loads and manages the inventories in both modes.
