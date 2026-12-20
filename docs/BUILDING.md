# Building Volcano Princess Helper

Use Windows PowerShell from the repository root. The project targets .NET Framework 4.7.2 and C# 7.3. The [build script](../build.ps1) invokes Roslyn directly and reads the source includes from the [project file](../VolcanoPrincessHelper.csproj).

1. Install Visual Studio Build Tools with the C# compiler. The script expects `C:\Program Files (x86)\Microsoft Visual Studio\18\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe`. Adjust `$compiler` if installed elsewhere.
2. Extract [BepInEx Windows x64 5.4.23.5](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.5/BepInEx_win_x64_5.4.23.5.zip) under `_dependencies\BepInEx` so `BepInEx.dll` and `0Harmony.dll` are in `_dependencies\BepInEx\BepInEx\core`.
3. Point `-GameRoot` at the folder containing `VolcanoPrincess.exe`. The build reads the game's managed assemblies directly. Do not commit local dependencies or game assemblies.

```powershell
$game = 'C:\Program Files (x86)\Steam\steamapps\common\VolcanoPrincess'
.\build.ps1 -Configuration Debug -GameRoot $game
.\build.ps1 -Configuration Release -GameRoot $game -Package
```

The output is `bin\<Configuration>\VolcanoPrincessHelper.dll`. `-Package` creates `dist\VolcanoPrincessHelper-v<PluginVersion>.zip` using the version in [Plugin.cs](../Plugin.cs). The archive contains one DLL under `BepInEx/plugins/VolcanoPrincessHelper/`. Add `-Install` to copy the compiled DLL into a BepInEx installation with the game closed.

## Code map

- `Plugin.cs` owns startup, the shortcut and the lifetime of each game session.
- `Core/` contains configuration, readiness checks and the game-facing services. Friendship adjustments use `Person.AddFavor`, not direct writes to relationship flags.
- `UI/` contains the runtime canvas, theme, shared controls, window interactions and tab views.
- `Patches/` registers Harmony hooks and guards input. The three root-level patch files implement the Bird Day assists.

## Release checks

1. Match `PluginVersion`, documentation, archive name and Git tag. Build Debug and Release against the intended Steam build.
2. Launch with only the release DLL. Check the BepInEx log for startup, warnings and patch errors.
3. On a disposable save, exercise F8, search, dragging, resizing, scale, focus, title return and save switching. Check the game does not handle clicks intended for the panel.
4. Check stat limits, inventory additions and removals, individual and filtered bulk friendship edits, letters, save/reload and all three Bird Day assists. Record any untested areas in release notes.
5. Verify the packaged DLL matches the Release build and publish the ZIP against the tagged commit.