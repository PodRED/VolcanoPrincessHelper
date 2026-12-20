using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Order = VolcanoPrincessHelper.InventoryService.Order;

namespace VolcanoPrincessHelper
{
    internal sealed class InventoryTab : Tab
    {
        private const float Pitch = 56;
        private sealed class Row
        {
            internal RectTransform Panel;
            internal Image Icon, Background;
            internal Text Name, Metadata, Owned;
            internal Item Item;
        }

        private readonly List<Item> results = new List<Item>();
        private readonly List<Row> pool = new List<Row>();
        private string query = "", quantity = "1";
        private int category, quality, columns, selectedId = -1;
        private bool ownedOnly;
        private Order order;
        private float viewport, cellWidth, offset;
        private RectTransform content, detailHost;
        private ScrollRect scroll;
        private Text count, empty;
        private Item selected;
        private int selectedCount;

        internal InventoryTab(HelperWindow window) : base(window) {}

        internal override void Draw(RectTransform root, float width, float height)
        {
            pool.Clear();
            UI.Label(root, "Find", 0, 0, 44, 34);
            W.Search = UI.Input(root, query, 46, 0, width - 430, 34, false, value =>
            {
                query = value;
                Refresh(true);
            });
            UI.Tip(W.Search, "Search by part of a name or an exact item ID (Ctrl+F).");
            UI.Button(root, "Clear", width - 378, 0, 64, 34, () => W.Search.text = "");
            UI.Button(root, ownedOnly ? "Owned only" : "All items", width - 308, 0, 112, 34,
                () => { ownedOnly = !ownedOnly; ResetScroll(); }, ownedOnly);
            UI.Button(root, "Sort: " + order, width - 190, 0, 124, 34,
                () => { order = (Order)(((int)order + 1) % 4); ResetScroll(); });
            UI.Button(root, "Reset", width - 60, 0, 60, 34, () =>
            {
                category = quality = 0;
                ownedOnly = false;
                query = "";
                order = Order.ID;
                ResetScroll();
            });

            string[] categories = InventoryService.Categories;
            float tabWidth = (width - 100) / categories.Length;
            for (int i = 0; i < categories.Length; i++)
            {
                int index = i;
                UI.Button(root, categories[i], i * tabWidth, 40, tabWidth - 3, 32,
                    () => { category = index; ResetScroll(); }, category == i);
            }
            UI.Button(root, quality == 0 ? "Any ★" : "★ " + quality, width - 96, 40, 96, 32,
                () => { quality = (quality + 1) % 6; ResetScroll(); }, quality != 0);

            float detailHeight = Mathf.Clamp(height * .16f, 46, 112);
            float footerY = height - 40;
            detailHost = UI.Panel(root, 0, footerY - detailHeight - 4, width, detailHeight);
            count = UI.Label(root, "", 4, footerY, width - 490, 36, 17);
            UI.Label(root, "Qty", width - 480, footerY, 36, 36);
            UI.Input(root, quantity, width - 442, footerY, 76, 36, true, s => quantity = s, s => { quantity = s; Edit(false); });
            int[] presets = { 1, 10, 100 };
            for (int i = 0; i < presets.Length; i++)
            {
                int value = presets[i];
                UI.Button(root, "+" + value, width - 360 + i * 48, footerY, 44, 36, () => Change(selected, value));
            }
            UI.Button(root, "Remove", width - 210, footerY, 100, 36, () => Edit(true));
            UI.Button(root, "Add item", width - 104, footerY, 104, 36, () => Edit(false), true);

            viewport = footerY - detailHeight - 86;
            columns = Mathf.Max(1, (int)((width - 16) / 490));
            cellWidth = (width - 16) / columns;
            content = UI.Scroll(root, 0, 78, width, viewport, viewport);
            scroll = content.parent.GetComponent<ScrollRect>();
            empty = UI.Label(content, "", 0, 0, width - 16, viewport, 19, true);
            int capacity = (Mathf.CeilToInt(viewport / Pitch) + 2) * columns;
            for (int i = 0; i < capacity; i++) pool.Add(CreateRow());
            Refresh(false);
            var current = content;
            scroll.onValueChanged.AddListener(_ =>
            {
                if (current != content) return;
                offset = current.anchoredPosition.y;
                BindRows(false);
            });
        }

        private void ResetScroll()
        {
            offset = 0;
            W.Redraw();
        }

        private Row CreateRow()
        {
            float w = cellWidth - 4;
            var row = new Row { Panel = UI.Panel(content, 0, 0, w, Pitch - 4) };
            row.Background = row.Panel.GetComponent<Image>();
            var select = row.Panel.gameObject.AddComponent<Button>();
            select.targetGraphic = row.Background;
            select.navigation = new Navigation { mode = Navigation.Mode.None };
            select.onClick.AddListener(() =>
            {
                if (row.Item == null) return;
                selected = row.Item;
                selectedId = selected.index;
                ShowDetails();
                BindRows(true);
            });
            row.Icon = UI.Paint(UI.Box(row.Panel, "Item", 6, 4, 44, 44), null);
            row.Icon.preserveAspect = true;
            row.Icon.raycastTarget = false;
            row.Name = UI.Label(row.Panel, "", 56, 2, w - 228, 26, 20);
            row.Metadata = UI.Label(row.Panel, "", 56, 27, w - 228, 22, 16);
            row.Owned = UI.Label(row.Panel, "", w - 170, 6, 106, 40, 17, true);
            UI.Button(row.Panel, "+1", w - 60, 7, 52, 38, () => Change(row.Item, 1));
            return row;
        }

        private void Refresh(bool reset)
        {
            InventoryService.Search(results, query, category, quality, ownedOnly, order);
            count.text = results.Count + (results.Count == 1 ? " match" : " matches");
            empty.gameObject.SetActive(results.Count == 0);
            empty.text = InventoryService.Ready ? "No matching items. Try resetting the filters." : "Load a game first.";
            float total = Mathf.Max(viewport, Pitch * ((results.Count + columns - 1) / columns));
            content.sizeDelta = new Vector2(content.sizeDelta.x, total);
            scroll.StopMovement();
            offset = reset ? 0 : Mathf.Clamp(offset, 0, total - viewport);
            content.anchoredPosition = new Vector2(0, offset);
            selected = results.Count == 1 ? results[0] : results.Find(item => item.index == selectedId);
            if (selected != null) selectedId = selected.index;
            BindRows(true);
            ShowDetails();
        }

        private void BindRows(bool force)
        {
            // Rotate through the pool so one row entering the viewport only rebinds one cell per column.
            int first = Mathf.Max(0, Mathf.FloorToInt(offset / Pitch) - 1) * columns;
            for (int i = first; i < first + pool.Count; i++)
            {
                Row row = pool[i % pool.Count];
                Item item = i < results.Count ? results[i] : null;
                if (!force && row.Item == item) continue;
                row.Item = item;
                row.Panel.gameObject.SetActive(item != null);
                if (item == null) continue;
                row.Panel.anchoredPosition = new Vector2(i % columns * cellWidth, -(i / columns) * Pitch);
                bool active = item == selected;
                row.Background.sprite = active ? UI.Theme.Wood : UI.Theme.Paper;
                row.Name.color = row.Metadata.color = row.Owned.color = active ? HelperTheme.Cream : HelperTheme.Ink;
                row.Name.text = InventoryService.Name(item);
                row.Metadata.text = "#" + item.index + "    ★" + (item.level + 1) + "    " + InventoryService.Categories[InventoryService.Category(item)];
                row.Owned.text = "Owned: " + InventoryService.Owned(item);
                row.Icon.sprite = W.Options.Native.Value ? (item.sprite ? item.sprite : UI.Theme.Asset("Ui/item/" + item.index)) : null;
                row.Icon.enabled = row.Icon.sprite != null;
            }
        }

        private void ShowDetails()
        {
            UI.Clear(detailHost);
            selectedCount = InventoryService.Owned(selected);
            string text = selected == null ? "Select an item for details, or use +1 to add a single copy." : InventoryService.Details(selected);
            string summary = text;
            if (selected != null && detailHost.sizeDelta.y < 88)
            {
                int end = text.IndexOf('\n');
                if (end >= 0) summary = text.Substring(0, end) + "\n" + text.Substring(end + 1).Replace('\n', ' ');
            }
            var label = UI.Label(detailHost, summary, 10, 3, detailHost.sizeDelta.x - 20, detailHost.sizeDelta.y - 6, 17);
            if (selected != null) UI.Tip(label, text);
        }

        private void Edit(bool remove)
        {
            Item item = selected;
            if (item == null) { W.Status("Select an item first."); return; }
            int n;
            if (!int.TryParse(quantity, out n) || n < 1 || n > 9999) { W.Status("Enter a quantity from 1 to 9999."); return; }
            if (remove) W.Confirm("Remove items", "Remove " + n + " × " + InventoryService.Name(item) + " from the bag?", () => Change(item, -n));
            else Change(item, n);
        }

        private void Change(Item item, int delta)
        {
            W.Status(InventoryService.Change(item, delta));
            if (item != null) selectedId = item.index;
            if (content != null) Refresh(false);
        }

        internal override void Tick()
        {
            if (content == null) return;
            if (ownedOnly || order == Order.Owned)
            {
                if (!scroll.velocity.Equals(Vector2.zero)) return;
                var updated = new List<Item>();
                InventoryService.Search(updated, query, category, quality, ownedOnly, order);
                if (updated.Count != results.Count || !System.Linq.Enumerable.SequenceEqual(updated, results)) { Refresh(false); return; }
            }
            foreach (var row in pool)
                if (row.Item != null) row.Owned.text = "Owned: " + InventoryService.Owned(row.Item);
            if (selectedCount != InventoryService.Owned(selected)) ShowDetails();
        }
    }
}