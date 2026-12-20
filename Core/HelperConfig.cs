using BepInEx.Configuration;
using UnityEngine;

namespace VolcanoPrincessHelper
{
    internal sealed class HelperConfig
    {
        internal readonly ConfigEntry<KeyboardShortcut> Toggle;
        internal readonly ConfigEntry<bool> Quiet, BulkQuiet, Position, Size, RememberTab, Tips, Native, Sound;
        internal readonly ConfigEntry<int> Scale, LastTab;
        internal readonly ConfigEntry<float> X, Y, Width, Height;

        internal HelperConfig(ConfigFile file)
        {
            Toggle = file.Bind("General", "TogglePanel", new KeyboardShortcut(KeyCode.F8), "Show or hide the helper panel.");
            Quiet = file.Bind("Friendship", "Quiet", false, "Skip milestone processing during individual edits.");
            BulkQuiet = file.Bind("Friendship", "BulkQuiet", true, "Skip milestone processing during bulk edits.");
            Position = file.Bind("Window", "RememberPosition", true);
            Size = file.Bind("Window", "RememberSize", true);
            RememberTab = file.Bind("Window", "RememberTab", true);
            Tips = file.Bind("Window", "Tooltips", true);
            Native = file.Bind("Window", "GameAssets", true);
            Sound = file.Bind("Window", "MenuSounds", true);
            Scale = file.Bind("Window", "Scale", 100, new ConfigDescription("UI scale in percent", new AcceptableValueRange<int>(70, 160)));
            LastTab = file.Bind("Window", "LastTab", 0);
            X = file.Bind("Window", "RelativeX", .5f);
            Y = file.Bind("Window", "RelativeY", .5f);
            Width = file.Bind("Window", "Width", 920f);
            Height = file.Bind("Window", "Height", 680f);
        }
    }
}