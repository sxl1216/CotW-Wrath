// Contemplative (虔心祈者) prestige class — original Wrath content.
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
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.ResourceLinks;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using static CallOfTheWild.Wrath.Prototype.PsychicAssets;

namespace CallOfTheWild.Wrath.Prototype
{
    internal static class Contemplative
    {
        internal const string ModuleName = "Contemplative";

        internal const string ClericClassId = "67819271767a9dd4fbfd4ae700befea0";
        internal const string ClericSpellbookId = "4673d19a0cf2fab4f885cc4d1353da33";
        internal const string WizardClassId = "ba34257984f4c41408ce1dc2004e342e";
        internal const string RootId = "2d77316c72b9ed44f888ceefc2a131f6";
        internal const string AtheismFeatureId = "92c0d2da0a836ce418a267093c09ca54";
        internal const string MysticTheurgeClericProgressionId = "8bac42667e6f67047acbcbd668cf2029";
        internal const string MysticTheurgeClericLevelUpId = "d4ec3d89122b3764f88edc65c4618923";

        internal const string DomainsSelectionId = "48525e5da45c9c243a343fc6545dbdb9";
        internal const string SecondDomainsSelectionId = "43281c3d7fe18cc4d91928395837cd1e";
        internal const string SeparatistDomainsSelectionId = "42b781e4375d499383b2602d90661283";
        internal const string DivineHunterDomainsSelectionId = "72909a37a1ed5344f88ec9d1d31f5c5b";
        internal const string ImpossibleDomainId = "213a8480d22206b45acbfa0619ca5aaf";

        internal const string DivineHealthId = "41d1d0de15e672349bf4262a5acf06ce";
        internal const string PurityOfBodyId = "9b02f77c96d6bba4daf9043eff876c76";
        internal const string PoisonImmunityId = "202af59b918143a4ab7c33d72c8eb6d5";
        internal const string NeutralizePoisonId = "e7240516af4241b42b20819fd4af4ea5";
        internal const string LayOnHandsSelfId = "8d6073201e5395d458b8251386d72df1";
        internal const string OutsiderTypeId = "9054d3988d491d944ac144e27b6bc318";
        internal const string SpellResistanceIconId = "0a5ddfbcfb3989543ac7c936fc256889";
        internal const string SandsOfTimeBuffId = "af23adbde7144c6b96add703785aa882";

        private static readonly string[] AgingBuffIds =
        {
            "e7227f04b30d4eba9c186a7be747d5bf", // BythosAgeBuff1
            "280882479c3e4e6c8c287237d6269f65", // BythosAgeBuff2
            "6ed8dfef694e4189bbe2fea3e8e70216", // BythosAgeBuff3
            "0aca74909b144441a31866b977572f91", // DLC3_HasteIslandAge1
            "b26c4f0f18ed41db9f78cfda0c7b874b", // DLC3_HasteIslandAge2
            "9cab5a802dfd4e3e86a0623046bf88aa"  // DLC3_HasteIslandAge3
        };

        private static readonly string[] DomainSelectionIds =
        {
            DomainsSelectionId,
            SecondDomainsSelectionId,
            SeparatistDomainsSelectionId,
            DivineHunterDomainsSelectionId,
            ImpossibleDomainId
        };

        private const string ClassDescription =
            "她的守护神祇显灵，展示伟大的神迹，使她感到神力的脉动流遍全身，灵魂遨游九天……对所有神的仆人来说，能有幸接受这种罕有时刻的洗礼无疑是最至高无上的荣光。体验这种经历的渴望具有如此强烈的吸引力，一批批忠实的追随者全身心的投入，终其一生去祷告只为求得能够更接近她们所信仰的神祇。她们花费大量的时间进行祈祷和冥想，调整自身以求得和神祇之间更紧密的联系。虽然一些虔心祈者选择弃世隐居，但仍有一些继续活跃，甚至参与冒险，进而发觉所谓真正接近神的途径实际正取自于那种并不依赖于神明意志的生存方式。作为回报，他们的心智、体魄、灵魂都得到净化和升华，并最终获得神力的加持。\n" +
            "有些虔心祈者认为与其把一生奉献给神，不如去努力使自身与某种抽象法则相一致，比如成为某一阵营宗旨的象征。他们的这一使命和那些专心于神祇的虔心祈者所肩负的使命同样神圣，而且她们两者的行为方法大体上没什么差别。这些潜心祈者大多像是一名巡游思想家，他们的足迹踏遍各个城市，他们在学院和广场宣扬自己的学说，期望能使民众领悟这些道理。\n" +
            "大部分虔心祈者是牧师，虽然圣武士们也常常被吸引走上这条神秘的道路。至于其他职业的人物则极少能对神祇如此虔诚，他们的人生哲学也并不适合选择这一职业。";

        private const string ClassShortDescription =
            "通过祈祷与冥想净化心智、体魄与灵魂，获得额外领域与神圣恩赐的进阶职业。";

        private const string BonusDomainDescription =
            "在成为虔心祈者以及虔心祈者等级提升到6级时，人物都可以得到一个她所选择的额外领域。她可以选择任何符合其神祇或阵营的领域。在判断虔心祈者获得的领域能力以及效果时，将他的虔心祈者等级视同为牧师等级（并与牧师等级叠加）。\n" +
            "对于非牧师的神术施法职业，所选领域的领域法术列表会直接加入其已选的神术法术书中。";

        private const string DivineHealthDescription =
            "虔心祈者免疫所有疾病，包括魔法疾病，比如腐尸症和兽化症。";

        private const string SlipperyMindDescription =
            "从2级开始，虔心祈者得到这一特异能力。此能力可以帮助她挣脱企图操控或驱使她的魔法效果。虔心祈者如果遭到惑控系法术效果的影响进行{g|Encyclopedia:Saving_Throw}豁免检定{/g}时可双骰取高。";

        private const string DivineWholenessDescription =
            "从3级开始，除了已拥有的其它医疗能力之外，虔心祈者还能获得自我疗伤能力。她每天最多可以医疗4倍于虔心祈者职业等级的{g|Encyclopedia:HP}生命值{/g}，且可以分几次使用这一能力。以一个{g|Encyclopedia:Swift_Action}迅捷动作{/g}激活，自动为自己回复至满血并消耗对应点数（受限于剩余点数）；满血或剩余点数为0时无法使用。";

        private const string DivineBodyDescription =
            "从5级开始，虔心祈者对所有种类的毒素免疫。";

        private const string DivineSoulDescription =
            "从7级开始，虔心祈者得到等于15+职业等级的{g|Encyclopedia:Spell_Resistance}法术抗力{/g}。要成功对虔心祈者施法，施法者必须进行1d20+{g|Encyclopedia:Caster_Level}施法者等级{/g}的检定来克服虔心祈者的{g|Encyclopedia:Spell_Resistance}法术抗力{/g}。";

        private const string EternalBodyDescription =
            "从9级开始，虔心祈者不会因为年龄增长造成属性减值，也不会因魔法效果而衰老。但之前已经造成的属性减值仍然存在。因阅历获得的加值仍可累计，虔心祈者仍会因衰老而死亡。";

        private const string MysticUnionDescription =
            "从10级开始，虔心祈者成为魔法生物，从此，她在决定法术和魔法效果时被视为本地异界生物，而非类人生物。此外，虔心祈者获得{g|Encyclopedia:Damage_Reduction}伤害减免{/g}10/魔法。";

        internal static string T(string token) => "Contemplative" + token;

        private static BlueprintCharacterClass Class;
        private static BlueprintFeatureSelection DomainSelection;
        private static BlueprintsCache Cache;
        private static readonly HashSet<BlueprintGuid> AdaptedDomains = new HashSet<BlueprintGuid>();
        private static readonly ConditionalWeakTable<BlueprintProgression, BlueprintComponent[]> CachedDomainComponents =
            new ConditionalWeakTable<BlueprintProgression, BlueprintComponent[]>();
        private static string LastDomainSelectionSignature;
        private static BlueprintProgression[] CachedDomainProgressions;
        private static readonly ConditionalWeakTable<UnitEntityData, StrongBox<int>> PendingWholenessHeal =
            new ConditionalWeakTable<UnitEntityData, StrongBox<int>>();

        internal static BlueprintCharacterClass PrestigeClass => Class;

        private static TN Native<TN>(BlueprintsCache cache, string id) where TN : SimpleBlueprint
            => cache.Load(BlueprintGuid.Parse(id)) as TN
               ?? throw new InvalidOperationException("Contemplative native dependency missing: " + id);

        private static LevelEntry Entry(int level, params BlueprintFeatureBase[] features)
        {
            var e = new LevelEntry { Level = level };
            e.SetFeatures(features);
            return e;
        }

        private static AddAbilityResources Grant(BlueprintAbilityResource resource)
        {
            var c = new AddAbilityResources { RestoreAmount = true, RestoreOnLevelUp = false };
            Set(c, "m_Resource", Ref<BlueprintAbilityResourceReference>(resource));
            return c;
        }

        private static ContextRankConfig Rank(BlueprintCharacterClass cls, string progression)
        {
            var r = new ContextRankConfig();
            SetEnum(r, "m_BaseValueType", "ClassLevel");
            SetEnum(r, "m_Progression", progression);
            Set(r, "m_Class", new[] { Ref<BlueprintCharacterClassReference>(cls) });
            return r;
        }

        internal static void Register(BlueprintsCache cache)
        {
            Cache = cache;
            if (cache.Load(Id(T("ClassAsset"))) is BlueprintCharacterClass existingClass)
            {
                Class = existingClass;
                DomainSelection = cache.Load(Id(T("DomainSelection"))) as BlueprintFeatureSelection;
                ReconcileDomains(cache);
                return;
            }

            var f = new PsychicAssets(cache);
            var cleric = Native<BlueprintCharacterClass>(cache, ClericClassId);
            var clericBook = Native<BlueprintSpellbook>(cache, ClericSpellbookId);
            var wizard = Native<BlueprintCharacterClass>(cache, WizardClassId);
            var root = Native<BlueprintRoot>(cache, RootId);
            var atheism = Native<BlueprintFeature>(cache, AtheismFeatureId);
            var domainsSource = Native<BlueprintFeatureSelection>(cache, DomainsSelectionId);

            if (root.Progression == null)
                throw new InvalidOperationException("Contemplative native root progression missing.");

            var noAtheism = new PrerequisiteNoFeature { name = "ContemplativeNoAtheism", Group = Prerequisite.GroupType.All };
            Set(noAtheism, "m_Feature", Ref<BlueprintFeatureReference>(atheism));

            Class = f.Add(new BlueprintCharacterClass
            {
                LocalizedName = Text(T("Class"), "name", "虔心祈者"),
                LocalizedDescription = Text(T("Class"), "description", ClassDescription),
                LocalizedDescriptionShort = Text(T("Class"), "short", ClassShortDescription),
                SkillPoints = 2,
                PrestigeClass = true,
                HideInUI = false,
                ClassSkills = new[]
                {
                    StatType.SkillKnowledgeArcana,
                    StatType.SkillLoreNature,
                    StatType.SkillLoreReligion,
                    StatType.SkillPersuasion,
                    StatType.SkillPerception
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
                    new PrerequisiteStatValue { Stat = StatType.SkillLoreReligion, Value = 10 },
                    new PrerequisiteCasterTypeSpellLevel { IsArcane = false, RequiredSpellLevel = 1 },
                    noAtheism
                }
            }, T("ClassAsset"), "", "");

            Set(Class, "HitDie", Get(wizard, "HitDie"));
            Set(Class, "m_BaseAttackBonus", Get(wizard, "m_BaseAttackBonus"));   // BABLow (+0..+5)
            Set(Class, "m_FortitudeSave", Get(wizard, "m_FortitudeSave"));       // SavesLow (+0..+3)
            Set(Class, "m_ReflexSave", Get(wizard, "m_ReflexSave"));             // SavesLow (+0..+3)
            Set(Class, "m_WillSave", Get(wizard, "m_WillSave"));                 // SavesHigh (+2..+7)
            foreach (var field in new[] { "m_StartingItems", "m_EquipmentEntities", "m_Difficulty" })
                Set(Class, field, Get(cleric, field));
            Set(Class, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());

            // 1. Existing divine spellbook +1 (1..10) — BlueprintFeatureReplaceSpellbook + SpellbookRecognition auto-expansion
            var spellbookSelection = BuildSpellbookSelection(f, cleric, clericBook);

            // 2. Bonus Domain (1st & 6th level)
            DomainSelection = f.Clone(domainsSource, T("DomainSelection"), "额外领域", BonusDomainDescription);
            DomainSelection.Ranks = 2;
            DomainSelection.Obligatory = true;
            DomainSelection.IsClassFeature = true;
            DomainSelection.Group = FeatureGroup.Domain;
            // Remove NoSelectionIfAlreadyHasFeature(AnyFeatureFromSelection = true) inherited from DomainsSelection,
            // otherwise having any domain blocks the 2nd bonus domain at level 6.
            DomainSelection.ComponentsArray = Array.Empty<BlueprintComponent>();
            var domainRefs = ((BlueprintFeatureReference[])Get(domainsSource, "m_AllFeatures") ?? Array.Empty<BlueprintFeatureReference>()).ToArray();
            Set(DomainSelection, "m_AllFeatures", domainRefs);
            Set(DomainSelection, "m_Features", domainRefs);

            var domainSpellSync = f.Feature(T("DomainSpellSync"), "额外领域", BonusDomainDescription,
                new ContemplativeDomainSpellSync
                {
                    name = "ContemplativeDomainSpellSyncRule",
                    ContemplativeClass = Ref<BlueprintCharacterClassReference>(Class),
                    ClericClass = Ref<BlueprintCharacterClassReference>(cleric)
                });
            domainSpellSync.IsClassFeature = true;
            domainSpellSync.HideInUI = true;
            domainSpellSync.HideInCharacterSheetAndLevelUp = true;

            // 3. Divine Health (1st level)
            var divineHealth = BuildDivineHealth(f, cache);

            // 4. Slippery Mind (2nd level)
            var slipperyMind = f.Feature(T("SlipperyMind"), "心智灵活", SlipperyMindDescription,
                new ContemplativeSlipperyMind { name = "ContemplativeSlipperyMindRule" });
            slipperyMind.IsClassFeature = true;
            var mindIcon = cache.Load(BlueprintGuid.Parse("175d1577bb6c9a04baf88eec99c66334")) as BlueprintUnitFact; // IronWill
            if (mindIcon?.Icon != null) Set(slipperyMind, "m_Icon", mindIcon.Icon);

            // 5. Divine Wholeness (3rd level)
            var divineWholeness = BuildDivineWholeness(f, cache);

            // 6. Divine Body (5th level)
            var divineBody = BuildDivineBody(f, cache);

            // 7. Divine Soul (7th level)
            var divineSoul = BuildDivineSoul(f, cache);

            // 8. Eternal Body (9th level)
            var eternalBody = BuildEternalBody(f, cache, divineHealth);

            // 9. Mystic Union (10th level)
            var mysticUnion = BuildMysticUnion(f, cache);

            var entries = Enumerable.Range(1, 10).Select(level =>
            {
                var entry = new LevelEntry { Level = level };
                var grant = new List<BlueprintFeatureBase>();
                if (level == 1)
                {
                    grant.Add(spellbookSelection);
                    grant.Add(DomainSelection);
                    grant.Add(domainSpellSync);
                    grant.Add(divineHealth);
                }
                if (level == 2) grant.Add(slipperyMind);
                if (level == 3) grant.Add(divineWholeness);
                if (level == 5) grant.Add(divineBody);
                if (level == 6) grant.Add(DomainSelection);
                if (level == 7) grant.Add(divineSoul);
                if (level == 9) grant.Add(eternalBody);
                if (level == 10) grant.Add(mysticUnion);
                entry.SetFeatures(grant.ToArray());
                return entry;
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
                Ref<BlueprintFeatureBaseReference>(spellbookSelection),
                Ref<BlueprintFeatureBaseReference>(DomainSelection)
            });
            Set(Class, "m_Progression", Ref<BlueprintProgressionReference>(progression));

            var assets = f.Assets.Values.ToArray();
            f.Enable();
            var existing = assets.Select(bp => cache.Load(bp.AssetGuid)).ToArray();
            for (int i = 0; i < assets.Length; i++)
                if (existing[i] != null && existing[i].GetType() != assets[i].GetType())
                    throw new InvalidOperationException("Contemplative GUID belongs to unexpected content: " + assets[i].AssetGuid);
            if (existing.Any(bp => bp != null) && existing.Any(bp => bp == null))
                throw new InvalidOperationException("Contemplative registration is only partially present.");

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

            ReconcileDomains(cache);
        }

        private static BlueprintFeatureSelection BuildSpellbookSelection(
            PsychicAssets f,
            BlueprintCharacterClass cleric,
            BlueprintSpellbook clericBook)
        {
            var req = new PrerequisiteClassSpellLevel
            {
                name = "ContemplativeClericSpellLevel1",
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
                "选择进阶本职业前已有的神术施法职业。每级虔心祈者都会使该职业的{g|Encyclopedia:Caster_Level}施法者等级{/g}、每日法术位与可知法术如同提升1级该职业一般增长。"));
            var templateRefs = new[] { Ref<BlueprintFeatureReference>(clericTemplate) };
            Set(selection, "m_AllFeatures", templateRefs);
            Set(selection, "m_Features", templateRefs);
            return selection;
        }

        private static BlueprintFeature BuildDivineHealth(PsychicAssets f, BlueprintsCache cache)
        {
            var native = Native<BlueprintFeature>(cache, DivineHealthId);
            var comps = (native.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                .Select(c => (BlueprintComponent)CopyData(c))
                .Concat(new BlueprintComponent[]
                {
                    new SpellImmunityToSpellDescriptor
                    {
                        name = "ContemplativeDivineHealthSpellImmunity",
                        Descriptor = SpellDescriptor.Disease
                    }
                })
                .ToArray();
            var feature = f.Feature(T("DivineHealth"), "圣光态", DivineHealthDescription, comps);
            feature.IsClassFeature = true;
            var iconDonor = cache.Load(BlueprintGuid.Parse(PurityOfBodyId)) as BlueprintUnitFact;
            if (iconDonor?.Icon != null) Set(feature, "m_Icon", iconDonor.Icon);
            return feature;
        }

        private static BlueprintFeature BuildDivineBody(PsychicAssets f, BlueprintsCache cache)
        {
            var native = Native<BlueprintFeature>(cache, PoisonImmunityId);
            var comps = (native.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                .Select(c => (BlueprintComponent)CopyData(c))
                .Concat(new BlueprintComponent[]
                {
                    new SpellImmunityToSpellDescriptor
                    {
                        name = "ContemplativeDivineBodySpellImmunity",
                        Descriptor = SpellDescriptor.Poison
                    }
                })
                .ToArray();
            var feature = f.Feature(T("DivineBody"), "圣光体", DivineBodyDescription, comps);
            feature.IsClassFeature = true;
            var iconDonor = (cache.Load(BlueprintGuid.Parse(NeutralizePoisonId)) as BlueprintUnitFact) ?? native;
            if (iconDonor?.Icon != null) Set(feature, "m_Icon", iconDonor.Icon);
            return feature;
        }

        private static BlueprintFeature BuildDivineWholeness(PsychicAssets f, BlueprintsCache cache)
        {
            var layOnHands = Native<BlueprintAbility>(cache, LayOnHandsSelfId);

            var resource = f.Add(new BlueprintAbilityResource(), T("DivineWholenessResource"),
                "圣光气", DivineWholenessDescription);
            var amount = Get(resource, "m_MaxAmount");
            Set(amount, "BaseValue", 0);
            Set(amount, "IncreasedByLevel", true);
            Set(amount, "LevelIncrease", 4);
            Set(amount, "m_Class", new[] { Ref<BlueprintCharacterClassReference>(Class) });
            Set(amount, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());
            Set(amount, "IncreasedByLevelStartPlusDivStep", false);
            Set(amount, "m_ClassDiv", Array.Empty<BlueprintCharacterClassReference>());
            Set(amount, "m_ArchetypesDiv", Array.Empty<BlueprintArchetypeReference>());
            Set(amount, "IncreasedByStat", false);
            Set(resource, "m_MaxAmount", amount);
            Set(resource, "m_Min", 0);
            if (layOnHands.Icon != null) Set(resource, "m_Icon", layOnHands.Icon);

            var cost = new ContemplativeWholenessResourceLogic { name = "ContemplativeWholenessCost" };
            Set(cost, "m_RequiredResource", Ref<BlueprintAbilityResourceReference>(resource));
            Set(cost, "m_IsSpendResource", true);
            cost.CostIsCustom = true;

            var fx = layOnHands.GetComponents<AbilitySpawnFx>().FirstOrDefault();
            var components = new List<BlueprintComponent>
            {
                cost,
                Run(new ContextActionContemplativeHeal
                {
                    name = "ContemplativeWholenessHealAction",
                    Resource = Ref<BlueprintAbilityResourceReference>(resource)
                }),
                new SpellDescriptorComponent
                {
                    name = "ContemplativeWholenessDescriptor",
                    Descriptor = SpellDescriptor.RestoreHP | SpellDescriptor.Cure
                }
            };
            if (fx != null) components.Add((BlueprintComponent)CopyData(fx));

            var ability = f.Ability(T("DivineWholenessAbility"), "圣光气", DivineWholenessDescription,
                AbilityType.Supernatural, UnitCommand.CommandType.Swift, AbilityRange.Personal,
                components.ToArray());
            ability.CanTargetSelf = true;
            ability.CanTargetFriends = false;
            ability.CanTargetEnemies = false;
            ability.NotOffensive = true;
            ability.EffectOnAlly = AbilityEffectOnUnit.Helpful;
            ability.EffectOnEnemy = AbilityEffectOnUnit.None;
            if (layOnHands.Icon != null) Set(ability, "m_Icon", layOnHands.Icon);

            var feature = f.Feature(T("DivineWholenessFeature"), "圣光气", DivineWholenessDescription,
                Facts(ability), Grant(resource));
            feature.IsClassFeature = true;
            if (layOnHands.Icon != null) Set(feature, "m_Icon", layOnHands.Icon);
            return feature;
        }

        private static BlueprintFeature BuildDivineSoul(PsychicAssets f, BlueprintsCache cache)
        {
            var sr = new AddSpellResistance
            {
                name = "ContemplativeDivineSoulSR",
                Value = new ContextValue { ValueType = ContextValueType.Rank }
            };
            var rank = Rank(Class, "BonusValue");
            rank.name = "ContemplativeDivineSoulRank";
            Set(rank, "m_StepLevel", 15);
            var feature = f.Feature(T("DivineSoul"), "圣魂", DivineSoulDescription, sr, rank);
            feature.IsClassFeature = true;
            feature.ReapplyOnLevelUp = true;
            var iconDonor = cache.Load(BlueprintGuid.Parse(SpellResistanceIconId)) as BlueprintUnitFact;
            if (iconDonor?.Icon != null) Set(feature, "m_Icon", iconDonor.Icon);
            return feature;
        }

        private static BlueprintFeature BuildEternalBody(PsychicAssets f, BlueprintsCache cache, BlueprintFeature divineHealth)
        {
            var components = new List<BlueprintComponent>();
            foreach (var id in AgingBuffIds)
            {
                if (!(cache.Load(BlueprintGuid.Parse(id)) is BlueprintBuff buff)) continue;
                var immune = new SpecificBuffImmunity { name = "ContemplativeEternalBody_" + id };
                Set(immune, "m_Buff", Ref<BlueprintBuffReference>(buff));
                components.Add(immune);
            }
            if (cache.Load(BlueprintGuid.Parse(SandsOfTimeBuffId)) is BlueprintBuff sands)
            {
                var immune = new SpecificBuffImmunity { name = "ContemplativeEternalBody_" + SandsOfTimeBuffId };
                Set(immune, "m_Buff", Ref<BlueprintBuffReference>(sands));
                components.Add(immune);
            }
            var feature = f.Feature(T("EternalBody"), "不朽之躯", EternalBodyDescription, components.ToArray());
            feature.IsClassFeature = true;
            if (divineHealth?.Icon != null) Set(feature, "m_Icon", divineHealth.Icon);
            return feature;
        }

        private static BlueprintFeature BuildMysticUnion(PsychicAssets f, BlueprintsCache cache)
        {
            var outsider = Native<BlueprintFeature>(cache, OutsiderTypeId);
            var dr = new AddDamageResistancePhysical
            {
                name = "ContemplativeMysticUnionDR",
                Value = 10,
                BypassedByMagic = true,
                MinEnhancementBonus = 1
            };
            var feature = f.Feature(T("MysticUnion"), "秘法融合", MysticUnionDescription, Facts(outsider), dr);
            feature.IsClassFeature = true;
            if (outsider.Icon != null) Set(feature, "m_Icon", outsider.Icon);
            return feature;
        }

        internal static void ReconcileDomains(BlueprintsCache cache)
        {
            if (cache == null || Class == null) return;
            var f = new PsychicAssets(cache);
            if (cache.Load(Id(T("EternalBody"))) is BlueprintFeature eternalBody &&
                cache.Load(BlueprintGuid.Parse(SandsOfTimeBuffId)) is BlueprintBuff sands)
            {
                var comps = eternalBody.ComponentsArray ?? Array.Empty<BlueprintComponent>();
                if (!comps.OfType<SpecificBuffImmunity>().Any(c => c.Buff?.AssetGuid == sands.AssetGuid))
                {
                    var immune = new SpecificBuffImmunity { name = "ContemplativeEternalBody_" + SandsOfTimeBuffId };
                    Set(immune, "m_Buff", Ref<BlueprintBuffReference>(sands));
                    eternalBody.ComponentsArray = comps.Concat(new BlueprintComponent[] { immune }).ToArray();
                }
            }
            ReconcileDomainsFor(cache, Class, AdaptedDomains, DomainSelection);
        }

        internal static void ReconcileDomainsFor(
            BlueprintsCache cache,
            BlueprintCharacterClass targetClass,
            HashSet<BlueprintGuid> adaptedSet,
            BlueprintFeatureSelection domainSelection)
        {
            if (cache == null || targetClass == null) return;
            var f = new PsychicAssets(cache);
            if (domainSelection != null && cache.Load(BlueprintGuid.Parse(DomainsSelectionId)) is BlueprintFeatureSelection nativeDomains)
            {
                var current = (BlueprintFeatureReference[])Get(domainSelection, "m_AllFeatures") ?? Array.Empty<BlueprintFeatureReference>();
                var currentIds = new HashSet<BlueprintGuid>(current.Where(r => r != null).Select(r => r.Guid));
                var missing = ((BlueprintFeatureReference[])Get(nativeDomains, "m_AllFeatures") ?? Array.Empty<BlueprintFeatureReference>())
                    .Where(r => r != null && !currentIds.Contains(r.Guid))
                    .ToArray();
                if (missing.Length > 0)
                {
                    var merged = current.Concat(missing).ToArray();
                    Set(domainSelection, "m_AllFeatures", merged);
                    Set(domainSelection, "m_Features", merged);
                }
            }

            foreach (var domain in DiscoverDomainProgressions(f))
            {
                if (adaptedSet.Contains(domain.AssetGuid)) continue;
                try
                {
                    AdaptDomainProgression(domain, targetClass);
                    adaptedSet.Add(domain.AssetGuid);
                }
                catch (Exception e)
                {
                    ModEntry.LogSpellDiagnostic(targetClass.name + " domain adaptation skipped " + domain.AssetGuid + ": " + e.Message);
                }
            }
        }

        private static IEnumerable<BlueprintProgression> DiscoverDomainProgressions(PsychicAssets f)
        {
            var selections = new BlueprintFeatureSelection[DomainSelectionIds.Length];
            var refArrays = new BlueprintFeatureReference[DomainSelectionIds.Length][];
            var sigBuilder = new System.Text.StringBuilder(128);
            for (int i = 0; i < DomainSelectionIds.Length; i++)
            {
                var sel = f.Cache.Load(BlueprintGuid.Parse(DomainSelectionIds[i])) as BlueprintFeatureSelection;
                selections[i] = sel;
                if (sel == null) { sigBuilder.Append("0;"); continue; }
                var arr = (BlueprintFeatureReference[])Get(sel, "m_AllFeatures") ?? Array.Empty<BlueprintFeatureReference>();
                refArrays[i] = arr;
                sigBuilder.Append(arr.Length).Append(':');
                if (arr.Length > 0 && arr[arr.Length - 1] != null)
                    sigBuilder.Append(arr[arr.Length - 1].Guid);
                sigBuilder.Append(';');
            }
            string sig = sigBuilder.ToString();
            if (CachedDomainProgressions != null && sig == LastDomainSelectionSignature)
                return CachedDomainProgressions;

            var seen = new HashSet<BlueprintGuid>();
            var list = new List<BlueprintProgression>();
            for (int i = 0; i < selections.Length; i++)
            {
                var arr = refArrays[i];
                if (arr == null) continue;
                for (int j = 0; j < arr.Length; j++)
                {
                    var r = arr[j];
                    if (r == null) continue;
                    var feature = r.Get();
                    if (feature is BlueprintProgression progression && seen.Add(progression.AssetGuid))
                        list.Add(progression);
                }
            }
            CachedDomainProgressions = list.ToArray();
            LastDomainSelectionSignature = sig;
            return CachedDomainProgressions;
        }

        private static void AdaptDomainProgression(BlueprintProgression domain, BlueprintCharacterClass targetClass)
        {
            var classes = (BlueprintProgression.ClassWithLevel[])Get(domain, "m_Classes") ?? Array.Empty<BlueprintProgression.ClassWithLevel>();
            if (!classes.Any(c => c.m_Class?.Guid == targetClass.AssetGuid))
                Set(domain, "m_Classes", classes.Concat(new[]
                {
                    new BlueprintProgression.ClassWithLevel
                    {
                        m_Class = Ref<BlueprintCharacterClassReference>(targetClass),
                        AdditionalLevel = 0
                    }
                }).ToArray());

            var components = DomainComponents(domain);
            foreach (var rank in components.OfType<ContextRankConfig>())
                AppendUniqueRef<BlueprintCharacterClassReference>(rank, "m_Class", targetClass);
            foreach (var onLevel in components.OfType<AddFeatureOnClassLevel>())
                AppendUniqueRef<BlueprintCharacterClassReference>(onLevel, "m_AdditionalClasses", targetClass);
            foreach (var resource in DomainResources(components).Distinct())
            {
                var amount = Get(resource, "m_MaxAmount");
                if (amount == null) continue;
                bool changed = false;
                if (Get(amount, "IncreasedByLevel") is bool byLevel && byLevel)
                {
                    AppendUniqueRef<BlueprintCharacterClassReference>(amount, "m_Class", targetClass);
                    changed = true;
                }
                if (Get(amount, "IncreasedByLevelStartPlusDivStep") is bool byStep && byStep)
                {
                    AppendUniqueRef<BlueprintCharacterClassReference>(amount, "m_ClassDiv", targetClass);
                    changed = true;
                }
                if (changed)
                    Set(resource, "m_MaxAmount", amount);
            }
        }

        private static void AppendUniqueRef<TRef>(object owner, string field, SimpleBlueprint value) where TRef : BlueprintReferenceBase, new()
        {
            var array = (TRef[])Get(owner, field) ?? Array.Empty<TRef>();
            if (array.Any(r => r != null && r.Guid == value.AssetGuid)) return;
            Set(owner, field, array.Concat(new[] { Ref<TRef>(value) }).ToArray());
        }

        internal static IEnumerable<BlueprintScriptableObject> DomainFacts(BlueprintProgression domain)
        {
            var seen = new HashSet<BlueprintGuid>();
            var queue = new Queue<BlueprintScriptableObject>();
            queue.Enqueue(domain);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (current == null || !seen.Add(current.AssetGuid)) continue;
                yield return current;
                if (current is BlueprintProgression progression)
                    foreach (var feature in progression.LevelEntries.SelectMany(e => e.Features).OfType<BlueprintScriptableObject>())
                        queue.Enqueue(feature);
                if (current is BlueprintFeatureSelection selection)
                    foreach (var feature in selection.AllFeatures.OfType<BlueprintScriptableObject>())
                        queue.Enqueue(feature);
                foreach (var component in current.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                {
                    if (component is AddFacts addFacts)
                        foreach (var fact in addFacts.Facts.OfType<BlueprintScriptableObject>())
                            queue.Enqueue(fact);
                    if (component is AddFeatureOnClassLevel onClassLevel && onClassLevel.Feature is BlueprintScriptableObject featureOnLevel)
                        queue.Enqueue(featureOnLevel);
                    if (component is AddFeatureIfHasFact ifHasFact && ifHasFact.Feature is BlueprintScriptableObject featureIf)
                        queue.Enqueue(featureIf);
                    if (component is AbilityVariants variants)
                        foreach (var variant in variants.Variants)
                            if (variant != null) queue.Enqueue(variant);
                    if (component is AbilityEffectStickyTouch sticky && sticky.TouchDeliveryAbility != null)
                        queue.Enqueue(sticky.TouchDeliveryAbility);
                    if (component is AbilityEffectRunAction run)
                    {
                        foreach (var action in PsychicRemainingDisciplines01458.Graph(run.Actions))
                        {
                            if (action is ContextActionApplyBuff apply)
                            {
                                var buff = (Get(apply, "m_Buff") as BlueprintBuffReference)?.Get();
                                if (buff != null) queue.Enqueue(buff);
                            }
                            else if (action is ContextActionSpawnAreaEffect spawn && spawn.AreaEffect != null)
                            {
                                queue.Enqueue(spawn.AreaEffect);
                            }
                        }
                    }
                }
            }
        }

        private static BlueprintComponent[] DomainComponents(BlueprintProgression domain)
        {
            if (CachedDomainComponents.TryGetValue(domain, out var cached))
                return cached;
            var seen = new HashSet<BlueprintComponent>();
            var list = new List<BlueprintComponent>();
            foreach (var fact in DomainFacts(domain))
                foreach (var component in fact.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                    if (component != null && seen.Add(component)) list.Add(component);
            cached = list.ToArray();
            CachedDomainComponents.Add(domain, cached);
            return cached;
        }

        private static IEnumerable<BlueprintAbilityResource> DomainResources(IEnumerable<BlueprintComponent> components)
        {
            foreach (var component in components)
            {
                BlueprintAbilityResource resource = null;
                if (component is AddAbilityResources grant)
                    resource = (Get(grant, "m_Resource") as BlueprintAbilityResourceReference)?.Get();
                else if (component is AbilityResourceLogic cost)
                    resource = (Get(cost, "m_RequiredResource") as BlueprintAbilityResourceReference)?.Get();
                else if (component is ActivatableAbilityResourceLogic toggle)
                    resource = (Get(toggle, "m_RequiredResource") as BlueprintAbilityResourceReference)?.Get();
                if (resource != null) yield return resource;
            }
        }

        internal static IEnumerable<BlueprintSpellList> ExtractDomainSpellLists(BlueprintProgression domain, BlueprintCharacterClass cleric)
        {
            var seen = new HashSet<BlueprintGuid>();
            foreach (var fact in DomainFacts(domain))
                foreach (var component in fact.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                {
                    BlueprintSpellList list = null;
                    if (component is AddSpecialSpellList special && special.CharacterClass == cleric) list = special.SpellList;
                    else if (component is AddSpecialSpellListForArchetype specialArch && specialArch.CharacterClass == cleric) list = specialArch.SpellList;
                    else if (component is LearnSpellList learned && learned.CharacterClass == cleric) list = learned.SpellList;
                    if (list != null && seen.Add(list.AssetGuid)) yield return list;
                }
        }

        internal static void RecordWholenessHeal(UnitEntityData unit, int amount)
        {
            if (unit == null) return;
            PendingWholenessHeal.GetOrCreateValue(unit).Value = amount;
        }

        internal static int ConsumeWholenessHeal(UnitEntityData unit, BlueprintAbilityResource resource)
        {
            if (unit == null) return 0;
            if (PendingWholenessHeal.TryGetValue(unit, out var box) && box.Value > 0)
            {
                int val = box.Value;
                box.Value = 0;
                return val;
            }
            int missing = unit.Stats?.HitPoints == null ? 0 : Math.Max(0, unit.Stats.HitPoints.ModifiedValue - unit.HPLeft);
            if (resource == null) return missing;
            int avail = unit.Descriptor.Resources.GetResourceAmount(resource);
            return Math.Min(missing, avail);
        }

        [HarmonyPatch(typeof(BlueprintFeatureSelection), "get_AllFeatures")]
        private static class DomainSelectionOpenedPatch
        {
            private static void Prefix(BlueprintFeatureSelection __instance)
            {
                if (Cache == null || __instance == null || __instance != DomainSelection) return;
                ReconcileDomains(Cache);
            }
        }

        internal static bool SuppressClericDomainSpellbook(AddSpecialSpellList component)
        {
            if (component?.CharacterClass?.AssetGuid != BlueprintGuid.Parse(ClericClassId)) return false;
            var ownerProperty = AccessTools.Property(typeof(AddSpecialSpellList), "Owner");
            var owner = ownerProperty?.GetValue(component, null) as UnitEntityData;
            if (owner == null) return false;
            if (owner.Progression.GetClassLevel(component.CharacterClass) > 0) return false;
            bool hasContemplative = Class != null && owner.Progression.GetClassLevel(Class) > 0;
            bool hasSovereign = SovereignSpeaker.Class != null && owner.Progression.GetClassLevel(SovereignSpeaker.Class) > 0;
            return hasContemplative || hasSovereign;
        }

        [HarmonyPatch(typeof(AddSpecialSpellList), "OnActivate")]
        private static class SuppressClericDomainSpellbookActivatePatch
        {
            private static bool Prefix(AddSpecialSpellList __instance) => !SuppressClericDomainSpellbook(__instance);
        }

        [HarmonyPatch(typeof(AddSpecialSpellList), "OnDeactivate")]
        private static class SuppressClericDomainSpellbookDeactivatePatch
        {
            private static bool Prefix(AddSpecialSpellList __instance) => !SuppressClericDomainSpellbook(__instance);
        }
    }

    // Syncs domain spell lists directly into the chosen non-Cleric divine spellbook.
    [TypeId("d1c00000000000000000000000000020")]
    public sealed class ContemplativeDomainSpellSync : UnitFactComponentDelegate, IOwnerGainLevelHandler, ILevelUpCompleteUIHandler
    {
        public BlueprintCharacterClassReference ContemplativeClass;
        public BlueprintCharacterClassReference ClericClass;

        protected override void OnActivate() => Sync();
        protected override void OnTurnOn() => Sync();
        protected override void OnPostLoad() => Sync();
        protected override void OnApplyPostLoadFixes() => Sync();
        public void HandleUnitGainLevel() => Sync();
        public void HandleLevelUpComplete(UnitEntityData unit, bool isChargen)
        {
            if (unit?.Descriptor == Owner) Sync();
        }

        private void Sync()
        {
            var owner = Owner;
            var contemplative = ContemplativeClass?.Get();
            var cleric = ClericClass?.Get();
            if (owner == null || contemplative == null || cleric == null) return;
            if (owner.Progression.GetClassLevel(contemplative) <= 0) return;

            BlueprintSpellbook chosenBook = owner.Progression.GetClassData(contemplative)?.Spellbook;
            if (chosenBook == null)
            {
                foreach (var fact in owner.Facts.List)
                {
                    if (fact?.Blueprint is BlueprintFeatureReplaceSpellbook replace && replace.Spellbook != null)
                    {
                        chosenBook = replace.Spellbook;
                        break;
                    }
                    if (!(fact?.Blueprint is BlueprintProgression prog)) continue;
                    if (!prog.Classes.Any(c => c == contemplative)) continue;
                    foreach (var entry in prog.LevelEntries ?? Array.Empty<LevelEntry>())
                    {
                        foreach (var feat in entry.Features)
                        {
                            var asl = feat?.GetComponent<AddSpellbookLevel>();
                            if (asl?.Spellbook != null)
                            {
                                chosenBook = asl.Spellbook;
                                break;
                            }
                        }
                        if (chosenBook != null) break;
                    }
                    if (chosenBook != null) break;
                }
            }

            if (chosenBook == null || chosenBook.CharacterClass == cleric) return;
            var spellbook = owner.GetSpellbook(chosenBook);
            if (spellbook == null) return;

            int maxLevel = spellbook.MaxSpellLevel;
            if (maxLevel <= 0) return;

            foreach (var fact in owner.Facts.List)
            {
                if (!(fact?.Blueprint is BlueprintProgression domainProg)) continue;
                if (!domainProg.Classes.Any(c => c == cleric)) continue;
                foreach (var spellList in Contemplative.ExtractDomainSpellLists(domainProg, cleric))
                {
                    if (spellList?.SpellsByLevel == null) continue;
                    foreach (var row in spellList.SpellsByLevel)
                    {
                        if (row == null || row.SpellLevel < 1 || row.SpellLevel > maxLevel) continue;
                        foreach (var spell in row.SpellsFiltered)
                        {
                            if (spell == null) continue;
                            if (spellbook.GetKnownSpells(row.SpellLevel).All(s => s.Blueprint != spell))
                                spellbook.AddKnown(row.SpellLevel, spell, false);
                        }
                    }
                }
            }
        }
    }

    // Slippery Mind (Ex): roll twice and take the higher result on saving throws
    // against Enchantment spells and spell-like effects.
    [TypeId("d1c00000000000000000000000000021")]
    public sealed class ContemplativeSlipperyMind : UnitFactComponentDelegate,
        IInitiatorRulebookHandler<RuleRollD20>, IRulebookHandler<RuleRollD20>, IInitiatorRulebookSubscriber
    {
        public void OnEventAboutToTrigger(RuleRollD20 evt)
        {
            if (evt == null || evt.IsFake) return;
            if (!(Rulebook.CurrentContext.PreviousEvent is RuleSavingThrow save)) return;
            var ctx = save.Reason.Context;
            var ability = save.Reason.Ability?.Blueprint ?? ctx?.SourceAbility;
            bool isSpellOrSla = ability == null
                ? ctx != null
                : ability.Type == AbilityType.Spell || ability.Type == AbilityType.SpellLike;
            if (!isSpellOrSla) return;

            bool isEnchantment = (ctx != null && ctx.SpellSchool == SpellSchool.Enchantment) ||
                                 (ability != null && ability.School == SpellSchool.Enchantment);
            if (!isEnchantment) return;

            evt.AddReroll(1, true, Fact);
        }

        public void OnEventDidTrigger(RuleRollD20 evt) { }
    }

    [TypeId("d1c00000000000000000000000000022")]
    public sealed class ContemplativeWholenessResourceLogic : AbilityResourceLogic
    {
        private static int ComputeHeal(UnitEntityData unit, BlueprintAbilityResource resource)
        {
            if (unit?.Stats?.HitPoints == null || resource == null) return 0;
            int missing = Math.Max(0, unit.Stats.HitPoints.ModifiedValue - unit.HPLeft);
            if (missing <= 0) return 0;
            int avail = unit.Descriptor.Resources.GetResourceAmount(resource);
            return Math.Min(missing, avail);
        }

        public override bool IsAbilityRestrictionPassed(AbilityData ability)
        {
            var unit = ability?.Caster?.Unit;
            return unit != null && ComputeHeal(unit, RequiredResource) > 0;
        }

        public override string GetAbilityRestrictionUIText()
            => "生命值已满或剩余治疗点数不足";

        public override int CalculateCost(AbilityData ability)
        {
            var unit = ability?.Caster?.Unit;
            return unit == null ? 0 : ComputeHeal(unit, RequiredResource);
        }

        public override void Spend(AbilityData ability)
        {
            var unit = ability?.Caster?.Unit;
            if (unit == null) return;
            int cost = ComputeHeal(unit, RequiredResource);
            Contemplative.RecordWholenessHeal(unit, cost);
            if (unit.Blueprint.IsCheater) return;
            if (cost <= 0) return;
            var res = SimpleBlueprintExtendAsObject.Or(ability.OverrideRequiredResource, null) ?? RequiredResource;
            unit.Descriptor.Resources.Spend(res, cost);
        }
    }

    [TypeId("d1c00000000000000000000000000023")]
    public sealed class ContextActionContemplativeHeal : ContextAction
    {
        public BlueprintAbilityResourceReference Resource;

        public override string GetCaption() => "Heal self up to full HP using Divine Wholeness pool";

        public override void RunAction()
        {
            var caster = Context?.MaybeCaster;
            var target = Target?.Unit ?? caster;
            if (caster == null || target == null) return;
            int amount = Contemplative.ConsumeWholenessHeal(target, Resource?.Get());
            if (amount <= 0) return;
            var rule = new RuleHealDamage(caster, target, DiceFormula.Zero, amount) { Reason = Context };
            Context.TriggerRule(rule);
        }
    }
}
