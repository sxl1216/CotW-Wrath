using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UI.MVVM._VM.ServiceWindows.Spellbook.Metamagic;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Utility;
using Newtonsoft.Json;
using static CallOfTheWild.Wrath.Prototype.PsychicAssets;

namespace CallOfTheWild.Wrath.Prototype
{
    internal static class HalruaanElder
    {
        internal const string ModuleName = "Halruaan Elder";

        internal const string RootId = "2d77316c72b9ed44f888ceefc2a131f6";
        internal const string WizardClassId = "ba34257984f4c41408ce1dc2004e342e";
        internal const string WizardSpellbookId = "5a38c9ac8607890409fcb8f6342da6f4";
        internal const string HumanRaceId = "0a5d473ead98b0646b94495af250fdc4";
        internal const string SpellFocusId = "16fa59cc9a72a6043b566b49184f53fe";
        internal const string SpellSpecializationFirstId = "f327a765a4353d04f872482ef3e48c35";
        internal const string SpellSpecializationSelectionId = "fe67bc3b04f1cd542b4df6e28b6e0ff5";
        internal const string SpellSpecializationProgressionId = "fe9220cdc16e5f444a84d85d5fa8e3d5";
        internal const string GreaterElementalFocusSelectionId = "1c17446a3eb744f438488711b792ca4d";
        internal const string SkillFocusIconFeatId = "1621be43793c5bb43be55493e9c45924";

        private static readonly (Metamagic Magic, string FeatId, string FallbackName)[] KnownNativeMetamagics =
        {
            (Metamagic.Extend, "f180e72e4a9cbaa4da8be9bc958132ef", "法术延时"),
            (Metamagic.Reach, "46fad72f54a33dc4692d3b62eca7bb78", "法术及远"),
            (Metamagic.Selective, "85f3340093d144dd944fff9a9adfd2f2", "法术甄选"),
            (Metamagic.Bolstered, "fbf5d9ce931f47f3a0c818b3f8ef8414", "法术增效"),
            (Metamagic.Piercing, "c101ad6879a94204a780506f7a554865", "法术洞穿"),
            (Metamagic.Intensified, "8ad7fd39abea4722b39eb5a67d606a41", "法术加剧"),
            (Metamagic.Empower, "a1de1e4f92195b442adb946f0e2b9d4e", "法术强效"),
            (Metamagic.Persistent, "cd26b9fa3f734461a0fcedc81cafaaac", "法术顽强"),
            (Metamagic.Maximize, "7f2b282626862e345935bbea5e66424b", "法术极效"),
            (Metamagic.Quicken, "ef7ece7bb5bb66a41b256976b27f424e", "法术瞬发"),
        };

        private const string AdeptDescription =
            "你在哈鲁阿的奥术学院接受过正统训练，在{g|Encyclopedia:Knowledge_Arcana}知识（神秘）{/g}与{g|Encyclopedia:Perception}察觉{/g}检定上获得 +3 加值。";

        private const string ClassDescription =
            "哈鲁阿长老是魔法国度哈鲁阿中技艺最为精湛的奥术导师与学者，他们精研超魔技艺与特定法术的极致运用，能够以更小的代价驾驭高阶超魔并随时自发施放自己的专精法术。";

        private const string ClassShortDescription =
            "精研超魔减费与专精法术自发施法的十级奥术进阶职业。";

        private const string AdroitCastingDescription =
            "在 1、4、7、10 级时，哈鲁阿长老可以选择一种自己已经掌握的超魔专长（不可重复选择）。施放受该超魔专长修饰的法术时，其所提升的法术环位降低 1 级（最低降至 +1 环；但可与精通超魔等效果叠加降至 +0 环）。";

        private const string SignatureSpellDescription =
            "2 级时，哈鲁阿长老获得法术专精作为额外专长，即使不满足其先决条件。5 级时，哈鲁阿长老获得高等法术专精作为额外专长，即使不满足其先决条件。";

        private const string GreaterSpellSpecDescription =
            "任何时候，你可以牺牲一个已准备的同级或更高等级的法术来自发施放你专精的法术；专精法术仍然视作原始等级，即使你用更高等级的法术位来施展。你可以对此法术应用超魔专长，但需要的法术实际等级也会相应提高，且需要{g|Encyclopedia:Full_Round_Action}整轮动作{/g}来施法。";

        internal static string T(string token) => "HalruaanElder" + token;

        internal static BlueprintFeature HalruaanAdeptFeat { get; private set; }
        internal static BlueprintCharacterClass Class { get; private set; }
        internal static BlueprintFeatureSelection SpellbookSelection { get; private set; }
        internal static BlueprintFeatureSelection AdroitCastingSelection { get; private set; }
        internal static BlueprintFeatureSelection SignatureSpellSelection { get; private set; }
        internal static BlueprintFeature GreaterSpellSpecializationFeature { get; private set; }

        private static BlueprintsCache Cache;
        private static bool Reconciling;
        private static bool MetamagicOptionsDirty = true;
        private static int LastSnapshotCount = -1;
        private static readonly Dictionary<Metamagic, BlueprintFeature> AdroitOptions = new Dictionary<Metamagic, BlueprintFeature>();
        private static readonly ConditionalWeakTable<AbilityData, AbilityData> GreaterConvertedMarker = new ConditionalWeakTable<AbilityData, AbilityData>();

        private static TN Native<TN>(BlueprintsCache cache, string id) where TN : SimpleBlueprint
            => cache.Load(BlueprintGuid.Parse(id)) as TN
               ?? throw new InvalidOperationException("Halruaan Elder native dependency missing: " + id);

        private static LevelEntry Entry(int level, params BlueprintFeatureBase[] features)
        {
            var e = new LevelEntry { Level = level };
            e.SetFeatures(features);
            return e;
        }

        internal static void Register(BlueprintsCache cache)
        {
            Cache = cache;
            if (cache.Load(Id(T("ClassAsset"))) is BlueprintCharacterClass existingClass)
            {
                Class = existingClass;
                HalruaanAdeptFeat = cache.Load(Id(T("AdeptFeat"))) as BlueprintFeature;
                SpellbookSelection = cache.Load(Id(T("SpellbookSelection"))) as BlueprintFeatureSelection;
                AdroitCastingSelection = cache.Load(Id(T("AdroitCastingSelection"))) as BlueprintFeatureSelection;
                SignatureSpellSelection = cache.Load(Id(T("SignatureSpellSelection"))) as BlueprintFeatureSelection;
                GreaterSpellSpecializationFeature = cache.Load(Id(T("GreaterSpellSpecialization"))) as BlueprintFeature;
                HalruaanCircleMagic.RestoreReferences(cache);
                Reconcile(cache);
                return;
            }

            var f = new PsychicAssets(cache);
            var root = Native<BlueprintRoot>(cache, RootId);
            var wizard = Native<BlueprintCharacterClass>(cache, WizardClassId);
            var wizardBook = Native<BlueprintSpellbook>(cache, WizardSpellbookId);
            var human = Native<BlueprintFeature>(cache, HumanRaceId);
            var spellFocus = Native<BlueprintParametrizedFeature>(cache, SpellFocusId);
            var spellSpecFirst = Native<BlueprintParametrizedFeature>(cache, SpellSpecializationFirstId);
            var spellSpecSelection = Native<BlueprintFeatureSelection>(cache, SpellSpecializationSelectionId);
            var spellSpecProgression = Native<BlueprintProgression>(cache, SpellSpecializationProgressionId);
            var basicFeats = Native<BlueprintFeatureSelection>(cache, BlueprintRegistration.BasicFeatsId);
            var greaterElemFocus = cache.Load(BlueprintGuid.Parse(GreaterElementalFocusSelectionId)) as BlueprintFeatureSelection;
            var skillFocusIcon = cache.Load(BlueprintGuid.Parse(SkillFocusIconFeatId)) as BlueprintUnitFact;

            if (root.Progression == null)
                throw new InvalidOperationException("Halruaan Elder native root progression missing.");

            // 1. Halruaan Adept feat (Prerequisite: Human; +3 Knowledge (Arcana) & Perception)
            var needHuman = new PrerequisiteFeature
            {
                name = "HalruaanAdeptRequiresHuman",
                Group = Prerequisite.GroupType.All
            };
            Set(needHuman, "m_Feature", Ref<BlueprintFeatureReference>(human));

            HalruaanAdeptFeat = f.Feature(T("AdeptFeat"), "哈鲁阿导师", AdeptDescription,
                needHuman,
                new AddStatBonus { name = "HalruaanAdeptArcana", Stat = StatType.SkillKnowledgeArcana, Value = 3, Descriptor = ModifierDescriptor.UntypedStackable },
                new AddStatBonus { name = "HalruaanAdeptPerception", Stat = StatType.SkillPerception, Value = 3, Descriptor = ModifierDescriptor.UntypedStackable });
            HalruaanAdeptFeat.Groups = new[] { FeatureGroup.Feat };
            if (skillFocusIcon?.Icon != null) Set(HalruaanAdeptFeat, "m_Icon", skillFocusIcon.Icon);
            else if (spellFocus.Icon != null) Set(HalruaanAdeptFeat, "m_Icon", spellFocus.Icon);

            // 2. Class prerequisites
            var needAdept = new PrerequisiteFeature
            {
                name = "HalruaanElderRequiresAdept",
                Group = Prerequisite.GroupType.All
            };
            Set(needAdept, "m_Feature", Ref<BlueprintFeatureReference>(HalruaanAdeptFeat));

            // 3. Prestige Class definition (10 levels, d4, low BAB, high Will, 2 + Int skill points, full arcane progression)
            Class = f.Add(new BlueprintCharacterClass
            {
                LocalizedName = Text(T("Class"), "name", "哈鲁阿长老"),
                LocalizedDescription = Text(T("Class"), "description", ClassDescription),
                LocalizedDescriptionShort = Text(T("Class"), "short", ClassShortDescription),
                SkillPoints = 2,
                PrestigeClass = true,
                HideInUI = false,
                ClassSkills = new[]
                {
                    StatType.SkillKnowledgeWorld,
                    StatType.SkillKnowledgeArcana,
                    StatType.SkillLoreReligion,
                    StatType.SkillLoreNature,
                    StatType.SkillPerception,
                    StatType.SkillPersuasion
                },
                IsArcaneCaster = true,
                IsDivineCaster = false,
                RecommendedAttributes = new[] { StatType.Intelligence, StatType.Charisma },
                NotRecommendedAttributes = Array.Empty<StatType>(),
                PrimaryColor = wizard.PrimaryColor,
                SecondaryColor = wizard.SecondaryColor,
                StartingGold = wizard.StartingGold,
                MaleEquipmentEntities = wizard.MaleEquipmentEntities,
                FemaleEquipmentEntities = wizard.FemaleEquipmentEntities,
                ComponentsArray = new BlueprintComponent[]
                {
                    new PrerequisiteStatValue { name = "HalruaanElderPersuasion5", Stat = StatType.SkillPersuasion, Value = 5, Group = Prerequisite.GroupType.All },
                    new PrerequisiteStatValue { name = "HalruaanElderArcana7", Stat = StatType.SkillKnowledgeArcana, Value = 7, Group = Prerequisite.GroupType.All },
                    new PrerequisiteStatValue { name = "HalruaanElderPerception7", Stat = StatType.SkillPerception, Value = 7, Group = Prerequisite.GroupType.All },
                    needAdept,
                    new HalruaanSpellFocusPrerequisite { name = "HalruaanElderSpellFocus", Group = Prerequisite.GroupType.All },
                    new HalruaanMetamagicCountPrerequisite { name = "HalruaanElderTwoMetamagics", RequiredCount = 2, Group = Prerequisite.GroupType.All },
                    new PrerequisiteCasterTypeSpellLevel { name = "HalruaanElderArcane4", IsArcane = true, RequiredSpellLevel = 4, Group = Prerequisite.GroupType.All }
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

            // 4. Spellbook Selection (1..10 full arcane progression, SpellbookRecognition expands all arcane books)
            SpellbookSelection = BuildSpellbookSelection(f, wizard, wizardBook);

            // 5. Adroit Casting (1, 4, 7, 10)
            AdroitCastingSelection = f.Add(new BlueprintFeatureSelection
            {
                Ranks = 4,
                IsClassFeature = true,
                Obligatory = true
            }, T("AdroitCastingSelection"), "熟习施法", AdroitCastingDescription);
            Set(AdroitCastingSelection, "m_AllFeatures", Array.Empty<BlueprintFeatureReference>());
            Set(AdroitCastingSelection, "m_Features", Array.Empty<BlueprintFeatureReference>());
            var empowerDonor = cache.Load(BlueprintGuid.Parse(KnownNativeMetamagics[6].FeatId)) as BlueprintUnitFact;
            if (empowerDonor?.Icon != null) Set(AdroitCastingSelection, "m_Icon", empowerDonor.Icon);

            BuildKnownAdroitOptions(cache, f);

            // 6. Signature Spell (level 2: Spell Specialization ignoring prereqs; level 5: Greater Spell Specialization ignoring prereqs)
            SignatureSpellSelection = f.Add(new BlueprintFeatureSelection
            {
                Ranks = 1,
                IsClassFeature = true,
                Obligatory = true,
                IgnorePrerequisites = true
            }, T("SignatureSpellSelection"), "专精法术", SignatureSpellDescription);
            var specRefs = new[] { Ref<BlueprintFeatureReference>(spellSpecFirst) };
            Set(SignatureSpellSelection, "m_AllFeatures", specRefs);
            Set(SignatureSpellSelection, "m_Features", specRefs);
            if (spellSpecFirst.Icon != null) Set(SignatureSpellSelection, "m_Icon", spellSpecFirst.Icon);

            GreaterSpellSpecializationFeature = f.Feature(T("GreaterSpellSpecialization"),
                "高等法术专精",
                GreaterSpellSpecDescription,
                new HalruaanGreaterSpellSpecComponent { name = "HalruaanGreaterSpellSpec" });
            GreaterSpellSpecializationFeature.IsClassFeature = true;
            GreaterSpellSpecializationFeature.ReapplyOnLevelUp = true;
            if (greaterElemFocus?.Icon != null) Set(GreaterSpellSpecializationFeature, "m_Icon", greaterElemFocus.Icon);
            else if (spellSpecFirst.Icon != null) Set(GreaterSpellSpecializationFeature, "m_Icon", spellSpecFirst.Icon);

            // 6.5 Circle Magic (level 1: Circle Leader / 环之导师)
            HalruaanCircleMagic.Build(cache, f, spellFocus);

            // 7. Class Progression
            var entries = Enumerable.Range(1, 10).Select(lvl =>
            {
                var list = new List<BlueprintFeatureBase>();
                if (lvl == 1)
                {
                    list.Add(SpellbookSelection);
                    list.Add(AdroitCastingSelection);
                    list.Add(HalruaanCircleMagic.CircleLeaderFeature);
                }
                if (lvl == 2) list.Add(SignatureSpellSelection);
                if (lvl == 4 || lvl == 7 || lvl == 10) list.Add(AdroitCastingSelection);
                if (lvl == 5) list.Add(GreaterSpellSpecializationFeature);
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
                Ref<BlueprintFeatureBaseReference>(HalruaanCircleMagic.CircleLeaderFeature),
                Ref<BlueprintFeatureBaseReference>(SignatureSpellSelection),
                Ref<BlueprintFeatureBaseReference>(GreaterSpellSpecializationFeature)
            });
            Set(Class, "m_Progression", Ref<BlueprintProgressionReference>(progression));

            var assets = f.Assets.Values.ToArray();
            foreach (var bp in assets) PsychicRepairComponents.UniqueNames(bp);
            f.Enable();

            var existing = assets.Select(bp => cache.Load(bp.AssetGuid)).ToArray();
            for (int i = 0; i < assets.Length; i++)
                if (existing[i] != null && existing[i].GetType() != assets[i].GetType())
                    throw new InvalidOperationException("Halruaan Elder GUID belongs to unexpected content: " + assets[i].AssetGuid);
            if (existing.Any(bp => bp != null) && existing.Any(bp => bp == null))
                throw new InvalidOperationException("Halruaan Elder registration is only partially present.");

            var previousClasses = (BlueprintCharacterClassReference[])Get(root.Progression, "m_CharacterClasses") ?? Array.Empty<BlueprintCharacterClassReference>();
            var added = new List<SimpleBlueprint>();
            var basicBefore = new[] { Get(basicFeats, "m_Features"), Get(basicFeats, "m_AllFeatures") };
            var specProgClassesBefore = Get(spellSpecProgression, "m_Classes");
            try
            {
                for (int i = 0; i < assets.Length; i++)
                    if (existing[i] == null) { cache.AddCachedBlueprint(assets[i].AssetGuid, assets[i]); added.Add(assets[i]); }
                if (!previousClasses.Any(r => r?.Guid == Class.AssetGuid))
                    Set(root.Progression, "m_CharacterClasses", previousClasses.Concat(new[] { Ref<BlueprintCharacterClassReference>(Class) }).ToArray());
                T09CombatFeats.Append(new[] { basicFeats }, new[] { HalruaanAdeptFeat });
                AddClassToProgression(spellSpecProgression, Class);
            }
            catch
            {
                Set(root.Progression, "m_CharacterClasses", previousClasses);
                Set(basicFeats, "m_Features", basicBefore[0]);
                Set(basicFeats, "m_AllFeatures", basicBefore[1]);
                Set(spellSpecProgression, "m_Classes", specProgClassesBefore);
                foreach (var bp in added) cache.RemoveCachedBlueprint(bp.AssetGuid);
                throw;
            }

            // Attach specialization tracking to SpellSpecializationFirst & SpellSpecializationSelection entries.
            AttachSpecializationTrackers(spellSpecFirst, spellSpecSelection);

            Reconcile(cache);
        }

        private static void AddClassToProgression(BlueprintProgression progression, BlueprintCharacterClass cls)
        {
            if (progression == null || cls == null) return;
            var current = (BlueprintProgression.ClassWithLevel[])Get(progression, "m_Classes") ?? Array.Empty<BlueprintProgression.ClassWithLevel>();
            if (current.Any(c => c?.m_Class?.Guid == cls.AssetGuid)) return;
            Set(progression, "m_Classes", current.Concat(new[]
            {
                new BlueprintProgression.ClassWithLevel
                {
                    m_Class = Ref<BlueprintCharacterClassReference>(cls),
                    AdditionalLevel = 0
                }
            }).ToArray());
        }

        private static void AttachSpecializationTrackers(BlueprintParametrizedFeature spellSpecFirst, BlueprintFeatureSelection spellSpecSelection)
        {
            var targets = new List<BlueprintParametrizedFeature>();
            if (spellSpecFirst != null) targets.Add(spellSpecFirst);
            if (spellSpecSelection?.AllFeatures != null)
            {
                foreach (var feat in spellSpecSelection.AllFeatures.OfType<BlueprintParametrizedFeature>())
                    if (!targets.Contains(feat)) targets.Add(feat);
            }
            foreach (var pf in targets)
            {
                if (pf.ComponentsArray != null && pf.ComponentsArray.Any(c => c is HalruaanSpellSpecTrackerComponent)) continue;
                var list = (pf.ComponentsArray ?? Array.Empty<BlueprintComponent>()).ToList();
                list.Add(new HalruaanSpellSpecTrackerComponent { name = "HalruaanSpellSpecTracker" });
                pf.ComponentsArray = list.ToArray();
            }
        }

        private static BlueprintFeatureSelection BuildSpellbookSelection(
            PsychicAssets f,
            BlueprintCharacterClass wizard,
            BlueprintSpellbook wizardBook)
        {
            var req = new PrerequisiteClassSpellLevel
            {
                name = "HalruaanElderWizardSpellLevel4",
                Group = Prerequisite.GroupType.All,
                RequiredSpellLevel = 4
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
                "选择进阶本职业前已有的奥术施法职业。1–10 级每级哈鲁阿长老都会使该职业的{g|Encyclopedia:Caster_Level}施法者等级{/g}、每日法术位与可知法术如同提升 1 级该职业一般增长。"));
            var templateRefs = new[] { Ref<BlueprintFeatureReference>(wizardTemplate) };
            Set(selection, "m_AllFeatures", templateRefs);
            Set(selection, "m_Features", templateRefs);
            return selection;
        }

        private static void BuildKnownAdroitOptions(BlueprintsCache cache, PsychicAssets f)
        {
            foreach (var (magic, featId, fallbackName) in KnownNativeMetamagics)
            {
                var feat = cache.Load(BlueprintGuid.Parse(featId)) as BlueprintFeature;
                EnsureAdroitOption(cache, f, magic, feat, fallbackName);
            }
        }

        private static BlueprintFeature EnsureAdroitOption(BlueprintsCache cache, PsychicAssets f, Metamagic magic, BlueprintFeature sourceFeat, string fallbackName = null)
        {
            if (AdroitOptions.TryGetValue(magic, out var cached) && cached != null) return cached;
            int defaultCost;
            try { defaultCost = PsychicCompletionAmplifications01458.MetaCost(magic); }
            catch { return null; }
            if (defaultCost <= 0 || magic == Metamagic.Heighten || magic == Metamagic.CompletelyNormal) return null;

            string token = T("Adroit_" + magic);
            if (cache.Load(Id(token)) is BlueprintFeature existing)
            {
                AdroitOptions[magic] = existing;
                return existing;
            }

            string featName = !string.IsNullOrWhiteSpace(sourceFeat?.Name) ? sourceFeat.Name : (fallbackName ?? magic.ToString());
            string featDesc = !string.IsNullOrWhiteSpace(sourceFeat?.Description)
                ? sourceFeat.Description + "\n\n熟习施法：该超魔提升的法术环位降低 1 级（最低 1 级，可与精通超魔等叠加至 0 级）。"
                : $"熟习施法（{featName}）：该超魔提升的法术环位降低 1 级（最低 1 级，可与精通超魔等叠加至 0 级）。";

            var option = f.Feature(token, $"熟习施法：{featName}", featDesc,
                new HalruaanAdroitMetamagicComponent { name = "AdroitComp_" + magic, Metamagic = magic },
                new HalruaanKnowsMetamagicPrerequisite { name = "AdroitKnows_" + magic, Metamagic = magic, MetamagicName = featName });
            option.Ranks = 1;
            option.IsClassFeature = true;
            var noDup = new PrerequisiteNoFeature { name = "AdroitNoDup_" + magic, Group = Prerequisite.GroupType.All };
            Set(noDup, "m_Feature", Ref<BlueprintFeatureReference>(option));
            option.ComponentsArray = option.ComponentsArray.Concat(new BlueprintComponent[] { noDup }).ToArray();
            if (sourceFeat?.Icon != null) Set(option, "m_Icon", sourceFeat.Icon);
            PsychicRepairComponents.UniqueNames(option);
            option.OnEnable();
            if (cache.Load(option.AssetGuid) == null) cache.AddCachedBlueprint(option.AssetGuid, option);
            option = cache.Load(option.AssetGuid) as BlueprintFeature ?? option;
            AdroitOptions[magic] = option;
            return option;
        }

        internal static void Reconcile(BlueprintsCache cache)
        {
            if (cache == null || AdroitCastingSelection == null || Reconciling) return;
            Reconciling = true;
            try
            {
                var f = new PsychicAssets(cache);
                var snapshot = SublimeChord.Snapshot(cache);
                var stock = KnownNativeMetamagics
                    .Select(x => cache.Load(BlueprintGuid.Parse(x.FeatId)) as BlueprintFeature)
                    .Where(x => x != null);
                var allFeatures = stock.Concat(snapshot.OfType<BlueprintFeature>()).Distinct().ToArray();

                var options = new List<BlueprintFeature>();
                foreach (var feat in allFeatures.OrderBy(v => v.AssetGuid.ToString(), StringComparer.Ordinal))
                {
                    var comps = feat.GetComponents<AddMetamagicFeat>().ToArray();
                    if (comps.Length != 1) continue;
                    var flag = comps[0].Metamagic;
                    uint bit = unchecked((uint)(int)flag);
                    if (bit == 0 || (bit & (bit - 1)) != 0) continue;
                    var opt = EnsureAdroitOption(cache, f, flag, feat);
                    if (opt != null) options.Add(opt);
                }

                T09CombatFeats.Append(new[] { AdroitCastingSelection }, options.ToArray());
                MetamagicOptionsDirty = false;
                LastSnapshotCount = snapshot.Length;
            }
            catch (Exception e)
            {
                ModEntry.LogSpellDiagnostic("Halruaan Elder reconcile skipped: " + e.Message);
            }
            finally
            {
                Reconciling = false;
            }
        }

        internal static bool HasFavoriteMetamagic(UnitDescriptor unit, Metamagic metamagic)
        {
            var features = unit?.Unit?.State?.Features;
            if (features == null) return false;
            return (metamagic == Metamagic.Empower && (bool)features.FavoriteMetamagicEmpower)
                || (metamagic == Metamagic.Maximize && (bool)features.FavoriteMetamagicMaximize)
                || (metamagic == Metamagic.Quicken && (bool)features.FavoriteMetamagicQuicken)
                || (metamagic == Metamagic.Reach && (bool)features.FavoriteMetamagicReach)
                || (metamagic == Metamagic.Extend && (bool)features.FavoriteMetamagicExtend)
                || (metamagic == Metamagic.Selective && (bool)features.FavoriteMetamagicSelective)
                || (metamagic == Metamagic.Bolstered && (bool)features.FavoriteMetamagicBolstered)
                || (metamagic == Metamagic.Persistent && (bool)features.FavoriteMetamagicPersistent)
                || (metamagic == Metamagic.Piercing && (bool)features.FavoriteMetamagicPiercing)
                || (metamagic == Metamagic.Intensified && (bool)features.FavoriteMetamagicIntensified);
        }

        internal static bool HasAdroitCasting(UnitDescriptor unit, Metamagic metamagic)
        {
            if (unit == null) return false;
            foreach (var fact in unit.Progression.Features.Enumerable)
            {
                if (fact == null || fact.IsDisposed) continue;
                var comp = fact.Blueprint?.GetComponent<HalruaanAdroitMetamagicComponent>();
                if (comp != null && comp.Metamagic == metamagic) return true;
            }
            return false;
        }

        // Adroit Casting reduces the spell-level increase by 1 (min 1 on its own, or 0 when stacked with Favorite Metamagic etc.).
        // Since vanilla applies Favorite Metamagic first (clamped to >=0), rawCost >= 2 guarantees >=1 after Favorite Metamagic,
        // so Adroit Casting saves 1 level when rawCost >= 2 and HasAdroitCasting(unit, metamagic).
        internal static int AdroitSaving(UnitDescriptor unit, Metamagic metamagic)
        {
            if (unit == null || !HasAdroitCasting(unit, metamagic)) return 0;
            int rawCost;
            try { rawCost = PsychicCompletionAmplifications01458.MetaCost(metamagic); }
            catch { return 0; }
            return rawCost >= 2 ? 1 : 0;
        }

        internal static bool IsGreaterConverted(AbilityData ability)
            => ability != null && GreaterConvertedMarker.TryGetValue(ability, out _);

        internal static void MarkGreaterConverted(AbilityData ability)
        {
            if (ability != null && !GreaterConvertedMarker.TryGetValue(ability, out _))
                GreaterConvertedMarker.Add(ability, ability);
        }

        [HarmonyPatch(typeof(BlueprintsCache), nameof(BlueprintsCache.AddCachedBlueprint))]
        private static class MetamagicAddedPatch
        {
            private static void Postfix(SimpleBlueprint __1)
            {
                if (__1 is BlueprintFeature f && f.GetComponent<AddMetamagicFeat>() != null)
                    MetamagicOptionsDirty = true;
            }
        }

        [HarmonyPatch(typeof(BlueprintFeatureSelection), "get_AllFeatures")]
        private static class SelectionAllRefreshPatch
        {
            private static void Prefix(BlueprintFeatureSelection __instance)
            {
                if (Cache == null || Reconciling || __instance != AdroitCastingSelection) return;
                if (!MetamagicOptionsDirty && LastSnapshotCount == SublimeChord.Snapshot(Cache).Length) return;
                Reconcile(Cache);
            }
        }

        // 1. Adroit Casting cost reduction in RuleApplyMetamagic.OnTrigger
        [HarmonyPatch(typeof(RuleApplyMetamagic), nameof(RuleApplyMetamagic.OnTrigger))]
        private static class AdroitApplyMetamagicPatch
        {
            private static void Prefix(RuleApplyMetamagic __instance)
            {
                if (__instance?.Spellbook?.Owner == null || __instance.AppliedMetamagics == null) return;
                var owner = __instance.Spellbook.Owner;
                int totalSaving = 0;
                for (int i = 0; i < __instance.AppliedMetamagics.Count; i++)
                    totalSaving += AdroitSaving(owner, __instance.AppliedMetamagics[i]);
                if (totalSaving > 0)
                    __instance.ReduceCost(totalSaving);
            }
        }

        // 2. Adroit Casting UI cost display in SpellbookMetamagicSelectorVM.GetCost
        [HarmonyPatch(typeof(SpellbookMetamagicSelectorVM), "GetCost")]
        private static class AdroitMixerGetCostPatch
        {
            private static readonly AccessTools.FieldRef<SpellbookMetamagicSelectorVM, object> UnitRef =
                AccessTools.FieldRefAccess<SpellbookMetamagicSelectorVM, object>("m_Unit");

            private static void Postfix(SpellbookMetamagicSelectorVM __instance, Metamagic metamagic, ref int __result)
            {
                if (__instance == null) return;
                var prop = UnitRef(__instance) as UniRx.IReactiveProperty<UnitDescriptor>;
                var unit = prop?.Value;
                if (unit == null) return;
                int saving = AdroitSaving(unit, metamagic);
                if (saving > 0)
                    __result = Math.Max(0, __result - saving);
            }
        }

        // 3. Adroit Casting selection eligibility in RuleCollectMetamagic.AddMetamagic (when reduced cost fits <= 10)
        [HarmonyPatch(typeof(RuleCollectMetamagic), nameof(RuleCollectMetamagic.AddMetamagic))]
        private static class AdroitCollectMetamagicPatch
        {
            private static readonly AccessTools.FieldRef<RuleCollectMetamagic, int> SpellLevelRef =
                AccessTools.FieldRefAccess<RuleCollectMetamagic, int>("m_SpellLevel");

            private static void Postfix(RuleCollectMetamagic __instance, Feature metamagicFeature)
            {
                if (__instance?.Spell == null || metamagicFeature == null) return;
                if (__instance.SpellMetamagics.Contains(metamagicFeature)) return;
                var comp = metamagicFeature.GetComponent<AddMetamagicFeat>();
                if (comp == null) return;
                var magic = comp.Metamagic;
                if ((__instance.Spell.AvailableMetamagic & magic) != magic) return;
                int spellLevel = SpellLevelRef(__instance);
                if (spellLevel < 0 || spellLevel >= 10) return;

                var owner = __instance.Spellbook?.Owner;
                int saving = AdroitSaving(owner, magic) + (HasFavoriteMetamagic(owner, magic) ? 1 : 0);
                if (saving <= 0) return;
                int rawCost;
                try { rawCost = PsychicCompletionAmplifications01458.MetaCost(magic); }
                catch { return; }
                int minAllowed = HasFavoriteMetamagic(owner, magic) ? 0 : 1;
                int effectiveCost = Math.Max(minAllowed, rawCost - saving);
                if (spellLevel + effectiveCost <= 10)
                    __instance.SpellMetamagics.Add(metamagicFeature);
            }
        }

        // 4. Greater Spell Specialization conversions in AbilityData.GetConversions
        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.GetConversions))]
        private static class GreaterSpellSpecConversionsPatch
        {
            private static void Postfix(AbilityData __instance, ref IEnumerable<AbilityData> __result)
            {
                if (__instance == null || __instance.SourceItem != null) return;
                var caster = __instance.Caster;
                if (caster == null || __instance.Spellbook == null) return;
                var part = caster.Unit?.Get<UnitPartHalruaanSpellSpecialization>();
                if (part == null || !part.IsGreater() || part.HasEntry(__instance)) return;

                var list = (__result ?? Enumerable.Empty<AbilityData>()).ToList();
                var conversions = part.GenerateConversions(__instance);
                if (conversions.Count == 0) return;

                foreach (var conv in conversions)
                {
                    if (conv.Blueprint == null || conv.Spellbook == null) continue;
                    var abilityVariants = conv.Blueprint.GetComponent<AbilityVariants>();
                    if (abilityVariants != null && abilityVariants.Variants.Any())
                    {
                        foreach (var variant in abilityVariants.Variants)
                        {
                            if (variant == null) continue;
                            var data = new AbilityData(variant, conv.Spellbook, conv.SpellLevel)
                            {
                                DecorationBorderNumber = conv.DecorationBorderNumber,
                                DecorationColorNumber = conv.DecorationColorNumber,
                                MetamagicData = conv.MetamagicData?.Clone(),
                                ConvertedFrom = __instance
                            };
                            MarkGreaterConverted(data);
                            AddAbilityUnique(list, data);
                        }
                    }
                    else
                    {
                        var data = new AbilityData(conv.Blueprint, conv.Spellbook, conv.SpellLevel)
                        {
                            DecorationBorderNumber = conv.DecorationBorderNumber,
                            DecorationColorNumber = conv.DecorationColorNumber,
                            MetamagicData = conv.MetamagicData?.Clone(),
                            ConvertedFrom = __instance
                        };
                        MarkGreaterConverted(data);
                        AddAbilityUnique(list, data);
                    }
                }
                __result = list;
            }

            private static void AddAbilityUnique(List<AbilityData> result, AbilityData ability)
            {
                if (ability == null) return;
                for (int i = 0; i < result.Count; i++)
                {
                    if (ability.Equals(result[i])) return;
                }
                result.Add(ability);
            }
        }

        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.CanBeConvertedTo))]
        private static class GreaterSpellSpecCanBeConvertedPatch
        {
            private static void Postfix(AbilityData __instance, BlueprintAbility otherSpell, ref bool __result)
            {
                if (__result || __instance == null || otherSpell == null) return;
                var part = __instance.Caster?.Unit?.Get<UnitPartHalruaanSpellSpecialization>();
                if (part == null || !part.IsGreater()) return;
                var root = otherSpell.Parent ?? otherSpell;
                if (part.HasSpellBlueprint(otherSpell) || part.HasSpellBlueprint(root))
                    __result = true;
            }
        }

        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.RequireFullRoundAction), MethodType.Getter)]
        private static class GreaterSpellSpecFullRoundPatch
        {
            private static void Postfix(AbilityData __instance, ref bool __result)
            {
                if (!IsGreaterConverted(__instance)) return;
                __result = __instance.MetamagicData != null
                    && __instance.MetamagicData.NotEmpty
                    && !__instance.MetamagicData.Has(Metamagic.Quicken);
            }
        }
    }

    [TypeId("c8a1f2084d9a4c1b8e21a00100000001")]
    public sealed class HalruaanSpellFocusPrerequisite : Prerequisite
    {
        private static readonly BlueprintGuid SpellFocusGuid = BlueprintGuid.Parse(HalruaanElder.SpellFocusId);

        protected override bool CheckInternal(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            if (unit == null) return false;
            foreach (var f in unit.Progression.Features.Enumerable)
            {
                if (f != null && !f.IsDisposed && f.Blueprint?.AssetGuid == SpellFocusGuid)
                    return true;
            }
            return false;
        }

        protected override string GetUITextInternal(UnitDescriptor unit) => "法术专攻";
    }

    [TypeId("c8a1f2084d9a4c1b8e21a00100000002")]
    public sealed class HalruaanMetamagicCountPrerequisite : Prerequisite
    {
        public int RequiredCount = 2;

        protected override bool CheckInternal(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            if (unit == null) return false;
            var seen = new HashSet<Metamagic>();
            foreach (var f in unit.Progression.Features.Enumerable)
            {
                if (f == null || f.IsDisposed) continue;
                var add = f.Blueprint?.GetComponent<AddMetamagicFeat>();
                if (add != null && add.Metamagic != 0)
                    seen.Add(add.Metamagic);
            }
            return seen.Count >= RequiredCount;
        }

        protected override string GetUITextInternal(UnitDescriptor unit) => $"任意 {RequiredCount} 项超魔专长";
    }

    [TypeId("c8a1f2084d9a4c1b8e21a00100000003")]
    public sealed class HalruaanKnowsMetamagicPrerequisite : Prerequisite
    {
        public Metamagic Metamagic;
        public string MetamagicName;

        protected override bool CheckInternal(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
            => UltimateMagus.KnowsMetamagic(unit, Metamagic);

        protected override string GetUITextInternal(UnitDescriptor unit) => $"已掌握超魔专长：{MetamagicName ?? Metamagic.ToString()}";
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("c8a1f2084d9a4c1b8e21a00100000004")]
    public sealed class HalruaanAdroitMetamagicComponent : UnitFactComponentDelegate
    {
        public Metamagic Metamagic;
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("c8a1f2084d9a4c1b8e21a00100000005")]
    public sealed class HalruaanGreaterSpellSpecComponent : UnitFactComponentDelegate
    {
        protected override void OnTurnOn()
        {
            Owner?.Ensure<UnitPartHalruaanSpellSpecialization>()?.EnableGreater(Fact);
        }

        protected override void OnTurnOff()
        {
            Owner?.Get<UnitPartHalruaanSpellSpecialization>()?.DisableGreater(Fact);
        }

        protected override void OnActivate() => OnTurnOn();
        protected override void OnDeactivate() => OnTurnOff();
    }

    [AllowedOn(typeof(BlueprintParametrizedFeature), false)]
    [TypeId("c8a1f2084d9a4c1b8e21a00100000006")]
    public sealed class HalruaanSpellSpecTrackerComponent : UnitFactComponentDelegate
    {
        protected override void OnTurnOn()
        {
            if (Owner == null || !(Fact is Feature feature) || !(feature.Param?.Blueprint is BlueprintAbility spell)) return;
            Owner.Ensure<UnitPartHalruaanSpellSpecialization>()?.AddEntry(
                PsychicAssets.Ref<BlueprintAbilityReference>(spell), Fact);
        }

        protected override void OnTurnOff()
        {
            Owner?.Get<UnitPartHalruaanSpellSpecialization>()?.RemoveEntry(Fact);
        }

        protected override void OnActivate() => OnTurnOn();
        protected override void OnDeactivate() => OnTurnOff();
    }

    public sealed class UnitPartHalruaanSpellSpecialization : OldStyleUnitPart
    {
        private sealed class SpellEntry
        {
            public BlueprintAbilityReference Spell;
            public EntityFact Source;
        }

        private sealed class GreaterEntry
        {
            public EntityFact Source;
        }

        private readonly List<SpellEntry> Spells = new List<SpellEntry>();
        private readonly List<GreaterEntry> Greater = new List<GreaterEntry>();

        public void AddEntry(BlueprintAbilityReference spell, EntityFact source)
        {
            if (spell == null || source == null) return;
            Spells.RemoveAll(e => e.Source == source);
            Spells.Add(new SpellEntry { Spell = spell, Source = source });
        }

        public void RemoveEntry(EntityFact source)
        {
            Spells.RemoveAll(e => e.Source == source);
            TryRemove();
        }

        public void EnableGreater(EntityFact source)
        {
            if (source == null) return;
            Greater.RemoveAll(e => e.Source == source);
            Greater.Add(new GreaterEntry { Source = source });
        }

        public void DisableGreater(EntityFact source)
        {
            Greater.RemoveAll(e => e.Source == source);
            TryRemove();
        }

        private void TryRemove()
        {
            if (!Spells.Any() && !Greater.Any()) RemoveSelf();
        }

        public bool IsGreater() => Greater.Any();

        public bool HasEntry(AbilityData spell)
            => spell?.Blueprint != null && Spells.Any(e => e.Spell != null && e.Spell.Guid == spell.Blueprint.AssetGuid);

        public bool HasSpellBlueprint(BlueprintAbility bp)
            => bp != null && Spells.Any(e => e.Spell != null && e.Spell.Guid == bp.AssetGuid);

        public List<AbilityData> GenerateConversions(AbilityData spell)
        {
            var result = new List<AbilityData>();
            var spellbook = spell?.Spellbook;
            if (spellbook == null) return result;
            int targetSpellLevel = spell.SpellLevel;
            if (targetSpellLevel <= 0) return result;

            foreach (var entry in Spells)
            {
                var targetSpell = entry.Spell?.Get();
                if (targetSpell == null) continue;
                var candidates = spellbook.GetKnownSpells(targetSpell).ToList();
                candidates.AddRange(spellbook.GetCustomSpells(targetSpell));

                foreach (var candidate in candidates)
                {
                    if (candidate == null || candidate.Blueprint == null) continue;
                    if (candidate.SpellLevel <= targetSpellLevel && !candidate.Blueprint.HasVariants)
                        result.Add(candidate);
                }
            }
            return result;
        }
    }
}
