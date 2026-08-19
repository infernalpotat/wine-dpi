using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using AffinityPluginLoader;
using AffinityPluginLoader.Core;
using AffinityPluginLoader.Settings;
using HarmonyLib;

namespace WineDpi
{
    public class WineDpiPlugin : AffinityPlugin
    {
        public const string PluginId = "wine-dpi";
        public const string DpiKey = "dpi";

        static readonly int[] Presets = { 96, 120, 144, 168, 192, 240, 288 };

        public override PluginSettingsDefinition DefineSettings()
        {
            int current = WineDpiRegistry.Read();
            var options = BuildOptions(current);

            return new PluginSettingsDefinition(PluginId)
                .AddSection("Display")
                .AddEnum(
                    DpiKey,
                    "Interface DPI",
                    options,
                    defaultValue: current.ToString(CultureInfo.InvariantCulture),
                    restartRequired: true,
                    description: "Wine interface scale. **96** is 100%, **120** is 125%, **144** is 150%, **192** is 200%.\nThe current session does not rescale. Close preferences, then restart Affinity. If the old size remains, wineserver is probably still running — see the README.")
                .AddInlineMutedText("This writes Wine's LogPixels registry values for this prefix.");
        }

        public override void OnLoad(IPluginContext context)
        {
            Apply(context.Settings, "startup");
        }

        public override void OnPatch(Harmony harmony, IPluginContext context)
        {
            context.Patch("Apply DPI when preferences are saved", h =>
            {
                var save = typeof(SettingsStore).GetMethod(nameof(SettingsStore.Save));
                if (save == null)
                    throw new MissingMethodException(typeof(SettingsStore).FullName, nameof(SettingsStore.Save));

                h.Patch(save, postfix: new HarmonyMethod(typeof(WineDpiPlugin), nameof(SavePostfix)));
            });
        }

        public static void SavePostfix(SettingsStore __instance)
        {
            if (__instance == null || string.IsNullOrEmpty(__instance.FilePath))
                return;

            var fileName = Path.GetFileName(__instance.FilePath);
            if (!fileName.Equals(PluginId + ".toml", StringComparison.OrdinalIgnoreCase))
                return;

            Apply(__instance, "preferences save");
        }

        static void Apply(SettingsStore store, string reason)
        {
            if (store == null)
                return;

            try
            {
                var raw = store.GetEffectiveValue<string>(DpiKey);
                if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int dpi))
                {
                    Logger.Warning($"Ignoring invalid DPI setting '{raw}'");
                    return;
                }

                if (dpi < WineDpiRegistry.MinDpi || dpi > WineDpiRegistry.MaxDpi)
                {
                    Logger.Warning($"Ignoring out-of-range DPI {dpi}");
                    return;
                }

                int existing = WineDpiRegistry.Read();
                if (existing == dpi)
                {
                    Logger.Info($"Wine DPI already {dpi} ({reason})");
                    return;
                }

                WineDpiRegistry.Write(dpi);
                Logger.Info($"Set Wine DPI to {dpi} from {existing} ({reason})");
            }
            catch (Exception ex)
            {
                Logger.Error("Failed to apply Wine DPI", ex);
            }
        }

        static List<EnumOption> BuildOptions(int current)
        {
            var values = Presets.ToList();
            if (!values.Contains(current))
                values.Insert(0, current);

            return values.Select(dpi =>
            {
                int percent = (int)Math.Round(dpi * 100.0 / WineDpiRegistry.DefaultDpi);
                return new EnumOption(
                    dpi.ToString(CultureInfo.InvariantCulture),
                    $"{dpi} ({percent}%)");
            }).ToList();
        }
    }
}
