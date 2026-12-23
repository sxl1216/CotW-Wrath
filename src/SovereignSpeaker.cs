// Sovereign Speaker (天命诉者), Sovereign Host (天命诸神), and Worldly Focus (自然法器) — original Wrath content.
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
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Alignments;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.FactLogic;
using static CallOfTheWild.Wrath.Prototype.PsychicAssets;

namespace CallOfTheWild.Wrath.Prototype
{
    internal static class SovereignSpeaker
    {
        internal const string ModuleName = "Sovereign Speaker";

        internal const string ClericClassId = "67819271767a9dd4fbfd4ae700befea0";
        internal const string InquisitorClassId = "f1a70d9e1b0b41e49874e1fa9052a1ce";
        internal const string WarpriestClassId = "30b5e47d47a0e37438cc5a80c96cfb99";
        internal const string ClericSpellbookId = "4673d19a0cf2fab4f885cc4d1353da33";
        internal const string PaladinSpellbookId = "673d39f7da699aa408cdda6282e7dcc0";
        internal const string InquisitorSpellbookId = "57fab75111f377248810ece84193a5a5";
        internal const string AlignmentIgnoreFactId = "24e78475f0a243e1a810452d14d0a1bd";
        internal const string WizardClassId = "ba34257984f4c41408ce1dc2004e342e";
        internal const string RootId = "2d77316c72b9ed44f888ceefc2a131f6";

        internal const string DeitySelectionId = "59e7a76987fe3b547b9cce045f4db3e4";
        internal const string PaladinDeitySelectionId = "a7c8b73528d34c2479b4bd638503da1d";
        internal const string CavalierStarDeitySelectionId = "e8adb8d6bef3ae540bd03e0f43e81925";
        internal const string SarenraeFeatureId = "c1c4f7f64842e7e48849e5e67be11a1b";
        internal const string ChannelPositiveAllowedId = "8c769102f3996684fb6e09a2c4e7e5b9";
        internal const string BasicFeatsId = "247a4068296e8be42890143f451b4b45";
        internal const string DomainsSelectionId = "48525e5da45c9c243a343fc6545dbdb9";
        internal const string MysticTheurgeClericProgressionId = "8bac42667e6f67047acbcbd668cf2029";
        internal const string MysticTheurgeClericLevelUpId = "d4ec3d89122b3764f88edc65c4618923";

        // Base 24 domains for Sovereign Host
        private static readonly string[] SovereignHostDomainAllowedIds =
        {
            "882521af8012fc749930b03dc18a69de", // Good
            "092714336606cfc45a37d2ab39fabfa8", // Law
            "c87004460f3328c408d22c5ead05291f", // Community
            "0e03c2a03222b0b42acf96096b286327", // Plant
            "9dfdfd4904e98fa48b80c8f63ec2cf11", // Weather
            "443d44b3e0ea84046a9bf304c82a0425", // Knowledge
            "08a5686378a87b64399d329ba4ef71b8", // Magic
            "77637f81d6aa33b4f82873d7934e8c4b", // Rune
            "9f05f9da2ea5ae44eac47d407a0000e5", // Animal
            "6e5f4ff5a7010754ca78708ce1a9b233", // Air
            "5ca99a6ae118feb449dbbd165a8fe7c4", // Earth
            "e28412c548ff21a49ac5b8b792b0aa9b", // Sun
            "3795653d6d3b291418164b27be88cb43", // War
            "2418251fa9c8ada4bbfbaaf5c90ac200", // Glory
            "8c7d778bc39fec642befc1435b00f613", // Chaos
            "801ca88338451a546bca2ee59da87c53", // Liberation
            "58d2867520de17247ac6988a31f9e397", // Strength
            "f1ceba79ee123cc479cece27bc994ff2", // Charm
            "c008853fe044bd442ae8bd22260592b7", // Travel
            "eaa368e08628a8641b16cd41cbd2cb33", // Trickery
            "73ae164c388990c43ade94cfe8ed5755", // Healing
            "d4e192475bb1a1045859c7664addd461", // Luck
            "8d4e9731082008640b28417f577f5f31", // Fire
            "9656b1c7214180f4b9a6ab56f83b92fb", // Artifice
        };

        // ExpandedContent optional 4 subdomains: Growth, Arcane, Revelation, Fur
        private static readonly string[] ExpandedContentDomainAllowedIds =
        {
            "9cb80134-06d7-49be-9504-e081ef3f0c09", // Growth
            "7b039ded-3217-406d-b402-ff777ef8f497", // Arcane
            "49cf064c-f084-49e4-bb36-1012e7cabc21", // Revelation
            "89617919-c3e6-4a03-9319-8da220426c1e", // Fur
        };

        private static readonly WeaponCategory[] FavoredWeapons =
        {
            WeaponCategory.Battleaxe,
            WeaponCategory.Fauchard,
            WeaponCategory.HeavyMace,
            WeaponCategory.Longsword,
            WeaponCategory.Flail, // Morningstar substitute
            WeaponCategory.Quarterstaff,
            WeaponCategory.Sickle,
            WeaponCategory.Spear,
            WeaponCategory.Warhammer
        };

        private const string SovereignHostDescription =
            "阵营：中立善良\n" +
            "天命诸神允许信徒将他们作为一个单独神圣实体进行信仰。\n" +
            "神职：文明，创造，成长，财富，社区，正义。\n" +
            "领域：善良、守序、联盟、植物、天气、知识、魔法、符文、动物、空气、大地、太阳、战争、荣耀、混乱、解放、力量、魅惑、旅行、诡计、医疗、幸运、火焰、工匠；" +
            "子域（安装 ExpandedContent 时可用）：生长、奥秘、启示、毛兽；裁决域：追猎。\n" +
            "偏好武器：战斧、斩矛、重型硬头槌、长剑、链枷（代钉头槌）、木棍、镰刀、矛、战锤。";

        private const string WorldlyFocusDescription =
            "你对无所不在的神祇拥有强力的信仰，这使你能够借由四周环境来引导你的法术，而不是借由圣徽来引导。\n" +
            "先决条件：信仰天命诸神。\n" +
            "效果：你施放神术时进行的{g|Encyclopedia:Concentration}专注检定{/g}获得+4加值。";

        private const string ClassDescription =
            "虽然信仰单一的神祇让你获得独特的力量，但全心信仰整个天命诸神神系能带来更多特殊能力。这些人就是天命诉者，被认为是信徒中最虔诚的人。" +
            "在天命诉者中牧师占了压倒性的数量，因为只有他们具有必要的进阶条件。某些导师也能坚持至成为天命诉者，并获得强力的信仰。" +
            "其它的宗教人物也能借由兼职来成为天命诉者（例如圣武士），因为他们本身的职业能力缺少进阶此职业的方法。";

        private const string ClassShortDescription =
            "全心信仰天命诸神神系，获得海量额外领域与额外领域法术位的神术进阶职业。";

        private const string WeaponProficiencyDescription =
            "天命诉者擅长所有天命诸神的偏好武器：战斧、斩矛、重型硬头槌、长剑、链枷（代钉头槌）、木棍、镰刀、矛与战锤。";

        private const string BonusDomainDescription =
            "每当你在天命诉者上升级时，你获得一个由天命诸神所给予的额外领域。当你本身的阵营不符合时，你无法选择阵营领域。" +
            "在判断天命诉者获得的领域能力以及效果时，将你的天命诉者等级视同为牧师等级（并与牧师等级叠加）。" +
            "对于非牧师的神术施法职业，所选领域的领域法术列表会直接加入其已选的神术法术书中。";

        private const string ExtraDomainSlot3Description =
            "从3级开始，如果你拥有领域法术位，你获得1个额外的3级领域法术位，可以用来准备符合环级的领域法术。";

        private const string ExtraDomainSlot6Description =
            "从6级开始，如果你拥有领域法术位，你获得1个额外的5级领域法术位，可以用来准备符合环级的领域法术。";

        private const string ExtraDomainSlot9Description =
            "从9级开始，如果你拥有领域法术位，你获得1个额外的7级领域法术位，可以用来准备符合环级的领域法术。";

        internal static string T(string token) => "SovereignSpeaker" + token;

        internal static BlueprintCharacterClass Class { get; private set; }
        private static BlueprintFeature SovereignHostDeity;
        private static BlueprintFeatureSelection DomainSelection;
        private static BlueprintFeature Slot3Feature;
        private static BlueprintFeature Slot6Feature;
        private static BlueprintFeature Slot9Feature;
        private static BlueprintsCache Cache;
        private static readonly HashSet<BlueprintGuid> AdaptedDomains = new HashSet<BlueprintGuid>();

        private static TN Native<TN>(BlueprintsCache cache, string id) where TN : SimpleBlueprint
            => cache.Load(BlueprintGuid.Parse(id)) as TN
               ?? throw new InvalidOperationException("Sovereign Speaker native dependency missing: " + id);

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
                SovereignHostDeity = cache.Load(Id("SovereignHostDeity")) as BlueprintFeature;
                DomainSelection = cache.Load(Id(T("DomainSelection"))) as BlueprintFeatureSelection;
                Slot3Feature = cache.Load(Id(T("ExtraDomainSlot3"))) as BlueprintFeature;
                Slot6Feature = cache.Load(Id(T("ExtraDomainSlot6"))) as BlueprintFeature;
                Slot9Feature = cache.Load(Id(T("ExtraDomainSlot9"))) as BlueprintFeature;
                Reconcile(cache);
                return;
            }

            var f = new PsychicAssets(cache);
            var cleric = Native<BlueprintCharacterClass>(cache, ClericClassId);
            var inquisitor = Native<BlueprintCharacterClass>(cache, InquisitorClassId);
            var warpriest = Native<BlueprintCharacterClass>(cache, WarpriestClassId);
            var clericBook = Native<BlueprintSpellbook>(cache, ClericSpellbookId);
            var wizard = Native<BlueprintCharacterClass>(cache, WizardClassId);
            var root = Native<BlueprintRoot>(cache, RootId);
            var sarenrae = Native<BlueprintFeature>(cache, SarenraeFeatureId);
            var channelPositive = Native<BlueprintFeature>(cache, ChannelPositiveAllowedId);
            var domainsSource = Native<BlueprintFeatureSelection>(cache, DomainsSelectionId);

            if (root.Progression == null)
                throw new InvalidOperationException("Sovereign Speaker native root progression missing.");

            // 1. Sovereign Host deity feature + favored weapon feature
            var favoredWeaponFeat = f.Feature("SovereignHostFavoredWeapon", "天命诸神偏好武器擅长", WeaponProficiencyDescription,
                new AddProficiencies { name = "SovereignHostProficiencies", WeaponProficiencies = FavoredWeapons });
            favoredWeaponFeat.IsClassFeature = true;
            favoredWeaponFeat.HideInUI = true;

            var forbid = new ForbidSpellbookOnAlignmentDeviation
            {
                name = "SovereignHostForbidAlignment",
                Alignment = AlignmentMaskType.Good | AlignmentMaskType.TrueNeutral
            };
            Set(forbid, "m_Spellbooks", new[]
            {
                Ref<BlueprintSpellbookReference>(Native<BlueprintSpellbook>(cache, PaladinSpellbookId)),
                Ref<BlueprintSpellbookReference>(clericBook),
                Ref<BlueprintSpellbookReference>(Native<BlueprintSpellbook>(cache, InquisitorSpellbookId))
            });
            Set(forbid, "m_IgnoreFact", Ref<BlueprintUnitFactReference>(Native<BlueprintUnitFact>(cache, AlignmentIgnoreFactId)));

            var grantFavored = new AddFeatureOnClassLevel
            {
                name = "SovereignHostGrantFavoredWeapon",
                Level = 1
            };
            Set(grantFavored, "m_Class", Ref<BlueprintCharacterClassReference>(cleric));
            Set(grantFavored, "m_AdditionalClasses", new[]
            {
                Ref<BlueprintCharacterClassReference>(inquisitor),
                Ref<BlueprintCharacterClassReference>(warpriest)
            });
            Set(grantFavored, "m_Feature", Ref<BlueprintFeatureReference>(favoredWeaponFeat));

            var allowedFacts = new List<BlueprintUnitFact> { channelPositive };
            foreach (var id in SovereignHostDomainAllowedIds)
                allowedFacts.Add(Native<BlueprintFeature>(cache, id));
            foreach (var id in ExpandedContentDomainAllowedIds)
                if (cache.Load(BlueprintGuid.Parse(id)) is BlueprintFeature ecDomain)
                    allowedFacts.Add(ecDomain);

            SovereignHostDeity = f.Feature("SovereignHostDeity", "天命诸神", SovereignHostDescription,
                new PrerequisiteAlignment
                {
                    name = "SovereignHostAlignment",
                    Group = Prerequisite.GroupType.All,
                    Alignment = AlignmentMaskType.Good | AlignmentMaskType.TrueNeutral,
                    IngorePrerequisiteCheck = true
                },
                forbid,
                grantFavored,
                Facts(allowedFacts.ToArray()));
            SovereignHostDeity.Groups = new[] { FeatureGroup.Deities };
            SovereignHostDeity.Ranks = 1;
            if (sarenrae.Icon != null) Set(SovereignHostDeity, "m_Icon", sarenrae.Icon);

            // 2. Worldly Focus feat
            var needDeityForFeat = new PrerequisiteFeature { name = "WorldlyFocusRequiresSovereignHost", Group = Prerequisite.GroupType.All };
            Set(needDeityForFeat, "m_Feature", Ref<BlueprintFeatureReference>(SovereignHostDeity));
            var worldlyFocus = f.Feature("WorldlyFocusFeat", "自然法器", WorldlyFocusDescription,
                needDeityForFeat,
                new WorldlyFocusConcentration { name = "WorldlyFocusConcentrationBonus" });
            worldlyFocus.Groups = new[] { FeatureGroup.Feat };
            worldlyFocus.Ranks = 1;

            // 3. Sovereign Speaker class
            var needFocus = new PrerequisiteFeature { name = "SovereignSpeakerRequiresWorldlyFocus", Group = Prerequisite.GroupType.All };
            Set(needFocus, "m_Feature", Ref<BlueprintFeatureReference>(worldlyFocus));
            var needHost = new PrerequisiteFeature { name = "SovereignSpeakerRequiresSovereignHost", Group = Prerequisite.GroupType.All };
            Set(needHost, "m_Feature", Ref<BlueprintFeatureReference>(SovereignHostDeity));

            Class = f.Add(new BlueprintCharacterClass
            {
                LocalizedName = Text(T("Class"), "name", "天命诉者"),
                LocalizedDescription = Text(T("Class"), "description", ClassDescription),
                LocalizedDescriptionShort = Text(T("Class"), "short", ClassShortDescription),
                SkillPoints = 2,
                PrestigeClass = true,
                HideInUI = false,
                ClassSkills = new[]
                {
                    StatType.SkillKnowledgeArcana,
                    StatType.SkillKnowledgeWorld,
                    StatType.SkillLoreNature,
                    StatType.SkillLoreReligion,
                    StatType.SkillPersuasion
                },
                IsArcaneCaster = false,
                IsDivineCaster = true,
                RecommendedAttributes = new[] { StatType.Wisdom, StatType.Charisma },
                NotRecommendedAttributes = Array.Empty<StatType>(),
                PrimaryColor = cleric.PrimaryColor,
                SecondaryColor = cleric.SecondaryColor,
                StartingGold = cleric.StartingGold,
                MaleEquipmentEntities = cleric.MaleEquipmentEntities,
                FemaleEquipmentEntities = cleric.FemaleEquipmentEntities,
                ComponentsArray = new BlueprintComponent[]
                {
                    new PrerequisiteStatValue { Stat = StatType.SkillLoreReligion, Value = 5 },
                    needFocus,
                    new PrerequisiteCasterTypeSpellLevel { IsArcane = false, RequiredSpellLevel = 1 },
                    needHost,
                    new SovereignSpeakerDomainPrerequisite { name = "SovereignSpeakerRequiresDomain" },
                    new SkipLevelsForSpellProgression { Levels = new[] { 1, 6 } }
                }
            }, T("ClassAsset"), "", "");

            Set(Class, "HitDie", Get(cleric, "HitDie"));                        // d8
            Set(Class, "m_BaseAttackBonus", Get(cleric, "m_BaseAttackBonus"));   // BABMedium (+0..+6)
            Set(Class, "m_FortitudeSave", Get(wizard, "m_FortitudeSave"));       // SavesLow (+0..+3)
            Set(Class, "m_ReflexSave", Get(wizard, "m_ReflexSave"));             // SavesLow (+0..+3)
            Set(Class, "m_WillSave", Get(cleric, "m_WillSave"));                 // SavesHigh (+2..+6)
            foreach (var field in new[] { "m_StartingItems", "m_EquipmentEntities", "m_Difficulty" })
                Set(Class, field, Get(cleric, field));
            Set(Class, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());

            var weaponProf = f.Feature(T("WeaponProficiency"), "天命诉者武器擅长", WeaponProficiencyDescription,
                new AddProficiencies { name = "SovereignSpeakerWeaponProficiencies", WeaponProficiencies = FavoredWeapons });
            weaponProf.IsClassFeature = true;

            var spellbookSelection = BuildSpellbookSelection(f, cleric, clericBook);

            DomainSelection = f.Clone(domainsSource, T("DomainSelection"), "额外领域", BonusDomainDescription);
            DomainSelection.Ranks = 9;
            DomainSelection.Obligatory = true;
            DomainSelection.IsClassFeature = true;
            DomainSelection.Group = FeatureGroup.Domain;
            DomainSelection.ComponentsArray = Array.Empty<BlueprintComponent>();
            var domainRefs = ((BlueprintFeatureReference[])Get(domainsSource, "m_AllFeatures") ?? Array.Empty<BlueprintFeatureReference>()).ToArray();
            Set(DomainSelection, "m_AllFeatures", domainRefs);
            Set(DomainSelection, "m_Features", domainRefs);

            var domainSpellSync = f.Feature(T("DomainSpellSync"), "额外领域", BonusDomainDescription,
                new ContemplativeDomainSpellSync
                {
                    name = "SovereignSpeakerDomainSpellSyncRule",
                    ContemplativeClass = Ref<BlueprintCharacterClassReference>(Class),
                    ClericClass = Ref<BlueprintCharacterClassReference>(cleric)
                });
            domainSpellSync.IsClassFeature = true;
            domainSpellSync.HideInUI = true;
            domainSpellSync.HideInCharacterSheetAndLevelUp = true;

            Slot3Feature = f.Feature(T("ExtraDomainSlot3"), "额外领域法术位（3环）", ExtraDomainSlot3Description,
                new SovereignSpeakerSlotRefresh { name = "SovereignSpeakerSlotRefresh3" });
            Slot3Feature.IsClassFeature = true;
            if (domainsSource.Icon != null) Set(Slot3Feature, "m_Icon", domainsSource.Icon);

            Slot6Feature = f.Feature(T("ExtraDomainSlot6"), "额外领域法术位（5环）", ExtraDomainSlot6Description,
                new SovereignSpeakerSlotRefresh { name = "SovereignSpeakerSlotRefresh6" });
            Slot6Feature.IsClassFeature = true;
            if (domainsSource.Icon != null) Set(Slot6Feature, "m_Icon", domainsSource.Icon);

            Slot9Feature = f.Feature(T("ExtraDomainSlot9"), "额外领域法术位（7环）", ExtraDomainSlot9Description,
                new SovereignSpeakerSlotRefresh { name = "SovereignSpeakerSlotRefresh9" });
            Slot9Feature.IsClassFeature = true;
            if (domainsSource.Icon != null) Set(Slot9Feature, "m_Icon", domainsSource.Icon);

            var entries = Enumerable.Range(1, 9).Select(level =>
            {
                var grant = new List<BlueprintFeatureBase> { DomainSelection };
                if (level == 1)
                {
                    grant.Add(weaponProf);
                    grant.Add(spellbookSelection);
                    grant.Add(domainSpellSync);
                }
                if (level == 3) grant.Add(Slot3Feature);
                if (level == 6) grant.Add(Slot6Feature);
                if (level == 9) grant.Add(Slot9Feature);
                return Entry(level, grant.ToArray());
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
                Ref<BlueprintFeatureBaseReference>(weaponProf),
                Ref<BlueprintFeatureBaseReference>(spellbookSelection),
                Ref<BlueprintFeatureBaseReference>(DomainSelection)
            });
            Set(Class, "m_Progression", Ref<BlueprintProgressionReference>(progression));

            var assets = f.Assets.Values.ToArray();
            f.Enable();
            var existing = assets.Select(bp => cache.Load(bp.AssetGuid)).ToArray();
            for (int i = 0; i < assets.Length; i++)
                if (existing[i] != null && existing[i].GetType() != assets[i].GetType())
                    throw new InvalidOperationException("Sovereign Speaker GUID belongs to unexpected content: " + assets[i].AssetGuid);
            if (existing.Any(bp => bp != null) && existing.Any(bp => bp == null))
                throw new InvalidOperationException("Sovereign Speaker registration is only partially present.");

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

            // Connect Sovereign Host to deity selections & Worldly Focus to BasicFeatSelection
            AddToSelection(cache, DeitySelectionId, SovereignHostDeity);
            AddToSelection(cache, PaladinDeitySelectionId, SovereignHostDeity);
            AddToSelection(cache, CavalierStarDeitySelectionId, SovereignHostDeity);
            AddToSelection(cache, BasicFeatsId, worldlyFocus);

            Reconcile(cache);
        }

        private static void AddToSelection(BlueprintsCache cache, string selectionId, BlueprintFeature feature)
        {
            if (feature == null) return;
            if (!(cache.Load(BlueprintGuid.Parse(selectionId)) is BlueprintFeatureSelection selection)) return;
            var all = (BlueprintFeatureReference[])Get(selection, "m_AllFeatures") ?? Array.Empty<BlueprintFeatureReference>();
            if (!all.Any(r => r != null && r.Guid == feature.AssetGuid))
                Set(selection, "m_AllFeatures", all.Concat(new[] { Ref<BlueprintFeatureReference>(feature) }).ToArray());
            var own = (BlueprintFeatureReference[])Get(selection, "m_Features") ?? Array.Empty<BlueprintFeatureReference>();
            if (!own.Any(r => r != null && r.Guid == feature.AssetGuid))
                Set(selection, "m_Features", own.Concat(new[] { Ref<BlueprintFeatureReference>(feature) }).ToArray());
        }

        internal static void Reconcile(BlueprintsCache cache)
        {
            if (cache == null || Class == null) return;

            // Optional ExpandedContent 4 subdomains on SovereignHostDeity
            if (SovereignHostDeity != null)
            {
                var addFacts = SovereignHostDeity.GetComponents<AddFacts>().FirstOrDefault();
                if (addFacts != null)
                {
                    var current = (BlueprintUnitFactReference[])Get(addFacts, "m_Facts") ?? Array.Empty<BlueprintUnitFactReference>();
                    var existingIds = new HashSet<BlueprintGuid>(current.Where(r => r != null).Select(r => r.Guid));
                    var additions = new List<BlueprintUnitFactReference>();
                    foreach (var id in ExpandedContentDomainAllowedIds)
                    {
                        var guid = BlueprintGuid.Parse(id);
                        if (existingIds.Contains(guid)) continue;
                        if (cache.Load(guid) is BlueprintFeature ecDomain)
                            additions.Add(Ref<BlueprintUnitFactReference>(ecDomain));
                    }
                    if (additions.Count > 0)
                        Set(addFacts, "m_Facts", current.Concat(additions).ToArray());
                }
            }

            // Unlock PersistenceInquisition for Sovereign Host
            if (SovereignHostDeity != null && cache.Load(Id("PersistenceInquisition")) is BlueprintProgression persistence)
            {
                var comps = persistence.ComponentsArray ?? Array.Empty<BlueprintComponent>();
                bool hasHost = comps.OfType<PrerequisiteFeature>().Any(p => p.Feature?.AssetGuid == SovereignHostDeity.AssetGuid);
                if (!hasHost)
                {
                    var req = new PrerequisiteFeature
                    {
                        name = "PersistenceInquisitionSovereignHost",
                        Group = Prerequisite.GroupType.Any
                    };
                    Set(req, "m_Feature", Ref<BlueprintFeatureReference>(SovereignHostDeity));
                    persistence.ComponentsArray = comps.Concat(new BlueprintComponent[] { req }).ToArray();
                }
            }

            Contemplative.ReconcileDomainsFor(cache, Class, AdaptedDomains, DomainSelection);
        }

        private static BlueprintFeatureSelection BuildSpellbookSelection(
            PsychicAssets f,
            BlueprintCharacterClass cleric,
            BlueprintSpellbook clericBook)
        {
            var req = new PrerequisiteClassSpellLevel
            {
                name = "SovereignSpeakerClericSpellLevel1",
                Group = Prerequisite.GroupType.All,
                RequiredSpellLevel = 1
            };
            Set(req, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(cleric));

            var clericTemplate = f.Add(new BlueprintFeatureReplaceSpellbook
            {
                Ranks = 1,
                IsClassFeature = true,
                Groups = new[] { FeatureGroup.ReplaceSpellbook },
                ComponentsArray = new BlueprintComponent[] { req }
            }, T("ClericSpellbookTemplate"),
                "施法职业：" + (cleric.Name ?? "牧师"),
                "以该职业的法术书作为本进阶职业的施法基础。");
            Set(clericTemplate, "m_Spellbook", Ref<BlueprintSpellbookReference>(clericBook));
            if (cleric.m_Icon != null) Set(clericTemplate, "m_Icon", cleric.m_Icon);

            var selection = f.Add(new BlueprintFeatureSelection
            {
                Ranks = 1,
                Obligatory = true,
                IsClassFeature = true,
                Group = FeatureGroup.ReplaceSpellbook
            }, T("SpellbookSelection"), "", "");
            selection.Groups = new[] { FeatureGroup.ReplaceSpellbook };
            Set(selection, "m_DisplayName", Text(T("SpellbookSelection"), "name", "选择神术施法职业"));
            Set(selection, "m_Description", Text(T("SpellbookSelection"), "description",
                "选择进阶本职业前已有的神术施法职业。除1级与6级外，每级天命诉者都会使该职业的{g|Encyclopedia:Caster_Level}施法者等级{/g}、每日法术位与可知法术如同提升1级该职业一般增长。"));
            var templateRefs = new[] { Ref<BlueprintFeatureReference>(clericTemplate) };
            Set(selection, "m_AllFeatures", templateRefs);
            Set(selection, "m_Features", templateRefs);
            return selection;
        }

        [HarmonyPatch(typeof(Spellbook), nameof(Spellbook.CalcSlotsLimit))]
        private static class ExtraDomainSlotsPatch
        {
            private static void Postfix(Spellbook __instance, int __0, SpellSlotType __1, ref int __result)
            {
                if (__result <= 0) return;
                if (__1 != SpellSlotType.Favorite && __1 != SpellSlotType.Domain) return;
                var bp = __instance?.Blueprint;
                if (bp == null || bp.IsArcane || bp.CantripsType != CantripsType.Orisions) return;
                var owner = __instance.Owner;
                if (owner == null) return;

                if (__0 == 3 && Slot3Feature != null && owner.HasFact(Slot3Feature)) __result++;
                else if (__0 == 5 && Slot6Feature != null && owner.HasFact(Slot6Feature)) __result++;
                else if (__0 == 7 && Slot9Feature != null && owner.HasFact(Slot9Feature)) __result++;
            }
        }

        [HarmonyPatch(typeof(BlueprintFeatureSelection), "get_AllFeatures")]
        private static class DomainSelectionOpenedPatch
        {
            private static void Prefix(BlueprintFeatureSelection __instance)
            {
                if (Cache == null || __instance == null || __instance != DomainSelection) return;
                Reconcile(Cache);
            }
        }
    }

    // Worldly Focus: +4 concentration bonus when casting divine spells.
    [TypeId("d1c00000000000000000000000000024")]
    public sealed class WorldlyFocusConcentration : UnitFactComponentDelegate,
        IInitiatorRulebookHandler<RuleCalculateAbilityParams>, IRulebookHandler<RuleCalculateAbilityParams>, IInitiatorRulebookSubscriber
    {
        public void OnEventAboutToTrigger(RuleCalculateAbilityParams evt)
        {
            if (evt?.Spell == null || !evt.Spell.IsSpell) return;
            var bookBp = evt.Spellbook?.Blueprint;
            if (bookBp == null || bookBp.IsArcane || bookBp.IsAlchemist) return;
            evt.AddBonusConcentration(4);
        }

        public void OnEventDidTrigger(RuleCalculateAbilityParams evt) { }
    }

    // Requires at least one domain capability (a Domain-grouped progression or Cleric domain progression).
    [TypeId("d1c00000000000000000000000000025")]
    public sealed class SovereignSpeakerDomainPrerequisite : Prerequisite
    {
        protected override bool CheckInternal(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            if (unit?.Facts == null) return false;
            foreach (var fact in unit.Facts.List)
            {
                if (!(fact?.Blueprint is BlueprintProgression prog)) continue;
                if (prog.Groups != null && prog.Groups.Contains(FeatureGroup.Domain))
                    return true;
                if (prog.Classes.Any(c => c.AssetGuid == BlueprintGuid.Parse(SovereignSpeaker.ClericClassId)))
                    return true;
            }
            return false;
        }

        protected override string GetUITextInternal(UnitDescriptor unit)
            => "必须拥有至少一个领域能力";
    }

    // Ensures newly unlocked extra domain slots appear immediately on level-up/load without waiting for rest.
    [TypeId("d1c00000000000000000000000000026")]
    public sealed class SovereignSpeakerSlotRefresh : UnitFactComponentDelegate, IOwnerGainLevelHandler, ILevelUpCompleteUIHandler
    {
        protected override void OnActivate() => Refresh();
        protected override void OnTurnOn() => Refresh();
        protected override void OnPostLoad() => Refresh();
        public void HandleUnitGainLevel() => Refresh();
        public void HandleLevelUpComplete(UnitEntityData unit, bool isChargen)
        {
            if (unit?.Descriptor == Owner) Refresh();
        }

        private void Refresh()
        {
            var owner = Owner;
            if (owner == null) return;
            foreach (var book in owner.Spellbooks)
            {
                if (book?.Blueprint == null) continue;
                if (!book.Blueprint.IsArcane && book.Blueprint.CantripsType == CantripsType.Orisions)
                    book.UpdateAllSlotsSize(true);
            }
        }
    }
}
