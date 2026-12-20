using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace VolcanoPrincessHelper
{
    internal static class BirdDayMathPatch
    {
        internal static void Install(Harmony harmony)
        {
            PatchSetup.Field(typeof(FeastSys), "tempQueAns", typeof(int));
            PatchSetup.Field(typeof(FeastSys), "quesNum", typeof(int));
            harmony.Patch(PatchSetup.Target(typeof(FeastSys), "UpdateMathQues"),
                postfix: new HarmonyMethod(typeof(BirdDayMathPatch), nameof(Postfix)));
        }

        private static void Postfix(int ___tempQueAns, int ___quesNum)
        {
            if (!PatchSetup.MathReady || ___quesNum <= 0 || Plugin.HighlightBirdDayAnswer?.Value != true)
            {
                return;
            }

            try
            {
                int correctAnswerIndex = ___tempQueAns;
                if (correctAnswerIndex < 0 || correctAnswerIndex > 2 || UiSys.Instan == null)
                {
                    return;
                }

                var panels = UiSys.Instan.uiTrans;
                if (panels == null || panels.Length <= 58 || panels[58] == null) return;
                Transform answerTransform = panels[58].Find("test/select/num");
                Text answerText = answerTransform == null ? null : answerTransform.GetComponent<Text>();
                if (answerText == null)
                {
                    LogWarning("Bird Day answer text was not found at UI path test/select/num.");
                    return;
                }

                string answerTextValue = answerText.text.Replace("\r", string.Empty);
                bool hasTrailingNewline = answerTextValue.EndsWith("\n", StringComparison.Ordinal);
                string[] answers = answerTextValue.TrimEnd('\n').Split('\n');
                if (answers.Length != 3)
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