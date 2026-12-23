using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UI.Common;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Utility;
using Newtonsoft.Json;
using static CallOfTheWild.Wrath.Prototype.PsychicAssets;

namespace CallOfTheWild.Wrath.Prototype
{
    internal static class HalruaanCircleMagic
    {
        private const string EmpowerFeatId = "a1de1e4f92195b442adb946f0e2b9d4e";
        private const string PersistentFeatId = "cd26b9fa3f734461a0fcedc81cafaaac";
        private const string MaximizeFeatId = "7f2b282626862e345935bbea5e66424b";
        private const string AidSpellId = "03a9630394d10164a9410882d31572f0";

        private const string CircleLeaderDescription =
            "哈鲁阿长老在 1 级时成为环之导师，可以主持环法仪式：\n" +
            "• 选择环法成员（{g|Encyclopedia:Free_Action}自由动作{/g}）：将拥有“哈鲁阿导师”专长的友方角色加入或移出魔法环（至多 5 名成员；另有清空成员子能力）。\n" +
            "• 开始环法（{g|Encyclopedia:Standard_Actions}标准动作{/g}，限战斗外）：至少拥有 2 名成员时可开启环法，每日限 1 次（持续至下次休息）。\n" +
            "• 法术献祭（战斗外）：处于环法状态时，领导者与所有成员均可牺牲 1 个 1 环及以上法术（含准备与自发施法，不触发原法术效果），为领导者提供等额的环法额外等级。\n" +
            "• 环法（额外施法等级）（{g|Encyclopedia:Free_Action}自由动作{/g}）：消耗 1–5 点环法额外等级，使下一个法术或类法术能力的{g|Encyclopedia:Caster_Level}施法者等级{/g}提升 +2 至 +10（施法前可切换或取消退还点数）。\n" +
            "• 环法（超魔）（{g|Encyclopedia:Free_Action}自由动作{/g}）：消耗环法额外等级为下一个法术或类法术能力附加强效（2 点）、顽强（2 点）或极效（3 点）超魔，即使未掌握对应专长也可使用，且不受法术环位上限限制。未消耗的点数保留至下次休息。";

        private const string RedWizardCircleLeaderDescription =
            "红袍法师在 5 级时成为环之导师，可以主持环法仪式：\n" +
            "• 选择环法成员（{g|Encyclopedia:Free_Action}自由动作{/g}）：将拥有“魔法纹身”专长的友方角色加入或移出魔法环（至多 5 名成员；10 级获得高级环之导师后提升至 9 名；若同时拥有哈鲁阿长老与红袍法师的环之导师，则拥有“魔法纹身”或“哈鲁阿导师”专长的角色均可加入；另有清空成员子能力）。\n" +
            "• 开始环法（{g|Encyclopedia:Standard_Actions}标准动作{/g}，限战斗外）：至少拥有 2 名成员时可开启环法，每日限 1 次（持续至下次休息）。\n" +
            "• 法术献祭（战斗外）：处于环法状态时，领导者与所有成员均可牺牲 1 个 1 环及以上法术（含准备与自发施法，不触发原法术效果），为领导者提供等额的环法额外等级。\n" +
            "• 环法（额外施法等级）（{g|Encyclopedia:Free_Action}自由动作{/g}）：消耗 1–5 点环法额外等级，使下一个法术或类法术能力的{g|Encyclopedia:Caster_Level}施法者等级{/g}提升 +2 至 +10（施法前可切换或取消退还点数）。\n" +
            "• 环法（超魔）（{g|Encyclopedia:Free_Action}自由动作{/g}）：消耗环法额外等级为下一个法术或类法术能力附加强效（2 点）、顽强（2 点）或极效（3 点）超魔，即使未掌握对应专长也可使用，且不受法术环位上限限制。未消耗的点数保留至下次休息。";

        private const string GreatCircleLeaderDescription =
            "10 级时，红袍法师成为高级环之导师，可同时接纳的环法成员上限从 5 名提升至 9 名。";

        internal static BlueprintFeature CircleLeaderFeature { get; private set; }
        internal static BlueprintFeature RedWizardCircleLeaderFeature { get; private set; }
        internal static BlueprintFeature RedWizardGreatCircleLeaderFeature { get; private set; }
        internal static BlueprintAbilityResource CirclePoolResource { get; private set; }
        internal static BlueprintAbility SelectMemberAbility { get; private set; }
        internal static BlueprintAbility ClearMembersAbility { get; private set; }
        internal static BlueprintAbility StartCircleAbility { get; private set; }
        internal static BlueprintAbility SacrificeDummyAbility { get; private set; }
        internal static BlueprintAbility BonusCLParentAbility { get; private set; }
        internal static BlueprintAbility MetamagicParentAbility { get; private set; }

        private static readonly HashSet<BlueprintGuid> InternalAbilityGuids = new HashSet<BlueprintGuid>();
        private static readonly ConditionalWeakTable<AbilityData, SacrificeTargetInfo> SacrificeTargets =
            new ConditionalWeakTable<AbilityData, SacrificeTargetInfo>();

        internal sealed class SacrificeTargetInfo
        {
            public string LeaderUnitId;
            public int SpellLevel;
        }

        internal static string T(string token) => HalruaanElder.T(token);

        internal static bool IsCircleInternalAbility(BlueprintAbility bp)
            => bp != null && InternalAbilityGuids.Contains(bp.AssetGuid);

        internal static bool TryGetSacrificeInfo(AbilityData ability, out SacrificeTargetInfo info)
        {
            info = null;
            return ability != null && SacrificeTargets.TryGetValue(ability, out info);
        }

        private static void MarkInternal(BlueprintAbility ab)
        {
            if (ab != null) InternalAbilityGuids.Add(ab.AssetGuid);
        }

        internal static void RestoreReferences(BlueprintsCache cache)
        {
            CircleLeaderFeature = cache.Load(Id(T("CircleLeaderFeature"))) as BlueprintFeature;
            RedWizardCircleLeaderFeature = cache.Load(Id(T("RedWizardCircleLeaderFeature"))) as BlueprintFeature;
            RedWizardGreatCircleLeaderFeature = cache.Load(Id(T("RedWizardGreatCircleLeaderFeature"))) as BlueprintFeature;
            CirclePoolResource = cache.Load(Id(T("CirclePoolResource"))) as BlueprintAbilityResource;
            SelectMemberAbility = cache.Load(Id(T("SelectMemberAbility"))) as BlueprintAbility;
            ClearMembersAbility = cache.Load(Id(T("ClearMembersAbility"))) as BlueprintAbility;
            StartCircleAbility = cache.Load(Id(T("StartCircleAbility"))) as BlueprintAbility;
            SacrificeDummyAbility = cache.Load(Id(T("SacrificeDummyAbility"))) as BlueprintAbility;
            BonusCLParentAbility = cache.Load(Id(T("BonusCLParentAbility"))) as BlueprintAbility;
            MetamagicParentAbility = cache.Load(Id(T("MetamagicParentAbility"))) as BlueprintAbility;

            RegisterInternalGuids(cache);
        }

        private static void RegisterInternalGuids(BlueprintsCache cache)
        {
            InternalAbilityGuids.Clear();
            foreach (var ab in new[]
            {
                SelectMemberAbility, ClearMembersAbility, StartCircleAbility,
                SacrificeDummyAbility, BonusCLParentAbility, MetamagicParentAbility
            })
            {
                MarkInternal(ab);
            }
            for (int tier = 1; tier <= 5; tier++)
                MarkInternal(cache.Load(Id(T("BonusCL" + tier + "Ability"))) as BlueprintAbility);
            foreach (var key in new[] { "Empower", "Persistent", "Maximize" })
                MarkInternal(cache.Load(Id(T("CircleMeta" + key + "Ability"))) as BlueprintAbility);
        }

        internal static void Build(BlueprintsCache cache, PsychicAssets f, BlueprintUnitFact fallbackIcon)
        {
            var empowerFeat = cache.Load(BlueprintGuid.Parse(EmpowerFeatId)) as BlueprintUnitFact ?? fallbackIcon;
            var persistentFeat = cache.Load(BlueprintGuid.Parse(PersistentFeatId)) as BlueprintUnitFact ?? fallbackIcon;
            var maximizeFeat = cache.Load(BlueprintGuid.Parse(MaximizeFeatId)) as BlueprintUnitFact ?? fallbackIcon;
            var aidIcon = cache.Load(BlueprintGuid.Parse(AidSpellId)) as BlueprintUnitFact ?? fallbackIcon;

            // 1. Resource pool (max 100, dynamically synchronized with UnitPartHalruaanCircle.PoolAmount, reset on rest)
            CirclePoolResource = f.Add(new BlueprintAbilityResource
            {
                LocalizedName = Text(T("CirclePoolResource"), "name", "环法额外等级"),
                LocalizedDescription = Text(T("CirclePoolResource"), "description", "通过环法献祭积攒的环法额外等级点数。")
            }, T("CirclePoolResource"), "", "");
            var maxAmount = Get(CirclePoolResource, "m_MaxAmount");
            Set(maxAmount, "BaseValue", 100);
            Set(maxAmount, "IncreasedByLevel", false);
            Set(CirclePoolResource, "m_MaxAmount", maxAmount);
            if (aidIcon?.Icon != null) Set(CirclePoolResource, "m_Icon", aidIcon.Icon);

            // 2. Select Member (Free, toggle) & Clear Members (Free)
            SelectMemberAbility = f.Ability(T("SelectMemberAbility"), "选择环法成员",
                "以一个{g|Encyclopedia:Free_Action}自由动作{/g}将一名符合条件的友方角色（哈鲁阿长老环之导师需“哈鲁阿导师”专长，红袍法师环之导师需“魔法纹身”专长）加入或移出你的魔法环（至多 5 名成员；红袍法师 10 级高级环之导师可提升至 9 名）。",
                AbilityType.Supernatural, UnitCommand.CommandType.Free, AbilityRange.Unlimited,
                new HalruaanCircleMemberTargetRestriction { name = "HalruaanMemberTargetRestriction" },
                Run(new ContextActionHalruaanToggleMember()));
            SelectMemberAbility.CanTargetSelf = false;
            SelectMemberAbility.CanTargetFriends = true;
            SelectMemberAbility.CanTargetEnemies = false;
            SelectMemberAbility.CanTargetPoint = false;
            SelectMemberAbility.NotOffensive = true;
            SelectMemberAbility.SpellResistance = false;
            if (aidIcon?.Icon != null) Set(SelectMemberAbility, "m_Icon", aidIcon.Icon);

            ClearMembersAbility = f.Ability(T("ClearMembersAbility"), "清空环法成员",
                "以一个{g|Encyclopedia:Free_Action}自由动作{/g}清空当前已选择的全部环法成员。",
                AbilityType.Supernatural, UnitCommand.CommandType.Free, AbilityRange.Personal,
                Run(new ContextActionHalruaanClearMembers()));
            ClearMembersAbility.CanTargetSelf = true;
            ClearMembersAbility.CanTargetFriends = false;
            ClearMembersAbility.CanTargetEnemies = false;
            ClearMembersAbility.CanTargetPoint = false;
            ClearMembersAbility.NotOffensive = true;
            ClearMembersAbility.SpellResistance = false;
            if (fallbackIcon?.Icon != null) Set(ClearMembersAbility, "m_Icon", fallbackIcon.Icon);

            // 3. Start Circle Magic (Standard, out of combat, requires >=2 members, once per rest)
            StartCircleAbility = f.Ability(T("StartCircleAbility"), "开始环法",
                "以一个{g|Encyclopedia:Standard_Actions}标准动作{/g}在战斗外开启环法（至少需要 2 名成员，每日限 1 次，持续至下次休息）。开启后在战斗外，你与环法成员均可从法术转换栏献祭 1 环及以上法术（每人限 1 个）来为你提供环法额外等级。",
                AbilityType.Supernatural, UnitCommand.CommandType.Standard, AbilityRange.Personal,
                new HalruaanStartCircleRestriction { name = "HalruaanStartCircleRestriction" },
                Run(new ContextActionHalruaanStartCircle()));
            StartCircleAbility.CanTargetSelf = true;
            StartCircleAbility.CanTargetFriends = false;
            StartCircleAbility.CanTargetEnemies = false;
            StartCircleAbility.CanTargetPoint = false;
            StartCircleAbility.NotOffensive = true;
            StartCircleAbility.SpellResistance = false;
            if (aidIcon?.Icon != null) Set(StartCircleAbility, "m_Icon", aidIcon.Icon);

            // 4. Sacrifice Dummy Ability (injected via AbilityData.GetConversions during active circle)
            SacrificeDummyAbility = f.Ability(T("SacrificeDummyAbility"), "环法献祭",
                "消耗该法术位（不触发原法术效果），为环法领导者提供等额的环法额外等级。每位参与者每次环法最多献祭 1 个法术。",
                AbilityType.Supernatural, UnitCommand.CommandType.Standard, AbilityRange.Personal,
                Run(new ContextActionHalruaanSacrificeSpell()));
            SacrificeDummyAbility.CanTargetSelf = true;
            SacrificeDummyAbility.CanTargetFriends = false;
            SacrificeDummyAbility.CanTargetEnemies = false;
            SacrificeDummyAbility.CanTargetPoint = false;
            SacrificeDummyAbility.NotOffensive = true;
            SacrificeDummyAbility.SpellResistance = false;
            SacrificeDummyAbility.Hidden = true;
            SacrificeDummyAbility.ActionBarAutoFillIgnored = true;
            if (aidIcon?.Icon != null) Set(SacrificeDummyAbility, "m_Icon", aidIcon.Icon);

            // 5. Circle Magic (Bonus Caster Level): 5 variants (+2..+10, cost 1..5)
            var clVariants = new List<BlueprintAbility>();
            for (int tier = 1; tier <= 5; tier++)
            {
                int bonusCl = tier * 2;
                var child = f.Ability(T("BonusCL" + tier + "Ability"),
                    $"环法：+{bonusCl} 施法者等级",
                    $"以一个{{g|Encyclopedia:Free_Action}}自由动作{{/g}}消耗 {tier} 点环法额外等级，使你施放的下一个法术或类法术能力的{{g|Encyclopedia:Caster_Level}}施法者等级{{/g}} +{bonusCl}。施法前再次点击可取消并退还点数，也可直接切换其他档位。",
                    AbilityType.Supernatural, UnitCommand.CommandType.Free, AbilityRange.Personal,
                    new HalruaanCircleSpendResourceLogic { name = "HalruaanBonusCLCost" + tier, Cost = tier, Kind = HalruaanSpendKind.BonusCL, TierValue = bonusCl },
                    Run(new ContextActionHalruaanToggleBonusCL { Cost = tier, BonusCL = bonusCl }));
                child.CanTargetSelf = true;
                child.CanTargetFriends = false;
                child.CanTargetEnemies = false;
                child.CanTargetPoint = false;
                child.NotOffensive = true;
                child.SpellResistance = false;
                child.ActionBarAutoFillIgnored = true;
                if (aidIcon?.Icon != null) Set(child, "m_Icon", aidIcon.Icon);
                clVariants.Add(child);
            }

            var clVarComp = new AbilityVariants { name = "HalruaanBonusCLVariants" };
            Set(clVarComp, "m_Variants", clVariants.Select(Ref<BlueprintAbilityReference>).ToArray());
            BonusCLParentAbility = f.Ability(T("BonusCLParentAbility"), "环法（额外施法等级）",
                "以一个{g|Encyclopedia:Free_Action}自由动作{/g}消耗 1–5 点环法额外等级，使下一个法术或类法术能力的{g|Encyclopedia:Caster_Level}施法者等级{/g}提升 +2 至 +10（施法前可切换或取消退还点数）。",
                AbilityType.Supernatural, UnitCommand.CommandType.Free, AbilityRange.Personal, clVarComp);
            BonusCLParentAbility.CanTargetSelf = true;
            BonusCLParentAbility.NotOffensive = true;
            BonusCLParentAbility.SpellResistance = false;
            if (aidIcon?.Icon != null) Set(BonusCLParentAbility, "m_Icon", aidIcon.Icon);
            foreach (var c in clVariants) Set(c, "m_Parent", Ref<BlueprintAbilityReference>(BonusCLParentAbility));

            // 6. Circle Magic (Metamagic): Empower (2), Persistent (2), Maximize (3)
            var metaSpecs = new (string Key, string Label, Metamagic Magic, int Cost, BlueprintUnitFact IconSource)[]
            {
                ("Empower", "环法：法术强效", Metamagic.Empower, 2, empowerFeat),
                ("Persistent", "环法：法术顽强", Metamagic.Persistent, 2, persistentFeat),
                ("Maximize", "环法：法术极效", Metamagic.Maximize, 3, maximizeFeat)
            };
            var metaVariants = new List<BlueprintAbility>();
            foreach (var (key, label, magic, cost, iconSrc) in metaSpecs)
            {
                var child = f.Ability(T("CircleMeta" + key + "Ability"),
                    label,
                    $"以一个{{g|Encyclopedia:Free_Action}}自由动作{{/g}}消耗 {cost} 点环法额外等级，为你施放的下一个法术或类法术能力附加“{label.Substring(3)}”超魔效果（可与额外施法等级叠加，不受法术环位上限限制）。施法前再次点击可取消并退还点数。",
                    AbilityType.Supernatural, UnitCommand.CommandType.Free, AbilityRange.Personal,
                    new HalruaanCircleSpendResourceLogic { name = "HalruaanMetaCost_" + key, Cost = cost, Kind = HalruaanSpendKind.Metamagic, MetamagicFlag = magic },
                    Run(new ContextActionHalruaanToggleMetamagic { Cost = cost, Metamagic = magic }));
                child.CanTargetSelf = true;
                child.CanTargetFriends = false;
                child.CanTargetEnemies = false;
                child.CanTargetPoint = false;
                child.NotOffensive = true;
                child.SpellResistance = false;
                child.ActionBarAutoFillIgnored = true;
                if (iconSrc?.Icon != null) Set(child, "m_Icon", iconSrc.Icon);
                metaVariants.Add(child);
            }

            var metaVarComp = new AbilityVariants { name = "HalruaanMetaVariants" };
            Set(metaVarComp, "m_Variants", metaVariants.Select(Ref<BlueprintAbilityReference>).ToArray());
            MetamagicParentAbility = f.Ability(T("MetamagicParentAbility"), "环法（超魔）",
                "以一个{g|Encyclopedia:Free_Action}自由动作{/g}消耗环法额外等级，为下一个法术或类法术能力附加强效（2 点）、顽强（2 点）或极效（3 点）超魔效果。",
                AbilityType.Supernatural, UnitCommand.CommandType.Free, AbilityRange.Personal, metaVarComp);
            MetamagicParentAbility.CanTargetSelf = true;
            MetamagicParentAbility.NotOffensive = true;
            MetamagicParentAbility.SpellResistance = false;
            if (empowerFeat?.Icon != null) Set(MetamagicParentAbility, "m_Icon", empowerFeat.Icon);
            foreach (var c in metaVariants) Set(c, "m_Parent", Ref<BlueprintAbilityReference>(MetamagicParentAbility));

            // 7. Circle Leader Feature (granted at Halruaan Elder level 1)
            var grantPool = new AddAbilityResources { name = "HalruaanGrantCirclePool", RestoreAmount = false, RestoreOnLevelUp = false };
            Set(grantPool, "m_Resource", Ref<BlueprintAbilityResourceReference>(CirclePoolResource));

            CircleLeaderFeature = f.Feature(T("CircleLeaderFeature"), "环之导师", CircleLeaderDescription,
                grantPool,
                Facts(SelectMemberAbility, ClearMembersAbility, StartCircleAbility, BonusCLParentAbility, MetamagicParentAbility),
                new HalruaanCircleLeaderComponent { name = "HalruaanCircleLeaderRuntime" });
            CircleLeaderFeature.IsClassFeature = true;
            if (aidIcon?.Icon != null) Set(CircleLeaderFeature, "m_Icon", aidIcon.Icon);

            // 8. Red Wizard Circle Leader (level 5) & Great Circle Leader (level 10)
            RedWizardCircleLeaderFeature = f.Feature(T("RedWizardCircleLeaderFeature"), "环之导师", RedWizardCircleLeaderDescription,
                grantPool,
                Facts(SelectMemberAbility, ClearMembersAbility, StartCircleAbility, BonusCLParentAbility, MetamagicParentAbility),
                new HalruaanCircleLeaderComponent { name = "RedWizardCircleLeaderRuntime" });
            RedWizardCircleLeaderFeature.IsClassFeature = true;
            if (aidIcon?.Icon != null) Set(RedWizardCircleLeaderFeature, "m_Icon", aidIcon.Icon);

            RedWizardGreatCircleLeaderFeature = f.Feature(T("RedWizardGreatCircleLeaderFeature"), "高级环之导师", GreatCircleLeaderDescription);
            RedWizardGreatCircleLeaderFeature.IsClassFeature = true;
            if (aidIcon?.Icon != null) Set(RedWizardGreatCircleLeaderFeature, "m_Icon", aidIcon.Icon);

            RegisterInternalGuids(cache);
        }

        internal static bool HasAnyCircleLeader(UnitEntityData unit)
        {
            if (unit == null) return false;
            return (CircleLeaderFeature != null && unit.HasFact(CircleLeaderFeature))
                || (RedWizardCircleLeaderFeature != null && unit.HasFact(RedWizardCircleLeaderFeature));
        }

        internal static int GetMaxCircleMembers(UnitEntityData unit)
            => unit != null && RedWizardGreatCircleLeaderFeature != null && unit.HasFact(RedWizardGreatCircleLeaderFeature) ? 9 : 5;

        internal static bool IsEligibleMemberFor(UnitEntityData leader, UnitEntityData target)
        {
            if (leader == null || target == null || target == leader) return false;
            if (target.IsEnemy(leader)) return false;
            bool hasHalruaan = CircleLeaderFeature != null && leader.HasFact(CircleLeaderFeature);
            bool hasRedWizard = RedWizardCircleLeaderFeature != null && leader.HasFact(RedWizardCircleLeaderFeature);
            if (hasHalruaan && HalruaanElder.HalruaanAdeptFeat != null && target.HasFact(HalruaanElder.HalruaanAdeptFeat))
                return true;
            if (hasRedWizard)
            {
                var redWizardType = typeof(HalruaanCircleMagic).Assembly.GetType("CallOfTheWild.Wrath.Prototype.RedWizard");
                var tattooFeat = redWizardType?.GetProperty("TattooFocusFeat", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)?.GetValue(null) as BlueprintFeature;
                if (tattooFeat != null && target.HasFact(tattooFeat))
                    return true;
            }
            return false;
        }

        internal static string GetRequiredMemberFeatText(UnitEntityData leader)
        {
            bool hasHalruaan = leader != null && CircleLeaderFeature != null && leader.HasFact(CircleLeaderFeature);
            bool hasRedWizard = leader != null && RedWizardCircleLeaderFeature != null && leader.HasFact(RedWizardCircleLeaderFeature);
            if (hasHalruaan && hasRedWizard) return "“哈鲁阿导师”或“魔法纹身”";
            if (hasRedWizard) return "“魔法纹身”";
            return "“哈鲁阿导师”";
        }

        internal static void SyncResourceAmount(UnitEntityData unit, int poolAmount)
        {
            if (unit?.Descriptor?.Resources == null || CirclePoolResource == null) return;
            var resources = unit.Descriptor.Resources;
            if (!resources.ContainsResource(CirclePoolResource))
                resources.Add(CirclePoolResource, false);
            int current = resources.GetResourceAmount(CirclePoolResource);
            int target = Math.Max(0, Math.Min(100, poolAmount));
            if (current > target)
                resources.Spend(CirclePoolResource, current - target);
            else if (current < target)
                resources.Restore(CirclePoolResource, target - current);
        }

        internal static bool IsEligibleNextSpell(AbilityData data)
        {
            if (data == null || data.SourceItem != null || data.Blueprint == null) return false;
            if (IsCircleInternalAbility(data.Blueprint)) return false;
            var t = data.Blueprint.Type;
            return t == AbilityType.Spell || t == AbilityType.SpellLike;
        }

        internal static IEnumerable<UnitEntityData> FindEligibleLeadersFor(UnitEntityData caster)
        {
            if (caster == null || caster.IsInCombat) yield break;
            var seen = new HashSet<string>(StringComparer.Ordinal);

            // Check self as leader
            if (HasAnyCircleLeader(caster))
            {
                var lp = caster.Get<UnitPartHalruaanCircle>();
                if (lp != null && lp.CircleActive && !string.IsNullOrEmpty(lp.CurrentSessionId))
                {
                    var cp = caster.Get<UnitPartHalruaanCircle>();
                    if (cp == null || cp.LastSacrificedSessionId != lp.CurrentSessionId)
                    {
                        seen.Add(caster.UniqueId);
                        yield return caster;
                    }
                }
            }

            // Check party units as leaders
            var party = Game.Instance?.Player?.PartyAndPets;
            if (party == null) yield break;
            foreach (var unit in party)
            {
                if (unit == null || unit == caster || unit.Descriptor.State.IsDead || unit.IsInCombat) continue;
                if (seen.Contains(unit.UniqueId)) continue;
                if (!HasAnyCircleLeader(unit)) continue;
                var lp = unit.Get<UnitPartHalruaanCircle>();
                if (lp == null || !lp.CircleActive || string.IsNullOrEmpty(lp.CurrentSessionId)) continue;
                if (!lp.Members.Contains(caster.UniqueId)) continue;
                var cp = caster.Get<UnitPartHalruaanCircle>();
                if (cp != null && cp.LastSacrificedSessionId == lp.CurrentSessionId) continue;
                seen.Add(unit.UniqueId);
                yield return unit;
            }
        }

        internal static UnitEntityData FindUnitById(string uniqueId)
        {
            if (string.IsNullOrEmpty(uniqueId)) return null;
            var party = Game.Instance?.Player?.PartyAndPets;
            if (party != null)
            {
                foreach (var u in party)
                    if (u != null && u.UniqueId == uniqueId) return u;
            }
            var units = Game.Instance?.State?.Units;
            if (units != null)
            {
                foreach (var u in units)
                    if (u != null && u.UniqueId == uniqueId) return u;
            }
            return null;
        }

        // Inject "环法献祭" into AbilityData.GetConversions when in active circle out of combat
        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.GetConversions))]
        private static class CircleSacrificeConversionsPatch
        {
            private static void Postfix(AbilityData __instance, ref IEnumerable<AbilityData> __result)
            {
                if (SacrificeDummyAbility == null || __instance == null || __instance.SourceItem != null) return;
                if (__instance.Blueprint == null || __instance.Blueprint.Type != AbilityType.Spell) return;
                if (IsCircleInternalAbility(__instance.Blueprint)) return;
                var sb = __instance.Spellbook;
                if (sb == null || __instance.SpellLevel < 1) return;
                var caster = __instance.Caster?.Unit;
                if (caster == null || caster.IsInCombat) return;
                if (!sb.CanSpend(__instance)) return;

                var leaders = FindEligibleLeadersFor(caster).ToList();
                if (leaders.Count == 0) return;

                var list = (__result ?? Enumerable.Empty<AbilityData>()).ToList();
                foreach (var leader in leaders)
                {
                    var conv = new AbilityData(SacrificeDummyAbility, sb, __instance.SpellLevel)
                    {
                        DecorationBorderNumber = __instance.DecorationBorderNumber,
                        DecorationColorNumber = __instance.DecorationColorNumber,
                        ConvertedFrom = __instance
                    };
                    SacrificeTargets.Add(conv, new SacrificeTargetInfo
                    {
                        LeaderUnitId = leader.UniqueId,
                        SpellLevel = __instance.SpellLevel
                    });
                    if (!list.Any(a => a != null && a.Blueprint == SacrificeDummyAbility && a.ConvertedFrom == __instance))
                        list.Add(conv);
                }
                __result = list;
            }
        }
    }

    public enum HalruaanSpendKind
    {
        BonusCL,
        Metamagic
    }

    [TypeId("c8a1f2084d9a4c1b8e21a00200000001")]
    public sealed class UnitPartHalruaanCircle : UnitPart, ISpellBookRest, IGlobalSubscriber
    {
        [JsonProperty] public readonly List<string> Members = new List<string>();
        [JsonProperty] public bool CircleActive;
        [JsonProperty] public string CurrentSessionId;
        [JsonProperty] public string LastSacrificedSessionId;
        [JsonProperty] public int PoolAmount;
        [JsonProperty] public int PendingBonusCL;
        [JsonProperty] public Metamagic PendingMetamagic;

        public void OnSpellBookRestHandler(UnitEntityData unit)
        {
            if (unit == null || unit != Owner) return;
            CircleActive = false;
            CurrentSessionId = null;
            LastSacrificedSessionId = null;
            PoolAmount = 0;
            PendingBonusCL = 0;
            PendingMetamagic = 0;
            HalruaanCircleMagic.SyncResourceAmount(Owner, 0);
        }
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("c8a1f2084d9a4c1b8e21a00200000002")]
    public sealed class HalruaanCircleLeaderComponent : UnitFactComponentDelegate,
        IInitiatorRulebookHandler<RuleCalculateAbilityParams>,
        IInitiatorRulebookHandler<RuleCastSpell>,
        IInitiatorRulebookSubscriber
    {
        private static readonly ConditionalWeakTable<RuleCalculateAbilityParams, object> AppliedParams =
            new ConditionalWeakTable<RuleCalculateAbilityParams, object>();

        protected override void OnTurnOn()
        {
            if (Owner == null) return;
            var part = Owner.Ensure<UnitPartHalruaanCircle>();
            HalruaanCircleMagic.SyncResourceAmount(Owner, part.PoolAmount);
        }

        public void OnEventAboutToTrigger(RuleCalculateAbilityParams evt)
        {
            if (Owner == null || evt == null) return;
            if (!HalruaanCircleMagic.IsEligibleNextSpell(evt.AbilityData)) return;
            if (AppliedParams.TryGetValue(evt, out _)) return;
            AppliedParams.Add(evt, evt);
            var part = Owner.Get<UnitPartHalruaanCircle>();
            if (part == null) return;

            if (part.PendingBonusCL > 0)
                evt.AddBonusCasterLevel(part.PendingBonusCL, ModifierDescriptor.UntypedStackable);

            if (part.PendingMetamagic != 0)
            {
                TryAddMeta(evt, part.PendingMetamagic, Metamagic.Empower);
                TryAddMeta(evt, part.PendingMetamagic, Metamagic.Persistent);
                TryAddMeta(evt, part.PendingMetamagic, Metamagic.Maximize);
            }
        }

        private static void TryAddMeta(RuleCalculateAbilityParams evt, Metamagic mask, Metamagic flag)
        {
            if ((mask & flag) == 0) return;
            if (evt.AbilityData != null && evt.AbilityData.HasMetamagic(flag)) return;
            evt.AddMetamagic(flag);
        }

        public void OnEventDidTrigger(RuleCalculateAbilityParams evt) { }

        public void OnEventAboutToTrigger(RuleCastSpell evt) { }

        public void OnEventDidTrigger(RuleCastSpell evt)
        {
            if (Owner == null || evt?.Spell == null) return;
            if (!HalruaanCircleMagic.IsEligibleNextSpell(evt.Spell)) return;
            var part = Owner.Get<UnitPartHalruaanCircle>();
            if (part == null) return;
            if (part.PendingBonusCL <= 0 && part.PendingMetamagic == 0) return;

            part.PendingBonusCL = 0;
            part.PendingMetamagic = 0;
        }
    }

    [AllowedOn(typeof(BlueprintAbility), false)]
    [TypeId("c8a1f2084d9a4c1b8e21a00200000003")]
    public sealed class HalruaanCircleMemberTargetRestriction : BlueprintComponent, IAbilityTargetRestriction
    {
        public bool IsTargetRestrictionPassed(UnitEntityData caster, TargetWrapper target)
        {
            var u = target?.Unit;
            return HalruaanCircleMagic.IsEligibleMemberFor(caster, u);
        }

        public string GetAbilityTargetRestrictionUIText(UnitEntityData caster, TargetWrapper target)
            => $"目标必须是拥有{HalruaanCircleMagic.GetRequiredMemberFeatText(caster)}专长的其他友方角色。";
    }

    [AllowedOn(typeof(BlueprintAbility), false)]
    [TypeId("c8a1f2084d9a4c1b8e21a00200000004")]
    public sealed class HalruaanStartCircleRestriction : BlueprintComponent, IAbilityRestriction
    {
        public bool IsAbilityRestrictionPassed(AbilityData ability)
        {
            var caster = ability?.Caster?.Unit;
            if (caster == null || caster.IsInCombat) return false;
            var part = caster.Get<UnitPartHalruaanCircle>();
            if (part == null || part.CircleActive) return false;
            return CountValidMembers(caster, part) >= 2;
        }

        internal static int CountValidMembers(UnitEntityData caster, UnitPartHalruaanCircle part)
        {
            if (caster == null || part == null) return 0;
            int count = 0;
            foreach (var id in part.Members)
            {
                var m = HalruaanCircleMagic.FindUnitById(id);
                if (m != null && !m.Descriptor.State.IsDead && HalruaanCircleMagic.IsEligibleMemberFor(caster, m))
                {
                    count++;
                }
            }
            return count;
        }

        public string GetAbilityRestrictionUIText()
            => "需处于战斗外、每日尚未开启环法且至少已选择 2 名有效环法成员。";
    }

    [AllowedOn(typeof(BlueprintAbility), false)]
    [TypeId("c8a1f2084d9a4c1b8e21a00200000005")]
    public sealed class HalruaanCircleSpendResourceLogic : BlueprintComponent, IAbilityResourceLogic, IAbilityRestriction
    {
        public int Cost;
        public HalruaanSpendKind Kind;
        public int TierValue;
        public Metamagic MetamagicFlag;

        public BlueprintAbilityResource RequiredResource => HalruaanCircleMagic.CirclePoolResource;
        public bool IsSpendResource => true;
        public int CalculateCost(AbilityData ability) => Cost;
        public void Spend(AbilityData ability) { }

        public bool IsAbilityRestrictionPassed(AbilityData ability)
        {
            var caster = ability?.Caster?.Unit;
            if (caster == null) return false;
            var part = caster.Get<UnitPartHalruaanCircle>();
            if (part == null) return false;

            if (Kind == HalruaanSpendKind.BonusCL)
            {
                if (part.PendingBonusCL == TierValue) return true; // click again to cancel and refund
                int refund = part.PendingBonusCL > 0 ? part.PendingBonusCL / 2 : 0;
                return part.PoolAmount + refund >= Cost;
            }
            else
            {
                if ((part.PendingMetamagic & MetamagicFlag) != 0) return true; // click again to cancel and refund
                return part.PoolAmount >= Cost;
            }
        }

        public string GetAbilityRestrictionUIText() => $"环法额外等级不足（需要 {Cost} 点）。";
    }

    [TypeId("c8a1f2084d9a4c1b8e21a00200000006")]
    public sealed class ContextActionHalruaanToggleMember : ContextAction
    {
        public override string GetCaption() => "选择或移出环法成员";

        public override void RunAction()
        {
            var caster = Context?.MaybeCaster;
            var target = Target?.Unit;
            if (caster == null || target == null || target == caster) return;
            var part = caster.Ensure<UnitPartHalruaanCircle>();
            int maxMembers = HalruaanCircleMagic.GetMaxCircleMembers(caster);
            if (part.Members.Contains(target.UniqueId))
            {
                part.Members.Remove(target.UniqueId);
                UIUtility.SendWarning($"已将 {target.CharacterName} 移出环法成员列表（当前 {part.Members.Count}/{maxMembers}）。");
                return;
            }
            if (part.Members.Count >= maxMembers)
            {
                UIUtility.SendWarning($"环法成员已达上限（至多 {maxMembers} 名）。");
                return;
            }
            part.Members.Add(target.UniqueId);
            UIUtility.SendWarning($"已将 {target.CharacterName} 加入环法成员列表（当前 {part.Members.Count}/{maxMembers}）。");
        }
    }

    [TypeId("c8a1f2084d9a4c1b8e21a00200000007")]
    public sealed class ContextActionHalruaanClearMembers : ContextAction
    {
        public override string GetCaption() => "清空环法成员";

        public override void RunAction()
        {
            var caster = Context?.MaybeCaster;
            if (caster == null) return;
            var part = caster.Ensure<UnitPartHalruaanCircle>();
            part.Members.Clear();
            UIUtility.SendWarning("已清空全部环法成员。");
        }
    }

    [TypeId("c8a1f2084d9a4c1b8e21a00200000008")]
    public sealed class ContextActionHalruaanStartCircle : ContextAction
    {
        public override string GetCaption() => "开始环法";

        public override void RunAction()
        {
            var caster = Context?.MaybeCaster;
            if (caster == null || caster.IsInCombat) return;
            var part = caster.Ensure<UnitPartHalruaanCircle>();
            if (part.CircleActive) return;
            part.CircleActive = true;
            part.CurrentSessionId = Guid.NewGuid().ToString("N");
            UIUtility.SendWarning($"{caster.CharacterName} 开启了环法仪式，参与者可在战斗外献祭法术。");
        }
    }

    [TypeId("c8a1f2084d9a4c1b8e21a00200000009")]
    public sealed class ContextActionHalruaanSacrificeSpell : ContextAction
    {
        public override string GetCaption() => "环法献祭";

        public override void RunAction()
        {
            var caster = Context?.MaybeCaster;
            var ability = Context?.SourceAbilityContext?.Ability;
            if (caster == null || ability == null) return;
            if (!HalruaanCircleMagic.TryGetSacrificeInfo(ability, out var info) || info == null) return;

            var leader = HalruaanCircleMagic.FindUnitById(info.LeaderUnitId);
            if (leader == null) return;
            var leaderPart = leader.Get<UnitPartHalruaanCircle>();
            if (leaderPart == null || !leaderPart.CircleActive || string.IsNullOrEmpty(leaderPart.CurrentSessionId)) return;

            var casterPart = caster.Ensure<UnitPartHalruaanCircle>();
            if (casterPart.LastSacrificedSessionId == leaderPart.CurrentSessionId) return;

            int gained = Math.Max(1, info.SpellLevel);
            casterPart.LastSacrificedSessionId = leaderPart.CurrentSessionId;
            leaderPart.PoolAmount = Math.Min(100, leaderPart.PoolAmount + gained);
            HalruaanCircleMagic.SyncResourceAmount(leader, leaderPart.PoolAmount);
            UIUtility.SendWarning($"{caster.CharacterName} 献祭了 {gained} 环法术，{leader.CharacterName} 获得 {gained} 点环法额外等级（当前 {leaderPart.PoolAmount} 点）。");
        }
    }

    [TypeId("c8a1f2084d9a4c1b8e21a0020000000a")]
    public sealed class ContextActionHalruaanToggleBonusCL : ContextAction
    {
        public int Cost;
        public int BonusCL;

        public override string GetCaption() => $"环法：+{BonusCL} 施法者等级";

        public override void RunAction()
        {
            var caster = Context?.MaybeCaster;
            if (caster == null) return;
            var part = caster.Ensure<UnitPartHalruaanCircle>();

            if (part.PendingBonusCL == BonusCL)
            {
                part.PendingBonusCL = 0;
                part.PoolAmount = Math.Min(100, part.PoolAmount + Cost);
                HalruaanCircleMagic.SyncResourceAmount(caster, part.PoolAmount);
                return;
            }

            int refund = part.PendingBonusCL > 0 ? part.PendingBonusCL / 2 : 0;
            if (part.PoolAmount + refund < Cost) return;

            part.PoolAmount = part.PoolAmount + refund - Cost;
            part.PendingBonusCL = BonusCL;
            HalruaanCircleMagic.SyncResourceAmount(caster, part.PoolAmount);
        }
    }

    [TypeId("c8a1f2084d9a4c1b8e21a0020000000b")]
    public sealed class ContextActionHalruaanToggleMetamagic : ContextAction
    {
        public int Cost;
        public Metamagic Metamagic;

        public override string GetCaption() => $"环法：{Metamagic}";

        public override void RunAction()
        {
            var caster = Context?.MaybeCaster;
            if (caster == null) return;
            var part = caster.Ensure<UnitPartHalruaanCircle>();

            if ((part.PendingMetamagic & Metamagic) != 0)
            {
                part.PendingMetamagic &= ~Metamagic;
                part.PoolAmount = Math.Min(100, part.PoolAmount + Cost);
                HalruaanCircleMagic.SyncResourceAmount(caster, part.PoolAmount);
                return;
            }

            if (part.PoolAmount < Cost) return;
            part.PoolAmount -= Cost;
            part.PendingMetamagic |= Metamagic;
            HalruaanCircleMagic.SyncResourceAmount(caster, part.PoolAmount);
        }
    }
}
