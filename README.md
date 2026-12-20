# Volcano Princess Helper

Edit player stats, manage inventory, adjust friendships and enable optional Bird Day assists in the Windows x64 Mono edition of *Volcano Princess*. This unofficial single-player plugin uses BepInEx 5.

**[Download v3.0.0](https://github.com/PodRED/VolcanoPrincessHelper/releases/download/v3.0.0/VolcanoPrincessHelper-v3.0.0.zip)** · [Release history](CHANGELOG.md) · [Build from source](docs/BUILDING.md)

Built against **Steam build 26484293** with **BepInEx 5.4.23.5**. Other builds may differ.

![Player tab showing resources, colour-coded stats and editable values](docs/images/player.png)

## Install or upgrade

1. In Steam, right-click *Volcano Princess* and choose **Manage → Browse local files**. The game folder contains `VolcanoPrincess.exe`.
2. **New installations only:** extract [BepInEx 5.4.23.5 for Windows x64](https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.5/BepInEx_win_x64_5.4.23.5.zip) into that folder. Launch the game once, then exit.
3. With the game closed, extract **VolcanoPrincessHelper-v3.0.0.zip** into the same folder. Choose the helper ZIP under [release assets](https://github.com/PodRED/VolcanoPrincessHelper/releases/latest), not GitHub's source code archive.
4. Confirm you have one copy at `BepInEx\plugins\VolcanoPrincessHelper\VolcanoPrincessHelper.dll`. When upgrading, replace the old DLL. Keep your configuration to retain your shortcut and Bird Day settings.
5. Start or load a game, wait for the transition to finish, then press **F8** or your configured shortcut.

**Make a separate save before editing.** The panel does not pause the game or create a backup. Changes take effect immediately and can be included in the game's autosaves. Use the normal Save command to keep changes.

## Controls

| Action | Control |
| --- | --- |
| Show or hide the panel | `F8` by default |
| Move or resize | Drag the title bar or the lower-right grip |
| Minimize or restore | Double-click the title bar or use the `–` / `+` button |
| Focus Inventory or Friendship search | `Ctrl+F` |
| Move between fields | `Tab` / `Shift+Tab` |
| Apply a player value, individual favor value or inventory quantity | `Enter` in that field |
| Cancel a dialog, leave an input or close the panel | `Esc` |

**Settings** lets you change the shortcut, adjust scale from 70% to 160%, reset the layout and choose whether to remember position, size and tab. You can also toggle tooltips, game artwork, menu sounds and quiet friendship modes.

## Friendship

![Friendship browser with character portraits, heart thresholds and bulk controls](docs/images/friendship.png)

*In-game preview using temporary sample values, not a player's save.*

The list starts with characters you've met. Search by name or ID. Click the filter buttons to cycle through contact status, main NPCs or villagers, relationship level and favor range. **Marriageable** limits the results to eligible characters. Teachers and other characters without standard friendship progression are excluded.

- **Individual:** select a character and enter a value, adjust by 1, 5 or 10, click a heart or choose a relationship preset. The numbers below the hearts are point thresholds. Presets use that character's thresholds and can **lower** favor. Full hearts currently means 140 points, not a hard game limit.
- **Bulk:** the bar above the list applies to **all filtered matches**, including rows outside the viewport. Review the affected count, reductions and unmet characters before confirming. Changing favor does not introduce an unmet character.
- **Normal** (individual default) lets the game process milestones, including letters and rewards. A large jump may not process every intermediate milestone.
- **Quiet** (bulk default) skips milestone processing for that adjustment. Letters may still trigger later. Reducing favor does **not** undo events, rewards, letters or romance.

## Player

Enter a whole number and choose **Set**, or choose a step size and use `+` / `–`. **Refresh** discards unsubmitted values and rereads the game. **Refill energy** and **Full mood** are immediate shortcuts.

| Group | Editable values |
| --- | --- |
| Resources | Money, energy, maximum energy |
| Main stats | STR, INT, EMO, IMG |
| Attributes | Stamina, Mind, Charisma |
| Other | Fame, Darkness, Mood, Patience, Inspiration, Luck |

Values must be non-negative. Maximum energy must be at least 1; current energy cannot exceed it. Game limits and bonuses can affect the final value.

## Inventory

Search by partial name or exact item ID. Filter by category, quality or ownership and sort by ID, name, quality or owned count. Select an item to inspect its details.

**Add item** accepts 1–9999 copies. The `+1`, `+10` and `+100` shortcuts add immediately. Furniture can only be added one piece at a time. Equipment may auto-equip. **Remove** asks for confirmation and only removes available, unequipped copies.

## Bird Day

All three assists are optional and off by default on a fresh install.

- **Highlight correct math answer** marks the correct choice with a gold star. You still answer the question.
- **Show gift quality** displays a star rating on unopened gifts without changing the prizes.
- **Force lucky-wheel win** targets your chosen colour while retaining the game's animation and rewards.

## Troubleshooting and removal

- **Panel won't open:** finish loading, close the save menu and check `BepInEx\LogOutput.log` for `Volcano Princess Helper 3.0.0 loaded`. If the log is missing, check your [BepInEx installation](https://docs.bepinex.dev/articles/user_guide/installation/index.html).
- **Lost shortcut or layout:** close the game and rename `BepInEx\config\com.volcanoprincess.helper.cfg` to a backup. Restart to regenerate defaults, including F8. This also resets the assist settings.
- **Missing artwork or disabled assist:** try turning off game assets in Settings. If a game update changed a patch target, check the log and [report the issue](https://github.com/PodRED/VolcanoPrincessHelper/issues) with your game build, plugin version and relevant log lines.
- **Uninstall:** close the game and remove only `BepInEx\plugins\VolcanoPrincessHelper`. Removing the plugin does not revert saved changes.

## License

The plugin source is [MIT licensed](LICENSE). Game artwork shown in screenshots belongs to its respective owners. The release ZIP contains only the helper DLL; it does not redistribute game files or BepInEx.