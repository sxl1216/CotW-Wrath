// Flumefire Rage (熔火狂暴) feat — original Wrath content.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.ActivatableAbilities.Restrictions;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.Mechanics;
using static CallOfTheWild.Wrath.Prototype.PsychicAssets;

namespace CallOfTheWild.Wrath.Prototype
{
    internal static class FlumefireRage
    {
        internal const string ModuleName = "Flumefire Rage";

        internal const string BloodrageFeatureId = "6991ee8175d87c04790067515f6fb322";
        internal const string VarisianTattooFeatureId = "03031defb7164fcea949dcc05da1761d"; // TabletopTweaks-Base
        internal const string FatiguedBuffId = "e6f2fc5d73d88064583cb828801212f4";
        internal const string FireballIconId = "2d81362af43aeac4387ecde607614e97";

        private static readonly BlueprintGuid[] RageBuffGuids =
            new[]
            {
                BlueprintGuid.Parse("da8ce41ac3cd74742b80984ccc3c9613"), // StandartRageBuff
                BlueprintGuid.Parse("3513326cd64f475781799685c57fa452"), // StandartFocusedRageBuff
                BlueprintGuid.Parse("5eac31e457999334b98f98b60fc73b2f"), // BloodragerStandartRageBuff
                BlueprintGuid.Parse("75b3978757908d24aaaecaf2dc209b89"), // InspiredRageEffectBuff
                BlueprintGuid.Parse("345d36cd45f5614409824209f26d0130"), // InspiredRageEffectBuffBeforeMasterSkald
                BlueprintGuid.Parse("ee51f69e69cb43c3bc7c02002e482d17"), // InspiredRageEffectBuffMythic
                BlueprintGuid.Parse("220e58fee6ab0bf4fab8d1a66b01edd0"), // InspiredRageBuff
                BlueprintGuid.Parse("d8aa225eb1b84052bd9616f6c99880fc"), // InciteRageEffectBuff
                BlueprintGuid.Parse("a1ffec0ce7c167a40aaea13dc49b757b"), // RageBuff
                BlueprintGuid.Parse("6928adfa56f0dcc468162efde545786b"), // RageSpellBuff
                BlueprintGuid.Parse("36ca5ecd8e755a34f8da6b42ad4c965f"), // DemonRageBuff
                Id(AngerInquisition01431.RageToken)
            }
            .Concat(UrbanSkald01443.Stats.SelectMany(s => new[] { "Effect", "MythicEffect" }.Select(k => Id(UrbanSkald01443.Token(s, k)))))
            .ToArray();

        private const string DescriptionText =
            "你在熔槽隧道的一块符文石前的冥想揭开了燃烧火焰的秘密。\n" +
            "先决条件：魅力 15；血怒职业能力或瓦瑞西安刺青（塑能）。\n" +
            "效果：开启此持久开关后，当你施展造成火焰伤害的塑能系法术时，每个伤害骰额外造成 1 点火焰伤害；若这么做，你必须通过一次强韧豁免检定（DC = 15 + 法术环级），否则陷入疲劳状态。当你已经疲劳时无法使用此专长。\n" +
            "若你正处于狂暴状态（如血怒、狂暴或受暴怒法术影响），每个伤害骰改为额外造成 2 点火焰伤害，且进行上述强韧豁免检定时可双骰取高。本专长不会给予你在狂暴中施法的能力。";

        internal static string T(string token) => "FlumefireRage" + token;

        internal static BlueprintFeature Feat { get; private set; }
        internal static BlueprintBuff ModeBuff { get; private set; }
        internal static BlueprintBuff FatiguedBuff { get; private set; }

        internal static void Register(BlueprintsCache cache)
        {
            var pool = cache.Load(BlueprintGuid.Parse(BlueprintRegistration.BasicFeatsId)) as BlueprintFeatureSelection
                ?? throw new InvalidOperationException("Flumefire Rage basic feat pool missing.");

            var f = new PsychicAssets(cache);
            FatiguedBuff = f.Native<BlueprintBuff>(FatiguedBuffId);
            var flumefireIcon = PsychicOriginalIcons.Load("FlumefireRage");

            if (cache.Load(Id(T("Feat"))) is BlueprintFeature existing)
            {
                Feat = existing;
                ModeBuff = cache.Load(Id(T("Buff"))) as BlueprintBuff;
                T09CombatFeats.Append(new[] { pool }, new[] { Feat });
                return;
            }

            ModeBuff = f.Buff(T("Buff"), "熔火狂暴", DescriptionText,
                new FlumefireRageComponent { name = "FlumefireRageComponent" });
            ModeBuff.Stacking = StackingType.Replace;
            if (flumefireIcon != null) Set(ModeBuff, "m_Icon", flumefireIcon);

            var toggle = f.Add(new BlueprintActivatableAbility
            {
                ActivationType = AbilityActivationType.Immediately,
                DeactivateImmediately = true,
                DoNotTurnOffOnRest = true,
                DeactivateIfCombatEnded = false,
                Group = ActivatableAbilityGroup.None,
                ComponentsArray = new BlueprintComponent[]
                {
                    new RestrictionHasUnitCondition { name = "NoFatiguedFlumefire", Condition = UnitCondition.Fatigued, Invert = true },
                    new RestrictionHasUnitCondition { name = "NoExhaustedFlumefire", Condition = UnitCondition.Exhausted, Invert = true }
                }
            }, T("Toggle"), "熔火狂暴", DescriptionText);
            Set(toggle, "m_Buff", Ref<BlueprintBuffReference>(ModeBuff));
            Set(toggle, "m_ActivateWithUnitCommand", UnitCommand.CommandType.Free);
            if (flumefireIcon != null) Set(toggle, "m_Icon", flumefireIcon);

            Feat = f.Feature(T("Feat"), "熔火狂暴", DescriptionText,
                new PrerequisiteStatValue { name = "FlumefireCha15", Stat = StatType.Charisma, Value = 15, Group = Prerequisite.GroupType.All },
                new PrerequisiteFlumefireRage { name = "FlumefireBloodrageOrTattoo", Group = Prerequisite.GroupType.All },
                Facts(toggle));
            Feat.Groups = new[] { FeatureGroup.Feat };
            if (flumefireIcon != null) Set(Feat, "m_Icon", flumefireIcon);

            foreach (var bp in f.Assets.Values)
                PsychicRepairComponents.UniqueNames(bp);

            f.Enable();
            foreach (var bp in f.Assets.Values)
                if (cache.Load(bp.AssetGuid) == null) cache.AddCachedBlueprint(bp.AssetGuid, bp);

            Feat = cache.Load(Feat.AssetGuid) as BlueprintFeature ?? Feat;
            ModeBuff = cache.Load(ModeBuff.AssetGuid) as BlueprintBuff ?? ModeBuff;
            T09CombatFeats.Append(new[] { pool }, new[] { Feat });
        }

        internal static bool IsFatigued(UnitEntityData unit)
            => unit?.Descriptor?.State == null ||
               unit.Descriptor.State.HasCondition(UnitCondition.Fatigued) ||
               unit.Descriptor.State.HasCondition(UnitCondition.Exhausted);

        internal static bool IsRaging(UnitEntityData unit)
        {
            if (unit?.Descriptor == null) return false;
            if (unit.Descriptor.State.HasCondition(UnitCondition.BarbarianRage)) return true;
            if (UrbanBloodrageBridge01463.Active(unit.Descriptor)) return true;
            foreach (var buff in unit.Buffs.Enumerable)
            {
                if (buff == null || !buff.IsActive || !buff.IsTurnedOn || buff.IsSuppressed || buff.IsDisposed || buff.Blueprint == null) continue;
                var guid = buff.Blueprint.AssetGuid;
                for (int i = 0; i < RageBuffGuids.Length; i++)
                {
                    if (RageBuffGuids[i] == guid) return true;
                }
            }
            return false;
        }
    }

    [TypeId("c8a1f2054d9a4c1b8e21a00100000001")]
    public sealed class PrerequisiteFlumefireRage : Prerequisite
    {
        private static readonly BlueprintGuid BloodrageGuid = BlueprintGuid.Parse(FlumefireRage.BloodrageFeatureId);
        private static readonly BlueprintGuid TattooGuid = BlueprintGuid.Parse(FlumefireRage.VarisianTattooFeatureId);

        protected override bool CheckInternal(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            if (unit == null) return false;
            foreach (var fact in unit.Progression.Features.Enumerable)
            {
                var bp = fact?.Blueprint;
                if (bp == null) continue;
                if (bp.AssetGuid == BloodrageGuid || bp.AssetGuid == UrbanBloodrager01463.FeatureId)
                    return true;
                if (bp.AssetGuid == TattooGuid && fact.Param?.SpellSchool == SpellSchool.Evocation)
                    return true;
            }
            return false;
        }

        protected override string GetUITextInternal(UnitDescriptor unit)
            => "血怒职业能力或瓦瑞西安刺青（塑能）";
    }

    [AllowedOn(typeof(BlueprintBuff), false)]
    [TypeId("c8a1f2054d9a4c1b8e21a00100000002")]
    public sealed class FlumefireRageComponent : UnitBuffComponentDelegate,
        IInitiatorRulebookHandler<RuleCalculateDamage>, IInitiatorRulebookHandler<RuleRollD20>,
        IUnitBuffHandler, IInitiatorRulebookSubscriber
    {
        private static readonly ConditionalWeakTable<BaseDamage, object> AppliedDamage =
            new ConditionalWeakTable<BaseDamage, object>();
        private static readonly ConditionalWeakTable<MechanicsContext, CastState> EmpoweredCasts =
            new ConditionalWeakTable<MechanicsContext, CastState>();
        private static readonly ConditionalWeakTable<RuleSavingThrow, object> OwnSaves =
            new ConditionalWeakTable<RuleSavingThrow, object>();

        private sealed class CastState
        {
            public bool Raging;
            public bool SaveTriggered;
        }

        public void HandleBuffDidAdded(Buff buff)
        {
            if (buff?.Owner == Owner && FlumefireRage.IsFatigued(Owner))
                DisableToggle();
        }

        public void HandleBuffDidRemoved(Buff buff) { }

        private void DisableToggle()
        {
            if (Owner?.ActivatableAbilities == null || Buff == null) return;
            foreach (var toggle in Owner.ActivatableAbilities.RawFacts.ToArray())
            {
                if (toggle?.Blueprint?.Buff == Buff.Blueprint && toggle.IsOn)
                    toggle.IsOn = false;
            }
        }

        public void OnEventAboutToTrigger(RuleCalculateDamage evt)
        {
            if (evt == null || evt.Initiator != Owner || Buff == null || !Buff.IsActive || !Buff.IsTurnedOn || Buff.IsSuppressed)
                return;

            var ctx = evt.Reason?.Context;
            var root = (MechanicsContext)ctx?.SourceAbilityContext ?? ctx;
            var abilityData = ctx?.SourceAbilityContext?.Ability;
            var spellBp = abilityData?.Blueprint ?? ctx?.SourceAbility;
            if (root == null || spellBp == null || spellBp.Type != AbilityType.Spell) return;
            if (abilityData?.SourceItem != null) return;

            bool isEvocation = ctx.SpellSchool == SpellSchool.Evocation || spellBp.School == SpellSchool.Evocation;
            if (!isEvocation) return;

            var fireDamages = evt.DamageBundle?.OfType<EnergyDamage>()
                .Where(d => d != null && d.EnergyType == DamageEnergyType.Fire && d.Dice.ModifiedValue.Rolls > 0)
                .ToArray();
            if (fireDamages == null || fireDamages.Length == 0) return;

            bool alreadyEmpowered = EmpoweredCasts.TryGetValue(root, out var castState);
            if (!alreadyEmpowered)
            {
                if (FlumefireRage.IsFatigued(Owner))
                {
                    DisableToggle();
                    return;
                }
                castState = new CastState { Raging = FlumefireRage.IsRaging(Owner) };
                EmpoweredCasts.Add(root, castState);
            }

            int perDie = castState.Raging ? 2 : 1;
            bool addedAny = false;
            foreach (var dmg in fireDamages)
            {
                if (AppliedDamage.TryGetValue(dmg, out _)) continue;
                AppliedDamage.Add(dmg, new object());
                int bonus = dmg.Dice.ModifiedValue.Rolls * perDie;
                if (bonus > 0)
                {
                    dmg.AddModifier(new Modifier(bonus, Fact, ModifierDescriptor.UntypedStackable));
                    addedAny = true;
                }
            }

            if (addedAny && !castState.SaveTriggered)
            {
                castState.SaveTriggered = true;
                int spellLevel = Math.Max(0, root.Params?.SpellLevel ?? abilityData?.SpellLevel ?? 0);
                int dc = 15 + spellLevel;
                var save = new RuleSavingThrow(Owner, SavingThrowType.Fortitude, dc) { Reason = new RuleReason(root) };
                if (castState.Raging) OwnSaves.Add(save, new object());
                Rulebook.Trigger(save);
                if (!save.IsPassed && FlumefireRage.FatiguedBuff != null)
                {
                    Owner.Descriptor.AddBuff(FlumefireRage.FatiguedBuff, Owner, (TimeSpan?)null);
                    DisableToggle();
                }
            }
        }

        public void OnEventDidTrigger(RuleCalculateDamage evt) { }

        public void OnEventAboutToTrigger(RuleRollD20 evt)
        {
            if (evt == null || evt.IsFake) return;
            if (!(Rulebook.CurrentContext.PreviousEvent is RuleSavingThrow save)) return;
            if (!OwnSaves.TryGetValue(save, out _)) return;
            evt.AddReroll(1, true, Fact);
        }

        public void OnEventDidTrigger(RuleRollD20 evt) { }
    }
}
