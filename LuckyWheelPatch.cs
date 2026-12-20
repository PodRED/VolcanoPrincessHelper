using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace VolcanoPrincessHelper
{
    internal static class LuckyWheelPatch
    {
        private static FieldInfo selectedColourField;
        internal static bool Verified { get; private set; }

        internal static void Install(Harmony harmony)
        {
            Verified = false;
            selectedColourField = PatchSetup.Field(typeof(FeastSys), "chooseDialIndex", typeof(int));
            var iterator = PatchSetup.Target(typeof(FeastSys), "BirdFeastEnu");
            var moveNext = AccessTools.EnumeratorMoveNext(iterator);
            if (moveNext == null || moveNext.DeclaringType.DeclaringType != typeof(FeastSys))
                throw new System.MissingMethodException("BirdFeastEnu.MoveNext");
            harmony.Patch(moveNext, transpiler: new HarmonyMethod(typeof(LuckyWheelPatch), nameof(Transpiler)));
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            Verified = false;
            var code = new List<CodeInstruction>(instructions);
            var range = PatchSetup.Target(typeof(Random), "Range", typeof(int), typeof(int));
            var angle = PatchSetup.Target(typeof(LuckyWheelPatch), nameof(GetLuckyWheelAngle), typeof(int));
            int match = -1;
            int count = 0;
            for (int i = 2; i < code.Count; i++)
            {
                if (!code[i - 2].LoadsConstant(0L) || !code[i - 1].LoadsConstant(360L) ||
                    !code[i].Calls(range)) continue;
                match = i;
                count++;
            }

            // Verify the iterator stores angle and immediately computes 720 + angle.
            if (count != 1 || match + 6 >= code.Count || code[match + 1].opcode != OpCodes.Stfld ||
                !(code[match + 1].operand is FieldInfo field) || field.FieldType != typeof(int) ||
                !code[match + 3].LoadsConstant(720L) || code[match + 5].opcode != OpCodes.Ldfld ||
                !field.Equals(code[match + 5].operand) || code[match + 6].opcode != OpCodes.Add)
            {
                Plugin.Instance.LogWarning("Lucky wheel disabled: expected one Random.Range(0, 360) angle store.");
                return code;
            }
            code.Insert(match + 1, new CodeInstruction(OpCodes.Call, angle));
            Verified = true;
            return code;
        }

        private static int GetLuckyWheelAngle(int originalAngle)
        {
            try
            {
                if (!PatchSetup.WheelReady || Plugin.ForceLuckyWheelWin?.Value != true || FeastSys.Instan == null)
                    return originalAngle;

                switch ((int)selectedColourField.GetValue(FeastSys.Instan))
                {
                    case 0: return 45;
                    case 1: return 250;
                    case 2: return 180;
                    default: return originalAngle;
                }
            }
            catch (System.Exception ex)
            {
                Verified = false;
                Plugin.Instance.LogWarning("Lucky wheel disabled: " + ex.Message);
                return originalAngle;
            }
        }
    }
}