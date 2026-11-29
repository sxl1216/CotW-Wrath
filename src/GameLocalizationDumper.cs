using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Kingmaker.Modding;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CallOfTheWild.Wrath.Prototype
{
    // Temporary diagnostic helper: writes the full in-game authored English
    // string table (PsychicAssets.Strings) to a JSON file in the mod folder so
    // it can be merged into the Localization-QL master. Runs entirely inside
    // the real game process, which is the only environment that can construct
    // every native blueprint the modules need. Disable by flipping Enabled.
    internal static class GameLocalizationDumper
    {
        // Disabled after the 2026-11-19 master merge. Flip to true to re-enable
        // the in-game full-string-table export when it is needed again.
        internal const bool Enabled = false;
        internal const string FileName = "authored-strings-export.json";
        private static int lastCount = -1;

        internal static void TryDump(OwlcatModification mod)
        {
            if (!Enabled || mod == null) return;
            try
            {
                var assetsType = typeof(PsychicAssets);
                var field = assetsType.GetField("Strings", BindingFlags.Static | BindingFlags.NonPublic);
                if (field == null) { mod.Logger.Error(" Dumper: Strings field not found."); return; }
                var strings = field.GetValue(null) as Dictionary<string, string>;
                if (strings == null) { mod.Logger.Error(" Dumper: Strings dictionary null."); return; }

                var array = new JArray(strings
                    .OrderBy(p => p.Key, StringComparer.Ordinal)
                    .Select(p => new JObject
                    {
                        ["Key"] = p.Key,
                        ["ProcessTemplates"] = false,
                        ["enGB"] = p.Value,
                        ["zhCN"] = p.Value
                    }));
                // Re-export only when the table actually grew (retry modules may
                // register later); this keeps the file complete without log spam.
                if (strings.Count == lastCount) return;
                lastCount = strings.Count;
                var path = Path.Combine(mod.Path, FileName);
                File.WriteAllText(path, array.ToString(Formatting.Indented) + "\n", new System.Text.UTF8Encoding(false));
                var newModKeys = strings.Keys.Count(k => k.StartsWith("cotw-wrath.psychic.full.", StringComparison.Ordinal));
                mod.Logger.Log(" LOCALIZATION EXPORT: wrote " + array.Count + " entries (" + newModKeys + " authored) to " + path);
            }
            catch (Exception exception)
            {
                try { mod.Logger.Error(" LOCALIZATION EXPORT failed: " + exception); } catch { }
            }
        }
    }
}
