using System;
using System.Reflection;
using HarmonyLib;

namespace StationLogicRules
{
    internal static class CameraZoomGuard
    {
        private static bool applied;

        public static void Apply()
        {
            if (applied) return;
            try
            {
                MethodBase zoomIn = AccessTools.Method(typeof(VFInput), "get__cameraZoomIn");
                MethodBase zoomOut = AccessTools.Method(typeof(VFInput), "get__cameraZoomOut");
                if (zoomIn == null || zoomOut == null)
                {
                    Plugin.LogWarning("Camera zoom guard skipped: VFInput zoom getters not found.");
                    return;
                }

                Harmony harmony = new Harmony(ModInfo.GUID + ".cameraZoom");
                HarmonyMethod postfix = new HarmonyMethod(typeof(CameraZoomGuard), nameof(ZoomPostfix));
                harmony.Patch(zoomIn, postfix: postfix);
                harmony.Patch(zoomOut, postfix: postfix);
                applied = true;
                Plugin.LogInfo("Mouse-wheel camera zoom is blocked while the mod window is open.");
            }
            catch (Exception e)
            {
                Plugin.LogWarning("Camera zoom guard failed: " + e.Message);
            }
        }

        private static void ZoomPostfix(ref float __result)
        {
            try
            {
                if (Plugin.Instance != null && Plugin.Instance.UI != null && Plugin.Instance.UI.IsVisible)
                {
                    __result = 0f;
                }
            }
            catch { }
        }
    }
}
