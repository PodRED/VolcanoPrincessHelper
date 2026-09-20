using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace VolcanoPrincessHelper
{
    [HarmonyPatch(typeof(FeastSys), "UpdateMathQues")]
    internal static class BirdDayMathPatch
    {
        private static readonly FieldInfo CorrectAnswerIndexField = AccessTools.Field(typeof(FeastSys), "tempQueAns");

        private static void Postfix(FeastSys __instance)
        {
            if (Plugin.HighlightBirdDayAnswer == null || !Plugin.HighlightBirdDayAnswer.Value)
            {
                return;
            }

            try
            {
                int correctAnswerIndex = (int)CorrectAnswerIndexField.GetValue(__instance);
                if (correctAnswerIndex < 0 || correctAnswerIndex > 2 || UiSys.Instan == null)
                {
                    return;
                }

                Transform answerTransform = UiSys.Instan.uiTrans[58].Find("test/select/num");
                Text answerText = answerTransform == null ? null : answerTransform.GetComponent<Text>();
                if (answerText == null)
                {
                    LogWarning("Bird Day answer text was not found at UI path test/select/num.");
                    return;
                }

                string answerTextValue = answerText.text.Replace("\r", string.Empty);
                bool hasTrailingNewline = answerTextValue.EndsWith("\n", StringComparison.Ordinal);
                string[] answers = answerTextValue.TrimEnd('\n').Split('\n');
                if (answers.Length < 3)
                {
                    LogWarning("Bird Day answer text did not contain three answer lines.");
                    return;
                }

                answers[correctAnswerIndex] = "<color=#D9A441>★</color> " + answers[correctAnswerIndex];
                answerText.text = string.Join("\n", answers) + (hasTrailingNewline ? "\n" : string.Empty);
            }
            catch (Exception exception)
            {
                LogWarning("Could not highlight the Bird Day math answer: " + exception.Message);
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