using System;
using System.Reflection;
using HarmonyLib;

namespace VolcanoPrincessHelper
{
    internal static class PatchSetup
    {
        internal static bool MathReady { get; private set; }
        internal static bool GiftsReady { get; private set; }
        internal static bool WheelReady => wheelInstalled && LuckyWheelPatch.Verified;
        private static bool wheelInstalled;

        internal static void Install(Harmony harmony)
        {
            GameState.Reset();
            Try("Data reset", () => harmony.Patch(Target(typeof(GameManager), "InitializationData"),
                prefix: new HarmonyMethod(typeof(GameState), nameof(GameState.Reset))));
            Try("Load start", () => harmony.Patch(Target(typeof(SaveSys), "SureLoadGame"),
                prefix: new HarmonyMethod(typeof(GameState), nameof(GameState.Reset))));
            Try("Save change", () => harmony.Patch(Target(typeof(SaveSys), "LoadGame", typeof(int)),
                prefix: new HarmonyMethod(typeof(GameState), nameof(GameState.Reset))));
            Try("Title", () => harmony.Patch(Target(typeof(UiSys), "OpenTitleWnd", typeof(bool), typeof(bool)),
                prefix: new HarmonyMethod(typeof(GameState), nameof(GameState.TitleChanged))));
            Try("Game readiness", () => harmony.Patch(Target(typeof(DataSys), "TransTurn", typeof(bool)),
                postfix: new HarmonyMethod(typeof(GameState), nameof(GameState.TurnStarted))));

            Try("Math input", () => harmony.Patch(Target(typeof(FeastSys), "Update"),
                prefix: new HarmonyMethod(typeof(InputPatch), nameof(InputPatch.AllowPointer))));
            Try("Movement input", () => harmony.Patch(Target(typeof(sceneMove), "ClickTarget"),
                prefix: new HarmonyMethod(typeof(InputPatch), nameof(InputPatch.AllowPointer))));
            Try("Chat input", () =>
            {
                Field(typeof(ChatSys), "showingChat", typeof(bool));
                harmony.Patch(Target(typeof(ChatSys), "Update"),
                    prefix: new HarmonyMethod(typeof(InputPatch), nameof(InputPatch.AllowChatUpdate)));
            });
            Try("Delayed chat skip", () => harmony.Patch(Target(typeof(ChatSys), "SkipToNextChat"),
                prefix: new HarmonyMethod(typeof(InputPatch), nameof(InputPatch.AllowKeyboard))));

            MathReady = Try("Bird Day math", () => BirdDayMathPatch.Install(harmony));
            GiftsReady = Try("Bird Day gifts", () => BirdDayGiftQualityPatch.Install(harmony));
            wheelInstalled = Try("Lucky wheel", () => LuckyWheelPatch.Install(harmony));
        }

        internal static MethodInfo Target(Type type, string name, params Type[] args)
        {
            return AccessTools.DeclaredMethod(type, name, args) ?? throw new MissingMethodException(type.Name, name);
        }

        internal static FieldInfo Field(Type type, string name, Type expected)
        {
            var field = AccessTools.DeclaredField(type, name);
            if (field == null || field.IsStatic || field.FieldType != expected)
                throw new MissingFieldException(type.Name, name);
            return field;
        }

        private static bool Try(string feature, Action install)
        {
            try { install(); return true; }
            catch (Exception ex)
            {
                Plugin.Instance.LogWarning(feature + " patch unavailable: " + ex.GetBaseException().Message);
                return false;
            }
        }
    }
}