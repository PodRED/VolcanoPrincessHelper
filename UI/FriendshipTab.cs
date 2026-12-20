using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Entry = VolcanoPrincessHelper.FriendshipService.Entry;
using Change = VolcanoPrincessHelper.FriendshipService.Change;

namespace VolcanoPrincessHelper
{
    internal sealed class FriendshipTab : Tab
    {
        private static readonly string[] Groups = { "Everyone", "Main NPCs", "Villagers" };
        private static readonly string[] Meetings = { "Any contact", "Met", "Not met" };
        private static readonly string[] Bonds = { "Any level", "Stranger", "Acquaintance", "Friend", "Best friend" };
        private static readonly string[] Progress = { "Any favor", "Below max", "Maxed", "Zero", "Positive" };
        private static readonly string[] Orders = { "Game order", "Name", "ID", "Favor", "Hearts", "Level" };
        private const string ModeTip = "Normal: game relationship rewards and letters can trigger.\nQuiet: update favor and level without triggering those letters now. They may trigger later.";

        private int group, meeting = 1, bond, progress, order;
        private bool marriage, descending;
        private string search = "", bulk = "10";
        private RectTransform host, details;
        private string selected;
        private float detailWidth, detailPosition = 1f;
        private ScrollRect detailScroll;
        private InputField editor;
        private Text count;
        private float listWidth, listHeight, position = 1f;
        private ScrollRect scroll;
        private List<Entry> snapshot = new List<Entry>(), matches = new List<Entry>();

        internal FriendshipTab(HelperWindow window) : base(window) {}

        internal override void Draw(RectTransform root, float width, float height)
        {
            float searchWidth = width - 474;
            UI.Label(root, "Find", 0, 0, 44, 32);
            W.Search = UI.Input(root, search, 46, 0, searchWidth, 32, false, value =>
            {
                search = value;
                Refresh(true);
            });
            UI.Tip(W.Search, "Filter by name or NPC ID (Ctrl+F). Villager IDs are numbers.");
            UI.Button(root, "Clear", width - 422, 0, 58, 32, () => W.Search.text = "");
            Cycle(root, Groups, group, width - 358, 0, 108, n => group = n);
            Cycle(root, Orders, order, width - 244, 0, 118, n => order = n, "Sort: ");
            UI.Button(root, descending ? "Desc" : "Asc", width - 120, 0, 56, 32, () =>
            {
                descending = !descending;
                ResetPosition();
            });
            UI.Button(root, "Reset", width - 58, 0, 58, 32, () =>
            {
                group = bond = progress = order = 0;
                meeting = 1;
                marriage = descending = false;
                search = "";
                ResetPosition();
            });

            Cycle(root, Meetings, meeting, 0, 38, 110, n => meeting = n);
            Cycle(root, Bonds, bond, 116, 38, 118, n => bond = n);
            Cycle(root, Progress, progress, 240, 38, 106, n => progress = n);
            UI.Button(root, "Marriageable", 352, 38, 116, 32, () =>
            {
                marriage = !marriage;
                ResetPosition();
            }, marriage);
            count = UI.Label(root, "", 472, 38, width - 600, 32, 18, true);
            var singleMode = UI.Button(root, "Edit: " + Mode(W.Options.Quiet.Value), width - 124, 38, 124, 32, () =>
            {
                W.Options.Quiet.Value = !W.Options.Quiet.Value;
                W.Redraw();
            }, W.Options.Quiet.Value);
            UI.Tip(singleMode, ModeTip);

            var bar = UI.Panel(root, 0, 76, width, 40);
            var mode = UI.Button(bar, "Bulk: " + Mode(W.Options.BulkQuiet.Value), 4, 4, 110, 32, () =>
            {
                W.Options.BulkQuiet.Value = !W.Options.BulkQuiet.Value;
                W.Redraw();
            }, W.Options.BulkQuiet.Value);
            UI.Tip(mode, "Applies to all matching rows, including those off screen.\n" + ModeTip);
            UI.Input(bar, bulk, 118, 4, 58, 32, true, s => bulk = s);
            float b = Mathf.Min(94, (width - 180) / 8);
            UI.Button(bar, "Set", 180, 4, b - 4, 32, () => BulkInput(false));
            UI.Button(bar, "Add +/-", 180 + b, 4, b - 4, 32, () => BulkInput(true));
            UI.Button(bar, "+5", 180 + 2*b, 4, b - 4, 32, () => Confirm(5, true));
            UI.Button(bar, "+10", 180 + 3*b, 4, b - 4, 32, () => Confirm(10, true));
            UI.Button(bar, "Friend", 180 + 4*b, 4, b - 4, 32, () => Confirm(0, false, 2));
            UI.Button(bar, "Best", 180 + 5*b, 4, b - 4, 32, () => Confirm(0, false, 3));
            UI.Button(bar, "Max", 180 + 6*b, 4, b - 4, 32, () => Confirm(FriendshipService.Max, false));
            UI.Button(bar, "Reset", 180 + 7*b, 4, b - 4, 32, () => Confirm(0, false));
            if (width > 1050) UI.Label(bar, "All filtered characters", 934, 4, width - 940, 32, 17, true);

            detailWidth = Mathf.Clamp(width * .53f, 380, 760);
            listWidth = width - detailWidth - 8;
            listHeight = height - 122;
            host = UI.Panel(root, 0, 122, listWidth, listHeight);
            details = UI.Panel(root, listWidth + 8, 122, detailWidth, listHeight);
            scroll = null;
            Refresh(false);
        }

        private static string Mode(bool quiet) { return quiet ? "Quiet" : "Normal"; }

        private void Cycle(RectTransform root, string[] labels, int index, float x, float y, float width,
                           System.Action<int> select, string prefix = "")
        {
            var button = UI.Button(root, prefix + labels[index], x, y, width, 32, () =>
            {
                select((index + 1) % labels.Length);
                ResetPosition();
            }, index != 0);
            UI.Tip(button, "Click to cycle: " + string.Join(" / ", labels));
        }

        private void ResetPosition()
        {
            position = 1f;
            W.Redraw();
        }

        private bool Include(Entry e, string query)
        {
            if (group != 0 && e.Main != (group == 1)) return false;
            if (meeting != 0 && e.Met != (meeting == 1)) return false;
            if (marriage && !e.Marry || bond != 0 && e.Level != bond - 1) return false;
            if (progress == 1 && e.Favor >= FriendshipService.Max || progress == 2 && e.Favor < FriendshipService.Max ||
                progress == 3 && e.Favor != 0 || progress == 4 && e.Favor <= 0) return false;
            return query.Length == 0 || e.Name.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0 ||
                   e.Id.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                   e.Key.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private List<Entry> Filter()
        {
            string query = search.Trim();
            IEnumerable<Entry> rows = snapshot.Where(e => Include(e, query));
            switch (order)
            {
                case 1: rows = rows.OrderBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase); break;
                case 2: rows = rows.OrderBy(e => e.Main ? e.Id : e.Id.PadLeft(10, '0'), StringComparer.OrdinalIgnoreCase); break;
                case 3: rows = rows.OrderBy(e => e.Favor); break;
                case 4: rows = rows.OrderBy(e => e.Hearts).ThenBy(e => e.Favor); break;
                case 5: rows = rows.OrderBy(e => e.Level).ThenBy(e => e.Favor); break;
            }
            return (descending ? rows.Reverse() : rows).ToList();
        }

        internal override void Tick()
        {
            if (host == null || (editor != null && editor.isFocused)) return;
            var current = FriendshipService.Read();
            if (current.Count != snapshot.Count || current.Where((e, i) => !e.SameAs(snapshot[i])).Any())
                Refresh(false, current);
        }

        private void Refresh(bool reset, List<Entry> current = null)
        {
            if (host == null) return;
            snapshot = current ?? FriendshipService.Read();
            matches = Filter();
            count.text = matches.Count + "/" + snapshot.Count;
            UI.Clear(host);
            UI.Clear(details);
            detailScroll = null;
            editor = null;
            scroll = null;
            if (reset) position = 1f;
            if (matches.Count == 0)
            {
                UI.Label(host, snapshot.Count == 0 ? "Load a save to edit friendships." : "No matches. Try Reset.",
                         0, 12, listWidth, 40, 20, true);
                return;
            }
            float width = listWidth - 16;
            var active = matches.FirstOrDefault(e => e.Id == selected) ?? matches[0];
            if (active.Id != selected) detailPosition = 1f;
            selected = active.Id;
            float stride = listHeight < 300 ? 54 : 66;
            float total = Mathf.Max(listHeight, stride * matches.Count);
            var content = UI.Scroll(host, 0, 0, listWidth, listHeight, total);
            for (int i = 0; i < matches.Count; i++)
                DrawRow(content, matches[i], width, stride * i, stride - 4);
            DrawDetails(active);
            scroll = content.parent.GetComponent<ScrollRect>();
            if (scroll == null || total <= listHeight) return;
            scroll.verticalNormalizedPosition = position;
            var owner = scroll;
            scroll.onValueChanged.AddListener(p => { if (owner == scroll) position = Mathf.Clamp01(p.y); });
        }

        private void DrawRow(RectTransform content, Entry e, float width, float y, float height)
        {
            var button = UI.Button(content, "", 0, y, width, height, () =>
            {
                if (selected == e.Id) return;
                selected = e.Id;
                detailPosition = 1f;
                Refresh(false);
            }, e.Id == selected);
            UI.Tip(button, e.Name + " [" + e.Id + "]  /  " + e.Relation + (e.Met ? "  /  Met" : "  /  Not met"));
            var row = (RectTransform)button.transform;
            float x = Portrait(row, e, 5, 5, height - 10) ? height + 2 : 8;
            bool compact = width < 360;
            string title = e.Name + (compact ? "" : "   [" + e.Id + "]");
            Color ink = e.Id == selected ? HelperTheme.Cream : HelperTheme.Ink;
            UI.Label(row, title, x, 1, width - x - 62, height / 2, 20).color = ink;
            UI.Label(row, e.Favor.ToString(), width - 58, 1, 52, height / 2, 19, true).color = ink;
            string subtitle = e.Relation + "   /   " + e.Hearts + " hearts" + (e.Met ? "" : "   /   Not met");
            UI.Label(row, subtitle, x, height / 2, width - x - 6, height / 2 - 2, 16).color = ink;
        }

        private bool Portrait(RectTransform parent, Entry e, float x, float y, float size)
        {
            var image = UI.Icon(parent, "common/dataIcon/" + e.Key, x, y, size, size);
            if (image == null && W.Options.Native.Value && e.Source.sprite != null)
            {
                var panel = UI.Panel(parent, x, y, size, size);
                image = panel.GetComponent<Image>() ?? panel.gameObject.AddComponent<Image>();
                image.sprite = e.Source.sprite;
                image.color = Color.white;
                image.type = Image.Type.Simple;
            }
            if (image == null) return false;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return true;
        }

        private void DrawDetails(Entry e)
        {
            bool compact = detailWidth < 490 || listHeight < 400;
            float header = compact ? 80 : 122;
            float total = Mathf.Max(listHeight, header + 266);
            var row = UI.Scroll(details, 0, 0, detailWidth, listHeight, total);
            float width = detailWidth - 16;
            float x = Portrait(row, e, 6, 4, header - 8) ? header + 6 : 8;
            float line = header / 3;
            UI.Label(row, e.Name + "   [" + e.Id + "]", x, 0, width - x - 6, line, compact ? 21 : 26);
            UI.Label(row, (e.Main ? "Main NPC" : "Villager") + (e.Met ? "  /  Met" : "  /  Not met") +
                (e.Marry ? "  /  Marriageable" : ""), x, line, width - x - 6, line, 17);
            UI.Label(row, e.Relation + "  (Lv. " + e.Level + ")    " + e.Favor + " / " + FriendshipService.Max + " favor",
                     x, 2 * line, width - x - 6, line, 19);
            DrawHearts(row, e, width, header);
            float y = header + 68;
            float unit = (width - 8) / 6;
            editor = UI.Input(row, e.Favor.ToString(), 6, y, unit * 2 - 4, 34, true, submit: text =>
            {
                if (Parse(text, false, out int target)) Edit(e, target);
            });
            var field = editor;
            UI.Button(row, "Set", 6 + 2 * unit, y, unit - 4, 34, () =>
            {
                int value;
                if (Parse(field.text, false, out value)) Edit(e, value);
            });
            var steps = FriendshipService.Steps;
            bool next = e.Hearts < steps.Length;
            UI.Button(row, next ? "Next heart: " + steps[e.Hearts] : "Full hearts", 6 + 3 * unit, y, 3 * unit - 4, 34,
                      () => { if (next) Edit(e, steps[e.Hearts]); }).interactable = next;
            y += 40;
            int index = 0;
            foreach (int delta in new[] { -10, -5, -1, 1, 5, 10 })
                Step(row, e, delta, 6 + index++ * unit, y, unit);
            y += 40;
            for (int level = 1; level <= 3; level++)
            {
                int? target = e.Preset(level);
                string label = Bonds[level + 1] + (target.HasValue ? " (" + target + ")" : " (n/a)");
                UI.Button(row, label, 6 + (level - 1) * unit * 2, y, unit * 2 - 4, 34,
                          () => { if (target.HasValue) Edit(e, target.Value); }).interactable = target.HasValue;
            }
            y += 40;
            UI.Button(row, "Reset to 0", 6, y, unit * 3 - 4, 34, () => Edit(e, 0));
            UI.Button(row, "Max (" + FriendshipService.Max + ")", 6 + 3 * unit, y, unit * 3 - 4, 34, () => Edit(e, FriendshipService.Max));
            UI.Label(row, W.Options.Quiet.Value ? "Quiet: letters may still trigger later." : "Normal: letters and rewards may trigger.",
                     6, y + 39, width - 12, 28, 16, true);
            detailScroll = row.parent.GetComponent<ScrollRect>();
            if (detailScroll == null || total <= listHeight) return;
            detailScroll.verticalNormalizedPosition = detailPosition;
            var owner = detailScroll;
            owner.onValueChanged.AddListener(p => { if (owner == detailScroll) detailPosition = Mathf.Clamp01(p.y); });
        }

        private void DrawHearts(RectTransform row, Entry e, float width, float y)
        {
            var steps = FriendshipService.Steps;
            float pitch = Mathf.Min(56, (width - 8) / steps.Length);
            float left = (width - pitch * steps.Length) / 2;
            for (int i = 0; i < steps.Length; i++)
            {
                int target = steps[i];
                bool full = i < e.Hearts;
                float size = Mathf.Min(31, pitch - 1);
                float hx = left + pitch * i;
                var image = UI.Icon(row, "Ui/common/heart" + (full ? "1" : "0"), hx + (pitch - size) / 2, y + 19 - size / 2, size, size);
                Button heart;
                if (image != null)
                {
                    image.raycastTarget = true;
                    image.color = HeartColors[Mathf.Clamp(global::Func.ReturnLevel(i, e.Source.relationStage), 0, 3)];
                    heart = image.gameObject.AddComponent<Button>();
                    heart.navigation = new Navigation { mode = Navigation.Mode.None };
                    heart.targetGraphic = image;
                    heart.onClick.AddListener(() => W.Run(() => Edit(e, target)));
                }
                else heart = UI.Button(row, (i + 1).ToString(), hx, y + 4, pitch - 2, 30, () => Edit(e, target), full);
                UI.Label(row, target.ToString(), hx, y + 37, pitch, 21, 15, true);
                UI.Tip(heart, "Set " + e.Name + " to " + (i + 1) + " hearts (" + target + " favor).");
            }
        }

        private static readonly Color[] HeartColors = {
            new Color(.14f, .5f, .88f), new Color(.27f, .54f, .14f),
            new Color(.9f, .5f, 0), new Color(.82f, 0, 0)
        };

        private void Step(RectTransform row, Entry e, int delta, float x, float y, float unit)
        {
            UI.Button(row, delta > 0 ? "+" + delta : delta.ToString(), x, y, unit - 3, 34,
                      () => Edit(e, (long)e.Favor + delta));
        }

        private bool Parse(string text, bool relative, out int value)
        {
            if (int.TryParse(text, out value) && (relative || value >= 0 && value <= FriendshipService.Max)) return true;
            W.Status(relative ? "Enter a signed whole number." : "Enter favor from 0 to " + FriendshipService.Max + ".");
            return false;
        }

        private static string Warning(bool quiet)
        {
            return quiet ? "Quiet: letters may trigger later." : "Normal: letters and rewards may trigger.";
        }

        private void Edit(Entry entry, long value)
        {
            bool quiet = W.Options.Quiet.Value;
            var change = new Change(entry, value);
            int level = entry.LevelAt(change.Value);
            System.Action apply = () => Apply(new[] { change }, quiet);
            if (change.Value != entry.Favor && (!entry.Met || change.Value < entry.Favor ||
                change.Value == FriendshipService.Max || level != entry.Level || change.Value - (long)entry.Favor > 10))
            {
                string body = entry.Name + " [" + entry.Id + "]" + (entry.Met ? "" : " (not met)") +
                              "\nFavor: " + entry.Favor + " -> " + change.Value + "    Level: " + entry.Level + " -> " + level +
                              "\n" + Warning(quiet);
                if (change.Value < entry.Favor) body += "\nLowering favor does not undo past events.";
                W.Confirm("Change friendship?", body, apply);
            }
            else apply();
        }

        private void BulkInput(bool relative)
        {
            int value;
            if (Parse(bulk, relative, out value)) Confirm(value, relative);
        }

        private void Confirm(int value, bool relative, int level = 0)
        {
            if (matches.Count == 0) { W.Status("No matching friendships."); return; }
            var changes = new List<Change>();
            int unavailable = 0;
            foreach (var entry in matches)
            {
                long requested = relative ? (long)entry.Favor + value : value;
                if (level != 0)
                {
                    int? preset = entry.Preset(level);
                    if (!preset.HasValue) { unavailable++; continue; }
                    requested = preset.Value;
                }
                var edit = new Change(entry, requested);
                if (edit.Value != entry.Favor) changes.Add(edit);
            }
            if (changes.Count == 0) { W.Status("No changes needed or available for these matches."); return; }
            bool quiet = W.Options.BulkQuiet.Value;
            string operation = level != 0 ? "Set each to their " + Bonds[level + 1] + " threshold" :
                relative ? "Change favor by " + value + " (0-" + FriendshipService.Max + ")" : "Set favor to " + value;
            int lower = changes.Count(c => c.Value < c.Target.Favor);
            int unmet = changes.Count(c => !c.Target.Met);
            string names = string.Join(", ", changes.Take(3).Select(c => c.Target.Name + " [" + c.Target.Id + "]").ToArray());
            if (changes.Count > 3) names += " + " + (changes.Count - 3) + " more";
            string body = operation + "?\n" + changes.Count + " of " + matches.Count + " filtered characters will change (all pages).\n" + names +
                          "\nLowering: " + lower + "   Not met: " + unmet + "   Unavailable: " + unavailable + "\n" + Warning(quiet);
            W.Confirm("Bulk friendship edit", body + "\nSave separately first. Lowering favor won't undo past events.", () => Apply(changes, quiet));
        }

        private void Apply(IList<Change> changes, bool quiet)
        {
            W.Status(FriendshipService.Apply(changes, quiet));
            Refresh(false);
        }
    }
}