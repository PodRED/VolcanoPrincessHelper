using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.UI;

namespace VolcanoPrincessHelper
{
    internal sealed class OptionsTab : Tab
    {
        private readonly bool festival;
        private float offset;
        internal OptionsTab(HelperWindow window, bool birdDay) : base(window) { festival = birdDay; }

        internal override void Draw(RectTransform root, float width, float height)
        {
            var o = W.Options;
            float total = festival ? 328 : 696;
            var list = UI.Scroll(root, 0, 0, width, height, total);
            list.anchoredPosition = new Vector2(0, Mathf.Clamp(offset, 0, Mathf.Max(total - height, 0)));
            list.parent.GetComponent<ScrollRect>().onValueChanged.AddListener(_ => offset = list.anchoredPosition.y);
            float w = width - 18, y = 44;
            UI.Label(list, festival ? "Bird Day helpers" : "Panel settings", 8, 0, w - 16, 40, 24).fontStyle = FontStyle.Bold;

            void Toggle(ConfigEntry<bool> entry, string label, string detail, bool ready = true)
            {
                float h = festival ? 86 : 62;
                var row = UI.Panel(list, 0, y, w, h);
                UI.Label(row, label, 16, 3, w - 168, h / 2, 19).fontStyle = FontStyle.Bold;
                UI.Label(row, ready ? detail : "Unavailable on this build. See the BepInEx log.", 16, h / 2, w - 160, h / 2 - 3, 16);
                bool on = entry.Value && ready;
                var b = UI.Button(row, !ready ? "Unavailable" : on ? "On" : "Off", w - 132, (h - 38) / 2, 118, 38,
                    () => { entry.Value = !entry.Value; W.Redraw(); }, on);
                b.interactable = ready;
                if (ready) UI.Icon((RectTransform)b.transform, "Ui/common/check" + (on ? 1 : 0), 8, 8, 22, 22);
                y += h + 5;
            }

            if (festival)
            {
                Toggle(Plugin.HighlightBirdDayAnswer, "Highlight correct math answer", "Mark the correct answer with a gold star.", PatchSetup.MathReady);
                Toggle(Plugin.ShowBirdDayGiftQuality, "Show gift quality", "Preview the quality of each unopened gift.", PatchSetup.GiftsReady);
                Toggle(Plugin.ForceLuckyWheelWin, "Force lucky-wheel win", "Land on your chosen colour with the usual animation and rewards.", PatchSetup.WheelReady);
                return;
            }
            UI.Button(list, "Shortcut: " + o.Toggle.Value, 0, y, 177, 40, () =>
            {
                W.Rebinding = true;
                W.Status("Press a key to bind it, or Escape to cancel.");
            });
            UI.Button(list, "–", 190, y, 40, 40, () => o.Scale.Value -= 10);
            UI.Label(list, "Scale " + o.Scale.Value + "%", 232, y, 118, 40, 18, true);
            UI.Button(list, "+", 352, y, 40, 40, () => o.Scale.Value += 10);
            UI.Button(list, "Reset layout", w - 190, y, 190, 40, W.ResetLayout);
            y += 50;
            Toggle(o.Position, "Remember position", "Restore the window relative to the display.");
            Toggle(o.Size, "Remember size", "Restore the resized window next session.");
            Toggle(o.RememberTab, "Remember tab", "Return to the last selected page next session.");
            Toggle(o.Tips, "Tooltips", "Show hints when hovering over controls.");
            Toggle(o.Native, "Game assets", "Use available game fonts, illustrations and button art.");
            Toggle(o.Sound, "Menu sounds", "Play the game menu sound on tab changes.");
            Toggle(o.Quiet, "Quiet friendship edits", "Defer milestone effects such as letters. They may still happen later.");
            Toggle(o.BulkQuiet, "Quiet bulk edits", "Defer milestone effects when adjusting multiple characters.");
            UI.Label(list, "Bulk friendship changes always require confirmation.", 8, y, w - 16, 36, 17);
        }
    }
}