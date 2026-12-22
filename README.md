<div align="center">

# Relab

**Skip the wait at the KSP laboratory and send science from ship to ship.**

Kerbal Space Program 1.12.5 · English and Portuguese

<img src="docs/lab.gif" width="800" alt="Converting experiments to data and warping in the Lab tab">

</div>

## Lab

Pick a goal. Relab warps time, sends the science when the lab is full and goes on until the goal is met.

| Goal | What it does |
|---|---|
| **Until full** | Stops when the lab is full |
| **Half the data** | Processes half of the data |
| **Optimized** | Gets 85% of the science in less than a third of the time |
| **All the data** | Processes all the data |


<div align="center">
<img src="docs/lab-panel.gif" width="800" alt="The laboratory panel, with processed data and science">
<img src="docs/science.gif" width="760" alt="Science being transmitted">
</div>

## Relay

Send experiments from one ship to another through your satellites.

<div align="center">
<img src="docs/relay.gif" width="800" alt="Sending an experiment from the Mun to Kerbin through a satellite">
</div>

1. Choose the destination. From the Space Center or the Tracking Station, choose the sender too.
2. Keep the suggested route, or click satellites on the map to change it.
3. Select the experiments to send, or select none to send them all.

<div align="center">
<img src="docs/routes.gif" width="800" alt="Changing the route on the map">
<img src="docs/experiments.png" width="450" alt="The experiment list">
</div>

- More satellites add up to three paths, limited by the sender's antenna.
- The slowest link sets the speed.
- The signal decides how much arrives: at 85%, the destination gets 85% of the data and science. You see both values before sending.
- Sending only runs at 1x. It stops after 3 seconds without power, signal or antenna.
- An experiment leaves the sender only after it has fully arrived.

## Right-click menu

- **Laboratory:** the warp goals with their times, stop warp, and shortcuts to both tabs.
- **Sample Analyzer:** open the Relay tab and stop sending.

## Sample Analyzer

A jar of goo does not travel by radio. Put this part on the sending vessel and Relab studies each sample before sending it, using a little time and power.

<div align="center">
<img src="docs/analyzer.png" width="800" alt="The two Sample Analyzer parts: one that stacks and one for the side of a ship, both with a sample carousel and a screen">
</div>

There are two of them, and one is enough: a 1.25 m part that goes in the stack and also stores experiments, and a small one that bolts to the side of the ship.

Without the part, at most this much arrives, even at 100% signal:

| Experiment | Arrives |
|---|---|
| Crew and EVA reports | 100% |
| Magnetometer, atmosphere analysis | 60% |
| Temperature, pressure | 50% |
| Seismic | 45% |
| Gravity, infrared telescope | 40% |
| Materials Study | 35% |
| Mystery Goo | 30% |
| Surface sample | 25% |

- It is unlocked with **Scanning Tech**, one step after the laboratory.
- These are the game's own transmission values. Relab shows them before you send.
- To send everything without the part, turn the rule off in the difficulty settings, under **Relab**.

## Manual

The same three pages are in the game, in the KSPedia, under **Relab**.

<div align="center">
<img src="docs/manual.gif" width="800" alt="The three pages of the manual: sending experiments, faster research and the Sample Analyzer">
</div>

## Performance

Made to run on weak computers. With the window closed it only does a few light checks. With it open, the mod uses between 0.2 and 1.4 ms of each frame and about 65 to 80 MB of image memory (measured at 1080p on a Ryzen 7 5700X with an RTX 5060).

- On a slow computer, texts and lists refresh less often by themselves.
- On graphics cards with 2 GB or less, the map uses smaller images.

## Install

1. Install [ModuleManager](https://github.com/sarbian/ModuleManager).
2. Copy the `GameData/Relab` folder into the game's `GameData` folder.

Recommended, but not required: [Better Time Warp](https://github.com/linuxgurugamer/BetterTimeWarpContinued), for more warp speeds in the rest of the game.

## Build

```powershell
.\build.ps1 -Ksp "C:\path\to\Kerbal Space Program"
```

## License

[MIT](LICENSE). Made with AI assistance. Designed, directed and tested by JaoVl.
