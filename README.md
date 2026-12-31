# Quality of Life

[Polski](README.pl.md) | [Mod page](https://pikselyt.github.io/silksong-qol/)

A mod for Hollow Knight: Silksong. Small conveniences, each with its own switch in the game menu.

![Hornet on a bench after using Return to Bench](strona/img/lawka.jpg)

| Pause menu | Tool Loadouts | Map |
|---|---|---|
| ![Return to Bench in the pause menu](strona/img/pauza-en.jpg) | ![Numbers of the loadouts above the crest](strona/img/zestawy-en.jpg) | ![Threads over finished rooms and a gold diamond at a remaining item](strona/img/mapa.jpg) |

The screenshots were taken with the Polish translation on. In your game the mod uses the language of the game.

## What it does

| Option | Default | What it does |
|---|---|---|
| **Return to Bench** | On | The second item in the pause menu, right below Continue. Takes you to your last bench with the same result as quitting to the menu and loading the game: progress is saved, enemies and temporary things reset, silk starts from zero. It takes about one second instead of eight. |
| **Return Hotkey** | Off | The same without opening the menu: hold F4 for one second. |
| **Fast Dialogue** | Off | Hold the advance button to run through the whole conversation, release it to stop. It never answers a question for you. |
| **Finished Rooms on Map** | Off | Faint silk threads over rooms where everything is collected and every exit explored. |
| **Remaining Items on Map** | Off | A gold diamond at the spot where something is still lying. |
| **Tool Loadouts** | On | Three loadouts for each save, with the crest and all tools. |
| **Skip Opening Weakness** | Off | Skips the scenes in the first areas where Hornet can only walk slowly. |
| **Sprint from the Start** | Off | Sprint works before you earn the ability. |

**Possible spoilers:** the two map options change how you explore, so they are separate and off by default. The diamond gives away hiding places. The last two options change the beginning the authors planned, so leave them off on your first playthrough.

**Using loadouts:** sit on a bench and open the crest screen. Press 1, 2 or 3 to equip a loadout, hold the key to save what you are wearing. On a controller, L3 equips the next loadout and holding R3 saves to the underlined number. A tool you no longer have leaves an empty slot.

**Sprint from the Start** is seen only by Hornet. The save, the shrine and the completion percentage still know you do not have the ability, so you earn it normally, and nothing is left after you turn the option off.

## Installation

Works on Windows, with the GOG and Steam versions of the game. Close the game first.

1. Download [SilksongModsHub.exe](https://github.com/PikselYT/silksong-mods-hub/releases/latest/download/SilksongModsHub.exe), the shared installer of all [PikselYT mods](https://pikselyt.github.io/silksong-mods-hub/), and run it. It finds the game on its own.
2. Windows shows a blue window, because the file has no paid signature: *More info*, then *Run anyway*.
3. Tick **Quality of Life** and press the button.

Only this mod: download `SilksongQol-setup-<version>.exe` from the [release page](https://github.com/PikselYT/silksong-qol/releases/latest) and run it. If you prefer to see what you run, take `SilksongQol-<version>.zip`, unpack it and run `Zainstaluj.bat`. It is the same installer as a plain script.

## Updating

Open the shared installer again, or run `Aktualizuj.bat` in `BepInEx\plugins\SilksongQol` in the game folder. Settings and loadouts stay.

## Removing

Untick the mod in the shared installer, or run `Odinstaluj.bat` in `BepInEx\plugins\SilksongQol`. The settings and saved loadouts are removed too. The mod does not replace game files.

## Settings

In the game: **Mods > Quality of Life** in the main menu or **Options > Mods > Quality of Life**, also from the pause menu. Changes work at once. The first option, **Whole Mod**, turns the mod off without uninstalling it: the game then behaves as if the mod were not there, and your other settings are kept.

![Mod options in the game, here with almost everything turned on](strona/img/opcje-en.jpg)

The key of the hotkey is changed in `BepInEx\config\pikselyt.silksong.qol.cfg` (`Klawisz` in the `Lawka` section), then restart the game. Loadouts are stored in the same file, not in the game save.

The mod follows the language of the game: English, German, Spanish, French, Italian, Portuguese, Russian, Japanese, Korean, Simplified and Traditional Chinese, and Polish with the [Polish translation](https://github.com/PikselYT/silksong-po-polsku). The texts have not been checked by native speakers, so corrections are welcome.

## Other mods

Tested together with the [Polish translation](https://github.com/PikselYT/silksong-po-polsku) and [Stats](https://github.com/PikselYT/silksong-stats). They share the Mods tab, and each can be installed and removed on its own. Mods by other authors have not been tested. Conflicts are most likely with mods that change dialogue, the map, the pause menu or the crest screen.

## Limitations

* The map counts items, tools, keys, mask and spool pieces, maps and fleas. It does not count rosaries, shell shards, breakable walls, enemies, or rewards from characters, quests and shops. Threads mean "nothing is lying here any more and you have been through every exit", not "nothing will ever happen here".
* Only rooms you have visited and mapped are marked. A room without threads or diamonds has an exit you have not been through yet, or the mod cannot tell for sure.
* The mod does not know about empty secret nooks inside a room.
* The diamond does not say what is lying there. It can appear outside the outline drawn on the map.
* Return to Bench is refused when the game itself does not allow quitting: during a transition, a conversation, a scene or after death.
* A game update can break a part of the mod. The parts start separately, so the others keep working.

## Tested

31 December 2026, GOG 1.1.33502, BepInEx 5.4.23.6, Windows 11. The save after Return to Bench was compared with the save after a real quit and load, field by field. Both opening scenes were skipped with the state of a new game. Loadouts were saved and equipped with keyboard events in the running game, with a different crest and shared tools.

Not tested: a real controller, Steam, Linux, Steel Soul mode, and a whole playthrough with sprint from the start.

## Building

You need the .NET SDK and the game with BepInEx 5: `powershell -ExecutionPolicy Bypass -File build.ps1 -GameDir "game folder"`. The mod page is in `strona/`.

## Authors

* **PikselYT:** the idea, decisions about how it looks and works, testing in the game.
* **Claude (AI by Anthropic):** code, in-game texts and their translations, installer, website and automated tests in the game.

## License

The code is under the [MIT license](LICENSE). Components by other authors: [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). A fan project, not affiliated with Team Cherry. Hollow Knight: Silksong is the property of Team Cherry.
