using System;
using Microsoft.Win32;
using AffinityPluginLoader.Core;

namespace WineDpi
{
    internal static class WineDpiRegistry
    {
        internal const int MinDpi = 72;
        internal const int MaxDpi = 480;
        internal const int DefaultDpi = 96;

        const string WineFontsPath = @"Software\Wine\Fonts";
        const string DesktopPath = @"Control Panel\Desktop";
        const string HardwareFontsPath = @"System\CurrentControlSet\Hardware Profiles\Current\Software\Fonts";
        const string ValueName = "LogPixels";

        internal static int Read()
        {
            return ReadFrom(Registry.CurrentUser, WineFontsPath)
                ?? ReadFrom(Registry.CurrentUser, DesktopPath)
                ?? ReadFrom(Registry.LocalMachine, HardwareFontsPath)
                ?? DefaultDpi;
        }

        internal static void Write(int dpi)
        {
            if (dpi < MinDpi || dpi > MaxDpi)
                throw new ArgumentOutOfRangeException(nameof(dpi), dpi, $"DPI must be between {MinDpi} and {MaxDpi}.");

            SetDword(Registry.CurrentUser, WineFontsPath, dpi);
            SetDword(Registry.CurrentUser, DesktopPath, dpi);
            SetDword(Registry.LocalMachine, HardwareFontsPath, dpi);
            Logger.Info($"Wrote Wine LogPixels={dpi}");
        }

        static int? ReadFrom(RegistryKey root, string path)
        {
            try
            {
                using (var key = root.OpenSubKey(path, writable: false))
                {
                    var value = key?.GetValue(ValueName);
                    if (value == null)
                        return null;

                    int dpi = Convert.ToInt32(value);
                    if (dpi < MinDpi || dpi > MaxDpi)
                        return null;
                    return dpi;
                }
            }
            catch (Exception ex)
            {
                Logger.Warning($"Could not read {root.Name}\\{path}\\{ValueName}: {ex.Message}");
                return null;
            }
        }

        static void SetDword(RegistryKey root, string path, int dpi)
        {
            using (var key = root.CreateSubKey(path, writable: true))
            {
                if (key == null)
                    throw new InvalidOperationException($"Could not open registry key {root.Name}\\{path}");
                key.SetValue(ValueName, dpi, RegistryValueKind.DWord);
            }
        }
    }
}
