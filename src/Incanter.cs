// Spheres of Power: Incanter (咒术使) base class & 5 specializations.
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
using Kingmaker.Blueprints.Root;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Components;
using static CallOfTheWild.Wrath.Prototype.PsychicAssets;

namespace CallOfTheWild.Wrath.Prototype
{
    internal static class Incanter
    {
        internal const string ModuleName = "Spheres of Power: Incanter";

        private const string WizardClassId = "ba34257984f4c41408ce1dc2004e342e";
        private const string ClericClassId = "67819271767a9dd4fbfd4ae700befea0";
        private const string SorcererClassId = "b3a505fb61437dc4097f43c3f8f9a4cf";
        private const string OracleClassId = "20ce9bf8af32bee4c8557a045ab499b1";
        private const string RootId = "2d77316c72b9ed44f888ceefc2a131f6";
        private const string SimpleWeaponProficiencyId = "e70ecf1ed95ca2f40b754f1adb22bbdd";
        private const string DomainsSelectionId = "48525e5da45c9c243a343fc6545dbdb9";
        private const string SorcererBloodlineSelectionId = "24bef8d1bee12274686f6da6ccbc8914";
        private const string OracleMysterySelectionId = "5531b975dcdf0e24c98f1ff7e017e741";
        private const string OracleRevelationSelectionId = "60008a10ad7ad6543b1f63016741a5d2";
        private const string ChannelPositiveFeatureId = "a79013ff4bcd4864cb669622a29ddafb";
        private const string ChannelNegativeFeatureId = "3adb2c906e031ee41a01bfc1d5fb7eea";
        private const string FireballIconId = "2d81362af43aeac4387a3d4fced489c3";

        private const string ClassDescription =
            "“每个人都希望能有魔法来帮他们解决难题，可是却没有人愿意相信真的有魔法。”\n" +
            "咒术使（Incanter）是施法者最纯粹的形式之一，他们将毕生精力用于探索和学习魔法技艺的知识。他们的能力几乎完全取决于他们对魔域与咒术专精的选择。\n" +
            "• {g|Encyclopedia:Hit_Dice}生命骰{/g}：d6\n" +
            "• {g|Encyclopedia:BAB}基础攻击加值{/g}：1/2（低）\n" +
            "• 豁免：高意志，低强韧与反射\n" +
            "• 每级技能点：4 + 智力调整值\n" +
            "• {g|Encyclopedia:Caster_Level}施法者等级{/g}：高阶域法师（每级 +1 CL）\n" +
            "• 魔域天赋：每级 1 项，且每个奇数等级额外获得 1 项（1 级额外再获得 2 项），均在升级界面直接选取；工作台快捷键为 P。\n" +
            "• 奖励专长：1 级、2 级及之后每 2 级获得 1 项奖励专长（可选取「额外魔域天赋」或超魔专长），可用于兑换至多 5 点「咒术专精」。";

        private const string ClassShortDescription =
            "高阶域法师（全 CL 成长），拥有最多魔域天赋与可定制「咒术专精」的纯粹魔域施法者。";

        internal static string T(string token) => "Incanter" + token;

        internal static BlueprintCharacterClass Class { get; private set; }
        internal static BlueprintFeature DestructionSpecFeature { get; private set; }
        internal static BlueprintBuff PenetratingBlastBuff { get; private set; }
        internal static BlueprintAbilityResource PenetratingBlastResource { get; private set; }
        internal static BlueprintFeatureSelection DomainSpecSelection { get; private set; }
        internal static BlueprintFeatureSelection BloodlineSpecSelection { get; private set; }
        internal static BlueprintFeatureSelection MysterySpecSelection { get; private set; }
        internal static BlueprintFeatureSelection RevelationSpecSelection { get; private set; }
        internal static BlueprintFeatureSelection DestructionSpecBonusTalentSelection { get; private set; }
        internal static BlueprintFeatureSelection BonusFeatSelection { get; private set; }
        internal static BlueprintFeature SkippedBonusFeatMarker { get; private set; }

        private static readonly HashSet<BlueprintGuid> AdaptedDomains = new HashSet<BlueprintGuid>();
        private static readonly Dictionary<BlueprintGuid, int> SpecCosts = new Dictionary<BlueprintGuid, int>();

        private static readonly int[] BonusFeatLevels = { 1, 2, 4, 6, 8, 10, 12, 14, 16, 18, 20 };

        private static LevelEntry Entry(int level, params BlueprintFeatureBase[] features)
        {
            var e = new LevelEntry { Level = level };
            e.SetFeatures(features);
            return e;
        }

        internal static int GetSpentSpecPoints(UnitDescriptor unit)
        {
            if (unit == null) return 0;
            int total = 0;
            foreach (var kv in SpecCosts)
            {
                var bp = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(kv.Key);
                if (bp != null && unit.HasFact(bp))
                    total += kv.Value;
            }
            return total;
        }

        internal static bool IsBonusFeatLostAtLevel(int spentPoints, int classLevel)
        {
            switch (spentPoints)
            {
                case 0: return false;
                case 1: return classLevel == 1 || classLevel == 10 || classLevel == 20;
                case 2: return classLevel == 1 || classLevel == 6 || classLevel == 10 || classLevel == 14 || classLevel == 20;
                case 3: return classLevel == 1 || classLevel == 2 || classLevel == 6 || classLevel == 10 || classLevel == 14 || classLevel == 18 || classLevel == 20;
                case 4: return classLevel == 1 || classLevel == 2 || classLevel == 6 || classLevel == 8 || classLevel == 10 || classLevel == 14 || classLevel == 16 || classLevel == 18 || classLevel == 20;
                default: return true; // 5+ points loses all bonus feats
            }
        }

        internal static void Register(BlueprintsCache cache)
        {
            if (cache.Load(Id(T("ClassAsset"))) is BlueprintCharacterClass existingClass)
            {
                Class = existingClass;
                SpheresRules.RegisterClass(Class, SphereTier.High);
                DestructionSpecFeature = cache.Load(Id(T("SpecDestruction"))) as BlueprintFeature;
                DomainSpecSelection = cache.Load(Id(T("SpecDomainSelection"))) as BlueprintFeatureSelection;
                BloodlineSpecSelection = cache.Load(Id(T("SpecBloodlineSelection"))) as BlueprintFeatureSelection;
                MysterySpecSelection = cache.Load(Id(T("SpecMysterySelection"))) as BlueprintFeatureSelection;
                RevelationSpecSelection = cache.Load(Id(T("SpecRevelationSelection"))) as BlueprintFeatureSelection;
                DestructionSpecBonusTalentSelection = cache.Load(Id(T("SpecDestructionBonusTalentSelection"))) as BlueprintFeatureSelection;
                BonusFeatSelection = cache.Load(Id(T("BonusFeatSelection"))) as BlueprintFeatureSelection;
                SkippedBonusFeatMarker = cache.Load(Id(T("BonusFeatSkipped"))) as BlueprintFeature;
                Contemplative.ReconcileDomainsFor(cache, Class, AdaptedDomains, DomainSpecSelection);
                return;
            }

            var f = new PsychicAssets(cache);
            var wizard = f.Native<BlueprintCharacterClass>(WizardClassId);
            var cleric = f.Native<BlueprintCharacterClass>(ClericClassId);
            var sorcerer = f.Native<BlueprintCharacterClass>(SorcererClassId);
            var oracle = f.Native<BlueprintCharacterClass>(OracleClassId);
            var root = f.Native<BlueprintRoot>(RootId);
            var simpleProf = f.Native<BlueprintFeature>(SimpleWeaponProficiencyId);
            var fireballIcon = f.Native<BlueprintAbility>(FireballIconId).Icon;

            if (root.Progression == null)
                throw new InvalidOperationException("Incanter native root progression missing.");

            Class = f.Add(new BlueprintCharacterClass
            {
                LocalizedName = Text(T("Class"), "name", "咒术使"),
                LocalizedDescription = Text(T("Class"), "description", ClassDescription),
                LocalizedDescriptionShort = Text(T("Class"), "short", ClassShortDescription),
                SkillPoints = 4,
                PrestigeClass = false,
                HideInUI = false,
                ClassSkills = new[]
                {
                    StatType.SkillKnowledgeArcana,
                    StatType.SkillKnowledgeWorld,
                    StatType.SkillLoreNature,
                    StatType.SkillLoreReligion,
                    StatType.SkillMobility,
                    StatType.SkillPersuasion
                },
                IsArcaneCaster = true,
                IsDivineCaster = false,
                RecommendedAttributes = new[] { StatType.Intelligence, StatType.Constitution, StatType.Dexterity },
                NotRecommendedAttributes = Array.Empty<StatType>(),
                PrimaryColor = wizard.PrimaryColor,
                SecondaryColor = wizard.SecondaryColor,
                StartingGold = wizard.StartingGold,
                MaleEquipmentEntities = wizard.MaleEquipmentEntities,
                FemaleEquipmentEntities = wizard.FemaleEquipmentEntities,
                ComponentsArray = Array.Empty<BlueprintComponent>()
            }, T("ClassAsset"), "", "");

            Set(Class, "HitDie", Get(wizard, "HitDie"));                        // d6
            Set(Class, "m_BaseAttackBonus", Get(wizard, "m_BaseAttackBonus"));   // Low BAB
            Set(Class, "m_FortitudeSave", Get(wizard, "m_FortitudeSave"));       // Low Fort
            Set(Class, "m_ReflexSave", Get(wizard, "m_ReflexSave"));             // Low Ref
            Set(Class, "m_WillSave", Get(wizard, "m_WillSave"));                 // High Will
            foreach (var field in new[] { "m_StartingItems", "m_EquipmentEntities", "m_Difficulty" })
                Set(Class, field, Get(wizard, field));
            Set(Class, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());
            if (wizard.m_Icon != null) Set(Class, "m_Icon", wizard.m_Icon);

            // Register as High Spherecaster
            SpheresRules.RegisterClass(Class, SphereTier.High);

            // --- Build the 5 Specializations ---
            var noSpec1 = f.Feature(T("NoSpec1"), "无咒术专精（0 点）",
                "不选择咒术专精，保留所有奖励专长位。");
            var noSpec2 = f.Feature(T("NoSpec2"), "无第二咒术专精（0 点）",
                "不再额外选择第二项咒术专精。");

            // 1. Cleric Domains (1 pt)
            var specDomain = BuildClericDomainSpec(f, cache, cleric, fireballIcon);
            SpecCosts[specDomain.AssetGuid] = 1;

            // 2. Sorcerer Bloodline (2 pts)
            var specBloodline = BuildSorcererBloodlineSpec(f, cache, sorcerer);
            SpecCosts[specBloodline.AssetGuid] = 2;

            // 3. Channel Energy (2 pts)
            var specChannel = BuildChannelEnergySpec(f, cache);
            SpecCosts[specChannel.AssetGuid] = 2;

            // 4. Oracular Vocation (3 pts)
            var specOracular = BuildOracularVocationSpec(f, cache, oracle);
            SpecCosts[specOracular.AssetGuid] = 3;

            // 5. Sphere Specialization: Destruction (3 pts)
            var specDestruction = BuildDestructionSpec(f, fireballIcon);
            SpecCosts[specDestruction.AssetGuid] = 3;

            // Specialization Selections at level 1 (budget max 5 pts)
            var specChoices1 = new BlueprintFeatureBase[] { noSpec1, specDomain, specBloodline, specChannel, specOracular, specDestruction };
            var specSel1 = f.Add(new BlueprintFeatureSelection
            {
                Ranks = 1,
                Obligatory = true,
                IsClassFeature = true
            }, T("SpecSelection1"), "咒术专精（主）",
                "在 1 级时选择是否投入奖励专长兑换咒术专精（至多共 5 点）。选择后将按消耗点数抵扣对应等级的奖励专长。");
            Set(specSel1, "m_AllFeatures", specChoices1.Select(Ref<BlueprintFeatureReference>).ToArray());
            Set(specSel1, "m_Features", specChoices1.Select(Ref<BlueprintFeatureReference>).ToArray());

            // Second slot gated by remaining budget <= 5
            var specChoices2 = new BlueprintFeatureBase[] { noSpec2, specDomain, specBloodline, specChannel, specOracular, specDestruction };
            var specSel2 = f.Add(new BlueprintFeatureSelection
            {
                Ranks = 1,
                Obligatory = true,
                IsClassFeature = true
            }, T("SpecSelection2"), "咒术专精（副）",
                "若主专精消耗不超过 4 点，可额外选择第二项咒术专精（总消耗不超过 5 点）。");
            Set(specSel2, "m_AllFeatures", specChoices2.Select(Ref<BlueprintFeatureReference>).ToArray());
            Set(specSel2, "m_Features", specChoices2.Select(Ref<BlueprintFeatureReference>).ToArray());

            // Add budget prerequisites to each spec option so Slot 2 cannot exceed 5 points or pick the same spec (except Cleric Domains which can be picked once per slot or handled natively)
            foreach (var kv in SpecCosts)
            {
                var bp = f.Assets.Values.OfType<BlueprintFeature>().FirstOrDefault(x => x.AssetGuid == kv.Key);
                if (bp != null)
                {
                    bp.ComponentsArray = (bp.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                        .Concat(new BlueprintComponent[]
                        {
                            new PrerequisiteIncanterSpecBudget { name = "ReqSpecBudget_" + kv.Value, Cost = kv.Value, Group = Prerequisite.GroupType.All }
                        }).ToArray();
                }
            }

            // Bonus Feat Selection (1, 2, 4, ..., 20)
            SkippedBonusFeatMarker = f.Feature(T("BonusFeatSkipped"), "专精点数抵扣（跳过此专长）",
                "由于你在 1 级选择了咒术专精，本等级的咒术使奖励专长已被专精点数抵扣。",
                new PrerequisiteIncanterBonusFeatLost { name = "ReqIncanterFeatLost", Group = Prerequisite.GroupType.All });
            SkippedBonusFeatMarker.HideInCharacterSheetAndLevelUp = false;

            BonusFeatSelection = BuildBonusFeatSelection(f, cache, SkippedBonusFeatMarker);

            // Level Entries (1..20)
            // Magic Talents are selected during level-up; Magic Tradition & Spellbook customization are in the Spheres Workbench (P).
            var entries = new List<LevelEntry>();
            for (int lvl = 1; lvl <= 20; lvl++)
            {
                var list = new List<BlueprintFeatureBase>();
                if (lvl == 1)
                {
                    list.Add(simpleProf);
                    list.Add(SpheresCore.CasterFoundationFeature);
                    list.Add(specSel1);
                    list.Add(specSel2);
                    if (SpheresCore.MagicTalentSelection != null)
                    {
                        list.Add(SpheresCore.MagicTalentSelection);
                        list.Add(SpheresCore.MagicTalentSelection);
                    }
                }

                if (SpheresCore.MagicTalentSelection != null)
                {
                    list.Add(SpheresCore.MagicTalentSelection);
                    if (lvl % 2 == 1)
                        list.Add(SpheresCore.MagicTalentSelection);
                }

                if (BonusFeatLevels.Contains(lvl))
                    list.Add(BonusFeatSelection);

                entries.Add(Entry(lvl, list.ToArray()));
            }

            var progression = f.Add(new BlueprintProgression
            {
                Ranks = 1,
                LevelEntries = entries.ToArray(),
                UIGroups = Array.Empty<UIGroup>()
            }, T("Progression"), "", "");
            Set(progression, "m_Classes", new[] { new BlueprintProgression.ClassWithLevel { m_Class = Ref<BlueprintCharacterClassReference>(Class) } });
            Set(progression, "m_UIDeterminatorsGroup", new BlueprintFeatureBaseReference[]
            {
                Ref<BlueprintFeatureBaseReference>(simpleProf),
                Ref<BlueprintFeatureBaseReference>(SpheresCore.CasterFoundationFeature),
                Ref<BlueprintFeatureBaseReference>(specSel1)
            });
            Set(Class, "m_Progression", Ref<BlueprintProgressionReference>(progression));

            var assets = f.Assets.Values.ToArray();
            foreach (var bp in assets) PsychicRepairComponents.UniqueNames(bp);
            f.Enable();

            var existing = assets.Select(bp => cache.Load(bp.AssetGuid)).ToArray();
            for (int i = 0; i < assets.Length; i++)
                if (existing[i] != null && existing[i].GetType() != assets[i].GetType())
                    throw new InvalidOperationException("Incanter GUID belongs to unexpected content: " + assets[i].AssetGuid);
            if (existing.Any(bp => bp != null) && existing.Any(bp => bp == null))
                throw new InvalidOperationException("Incanter registration is only partially present.");

            var previousClasses = (BlueprintCharacterClassReference[])Get(root.Progression, "m_CharacterClasses") ?? Array.Empty<BlueprintCharacterClassReference>();
            var added = new List<SimpleBlueprint>();
            try
            {
                for (int i = 0; i < assets.Length; i++)
                    if (existing[i] == null) { cache.AddCachedBlueprint(assets[i].AssetGuid, assets[i]); added.Add(assets[i]); }
                if (!previousClasses.Any(r => r?.Guid == Class.AssetGuid))
                    Set(root.Progression, "m_CharacterClasses", previousClasses.Concat(new[] { Ref<BlueprintCharacterClassReference>(Class) }).ToArray());
            }
            catch
            {
                Set(root.Progression, "m_CharacterClasses", previousClasses);
                foreach (var bp in added) cache.RemoveCachedBlueprint(bp.AssetGuid);
                throw;
            }

            Contemplative.ReconcileDomainsFor(cache, Class, AdaptedDomains, DomainSpecSelection);
            SpheresCore.SyncTalentSelections();
        }

        private static BlueprintFeature BuildClericDomainSpec(
            PsychicAssets f, BlueprintsCache cache, BlueprintCharacterClass cleric, UnityEngine.Sprite icon)
        {
            const string desc =
                "消耗专精点：1\n" +
                "咒术使获得其选择的一个牧师领域所关联的力量与能力，以自身咒术使等级作为牧师等级（若同时拥有牧师等其他赋予相同领域的职业则叠加），但不获得领域法术。\n" +
                "在决定领域能力强度时，以自身施法主属性调整值代替感知。";

            var domainsSource = f.Native<BlueprintFeatureSelection>(DomainsSelectionId);
            DomainSpecSelection = f.Clone(domainsSource, T("SpecDomainSelection"), "咒术专精：选择牧师领域", desc);
            DomainSpecSelection.Ranks = 2;
            DomainSpecSelection.Obligatory = true;
            DomainSpecSelection.IsClassFeature = true;
            DomainSpecSelection.Group = FeatureGroup.None;
            DomainSpecSelection.Groups = Array.Empty<FeatureGroup>();
            DomainSpecSelection.ComponentsArray = Array.Empty<BlueprintComponent>();
            var domainRefs = ((BlueprintFeatureReference[])Get(domainsSource, "m_AllFeatures") ?? Array.Empty<BlueprintFeatureReference>()).ToArray();
            Set(DomainSpecSelection, "m_AllFeatures", domainRefs);
            Set(DomainSpecSelection, "m_Features", domainRefs);

            var feature = f.Feature(T("SpecDomain"), "咒术专精：牧师领域（1 点）", desc,
                new AddFeatureOnClassLevel
                {
                    name = "IncanterDomainGrant",
                    Level = 1,
                    BeforeThisLevel = false
                });
            // Grant DomainSpecSelection directly via AddFacts or level 1 selection
            // Using AddFeatureOnClassLevel grants a feature; for BlueprintFeatureSelection we use a BlueprintProgression or direct selection
            // Actually, in Wrath, granting a BlueprintFeatureSelection via AddFacts inside a feature does NOT open a selection in level-up;
            // instead, we put DomainSpecSelection in a BlueprintProgression!
            var prog = f.Add(new BlueprintProgression
            {
                Ranks = 1,
                IsClassFeature = true,
                LevelEntries = new[] { Entry(1, DomainSpecSelection) }
            }, T("SpecDomainProg"), "咒术专精：牧师领域（1 点）", desc);
            Set(prog, "m_Classes", new[] { new BlueprintProgression.ClassWithLevel { m_Class = Ref<BlueprintCharacterClassReference>(Class) } });
            if (domainsSource.Icon != null) Set(prog, "m_Icon", domainsSource.Icon);
            return prog;
        }

        private static BlueprintFeature BuildSorcererBloodlineSpec(
            PsychicAssets f, BlueprintsCache cache, BlueprintCharacterClass sorcerer)
        {
            const string desc =
                "消耗专精点：2\n" +
                "咒术使获得其选择的一个术士血统的血统力量（不获得血统法术、血统专长或血统奥秘）。\n" +
                "以自身咒术使等级作为术士等级（若同时拥有术士血统则叠加）；若施法主属性调整值高于魅力，则以施法主属性代替魅力决定血统力量。";

            var sourceSelection = f.Native<BlueprintFeatureSelection>(SorcererBloodlineSelectionId);
            var adaptedBloodlines = new List<BlueprintFeatureReference>();

            foreach (var feat in sourceSelection.AllFeatures.OfType<BlueprintProgression>())
            {
                var token = T("Bloodline_" + feat.AssetGuid.ToString());
                var cloned = f.Clone(feat, token, feat.Name ?? "术士血统", desc);
                var byLevel = new Dictionary<int, List<BlueprintFeatureBase>>();
                void AddAt(int lvl, BlueprintFeatureBase bp)
                {
                    if (bp == null) return;
                    if (!byLevel.TryGetValue(lvl, out var list))
                    {
                        list = new List<BlueprintFeatureBase>();
                        byLevel[lvl] = list;
                    }
                    if (!list.Contains(bp))
                        list.Add(bp);
                }

                foreach (var le in feat.LevelEntries)
                {
                    foreach (var x in le.Features)
                    {
                        if (x == null) continue;
                        if (x is BlueprintFeatureSelection sel
                            && sel.name != null
                            && sel.name.StartsWith("BloodlinePowerChoice", StringComparison.Ordinal)
                            && sel.name.EndsWith("01446", StringComparison.Ordinal))
                        {
                            var original = sel.AllFeatures.FirstOrDefault();
                            if (original is BlueprintProgression branch
                                && branch.name != null
                                && branch.name.StartsWith("BloodlineOriginalGrowth", StringComparison.Ordinal))
                            {
                                foreach (var ble in branch.LevelEntries)
                                    foreach (var bf in ble.Features)
                                        if (bf != null && !bf.GetComponents<AddKnownSpell>().Any() && !(bf is BlueprintFeatureSelection) && !(bf.name ?? "").Contains("Arcana"))
                                            AddAt(ble.Level, bf);
                            }
                            else if (original != null && !original.GetComponents<AddKnownSpell>().Any() && !(original is BlueprintFeatureSelection) && !(original.name ?? "").Contains("Arcana"))
                            {
                                AddAt(le.Level, original);
                            }
                            continue;
                        }

                        if (x.GetComponents<AddKnownSpell>().Any()) continue;
                        if (x is BlueprintFeatureSelection) continue;
                        if ((x.name ?? "").Contains("Arcana")) continue;
                        AddAt(le.Level, x);
                    }
                }

                cloned.LevelEntries = byLevel
                    .OrderBy(kv => kv.Key)
                    .Where(kv => kv.Value.Count > 0)
                    .Select(kv => Entry(kv.Key, kv.Value.ToArray()))
                    .ToArray();

                var keptSet = new HashSet<BlueprintFeatureBase>(cloned.LevelEntries.SelectMany(le => le.Features));
                IEnumerable<BlueprintFeatureBase> UnwrapForUI(BlueprintFeatureBase bp)
                {
                    if (bp is BlueprintFeatureSelection sel
                        && sel.name != null
                        && sel.name.StartsWith("BloodlinePowerChoice", StringComparison.Ordinal)
                        && sel.name.EndsWith("01446", StringComparison.Ordinal))
                    {
                        var original = sel.AllFeatures.FirstOrDefault();
                        if (original is BlueprintProgression branch
                            && branch.name != null
                            && branch.name.StartsWith("BloodlineOriginalGrowth", StringComparison.Ordinal))
                            return branch.LevelEntries.SelectMany(ble => ble.Features).Where(keptSet.Contains);
                        return original != null && keptSet.Contains(original) ? new[] { original } : Array.Empty<BlueprintFeatureBase>();
                    }
                    return keptSet.Contains(bp) ? new[] { bp } : Array.Empty<BlueprintFeatureBase>();
                }

                cloned.UIGroups = (feat.UIGroups ?? Array.Empty<UIGroup>())
                    .Select(g =>
                    {
                        if (g == null) return null;
                        var feats = g.Features.SelectMany(UnwrapForUI).Distinct().ToList();
                        if (feats.Count == 0) return null;
                        var copy = new UIGroup();
                        Set(copy, "m_Features", feats.Select(Ref<BlueprintFeatureBaseReference>).ToList());
                        return copy;
                    })
                    .Where(g => g != null)
                    .ToArray();

                var oldDeterm = (BlueprintFeatureBaseReference[])Get(feat, "m_UIDeterminatorsGroup") ?? Array.Empty<BlueprintFeatureBaseReference>();
                var newDeterm = oldDeterm
                    .Select(r => r?.Get())
                    .Where(x => x != null)
                    .SelectMany(UnwrapForUI)
                    .Distinct()
                    .Select(Ref<BlueprintFeatureBaseReference>)
                    .ToArray();
                Set(cloned, "m_UIDeterminatorsGroup", newDeterm);

                Set(cloned, "m_Classes", new[]
                {
                    new BlueprintProgression.ClassWithLevel { m_Class = Ref<BlueprintCharacterClassReference>(Class) },
                    new BlueprintProgression.ClassWithLevel { m_Class = Ref<BlueprintCharacterClassReference>(sorcerer) }
                });
                Set(cloned, "m_Archetypes", Array.Empty<BlueprintProgression.ArchetypeWithLevel>());
                adaptedBloodlines.Add(Ref<BlueprintFeatureReference>(cloned));
            }

            BloodlineSpecSelection = f.Clone(sourceSelection, T("SpecBloodlineSelection"), "咒术专精：选择术士血统", desc);
            BloodlineSpecSelection.Ranks = 1;
            BloodlineSpecSelection.Obligatory = true;
            BloodlineSpecSelection.IsClassFeature = true;
            BloodlineSpecSelection.Group = FeatureGroup.None;
            BloodlineSpecSelection.Groups = Array.Empty<FeatureGroup>();
            BloodlineSpecSelection.ComponentsArray = Array.Empty<BlueprintComponent>();
            Set(BloodlineSpecSelection, "m_AllFeatures", adaptedBloodlines.ToArray());
            Set(BloodlineSpecSelection, "m_Features", adaptedBloodlines.ToArray());

            var prog = f.Add(new BlueprintProgression
            {
                Ranks = 1,
                IsClassFeature = true,
                LevelEntries = new[] { Entry(1, BloodlineSpecSelection) }
            }, T("SpecBloodlineProg"), "咒术专精：术士血统（2 点）", desc);
            Set(prog, "m_Classes", new[] { new BlueprintProgression.ClassWithLevel { m_Class = Ref<BlueprintCharacterClassReference>(Class) } });
            if (sourceSelection.Icon != null) Set(prog, "m_Icon", sourceSelection.Icon);
            return prog;
        }

        private static BlueprintFeature BuildChannelEnergySpec(PsychicAssets f, BlueprintsCache cache)
        {
            const string desc =
                "消耗专精点：2\n" +
                "咒术使可以如同牧师般引导能量，每日总次数等于 3 + 施法主属性调整值，并以施法主属性代替魅力决定豁免 DC。\n" +
                "获得此专精时必须选择引导正能量或负能量，选定后不可更改。";

            var posNative = f.Native<BlueprintFeature>(ChannelPositiveFeatureId);
            var negNative = f.Native<BlueprintFeature>(ChannelNegativeFeatureId);

            // Private resource: 3 + INT (or CAM)
            var res = f.Add(new BlueprintAbilityResource(), T("ChannelResource"), "引导能量（咒术使）", desc);
            var maxAmt = Get(res, "m_MaxAmount");
            Set(maxAmt, "BaseValue", 3);
            Set(maxAmt, "IncreasedByStat", true);
            Set(maxAmt, "ResourceBonusStat", StatType.Intelligence);
            Set(maxAmt, "m_Class", Array.Empty<BlueprintCharacterClassReference>());
            Set(maxAmt, "m_ClassDiv", Array.Empty<BlueprintCharacterClassReference>());
            Set(maxAmt, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());
            Set(maxAmt, "m_ArchetypesDiv", Array.Empty<BlueprintArchetypeReference>());
            Set(res, "m_MaxAmount", maxAmt);
            Set(res, "m_Min", 1);
            if (posNative.Icon != null) Set(res, "m_Icon", posNative.Icon);

            BlueprintFeature MakeChannelOption(BlueprintFeature src, string suffix, string title)
            {
                var abilities = new List<BlueprintUnitFact>();
                var addFacts = src.GetComponent<AddFacts>();
                if (addFacts != null)
                {
                    int idx = 0;
                    foreach (var fact in addFacts.Facts.OfType<BlueprintAbility>())
                    {
                        var ab = f.Clone(fact, T("ChannelAb_" + suffix + "_" + idx++), fact.Name ?? title, desc);
                        ab.ComponentsArray = (ab.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                            .Where(c => !(c is AbilityResourceLogic) && !(c is ContextCalculateAbilityParamsBasedOnClass) && !(c is ContextRankConfig))
                            .Concat(new BlueprintComponent[]
                            {
                                new AbilityResourceLogic
                                {
                                    name = "IncanterChannelCost",
                                    Amount = 1
                                },
                                BuildClassRank(Class, AbilityRankType.Default, "OnePlusDiv2"),
                                BuildClassParams(Class, StatType.Intelligence)
                            }).ToArray();
                        var cost = ab.GetComponent<AbilityResourceLogic>();
                        Set(cost, "m_IsSpendResource", true);
                        Set(cost, "m_RequiredResource", Ref<BlueprintAbilityResourceReference>(res));
                        abilities.Add(ab);
                    }
                }

                var grantRes = new AddAbilityResources { name = "IncanterChannelGrantRes_" + suffix, RestoreAmount = true, RestoreOnLevelUp = false };
                Set(grantRes, "m_Resource", Ref<BlueprintAbilityResourceReference>(res));

                var opt = f.Feature(T("SpecChannel_" + suffix), title, desc,
                    grantRes,
                    Facts(abilities.ToArray()));
                opt.IsClassFeature = true;
                if (src.Icon != null) Set(opt, "m_Icon", src.Icon);
                return opt;
            }

            var posOpt = MakeChannelOption(posNative, "Pos", "引导正能量（咒术使）");
            var negOpt = MakeChannelOption(negNative, "Neg", "引导负能量（咒术使）");

            var sel = f.Add(new BlueprintFeatureSelection
            {
                Ranks = 1,
                Obligatory = true,
                IsClassFeature = true
            }, T("SpecChannelSelection"), "咒术专精：选择引导能量类型", desc);
            var refs = new[] { Ref<BlueprintFeatureReference>(posOpt), Ref<BlueprintFeatureReference>(negOpt) };
            Set(sel, "m_AllFeatures", refs);
            Set(sel, "m_Features", refs);
            if (posNative.Icon != null) Set(sel, "m_Icon", posNative.Icon);

            var prog = f.Add(new BlueprintProgression
            {
                Ranks = 1,
                IsClassFeature = true,
                LevelEntries = new[] { Entry(1, sel) }
            }, T("SpecChannelProg"), "咒术专精：引导能量（2 点）", desc);
            Set(prog, "m_Classes", new[] { new BlueprintProgression.ClassWithLevel { m_Class = Ref<BlueprintCharacterClassReference>(Class) } });
            if (posNative.Icon != null) Set(prog, "m_Icon", posNative.Icon);
            return prog;
        }

        private static BlueprintFeature BuildOracularVocationSpec(
            PsychicAssets f, BlueprintsCache cache, BlueprintCharacterClass oracle)
        {
            const string desc =
                "消耗专精点：3\n" +
                "咒术使获得其选择的一个先知秘示域的启示（不获得秘示域法术），以自身咒术使等级作为先知等级（若同时拥有先知秘示域则叠加）。\n" +
                "在 1、3、7、11、15、19 级各获得一项启示；若施法主属性调整值高于魅力，则以施法主属性代替魅力决定启示力量。";

            var mysterySource = f.Native<BlueprintFeatureSelection>(OracleMysterySelectionId);
            var revelationSource = f.Native<BlueprintFeatureSelection>(OracleRevelationSelectionId);

            // Clone mysteries without spell grants
            var mysteryRefs = new List<BlueprintFeatureReference>();
            var mysteryMap = new Dictionary<BlueprintGuid, BlueprintFeature>();
            foreach (var m in mysterySource.AllFeatures.OfType<BlueprintFeature>())
            {
                var token = T("Mystery_" + m.AssetGuid.ToString());
                var cloned = f.Clone(m, token, m.Name ?? "先知秘示域", desc);
                cloned.ComponentsArray = (cloned.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                    .Where(c => !(c is AddKnownSpell) && !(c is AddFeatureOnClassLevel))
                    .ToArray();
                mysteryRefs.Add(Ref<BlueprintFeatureReference>(cloned));
                mysteryMap[m.AssetGuid] = cloned;
            }

            MysterySpecSelection = f.Clone(mysterySource, T("SpecMysterySelection"), "咒术专精：选择先知秘示域", desc);
            MysterySpecSelection.Ranks = 1;
            MysterySpecSelection.Obligatory = true;
            MysterySpecSelection.IsClassFeature = true;
            MysterySpecSelection.Group = FeatureGroup.None;
            MysterySpecSelection.Groups = Array.Empty<FeatureGroup>();
            MysterySpecSelection.ComponentsArray = Array.Empty<BlueprintComponent>();
            Set(MysterySpecSelection, "m_AllFeatures", mysteryRefs.ToArray());
            Set(MysterySpecSelection, "m_Features", mysteryRefs.ToArray());

            // Clone revelation selection and allow Incanter class on revelations
            RevelationSpecSelection = f.Clone(revelationSource, T("SpecRevelationSelection"), "咒术专精：先知启示", desc);
            RevelationSpecSelection.Ranks = 6;
            RevelationSpecSelection.Obligatory = false;
            RevelationSpecSelection.IsClassFeature = true;
            RevelationSpecSelection.Group = FeatureGroup.None;
            RevelationSpecSelection.Groups = Array.Empty<FeatureGroup>();
            RevelationSpecSelection.ComponentsArray = Array.Empty<BlueprintComponent>();

            var revRefs = new List<BlueprintFeatureReference>();
            foreach (var rev in revelationSource.AllFeatures.OfType<BlueprintFeature>())
            {
                // Allow Incanter levels & cloned mysteries in ContextRankConfig / PrerequisiteClassLevel / PrerequisiteFeaturesFromList
                var token = T("Rev_" + rev.AssetGuid.ToString());
                var cloned = f.Clone(rev, token, rev.Name ?? "先知启示", rev.Description ?? desc);
                var updatedComps = new List<BlueprintComponent>();
                foreach (var c in cloned.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                {
                    if (c is PrerequisiteClassLevel pcl)
                    {
                        var copy = (PrerequisiteClassLevel)CopyData(pcl);
                        if (pcl.CharacterClass == oracle)
                        {
                            copy.Group = Prerequisite.GroupType.Any;
                            updatedComps.Add(copy);
                            var incPcl = new PrerequisiteClassLevel
                            {
                                name = "IncanterRevLevel_" + pcl.Level,
                                Level = pcl.Level,
                                Group = Prerequisite.GroupType.Any
                            };
                            Set(incPcl, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(Class));
                            updatedComps.Add(incPcl);
                        }
                        else
                        {
                            updatedComps.Add(copy);
                        }
                        continue;
                    }
                    if (c is PrerequisiteFeature pf)
                    {
                        var copy = (PrerequisiteFeature)CopyData(pf);
                        if (pf.Feature != null && mysteryMap.TryGetValue(pf.Feature.AssetGuid, out var mappedMystery))
                        {
                            Set(copy, "m_Feature", Ref<BlueprintFeatureReference>(mappedMystery));
                        }
                        updatedComps.Add(copy);
                        continue;
                    }
                    if (c is PrerequisiteFeaturesFromList pfl)
                    {
                        var copy = (PrerequisiteFeaturesFromList)CopyData(pfl);
                        var featRefs = (BlueprintFeatureReference[])Get(copy, "m_Features") ?? Array.Empty<BlueprintFeatureReference>();
                        var expanded = new List<BlueprintFeatureReference>(featRefs);
                        foreach (var r in featRefs)
                        {
                            if (r != null && mysteryMap.TryGetValue(r.Guid, out var mappedMystery))
                                expanded.Add(Ref<BlueprintFeatureReference>(mappedMystery));
                        }
                        Set(copy, "m_Features", expanded.GroupBy(x => x.Guid).Select(g => g.First()).ToArray());
                        updatedComps.Add(copy);
                        continue;
                    }
                    if (c is ContextRankConfig crc)
                    {
                        var copy = (ContextRankConfig)CopyData(crc);
                        var classes = (BlueprintCharacterClassReference[])Get(copy, "m_Class") ?? Array.Empty<BlueprintCharacterClassReference>();
                        if (!classes.Any(r => r?.Guid == Class.AssetGuid))
                            Set(copy, "m_Class", classes.Concat(new[] { Ref<BlueprintCharacterClassReference>(Class) }).ToArray());
                        updatedComps.Add(copy);
                        continue;
                    }
                    updatedComps.Add(c);
                }
                cloned.ComponentsArray = updatedComps.ToArray();
                revRefs.Add(Ref<BlueprintFeatureReference>(cloned));
            }
            Set(RevelationSpecSelection, "m_AllFeatures", revRefs.ToArray());
            Set(RevelationSpecSelection, "m_Features", revRefs.ToArray());

            var entries = new[] { 1, 3, 7, 11, 15, 19 }.Select(lvl =>
                lvl == 1
                    ? Entry(1, MysterySpecSelection, RevelationSpecSelection)
                    : Entry(lvl, RevelationSpecSelection)
            ).ToArray();

            var prog = f.Add(new BlueprintProgression
            {
                Ranks = 1,
                IsClassFeature = true,
                LevelEntries = entries
            }, T("SpecOracularProg"), "咒术专精：先知天职（3 点）", desc);
            Set(prog, "m_Classes", new[] { new BlueprintProgression.ClassWithLevel { m_Class = Ref<BlueprintCharacterClassReference>(Class) } });
            if (mysterySource.Icon != null) Set(prog, "m_Icon", mysterySource.Icon);
            return prog;
        }

        private static BlueprintFeature BuildDestructionSpec(PsychicAssets f, UnityEngine.Sprite icon)
        {
            const string desc =
                "消耗专精点：3\n" +
                "咒术使专攻破坏魔域，破坏魔域{g|Encyclopedia:Caster_Level}施法者等级{/g} +1，并在 1 级获得「破坏魔域」作为奖励魔域；若你已拥有破坏魔域，则改为获得 1 个额外魔域天赋。\n" +
                "并随咒术使等级获得以下能力：\n" +
                "• 3 级 — 强烈魔法（Intense Magic）：破坏轰击造成{g|Encyclopedia:HP}生命值{/g}伤害时，每颗伤害骰额外 +1 点伤害；11 级时提升为每颗伤害骰 +2 点伤害。\n" +
                "• 8 级 — 穿透轰击（Penetrating Blast）：每日 1 次（14、20 级各再 +1 次），以{g|Encyclopedia:Free_Action}自由动作{/g}开启后，你的下一次破坏轰击在进行{g|Encyclopedia:Caster_Level}施法者等级{/g}{g|Encyclopedia:Check}检定{/g}（{g|Encyclopedia:Spell_Resistance}法术抗力{/g}穿透）与{g|Encyclopedia:Attack}攻击检定{/g}时双骰取高，敌人对该破坏轰击 DC 进行的{g|Encyclopedia:Saving_Throw}豁免检定{/g}双骰取低。\n" +
                "• 20 级 — 不灭（Indestructible）：免疫{g|Encyclopedia:Critical}重击{/g}与精准伤害。";

            var reqBaseForBonus = new PrerequisiteFeature { name = "IncanterDestructionSpecHasBase", Group = Prerequisite.GroupType.All };
            Set(reqBaseForBonus, "m_Feature", Ref<BlueprintFeatureReference>(SphereDestruction.BaseFeature));

            DestructionSpecBonusTalentSelection = f.Add(new BlueprintFeatureSelection
            {
                Ranks = 1,
                Obligatory = false,
                IsClassFeature = true,
                IgnorePrerequisites = false,
                Group = FeatureGroup.None,
                Groups = Array.Empty<FeatureGroup>(),
                ComponentsArray = new BlueprintComponent[] { reqBaseForBonus }
            }, T("SpecDestructionBonusTalentSelection"), "咒术专精：额外魔域天赋",
                "你已拥有破坏魔域，改为选择 1 个满足先决条件的额外魔域天赋。");
            if (icon != null) Set(DestructionSpecBonusTalentSelection, "m_Icon", icon);

            var reqNoBaseForGrant = new PrerequisiteNoFeature { name = "IncanterDestructionSpecNoBase", Group = Prerequisite.GroupType.All };
            Set(reqNoBaseForGrant, "m_Feature", Ref<BlueprintFeatureReference>(SphereDestruction.BaseFeature));

            var grantDestructionFeature = f.Feature(T("SpecDestructionGrantBase"), "破坏魔域（专精授予）",
                "尚未拥有破坏魔域时，由咒术专精：破坏魔域授予基础破坏魔域能力。",
                reqNoBaseForGrant,
                Facts(SphereDestruction.BaseFeature));
            grantDestructionFeature.IsClassFeature = true;
            grantDestructionFeature.HideInUI = true;
            grantDestructionFeature.HideInCharacterSheetAndLevelUp = true;

            var intenseFeature = f.Feature(T("SpecDestructionIntense"), "强烈魔法",
                "3 级起，每当你的破坏轰击造成{g|Encyclopedia:HP}生命值{/g}伤害时，每颗伤害骰额外 +1 点伤害；11 级时提升为每颗伤害骰 +2 点伤害。");
            intenseFeature.IsClassFeature = true;

            PenetratingBlastResource = f.Add(new BlueprintAbilityResource(), T("PenetratingBlastRes"), "穿透轰击次数",
                "8 级起每日 1 次，14 级每日 2 次，20 级每日 3 次。");
            var resAmt = Get(PenetratingBlastResource, "m_MaxAmount");
            Set(resAmt, "BaseValue", 1);
            Set(resAmt, "IncreasedByLevelStartPlusDivStep", true);
            Set(resAmt, "StartingLevel", 8);
            Set(resAmt, "LevelStep", 6);
            Set(resAmt, "PerStepIncrease", 1);
            Set(resAmt, "m_Class", Array.Empty<BlueprintCharacterClassReference>());
            Set(resAmt, "m_ClassDiv", new[] { Ref<BlueprintCharacterClassReference>(Class) });
            Set(resAmt, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());
            Set(resAmt, "m_ArchetypesDiv", Array.Empty<BlueprintArchetypeReference>());
            Set(PenetratingBlastResource, "m_MaxAmount", resAmt);
            Set(PenetratingBlastResource, "m_Min", 0);
            if (icon != null) Set(PenetratingBlastResource, "m_Icon", icon);

            PenetratingBlastBuff = f.Buff(T("PenetratingBlastBuff"), "穿透轰击",
                "下一次破坏轰击的{g|Encyclopedia:Caster_Level}施法者等级{/g}{g|Encyclopedia:Check}检定{/g}与{g|Encyclopedia:Attack}攻击检定{/g}双骰取高，敌人对其 DC 进行的{g|Encyclopedia:Saving_Throw}豁免检定{/g}双骰取低。",
                new IncanterPenetratingBlastComponent { name = "IncanterPenetratingBlastComp" });
            PenetratingBlastBuff.Stacking = StackingType.Replace;
            SetEnum(PenetratingBlastBuff, "m_Flags", "RemoveOnRest");
            if (icon != null) Set(PenetratingBlastBuff, "m_Icon", icon);

            var penCost = new AbilityResourceLogic { name = "IncanterPenBlastCost", Amount = 1 };
            Set(penCost, "m_IsSpendResource", true);
            Set(penCost, "m_RequiredResource", Ref<BlueprintAbilityResourceReference>(PenetratingBlastResource));

            var penAbility = f.Ability(T("PenetratingBlastAbility"), "穿透轰击",
                "以一个{g|Encyclopedia:Free_Action}自由动作{/g}消耗 1 次次数，使你下一次破坏轰击的{g|Encyclopedia:Caster_Level}施法者等级{/g}{g|Encyclopedia:Check}检定{/g}（{g|Encyclopedia:Spell_Resistance}法术抗力{/g}穿透）与{g|Encyclopedia:Attack}攻击检定{/g}双骰取高，并使敌人对该轰击 DC 进行的{g|Encyclopedia:Saving_Throw}豁免检定{/g}双骰取低。",
                AbilityType.SpellLike, UnitCommand.CommandType.Free, AbilityRange.Personal,
                penCost, Run(Apply(PenetratingBlastBuff, 10, DurationRate.Rounds, toCaster: true, fromSpell: false)));
            penAbility.NotOffensive = true;
            penAbility.SpellResistance = false;
            if (icon != null) Set(penAbility, "m_Icon", icon);

            var grantPenRes = new AddAbilityResources { name = "IncanterGrantPenRes", RestoreAmount = true, RestoreOnLevelUp = false };
            Set(grantPenRes, "m_Resource", Ref<BlueprintAbilityResourceReference>(PenetratingBlastResource));

            var penFeature = f.Feature(T("SpecDestructionPenetrating"), "穿透轰击",
                "8 级起，每日 1 次（14、20 级各再 +1 次），开启后下一次破坏轰击的{g|Encyclopedia:Caster_Level}施法者等级{/g}{g|Encyclopedia:Check}检定{/g}与{g|Encyclopedia:Attack}攻击检定{/g}双骰取高，敌人对其 DC 的{g|Encyclopedia:Saving_Throw}豁免检定{/g}双骰取低。",
                grantPenRes, Facts(penAbility));
            penFeature.IsClassFeature = true;

            var indestructFeature = f.Feature(T("SpecDestructionIndestructible"), "不灭",
                "20 级起，咒术使免疫{g|Encyclopedia:Critical}重击{/g}与精准伤害。",
                new AddFortification { name = "IncanterIndestructibleFortification", Bonus = 100 });
            indestructFeature.IsClassFeature = true;

            var prog = f.Add(new BlueprintProgression
            {
                Ranks = 1,
                IsClassFeature = true,
                LevelEntries = new[]
                {
                    Entry(1, DestructionSpecBonusTalentSelection, grantDestructionFeature),
                    Entry(3, intenseFeature),
                    Entry(8, penFeature),
                    Entry(20, indestructFeature)
                }
            }, T("SpecDestruction"), "咒术专精：破坏魔域（3 点）", desc);
            Set(prog, "m_Classes", new[] { new BlueprintProgression.ClassWithLevel { m_Class = Ref<BlueprintCharacterClassReference>(Class) } });
            DestructionSpecFeature = prog;
            return prog;
        }

        private static BlueprintFeatureSelection BuildBonusFeatSelection(
            PsychicAssets f, BlueprintsCache cache, BlueprintFeature skippedMarker)
        {
            var basicFeats = cache.Load(BlueprintGuid.Parse(BlueprintRegistration.BasicFeatsId)) as BlueprintFeatureSelection;
            var sel = f.Add(new BlueprintFeatureSelection
            {
                Ranks = 11,
                Obligatory = false,
                IsClassFeature = true,
                Group = FeatureGroup.Feat
            }, T("BonusFeatSelection"), "咒术使奖励专长",
                "1 级、2 级及之后每 2 级获得 1 项奖励专长，可选取额外魔域天赋或超魔专长（若已选择咒术专精，则对应等级的奖励专长将被专精点数抵扣）。");

            var list = new List<BlueprintFeatureReference> { Ref<BlueprintFeatureReference>(skippedMarker) };
            if (SpheresCore.ExtraMagicTalentSelection != null)
                list.Add(Ref<BlueprintFeatureReference>(SpheresCore.ExtraMagicTalentSelection));
            else if (SpheresCore.ExtraMagicTalentFeat != null)
                list.Add(Ref<BlueprintFeatureReference>(SpheresCore.ExtraMagicTalentFeat));
            if (basicFeats != null)
            {
                foreach (var feat in basicFeats.AllFeatures.OfType<BlueprintFeature>())
                {
                    if (feat.GetComponents<AddMetamagicFeat>().Any())
                        list.Add(Ref<BlueprintFeatureReference>(feat));
                }
            }
            var distinct = list.GroupBy(r => r.Guid).Select(g => g.First()).ToArray();
            Set(sel, "m_AllFeatures", distinct);
            Set(sel, "m_Features", distinct);
            return sel;
        }

        private static ContextRankConfig BuildClassRank(BlueprintCharacterClass cls, AbilityRankType rankType, string progression)
        {
            var r = new ContextRankConfig { name = "IncanterRank_" + rankType };
            SetEnum(r, "m_Type", rankType.ToString());
            SetEnum(r, "m_BaseValueType", "ClassLevel");
            SetEnum(r, "m_Progression", progression);
            Set(r, "m_Class", new[] { Ref<BlueprintCharacterClassReference>(cls) });
            return r;
        }

        private static ContextCalculateAbilityParamsBasedOnClass BuildClassParams(BlueprintCharacterClass cls, StatType stat)
        {
            var p = new ContextCalculateAbilityParamsBasedOnClass { name = "IncanterParams_" + stat, StatType = stat };
            Set(p, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(cls));
            return p;
        }
    }

    [TypeId("b7a1c0034d9a4c1b8e21a00100000001")]
    public sealed class PrerequisiteIncanterSpecBudget : Prerequisite
    {
        public int Cost = 1;

        protected override bool CheckInternal(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            if (unit == null) return true;
            return Incanter.GetSpentSpecPoints(unit) + Cost <= 5;
        }

        protected override string GetUITextInternal(UnitDescriptor unit)
            => $"剩余咒术专精点数需不少于 {Cost} 点（上限 5 点）";
    }

    [TypeId("b7a1c0034d9a4c1b8e21a00100000002")]
    public sealed class PrerequisiteIncanterBonusFeatLost : Prerequisite
    {
        protected override bool CheckInternal(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            if (unit == null || Incanter.Class == null) return false;
            int spent = Incanter.GetSpentSpecPoints(unit);
            int nextLevel = state?.NextClassLevel ?? unit.Progression.GetClassLevel(Incanter.Class);
            return Incanter.IsBonusFeatLostAtLevel(spent, nextLevel);
        }

        protected override string GetUITextInternal(UnitDescriptor unit)
            => "当前等级的奖励专长已被咒术专精抵扣";
    }

    [TypeId("b7a1c0034d9a4c1b8e21a00100000003")]
    public sealed class IncanterPenetratingBlastComponent : UnitBuffComponentDelegate,
        IAbilityExecutionProcessHandler, IGlobalSubscriber, ISubscriber
    {
        public void HandleExecutionProcessStart(AbilityExecutionContext context) { }

        public void HandleExecutionProcessEnd(AbilityExecutionContext context)
        {
            if (context?.Caster != Owner) return;
            if (context.AbilityBlueprint?.GetComponent<SphereAbilityComponent>()?.IsDestructiveBlast != true) return;
            Buff?.Remove();
        }
    }

    [HarmonyPatch(typeof(RuleRollDice), nameof(RuleRollDice.OnTrigger))]
    internal static class IncanterPenetratingBlastRollPatch
    {
        private static void Prefix(RuleRollDice __instance, RulebookEventContext context)
        {
            if (!(__instance is RuleRollD20) || Incanter.PenetratingBlastBuff == null) return;
            var prev = context?.PreviousEvent;
            if (prev is RuleSpellResistanceCheck sr)
            {
                if (sr.Context?.SourceAbility?.GetComponent<SphereAbilityComponent>()?.IsDestructiveBlast != true) return;
                var caster = sr.Initiator;
                var buff = caster?.Buffs.Enumerable.FirstOrDefault(b => b.Blueprint == Incanter.PenetratingBlastBuff && b.IsActive);
                if (buff != null)
                    __instance.AddReroll(1, true, buff);
            }
            else if (prev is RuleAttackRoll atk)
            {
                if (atk.Reason?.Context?.SourceAbility?.GetComponent<SphereAbilityComponent>()?.IsDestructiveBlast != true) return;
                var caster = atk.Initiator;
                var buff = caster?.Buffs.Enumerable.FirstOrDefault(b => b.Blueprint == Incanter.PenetratingBlastBuff && b.IsActive);
                if (buff != null)
                    __instance.AddReroll(1, true, buff);
            }
            else if (prev is RuleSavingThrow save)
            {
                var abilityCtx = save.Reason?.Context;
                if (abilityCtx?.SourceAbility?.GetComponent<SphereAbilityComponent>()?.IsDestructiveBlast != true) return;
                var caster = abilityCtx.MaybeCaster;
                if (caster == null || save.Initiator == caster) return;
                var buff = caster.Buffs.Enumerable.FirstOrDefault(b => b.Blueprint == Incanter.PenetratingBlastBuff && b.IsActive);
                if (buff != null)
                    __instance.AddReroll(1, false, buff);
            }
        }
    }

    [HarmonyPatch(typeof(BlueprintFeatureSelection), nameof(BlueprintFeatureSelection.CanSelect))]
    internal static class IncanterBonusFeatCanSelectPatch
    {
        [HarmonyPrefix, HarmonyPriority(Priority.First)]
        private static bool Prefix(
            BlueprintFeatureSelection __instance,
            UnitDescriptor __0,
            LevelUpState __1,
            FeatureSelectionState __2,
            IFeatureSelectionItem __3,
            ref bool __result)
        {
            if (Incanter.BonusFeatSelection == null || __instance != Incanter.BonusFeatSelection) return true;
            if (__0 == null || Incanter.Class == null || Incanter.SkippedBonusFeatMarker == null) return true;

            int spent = Incanter.GetSpentSpecPoints(__0);
            int nextLevel = __1?.NextClassLevel ?? __0.Progression.GetClassLevel(Incanter.Class);
            bool lost = Incanter.IsBonusFeatLostAtLevel(spent, nextLevel);
            bool isSkipped = __3?.Feature == Incanter.SkippedBonusFeatMarker;

            if (lost)
            {
                __result = isSkipped;
                return false;
            }

            if (isSkipped)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }
}
