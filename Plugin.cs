using System;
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
        public const string PluginVersion = "1.0.0";

        internal static Plugin Instance { get; private set; }
        internal static ConfigEntry<bool> HighlightBirdDayAnswer { get; private set; }
        internal static ConfigEntry<bool> ShowBirdDayGiftQuality { get; private set; }
        internal static ConfigEntry<bool> ForceLuckyWheelWin { get; private set; }

        private ConfigEntry<KeyboardShortcut> _togglePanelShortcut;
        private Rect _windowRect = new Rect(24f, 24f, 370f, 310f);
        private bool _panelVisible;
        private string _moneyText = string.Empty;
        private string _energyText = string.Empty;
        private string _maxEnergyText = string.Empty;
        private string _moodText = string.Empty;
        private string _statusText = "Open the panel after loading a save or starting a new game.";

        private void Awake()
        {
            Instance = this;
            _togglePanelShortcut = Config.Bind("General", "TogglePanel", new KeyboardShortcut(KeyCode.F8), "Show or hide the helper panel.");
            HighlightBirdDayAnswer = Config.Bind("Bird Day", "HighlightCorrectMathAnswer", false, "Prefix the correct Bird Day math answer with a green marker.");
            ShowBirdDayGiftQuality = Config.Bind("Bird Day", "ShowGiftQuality", false, "Show each unopened Bird Day gift's quality level on the gift grid.");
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
                _windowRect = GUILayout.Window(GetInstanceID(), _windowRect, DrawWindow, PluginName);
            }
        }

        private void SetPanelVisible(bool visible)
        {
            _panelVisible = visible;
            if (_panelVisible)
            {
                RefreshFields();
            }
        }

        private void DrawWindow(int windowId)
        {
            GUILayout.BeginVertical();

            if (!GameStateAvailable())
            {
                GUILayout.Label("Game data is not initialized yet.");
                GUILayout.Label("Load or start a game, then press F8 again.");
                if (GUILayout.Button("Hide"))
                {
                    SetPanelVisible(false);
                }

                GUILayout.EndVertical();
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

            GUILayout.EndHorizontal();

            DrawValueRow("Money", ref _moneyText, SetMoney);
            DrawValueRow("Energy", ref _energyText, SetEnergy);
            DrawValueRow("Max energy", ref _maxEnergyText, SetMaxEnergy);
            DrawValueRow("Mood", ref _moodText, SetMood);

            GUILayout.Space(6f);
            bool highlightEnabled = GUILayout.Toggle(HighlightBirdDayAnswer.Value, " Highlight correct Bird Day math answer");
            if (highlightEnabled != HighlightBirdDayAnswer.Value)
            {
                HighlightBirdDayAnswer.Value = highlightEnabled;
                _statusText = highlightEnabled
                    ? "Bird Day answer highlighting is enabled."
                    : "Bird Day answer highlighting is disabled.";
            }

            bool showGiftQuality = GUILayout.Toggle(ShowBirdDayGiftQuality.Value, " Show Bird Day gift quality on the grid");
            if (showGiftQuality != ShowBirdDayGiftQuality.Value)
            {
                ShowBirdDayGiftQuality.Value = showGiftQuality;
                _statusText = showGiftQuality
                    ? "Bird Day gift quality labels are enabled."
                    : "Bird Day gift quality labels are disabled.";
            }

            bool forceLuckyWheelWin = GUILayout.Toggle(ForceLuckyWheelWin.Value, " Force selected lucky-wheel colour to win");
            if (forceLuckyWheelWin != ForceLuckyWheelWin.Value)
            {
                ForceLuckyWheelWin.Value = forceLuckyWheelWin;
                _statusText = forceLuckyWheelWin
                    ? "Lucky-wheel wins are forced for the selected colour."
                    : "Lucky-wheel outcomes are random.";
            }

            GUILayout.Space(6f);
            GUILayout.Label(_statusText);
            GUILayout.Label("Use the game's normal Save command to persist changes.");
            GUILayout.EndVertical();
            GUI.DragWindow(new Rect(0f, 0f, 10000f, 20f));
        }

        private void DrawValueRow(string label, ref string value, Action<string> apply)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(90f));
            value = GUILayout.TextField(value, GUILayout.Width(170f));
            if (GUILayout.Button("Set", GUILayout.Width(70f)))
            {
                apply(value);
            }

            GUILayout.EndHorizontal();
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
            _moodText = DauSys.Mood().ToString();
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

        private void SetMood(string input)
        {
            int target;
            if (!TryReadNonNegativeInteger(input, "mood", out target))
            {
                return;
            }

            DauSys.AddMood(target - DauSys.Mood());
            RefreshFields();
            _statusText = "Mood updated.";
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