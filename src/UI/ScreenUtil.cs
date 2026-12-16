using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace StationLogicRules
{
    public static class NativeScreen
    {
        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        public static int PhysicalWidth
        {
            get
            {
                try { return GetSystemMetrics(0); } catch { return Screen.width; }
            }
        }

        public static int PhysicalHeight
        {
            get
            {
                try { return GetSystemMetrics(1); } catch { return Screen.height; }
            }
        }
    }
}
