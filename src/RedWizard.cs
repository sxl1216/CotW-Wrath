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
using Kingmaker.Blueprints.Items.Components;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UI.MVVM._VM.CharGen.Phases.Spells;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Alignments;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Class.LevelUp.Actions;
using Kingmaker.UnitLogic.FactLogic;
using Newtonsoft.Json;
using static CallOfTheWild.Wrath.Prototype.PsychicAssets;

namespace CallOfTheWild.Wrath.Prototype
{
    internal static class RedWizard
    {
        internal const string ModuleName = "Red Wizard";

        internal const string RootId = "2d77316c72b9ed44f888ceefc2a131f6";
        internal const string WizardClassId = "ba34257984f4c41408ce1dc2004e342e";
        internal const string WizardSpellbookId = "5a38c9ac8607890409fcb8f6342da6f4";
        internal const string HumanRaceId = "0a5d473ead98b0646b94495af250fdc4";
        internal const string SpecialistSchoolSelectionId = "5f838049069f1ac4d804ce0862ab5110";
        internal const string OppositionSchoolSelectionId = "6c29030e9fea36949877c43a6f94ff31";
        internal const string UniversalistSchoolId = "0933849149cfc9244ac05d6a5b57fd80";
        internal const string SpellFocusId = "16fa59cc9a72a6043b566b49184f53fe";
        internal const string GreaterSpellFocusId = "5b04b45b228461c43bad768eb0f7c7bf";
        internal const string SpellSpecializationSelectionId = "fe67bc3b04f1cd542b4df6e28b6e0ff5";
        internal const string SpellSpecializationFirstId = "f327a765a4353d04f872482ef3e48c35";
        internal const string SpellPenetrationId = "ee7dc126939e4d9438357fbd5980d459";
        internal const string WizardFeatSelectionId = "8c3102c2ff3b69444b139a98521a4899";

        private static readonly string[] KnownNativeMetamagicFeatIds =
        {
            "f180e72e4a9cbaa4da8be9bc958132ef", // Extend
            "46fad72f54a33dc4692d3b62eca7bb78", // Reach
            "85f3340093d144dd944fff9a9adfd2f2", // Selective
            "fbf5d9ce931f47f3a0c818b3f8ef8414", // Bolstered
            "c101ad6879a94204a780506f7a554865", // Piercing
            "8ad7fd39abea4722b39eb5a67d606a41", // Intensified
            "a1de1e4f92195b442adb946f0e2b9d4e", // Empower
            "cd26b9fa3f734461a0fcedc81cafaaac", // Persistent
            "7f2b282626862e345935bbea5e66424b", // Maximize
            "ef7ece7bb5bb66a41b256976b27f424e", // Quicken
        };

        private const string TattooFocusDescription =
            "你在身上刺绘了代表特定魔法学派的奥术纹身。需要专精一门非共通学派的魔法学派。\n" +
            "当你施展所专精学派的法术时，该法术的豁免难度等级（DC）+1，且在对抗{g|Encyclopedia:Spell_Resistance}法术抗力{/g}的{g|Encyclopedia:Caster_Level}施法者等级{/g}{g|Encyclopedia:Check}检定{/g}上获得 +1 加值。此外，拥有此专长才能参与红袍法师的环法仪式。";

        private const string ClassDescription =
            "红袍法师是塞尔魔法帝国的奥术统治者。他们为了将某门专精学派的威力推向极致，不惜彻底放弃另一门魔法学派的研究，并通过魔法纹身与环法仪式凝聚多位法师的魔力。";

        private const string ClassShortDescription =
            "以额外对立学派为代价强化专精学派并主持大型环法仪式的十级奥术进阶职业。";

        private const string EnhancedSpecDescription =
            "在 1 级时，红袍法师必须额外选择一门此前尚未作为对立学派的魔法学派作为新的对立学派。选择后，你不能再学习该对立学派的新法术；已学会的该学派法术仍可施展，但准备时按对立学派规则消耗 2 个法术位。";

        private const string SpecialistDefenseDescription =
            "红袍法师在对抗自身专精学派法术的{g|Encyclopedia:Saving_Throw}豁免检定{/g}上获得加值：1 级 +1，3 级 +2，7 级 +3，9 级 +4。";

        private const string SpellPowerDescription =
            "在 2、4、6、8、10 级时，红袍法师施展自身专精学派的法术时，{g|Encyclopedia:Caster_Level}施法者等级{/g}额外提升 +1（最高共 +5）。";

        private const string BonusFeatDescription =
            "在 5 级时，红袍法师获得一项额外专长，可从超魔专长、法术专攻、高等法术专攻或法术专精中选择（须满足该专长的先决条件）。";

        internal static string T(string token) => "RedWizard" + token;

        internal static BlueprintFeature TattooFocusFeat { get; private set; }
        internal static BlueprintCharacterClass Class { get; private set; }
        internal static BlueprintFeatureSelection SpellbookSelection { get; private set; }
        internal static BlueprintFeatureSelection EnhancedSpecializationSelection { get; private set; }
        internal static BlueprintFeature SpecialistDefenseFeature { get; private set; }
        internal static BlueprintFeature SpellPowerFeature { get; private set; }
        internal static BlueprintFeatureSelection BonusFeatSelection { get; private set; }

        private static BlueprintsCache Cache;
        private static bool Reconciling;
        private static bool BonusFeatPoolDirty = true;
        private static int LastSnapshotCount = -1;

        private static TN Native<TN>(BlueprintsCache cache, string id) where TN : SimpleBlueprint
            => cache.Load(BlueprintGuid.Parse(id)) as TN
               ?? throw new InvalidOperationException("Red Wizard native dependency missing: " + id);

        private static LevelEntry Entry(int level, params BlueprintFeatureBase[] features)
        {
            var e = new LevelEntry { Level = level };
            e.SetFeatures(features);
            return e;
        }

        internal static HashSet<SpellSchool> GetSpecialistSchools(UnitDescriptor unit)
        {
            var schools = new HashSet<SpellSchool>();
            if (unit == null) return schools;

            foreach (var sb in unit.Spellbooks)
            {
                if (sb == null || !sb.Blueprint.IsArcane) continue;
                foreach (var list in sb.SpecialLists)
                {
                    if (list == null) continue;
                    var s = list.FilterSchool;
                    if (s != SpellSchool.None && s != SpellSchool.Universalist)
                        schools.Add(s);
                }
            }

            if (schools.Count == 0 && Cache != null)
            {
                var schoolSel = Cache.Load(BlueprintGuid.Parse(SpecialistSchoolSelectionId)) as BlueprintFeatureSelection;
                var univGuid = BlueprintGuid.Parse(UniversalistSchoolId);
                if (schoolSel?.AllFeatures != null)
                {
                    var knownSchoolFacts = new HashSet<BlueprintGuid>();
                    foreach (var f in unit.Progression.Features.Enumerable)
                    {
                        if (f != null && !f.IsDisposed && f.Blueprint != null)
                            knownSchoolFacts.Add(f.Blueprint.AssetGuid);
                    }

                    foreach (var feat in schoolSel.AllFeatures)
                    {
                        if (feat == null || feat.AssetGuid == univGuid) continue;
                        if (!knownSchoolFacts.Contains(feat.AssetGuid)) continue;
                        var school = InferSchoolFromProgression(feat as BlueprintProgression);
                        if (school != SpellSchool.None && school != SpellSchool.Universalist)
                            schools.Add(school);
                    }
                }
            }

            return schools;
        }

        private static SpellSchool InferSchoolFromProgression(BlueprintProgression prog)
        {
            if (prog?.LevelEntries == null) return SpellSchool.None;
            foreach (var entry in prog.LevelEntries)
            {
                if (entry?.Features == null) continue;
                foreach (var feat in entry.Features)
                {
                    if (feat == null) continue;
                    foreach (var addList in feat.GetComponents<AddSpecialSpellList>())
                    {
                        var s = addList.SpellList?.FilterSchool ?? SpellSchool.None;
                        if (s != SpellSchool.None && s != SpellSchool.Universalist)
                            return s;
                    }
                }
            }
            return SpellSchool.None;
        }

        internal static bool IsSpecialistSpell(UnitDescriptor unit, AbilityData abilityData, BlueprintAbility blueprint)
        {
            if (unit == null) return false;
            var school = abilityData?.SpellSchool ?? blueprint?.School ?? SpellSchool.None;
            if (school == SpellSchool.None || school == SpellSchool.Universalist) return false;
            return GetSpecialistSchools(unit).Contains(school);
        }

        internal static void Register(BlueprintsCache cache)
        {
            Cache = cache;
            if (cache.Load(Id(T("ClassAsset"))) is BlueprintCharacterClass existingClass)
            {
                Class = existingClass;
                TattooFocusFeat = cache.Load(Id(T("TattooFocus"))) as BlueprintFeature;
                SpellbookSelection = cache.Load(Id(T("SpellbookSelection"))) as BlueprintFeatureSelection;
                EnhancedSpecializationSelection = cache.Load(Id(T("EnhancedSpecialization"))) as BlueprintFeatureSelection;
                SpecialistDefenseFeature = cache.Load(Id(T("SpecialistDefense"))) as BlueprintFeature;
                SpellPowerFeature = cache.Load(Id(T("SpellPower"))) as BlueprintFeature;
                BonusFeatSelection = cache.Load(Id(T("BonusFeatSelection"))) as BlueprintFeatureSelection;
                HalruaanCircleMagic.RestoreReferences(cache);
                Reconcile(cache);
                return;
            }

            var f = new PsychicAssets(cache);
            var root = Native<BlueprintRoot>(cache, RootId);
            var wizard = Native<BlueprintCharacterClass>(cache, WizardClassId);
            var wizardBook = Native<BlueprintSpellbook>(cache, WizardSpellbookId);
            var human = Native<BlueprintFeature>(cache, HumanRaceId);
            var oppSelection = Native<BlueprintFeatureSelection>(cache, OppositionSchoolSelectionId);
            var spellFocus = Native<BlueprintParametrizedFeature>(cache, SpellFocusId);
            var spellPenetration = cache.Load(BlueprintGuid.Parse(SpellPenetrationId)) as BlueprintUnitFact;
            var basicFeats = Native<BlueprintFeatureSelection>(cache, BlueprintRegistration.BasicFeatsId);

            if (root.Progression == null)
                throw new InvalidOperationException("Red Wizard native root progression missing.");

            // 1. Tattoo Focus feat
            TattooFocusFeat = f.Feature(T("TattooFocus"), "魔法纹身", TattooFocusDescription,
                new RedWizardSpecialistSchoolPrerequisite { name = "TattooFocusSpecialistSchool", Group = Prerequisite.GroupType.All },
                new RedWizardTattooFocusComponent { name = "TattooFocusBonus" });
            TattooFocusFeat.Groups = new[] { FeatureGroup.Feat };
            if (spellPenetration?.Icon != null) Set(TattooFocusFeat, "m_Icon", spellPenetration.Icon);
            else if (spellFocus.Icon != null) Set(TattooFocusFeat, "m_Icon", spellFocus.Icon);

            // 2. Class prerequisites
            var needHuman = new PrerequisiteFeature { name = "RedWizardRequiresHuman", Group = Prerequisite.GroupType.All };
            Set(needHuman, "m_Feature", Ref<BlueprintFeatureReference>(human));

            var needTattoo = new PrerequisiteFeature { name = "RedWizardRequiresTattooFocus", Group = Prerequisite.GroupType.All };
            Set(needTattoo, "m_Feature", Ref<BlueprintFeatureReference>(TattooFocusFeat));

            // 3. Prestige Class definition (10 levels, d4, low BAB, high Will, 2 + Int, non-Good)
            Class = f.Add(new BlueprintCharacterClass
            {
                LocalizedName = Text(T("Class"), "name", "红袍法师"),
                LocalizedDescription = Text(T("Class"), "description", ClassDescription),
                LocalizedDescriptionShort = Text(T("Class"), "short", ClassShortDescription),
                SkillPoints = 2,
                PrestigeClass = true,
                HideInUI = false,
                ClassSkills = new[]
                {
                    StatType.SkillPersuasion,
                    StatType.SkillKnowledgeWorld,
                    StatType.SkillKnowledgeArcana,
                    StatType.SkillLoreReligion,
                    StatType.SkillLoreNature,
                    StatType.SkillPerception
                },
                IsArcaneCaster = true,
                IsDivineCaster = false,
                RecommendedAttributes = new[] { StatType.Intelligence },
                NotRecommendedAttributes = Array.Empty<StatType>(),
                PrimaryColor = wizard.PrimaryColor,
                SecondaryColor = wizard.SecondaryColor,
                StartingGold = wizard.StartingGold,
                MaleEquipmentEntities = wizard.MaleEquipmentEntities,
                FemaleEquipmentEntities = wizard.FemaleEquipmentEntities,
                ComponentsArray = new BlueprintComponent[]
                {
                    needHuman,
                    new PrerequisiteAlignment
                    {
                        name = "RedWizardNonGood",
                        Alignment = AlignmentMaskType.Any & ~AlignmentMaskType.Good,
                        Group = Prerequisite.GroupType.All
                    },
                    new PrerequisiteStatValue
                    {
                        name = "RedWizardArcana5",
                        Stat = StatType.SkillKnowledgeArcana,
                        Value = 5,
                        Group = Prerequisite.GroupType.All
                    },
                    needTattoo,
                    new HalruaanMetamagicCountPrerequisite
                    {
                        name = "RedWizardThreeMetamagics",
                        RequiredCount = 3,
                        Group = Prerequisite.GroupType.All
                    },
                    new PrerequisiteCasterTypeSpellLevel
                    {
                        name = "RedWizardArcane3",
                        IsArcane = true,
                        RequiredSpellLevel = 3,
                        Group = Prerequisite.GroupType.All
                    }
                }
            }, T("ClassAsset"), "", "");

            Set(Class, "HitDie", DiceType.D4);
            Set(Class, "m_BaseAttackBonus", Get(wizard, "m_BaseAttackBonus"));
            Set(Class, "m_FortitudeSave", Get(wizard, "m_FortitudeSave"));
            Set(Class, "m_ReflexSave", Get(wizard, "m_ReflexSave"));
            Set(Class, "m_WillSave", Get(wizard, "m_WillSave"));
            foreach (var field in new[] { "m_StartingItems", "m_EquipmentEntities", "m_Difficulty" })
                Set(Class, field, Get(wizard, field));
            Set(Class, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());
            Set(Class, "m_Spellbook", new BlueprintSpellbookReference());

            // 4. Spellbook Selection (1..10 full arcane progression, expanded by SpellbookRecognition)
            SpellbookSelection = BuildSpellbookSelection(f, wizard, wizardBook);

            // 5. Enhanced Specialization (level 1: extra opposition school)
            EnhancedSpecializationSelection = BuildEnhancedSpecialization(f, oppSelection);

            // 6. Specialist Defense (levels 1, 3, 7, 9 -> Ranks 1..4)
            SpecialistDefenseFeature = f.Feature(T("SpecialistDefense"), "专精学派防御", SpecialistDefenseDescription,
                new RedWizardSpecialistDefenseComponent { name = "RedWizardSpecialistDefenseComp" });
            SpecialistDefenseFeature.Ranks = 4;
            SpecialistDefenseFeature.IsClassFeature = true;
            if (spellFocus.Icon != null) Set(SpecialistDefenseFeature, "m_Icon", spellFocus.Icon);

            // 7. Spell Power (levels 2, 4, 6, 8, 10 -> Ranks 1..5)
            SpellPowerFeature = f.Feature(T("SpellPower"), "法术威能（专精学派）", SpellPowerDescription,
                new RedWizardSpellPowerComponent { name = "RedWizardSpellPowerComp" });
            SpellPowerFeature.Ranks = 5;
            SpellPowerFeature.IsClassFeature = true;
            if (spellPenetration?.Icon != null) Set(SpellPowerFeature, "m_Icon", spellPenetration.Icon);

            // 8. Level 5 Bonus Feat (metamagic + spell focus / greater spell focus / spell specialization)
            BonusFeatSelection = f.Add(new BlueprintFeatureSelection
            {
                Ranks = 1,
                IsClassFeature = true,
                Obligatory = false
            }, T("BonusFeatSelection"), "红袍法师额外专长", BonusFeatDescription);
            Set(BonusFeatSelection, "m_AllFeatures", Array.Empty<BlueprintFeatureReference>());
            Set(BonusFeatSelection, "m_Features", Array.Empty<BlueprintFeatureReference>());
            if (spellFocus.Icon != null) Set(BonusFeatSelection, "m_Icon", spellFocus.Icon);

            // 9. Ensure Circle Magic features are built if Halruaan Elder ran earlier or hasn't
            if (HalruaanCircleMagic.RedWizardCircleLeaderFeature == null)
                HalruaanCircleMagic.Build(cache, f, spellFocus);

            // 10. Class Progression
            var entries = Enumerable.Range(1, 10).Select(lvl =>
            {
                var list = new List<BlueprintFeatureBase>();
                if (lvl == 1)
                {
                    list.Add(SpellbookSelection);
                    list.Add(EnhancedSpecializationSelection);
                    list.Add(SpecialistDefenseFeature);
                }
                if (lvl == 2 || lvl == 4 || lvl == 6 || lvl == 8 || lvl == 10)
                    list.Add(SpellPowerFeature);
                if (lvl == 3 || lvl == 7 || lvl == 9)
                    list.Add(SpecialistDefenseFeature);
                if (lvl == 5)
                {
                    list.Add(BonusFeatSelection);
                    list.Add(HalruaanCircleMagic.RedWizardCircleLeaderFeature);
                }
                if (lvl == 10)
                    list.Add(HalruaanCircleMagic.RedWizardGreatCircleLeaderFeature);
                return Entry(lvl, list.ToArray());
            }).ToArray();

            var progression = f.Add(new BlueprintProgression
            {
                Ranks = 1,
                LevelEntries = entries,
                UIGroups = Array.Empty<UIGroup>()
            }, T("Progression"), "", "");
            Set(progression, "m_Classes", new[] { new BlueprintProgression.ClassWithLevel { m_Class = Ref<BlueprintCharacterClassReference>(Class) } });
            Set(progression, "m_UIDeterminatorsGroup", new BlueprintFeatureBaseReference[]
            {
                Ref<BlueprintFeatureBaseReference>(SpellbookSelection),
                Ref<BlueprintFeatureBaseReference>(EnhancedSpecializationSelection),
                Ref<BlueprintFeatureBaseReference>(HalruaanCircleMagic.RedWizardCircleLeaderFeature),
                Ref<BlueprintFeatureBaseReference>(HalruaanCircleMagic.RedWizardGreatCircleLeaderFeature)
            });
            Set(Class, "m_Progression", Ref<BlueprintProgressionReference>(progression));

            var assets = f.Assets.Values.ToArray();
            foreach (var bp in assets) PsychicRepairComponents.UniqueNames(bp);
            f.Enable();

            var existing = assets.Select(bp => cache.Load(bp.AssetGuid)).ToArray();
            for (int i = 0; i < assets.Length; i++)
                if (existing[i] != null && existing[i].GetType() != assets[i].GetType())
                    throw new InvalidOperationException("Red Wizard GUID belongs to unexpected content: " + assets[i].AssetGuid);
            if (existing.Any(bp => bp != null) && existing.Any(bp => bp == null))
                throw new InvalidOperationException("Red Wizard registration is only partially present.");

            var previousClasses = (BlueprintCharacterClassReference[])Get(root.Progression, "m_CharacterClasses") ?? Array.Empty<BlueprintCharacterClassReference>();
            var added = new List<SimpleBlueprint>();
            var basicBefore = new[] { Get(basicFeats, "m_Features"), Get(basicFeats, "m_AllFeatures") };
            try
            {
                for (int i = 0; i < assets.Length; i++)
                    if (existing[i] == null) { cache.AddCachedBlueprint(assets[i].AssetGuid, assets[i]); added.Add(assets[i]); }
                if (!previousClasses.Any(r => r?.Guid == Class.AssetGuid))
                    Set(root.Progression, "m_CharacterClasses", previousClasses.Concat(new[] { Ref<BlueprintCharacterClassReference>(Class) }).ToArray());
                T09CombatFeats.Append(new[] { basicFeats }, new[] { TattooFocusFeat });
            }
            catch
            {
                Set(root.Progression, "m_CharacterClasses", previousClasses);
                Set(basicFeats, "m_Features", basicBefore[0]);
                Set(basicFeats, "m_AllFeatures", basicBefore[1]);
                foreach (var bp in added) cache.RemoveCachedBlueprint(bp.AssetGuid);
                throw;
            }

            Reconcile(cache);
        }

        private static BlueprintFeatureSelection BuildSpellbookSelection(
            PsychicAssets f,
            BlueprintCharacterClass wizard,
            BlueprintSpellbook wizardBook)
        {
            var req = new PrerequisiteClassSpellLevel
            {
                name = "RedWizardWizardSpellLevel3",
                Group = Prerequisite.GroupType.All,
                RequiredSpellLevel = 3
            };
            Set(req, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(wizard));

            var wizardTemplate = f.Add(new BlueprintFeatureReplaceSpellbook
            {
                Ranks = 1,
                IsClassFeature = true,
                Groups = new[] { FeatureGroup.ReplaceSpellbook },
                ComponentsArray = new BlueprintComponent[] { req }
            }, T("WizardSpellbookTemplate"),
                "施法职业：" + (wizard.Name ?? "法师"),
                "以该职业的法术书作为本进阶职业的施法基础。");
            Set(wizardTemplate, "m_Spellbook", Ref<BlueprintSpellbookReference>(wizardBook));
            if (wizard.m_Icon != null) Set(wizardTemplate, "m_Icon", wizard.m_Icon);

            var selection = f.Add(new BlueprintFeatureSelection
            {
                Ranks = 1,
                Obligatory = true,
                IsClassFeature = true,
                Group = FeatureGroup.ReplaceSpellbook
            }, T("SpellbookSelection"), "", "");
            selection.Groups = new[] { FeatureGroup.ReplaceSpellbook };
            Set(selection, "m_DisplayName", Text(T("SpellbookSelection"), "name", "选择奥术施法职业"));
            Set(selection, "m_Description", Text(T("SpellbookSelection"), "description",
                "选择进阶本职业前已有的奥术施法职业。1–10 级每级红袍法师都会使该职业的{g|Encyclopedia:Caster_Level}施法者等级{/g}、每日法术位与可知法术如同提升 1 级该职业一般增长。"));
            var templateRefs = new[] { Ref<BlueprintFeatureReference>(wizardTemplate) };
            Set(selection, "m_AllFeatures", templateRefs);
            Set(selection, "m_Features", templateRefs);
            return selection;
        }

        private static BlueprintFeatureSelection BuildEnhancedSpecialization(
            PsychicAssets f,
            BlueprintFeatureSelection oppSelection)
        {
            var options = new List<BlueprintFeature>();
            var seenSchools = new HashSet<SpellSchool>();
            IEnumerable<BlueprintFeature> sourceFeatures = oppSelection != null
                ? oppSelection.AllFeatures
                : Enumerable.Empty<BlueprintFeature>();

            foreach (var src in sourceFeatures)
            {
                if (src == null) continue;
                var addOpp = src.GetComponent<AddOppositionSchool>();
                if (addOpp == null) continue;
                var school = addOpp.School;
                if (school == SpellSchool.None || school == SpellSchool.Universalist || !seenSchools.Add(school))
                    continue;

                string name = !string.IsNullOrWhiteSpace(src.Name) ? src.Name : school.ToString();
                string desc = !string.IsNullOrWhiteSpace(src.Description)
                    ? src.Description + "\n\n专精强化：你将无法再学习该学派的新法术；已学会的该学派法术仍可施展，准备时按对立学派规则消耗 2 个法术位。"
                    : EnhancedSpecDescription;

                var opt = f.Feature(T("Opp_" + school), $"专精强化：{name}", desc,
                    new RedWizardNotOppositionOrSpecialistPrerequisite { name = "RedWizardOppGate_" + school, School = school, SchoolName = name, Group = Prerequisite.GroupType.All },
                    new RedWizardOppositionSchoolComponent { name = "RedWizardOppComp_" + school, School = school });
                opt.IsClassFeature = true;
                opt.Ranks = 1;
                if (src.Icon != null) Set(opt, "m_Icon", src.Icon);
                options.Add(opt);
            }

            var selection = f.Add(new BlueprintFeatureSelection
            {
                Ranks = 1,
                Obligatory = true,
                IsClassFeature = true
            }, T("EnhancedSpecialization"), "专精强化", EnhancedSpecDescription);
            var optRefs = options.Select(Ref<BlueprintFeatureReference>).ToArray();
            Set(selection, "m_AllFeatures", optRefs);
            Set(selection, "m_Features", optRefs);
            if (oppSelection?.Icon != null) Set(selection, "m_Icon", oppSelection.Icon);
            return selection;
        }

        internal static void Reconcile(BlueprintsCache cache)
        {
            if (cache == null || BonusFeatSelection == null || Reconciling) return;
            Reconciling = true;
            try
            {
                var pool = new List<BlueprintFeature>();
                var seen = new HashSet<BlueprintGuid>();

                void AddFeat(BlueprintFeature feat)
                {
                    if (feat != null && seen.Add(feat.AssetGuid))
                        pool.Add(feat);
                }

                // 1. Spell Focus, Greater Spell Focus, Spell Specialization
                AddFeat(cache.Load(BlueprintGuid.Parse(SpellFocusId)) as BlueprintFeature);
                AddFeat(cache.Load(BlueprintGuid.Parse(GreaterSpellFocusId)) as BlueprintFeature);
                AddFeat(cache.Load(BlueprintGuid.Parse(SpellSpecializationFirstId)) as BlueprintFeature);
                if (cache.Load(BlueprintGuid.Parse(SpellSpecializationSelectionId)) is BlueprintFeatureSelection specSel)
                {
                    foreach (var sf in specSel.AllFeatures) AddFeat(sf);
                }

                // 2. All metamagic feats (native + wizard feat pool + snapshot)
                foreach (var id in KnownNativeMetamagicFeatIds)
                    AddFeat(cache.Load(BlueprintGuid.Parse(id)) as BlueprintFeature);

                if (cache.Load(BlueprintGuid.Parse(WizardFeatSelectionId)) is BlueprintFeatureSelection wizFeats)
                {
                    foreach (var wf in wizFeats.AllFeatures)
                    {
                        if (wf != null && wf.GetComponent<AddMetamagicFeat>() != null)
                            AddFeat(wf);
                    }
                }

                var snapshot = SublimeChord.Snapshot(cache);
                foreach (var bp in snapshot.OfType<BlueprintFeature>())
                {
                    if (bp.GetComponent<AddMetamagicFeat>() != null)
                        AddFeat(bp);
                }

                T09CombatFeats.Append(new[] { BonusFeatSelection }, pool.ToArray());
                BonusFeatPoolDirty = false;
                LastSnapshotCount = snapshot.Length;
            }
            catch (Exception e)
            {
                ModEntry.LogSpellDiagnostic("Red Wizard reconcile skipped: " + e.Message);
            }
            finally
            {
                Reconciling = false;
            }
        }

        [HarmonyPatch(typeof(BlueprintsCache), nameof(BlueprintsCache.AddCachedBlueprint))]
        private static class MetamagicAddedPatch
        {
            private static void Postfix(SimpleBlueprint __1)
            {
                if (__1 is BlueprintFeature f && f.GetComponent<AddMetamagicFeat>() != null)
                    BonusFeatPoolDirty = true;
            }
        }

        [HarmonyPatch(typeof(BlueprintFeatureSelection), "get_AllFeatures")]
        private static class SelectionAllRefreshPatch
        {
            private static void Prefix(BlueprintFeatureSelection __instance)
            {
                if (Cache == null || Reconciling || __instance != BonusFeatSelection) return;
                if (!BonusFeatPoolDirty && LastSnapshotCount == SublimeChord.Snapshot(Cache).Length) return;
                Reconcile(Cache);
            }
        }

        // Block copying scrolls of newly forbidden Red Wizard opposition schools
        [HarmonyPatch(typeof(CopyScroll), "CanCopySpell")]
        private static class CopyScrollForbiddenSchoolPatch
        {
            private static void Postfix(BlueprintAbility spell, Spellbook spellbook, ref bool __result)
            {
                if (!__result || spell == null || spellbook?.Owner == null) return;
                if (!spellbook.Blueprint.IsArcane) return;
                if (UnitPartRedWizardOpposition.IsForbidden(spellbook.Owner, spell.School) && !spellbook.IsKnown(spell))
                    __result = false;
            }
        }

        // Block selecting new spells of forbidden Red Wizard opposition schools during level up
        [HarmonyPatch(typeof(SelectSpell), nameof(SelectSpell.Check))]
        private static class SelectSpellForbiddenSchoolPatch
        {
            private static void Postfix(SelectSpell __instance, UnitDescriptor __1, ref bool __result)
            {
                if (!__result || __instance?.Spell == null || __1 == null) return;
                if (__instance.Spellbook == null || !__instance.Spellbook.IsArcane) return;
                if (!UnitPartRedWizardOpposition.IsForbidden(__1, __instance.Spell.School)) return;
                var sb = __1.GetSpellbook(__instance.Spellbook);
                if (sb == null || !sb.IsKnown(__instance.Spell))
                    __result = false;
            }
        }

        // Hide forbidden opposition school spells from the level-up spell selection UI
        [HarmonyPatch(typeof(CharGenSpellsPhaseVM), "CreateSpellVMsCollection")]
        private static class CharGenSpellsForbiddenSchoolPatch
        {
            private static void Postfix(Spellbook ___PreviewSpellbook, BlueprintAbility[] ___MechanicSelectedSpells, ref List<CharGenSpellSelectorItemVM> __result)
            {
                if (__result == null || ___PreviewSpellbook?.Owner == null) return;
                if (!___PreviewSpellbook.Blueprint.IsArcane) return;
                var owner = ___PreviewSpellbook.Owner;
                if (!UnitPartRedWizardOpposition.HasAnyForbidden(owner)) return;

                __result.RemoveAll(v =>
                {
                    if (v?.Spell == null) return false;
                    if (!UnitPartRedWizardOpposition.IsForbidden(owner, v.Spell.School)) return false;
                    if (___MechanicSelectedSpells != null && ___MechanicSelectedSpells.Contains(v.Spell)) return false;
                    if (___PreviewSpellbook.IsKnown(v.Spell)) return false;
                    v.Dispose();
                    return true;
                });
            }
        }

        // Prevent level-up deadlock if all remaining spells in a selection belong to forbidden opposition schools
        [HarmonyPatch(typeof(SpellSelectionData), nameof(SpellSelectionData.CanSelectAnything))]
        private static class SpellSelectionCanSelectPatch
        {
            private static void Postfix(SpellSelectionData __instance, UnitDescriptor unit, ref bool __result)
            {
                if (!__result || __instance == null || unit == null) return;
                if (__instance.Spellbook == null || !__instance.Spellbook.IsArcane) return;
                if (!UnitPartRedWizardOpposition.HasAnyForbidden(unit)) return;

                var spellbook = unit.Spellbooks.FirstOrDefault(s => s.Blueprint == __instance.Spellbook);
                if (spellbook == null || spellbook.Blueprint.AllSpellsKnown) return;

                if (__instance.ExtraSelected != null && __instance.ExtraSelected.Length != 0 && __instance.ExtraSelected.Any(i => i == null))
                {
                    for (int j = 0; j <= __instance.ExtraMaxLevel; j++)
                    {
                        if (j >= __instance.SpellList.SpellsByLevel.Length) break;
                        int lvl = j;
                        if (__instance.SpellList.SpellsByLevel[j].SpellsFiltered.Any(sb =>
                            sb != null
                            && !sb.IsCantrip
                            && !UnitPartRedWizardOpposition.IsForbidden(unit, sb.School)
                            && !__instance.SpellbookContainsSpell(spellbook, lvl, sb)
                            && !__instance.ExtraSelected.Contains(sb)))
                        {
                            return;
                        }
                    }
                }

                for (int k = 0; k < __instance.LevelCount.Length; k++)
                {
                    if (__instance.LevelCount[k] != null && __instance.LevelCount[k].SpellSelections != null && __instance.LevelCount[k].SpellSelections.Any(s => s == null))
                    {
                        if (k >= __instance.SpellList.SpellsByLevel.Length) continue;
                        int lvl = k;
                        if (__instance.SpellList.SpellsByLevel[k].SpellsFiltered.Any(sb =>
                            sb != null
                            && !UnitPartRedWizardOpposition.IsForbidden(unit, sb.School)
                            && !__instance.SpellbookContainsSpell(spellbook, lvl, sb)))
                        {
                            return;
                        }
                    }
                }

                __result = false;
            }
        }
    }

    [TypeId("c8a1f2084d9a4c1b8e21a00300000001")]
    public sealed class RedWizardSpecialistSchoolPrerequisite : Prerequisite
    {
        protected override bool CheckInternal(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
            => RedWizard.GetSpecialistSchools(unit).Count > 0;

        protected override string GetUITextInternal(UnitDescriptor unit)
            => "专精一门非共通学派的魔法学派";
    }

    [TypeId("c8a1f2084d9a4c1b8e21a00300000002")]
    public sealed class RedWizardNotOppositionOrSpecialistPrerequisite : Prerequisite
    {
        public SpellSchool School;
        public string SchoolName;

        protected override bool CheckInternal(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            if (unit == null) return false;
            if (RedWizard.GetSpecialistSchools(unit).Contains(School)) return false;
            foreach (var sb in unit.Spellbooks)
            {
                if (sb == null || !sb.Blueprint.IsArcane) continue;
                if (sb.OppositionSchools.Contains(School) || sb.ExOppositionSchools.Contains(School))
                    return false;
            }
            return true;
        }

        protected override string GetUITextInternal(UnitDescriptor unit)
            => $"尚未将“{SchoolName ?? School.ToString()}”选为专精学派或对立学派";
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("c8a1f2084d9a4c1b8e21a00300000003")]
    public sealed class RedWizardTattooFocusComponent : UnitFactComponentDelegate,
        IInitiatorRulebookHandler<RuleCalculateAbilityParams>,
        IInitiatorRulebookHandler<RuleSpellResistanceCheck>,
        IInitiatorRulebookSubscriber
    {
        public void OnEventAboutToTrigger(RuleCalculateAbilityParams evt)
        {
            if (Owner == null || evt == null) return;
            if (RedWizard.IsSpecialistSpell(Owner, evt.AbilityData, evt.Spell))
                evt.AddBonusDC(1, ModifierDescriptor.UntypedStackable);
        }

        public void OnEventDidTrigger(RuleCalculateAbilityParams evt) { }

        public void OnEventAboutToTrigger(RuleSpellResistanceCheck evt)
        {
            if (Owner == null || evt == null) return;
            if (RedWizard.IsSpecialistSpell(Owner, evt.Context?.SourceAbilityContext?.Ability, evt.Ability))
                evt.AddSpellPenetration(1, ModifierDescriptor.UntypedStackable);
        }

        public void OnEventDidTrigger(RuleSpellResistanceCheck evt) { }
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("c8a1f2084d9a4c1b8e21a00300000004")]
    public sealed class RedWizardOppositionSchoolComponent : UnitFactComponentDelegate
    {
        public SpellSchool School;

        protected override void OnActivate()
        {
            if (Owner == null || School == SpellSchool.None) return;
            Owner.Ensure<UnitPartRedWizardOpposition>()?.AddSchool(School, Fact);

            bool harmonious = (bool)Owner.State.Features.HarmoniousMage;
            foreach (var sb in Owner.Spellbooks)
            {
                if (sb == null || !sb.Blueprint.IsArcane) continue;
                if (sb.IgnoreOppositionSchools.Contains(School)) continue;
                if (harmonious)
                {
                    if (!sb.ExOppositionSchools.Contains(School))
                        sb.ExOppositionSchools.Add(School);
                }
                else
                {
                    if (!sb.OppositionSchools.Contains(School))
                        sb.OppositionSchools.Add(School);
                }
            }
        }

        protected override void OnDeactivate()
        {
            if (Owner == null) return;
            Owner.Get<UnitPartRedWizardOpposition>()?.RemoveBySource(Fact);

            foreach (var sb in Owner.Spellbooks)
            {
                if (sb == null || !sb.Blueprint.IsArcane) continue;
                sb.OppositionSchools.Remove(School);
                sb.ExOppositionSchools.Remove(School);
            }
        }
    }

    [TypeId("c8a1f2084d9a4c1b8e21a00300000005")]
    public sealed class UnitPartRedWizardOpposition : OldStyleUnitPart
    {
        private sealed class Entry
        {
            public SpellSchool School;
            public EntityFact Source;
        }

        private readonly List<Entry> Entries = new List<Entry>();

        public void AddSchool(SpellSchool school, EntityFact source)
        {
            if (school == SpellSchool.None || source == null) return;
            Entries.RemoveAll(e => e.Source == source);
            Entries.Add(new Entry { School = school, Source = source });
        }

        public void RemoveBySource(EntityFact source)
        {
            Entries.RemoveAll(e => e.Source == source);
            if (Entries.Count == 0) RemoveSelf();
        }

        public static bool HasAnyForbidden(UnitDescriptor unit)
        {
            var part = unit?.Get<UnitPartRedWizardOpposition>();
            return part != null && part.Entries.Count > 0;
        }

        public static bool IsForbidden(UnitDescriptor unit, SpellSchool school)
        {
            if (school == SpellSchool.None || unit == null) return false;
            var part = unit.Get<UnitPartRedWizardOpposition>();
            if (part == null) return false;
            for (int i = 0; i < part.Entries.Count; i++)
            {
                if (part.Entries[i].School == school) return true;
            }
            return false;
        }
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("c8a1f2084d9a4c1b8e21a00300000006")]
    public sealed class RedWizardSpecialistDefenseComponent : UnitFactComponentDelegate,
        IInitiatorRulebookHandler<RuleSavingThrow>,
        IInitiatorRulebookSubscriber
    {
        public void OnEventAboutToTrigger(RuleSavingThrow evt)
        {
            if (Owner == null || evt == null) return;
            var ability = evt.Reason?.Context?.SourceAbilityContext?.Ability;
            var school = ability?.SpellSchool ?? evt.Reason?.Ability?.SpellSchool ?? SpellSchool.None;
            if (school == SpellSchool.None || school == SpellSchool.Universalist) return;
            if (!RedWizard.GetSpecialistSchools(Owner).Contains(school)) return;

            int bonus = Fact.GetRank();
            if (bonus <= 0) return;
            evt.AddTemporaryModifier(evt.Initiator.Stats.SaveWill.AddModifier(bonus, Runtime, ModifierDescriptor.UntypedStackable));
            evt.AddTemporaryModifier(evt.Initiator.Stats.SaveReflex.AddModifier(bonus, Runtime, ModifierDescriptor.UntypedStackable));
            evt.AddTemporaryModifier(evt.Initiator.Stats.SaveFortitude.AddModifier(bonus, Runtime, ModifierDescriptor.UntypedStackable));
        }

        public void OnEventDidTrigger(RuleSavingThrow evt) { }
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("c8a1f2084d9a4c1b8e21a00300000007")]
    public sealed class RedWizardSpellPowerComponent : UnitFactComponentDelegate,
        IInitiatorRulebookHandler<RuleCalculateAbilityParams>,
        IInitiatorRulebookSubscriber
    {
        public void OnEventAboutToTrigger(RuleCalculateAbilityParams evt)
        {
            if (Owner == null || evt == null) return;
            if (!RedWizard.IsSpecialistSpell(Owner, evt.AbilityData, evt.Spell)) return;
            int bonus = Fact.GetRank();
            if (bonus > 0)
                evt.AddBonusCasterLevel(bonus, ModifierDescriptor.UntypedStackable);
        }

        public void OnEventDidTrigger(RuleCalculateAbilityParams evt) { }
    }
}
