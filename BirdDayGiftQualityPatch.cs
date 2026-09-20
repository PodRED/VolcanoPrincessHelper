using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace VolcanoPrincessHelper
{
    [HarmonyPatch]
    internal static class BirdDayGiftQualityPatch
    {
        private const string QualityLabelName = "VolcanoPrincessHelperQuality";
        private static readonly FieldInfo AllGiftsField = AccessTools.Field(typeof(FeastSys), "allGifts");

        private static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(FeastSys), "DefaultGiftWnd");
        }

        private static void Postfix(FeastSys __instance)
        {
            if (Plugin.ShowBirdDayGiftQuality == null || !Plugin.ShowBirdDayGiftQuality.Value || AllGiftsField == null || UiSys.Instan == null)
            {
                return;
            }

            try
            {
                List<Item> gifts = AllGiftsField.GetValue(__instance) as List<Item>;
                Transform cells = UiSys.Instan.uiTrans[58].Find("gift/cells");
                if (gifts == null || cells == null)
                {
                    return;
                }

                int count = Mathf.Min(cells.childCount, gifts.Count);
                for (int index = 0; index < count; index++)
                {
                    Transform cell = cells.GetChild(index).Find("bg");
                    if (cell != null)
                    {
                        SetQualityLabel(cell, gifts[index].level);
                    }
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
                Text indexText = cell.Find("index").GetComponent<Text>();
                label.font = indexText.font;
                label.fontSize = 14;
                label.fontStyle = FontStyle.Bold;
                label.alignment = TextAnchor.MiddleCenter;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.verticalOverflow = VerticalWrapMode.Overflow;
                label.raycastTarget = false;
            }
            else
            {
                label = labelTransform.GetComponent<Text>();
            }

            string qualityStars = Func.Level(level);
            label.text = "<color=#D9A441>★" + qualityStars.Length + "</color>";
            labelTransform.gameObject.SetActive(true);
        }

        [HarmonyPatch(typeof(FeastSys), "ClickGift")]
        private static class HideQualityWhenGiftOpenedPatch
        {
            private static void Prefix(Transform ts)
            {
                if (ts == null)
                {
                    return;
                }

                Transform labelTransform = ts.Find(QualityLabelName);
                if (labelTransform != null)
                {
                    labelTransform.gameObject.SetActive(false);
                }
            }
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