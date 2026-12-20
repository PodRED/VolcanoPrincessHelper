using System;
using System.Collections.Generic;
using System.Reflection;

namespace VolcanoPrincessHelper
{
    internal static class InventoryService
    {
        internal enum Order { ID, Name, Quality, Owned }
        internal static readonly string[] Categories = { "All", "Potion", "Gift", "Equipment", "Food", "Furniture", "Costume", "Special", "Other" };
        private static readonly FieldInfo Furnishings = typeof(ItemSys).GetField("ownFurnitures", BindingFlags.Instance | BindingFlags.NonPublic);

        internal static bool Ready => DataSys.Instan != null && DataSys.Instan.dataCfg != null &&
            DataSys.Instan.dataCfg.items != null && ItemSys.Instan != null && UiSys.Instan != null;

        internal static int Category(Item item)
        {
            return item.uiType > 0 && item.uiType < Categories.Length - 1 ? item.uiType : Categories.Length - 1;
        }

        internal static string Name(Item item) => string.IsNullOrEmpty(item.chName) ? "Unnamed item" : item.chName;
        internal static bool Furniture(Item item) => item.type == 38;
        internal static bool Equipment(Item item) => item.uiType == (int)ItemUiType.equip;

        internal static int Owned(Item item)
        {
            if (!Ready || item == null) return 0;
            if (Furniture(item))
            {
                var list = Furnishings == null ? null : Furnishings.GetValue(ItemSys.Instan) as List<int>;
                if (list == null) return 0;
                int count = 0;
                foreach (int id in list) if (id == item.index) count++;
                return count;
            }
            int total = ItemSys.Num(item.index);
            NPC daughter;
            if (Equipment(item) && DataSys.Instan.dataCfg.npcDic.TryGetValue("dau", out daughter) && daughter.equips != null &&
                Array.IndexOf(daughter.equips, item.index) >= 0) total++;
            return total;
        }

        internal static void Search(List<Item> results, string query, int category, int quality, bool ownedOnly, Order order)
        {
            results.Clear();
            if (!Ready) return;
            string term = query.Trim();
            int id;
            bool numeric = int.TryParse(term.TrimStart('#'), out id);
            Item[] items = DataSys.Instan.dataCfg.items;
            for (int i = 0; i < items.Length; i++)
            {
                Item item = items[i];
                if (item == null || item.index != i || string.IsNullOrWhiteSpace(item.chName)) continue;
                if (category != 0 && Category(item) != category) continue;
                if (quality != 0 && item.level + 1 != quality) continue;
                if (numeric ? id != i : Name(item).IndexOf(term, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (!ownedOnly || Owned(item) > 0) results.Add(item);
            }
            if (order == Order.ID) return;
            results.Sort((a, b) =>
            {
                int cmp = order == Order.Name ? StringComparer.CurrentCultureIgnoreCase.Compare(Name(a), Name(b)) :
                    order == Order.Quality ? b.level.CompareTo(a.level) : Owned(b).CompareTo(Owned(a));
                return cmp == 0 ? a.index.CompareTo(b.index) : cmp;
            });
        }

        internal static string Details(Item item)
        {
            string text = "#" + item.index + "  " + Name(item) + "   ★" + (item.level + 1) + "   " + Categories[Category(item)] +
                "   •   Owned: " + Owned(item);
            if (!string.IsNullOrEmpty(item.des)) text += "\n" + item.des;
            if (!string.IsNullOrEmpty(item.natureDes)) text += "\n" + item.natureDes;
            if (!string.IsNullOrEmpty(item.source)) text += "\nSource: " + item.source;
            if (item.buyPrice > 0 || item.soldPrice > 0) text += "\nBuy: " + item.buyPrice + "    Sell: " + item.soldPrice;
            if (Equipment(item)) text += "\nMay auto-equip. Owned includes equipped gear.";
            if (Furniture(item)) text += "\nFurniture applies stat bonuses. Add one at a time.";
            return text;
        }

        internal static string Change(Item item, int delta)
        {
            if (!Ready || item == null || item.index < 0 || item.index >= DataSys.Instan.dataCfg.items.Length ||
                DataSys.Instan.dataCfg.items[item.index] != item) return "Select an available item first.";
            if (delta == 0 || delta < -9999 || delta > 9999) return "Enter a quantity from 1 to 9999.";
            if (Furniture(item) && delta != 1) return "Furniture can only be added one at a time.";
            if (delta < 0 && ItemSys.Num(item.index) < -delta) return "Not enough unequipped copies in the bag.";
            if ((long)Owned(item) + delta > int.MaxValue) return "Too many copies.";
            try
            {
                // The equipment path handles exactly one copy, even when given a larger count.
                if (Equipment(item) && delta > 1)
                {
                    ItemSys.AddItem(item.index, 1, true);
                    ItemSys.AddItem(item.index, delta - 1, false, false);
                }
                else ItemSys.AddItem(item.index, delta, delta > 0);
                return Name(item) + " (#" + item.index + ")  " + (delta > 0 ? "+" : "") + delta + "   •   Owned: " + Owned(item);
            }
            catch (Exception ex) { return "Check inventory before retrying: " + ex.Message; }
        }
    }
}