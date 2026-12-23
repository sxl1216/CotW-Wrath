// Generic Sphere Concentration infrastructure for Spheres of Power (魔域体系).
// Provides PF1e-faithful "Concentration" duration maintenance:
// - Maintains active concentration via UnitPartSphereConcentration + ConcentrationBuff
// - Turn-based: checks and auto-consumes a Standard Action at the end of each turn (without provoking AoO);
//   if no Standard Action remains, concentration ends automatically
// - Real-time: checks and auto-consumes a Standard Action per combat round
// - Auto-triggers Concentration checks when maintaining under difficult casting conditions
// - Breaks immediately on damage check failure, incapacitating conditions, or casting a non-Sphere spell
// - Casting another Sphere ability does not immediately break concentration (if it used a Standard/Full-Round action,
//   turn-end maintenance will end concentration naturally when no Standard Action remains)
// - Voluntary dismissal via a Free Action ability
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Controllers;
using Kingmaker.Controllers.Combat;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.TurnBasedMode.Controllers;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Parts;
using Newtonsoft.Json;
using TurnBased.Controllers;
using static CallOfTheWild.Wrath.Prototype.PsychicAssets;

namespace CallOfTheWild.Wrath.Prototype
{
    public sealed class SphereConcentrationEntry
    {
        [JsonProperty] public string SpellBlueprintId;
        [JsonProperty] public int SpellLevel;
        [JsonProperty] public string DisplayName;
        [JsonProperty] public int MaxRounds;
        [JsonProperty] public int ElapsedRounds;
        [JsonProperty] public int LingerSecondsOnEnd;
        [JsonProperty] public bool NeedMaintainFromNextRound;
        [JsonProperty] public int LastProcessedRound = -1;
        [JsonProperty] public List<EntityFactRef<Buff>> LinkedBuffs = new List<EntityFactRef<Buff>>();
        [JsonProperty] public List<EntityRef<AreaEffectEntityData>> LinkedAreas = new List<EntityRef<AreaEffectEntityData>>();
        [JsonProperty] public List<EntityRef<UnitEntityData>> LinkedSummons = new List<EntityRef<UnitEntityData>>();

        [JsonIgnore] internal AbilityData CachedAbility;
        [JsonIgnore] internal List<Action<UnitEntityData, string>> OnEndedCallbacks = new List<Action<UnitEntityData, string>>();

        internal AbilityData ResolveAbility(UnitEntityData owner)
        {
            if (CachedAbility != null) return CachedAbility;
            if (owner?.Descriptor == null || string.IsNullOrEmpty(SpellBlueprintId)) return null;
            if (!Guid.TryParse(SpellBlueprintId, out var sysGuid)) return null;
            var bp = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(new BlueprintGuid(sysGuid));
            if (bp == null) return null;
            var sb = SpheresCore.SpheresSpellbook != null ? owner.Descriptor.GetSpellbook(SpheresCore.SpheresSpellbook) : null;
            CachedAbility = sb != null ? new AbilityData(bp, sb, SpellLevel) : new AbilityData(bp, owner.Descriptor);
            return CachedAbility;
        }
    }

    [TypeId("b7a1c0024d9a4c1b8e21a00200000001")]
    public sealed class UnitPartSphereConcentration : UnitPart
    {
        [JsonProperty] public SphereConcentrationEntry Active;
        [JsonIgnore] internal bool Ending;
    }

    public static class SphereConcentrationManager
    {
        internal static bool IsConcentrating(UnitEntityData caster)
        {
            var part = caster?.Get<UnitPartSphereConcentration>();
            return part?.Active != null;
        }

        internal static SphereConcentrationEntry GetActive(UnitEntityData caster)
            => caster?.Get<UnitPartSphereConcentration>()?.Active;

        internal static void BeginConcentration(
            UnitEntityData caster,
            AbilityData spell,
            string displayName = null,
            int maxRounds = 0,
            Action<UnitEntityData, string> onEnded = null,
            int lingerSecondsOnEnd = 0)
        {
            if (caster?.Descriptor == null) return;

            var part = caster.Ensure<UnitPartSphereConcentration>();
            if (part.Active != null)
            {
                EndConcentration(caster, "施放新的需要专注的法术或能力");
            }

            string resolvedName = !string.IsNullOrWhiteSpace(displayName)
                ? displayName
                : (spell?.Name ?? "魔域能力");

            int currentRound = GetCurrentCombatRound();
            var entry = new SphereConcentrationEntry
            {
                SpellBlueprintId = spell?.Blueprint?.AssetGuid.ToString(),
                SpellLevel = spell?.SpellLevel ?? 0,
                DisplayName = resolvedName,
                MaxRounds = maxRounds,
                ElapsedRounds = 0,
                LingerSecondsOnEnd = Math.Max(0, lingerSecondsOnEnd),
                NeedMaintainFromNextRound = true,
                LastProcessedRound = currentRound,
                CachedAbility = spell
            };
            if (onEnded != null) entry.OnEndedCallbacks.Add(onEnded);
            part.Active = entry;

            if (SphereConcentration.ConcentrationBuff != null)
            {
                var existing = caster.Descriptor.Buffs?.GetBuff(SphereConcentration.ConcentrationBuff);
                if (existing != null) existing.Remove();
                caster.Descriptor.AddBuff(SphereConcentration.ConcentrationBuff, caster, null);
            }

            EmitLog($"{caster.CharacterName} 开始维持专注：{resolvedName}。");
        }

        internal static void RegisterBuff(UnitEntityData caster, Buff buff)
        {
            var entry = GetActive(caster);
            if (entry == null || buff == null) return;
            if (!entry.LinkedBuffs.Any(r => r.Fact == buff))
                entry.LinkedBuffs.Add(buff);
        }

        internal static void RegisterAreaEffect(UnitEntityData caster, AreaEffectEntityData area)
        {
            var entry = GetActive(caster);
            if (entry == null || area == null) return;
            if (!entry.LinkedAreas.Any(r => r.Entity == area))
                entry.LinkedAreas.Add(area);
        }

        internal static void RegisterSummon(UnitEntityData caster, UnitEntityData summon)
        {
            var entry = GetActive(caster);
            if (entry == null || summon == null) return;
            if (!entry.LinkedSummons.Any(r => r.Entity == summon))
                entry.LinkedSummons.Add(summon);
        }

        internal static void RegisterOnEnded(UnitEntityData caster, Action<UnitEntityData, string> callback)
        {
            var entry = GetActive(caster);
            if (entry == null || callback == null) return;
            entry.OnEndedCallbacks.Add(callback);
        }

        internal static void EndConcentration(UnitEntityData caster, string reason = null)
        {
            if (caster == null) return;
            var part = caster.Get<UnitPartSphereConcentration>();
            if (part == null || part.Active == null || part.Ending) return;

            part.Ending = true;
            var entry = part.Active;
            part.Active = null;

            try
            {
                if (entry.OnEndedCallbacks != null)
                {
                    foreach (var cb in entry.OnEndedCallbacks.ToArray())
                    {
                        try { cb?.Invoke(caster, reason); }
                        catch (Exception e) { ModEntry.LogSpellDiagnostic("SphereConcentration callback isolated: " + e); }
                    }
                }

                if (entry.LinkedBuffs != null)
                {
                    foreach (var buffRef in entry.LinkedBuffs.ToArray())
                    {
                        try
                        {
                            var buff = buffRef.Fact;
                            if (buff != null)
                            {
                                if (entry.LingerSecondsOnEnd > 0)
                                    buff.SetDuration(TimeSpan.FromSeconds(entry.LingerSecondsOnEnd));
                                else
                                    buff.Remove();
                            }
                        }
                        catch (Exception e) { ModEntry.LogSpellDiagnostic("SphereConcentration buff cleanup isolated: " + e); }
                    }
                    entry.LinkedBuffs.Clear();
                }

                if (entry.LinkedAreas != null)
                {
                    foreach (var areaRef in entry.LinkedAreas.ToArray())
                    {
                        try
                        {
                            var area = areaRef.Entity;
                            if (area != null && !area.IsEnded)
                                area.ForceEnd();
                        }
                        catch (Exception e) { ModEntry.LogSpellDiagnostic("SphereConcentration area cleanup isolated: " + e); }
                    }
                    entry.LinkedAreas.Clear();
                }

                if (entry.LinkedSummons != null)
                {
                    foreach (var summonRef in entry.LinkedSummons.ToArray())
                    {
                        try
                        {
                            var summon = summonRef.Entity;
                            if (summon != null && !summon.IsDisposed)
                                summon.MarkForDestroy();
                        }
                        catch (Exception e) { ModEntry.LogSpellDiagnostic("SphereConcentration summon cleanup isolated: " + e); }
                    }
                    entry.LinkedSummons.Clear();
                }

                if (SphereConcentration.ConcentrationBuff != null && caster.Descriptor?.Buffs != null)
                {
                    var concBuff = caster.Descriptor.Buffs.GetBuff(SphereConcentration.ConcentrationBuff);
                    if (concBuff != null)
                        concBuff.Remove();
                }

                string suffix = string.IsNullOrEmpty(reason) ? "" : $"（{reason}）";
                EmitLog($"{caster.CharacterName} 的专注维持【{entry.DisplayName}】已终止{suffix}。");
            }
            finally
            {
                part.Ending = false;
            }
        }

        internal static int GetCurrentCombatRound()
        {
            if (CombatController.IsInTurnBasedCombat())
            {
                var tbc = Game.Instance?.TurnBasedCombatController;
                if (tbc != null) return tbc.RoundNumber;
            }
            return Game.Instance?.TimeController?.GameTime != null
                ? (int)Math.Floor(Game.Instance.TimeController.GameTime.TotalSeconds / 6.0)
                : 0;
        }

        internal static bool HasIncapacitatingCondition(UnitEntityData unit)
        {
            if (unit?.Descriptor?.State == null) return true;
            var s = unit.Descriptor.State;
            if (!s.IsConscious || s.IsDead || s.IsHelpless || !s.CanAct) return true;
            return s.HasCondition(UnitCondition.Stunned)
                || s.HasCondition(UnitCondition.Paralyzed)
                || s.HasCondition(UnitCondition.Dazed)
                || s.HasCondition(UnitCondition.Nauseated)
                || s.HasCondition(UnitCondition.Petrified)
                || s.HasCondition(UnitCondition.Sleeping)
                || s.HasCondition(UnitCondition.Cowering)
                || s.HasCondition(UnitCondition.Confusion)
                || s.HasCondition(UnitCondition.CantAct)
                || s.HasCondition(UnitCondition.UseAbilityForbidden)
                || s.HasCondition(UnitCondition.CantUseStandardActions)
                || s.HasCondition(UnitCondition.SpellcastingForbidden)
                || s.HasCondition(UnitCondition.Unconscious);
        }

        internal static bool TryMakeTurnStartConcentrationCheck(UnitEntityData unit, SphereConcentrationEntry entry)
        {
            if (unit?.Descriptor?.State == null || entry == null) return false;
            var ability = entry.ResolveAbility(unit);
            if (ability == null) return true;

            var state = unit.Descriptor.State;
            var impeded = unit.Parts.Get<UnitPartImpededMagic>();
            if (impeded != null &&
                (((impeded.UseSpellDescriptor && ability.SpellDescriptor.HasAnyFlag(impeded.SpellDescriptor)) ||
                  (impeded.Spells != null && impeded.Spells.Length != 0 && impeded.Spells.HasReference(ability.Blueprint))) &&
                 (impeded.IgnoredSourceTypes == 0 || SpellSourceTypeHelper.CheckSourceItemType(ability, impeded.IgnoredSourceTypes, exclude: false))))
            {
                var check = new RuleCheckConcentration(unit, ability);
                int dc = impeded.ContextDC.Calculate(ability.Blueprint, unit);
                if (impeded.AddSpellLevelToDC)
                {
                    var p = Rulebook.Trigger(new RuleCalculateAbilityParams(unit, ability)).Result;
                    dc += p.SpellLevel;
                }
                check.CustomDC = dc;
                check.Reason = new RuleReason(impeded.Fact);
                if (!Rulebook.Trigger(check).Success)
                    return false;
            }

            if (state.HasCondition(UnitCondition.NegatedSpellblight))
            {
                var execCtx = new AbilityExecutionContext(ability, ability.CalculateParams(), unit);
                using (execCtx.GetDataScope(unit))
                {
                    var srCheck = new RuleSpellResistanceCheck(execCtx, unit);
                    srCheck.AddSpellPenetration(-5);
                    if (Rulebook.Trigger(srCheck).IsSpellResisted)
                        return false;
                }
            }

            if (state.HasCondition(UnitCondition.Entangled) ||
                state.HasCondition(UnitCondition.SpellCastingIsDifficult) ||
                state.HasCondition(UnitCondition.SpellCastingIsVeryDifficult))
            {
                var check = new RuleCheckConcentration(unit, ability);
                if (state.HasCondition(UnitCondition.SpellCastingIsVeryDifficult))
                    check.AddTwiceSpellLevel = true;
                if (!Rulebook.Trigger(check).Success)
                    return false;
            }

            return true;
        }

        internal static void EmitLog(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            EventBus.RaiseEvent<ILogMessageUIHandler>(h => h.HandleLogMessage(message));
        }
    }

    [AllowedOn(typeof(BlueprintAbility), false)]
    [TypeId("b7a1c0024d9a4c1b8e21a00200000002")]
    public sealed class SphereConcentrationDismissRestriction : BlueprintComponent, IAbilityCasterRestriction
    {
        public bool IsCasterRestrictionPassed(UnitEntityData caster)
            => SphereConcentrationManager.IsConcentrating(caster);

        public string GetAbilityCasterRestrictionUIText()
            => "当前没有正在维持专注的法术或能力。";
    }

    [TypeId("b7a1c0024d9a4c1b8e21a00200000003")]
    public sealed class ContextActionEndSphereConcentration : ContextAction
    {
        public override string GetCaption() => "终止维持专注";

        public override void RunAction()
        {
            var caster = Context?.MaybeCaster;
            if (caster != null)
                SphereConcentrationManager.EndConcentration(caster, "主动终止专注");
        }
    }

    [AllowedOn(typeof(BlueprintBuff), false)]
    [TypeId("b7a1c0024d9a4c1b8e21a00200000004")]
    public sealed class SphereConcentrationMaintenanceComponent : UnitBuffComponentDelegate,
        ITurnBasedModeHandler,
        IUnitNewCombatRoundHandler,
        ITickEachRound,
        ITargetRulebookHandler<RuleDealDamage>,
        IInitiatorRulebookHandler<RuleCastSpell>
    {
        public void HandleSurpriseRoundStarted() { }
        public void HandleRoundStarted(int round) { }
        public void HandleUnitControlChanged(UnitEntityData unit) { }
        public void HandleUnitNotSurprised(UnitEntityData unit, RuleSkillCheck perceptionCheck) { }

        public void HandleTurnStarted(UnitEntityData unit)
        {
            if (unit != Owner) return;
            var entry = Owner?.Get<UnitPartSphereConcentration>()?.Active;
            if (entry == null)
                Buff?.Remove();
        }

        public void HandleNewCombatRound(UnitEntityData unit)
        {
            if (unit != Owner) return;
            if (CombatController.IsInTurnBasedCombat()) return;
            ProcessRoundMaintain(isTurnEnd: false);
        }

        public void OnNewRound()
        {
            if (Owner == null) return;
            if (CombatController.IsInTurnBasedCombat()) return;
            if (Owner.IsInCombat) return;
            ProcessRoundMaintain(isTurnEnd: false);
        }

        internal void ProcessTurnEnd()
        {
            if (Owner == null || !CombatController.IsInTurnBasedCombat()) return;
            ProcessRoundMaintain(isTurnEnd: true);
        }

        private void ProcessRoundMaintain(bool isTurnEnd)
        {
            var part = Owner?.Get<UnitPartSphereConcentration>();
            var entry = part?.Active;
            if (entry == null)
            {
                Buff?.Remove();
                return;
            }

            int round = SphereConcentrationManager.GetCurrentCombatRound();
            if (entry.NeedMaintainFromNextRound && entry.LastProcessedRound == round)
            {
                if (isTurnEnd)
                    entry.NeedMaintainFromNextRound = false;
                return;
            }

            if (entry.LastProcessedRound == round)
                return;

            entry.NeedMaintainFromNextRound = false;
            entry.LastProcessedRound = round;
            entry.ElapsedRounds++;

            if (entry.MaxRounds > 0 && entry.ElapsedRounds > entry.MaxRounds)
            {
                SphereConcentrationManager.EndConcentration(Owner, "持续时间结束");
                return;
            }

            if (SphereConcentrationManager.HasIncapacitatingCondition(Owner))
            {
                SphereConcentrationManager.EndConcentration(Owner, "当前状态无法维持专注");
                return;
            }

            if (Owner.IsInCombat && !Owner.HasStandardAction())
            {
                SphereConcentrationManager.EndConcentration(Owner, isTurnEnd ? "回合结束时没有可用的标准动作维持专注" : "没有可用的标准动作维持专注");
                return;
            }

            if (!SphereConcentrationManager.TryMakeTurnStartConcentrationCheck(Owner, entry))
            {
                SphereConcentrationManager.EndConcentration(Owner, isTurnEnd ? "回合结束专注检定失败" : "专注检定失败");
                return;
            }

            if (Owner.IsInCombat)
            {
                // Directly consume standard action without going through UnitUseAbility, so no AoO is provoked.
                Owner.SpendAction(UnitCommand.CommandType.Standard, isFullRound: false, 0f);
            }
        }

        public void OnEventAboutToTrigger(RuleDealDamage evt) { }

        public void OnEventDidTrigger(RuleDealDamage evt)
        {
            if (evt?.Target != Owner || evt.Result <= 0) return;
            var entry = SphereConcentrationManager.GetActive(Owner);
            if (entry == null) return;

            var ability = entry.ResolveAbility(Owner);
            if (ability == null)
            {
                SphereConcentrationManager.EndConcentration(Owner, "受到伤害导致专注中断");
                return;
            }

            var check = new RuleCheckConcentration(Owner, ability, evt);
            if (!Rulebook.Trigger(check).Success)
            {
                SphereConcentrationManager.EndConcentration(Owner, "受伤专注检定失败");
            }
        }

        public void OnEventAboutToTrigger(RuleCastSpell evt)
        {
            if (evt?.Initiator != Owner || evt.Spell?.Blueprint == null) return;
            if (SphereConcentration.DismissAbility != null && evt.Spell.Blueprint == SphereConcentration.DismissAbility)
                return;

            var entry = SphereConcentrationManager.GetActive(Owner);
            if (entry == null) return;

            // Spheres of Power: casting another Sphere ability does not immediately break concentration;
            // if it uses a Standard/Full-Round action, turn-end maintenance will naturally end concentration
            // due to no remaining Standard Action.
            if (evt.Spell.Blueprint.GetComponent<SphereAbilityComponent>() != null)
                return;

            // PF1e: non-Sphere spells (including Quickened) still interrupt concentration immediately.
            if (evt.Spell.Blueprint.IsSpell)
                SphereConcentrationManager.EndConcentration(Owner, $"施放【{evt.Spell.Name}】打断了专注");
        }

        public void OnEventDidTrigger(RuleCastSpell evt) { }

        protected override void OnDeactivate()
        {
            if (Buff != null && Buff.IsReapplying) return;
            if (Owner?.Get<UnitPartSphereConcentration>()?.Active != null &&
                Owner.Descriptor?.Buffs != null &&
                !Owner.Descriptor.Buffs.Enumerable.Contains(Buff))
            {
                SphereConcentrationManager.EndConcentration(Owner, "专注状态被移除");
            }
        }
    }

    internal static class SphereConcentration
    {
        internal const string ModuleName = "Spheres of Power: Concentration Infrastructure";

        internal static BlueprintAbility DismissAbility { get; private set; }
        internal static BlueprintBuff ConcentrationBuff { get; private set; }

        internal static void Register(BlueprintsCache cache)
        {
            if (cache.Load(Id("SphereConcentrationDismissAbility")) is BlueprintAbility existingDismiss)
            {
                DismissAbility = existingDismiss;
                ConcentrationBuff = cache.Load(Id("SphereConcentrationBuff")) as BlueprintBuff;
                return;
            }

            var f = new PsychicAssets(cache);
            var iconDonor = cache.Load(BlueprintGuid.Parse("06964d468fde1dc4aa71a92ea04d930d")) as BlueprintUnitFact; // CombatCasting

            DismissAbility = f.Ability(
                "SphereConcentrationDismissAbility",
                "终止专注",
                "以一个自由动作随时主动终止当前正在维持专注的法术或魔域能力，其效果将立即结束。",
                AbilityType.Special,
                UnitCommand.CommandType.Free,
                AbilityRange.Personal,
                new SphereConcentrationDismissRestriction { name = "SphereConcentrationDismissRestrict" },
                Run(new ContextActionEndSphereConcentration { name = "EndSphereConcentrationAction" }));
            if (iconDonor?.Icon != null) Set(DismissAbility, "m_Icon", iconDonor.Icon);

            ConcentrationBuff = f.Buff(
                "SphereConcentrationBuff",
                "维持专注",
                "你正在集中精神维持一个法术或魔域能力。\n" +
                "• 每回合结束时若仍有可用标准动作则自动消耗以维持效果（不会引发借机攻击），否则自动结束专注；\n" +
                "• 若在需要专注检定的状态或环境下维持专注，将自动进行一次专注检定；\n" +
                "• 维持期间施放其他魔域能力不会立即打断专注（若耗用了标准/整轮动作，则在回合结束时因无标准动作而自动结束）；\n" +
                "• 受到伤害未通过专注检定、陷入无法行动状态或施放非魔域法术时，专注立即中断；\n" +
                "• 可随时使用「终止专注（自由动作）」主动结束维持。",
                Facts(DismissAbility),
                new SphereConcentrationMaintenanceComponent { name = "SphereConcentrationMaintenance" });
            ConcentrationBuff.Stacking = StackingType.Replace;
            Set(ConcentrationBuff, "m_Flags", Enum.ToObject(
                typeof(BlueprintBuff).GetNestedType("Flags", System.Reflection.BindingFlags.NonPublic),
                0x10)); // RemoveOnRest
            if (iconDonor?.Icon != null) Set(ConcentrationBuff, "m_Icon", iconDonor.Icon);

            foreach (var bp in f.Assets.Values)
                PsychicRepairComponents.UniqueNames(bp);
            f.Enable();
            foreach (var bp in f.Assets.Values)
                if (cache.Load(bp.AssetGuid) == null)
                    cache.AddCachedBlueprint(bp.AssetGuid, bp);

            if (SpheresCore.CasterFoundationFeature != null)
                AppendFacts(SpheresCore.CasterFoundationFeature, new[] { DismissAbility });
        }

        private static void ProcessUnitTurnEnd(UnitEntityData unit)
        {
            if (unit?.Descriptor?.Buffs == null || ConcentrationBuff == null) return;
            var buff = unit.Descriptor.Buffs.GetBuff(ConcentrationBuff);
            if (buff == null) return;
            foreach (var c in buff.Components)
            {
                if (c is EntityFactComponent entityComp && entityComp.SourceBlueprintComponent is SphereConcentrationMaintenanceComponent comp)
                {
                    using (entityComp.RequestEventContext())
                        comp.ProcessTurnEnd();
                    break;
                }
            }
        }

        [HarmonyPatch(typeof(TurnController), nameof(TurnController.ForceToEnd))]
        private static class TurnForceEndMaintenancePatch
        {
            private static void Prefix(TurnController __instance)
            {
                if (__instance == null || !CombatController.IsInTurnBasedCombat()) return;
                ProcessUnitTurnEnd(__instance.Rider);
                if (__instance.Mount != null && __instance.Mount != __instance.Rider)
                    ProcessUnitTurnEnd(__instance.Mount);
            }
        }

        [HarmonyPatch(typeof(TurnController), "End")]
        private static class TurnEndMaintenancePatch
        {
            private static void Prefix(TurnController __instance)
            {
                if (__instance == null || !CombatController.IsInTurnBasedCombat()) return;
                ProcessUnitTurnEnd(__instance.Rider);
                if (__instance.Mount != null && __instance.Mount != __instance.Rider)
                    ProcessUnitTurnEnd(__instance.Mount);
            }
        }
    }
}
