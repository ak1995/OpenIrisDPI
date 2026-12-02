# OpenIrisDPI on Linux

OpenIrisDPI is by Ryan Ressmeyer et al. ([ryan-ressmeyer/OpenIrisDPI](https://github.com/ryan-ressmeyer/OpenIrisDPI);
Ressmeyer et al., J Neurosci Methods 2026; cite that paper). OpenIris is by the Ocular-Motor lab at UC Berkeley
([ocular-motor-lab/OpenIris](https://github.com/ocular-motor-lab/OpenIris)), and its initial Linux port is by Declan
Rowley ([decrow3](https://github.com/decrow3)). This folder was added by Aravind Krishna (Huk lab, UCLA), with Claude
Code (Anthropic).

Builds the unchanged plugin sources (`../OpenIrisDPI/*.cs`) for the Linux port of OpenIris
([ak1995/OpenIris](https://github.com/ak1995/OpenIris), branch `ubuntu-26.04`: .NET 10, EmguCV 4.12, browser
interface). The Windows project (`../OpenIrisDPI/OpenIrisDPI.csproj`) is untouched.

```bash
# OpenIris next to this repo: ~/Documents/OpenIris and ~/Documents/OpenIrisDPI
dotnet build linux/OpenIrisDPI.csproj          # -> OpenIris/bin/net10.0/x64/Debug/Plugins/OpenIrisDPI.dll
```

Restart OpenIris; **DPI** is then in the list of tracking pipelines (settings, Tracking). Its sliders (pupil
threshold, pupil search radius, CR threshold, CR ROI radius, P4 ROI radius) are in the web page. P1 is reported as
corneal reflection 1 and P4 as corneal reflection 4 (MarmoV6 `eyetrack_OpenIris_pnet`, `gaze = 'p4p1'`).

`LinuxShims.cs` covers the only differences: two unused `using` namespaces and EmguCV's rename of `ElementShape`
to `MorphShapes`.

## Check without a camera or an eye

```bash
dotnet build linux/check/OpenIrisDPICheck.csproj
cd ../OpenIris && dotnet bin/net10.0/x64/Debug/OpenIrisDPICheck.dll [debug.png|-] [P4 peak above the pupil, default 40]
```

Loads the plugin the way OpenIris does and runs it on 2000 synthetic 720 x 540 frames (moving pupil, saturated
P1 12 px across, dim Gaussian P4 inside the pupil) with known positions. Results, 2026-12-01 (i9-12900K):

| P4 peak above the pupil | P4 found | P4 error (mean / max) |
| --- | --- | --- |
| +20 grey levels | 0 % | – |
| +25 | 69 % | 0.17 / 0.45 px |
| +30 | 100 % | 0.12 / 0.41 px |
| +40 | 100 % | 0.08 / 0.27 px |
| +100 | 100 % | 0.03 / 0.10 px |

P1: 100 %, 0.03 px mean error. Pupil: 0.26 px. **0.43 ms per frame** (median; 99 % 0.53 ms): 500 Hz needs < 2 ms.

What this says for a real setup:
- P4 is found when its peak is ~15 grey levels or more above the **pupil threshold** (default 30): the plugin
  thresholds P4 with the pupil threshold. Set the pupil threshold just above the pupil's own grey level.
- P1 must be at least `P1MinDiameter` (5 px) across above the CR threshold (245): a small or unsaturated P1
  counts as not found, and then P4 is reported as not found too.
- The plugin blanks a square of ±`P1RoiRadius` (40 px) around P1 before it looks for P4: arrange the
  illuminator so P4 stays outside it.
