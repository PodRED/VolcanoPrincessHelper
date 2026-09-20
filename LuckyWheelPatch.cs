using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace VolcanoPrincessHelper
{
    [HarmonyPatch]
    internal static class LuckyWheelPatch
    {
        private static readonly FieldInfo SelectedColourField = AccessTools.Field(typeof(FeastSys), "chooseDialIndex");
        private static readonly MethodInfo RandomRangeIntMethod = AccessTools.Method(typeof(Random), "Range", new[] { typeof(int), typeof(int) });
        private static readonly MethodInfo GetLuckyWheelAngleMethod = AccessTools.Method(typeof(LuckyWheelPatch), nameof(GetLuckyWheelAngle));

        private static MethodBase TargetMethod()
        {
            foreach (System.Type nestedType in typeof(FeastSys).GetNestedTypes(BindingFlags.NonPublic))
            {
                if (nestedType.Name.StartsWith("<BirdFeastEnu>", System.StringComparison.Ordinal))
                {
                    return AccessTools.Method(nestedType, "MoveNext");
                }
            }

            return null;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            foreach (CodeInstruction instruction in instructions)
            {
                yield return instruction;
                if (instruction.Calls(RandomRangeIntMethod))
                {
                    yield return new CodeInstruction(OpCodes.Call, GetLuckyWheelAngleMethod);
                }
            }
        }

        private static int GetLuckyWheelAngle(int originalAngle)
        {
            if (Plugin.ForceLuckyWheelWin == null || !Plugin.ForceLuckyWheelWin.Value || FeastSys.Instan == null || SelectedColourField == null)
            {
                return originalAngle;
            }

            int selectedColour = (int)SelectedColourField.GetValue(FeastSys.Instan);
            switch (selectedColour)
            {
                case 0:
                    return 45;
                case 1:
                    return 250;
                case 2:
                    return 180;
                default:
                    return originalAngle;
            }
        }
    }
}