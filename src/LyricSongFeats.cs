// Lyric Spell (诗歌法术) & Metamagic Song (超魔之歌) feats — original Wrath content.
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Parts;
using static CallOfTheWild.Wrath.Prototype.PsychicAssets;

namespace CallOfTheWild.Wrath.Prototype
{
    internal static class LyricSongFeats
    {
        internal const string ModuleName = "Lyric Spell & Metamagic Song";

        private const string BardicPerformanceFactId = SublimeChord.BardicPerformanceResourceFactId;
        private const string RagingSongFactId = SublimeChord.RagingSongFeatureId;
        private const string BardicPerformanceResourceId = SublimeChord.BardicPerformanceResourceId;
        private const string RagingSongResourceId = SublimeChord.RagingSongResourceId;

        private const string LyricSpellDescription =
            "你可以引导吟唱的力量进入法术，允许你花费每日表演轮数来施法。\n" +
            "先决条件：诗人的吟游表演或歌者的战怒之歌能力，沟通 9 级，能够自发施展 2 级奥术。\n" +
            "效果：开启此持久开关后，当你施展已知且能够自发施展的奥术（1 环及以上）时，不再消耗法术位，改为消耗 1 + 法术环级 轮每日表演轮数（例如 3 级法术消耗 4 轮表演轮数）。你依然需要消耗对应的动作来施法；表演轮数不足时无法施放。";

        private const string MetamagicSongDescription =
            "你可以将你的吟唱力量注入魔法中，让你可以通过消耗表演轮数来满足超魔专长的需要。\n" +
            "先决条件：任意两个超魔专长，诗人的吟游表演或歌者的战怒之歌能力。\n" +
            "效果：开启此持久开关后，当你自发施展经过超魔专长强化过的奥术时，不再消耗被超魔提升后的法术位，而是消耗法术原始等级的法术位与「超魔后等级 − 原始等级」轮每日表演轮数，且施法时间维持正常（不再因自发施法超魔而变为整轮动作）。\n" +
            "限制：超魔后的法术等级不得超过你所能施展的最高法术位，且必须以表演轮数全部替换提升的等级（不能部分替换）。若与「诗歌法术」同时开启，则不消耗法术位，改为消耗「1 + 原始环级 + 超魔提升环级」轮表演轮数。";

        internal static string T(string token) => "LyricSong" + token;

        internal static BlueprintFeature LyricSpellFeat { get; private set; }
        internal static BlueprintBuff LyricSpellBuff { get; private set; }
        internal static BlueprintFeature MetamagicSongFeat { get; private set; }
        internal static BlueprintBuff MetamagicSongBuff { get; private set; }

        private static BlueprintAbilityResource BardResource;
        private static BlueprintAbilityResource SkaldResource;

        internal static void Register(BlueprintsCache cache)
        {
            var pool = cache.Load(BlueprintGuid.Parse(BlueprintRegistration.BasicFeatsId)) as BlueprintFeatureSelection
                ?? throw new InvalidOperationException("Lyric Song basic feat pool missing.");

            var f = new PsychicAssets(cache);
            var bardFact = f.Native<BlueprintFeature>(BardicPerformanceFactId);
            var skaldFact = f.Native<BlueprintFeature>(RagingSongFactId);
            BardResource = f.Native<BlueprintAbilityResource>(BardicPerformanceResourceId);
            SkaldResource = f.Native<BlueprintAbilityResource>(RagingSongResourceId);

            if (cache.Load(Id(T("LyricSpellFeat"))) is BlueprintFeature existingLyric)
            {
                LyricSpellFeat = existingLyric;
                LyricSpellBuff = cache.Load(Id(T("LyricSpellBuff"))) as BlueprintBuff;
                MetamagicSongFeat = cache.Load(Id(T("MetamagicSongFeat"))) as BlueprintFeature;
                MetamagicSongBuff = cache.Load(Id(T("MetamagicSongBuff"))) as BlueprintBuff;
                T09CombatFeats.Append(new[] { pool }, new[] { LyricSpellFeat, MetamagicSongFeat }.Where(x => x != null).ToArray());
                return;
            }

            PrerequisiteFeaturesFromList SingingPrereq()
            {
                var p = new PrerequisiteFeaturesFromList { name = "RequiresSinging", Amount = 1, Group = Prerequisite.GroupType.All };
                Set(p, "m_Features", new[] { Ref<BlueprintFeatureReference>(bardFact), Ref<BlueprintFeatureReference>(skaldFact) });
                return p;
            }

            var lyricIcon = PsychicOriginalIcons.Load("LyricSpell");
            var metaIcon = PsychicOriginalIcons.Load("MetamagicSong");

            // 1. Lyric Spell
            LyricSpellBuff = f.Buff(T("LyricSpellBuff"), "诗歌法术", LyricSpellDescription);
            LyricSpellBuff.Stacking = StackingType.Replace;
            if (lyricIcon != null) Set(LyricSpellBuff, "m_Icon", lyricIcon);

            var lyricToggle = f.Add(new BlueprintActivatableAbility
            {
                ActivationType = AbilityActivationType.Immediately,
                DeactivateImmediately = true,
                DoNotTurnOffOnRest = true,
                DeactivateIfCombatEnded = false,
                Group = ActivatableAbilityGroup.None,
                ComponentsArray = Array.Empty<BlueprintComponent>()
            }, T("LyricSpellToggle"), "诗歌法术", LyricSpellDescription);
            Set(lyricToggle, "m_Buff", Ref<BlueprintBuffReference>(LyricSpellBuff));
            Set(lyricToggle, "m_ActivateWithUnitCommand", UnitCommand.CommandType.Free);
            if (lyricIcon != null) Set(lyricToggle, "m_Icon", lyricIcon);

            LyricSpellFeat = f.Feature(T("LyricSpellFeat"), "诗歌法术", LyricSpellDescription,
                SingingPrereq(),
                new PrerequisiteStatValue { name = "LyricSpellPersuasion9", Stat = StatType.SkillPersuasion, Value = 9, Group = Prerequisite.GroupType.All },
                new PrerequisiteSpontaneousArcaneSpellLevel { name = "LyricSpellArcane2", RequiredLevel = 2, Group = Prerequisite.GroupType.All },
                Facts(lyricToggle));
            LyricSpellFeat.Groups = new[] { FeatureGroup.Feat };
            if (lyricIcon != null) Set(LyricSpellFeat, "m_Icon", lyricIcon);

            // 2. Metamagic Song
            MetamagicSongBuff = f.Buff(T("MetamagicSongBuff"), "超魔之歌", MetamagicSongDescription);
            MetamagicSongBuff.Stacking = StackingType.Replace;
            if (metaIcon != null) Set(MetamagicSongBuff, "m_Icon", metaIcon);

            var metaToggle = f.Add(new BlueprintActivatableAbility
            {
                ActivationType = AbilityActivationType.Immediately,
                DeactivateImmediately = true,
                DoNotTurnOffOnRest = true,
                DeactivateIfCombatEnded = false,
                Group = ActivatableAbilityGroup.None,
                ComponentsArray = Array.Empty<BlueprintComponent>()
            }, T("MetamagicSongToggle"), "超魔之歌", MetamagicSongDescription);
            Set(metaToggle, "m_Buff", Ref<BlueprintBuffReference>(MetamagicSongBuff));
            Set(metaToggle, "m_ActivateWithUnitCommand", UnitCommand.CommandType.Free);
            if (metaIcon != null) Set(metaToggle, "m_Icon", metaIcon);

            MetamagicSongFeat = f.Feature(T("MetamagicSongFeat"), "超魔之歌", MetamagicSongDescription,
                new PrerequisiteTwoMetamagicFeats { name = "MetamagicSongTwoMetamagics", Group = Prerequisite.GroupType.All },
                SingingPrereq(),
                Facts(metaToggle));
            MetamagicSongFeat.Groups = new[] { FeatureGroup.Feat };
            if (metaIcon != null) Set(MetamagicSongFeat, "m_Icon", metaIcon);

            foreach (var bp in f.Assets.Values)
                PsychicRepairComponents.UniqueNames(bp);

            f.Enable();
            foreach (var bp in f.Assets.Values)
                if (cache.Load(bp.AssetGuid) == null) cache.AddCachedBlueprint(bp.AssetGuid, bp);

            LyricSpellFeat = cache.Load(LyricSpellFeat.AssetGuid) as BlueprintFeature ?? LyricSpellFeat;
            LyricSpellBuff = cache.Load(LyricSpellBuff.AssetGuid) as BlueprintBuff ?? LyricSpellBuff;
            MetamagicSongFeat = cache.Load(MetamagicSongFeat.AssetGuid) as BlueprintFeature ?? MetamagicSongFeat;
            MetamagicSongBuff = cache.Load(MetamagicSongBuff.AssetGuid) as BlueprintBuff ?? MetamagicSongBuff;

            T09CombatFeats.Append(new[] { pool }, new[] { LyricSpellFeat, MetamagicSongFeat });
        }

        private static bool HasBuff(UnitDescriptor unit, BlueprintBuff buff)
            => unit?.Buffs != null && buff != null &&
               unit.Buffs.Enumerable.Any(b => b.Blueprint == buff && b.IsActive && b.IsTurnedOn && !b.IsSuppressed);

        internal static bool LyricActive(UnitDescriptor unit) => HasBuff(unit, LyricSpellBuff);
        internal static bool MetamagicSongActive(UnitDescriptor unit) => HasBuff(unit, MetamagicSongBuff);

        internal static bool IsEligibleSpellbook(Spellbook sb)
        {
            var bp = sb?.Blueprint;
            return bp != null && bp.IsArcane && bp.Spontaneous && !bp.IsArcanist && !bp.IsMythic && !bp.IsAlchemist;
        }

        internal static bool IsEligibleSpell(Spellbook sb, AbilityData spell)
        {
            if (spell == null || spell.SourceItem != null || spell.ConvertedFrom != null) return false;
            if (spell.Blueprint == null || spell.Blueprint.Type != AbilityType.Spell) return false;
            return IsEligibleSpellbook(sb);
        }

        private static int TotalPerformanceRounds(UnitDescriptor unit)
        {
            if (unit?.Resources == null) return 0;
            int total = 0;
            if (BardResource != null) total += unit.Resources.GetResourceAmount(BardResource);
            if (SkaldResource != null) total += unit.Resources.GetResourceAmount(SkaldResource);
            return total;
        }

        private static void SpendPerformanceRounds(UnitDescriptor unit, int amount)
        {
            if (unit?.Resources == null || amount <= 0) return;
            int remaining = amount;
            if (BardResource != null)
            {
                int avail = unit.Resources.GetResourceAmount(BardResource);
                if (avail >= remaining)
                {
                    unit.Resources.Spend(BardResource, remaining);
                    return;
                }
                if (avail > 0)
                {
                    unit.Resources.Spend(BardResource, avail);
                    remaining -= avail;
                }
            }
            if (SkaldResource != null && remaining > 0)
            {
                int avail = unit.Resources.GetResourceAmount(SkaldResource);
                int take = Math.Min(avail, remaining);
                if (take > 0) unit.Resources.Spend(SkaldResource, take);
            }
        }

        private static int GetBaseSpellLevel(Spellbook sb, AbilityData spell)
        {
            if (spell.MagicHackData != null) return spell.MagicHackData.SpellLevel;
            return spell.SpellLevelInSpellbook ?? sb.GetMinSpellLevel(spell.Blueprint);
        }

        private static bool CheckCommonCastable(Spellbook sb, int effectiveLevel)
        {
            if (effectiveLevel < 0) return false;
            var maxField = Get(sb, "m_MaxSpellLevel") as int?;
            if (maxField.HasValue && effectiveLevel > maxField.Value) return false;
            if (!sb.IsStandaloneMythic && sb.Owner.Stats.GetStat(sb.Blueprint.CastingAttribute) < 10 + effectiveLevel)
                return false;
            return true;
        }

        // ---------- Harmony patches ----------

        [HarmonyPatch(typeof(Spellbook), "SpendInternal")]
        private static class SpendInternalPatch
        {
            [HarmonyPriority(Priority.First)]
            private static bool Prefix(Spellbook __instance, BlueprintAbility __0, AbilityData __1, bool __2, ref bool __result)
            {
                if (__instance?.Owner == null || __1 == null) return true;
                if (!IsEligibleSpell(__instance, __1)) return true;

                bool lyric = LyricActive(__instance.Owner);
                bool metaSong = MetamagicSongActive(__instance.Owner);
                if (!lyric && !metaSong) return true;

                int baseLevel = GetBaseSpellLevel(__instance, __1);
                if (baseLevel < 0) return true;

                int metaCost = __1.MetamagicData?.SpellLevelCost ?? 0;
                int effectiveLevel = baseLevel + metaCost;
                bool hasMetamagic = __1.MetamagicData != null && __1.MetamagicData.NotEmpty && metaCost > 0;

                // Neither feat affects unaltered 0-level cantrips.
                if (effectiveLevel <= 0) return true;

                // If only Metamagic Song is active and the spell has no metamagic cost, fall back to native.
                if (!lyric && (!metaSong || !hasMetamagic)) return true;

                if (!CheckCommonCastable(__instance, effectiveLevel))
                {
                    __result = false;
                    return false;
                }

                // Metamagic Song cannot raise effective spell level above the highest spell level the caster can cast.
                if (metaSong && hasMetamagic && effectiveLevel > __instance.MaxSpellLevel)
                {
                    __result = false;
                    return false;
                }

                int perfCost = lyric
                    ? (1 + effectiveLevel)
                    : metaCost;
                bool spendSlot = !lyric && baseLevel > 0;

                if (TotalPerformanceRounds(__instance.Owner) < perfCost)
                {
                    __result = false;
                    return false;
                }

                int[] slots = null;
                if (spendSlot)
                {
                    slots = Get(__instance, "m_SpontaneousSlots") as int[];
                    if (slots == null || baseLevel >= slots.Length || slots[baseLevel] <= 0)
                    {
                        __result = false;
                        return false;
                    }
                }

                if (__2)
                {
                    if (spendSlot) slots[baseLevel]--;
                    SpendPerformanceRounds(__instance.Owner, perfCost);
                }

                __result = true;
                return false;
            }
        }

        [HarmonyPatch(typeof(Spellbook), nameof(Spellbook.GetAvailableForCastSpellCount))]
        private static class AvailableCastCountPatch
        {
            [HarmonyPriority(Priority.First)]
            private static bool Prefix(Spellbook __instance, AbilityData __0, ref int __result)
            {
                if (__instance?.Owner == null || __0 == null) return true;
                if (!IsEligibleSpell(__instance, __0)) return true;

                bool lyric = LyricActive(__instance.Owner);
                bool metaSong = MetamagicSongActive(__instance.Owner);
                if (!lyric && !metaSong) return true;

                int baseLevel = GetBaseSpellLevel(__instance, __0);
                if (baseLevel < 0) return true;

                int metaCost = __0.MetamagicData?.SpellLevelCost ?? 0;
                int effectiveLevel = baseLevel + metaCost;
                bool hasMetamagic = __0.MetamagicData != null && __0.MetamagicData.NotEmpty && metaCost > 0;

                if (effectiveLevel <= 0) return true;
                if (!lyric && (!metaSong || !hasMetamagic)) return true;

                if (!CheckCommonCastable(__instance, effectiveLevel))
                {
                    __result = 0;
                    return false;
                }
                if (metaSong && hasMetamagic && effectiveLevel > __instance.MaxSpellLevel)
                {
                    __result = 0;
                    return false;
                }

                int perfCost = lyric ? (1 + effectiveLevel) : metaCost;
                int perfCasts = perfCost > 0 ? TotalPerformanceRounds(__instance.Owner) / perfCost : 0;

                if (!lyric && baseLevel > 0)
                {
                    int slotCasts = __instance.GetSpontaneousSlots(baseLevel);
                    __result = Math.Min(slotCasts, perfCasts);
                }
                else
                {
                    __result = perfCasts;
                }
                return false;
            }
        }

        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.RequireFullRoundAction), MethodType.Getter)]
        private static class MetamagicSongTimingPatch
        {
            private static readonly System.Reflection.MethodInfo DefaultAction =
                AccessTools.Method(typeof(AbilityData), "GetDefaultActionType");

            [HarmonyPostfix]
            private static void Postfix(AbilityData __instance, ref bool __result)
            {
                if (!__result || __instance == null) return;
                if (!IsEligibleSpell(__instance.Spellbook, __instance)) return;
                if (!MetamagicSongActive(__instance.Caster)) return;
                if (__instance.MetamagicData == null || !__instance.MetamagicData.NotEmpty) return;
                if (__instance.Blueprint.IsFullRoundAction) return;

                var modifiers = __instance.Caster?.Unit?.Get<UnitPartAbilityModifiers>();
                if (modifiers != null && DefaultAction != null)
                {
                    var defAction = (UnitCommand.CommandType)DefaultAction.Invoke(__instance, null);
                    if (modifiers.RequireFullRound(__instance.Blueprint, defAction)) return;
                }

                __result = false;
            }
        }
    }

    [TypeId("c8a1f2044d9a4c1b8e21a00100000001")]
    public sealed class PrerequisiteSpontaneousArcaneSpellLevel : Prerequisite
    {
        public int RequiredLevel = 2;

        protected override bool CheckInternal(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            if (unit == null) return false;
            foreach (var sb in unit.Spellbooks)
            {
                if (LyricSongFeats.IsEligibleSpellbook(sb) && sb.MaxSpellLevel >= RequiredLevel)
                    return true;
            }
            return false;
        }

        protected override string GetUITextInternal(UnitDescriptor unit)
            => $"能够自发施展 {RequiredLevel} 级奥术";
    }

    [TypeId("c8a1f2044d9a4c1b8e21a00100000002")]
    public sealed class PrerequisiteTwoMetamagicFeats : Prerequisite
    {
        protected override bool CheckInternal(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            if (unit == null) return false;
            int count = 0;
            foreach (var feat in unit.Progression.Features.Enumerable)
            {
                if (feat?.Blueprint?.GetComponent<AddMetamagicFeat>() != null)
                {
                    count++;
                    if (count >= 2) return true;
                }
            }
            return false;
        }

        protected override string GetUITextInternal(UnitDescriptor unit)
            => "任意两个超魔专长";
    }
}
