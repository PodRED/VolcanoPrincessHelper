using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace VolcanoPrincessHelper
{
    internal static class BirdDayGiftQualityPatch
    {
        private const string QualityLabelName = "VolcanoPrincessHelperQuality";
        internal static void Install(Harmony harmony)
        {
            PatchSetup.Field(typeof(FeastSys), "allGifts", typeof(List<Item>));
            var open = PatchSetup.Target(typeof(FeastSys), "DefaultGiftWnd");
            var click = PatchSetup.Target(typeof(FeastSys), "ClickGift", typeof(Transform));
            harmony.Patch(click, postfix: new HarmonyMethod(typeof(BirdDayGiftQualityPatch), nameof(Opened)));
            harmony.Patch(open, postfix: new HarmonyMethod(typeof(BirdDayGiftQualityPatch), nameof(Postfix)));
        }

        private static void Postfix(List<Item> ___allGifts)
        {
            if (!PatchSetup.GiftsReady || UiSys.Instan == null) return;

            try
            {
                var panels = UiSys.Instan.uiTrans;
                if (panels == null || panels.Length <= 58 || panels[58] == null) return;
                Transform cells = panels[58].Find("gift/cells");
                if (cells == null) return;

                bool show = Plugin.ShowBirdDayGiftQuality?.Value == true;
                for (int i = 0; i < cells.childCount; i++)
                {
                    Transform slot = cells.GetChild(i);
                    Transform cell = slot.Find("bg");
                    if (cell == null) continue;
                    // ClickGift uses the slot name, not the current sibling order.
                    if (show && ___allGifts != null && int.TryParse(slot.name, out int index) &&
                        index >= 0 && index < ___allGifts.Count && ___allGifts[index] != null)
                        SetQualityLabel(cell, ___allGifts[index].level);
                    else
                        HideLabel(cell);
                }
            }
            catch (System.Exception exception)
            {
                LogWarning("Could not show Bird Day gift quality: " + exception.Message);
            }
        }

        private static void SetQualityLabel(Transform cell, int level)
        {
            Transform labelTransform = cell.Find(QualityLabelName);
            Text label;
            if (labelTransform == null)
            {
                Transform number = cell.Find("index");
                Text indexText = number == null ? null : number.GetComponent<Text>();
                if (indexText == null) return;
                GameObject labelObject = new GameObject(QualityLabelName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                labelTransform = labelObject.transform;
                labelTransform.SetParent(cell, false);

                RectTransform labelRect = (RectTransform)labelTransform;
                labelRect.anchorMin = new Vector2(1f, 1f);
                labelRect.anchorMax = new Vector2(1f, 1f);
                labelRect.pivot = new Vector2(1f, 1f);
                labelRect.anchoredPosition = new Vector2(-3f, -2f);
                labelRect.sizeDelta = new Vector2(40f, 20f);

                label = labelObject.GetComponent<Text>();
                label.raycastTarget = false;
                label.font = indexText.font;
                label.fontSize = 14;
                label.fontStyle = FontStyle.Bold;
                label.alignment = TextAnchor.MiddleCenter;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Overflow;
            }
            else
            {
                label = labelTransform.GetComponent<Text>();
                if (label == null) return;
            }

            string qualityStars = Func.Level(level);
            label.text = "<color=#D9A441>★" + qualityStars.Length + "</color>";
            labelTransform.gameObject.SetActive(true);
        }

        private static void HideLabel(Transform cell)
        {
            Transform label = cell.Find(QualityLabelName);
            if (label != null) label.gameObject.SetActive(false);
        }

        private static void Opened(Transform __0)
        {
            if (!PatchSetup.GiftsReady || __0 == null) return;
            try { HideLabel(__0); }
            catch (System.Exception ex) { LogWarning("Could not hide gift quality: " + ex.Message); }
        }

        private static void LogWarning(string message)
        {
            if (Plugin.Instance != null)
            {
                Plugin.Instance.LogWarning(message);
            }
        }
    }
}