# Stanley Cup

A local platform fighter for 2 to 4 players on one Windows PC. Godot 4.8 and C#.

| Folder | What's in it |
| --- | --- |
| `core` | The fight rules. No graphics, so the game and the balance simulator share them |
| `game` | Graphics, sound, camera, controls and menus |
| `data` | Every stat, hitbox, frame number, pose and key, as editable text files |
| `sim` | Plays thousands of computer matches without graphics, for balance (`scripts\balance.ps1`) |
| `tests` | Plays every move and checks its numbers |
| `docs` | What to try in each build, and the assumptions log |

Run these from this folder in PowerShell. The first downloads the exact tools (about 1.6 GB) into `tools`, and installs nothing else.

```powershell
powershell -ExecutionPolicy Bypass -File scripts\setup.ps1
powershell -ExecutionPolicy Bypass -File scripts\build.ps1
powershell -ExecutionPolicy Bypass -File scripts\selftest.ps1
```

`build.ps1` tests the rules and makes `build\StanleyCup\StanleyCup.exe`. `selftest.ps1` plays that build with simulated keys and saves screenshots in `build\shots`.

`tune.ps1` rebalances everyone from `sim\start` (about 25 minutes), and `balance.ps1` writes `docs\BALANCE.md`. Saved players, their records and the tournament are in the `saves` folder next to the .exe.

While playing, edit a file in the build's `data` folder and press F6 to reload it.

## Credits

Human heads are shaped from the base mesh and targets of [MakeHuman](https://github.com/makehumancommunity/makehuman), released under CC0 1.0 (public domain).

Bonk's main look uses "Tung Tung Tung Sahur" (https://skfb.ly/pvzUO) by Eks.Art, licensed under Creative Commons Attribution (http://creativecommons.org/licenses/by/4.0/). It was cut into parts, recoloured by vertex and given a new bat grip for this game.

## Movement data

The dances and emotes in `data/moves` were made from recordings in the CMU motion capture library. The data used in this project was obtained from mocap.cs.cmu.edu. The database was created with funding from NSF EIA-0196217.
