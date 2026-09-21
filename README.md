# Volcano Princess Helper

A single-player [BepInEx](https://docs.bepinex.dev/) helper plugin for the Windows x64 Mono version of *Volcano Princess*.

## Features — v2.0.0

Press `F8` after loading or starting a game to open the helper panel. The hotkey is configurable. Both the helper and inventory windows can be dragged by their title bars and resized from the lower-right `↘` handle.

### Player editor

The panel displays the current value for each setting. Enter a target value and select **Set** to update it:

- **Resources:** money, current energy, and maximum energy. Current energy cannot exceed the configured maximum; reducing maximum energy clamps current energy when necessary.
- **Main stats:** STR, INT, EMO, and IMG.
- **Attributes:** STAMINA, MIND, and CHARISMA.
- **Other stats:** Fame, Darkness, Mood, Patience, Inspiration, and Luck.

All player-editor values must be whole numbers. Values other than maximum energy accept zero or greater; maximum energy must be at least one.

### Inventory item adder

Select **Inventory** on the helper panel to open the inventory window:

- Search the game's item catalogue by a partial item name or an exact numeric item ID.
- Browse up to 30 matching results, each showing its ID, name, quality, and category.
- Select an item to review its details, then add **1–9999** copies to the inventory.
- Added items use the game's normal item-add path and show the normal in-game notification.

### Bird Day helpers

Enable or disable these optional helpers from the panel (or BepInEx configuration file):

- **Highlight correct math answer:** prefixes the correct Bird Day math answer with a gold `★`.
- **Show gift quality:** shows each unopened Bird Day gift's quality as a compact gold `★1`–`★5` badge in the card's top-right corner. The badge hides when that gift is opened.
- **Force lucky-wheel win:** makes the wheel land on the colour selected by the player while retaining the game's normal wheel animation, win detection, and reward path.

The helper does not automatically answer Bird Day questions, reorder gifts, alter gift rewards, or bypass the lucky wheel's normal reward flow. Use the game's normal **Save** command to persist player and inventory changes.

## Requirements

- Windows x64 edition of *Volcano Princess*.
- [BepInEx 5.4.23.5 for Windows x64](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.5).

Useful official BepInEx links:

- [BepInEx documentation](https://docs.bepinex.dev/)
- [BepInEx 5 installation guide](https://docs.bepinex.dev/articles/user_guide/installation/index.html)
- [BepInEx 5.4.23.5 Windows x64 release download](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.5/BepInEx_win_x64_5.4.23.5.zip)

## Installation

1. Download and extract the BepInEx Windows x64 archive into the *Volcano Princess* game folder—the directory containing `VolcanoPrincess.exe`.
2. Start the game once, then exit it. This lets BepInEx create its standard folders and configuration files.
3. Download `VolcanoPrincessHelper-v2.0.0.zip` from this repository's **Releases** page.
4. Extract the ZIP into the game folder. Its contents install to:

   ```text
   BepInEx\plugins\VolcanoPrincessHelper\VolcanoPrincessHelper.dll
   ```

5. Start the game, load or start a save, and press `F8` to open the helper panel.

## Configuration and troubleshooting

After the plugin has loaded once, BepInEx writes its configuration to:

```text
BepInEx\config\com.volcanoprincess.helper.cfg
```

Use it to change the panel hotkey or enable the Bird Day helpers. To diagnose loading problems, inspect:

```text
BepInEx\LogOutput.log
```

The log should contain a message similar to:

```text
Volcano Princess Helper 2.0.0 loaded. Press F8 after loading a game.
```

Close the game before replacing the DLL.

## Building from source

The project targets .NET Framework 4.7.2 and `build.ps1` invokes the Visual Studio Roslyn C# compiler directly. You need Visual Studio Build Tools (or Visual Studio) and a local BepInEx 5.4.23.5 download for compilation. BepInEx and game DLLs are intentionally excluded from the repository.

1. Extract BepInEx 5.4.23.5 under `_dependencies\BepInEx` so that this file exists:

   ```text
   _dependencies\BepInEx\BepInEx\core\BepInEx.dll
   ```

2. Run the build script, passing the game directory if it is not installed in the default Steam location:

   ```powershell
   Set-Location '<repository>\VolcanoPrincessHelper'
   .\build.ps1 -Configuration Release -GameRoot 'C:\Program Files (x86)\Steam\steamapps\common\VolcanoPrincess'
   ```

3. To build and install in one step, with the game closed:

   ```powershell
   .\build.ps1 -Configuration Release -Install -GameRoot 'C:\Program Files (x86)\Steam\steamapps\common\VolcanoPrincess'
   ```

The compiled DLL is written to `bin\Release\VolcanoPrincessHelper.dll` and installed to `BepInEx\plugins\VolcanoPrincessHelper\VolcanoPrincessHelper.dll` when `-Install` is supplied.

## Technical notes

- Money changes use `DataSys.AddCoin`; energy uses `DataSys.AddEnergy`; the player editor uses the corresponding game stat APIs; items use `ItemSys.AddItem`; and the normal game save flow persists the changes.
- The Bird Day math helper runs after `FeastSys.UpdateMathQues()` after the game has selected the correct row.
- The gift-quality helper runs after `FeastSys.DefaultGiftWnd()`, reads the shuffled gifts' existing `Item.level` values, and hides its display-only badge when a gift is opened.
- The lucky-wheel helper replaces only the wheel angle's random result, preserving the game's animation, win detection, and reward logic.

## License

This project is licensed under the [MIT License](LICENSE).