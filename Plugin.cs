using System;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

namespace VolcanoPrincessHelper
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.volcanoprincess.helper";
        public const string PluginName = "Volcano Princess Helper";
        public const string PluginVersion = "3.0.0";
        internal static Plugin Instance { get; private set; }
        internal static ConfigEntry<bool> HighlightBirdDayAnswer, ShowBirdDayGiftQuality, ForceLuckyWheelWin;
        private Harmony harmony;
        private HelperConfig options;
        private HelperWindow window;
        internal static bool BlockPointer => Instance != null && Instance.window != null && Instance.window.BlockPointer;
        internal static bool BlockKeyboard => Instance != null && Instance.window != null && Instance.window.BlockKeyboard;

        private void Awake()
        {
            Instance = this;
            options = new HelperConfig(Config);
            HighlightBirdDayAnswer = Config.Bind("Bird Day", "HighlightCorrectMathAnswer", false, "Mark the correct math answer.");
            ShowBirdDayGiftQuality = Config.Bind("Bird Day", "ShowGiftQuality", false, "Show quality on unopened gifts.");
            ForceLuckyWheelWin = Config.Bind("Bird Day", "ForceLuckyWheelWin", false, "Land on the selected colour.");
            harmony = new Harmony(PluginGuid);
            PatchSetup.Install(harmony);
            Logger.LogInfo(PluginName + " " + PluginVersion + " loaded. Press " + options.Toggle.Value + " after loading a game.");
        }

        private void Update()
        {
            try
            {
                if (window == null && !options.Toggle.Value.IsDown()) return;
                if (!GameState.Ready || EventSystem.current == null)
                {
                    if (window == null) Logger.LogInfo("Load a game before opening the helper.");
                    ResetSession();
                    return;
                }
                if (window == null) window = new HelperWindow(options);
                if (!window.Rebinding && options.Toggle.Value.IsDown()) window.Toggle();
                window.Update();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex);
                ResetSession();
            }
        }

        internal static void ResetSession()
        {
            if (Instance == null) return;
            Instance.window?.Dispose();
            Instance.window = null;
        }

        private void OnDestroy()
        {
            ResetSession();
            harmony?.UnpatchSelf();
            Instance = null;
        }

        internal void LogWarning(string message) => Logger.LogWarning(message);
    }
}