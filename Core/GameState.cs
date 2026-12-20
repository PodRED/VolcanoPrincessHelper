using System;
using UnityEngine;

namespace VolcanoPrincessHelper
{
    internal static class GameState
    {
        // Title and collection screens reuse the gameplay singletons (and can set turn).
        private static DataSys session;

        internal static bool Ready
        {
            get
            {
                if (session == null || session != DataSys.Instan || session.dataCfg == null ||
                    UiSys.Instan == null || DauSys.Instan == null || MapSys.Instan == null ||
                    NpcSys.Instan == null || DataSys.Turn() <= 0 || DataSys.Turn() > Constant.totalTurn)
                    return false;

                Transform[] panels = UiSys.Instan.uiTrans;
                if (panels == null || panels.Length <= 49 || panels[49] == null ||
                    panels[7] == null || panels[7].gameObject.activeSelf) return false;

                Transform title = panels[49].Find("title");
                Transform saves = panels[49].Find("saveWnd");
                return title != null && !title.gameObject.activeSelf &&
                       saves != null && !saves.gameObject.activeSelf;
            }
        }

        internal static void TurnStarted(DataSys __instance) => session = __instance;

        internal static void TitleChanged(bool __0)
        {
            if (__0) Reset();
        }

        internal static void Reset()
        {
            session = null;
            try { Plugin.ResetSession(); }
            catch (Exception ex) { Plugin.Instance.LogWarning("Session reset failed: " + ex.Message); }
        }
    }
}