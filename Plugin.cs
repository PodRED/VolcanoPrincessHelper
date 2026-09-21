using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace VolcanoPrincessHelper
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.volcanoprincess.helper";
        public const string PluginName = "Volcano Princess Helper";
        public const string PluginVersion = "2.0.0";

        private const int MainStatCount = 4;
        private const int AttributeCount = 3;
        private const float MinimumWindowWidth = 470f;
        private const float MinimumWindowHeight = 420f;
        private const float ResizeHandleSize = 18f;
        private static readonly FieldInfo MapLuckyField = AccessTools.Field(typeof(MapSys), "lucky");

        internal static Plugin Instance { get; private set; }
        internal static ConfigEntry<bool> HighlightBirdDayAnswer { get; private set; }
        internal static ConfigEntry<bool> ShowBirdDayGiftQuality { get; private set; }
        internal static ConfigEntry<bool> ForceLuckyWheelWin { get; private set; }

        private ConfigEntry<KeyboardShortcut> _togglePanelShortcut;
        private Rect _windowRect = new Rect(24f, 24f, 470f, 680f);
        private Rect _inventoryWindowRect = new Rect(510f, 24f, 560f, 560f);
        private Vector2 _scrollPosition;
        private Vector2 _inventoryScrollPosition;
        private bool _resizingWindow;
        private Vector2 _resizeStartMousePosition;
        private Vector2 _resizeStartSize;
        private bool _inventoryVisible;
        private bool _resizingInventoryWindow;
        private Vector2 _inventoryResizeStartMousePosition;
        private Vector2 _inventoryResizeStartSize;
        private bool _panelVisible;
        private string _moneyText = string.Empty;
        private string _energyText = string.Empty;
        private string _maxEnergyText = string.Empty;
        private string _mainStatText = string.Empty;
        private string _attributeText = string.Empty;
        private string _otherStatText = string.Empty;
        private int _selectedMainStat;
        private int _selectedAttribute;
        private int _selectedOtherStat;
        private string _itemSearchText = string.Empty;
        private string _itemQuantityText = "1";
        private readonly List<int> _itemSearchResults = new List<int>();
        private int _selectedItemIndex = -1;
        private string _statusText = "Open the panel after loading a save or starting a new game.";

        private void Awake()
        {
            Instance = this;
            _togglePanelShortcut = Config.Bind("General", "TogglePanel", new KeyboardShortcut(KeyCode.F8), "Show or hide the helper panel.");
            HighlightBirdDayAnswer = Config.Bind("Bird Day", "HighlightCorrectMathAnswer", false, "Prefix the correct Bird Day math answer with a gold marker.");
            ShowBirdDayGiftQuality = Config.Bind("Bird Day", "ShowGiftQuality", false, "Show each unopened Bird Day gift's quality on the gift grid.");
            ForceLuckyWheelWin = Config.Bind("Bird Day", "ForceLuckyWheelWin", false, "Make the Bird Day lucky wheel land on the selected colour.");

            new Harmony(PluginGuid).PatchAll(typeof(BirdDayMathPatch));
            new Harmony(PluginGuid).PatchAll(typeof(BirdDayGiftQualityPatch));
            new Harmony(PluginGuid).PatchAll(typeof(LuckyWheelPatch));
            Logger.LogInfo(PluginName + " " + PluginVersion + " loaded. Press F8 after loading a game.");
        }

        private void Update()
        {
            if (_togglePanelShortcut.Value.IsDown())
            {
                SetPanelVisible(!_panelVisible);
            }
        }

        private void OnGUI()
        {
            if (_panelVisible)
            {
                HandleWindowResize();
                _windowRect = GUILayout.Window(GetInstanceID(), _windowRect, DrawWindow, PluginName);
                if (_inventoryVisible)
                {
                    HandleInventoryWindowResize();
                    _inventoryWindowRect = GUILayout.Window(GetInstanceID() + 1, _inventoryWindowRect, DrawInventoryWindow, PluginName + " - Inventory");
                }
            }
        }

        private void SetPanelVisible(bool visible)
        {
            _panelVisible = visible;
            if (!visible)
            {
                _inventoryVisible = false;
            }

            if (_panelVisible)
            {
                RefreshFields();
            }
        }

        private void DrawWindow(int windowId)
        {
            if (!GameStateAvailable())
            {
                GUILayout.Label("Game data is not initialized yet.");
                GUILayout.Label("Load or start a game, then press F8 again.");
                if (GUILayout.Button("Hide"))
                {
                    SetPanelVisible(false);
                }

                GUI.DragWindow(new Rect(0f, 0f, 10000f, 20f));
                return;
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Refresh", GUILayout.Width(90f)))
            {
                RefreshFields();
            }

            if (GUILayout.Button("Hide", GUILayout.Width(90f)))
            {
                SetPanelVisible(false);
            }

            if (GUILayout.Button("Inventory", GUILayout.Width(90f)))
            {
                OpenInventoryWindow();
            }

            GUILayout.EndHorizontal();
            _scrollPosition = GUILayout.BeginScrollView(_scrollPosition);

            DrawSectionHeader("Resources");
            DrawValueRow("Money", ref _moneyText, SetMoney);
            DrawValueRow("Energy", ref _energyText, SetEnergy);
            DrawValueRow("Max Energy", ref _maxEnergyText, SetMaxEnergy);

            DrawSectionHeader("Main Stats");
            DrawSelectorButtons(new[] { "STR", "INT", "EMO", "IMG" }, _selectedMainStat, SelectMainStat);
            DrawValueRow("Set " + MainStatName(_selectedMainStat), ref _mainStatText, SetSelectedMainStat);

            DrawSectionHeader("Attributes");
            DrawSelectorButtons(new[] { "STAMINA", "MIND", "CHARISMA" }, _selectedAttribute, SelectAttribute);
            DrawValueRow("Set " + AttributeName(_selectedAttribute), ref _attributeText, SetSelectedAttribute);

            DrawSectionHeader("Other Stats");
            DrawSelectorButtons(new[] { "Fame", "Darkness", "Mood", "Patience", "Inspiration", "Luck" }, _selectedOtherStat, SelectOtherStat);
            DrawValueRow("Set " + OtherStatName(_selectedOtherStat), ref _otherStatText, SetSelectedOtherStat);

            DrawSectionHeader("Helpers");
            DrawHelperToggles();

            GUILayout.Space(6f);
            GUILayout.Label(_statusText);
            GUILayout.Label("Use the game's normal Save command to persist changes.");
            GUILayout.EndScrollView();
            GUI.Label(new Rect(_windowRect.width - ResizeHandleSize, _windowRect.height - ResizeHandleSize, ResizeHandleSize, ResizeHandleSize), "↘");
            GUI.DragWindow(new Rect(0f, 0f, 10000f, 20f));
        }

        private void DrawInventoryWindow(int windowId)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("Search", GUILayout.Width(55f));
            _itemSearchText = GUILayout.TextField(_itemSearchText, GUILayout.Width(250f));
            if (GUILayout.Button("Search", GUILayout.Width(75f)))
            {
                SearchItems();
            }

            if (GUILayout.Button("Close", GUILayout.Width(70f)))
            {
                _inventoryVisible = false;
            }

            GUILayout.EndHorizontal();
            GUILayout.Space(5f);

            GUILayout.Label("Results");
            _inventoryScrollPosition = GUILayout.BeginScrollView(_inventoryScrollPosition, GUILayout.Height(190f));
            if (_itemSearchResults.Count == 0)
            {
                GUILayout.Label("Search by item name or exact item ID.");
            }
            else
            {
                for (int index = 0; index < _itemSearchResults.Count; index++)
                {
                    Item item = DataSys.Instan.dataCfg.items[_itemSearchResults[index]];
                    if (GUILayout.Button(ItemResultLabel(item)))
                    {
                        _selectedItemIndex = item.index;
                        _itemQuantityText = "1";
                    }
                }
            }

            GUILayout.EndScrollView();
            GUILayout.Space(5f);
            DrawSelectedItemDetails();
            GUI.Label(new Rect(_inventoryWindowRect.width - ResizeHandleSize, _inventoryWindowRect.height - ResizeHandleSize, ResizeHandleSize, ResizeHandleSize), "↘");
            GUI.DragWindow(new Rect(0f, 0f, 10000f, 20f));
        }

        private void DrawSelectedItemDetails()
        {
            if (_selectedItemIndex < 0 || _selectedItemIndex >= DataSys.Instan.dataCfg.items.Length || DataSys.Instan.dataCfg.items[_selectedItemIndex] == null)
            {
                GUILayout.Label("Select an item to view its details.");
                return;
            }

            Item item = DataSys.Instan.dataCfg.items[_selectedItemIndex];
            GUILayout.Label("Selected: " + item.chName + " (#" + item.index + ")");
            GUILayout.Label("Category: " + ItemCategoryName(item) + "    Quality: " + QualityLabel(item.level));
            GUILayout.Label("Owned: " + ItemSys.Num(item.index));
            if (item.uiType == 3)
            {
                GUILayout.Label("Equipment uses the game's normal equipment handling.");
            }

            GUILayout.BeginHorizontal();
            GUILayout.Label("Quantity", GUILayout.Width(55f));
            _itemQuantityText = GUILayout.TextField(_itemQuantityText, GUILayout.Width(100f));
            if (GUILayout.Button("Add Item", GUILayout.Width(100f)))
            {
                AddSelectedItem();
            }

            GUILayout.EndHorizontal();
        }

        private void HandleWindowResize()
        {
            Event currentEvent = Event.current;
            Vector2 mousePosition = currentEvent.mousePosition;
            Rect resizeHandle = new Rect(
                _windowRect.xMax - ResizeHandleSize,
                _windowRect.yMax - ResizeHandleSize,
                ResizeHandleSize,
                ResizeHandleSize);

            if (currentEvent.type == EventType.MouseDown && currentEvent.button == 0 && resizeHandle.Contains(mousePosition))
            {
                _resizingWindow = true;
                _resizeStartMousePosition = mousePosition;
                _resizeStartSize = _windowRect.size;
                currentEvent.Use();
            }
            else if (_resizingWindow && currentEvent.type == EventType.MouseDrag)
            {
                Vector2 sizeChange = mousePosition - _resizeStartMousePosition;
                _windowRect.width = Mathf.Max(MinimumWindowWidth, _resizeStartSize.x + sizeChange.x);
                _windowRect.height = Mathf.Max(MinimumWindowHeight, _resizeStartSize.y + sizeChange.y);
                currentEvent.Use();
            }
            else if (_resizingWindow && currentEvent.type == EventType.MouseUp)
            {
                _resizingWindow = false;
                currentEvent.Use();
            }
        }

        private void HandleInventoryWindowResize()
        {
            Event currentEvent = Event.current;
            Vector2 mousePosition = currentEvent.mousePosition;
            Rect resizeHandle = new Rect(
                _inventoryWindowRect.xMax - ResizeHandleSize,
                _inventoryWindowRect.yMax - ResizeHandleSize,
                ResizeHandleSize,
                ResizeHandleSize);

            if (currentEvent.type == EventType.MouseDown && currentEvent.button == 0 && resizeHandle.Contains(mousePosition))
            {
                _resizingInventoryWindow = true;
                _inventoryResizeStartMousePosition = mousePosition;
                _inventoryResizeStartSize = _inventoryWindowRect.size;
                currentEvent.Use();
            }
            else if (_resizingInventoryWindow && currentEvent.type == EventType.MouseDrag)
            {
                Vector2 sizeChange = mousePosition - _inventoryResizeStartMousePosition;
                _inventoryWindowRect.width = Mathf.Max(500f, _inventoryResizeStartSize.x + sizeChange.x);
                _inventoryWindowRect.height = Mathf.Max(MinimumWindowHeight, _inventoryResizeStartSize.y + sizeChange.y);
                currentEvent.Use();
            }
            else if (_resizingInventoryWindow && currentEvent.type == EventType.MouseUp)
            {
                _resizingInventoryWindow = false;
                currentEvent.Use();
            }
        }

        private void OpenInventoryWindow()
        {
            _inventoryVisible = true;
            if (_itemSearchResults.Count == 0)
            {
                SearchItems();
            }
        }

        private void SearchItems()
        {
            _itemSearchResults.Clear();
            _selectedItemIndex = -1;

            if (DataSys.Instan == null || DataSys.Instan.dataCfg == null || DataSys.Instan.dataCfg.items == null)
            {
                _statusText = "Item data is not initialized yet.";
                return;
            }

            string search = _itemSearchText.Trim();
            int itemId;
            bool isExactIdSearch = int.TryParse(search, out itemId);
            if (isExactIdSearch)
            {
                if (itemId >= 0 && itemId < DataSys.Instan.dataCfg.items.Length && DataSys.Instan.dataCfg.items[itemId] != null)
                {
                    _itemSearchResults.Add(itemId);
                    _selectedItemIndex = itemId;
                    _statusText = "Found item #" + itemId + ".";
                }
                else
                {
                    _statusText = "No item exists with ID " + itemId + ".";
                }

                return;
            }

            if (search.Length == 0)
            {
                _statusText = "Enter an item name or ID to search.";
                return;
            }

            Item[] items = DataSys.Instan.dataCfg.items;
            for (int index = 0; index < items.Length && _itemSearchResults.Count < 30; index++)
            {
                Item item = items[index];
                if (item != null && item.chName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _itemSearchResults.Add(item.index);
                }
            }

            if (_itemSearchResults.Count == 1)
            {
                _selectedItemIndex = _itemSearchResults[0];
            }

            _statusText = _itemSearchResults.Count + " item result" + ((_itemSearchResults.Count == 1) ? "" : "s") + " found.";
        }

        private void AddSelectedItem()
        {
            if (_selectedItemIndex < 0 || _selectedItemIndex >= DataSys.Instan.dataCfg.items.Length || DataSys.Instan.dataCfg.items[_selectedItemIndex] == null)
            {
                _statusText = "Select a valid item first.";
                return;
            }

            int quantity;
            if (!int.TryParse(_itemQuantityText, out quantity) || quantity < 1 || quantity > 9999)
            {
                _statusText = "Enter an item quantity from 1 to 9999.";
                return;
            }

            Item item = DataSys.Instan.dataCfg.items[_selectedItemIndex];
            ItemSys.AddItem(item.index, quantity, showTip: true);
            _statusText = "Added " + quantity + " x " + item.chName + " (#" + item.index + ").";
        }

        private static string ItemResultLabel(Item item)
        {
            return "#" + item.index + "  " + item.chName + "  " + QualityLabel(item.level) + "  [" + ItemCategoryName(item) + "]";
        }

        private static string ItemCategoryName(Item item)
        {
            string[] categories = new[] { "All", "Potion", "Gift", "Equipment", "Food", "Furniture", "Costume", "Special" };
            return (item.uiType >= 0 && item.uiType < categories.Length) ? categories[item.uiType] : "Other";
        }

        private static string QualityLabel(int level)
        {
            return "★" + (level + 1);
        }

        private static void DrawSectionHeader(string label)
        {
            GUILayout.Space(7f);
            GUILayout.Label(label, GUI.skin.box);
        }

        private static void DrawSelectorButtons(string[] labels, int selectedIndex, Action<int> select)
        {
            GUILayout.BeginHorizontal();
            for (int index = 0; index < labels.Length; index++)
            {
                bool isSelected = GUILayout.Toggle(index == selectedIndex, labels[index], "Button");
                if (isSelected && index != selectedIndex)
                {
                    select(index);
                }
            }

            GUILayout.EndHorizontal();
        }

        private void DrawHelperToggles()
        {
            bool highlightEnabled = GUILayout.Toggle(HighlightBirdDayAnswer.Value, " Highlight correct Bird Day math answer");
            if (highlightEnabled != HighlightBirdDayAnswer.Value)
            {
                HighlightBirdDayAnswer.Value = highlightEnabled;
                _statusText = highlightEnabled ? "Bird Day answer highlighting is enabled." : "Bird Day answer highlighting is disabled.";
            }

            bool showGiftQuality = GUILayout.Toggle(ShowBirdDayGiftQuality.Value, " Show Bird Day gift quality on the grid");
            if (showGiftQuality != ShowBirdDayGiftQuality.Value)
            {
                ShowBirdDayGiftQuality.Value = showGiftQuality;
                _statusText = showGiftQuality ? "Bird Day gift quality labels are enabled." : "Bird Day gift quality labels are disabled.";
            }

            bool forceLuckyWheelWin = GUILayout.Toggle(ForceLuckyWheelWin.Value, " Force selected lucky-wheel colour to win");
            if (forceLuckyWheelWin != ForceLuckyWheelWin.Value)
            {
                ForceLuckyWheelWin.Value = forceLuckyWheelWin;
                _statusText = forceLuckyWheelWin ? "Lucky-wheel wins are forced for the selected colour." : "Lucky-wheel outcomes are random.";
            }
        }

        private void DrawValueRow(string label, ref string value, Action<string> apply)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(100f));
            value = GUILayout.TextField(value, GUILayout.Width(190f));
            if (GUILayout.Button("Set", GUILayout.Width(70f)))
            {
                apply(value);
            }

            GUILayout.EndHorizontal();
        }

        private void SelectMainStat(int index)
        {
            _selectedMainStat = Mathf.Clamp(index, 0, MainStatCount - 1);
            _mainStatText = DauSys.NatureNum(_selectedMainStat).ToString();
        }

        private void SelectAttribute(int index)
        {
            _selectedAttribute = Mathf.Clamp(index, 0, AttributeCount - 1);
            _attributeText = DauSys.InAttriNum(_selectedAttribute).ToString();
        }

        private void SelectOtherStat(int index)
        {
            _selectedOtherStat = Mathf.Clamp(index, 0, 5);
            _otherStatText = GetOtherStatValue(_selectedOtherStat).ToString();
        }

        private void RefreshFields()
        {
            if (!GameStateAvailable())
            {
                _statusText = "Game data is not initialized yet.";
                return;
            }

            _moneyText = DataSys.Coin().ToString();
            _energyText = DataSys.energy.ToString();
            _maxEnergyText = DataSys.MaxEnergy().ToString();
            SelectMainStat(_selectedMainStat);
            SelectAttribute(_selectedAttribute);
            SelectOtherStat(_selectedOtherStat);
            _statusText = "Values refreshed from the current game state.";
        }

        private void SetMoney(string input)
        {
            int target;
            if (!TryReadNonNegativeInteger(input, "money", out target))
            {
                return;
            }

            long difference = (long)target - DataSys.Coin();
            if (difference < int.MinValue || difference > int.MaxValue)
            {
                _statusText = "The requested money change is outside the game's supported range.";
                return;
            }

            if (difference != 0L)
            {
                DataSys.AddCoin(BillType.otherIncome, (int)difference, true, false);
            }

            RefreshFields();
            _statusText = "Money updated.";
        }

        private void SetEnergy(string input)
        {
            int target;
            if (!TryReadNonNegativeInteger(input, "energy", out target))
            {
                return;
            }

            target = Mathf.Min(target, DataSys.MaxEnergy());
            DataSys.AddEnergy(target - DataSys.energy);
            RefreshFields();
            _statusText = "Energy updated.";
        }

        private void SetMaxEnergy(string input)
        {
            int target;
            if (!TryReadPositiveInteger(input, "maximum energy", out target))
            {
                return;
            }

            DataSys.Instan.SetMaxEnergy(target - Constant.defaultEnergy);
            DataSys.AddEnergy(0);
            RefreshFields();
            _statusText = "Maximum energy updated. Current energy was clamped if needed.";
        }

        private void SetSelectedMainStat(string input)
        {
            int target;
            if (!TryReadNonNegativeInteger(input, MainStatName(_selectedMainStat), out target))
            {
                return;
            }

            DauSys.AddNature(_selectedMainStat, target - DauSys.NatureNum(_selectedMainStat));
            RefreshFields();
            _statusText = MainStatName(_selectedMainStat) + " updated.";
        }

        private void SetSelectedAttribute(string input)
        {
            int target;
            if (!TryReadNonNegativeInteger(input, AttributeName(_selectedAttribute), out target))
            {
                return;
            }

            DauSys.AddInAttri(_selectedAttribute, target - DauSys.InAttriNum(_selectedAttribute));
            RefreshFields();
            _statusText = AttributeName(_selectedAttribute) + " updated.";
        }

        private void SetSelectedOtherStat(string input)
        {
            int target;
            if (!TryReadNonNegativeInteger(input, OtherStatName(_selectedOtherStat), out target))
            {
                return;
            }

            int difference = target - GetOtherStatValue(_selectedOtherStat);
            switch (_selectedOtherStat)
            {
                case 0:
                    DauSys.AddFame(difference);
                    break;
                case 1:
                    DauSys.AddDarkness(difference);
                    break;
                case 2:
                    DauSys.AddMood(difference);
                    break;
                case 3:
                    DauSys.AddPatient(difference);
                    break;
                case 4:
                    DauSys.AddInspiration(difference);
                    break;
                case 5:
                    if (MapLuckyField == null || MapSys.Instan == null)
                    {
                        _statusText = "Luck could not be updated because the game field was not found.";
                        return;
                    }

                    MapLuckyField.SetValue(MapSys.Instan, target);
                    break;
            }

            RefreshFields();
            _statusText = OtherStatName(_selectedOtherStat) + " updated.";
        }

        private static int GetOtherStatValue(int index)
        {
            switch (index)
            {
                case 0:
                    return DauSys.Fame();
                case 1:
                    return DauSys.Darkness();
                case 2:
                    return DauSys.Mood();
                case 3:
                    return DauSys.patient;
                case 4:
                    return DauSys.Inspiration();
                case 5:
                    return MapSys.Instan == null ? 0 : MapSys.Instan.Lucky();
                default:
                    return 0;
            }
        }

        private static string MainStatName(int index)
        {
            return new[] { "STR", "INT", "EMO", "IMG" }[index];
        }

        private static string AttributeName(int index)
        {
            return new[] { "STAMINA", "MIND", "CHARISMA" }[index];
        }

        private static string OtherStatName(int index)
        {
            return new[] { "Fame", "Darkness", "Mood", "Patience", "Inspiration", "Luck" }[index];
        }

        private bool TryReadNonNegativeInteger(string input, string label, out int value)
        {
            if (!int.TryParse(input, out value) || value < 0)
            {
                _statusText = "Enter a whole " + label + " value of zero or greater.";
                return false;
            }

            return true;
        }

        private bool TryReadPositiveInteger(string input, string label, out int value)
        {
            if (!int.TryParse(input, out value) || value < 1)
            {
                _statusText = "Enter a whole " + label + " value of at least 1.";
                return false;
            }

            return true;
        }

        private static bool GameStateAvailable()
        {
            return DataSys.Instan != null && UiSys.Instan != null;
        }

        internal void LogWarning(string message)
        {
            Logger.LogWarning(message);
        }
    }
}