using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace CallOfTheWild.Wrath.Prototype
{
    // The game builds ability tooltips by implicitly converting a blueprint's
    // LocalizedDuration / LocalizedSavingThrow (and a few sibling fields) to a
    // string. LocalizedString.op_Implicit returns the literal "<null>" for a null
    // LocalizedString, and the tooltip templates only skip a line for null/empty
    // strings -- so abilities without an explicit duration or saving throw show a
    // spurious "<null>" entry. Normalise that sentinel back to the empty string
    // after the game fills the template, so the existing IsNullOrEmpty guards
    // hide the row entirely. This is presentation-only; no blueprint is changed.
    [HarmonyPatch(typeof(Kingmaker.UI.MVVM._VM.Tooltip.Templates.TooltipTemplateAbility), "Prepare")]
    internal static class TooltipNullPresentation0085
    {
        private static readonly FieldInfo[] StringFields = typeof(Kingmaker.UI.MVVM._VM.Tooltip.Templates.TooltipTemplateAbility)
            .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Where(f => f.FieldType == typeof(string) && !f.IsInitOnly)
            .ToArray();

        private static readonly FieldInfo DurationField = typeof(Kingmaker.UI.MVVM._VM.Tooltip.Templates.TooltipTemplateAbility)
            .GetField("m_Duration", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        private static void Postfix(object __instance)
        {
            if (__instance == null) return;
            foreach (var field in StringFields)
            {
                if ((string)field.GetValue(__instance) == "<null>")
                    field.SetValue(__instance, string.Empty);
            }

            if (DurationField != null)
            {
                var duration = ((string)DurationField.GetValue(__instance))?.Trim();
                if (string.Equals(duration, "Instantaneous", StringComparison.OrdinalIgnoreCase) || duration == "立即")
                    DurationField.SetValue(__instance, string.Empty);
            }
        }
    }
}
