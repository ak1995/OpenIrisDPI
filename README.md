<img src="https://github.com/ryan-ressmeyer/OpenIrisDPI/wiki/assets/OpenIrisDPILogo-ghwhite.svg" width="50%">

***

A digital dual Purkinje image (dDPI) eye tracking plugin for the open source eye tracking framework, [OpenIris](https://github.com/ocular-motor-lab/OpenIris). OpenIrisDPI was developed by Ryan Ressmeyer in the Horwitz lab at the University of Washington and Yates lab at the University of California Berkeley. It is capable of tracking the first and fourth Purkinje reflections at 500 Hz running on modern CPUs and can achieve sub-arcminute precision with proper optical configuration. Check out the [wiki](https://github.com/ryan-ressmeyer/OpenIrisDPI/wiki) for documentation on how to build and operate a dDPI system using OpenIrisDPI. Related materials can be downloaded on our [Google Drive folder](https://drive.google.com/drive/u/0/folders/1_FvEztKJajYbMAfjA-fZi6L3wr1QvoW3).

If you use OpenIrisDPI in your research, please cite our [paper](https://www.sciencedirect.com/science/article/pii/S0165027026000233?via%3Dihub).

> Ressmeyer, Ryan A., et al. "OpenIrisDPI: An open-source digital dual Purkinje image eye tracker for visual neuroscience." Journal of Neuroscience Methods (2026): 110693.

## This fork: Linux build

This is a fork of **[ryan-ressmeyer/OpenIrisDPI](https://github.com/ryan-ressmeyer/OpenIrisDPI)**. OpenIrisDPI is the
work of Ryan Ressmeyer and colleagues (Horwitz lab, University of Washington; Yates lab, UC Berkeley). All credit
for the plugin and the dDPI method goes to them; please cite their paper (above).

The `linux` branch adds only [`linux/`](linux/README.md), which builds **the unchanged plugin sources** for the Linux
port of OpenIris ([ak1995/OpenIris](https://github.com/ak1995/OpenIris), branch `ubuntu-26.04`). OpenIris itself is by
the Ocular-Motor lab at UC Berkeley; its initial Linux port is by Declan Rowley ([decrow3](https://github.com/decrow3)).
This Linux build was made by Aravind Krishna (Huk lab, UCLA), with Claude Code (Anthropic).
On the same frames, the plugin gives bit-identical P1, P4 and pupil values on Linux and in the current original
OpenIris on Windows ([equivalence results](https://github.com/ak1995/OpenIris/blob/equivalence/equivalence/README.md)).
The license is unchanged (GPL-3.0).

<img src="https://github.com/ryan-ressmeyer/OpenIrisDPI/wiki/assets/OpenIrisSimulation-ohDPI.png" width="100%">
