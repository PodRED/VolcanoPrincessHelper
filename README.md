# Volcano Princess Helper

A single-player [BepInEx](https://docs.bepinex.dev/) helper plugin for the Windows x64 Mono version of *Volcano Princess*.

## Features

- Set money, current energy, maximum energy, and mood from the in-game `F8` panel.
- Mark the correct Bird Day math answer with a gold `★`.
- Show each unopened Bird Day gift's quality as a compact gold `★1`–`★5` badge in the card's top-right corner.
- Force the Bird Day lucky wheel to land on the colour selected by the player.

The helper does not auto-answer Bird Day questions, reorder gifts, alter gift rewards, or bypass the lucky wheel's normal reward path.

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
3. Download `VolcanoPrincessHelper-v1.0.0.zip` from this repository's **Releases** page.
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
Volcano Princess Helper 1.0.0 loaded. Press F8 after loading a game.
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

- Money changes use `DataSys.AddCoin`, energy uses `DataSys.AddEnergy`, mood uses `DauSys.AddMood`, and the normal game save flow persists the changes.
- The Bird Day math helper runs after `FeastSys.UpdateMathQues()` after the game has selected the correct row.
- The gift-quality helper runs after `FeastSys.DefaultGiftWnd()`, reads the shuffled gifts' existing `Item.level` values, and hides its display-only badge when a gift is opened.
- The lucky-wheel helper replaces only the wheel angle's random result, preserving the game's animation, win detection, and reward logic.

## License

This project is licensed under the [MIT License](LICENSE).