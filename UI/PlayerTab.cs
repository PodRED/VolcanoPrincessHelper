using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Stat = VolcanoPrincessHelper.PlayerService.Stat;

namespace VolcanoPrincessHelper
{
    internal sealed class PlayerTab : Tab
    {
        private sealed class Row
        {
            internal Stat Stat;
            internal Text Value;
            internal InputField Input;
            internal string Last;
        }

        private readonly List<Row> rows = new List<Row>();
        private readonly Dictionary<Stat, string> drafts = new Dictionary<Stat, string>();
        private float scrollY;
        private int step = 1;
        private bool ready;

        private static readonly Dictionary<string, string> Icons = new Dictionary<string, string>
        {
            { "Money", "coin" }, { "Energy", "energy" }, { "Max energy", "energy" },
            { "STR", "nature/0" }, { "INT", "nature/1" }, { "EMO", "nature/2" }, { "IMG", "nature/3" },
            { "Stamina", "inAttri0" }, { "Mind", "inAttri1" }, { "Charisma", "inAttri2" },
            { "Fame", "fame" }, { "Darkness", "moral" }, { "Mood", "mood" },
            { "Inspiration", "inspiration" }
        };

        private static Color StatColor(string name)
        {
            switch (name)
            {
                case "Money": case "Fame": case "Luck": return new Color32(132, 73, 5, 255);
                case "STR": case "Stamina": return new Color32(154, 46, 29, 255);
                case "INT": case "Mind": case "Inspiration": return new Color32(27, 74, 132, 255);
                case "EMO": case "Charisma": case "Mood": return new Color32(149, 37, 79, 255);
                case "IMG": case "Darkness": return new Color32(92, 48, 132, 255);
                default: return new Color32(26, 92, 65, 255);
            }
        }

        internal PlayerTab(HelperWindow window) : base(window) {}

        internal override void Draw(RectTransform root, float width, float height)
        {
            rows.Clear();
            W.Search = null;
            ready = PlayerService.Ready;
            if (!ready)
            {
                drafts.Clear();
                UI.Label(root, "Load a save or start a game to edit player values.", 0, 0, width, 50, 19, true);
                return;
            }

            UI.Button(root, "Refill energy", 0, 0, 130, 36, () => Apply(PlayerService.Energy, DataSys.MaxEnergy()));
            UI.Button(root, "Full mood", 136, 0, 112, 36, () => Apply(PlayerService.Mood, Constant.defaultMood));
            UI.Button(root, "Refresh", 254, 0, 96, 36, () => { drafts.Clear(); W.Redraw(); });
            UI.Label(root, "Step", width - 270, 0, 55, 36);
            int[] steps = { 1, 10, 100, 1000 };
            for (int i = 0; i < steps.Length; i++)
            {
                int n = steps[i];
                UI.Button(root, n.ToString(), width - 212 + i * 54, 0, 50, 36, () => { step = n; W.Redraw(); }, step == n);
            }

            int columns = Mathf.Clamp((int)((width - 16) / 420), 1, 4);
            float pitch = (width - 16) / columns;
            float y = 0;
            var groups = new[] { PlayerService.Resources, PlayerService.Main, PlayerService.Attributes, PlayerService.Other };
            string[] titles = { "Resources", "Main stats", "Attributes", "Other stats" };
            foreach (var group in groups) y += 38 + 46 * ((group.Length + columns - 1) / columns);
            float viewport = height - 44;
            var content = UI.Scroll(root, 0, 44, width, viewport, y);
            content.anchoredPosition = new Vector2(0, Mathf.Clamp(scrollY, 0, Mathf.Max(0, y - viewport)));
            content.parent.GetComponent<ScrollRect>().onValueChanged.AddListener(_ => scrollY = content.anchoredPosition.y);
            y = 0;
            for (int g = 0; g < groups.Length; g++)
            {
                UI.Label(content, titles[g], 6, y, pitch - 12, 34, 21).fontStyle = FontStyle.Bold;
                var divider = UI.Paint(UI.Box(content, "Rule", 168, y + 17, width - 198, 2), null);
                divider.color = new Color32(138, 75, 31, 100);
                divider.raycastTarget = false;
                y += 38;
                for (int i = 0; i < groups[g].Length; i++)
                {
                    DrawRow(content, groups[g][i], i % columns * pitch, y, pitch - 6);
                    if (i % columns == columns - 1 || i == groups[g].Length - 1) y += 46;
                }
            }
        }

        private void DrawRow(RectTransform parent, Stat stat, float x, float y, float width)
        {
            var panel = UI.Panel(parent, x, y, width, 42);
            float nameWidth = width * .31f;
            float start = width * .46f;
            string icon;
            float left = 8;
            if (Icons.TryGetValue(stat.Name, out icon) && UI.Icon(panel, "Ui/common/" + icon, 6, 7, 28, 28) != null) left = 38;
            var name = UI.Label(panel, stat.Name, left, 8, nameWidth - left, 26, 18);
            name.color = StatColor(stat.Name);
            name.fontStyle = FontStyle.Bold;
            if (stat.Tip != null) UI.Tip(name, stat.Tip);
            var row = new Row { Stat = stat, Last = stat.Read().ToString() };
            row.Value = UI.Label(panel, row.Last, nameWidth, 3, start - nameWidth - 4, 36, 19, true);
            row.Value.color = name.color;
            UI.Button(panel, "-", start, 4, 34, 34, () => Adjust(stat, -step));
            UI.Button(panel, "+", start + 38, 4, 34, 34, () => Adjust(stat, step));
            string draft;
            row.Input = UI.Input(panel, drafts.TryGetValue(stat, out draft) ? draft : row.Last,
                start + 78, 4, width - start - 142, 34, true, text =>
                {
                    if (text == row.Last) drafts.Remove(stat);
                    else drafts[stat] = text;
                }, text => Submit(stat, text));
            UI.Button(panel, "Set", width - 60, 4, 56, 34, () => Submit(stat, row.Input.text));
            rows.Add(row);
        }

        private void Submit(Stat stat, string text)
        {
            int target;
            if (int.TryParse(text, out target)) Apply(stat, target);
            else W.Status("Enter a whole number for " + stat.Name + ".");
        }

        private void Adjust(Stat stat, int delta)
        {
            if (PlayerService.Ready) Apply(stat, System.Math.Max(stat == PlayerService.MaxEnergy ? 1L : 0L, (long)stat.Read() + delta));
        }

        private void Apply(Stat stat, long target)
        {
            W.Status(PlayerService.Set(stat, target));
            if (target >= (stat == PlayerService.MaxEnergy ? 1 : 0) && target <= int.MaxValue) drafts.Remove(stat);
            Tick();
        }

        internal override void Tick()
        {
            if (ready != PlayerService.Ready) { W.Redraw(); return; }
            foreach (Row row in rows)
            {
                if (row.Value == null || row.Input == null) continue;
                row.Last = row.Stat.Read().ToString();
                row.Value.text = row.Last;
                if (!row.Input.isFocused && !drafts.ContainsKey(row.Stat)) row.Input.text = row.Last;
            }
        }
    }
}