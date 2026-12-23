// Chameleon (模仿士) 10-level prestige class — Wrath adaptation.
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Blueprints.Root;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.Designers.Mechanics.Buffs;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Localization;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UI.MVVM._VM.ActionBar;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.Utility;
using Newtonsoft.Json;
using static CallOfTheWild.Wrath.Prototype.PsychicAssets;

namespace CallOfTheWild.Wrath.Prototype
{
    internal static class Chameleon
    {
        internal const string ModuleName = "Chameleon";

        internal const string RootId = "2d77316c72b9ed44f888ceefc2a131f6";
        internal const string RogueClassId = "299aa766dee3cbf4790da4efb8c72484";
        internal const string WizardClassId = "ba34257984f4c41408ce1dc2004e342e";
        internal const string ClericClassId = "67819271767a9dd4fbfd4ae700befea0";
        internal const string WizardSpellbookId = "5a38c9ac8607890409fcb8f6342da6f4";
        internal const string ClericSpellbookId = "4673d19a0cf2fab4f885cc4d1353da33";
        internal const string BABMediumId = "4c936de4249b61e419a3fb775b9f2581";
        internal const string SavesLowId = "dc0c7c1aba755c54f96c089cdf7d14a3";

        internal const string HumanRaceId = "0a5d473ead98b0646b94495af250fdc4";
        internal const string HalfElfRaceId = "b3646842ffbd01643ab4dac7479b20b0";
        internal const string HalfOrcRaceId = "1dc20e195581a804890ddc74218bfd8e";

        internal const string FastLearnerId = "7ad59ca648c14c0a92adec798d51eb6d";
        internal const string HumanSkilledId = "3adf9274a210b164cb68f472dc1e4544";
        internal const string SkillFocusSelectionId = "c9629ef9eebb88b479b2fbc5e836656a";
        internal const string BasicFeatSelectionId = "247a4068296e8be42890143f451b4b45";

        internal const string SimpleWeaponProficiencyId = "e70ecf1ed95ca2f40b754f1adb22bbdd";
        internal const string LightArmorProficiencyId = "6d3728d4e9c9898458fe5e9532951132";
        internal const string MediumArmorProficiencyId = "46f4fb320f35704488ba3d513397789d";
        internal const string HeavyArmorProficiencyId = "1b0f68188dcc435429fb87a022239681";
        internal const string ShieldsProficiencyId = "cb8686e7357a68c42bdd9d4e65334633";

        internal const string TrapfindingId = "dbb6b3bffe6db3547b31c3711653838e";
        internal const string UncannyDodgeId = "3c08d842e802c3e4eb19d15496145709";
        internal const string EvasionId = "576933720c440aa4d8d42b0c54b77e80";
        internal const string SneakAttackId = "9b9eac6709e1c084cb18c3a366e0ec87";
        internal const string StandartRageBuffId = "da8ce41ac3cd74742b80984ccc3c9613";
        internal const string RageToggleAbilityId = "df6a2cce8e3a9bd4592fb1968b83f730";
        internal const string SmiteEvilAbilityId = "7bb9eb2042e67bf489ccd1374423cdec";
        internal const string SmiteEvilBuffId = "b6570b8cbb32eaf4ca8255d0ec3310b0";
        internal const string ChannelPositiveFeatureId = "a79013ff4bcd4864cb669622a29ddafb";
        internal const string ChannelPositiveHealId = "f5fc9a1a2a3c1a946a31b320d1dd31b2";
        internal const string ChannelPositiveHarmId = "279447a6bf2d3544d93a0a39c3b8e91d";
        internal const string ChannelNegativeHarmId = "89df18039ef22174b81052e2e419c728";
        internal const string ChannelNegativeHealId = "9be3aa47a13d5654cbcb8dbd40c325f2";

        internal const string WizardSpellListId = "ba0401fdeb4062f40a7aa95b6f07fe89";
        internal const string BardSpellListId = "25a5013493bdcf74bb2424532214d0c8";
        internal const string MagusSpellListId = "4d72e1e7bd6bc4f4caaea7aa43a14639";
        internal const string WitchSpellListId = "e17df9977b879b64e8a8cbb4b3569f19";

        internal const string ClericSpellListId = "8443ce803d2d31347897a3d85cc32f53";
        internal const string DruidSpellListId = "bad8638d40639d04fa2f80a1cac67d6b";
        internal const string PaladinSpellListId = "9f5be2f7ea64fe04eb40878347b147bc";
        internal const string RangerSpellListId = "29f3c338532390546bc5347826a655c4";
        internal const string InquisitorSpellListId = "57c894665b7895c499b3dce058c284b3";

        internal const string DisguiseIconId = "175d1577bb6c9a04baf88eec99c66334"; // IronWill fallback

        private static readonly int[][] DailySpellsTable =
        {
            new[] { -1, -1, -1, -1, -1, -1, -1 }, // level 0
            new[] { -1,  2,  0, -1, -1, -1, -1 }, // level 1
            new[] { -1,  3,  1, -1, -1, -1, -1 }, // level 2
            new[] { -1,  3,  2,  0, -1, -1, -1 }, // level 3
            new[] { -1,  4,  3,  1, -1, -1, -1 }, // level 4
            new[] { -1,  4,  3,  2,  0, -1, -1 }, // level 5
            new[] { -1,  4,  4,  3,  1, -1, -1 }, // level 6
            new[] { -1,  4,  4,  4,  2,  0, -1 }, // level 7
            new[] { -1,  4,  4,  4,  3,  1, -1 }, // level 8
            new[] { -1,  4,  4,  4,  4,  2,  0 }, // level 9
            new[] { -1,  4,  4,  4,  4,  3,  1 }  // level 10
        };

        private const string ClassDescription =
            "“有人在找牧师吗？喔，你需要一个战士？抱歉，我是说牧师还在路上，我就是战士。”——乔纳塔·奎因贝尔\n" +
            "模仿士对每个职业都有所涉猎，但不精通任何一个。他们可以装扮成战士、游荡者，甚至是法师和牧师，并驾驭自己天生的能量将它塑造为当天所需的职业。";

        private const string ClassShortDescription =
            "每日灵活切换奥术、神术、战斗或潜藏专攻方向，并可模仿多种职业特性的全能进阶职业。";

        private const string AptitudeFocusDescription =
            "每日 1 次（5 级每日 2 次，10 级每日 3 次），模仿士可以以一个{g|Encyclopedia:Full_Round_Action}整轮动作{/g}进入四种专攻方向之一，直至下次休息或切换专攻方向为止。每次只能维持一种专攻方向（7 级获得双重方向后可同时维持两种）。\n" +
            "专攻方向提供的基础表现加值在 1–4 级为 +2，5 级起提升为 +4。";

        private const string ArcaneFocusDescription =
            "开启奥术专攻后，你可以使用奥术模仿士法术书准备并施放 1–6 环奥术法术（施法属性为智力，{g|Encyclopedia:Caster_Level}施法者等级{/g}等于模仿士等级的 2 倍），同时在{g|Encyclopedia:Knowledge_Arcana}知识（神秘）{/g}检定与{g|Encyclopedia:Saving_Throw}意志豁免{/g}上获得 +2 表现加值（5 级起提升为 +4）。";

        private const string CombatFocusDescription =
            "开启战斗专攻后，你获得所有军用武器的擅长，并在{g|Encyclopedia:Attack}攻击检定{/g}、武器{g|Encyclopedia:Damage}伤害检定{/g}与{g|Encyclopedia:Saving_Throw}强韧豁免{/g}上获得 +2 表现加值（5 级起提升为 +4）。";

        private const string DivineFocusDescription =
            "开启神术专攻后，你可以使用神术模仿士法术书准备并施放 1–6 环神术法术（施法属性为感知，{g|Encyclopedia:Caster_Level}施法者等级{/g}等于模仿士等级的 2 倍），同时在{g|Encyclopedia:Lore_Religion}学识（宗教）{/g}检定、{g|Encyclopedia:Saving_Throw}强韧豁免{/g}与{g|Encyclopedia:Saving_Throw}意志豁免{/g}上获得 +2 表现加值（5 级起提升为 +4）。";

        private const string StealthFocusDescription =
            "开启潜藏专攻后，你获得寻找陷阱与直觉闪避能力，并在{g|Encyclopedia:Trickery}巧手{/g}、{g|Encyclopedia:Stealth}隐匿{/g}、{g|Encyclopedia:Perception}察觉{/g}检定与{g|Encyclopedia:Saving_Throw}反射豁免{/g}上获得 +2 表现加值（5 级起提升为 +4）。\n" +
            "通过此专攻获得的寻找陷阱将模仿士等级视作游荡者等级计算其加值；若你原本已拥有游荡者等级与寻找陷阱能力，则两者等级叠加计算。";

        private const string MimicDescription =
            "从 3 级起，模仿士每日 1 次（6 级每日 2 次，9 级每日 3 次）可以模仿以下职业特性之一：\n" +
            "• 反射闪避（特异能力）：以一个{g|Encyclopedia:Swift_Action}迅捷动作{/g}激活，获得反射闪避，持续 1 分钟。\n" +
            "• 狂暴（特异能力）：以一个{g|Encyclopedia:Free_Action}自由动作{/g}激活，如同野蛮人狂暴一样进入狂暴状态，持续 3 + 体质调整值轮。\n" +
            "• 制裁（特异能力）：以一个{g|Encyclopedia:Swift_Action}迅捷动作{/g}对任意敌人发动制裁（无视目标阵营），{g|Encyclopedia:Attack}攻击检定{/g}与偏斜 AC 获得魅力调整值加值，{g|Encyclopedia:Damage}伤害检定{/g}获得等于模仿士等级的加值。\n" +
            "• 偷袭（特异能力）：以一个{g|Encyclopedia:Swift_Action}迅捷动作{/g}激活，持续 1 分钟，获得每 3 模仿士等级 +1d6 的偷袭伤害。\n" +
            "• 引导能量（超自然能力）：以一个{g|Encyclopedia:Standard_Actions}标准动作{/g}引导正能量或负能量（自由选择治疗或伤害，按模仿士等级计算骰数与豁免 DC）。";

        private const string BoonDescription =
            "从 4 级起，当你处于任意专攻方向下时，可选择一项属性值获得 +2 表现加值（7 级提升为 +4，10 级提升为 +6）。";

        private const string DoubleAptitudeDescription =
            "从 7 级起，你可以同时维持两个不同的专攻方向。若在已激活两个方向时激活第三个不同方向，最早激活的方向将被替换；每次激活或切换仍正常消耗每日使用次数。";

        private const string RapidRefocusDescription =
            "从 8 级起，切换专攻方向所需的动作由{g|Encyclopedia:Full_Round_Action}整轮动作{/g}缩短为{g|Encyclopedia:Move_Action}移动动作{/g}。";

        internal static string T(string token) => "Chameleon" + token;

        internal static BlueprintCharacterClass Class { get; private set; }
        internal static BlueprintSpellbook ArcaneSpellbook { get; private set; }
        internal static BlueprintSpellbook DivineSpellbook { get; private set; }
        internal static BlueprintBuff ArcaneFocusBuff { get; private set; }
        internal static BlueprintBuff CombatFocusBuff { get; private set; }
        internal static BlueprintBuff DivineFocusBuff { get; private set; }
        internal static BlueprintBuff StealthFocusBuff { get; private set; }
        internal static BlueprintFeature DoubleAptitudeFeature { get; private set; }
        internal static BlueprintFeature RapidRefocusFeature { get; private set; }
        internal static BlueprintFeature TrapfindingFeature { get; private set; }
        internal static BlueprintBuff[] FocusBuffs { get; private set; }
        internal static BlueprintAbility[] FocusAbilities { get; private set; }

        private static TN Native<TN>(BlueprintsCache cache, string id) where TN : SimpleBlueprint
            => cache.Load(BlueprintGuid.Parse(id)) as TN
               ?? throw new InvalidOperationException("Chameleon native dependency missing: " + id);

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

        private static BlueprintSpellsTable BuildDailyTable(PsychicAssets f)
        {
            var entries = DailySpellsTable.Select(row => new SpellsLevelEntry { Count = row.ToArray() }).ToArray();
            return f.Add(new BlueprintSpellsTable { Levels = entries }, T("SpellsPerDay"), "", "");
        }

        private static BlueprintSpellList MergeSpellLists(
            PsychicAssets f, BlueprintsCache cache, string token, string[] sourceIds)
        {
            var seenByLevel = new HashSet<BlueprintGuid>[7];
            var listByLevel = new List<BlueprintAbilityReference>[7];
            for (int lvl = 0; lvl <= 6; lvl++)
            {
                seenByLevel[lvl] = new HashSet<BlueprintGuid>();
                listByLevel[lvl] = new List<BlueprintAbilityReference>();
            }

            foreach (var id in sourceIds)
            {
                if (!(cache.Load(BlueprintGuid.Parse(id)) is BlueprintSpellList src) || src.SpellsByLevel == null)
                    continue;
                foreach (var entry in src.SpellsByLevel)
                {
                    if (entry == null || entry.SpellLevel < 1 || entry.SpellLevel > 6) continue;
                    var refs = entry.SpellsRefs;
                    if (refs == null) continue;
                    foreach (var r in refs)
                    {
                        if (r == null) continue;
                        var sp = r.Get();
                        if (sp == null || !seenByLevel[entry.SpellLevel].Add(sp.AssetGuid)) continue;
                        listByLevel[entry.SpellLevel].Add(Ref<BlueprintAbilityReference>(sp));
                    }
                }
            }

            var levels = new SpellLevelList[7];
            for (int lvl = 0; lvl <= 6; lvl++)
            {
                var sl = new SpellLevelList(lvl);
                Set(sl, "m_Spells", listByLevel[lvl]);
                levels[lvl] = sl;
            }
            return f.Add(new BlueprintSpellList { SpellsByLevel = levels }, T(token), "", "");
        }

        internal static void Register(BlueprintsCache cache)
        {
            if (cache.Load(Id(T("ClassAsset"))) is BlueprintCharacterClass existingClass)
            {
                Class = existingClass;
                ArcaneSpellbook = cache.Load(Id(T("ArcaneSpellbook"))) as BlueprintSpellbook;
                DivineSpellbook = cache.Load(Id(T("DivineSpellbook"))) as BlueprintSpellbook;
                ArcaneFocusBuff = cache.Load(Id(T("ArcaneFocusBuff"))) as BlueprintBuff;
                CombatFocusBuff = cache.Load(Id(T("CombatFocusBuff"))) as BlueprintBuff;
                DivineFocusBuff = cache.Load(Id(T("DivineFocusBuff"))) as BlueprintBuff;
                StealthFocusBuff = cache.Load(Id(T("StealthFocusBuff"))) as BlueprintBuff;
                DoubleAptitudeFeature = cache.Load(Id(T("DoubleAptitude"))) as BlueprintFeature;
                RapidRefocusFeature = cache.Load(Id(T("RapidRefocus"))) as BlueprintFeature;
                TrapfindingFeature = cache.Load(BlueprintGuid.Parse(TrapfindingId)) as BlueprintFeature;
                FocusBuffs = new[] { ArcaneFocusBuff, CombatFocusBuff, DivineFocusBuff, StealthFocusBuff };
                FocusAbilities = new[]
                {
                    cache.Load(Id(T("ArcaneFocusAbility"))) as BlueprintAbility,
                    cache.Load(Id(T("CombatFocusAbility"))) as BlueprintAbility,
                    cache.Load(Id(T("DivineFocusAbility"))) as BlueprintAbility,
                    cache.Load(Id(T("StealthFocusAbility"))) as BlueprintAbility
                };
                return;
            }

            var f = new PsychicAssets(cache);
            var rogue = Native<BlueprintCharacterClass>(cache, RogueClassId);
            var wizard = Native<BlueprintCharacterClass>(cache, WizardClassId);
            var cleric = Native<BlueprintCharacterClass>(cache, ClericClassId);
            var wizardBook = Native<BlueprintSpellbook>(cache, WizardSpellbookId);
            var clericBook = Native<BlueprintSpellbook>(cache, ClericSpellbookId);
            var babMedium = Native<BlueprintStatProgression>(cache, BABMediumId);
            var savesLow = Native<BlueprintStatProgression>(cache, SavesLowId);
            var root = Native<BlueprintRoot>(cache, RootId);
            var basicFeats = Native<BlueprintFeatureSelection>(cache, BasicFeatSelectionId);

            if (root.Progression == null)
                throw new InvalidOperationException("Chameleon native root progression missing.");

            // Prerequisites
            var human = Native<BlueprintFeature>(cache, HumanRaceId);
            var halfElf = Native<BlueprintFeature>(cache, HalfElfRaceId);
            var halfOrc = Native<BlueprintFeature>(cache, HalfOrcRaceId);
            var raceReq = new PrerequisiteFeaturesFromList
            {
                name = "ChameleonRequiresRace",
                Amount = 1,
                Group = Prerequisite.GroupType.All
            };
            Set(raceReq, "m_Features", new[]
            {
                Ref<BlueprintFeatureReference>(human),
                Ref<BlueprintFeatureReference>(halfElf),
                Ref<BlueprintFeatureReference>(halfOrc)
            });

            var specialReq = new ChameleonSpecialPrerequisite
            {
                name = "ChameleonRequiresSpecial",
                Group = Prerequisite.GroupType.All,
                FastLearner = Ref<BlueprintFeatureReference>(Native<BlueprintFeature>(cache, FastLearnerId)),
                HumanSkilled = Ref<BlueprintFeatureReference>(Native<BlueprintFeature>(cache, HumanSkilledId)),
                SkillFocusSelection = Ref<BlueprintFeatureSelectionReference>(Native<BlueprintFeatureSelection>(cache, SkillFocusSelectionId))
            };

            Class = f.Add(new BlueprintCharacterClass
            {
                LocalizedName = Text(T("Class"), "name", "模仿士"),
                LocalizedDescription = Text(T("Class"), "description", ClassDescription),
                LocalizedDescriptionShort = Text(T("Class"), "short", ClassShortDescription),
                SkillPoints = 4,
                PrestigeClass = true,
                HideInUI = false,
                ClassSkills = new[]
                {
                    StatType.SkillPersuasion,
                    StatType.SkillKnowledgeArcana,
                    StatType.SkillLoreNature,
                    StatType.SkillUseMagicDevice,
                    StatType.SkillPerception,
                    StatType.SkillAthletics
                },
                IsArcaneCaster = false,
                IsDivineCaster = false,
                RecommendedAttributes = new[] { StatType.Intelligence, StatType.Wisdom, StatType.Charisma },
                NotRecommendedAttributes = Array.Empty<StatType>(),
                PrimaryColor = rogue.PrimaryColor,
                SecondaryColor = rogue.SecondaryColor,
                StartingGold = rogue.StartingGold,
                MaleEquipmentEntities = rogue.MaleEquipmentEntities,
                FemaleEquipmentEntities = rogue.FemaleEquipmentEntities,
                ComponentsArray = new BlueprintComponent[]
                {
                    raceReq,
                    new PrerequisiteStatValue { Stat = StatType.SkillStealth, Value = 5 },
                    new PrerequisiteStatValue { Stat = StatType.SkillThievery, Value = 5 },
                    new PrerequisiteStatValue { Stat = StatType.SkillPerception, Value = 1 },
                    new PrerequisiteStatValue { Stat = StatType.SkillKnowledgeArcana, Value = 1 },
                    specialReq
                }
            }, T("ClassAsset"), "", "");

            Set(Class, "HitDie", Get(rogue, "HitDie"));
            Set(Class, "m_BaseAttackBonus", Ref<BlueprintStatProgressionReference>(babMedium));
            Set(Class, "m_FortitudeSave", Ref<BlueprintStatProgressionReference>(savesLow));
            Set(Class, "m_ReflexSave", Ref<BlueprintStatProgressionReference>(savesLow));
            Set(Class, "m_WillSave", Ref<BlueprintStatProgressionReference>(savesLow));
            foreach (var field in new[] { "m_StartingItems", "m_EquipmentEntities", "m_Difficulty" })
                Set(Class, field, Get(rogue, field));
            Set(Class, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());

            // Spellbooks (Arcane & Divine)
            var dailyTable = BuildDailyTable(f);
            var arcaneList = MergeSpellLists(f, cache, "ArcaneSpellList", new[] { WizardSpellListId, BardSpellListId, MagusSpellListId, WitchSpellListId });
            var divineList = MergeSpellLists(f, cache, "DivineSpellList", new[] { ClericSpellListId, DruidSpellListId, PaladinSpellListId, RangerSpellListId, InquisitorSpellListId });

            ArcaneSpellbook = f.Clone(wizardBook, T("ArcaneSpellbook"), "模仿士奥术法术", ArcaneFocusDescription);
            ArcaneSpellbook.Name = Text(T("ArcaneSpellbook"), "name", "模仿士奥术法术");
            ArcaneSpellbook.CastingAttribute = StatType.Intelligence;
            ArcaneSpellbook.Spontaneous = false;
            ArcaneSpellbook.AllSpellsKnown = true;
            ArcaneSpellbook.CanCopyScrolls = false;
            ArcaneSpellbook.IsArcane = true;
            ArcaneSpellbook.CasterLevelModifier = 0;
            ArcaneSpellbook.CantripsType = CantripsType.Cantrips;
            Set(ArcaneSpellbook, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(Class));
            Set(ArcaneSpellbook, "m_SpellsPerDay", Ref<BlueprintSpellsTableReference>(dailyTable));
            Set(ArcaneSpellbook, "m_SpellsKnown", null);
            Set(ArcaneSpellbook, "m_SpellList", Ref<BlueprintSpellListReference>(arcaneList));

            DivineSpellbook = f.Clone(clericBook, T("DivineSpellbook"), "模仿士神术法术", DivineFocusDescription);
            DivineSpellbook.Name = Text(T("DivineSpellbook"), "name", "模仿士神术法术");
            DivineSpellbook.CastingAttribute = StatType.Wisdom;
            DivineSpellbook.Spontaneous = false;
            DivineSpellbook.AllSpellsKnown = true;
            DivineSpellbook.CanCopyScrolls = false;
            DivineSpellbook.IsArcane = false;
            DivineSpellbook.CasterLevelModifier = 0;
            DivineSpellbook.CantripsType = CantripsType.Orisions;
            Set(DivineSpellbook, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(Class));
            Set(DivineSpellbook, "m_SpellsPerDay", Ref<BlueprintSpellsTableReference>(dailyTable));
            Set(DivineSpellbook, "m_SpellsKnown", null);
            Set(DivineSpellbook, "m_SpellList", Ref<BlueprintSpellListReference>(divineList));

            // 1. Proficiencies
            var simpleProf = Native<BlueprintFeature>(cache, SimpleWeaponProficiencyId);
            var lightProf = Native<BlueprintFeature>(cache, LightArmorProficiencyId);
            var medProf = Native<BlueprintFeature>(cache, MediumArmorProficiencyId);
            var heavyProf = Native<BlueprintFeature>(cache, HeavyArmorProficiencyId);
            var shieldProf = Native<BlueprintFeature>(cache, ShieldsProficiencyId);
            var profFeature = f.Feature(T("Proficiencies"), "模仿士武器与防具擅长",
                "擅长所有简易武器、轻甲、中甲、重甲以及普通盾牌（不含塔盾）。",
                Facts(simpleProf, lightProf, medProf, heavyProf, shieldProf));
            profFeature.IsClassFeature = true;
            if (shieldProf.Icon != null) Set(profFeature, "m_Icon", shieldProf.Icon);

            // 2. Aptitude Focus (1st, 5th, 10th)
            var focusResource = f.Add(new BlueprintAbilityResource(), T("FocusResource"), "专攻方向每日次数", AptitudeFocusDescription);
            var focusMax = Get(focusResource, "m_MaxAmount");
            Set(focusMax, "BaseValue", 1);
            Set(focusMax, "IncreasedByLevelStartPlusDivStep", true);
            Set(focusMax, "StartingLevel", 5);
            Set(focusMax, "StartingIncrease", 1);
            Set(focusMax, "LevelStep", 5);
            Set(focusMax, "PerStepIncrease", 1);
            Set(focusMax, "m_ClassDiv", new[] { Ref<BlueprintCharacterClassReference>(Class) });
            Set(focusMax, "m_Class", Array.Empty<BlueprintCharacterClassReference>());
            Set(focusMax, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());
            Set(focusMax, "m_ArchetypesDiv", Array.Empty<BlueprintArchetypeReference>());
            Set(focusResource, "m_MaxAmount", focusMax);
            Set(focusResource, "m_Min", 1);

            var focusBonusRank = new ContextRankConfig { name = "ChameleonFocusBonusRank" };
            SetEnum(focusBonusRank, "m_BaseValueType", "ClassLevel");
            SetEnum(focusBonusRank, "m_Progression", "Custom");
            Set(focusBonusRank, "m_Class", new[] { Ref<BlueprintCharacterClassReference>(Class) });
            var customType = AccessTools.Field(focusBonusRank.GetType(), "m_CustomProgression").FieldType.GetElementType();
            var customArr = Array.CreateInstance(customType, 2);
            var e1 = Activator.CreateInstance(customType); Set(e1, "BaseValue", 4); Set(e1, "ProgressionValue", 2); customArr.SetValue(e1, 0);
            var e2 = Activator.CreateInstance(customType); Set(e2, "BaseValue", 10); Set(e2, "ProgressionValue", 4); customArr.SetValue(e2, 1);
            Set(focusBonusRank, "m_CustomProgression", customArr);

            ContextValue RankVal() => new ContextValue { ValueType = ContextValueType.Rank, ValueRank = AbilityRankType.Default };

            ArcaneFocusBuff = f.Buff(T("ArcaneFocusBuff"), "奥术专攻", ArcaneFocusDescription,
                CopyData(focusBonusRank),
                new ChameleonFocusActionBarSync { name = "ChameleonArcaneBarSync" },
                new AddContextStatBonus { name = "ChameleonArcaneSkill", Stat = StatType.SkillKnowledgeArcana, Descriptor = ModifierDescriptor.Competence, Multiplier = 1, Value = RankVal() },
                new AddContextStatBonus { name = "ChameleonArcaneWill", Stat = StatType.SaveWill, Descriptor = ModifierDescriptor.Competence, Multiplier = 1, Value = RankVal() });
            ArcaneFocusBuff.Stacking = StackingType.Replace;
            if (wizard.Icon != null) Set(ArcaneFocusBuff, "m_Icon", wizard.Icon);

            var martialProfFeat = Native<BlueprintFeature>(cache, "203992ef5b35c864390b4e4a1e200629"); // MartialWeaponProficiency
            CombatFocusBuff = f.Buff(T("CombatFocusBuff"), "战斗专攻", CombatFocusDescription,
                CopyData(focusBonusRank),
                Facts(martialProfFeat),
                new AddContextStatBonus { name = "ChameleonCombatAtk", Stat = StatType.AdditionalAttackBonus, Descriptor = ModifierDescriptor.Competence, Multiplier = 1, Value = RankVal() },
                new AddContextStatBonus { name = "ChameleonCombatDmg", Stat = StatType.AdditionalDamage, Descriptor = ModifierDescriptor.Competence, Multiplier = 1, Value = RankVal() },
                new AddContextStatBonus { name = "ChameleonCombatFort", Stat = StatType.SaveFortitude, Descriptor = ModifierDescriptor.Competence, Multiplier = 1, Value = RankVal() });
            CombatFocusBuff.Stacking = StackingType.Replace;

            DivineFocusBuff = f.Buff(T("DivineFocusBuff"), "神术专攻", DivineFocusDescription,
                CopyData(focusBonusRank),
                new ChameleonFocusActionBarSync { name = "ChameleonDivineBarSync" },
                new AddContextStatBonus { name = "ChameleonDivineSkill", Stat = StatType.SkillLoreReligion, Descriptor = ModifierDescriptor.Competence, Multiplier = 1, Value = RankVal() },
                new AddContextStatBonus { name = "ChameleonDivineFort", Stat = StatType.SaveFortitude, Descriptor = ModifierDescriptor.Competence, Multiplier = 1, Value = RankVal() },
                new AddContextStatBonus { name = "ChameleonDivineWill", Stat = StatType.SaveWill, Descriptor = ModifierDescriptor.Competence, Multiplier = 1, Value = RankVal() });
            DivineFocusBuff.Stacking = StackingType.Replace;
            if (cleric.Icon != null) Set(DivineFocusBuff, "m_Icon", cleric.Icon);

            var trapfinding = TrapfindingFeature = Native<BlueprintFeature>(cache, TrapfindingId);
            var uncannyDodge = Native<BlueprintFeature>(cache, UncannyDodgeId);
            StealthFocusBuff = f.Buff(T("StealthFocusBuff"), "潜藏专攻", StealthFocusDescription,
                CopyData(focusBonusRank),
                new ChameleonStealthTrapfindingSync { name = "ChameleonStealthTrapfindingSync" },
                Facts(trapfinding, uncannyDodge),
                new AddContextStatBonus { name = "ChameleonStealthThievery", Stat = StatType.SkillThievery, Descriptor = ModifierDescriptor.Competence, Multiplier = 1, Value = RankVal() },
                new AddContextStatBonus { name = "ChameleonStealthStealth", Stat = StatType.SkillStealth, Descriptor = ModifierDescriptor.Competence, Multiplier = 1, Value = RankVal() },
                new AddContextStatBonus { name = "ChameleonStealthPerception", Stat = StatType.SkillPerception, Descriptor = ModifierDescriptor.Competence, Multiplier = 1, Value = RankVal() },
                new AddContextStatBonus { name = "ChameleonStealthRef", Stat = StatType.SaveReflex, Descriptor = ModifierDescriptor.Competence, Multiplier = 1, Value = RankVal() });
            StealthFocusBuff.Stacking = StackingType.Replace;
            if (rogue.Icon != null) Set(StealthFocusBuff, "m_Icon", rogue.Icon);

            FocusBuffs = new[] { ArcaneFocusBuff, CombatFocusBuff, DivineFocusBuff, StealthFocusBuff };

            BlueprintAbility BuildFocusAbility(string token, string name, string desc, BlueprintBuff buff, UnityEngine.Sprite icon)
            {
                var cost = new AbilityResourceLogic { name = "ChameleonFocusCost" + token, Amount = 1 };
                Set(cost, "m_IsSpendResource", true);
                Set(cost, "m_RequiredResource", Ref<BlueprintAbilityResourceReference>(focusResource));

                var ab = f.Ability(token, name, desc,
                    AbilityType.Extraordinary, UnitCommand.CommandType.Standard, AbilityRange.Personal,
                    cost,
                    new ChameleonFocusCasterRestriction { Buff = Ref<BlueprintBuffReference>(buff) },
                    Run(new ContextActionChameleonFocus { Buff = Ref<BlueprintBuffReference>(buff) }));
                Set(ab, "m_IsFullRoundAction", true);
                ab.NotOffensive = true;
                ab.SpellResistance = false;
                if (icon != null) Set(ab, "m_Icon", icon);
                return ab;
            }

            var arcaneAb = BuildFocusAbility(T("ArcaneFocusAbility"), "专攻方向：奥术专攻", ArcaneFocusDescription, ArcaneFocusBuff, wizard.Icon);
            var combatAb = BuildFocusAbility(T("CombatFocusAbility"), "专攻方向：战斗专攻", CombatFocusDescription, CombatFocusBuff, shieldProf.Icon);
            var divineAb = BuildFocusAbility(T("DivineFocusAbility"), "专攻方向：神术专攻", DivineFocusDescription, DivineFocusBuff, cleric.Icon);
            var stealthAb = BuildFocusAbility(T("StealthFocusAbility"), "专攻方向：潜藏专攻", StealthFocusDescription, StealthFocusBuff, rogue.Icon);
            FocusAbilities = new[] { arcaneAb, combatAb, divineAb, stealthAb };

            var focusParent = f.Ability(T("FocusParentAbility"), "专攻方向", AptitudeFocusDescription,
                AbilityType.Extraordinary, UnitCommand.CommandType.Standard, AbilityRange.Personal);
            Set(focusParent, "m_IsFullRoundAction", true);
            focusParent.NotOffensive = true;
            var variants = new AbilityVariants();
            Set(variants, "m_Variants", FocusAbilities.Select(Ref<BlueprintAbilityReference>).ToArray());
            focusParent.ComponentsArray = new BlueprintComponent[] { variants };
            if (wizard.Icon != null) Set(focusParent, "m_Icon", wizard.Icon);

            var aptitudeFeature = f.Feature(T("AptitudeFocus"), "专攻方向", AptitudeFocusDescription,
                Grant(focusResource),
                Facts(focusParent),
                new ChameleonRuntimeComponent
                {
                    name = "ChameleonRuntimeComponent",
                    ChameleonClass = Ref<BlueprintCharacterClassReference>(Class),
                    ArcaneSpellbook = Ref<BlueprintSpellbookReference>(ArcaneSpellbook),
                    DivineSpellbook = Ref<BlueprintSpellbookReference>(DivineSpellbook)
                });
            aptitudeFeature.IsClassFeature = true;
            if (wizard.Icon != null) Set(aptitudeFeature, "m_Icon", wizard.Icon);

            // 3. Bonus Feat (2nd) -> use BasicFeatSelection
            // 4. Mimic Class Feature (3rd, 6th, 9th)
            var mimicFeature = BuildMimicClassFeature(f, cache);

            // 5. Ability Boon (4th, 7th, 10th)
            var boonFeature = BuildAbilityBoonFeature(f, cache);

            // 6. Double Aptitude (7th) & Rapid Refocus (8th)
            DoubleAptitudeFeature = f.Feature(T("DoubleAptitude"), "双重方向", DoubleAptitudeDescription);
            DoubleAptitudeFeature.IsClassFeature = true;

            RapidRefocusFeature = f.Feature(T("RapidRefocus"), "快速转换", RapidRefocusDescription);
            RapidRefocusFeature.IsClassFeature = true;

            // Level Entries (1..10)
            var entries = Enumerable.Range(1, 10).Select(level =>
            {
                var list = new List<BlueprintFeatureBase>();
                if (level == 1) { list.Add(profFeature); list.Add(aptitudeFeature); }
                if (level == 2) list.Add(basicFeats);
                if (level == 3) list.Add(mimicFeature);
                if (level == 4) list.Add(boonFeature);
                if (level == 7) list.Add(DoubleAptitudeFeature);
                if (level == 8) list.Add(RapidRefocusFeature);
                return Entry(level, list.ToArray());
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
                Ref<BlueprintFeatureBaseReference>(profFeature),
                Ref<BlueprintFeatureBaseReference>(aptitudeFeature)
            });
            Set(Class, "m_Progression", Ref<BlueprintProgressionReference>(progression));

            var assets = f.Assets.Values.ToArray();
            foreach (var bp in assets) PsychicRepairComponents.UniqueNames(bp);
            f.Enable();
            var existing = assets.Select(bp => cache.Load(bp.AssetGuid)).ToArray();
            for (int i = 0; i < assets.Length; i++)
                if (existing[i] != null && existing[i].GetType() != assets[i].GetType())
                    throw new InvalidOperationException("Chameleon GUID belongs to unexpected content: " + assets[i].AssetGuid);
            if (existing.Any(bp => bp != null) && existing.Any(bp => bp == null))
                throw new InvalidOperationException("Chameleon registration is only partially present.");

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
        }

        private static BlueprintFeature BuildMimicClassFeature(PsychicAssets f, BlueprintsCache cache)
        {
            var mimicRes = f.Add(new BlueprintAbilityResource(), T("MimicResource"), "模仿职业特性每日次数", MimicDescription);
            var maxAmt = Get(mimicRes, "m_MaxAmount");
            Set(maxAmt, "BaseValue", 1);
            Set(maxAmt, "IncreasedByLevelStartPlusDivStep", true);
            Set(maxAmt, "StartingLevel", 6);
            Set(maxAmt, "StartingIncrease", 1);
            Set(maxAmt, "LevelStep", 3);
            Set(maxAmt, "PerStepIncrease", 1);
            Set(maxAmt, "m_ClassDiv", new[] { Ref<BlueprintCharacterClassReference>(Class) });
            Set(maxAmt, "m_Class", Array.Empty<BlueprintCharacterClassReference>());
            Set(maxAmt, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());
            Set(maxAmt, "m_ArchetypesDiv", Array.Empty<BlueprintArchetypeReference>());
            Set(mimicRes, "m_MaxAmount", maxAmt);
            Set(mimicRes, "m_Min", 1);

            AbilityResourceLogic Cost()
            {
                var c = new AbilityResourceLogic { name = "ChameleonMimicCost", Amount = 1 };
                Set(c, "m_IsSpendResource", true);
                Set(c, "m_RequiredResource", Ref<BlueprintAbilityResourceReference>(mimicRes));
                return c;
            }

            // 1) Evasion (Swift, 1 minute)
            var evasionNative = Native<BlueprintFeature>(cache, EvasionId);
            var evasionMech = new Evasion { name = "ChameleonEvasionMech", SavingThrow = SavingThrowType.Reflex };
            var evasionBuff = f.Buff(T("MimicEvasionBuff"), "模仿：反射闪避", "获得反射闪避，持续 1 分钟。", evasionMech);
            evasionBuff.Stacking = StackingType.Replace;
            if (evasionNative.Icon != null) Set(evasionBuff, "m_Icon", evasionNative.Icon);
            var evasionAb = f.Ability(T("MimicEvasionAbility"), "模仿：反射闪避", "{g|Encyclopedia:Swift_Action}迅捷动作{/g}激活反射闪避，持续 1 分钟。",
                AbilityType.Extraordinary, UnitCommand.CommandType.Swift, AbilityRange.Personal,
                Cost(),
                Run(Apply(evasionBuff, 1, DurationRate.Minutes, toCaster: true, fromSpell: false)));
            evasionAb.NotOffensive = true;
            if (evasionNative.Icon != null) Set(evasionAb, "m_Icon", evasionNative.Icon);

            // 2) Rage (Free/Standard, 3 + CON mod rounds)
            var rageNative = Native<BlueprintBuff>(cache, StandartRageBuffId);
            var rageToggle = Native<BlueprintActivatableAbility>(cache, RageToggleAbilityId);
            var rageBuff = f.Clone(rageNative, T("MimicRageBuff"), "模仿：狂暴", "如同野蛮人狂暴，持续 3 + 体质调整值 轮。");
            var rageAb = f.Ability(T("MimicRageAbility"), "模仿：狂暴", "激活狂暴，持续 3 + 体质调整值 轮。",
                AbilityType.Extraordinary, UnitCommand.CommandType.Free, AbilityRange.Personal,
                Cost(),
                Run(new ContextActionChameleonRage { RageBuff = Ref<BlueprintBuffReference>(rageBuff) }));
            rageAb.NotOffensive = true;
            if (rageToggle.Icon != null) Set(rageAb, "m_Icon", rageToggle.Icon);

            // 3) Smite (Swift, ignores alignment)
            var smiteNative = Native<BlueprintAbility>(cache, SmiteEvilAbilityId);
            var smiteBuffNative = Native<BlueprintBuff>(cache, SmiteEvilBuffId);
            var smiteBuff = f.Clone(smiteBuffNative, T("MimicSmiteBuff"), "模仿：制裁", "{g|Encyclopedia:Attack}攻击检定{/g}与偏斜 AC 获得魅力加值，伤害获得模仿士等级加值。");
            foreach (var c in smiteBuff.ComponentsArray)
                if (c is ContextRankConfig && AccessTools.Field(c.GetType(), "m_Class") != null)
                    Set(c, "m_Class", new[] { Ref<BlueprintCharacterClassReference>(Class) });

            var smiteApply = new ContextActionApplyBuff
            {
                name = "ChameleonSmiteApply",
                IsFromSpell = false,
                ToCaster = false,
                IsNotDispelable = true,
                DurationValue = new ContextDurationValue { Rate = DurationRate.Minutes, DiceType = DiceType.Zero, DiceCountValue = 0, BonusValue = 1440 }
            };
            Set(smiteApply, "Permanent", true);
            Set(smiteApply, "m_Buff", Ref<BlueprintBuffReference>(smiteBuff));

            var smiteAb = f.Clone(smiteNative, T("MimicSmiteAbility"), "模仿：制裁", "{g|Encyclopedia:Swift_Action}迅捷动作{/g}，无视阵营对任意敌人发动制裁。");
            smiteAb.ComponentsArray = (smiteAb.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                .Where(c => c.GetType().Name != "AbilityCasterAlignment"
                         && c.GetType().Name != "AbilityTargetHasFact"
                         && !(c is AbilityResourceLogic)
                         && !(c is AbilityEffectRunAction))
                .Concat(new BlueprintComponent[]
                {
                    Cost(),
                    new ChameleonNotSmitedRestriction { SmiteBuff = Ref<BlueprintBuffReference>(smiteBuff) },
                    Run(smiteApply)
                })
                .ToArray();
            foreach (var c in smiteAb.ComponentsArray.OfType<ContextRankConfig>())
                if (AccessTools.Field(c.GetType(), "m_Class") != null)
                    Set(c, "m_Class", new[] { Ref<BlueprintCharacterClassReference>(Class) });

            // 4) Sneak Attack (Swift, 1 minute, floor(level / 3) d6)
            var sneakNative = Native<BlueprintFeature>(cache, SneakAttackId);
            var sneakRank = new ContextRankConfig { name = "ChameleonSneakRank" };
            SetEnum(sneakRank, "m_BaseValueType", "ClassLevel");
            SetEnum(sneakRank, "m_Progression", "DivStep");
            Set(sneakRank, "m_StepLevel", 3);
            Set(sneakRank, "m_Class", new[] { Ref<BlueprintCharacterClassReference>(Class) });
            var sneakBuff = f.Buff(T("MimicSneakBuff"), "模仿：偷袭", "获得每 3 模仿士等级 +1d6 偷袭伤害，持续 1 分钟。",
                sneakRank,
                new AddContextStatBonus
                {
                    name = "ChameleonSneakBonus",
                    Stat = StatType.SneakAttack,
                    Descriptor = ModifierDescriptor.UntypedStackable,
                    Multiplier = 1,
                    Value = new ContextValue { ValueType = ContextValueType.Rank }
                });
            sneakBuff.Stacking = StackingType.Replace;
            if (sneakNative.Icon != null) Set(sneakBuff, "m_Icon", sneakNative.Icon);
            var sneakAb = f.Ability(T("MimicSneakAbility"), "模仿：偷袭", "{g|Encyclopedia:Swift_Action}迅捷动作{/g}激活偷袭能力，持续 1 分钟。",
                AbilityType.Extraordinary, UnitCommand.CommandType.Swift, AbilityRange.Personal,
                Cost(),
                Run(Apply(sneakBuff, 1, DurationRate.Minutes, toCaster: true, fromSpell: false)));
            sneakAb.NotOffensive = true;
            if (sneakNative.Icon != null) Set(sneakAb, "m_Icon", sneakNative.Icon);

            // 5) Channel Energy (4 variants)
            var channelSpecs = new[]
            {
                (ChannelPositiveHealId, "PosHeal", "模仿：引导正能量（治疗活物）"),
                (ChannelPositiveHarmId, "PosHarm", "模仿：引导正能量（伤害不死）"),
                (ChannelNegativeHarmId, "NegHarm", "模仿：引导负能量（伤害活物）"),
                (ChannelNegativeHealId, "NegHeal", "模仿：引导负能量（治疗不死）")
            };
            var channelVariants = new List<BlueprintAbility>();
            foreach (var (id, tok, title) in channelSpecs)
            {
                var donor = Native<BlueprintAbility>(cache, id);
                var ab = f.Clone(donor, T("MimicChannel" + tok), title, MimicDescription);
                var chRank = new ContextRankConfig { name = "ChameleonChannelRank" };
                SetEnum(chRank, "m_BaseValueType", "ClassLevel");
                SetEnum(chRank, "m_Progression", "OnePlusDiv2");
                Set(chRank, "m_Class", new[] { Ref<BlueprintCharacterClassReference>(Class) });
                var chParams = new ContextCalculateAbilityParamsBasedOnClass { name = "ChameleonChannelParams", StatType = StatType.Charisma };
                Set(chParams, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(Class));

                ab.ComponentsArray = (ab.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                    .Where(c => !(c is AbilityResourceLogic) && !(c is ContextRankConfig) && !(c is ContextCalculateAbilityParamsBasedOnClass))
                    .Concat(new BlueprintComponent[] { Cost(), chRank, chParams })
                    .ToArray();
                channelVariants.Add(ab);
            }

            var channelPosFeature = Native<BlueprintFeature>(cache, ChannelPositiveFeatureId);
            var channelParent = f.Ability(T("MimicChannelParent"), "模仿：引导能量", MimicDescription,
                AbilityType.Supernatural, UnitCommand.CommandType.Standard, AbilityRange.Personal);
            var chVarComp = new AbilityVariants();
            Set(chVarComp, "m_Variants", channelVariants.Select(Ref<BlueprintAbilityReference>).ToArray());
            channelParent.ComponentsArray = new BlueprintComponent[] { chVarComp };
            if (channelPosFeature.Icon != null) Set(channelParent, "m_Icon", channelPosFeature.Icon);

            var feature = f.Feature(T("MimicClassFeature"), "模仿职业特性", MimicDescription,
                Grant(mimicRes),
                Facts(evasionAb, rageAb, smiteAb, sneakAb, channelParent));
            feature.IsClassFeature = true;
            if (evasionNative.Icon != null) Set(feature, "m_Icon", evasionNative.Icon);
            return feature;
        }

        private static BlueprintFeature BuildAbilityBoonFeature(PsychicAssets f, BlueprintsCache cache)
        {
            var stats = new[]
            {
                (StatType.Strength, "Str", "力量"),
                (StatType.Dexterity, "Dex", "敏捷"),
                (StatType.Constitution, "Con", "体质"),
                (StatType.Intelligence, "Int", "智力"),
                (StatType.Wisdom, "Wis", "感知"),
                (StatType.Charisma, "Cha", "魅力")
            };

            var boonRank = new ContextRankConfig { name = "ChameleonBoonRank" };
            SetEnum(boonRank, "m_BaseValueType", "ClassLevel");
            SetEnum(boonRank, "m_Progression", "Custom");
            Set(boonRank, "m_Class", new[] { Ref<BlueprintCharacterClassReference>(Class) });
            var customType = AccessTools.Field(boonRank.GetType(), "m_CustomProgression").FieldType.GetElementType();
            var customArr = Array.CreateInstance(customType, 3);
            var b1 = Activator.CreateInstance(customType); Set(b1, "BaseValue", 6); Set(b1, "ProgressionValue", 2); customArr.SetValue(b1, 0);
            var b2 = Activator.CreateInstance(customType); Set(b2, "BaseValue", 9); Set(b2, "ProgressionValue", 4); customArr.SetValue(b2, 1);
            var b3 = Activator.CreateInstance(customType); Set(b3, "BaseValue", 10); Set(b3, "ProgressionValue", 6); customArr.SetValue(b3, 2);
            Set(boonRank, "m_CustomProgression", customArr);

            var toggles = new List<BlueprintActivatableAbility>();
            var fallbackIcon = (cache.Load(BlueprintGuid.Parse(DisguiseIconId)) as BlueprintUnitFact)?.Icon;

            foreach (var (stat, tok, label) in stats)
            {
                var buff = f.Buff(T("Boon" + tok + "Buff"), "属性增强：" + label, BoonDescription,
                    CopyData(boonRank),
                    new ChameleonBoonStatComponent { name = "ChameleonBoonStat_" + tok, Stat = stat });
                buff.Stacking = StackingType.Replace;
                if (fallbackIcon != null) Set(buff, "m_Icon", fallbackIcon);

                var toggle = f.Add(new BlueprintActivatableAbility
                {
                    ActivationType = AbilityActivationType.Immediately,
                    DeactivateImmediately = true,
                    DoNotTurnOffOnRest = true,
                    Group = ActivatableAbilityGroup.None,
                    WeightInGroup = 1,
                    HiddenInUI = true,
                    ActionBarAutoFillIgnored = true,
                    ComponentsArray = Array.Empty<BlueprintComponent>()
                }, T("Boon" + tok + "Toggle"), "属性增强：" + label, BoonDescription);
                Set(toggle, "m_Buff", Ref<BlueprintBuffReference>(buff));
                if (fallbackIcon != null) Set(toggle, "m_Icon", fallbackIcon);
                toggles.Add(toggle);
            }

            var boonVariants = new ActivatableAbilityVariants { name = "ChameleonBoonVariants" };
            Set(boonVariants, "m_Variants", toggles.Select(Ref<BlueprintActivatableAbilityReference>).ToArray());
            var boonSelector = f.Add(new BlueprintActivatableAbility
            {
                ActivationType = AbilityActivationType.Immediately,
                Group = ActivatableAbilityGroup.None,
                ComponentsArray = new BlueprintComponent[] { boonVariants, new ActivationDisable { name = "ChameleonBoonMenuOnly" } }
            }, T("AbilityBoonSelector"), "属性增强", BoonDescription);
            if (fallbackIcon != null) Set(boonSelector, "m_Icon", fallbackIcon);

            // Mutual exclusion group via ChameleonBoonStatComponent on turn on
            var feature = f.Feature(T("AbilityBoon"), "属性增强", BoonDescription,
                Facts(new BlueprintUnitFact[] { boonSelector }.Concat(toggles).ToArray()));
            feature.IsClassFeature = true;
            if (fallbackIcon != null) Set(feature, "m_Icon", fallbackIcon);
            return feature;
        }

        internal static bool HasFocus(UnitDescriptor unit, BlueprintBuff focusBuff)
        {
            if (unit?.Buffs == null || focusBuff == null) return false;
            foreach (var b in unit.Buffs.Enumerable)
                if (b != null && b.IsActive && b.IsTurnedOn && !b.IsSuppressed && !b.IsDisposed && b.Blueprint == focusBuff)
                    return true;
            return false;
        }

        internal static bool HasAnyFocus(UnitDescriptor unit)
            => FocusBuffs != null && FocusBuffs.Any(fb => HasFocus(unit, fb));

        internal static int ChameleonLevel(UnitDescriptor unit)
            => unit == null || Class == null ? 0 : unit.Progression.GetClassLevel(Class);

        internal static bool IsChameleonSpellbook(BlueprintSpellbook book)
            => book != null && (book == ArcaneSpellbook || book == DivineSpellbook);

        internal static bool IsSpellbookActive(UnitDescriptor unit, BlueprintSpellbook book)
        {
            if (unit == null || book == null) return true;
            if (book == ArcaneSpellbook) return HasFocus(unit, ArcaneFocusBuff);
            if (book == DivineSpellbook) return HasFocus(unit, DivineFocusBuff);
            return true;
        }

        internal static void NotifyActionBar(UnitDescriptor unit)
        {
            var settings = unit?.Unit?.UISettings;
            if (settings != null && !settings.Dirty)
                settings.SetDirty();
        }

        // Dynamic action type for Rapid Refocus (8th level: Move action, not Full-Round)
        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.ActionType), MethodType.Getter)]
        private static class FocusActionTypePatch
        {
            [HarmonyPostfix]
            private static void Postfix(AbilityData __instance, ref UnitCommand.CommandType __result)
            {
                if (__instance?.Blueprint == null || __instance.Caster == null || FocusAbilities == null) return;
                if (!FocusAbilities.Contains(__instance.Blueprint) && __instance.Blueprint.AssetGuid != Id(T("FocusParentAbility"))) return;
                if (RapidRefocusFeature != null && __instance.Caster.HasFact(RapidRefocusFeature))
                    __result = UnitCommand.CommandType.Move;
            }
        }

        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.RequireFullRoundAction), MethodType.Getter)]
        private static class FocusFullRoundPatch
        {
            [HarmonyPostfix]
            private static void Postfix(AbilityData __instance, ref bool __result)
            {
                if (!__result || __instance?.Blueprint == null || __instance.Caster == null || FocusAbilities == null) return;
                if (!FocusAbilities.Contains(__instance.Blueprint) && __instance.Blueprint.AssetGuid != Id(T("FocusParentAbility"))) return;
                if (RapidRefocusFeature != null && __instance.Caster.HasFact(RapidRefocusFeature))
                    __result = false;
            }
        }

        // Hide Arcane/Divine spells from action bar and prevent casting when corresponding Focus is inactive
        [HarmonyPatch(typeof(ActionBarSpellbookHelper), nameof(ActionBarSpellbookHelper.Fetch))]
        private static class ActionBarFilterPatch
        {
            [HarmonyPostfix]
            private static void Postfix(UnitEntityData unit, ref List<MechanicActionBarSlotSpell> __result)
            {
                if (unit?.Descriptor == null || __result == null || __result.Count == 0) return;
                if (ArcaneSpellbook == null && DivineSpellbook == null) return;
                __result.RemoveAll(slot =>
                {
                    var book = slot?.Spell?.Spellbook?.Blueprint;
                    return IsChameleonSpellbook(book) && !IsSpellbookActive(unit.Descriptor, book);
                });
            }
        }

        [ThreadStatic]
        private static bool s_SuppressDoubleCasterLevel;

        [HarmonyPatch(typeof(Spellbook), "get_CasterLevel")]
        private static class SpellbookCasterLevelPatch
        {
            [HarmonyPostfix]
            private static void Postfix(Spellbook __instance, ref int __result)
            {
                if (s_SuppressDoubleCasterLevel || __instance == null || !IsChameleonSpellbook(__instance.Blueprint)) return;
                if (ChameleonLevel(__instance.Owner) <= 0) return;
                __result += __instance.BaseLevel;
            }
        }

        [HarmonyPatch(typeof(Spellbook), nameof(Spellbook.GetSpellsPerDay))]
        private static class SpellbookDailySlotsPatch
        {
            [HarmonyPrefix]
            private static void Prefix(Spellbook __instance, out bool __state)
            {
                __state = s_SuppressDoubleCasterLevel;
                if (__instance != null && IsChameleonSpellbook(__instance.Blueprint))
                    s_SuppressDoubleCasterLevel = true;
            }

            [HarmonyFinalizer]
            private static void Finalizer(bool __state)
            {
                s_SuppressDoubleCasterLevel = __state;
            }
        }

        [HarmonyPatch(typeof(Spellbook), "GetMaxSpellLevel")]
        private static class SpellbookMaxSpellLevelPatch
        {
            [HarmonyPrefix]
            private static void Prefix(Spellbook __instance, out bool __state)
            {
                __state = s_SuppressDoubleCasterLevel;
                if (__instance != null && IsChameleonSpellbook(__instance.Blueprint))
                    s_SuppressDoubleCasterLevel = true;
            }

            [HarmonyFinalizer]
            private static void Finalizer(bool __state)
            {
                s_SuppressDoubleCasterLevel = __state;
            }
        }

        [HarmonyPatch(typeof(ContextRankConfig), "GetBaseValue")]
        private static class TrapfindingLevelPatch
        {
            [HarmonyPostfix]
            private static void Postfix(ContextRankConfig __instance, MechanicsContext context, ref int __result)
            {
                if (TrapfindingFeature == null || __instance?.OwnerBlueprint != TrapfindingFeature) return;
                var owner = context?.MaybeCaster?.Descriptor;
                if (owner == null || !ChameleonStealthTrapfindingSync.IsActiveFor(owner)) return;
                int chameleonLvl = ChameleonLevel(owner);
                if (chameleonLvl > 0)
                    __result += chameleonLvl;
            }
        }

        [HarmonyPatch(typeof(AbilityData), "get_IsAvailableForCast")]
        private static class AvailabilityPatch
        {
            [HarmonyPostfix]
            private static void Postfix(AbilityData __instance, ref bool __result)
            {
                if (!__result || __instance == null) return;
                var book = __instance.Spellbook?.Blueprint;
                if (IsChameleonSpellbook(book) && !IsSpellbookActive(__instance.Caster, book))
                    __result = false;
            }
        }
    }

    [TypeId("c8a1f2064d9a4c1b8e21a00100000001")]
    public sealed class ChameleonSpecialPrerequisite : Prerequisite
    {
        public BlueprintFeatureReference FastLearner;
        public BlueprintFeatureReference HumanSkilled;
        public BlueprintFeatureSelectionReference SkillFocusSelection;

        protected override bool CheckInternal(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            if (unit == null) return false;
            var fl = FastLearner?.Get();
            if (fl != null && unit.HasFact(fl)) return true;
            var hs = HumanSkilled?.Get();
            if (hs != null && unit.HasFact(hs)) return true;

            var sfSel = SkillFocusSelection?.Get();
            if (sfSel != null)
            {
                foreach (var candidate in sfSel.AllFeatures)
                {
                    if (candidate != null && unit.HasFact(candidate))
                        return true;
                }
            }
            return false;
        }

        protected override string GetUITextInternal(UnitDescriptor unit)
            => "速学者、任一技能专攻或技不压身";
    }

    [TypeId("c8a1f2064d9a4c1b8e21a00100000002")]
    public sealed class ChameleonFocusCasterRestriction : BlueprintComponent, IAbilityCasterRestriction
    {
        public BlueprintBuffReference Buff;

        public bool IsCasterRestrictionPassed(UnitEntityData caster)
            => caster?.Descriptor != null && !Chameleon.HasFocus(caster.Descriptor, Buff?.Get());

        public string GetAbilityCasterRestrictionUIText()
            => "你已经处于该专攻方向下。";
    }

    [TypeId("c8a1f2064d9a4c1b8e21a00100000003")]
    public sealed class ContextActionChameleonFocus : ContextAction
    {
        public BlueprintBuffReference Buff;

        public override string GetCaption() => "Activate Chameleon Aptitude Focus";

        public override void RunAction()
        {
            var caster = Context?.MaybeCaster;
            var targetBuff = Buff?.Get();
            if (caster?.Descriptor == null || targetBuff == null) return;

            int max = Chameleon.ChameleonLevel(caster.Descriptor) >= 7 ? 2 : 1;
            var active = caster.Buffs.Enumerable
                .Where(b => b != null && b.IsActive && b.IsTurnedOn && !b.IsDisposed && Chameleon.FocusBuffs.Contains(b.Blueprint))
                .OrderBy(b => b.AttachTime)
                .ToList();

            while (active.Count >= max && active.Count > 0)
            {
                var oldest = active[0];
                active.RemoveAt(0);
                oldest.Remove();
            }

            caster.Descriptor.AddBuff(targetBuff, caster, null);
            Chameleon.NotifyActionBar(caster.Descriptor);
        }
    }

    [TypeId("c8a1f2064d9a4c1b8e21a00100000004")]
    public sealed class ContextActionChameleonRage : ContextAction
    {
        public BlueprintBuffReference RageBuff;

        public override string GetCaption() => "Activate Chameleon Rage";

        public override void RunAction()
        {
            var caster = Context?.MaybeCaster;
            var bp = RageBuff?.Get();
            if (caster?.Descriptor == null || bp == null) return;
            int rounds = Math.Max(1, 3 + caster.Stats.Constitution.Bonus);
            caster.Descriptor.AddBuff(bp, caster, TimeSpan.FromSeconds(rounds * 6));
        }
    }

    [TypeId("c8a1f2064d9a4c1b8e21a00100000005")]
    public sealed class ChameleonNotSmitedRestriction : BlueprintComponent, IAbilityTargetRestriction
    {
        public BlueprintBuffReference SmiteBuff;

        public bool IsTargetRestrictionPassed(UnitEntityData caster, TargetWrapper target)
        {
            var unit = target?.Unit;
            var bp = SmiteBuff?.Get();
            if (unit == null || bp == null || caster == null) return false;
            return !unit.Buffs.Enumerable.Any(b => b != null && b.IsActive && b.Blueprint == bp && b.Context?.MaybeCaster == caster);
        }

        public string GetAbilityTargetRestrictionUIText(UnitEntityData caster, TargetWrapper target)
            => "该目标已被你制裁。";
    }

    [TypeId("c8a1f2064d9a4c1b8e21a00100000006")]
    public sealed class ChameleonBoonStatComponent : UnitBuffComponentDelegate, IUnitBuffHandler
    {
        public StatType Stat;

        protected override void OnTurnOn()
        {
            base.OnTurnOn();
            if (Owner?.ActivatableAbilities != null && Buff != null)
            {
                foreach (var act in Owner.ActivatableAbilities.RawFacts.ToArray())
                {
                    if (act?.Blueprint?.Buff != null && act.Blueprint.Buff != Buff.Blueprint &&
                        act.Blueprint.Buff.GetComponent<ChameleonBoonStatComponent>() != null && act.IsOn)
                        act.IsOn = false;
                }
            }
            Sync();
        }

        protected override void OnTurnOff()
        {
            RemoveMod();
            base.OnTurnOff();
        }

        public void HandleBuffDidAdded(Buff buff)
        {
            if (buff?.Owner == Owner?.Descriptor && Chameleon.FocusBuffs != null && Chameleon.FocusBuffs.Contains(buff.Blueprint))
                Sync();
        }

        public void HandleBuffDidRemoved(Buff buff)
        {
            if (buff?.Owner == Owner?.Descriptor && Chameleon.FocusBuffs != null && Chameleon.FocusBuffs.Contains(buff.Blueprint))
                Sync();
        }

        private void RemoveMod()
        {
            Owner?.Stats?.GetStat(Stat)?.RemoveModifiersFrom(Runtime);
        }

        private void Sync()
        {
            RemoveMod();
            if (Owner?.Descriptor == null || Buff == null || !Buff.IsActive || !Buff.IsTurnedOn || Buff.IsSuppressed) return;
            if (!Chameleon.HasAnyFocus(Owner.Descriptor)) return;
            int level = Chameleon.ChameleonLevel(Owner.Descriptor);
            int bonus = level >= 10 ? 6 : level >= 7 ? 4 : level >= 4 ? 2 : 0;
            if (bonus <= 0) return;
            Owner.Stats.GetStat(Stat)?.AddModifierUnique(bonus, Runtime, ModifierDescriptor.Competence);
        }
    }

    [TypeId("c8a1f2064d9a4c1b8e21a00100000007")]
    public sealed class ChameleonRuntimeComponent : UnitFactComponentDelegate,
        IOwnerGainLevelHandler,
        IUnitRestHandler
    {
        public BlueprintCharacterClassReference ChameleonClass;
        public BlueprintSpellbookReference ArcaneSpellbook;
        public BlueprintSpellbookReference DivineSpellbook;

        protected override void OnActivate() => SyncSpellbooks();
        protected override void OnPostLoad() => SyncSpellbooks();
        public void HandleUnitGainLevel() => SyncSpellbooks();
        public void HandleUnitRest(UnitEntityData unit)
        {
            if (unit?.Descriptor != Owner || Owner?.Buffs == null) return;
            bool removed = false;
            foreach (var b in Owner.Buffs.Enumerable.ToArray())
            {
                if (b != null && Chameleon.FocusBuffs != null && Chameleon.FocusBuffs.Contains(b.Blueprint))
                {
                    b.Remove();
                    removed = true;
                }
            }
            if (removed)
                Chameleon.NotifyActionBar(Owner);
        }

        private void SyncSpellbooks()
        {
            var cls = ChameleonClass?.Get();
            if (Owner == null || cls == null) return;
            int lvl = Owner.Progression.GetClassLevel(cls);
            if (lvl <= 0) return;

            foreach (var bookRef in new[] { ArcaneSpellbook, DivineSpellbook })
            {
                var bp = bookRef?.Get();
                if (bp == null) continue;
                var book = Owner.DemandSpellbook(bp);
                if (book == null) continue;
                while (book.RawBaseLevel < lvl)
                    book.AddBaseLevel();
                book.UpdateAllSlotsSize(false);
            }
            Chameleon.NotifyActionBar(Owner);
        }
    }

    [TypeId("c8a1f2064d9a4c1b8e21a00100000008")]
    public sealed class ChameleonFocusActionBarSync : UnitBuffComponentDelegate
    {
        protected override void OnTurnOn() => Chameleon.NotifyActionBar(Owner?.Descriptor);
        protected override void OnTurnOff() => Chameleon.NotifyActionBar(Owner?.Descriptor);
        protected override void OnPostLoad() => Chameleon.NotifyActionBar(Owner?.Descriptor);
    }

    [TypeId("c8a1f2064d9a4c1b8e21a00100000009")]
    public sealed class ChameleonStealthTrapfindingSync : UnitBuffComponentDelegate, IOwnerGainLevelHandler
    {
        [ThreadStatic]
        private static Buff s_TurningOffBuff;

        internal static bool IsActiveFor(UnitDescriptor unit)
        {
            if (unit?.Buffs == null || Chameleon.StealthFocusBuff == null) return false;
            foreach (var b in unit.Buffs.Enumerable)
            {
                if (b == null || b == s_TurningOffBuff || b.IsDisposed) continue;
                if (b.Blueprint == Chameleon.StealthFocusBuff && b.IsActive && b.IsTurnedOn && !b.IsSuppressed)
                    return true;
            }
            return false;
        }

        private void RefreshTrapfinding()
        {
            if (Owner?.Descriptor == null || Chameleon.TrapfindingFeature == null) return;
            var fact = Owner.Descriptor.Progression?.Features?.GetFact(Chameleon.TrapfindingFeature);
            if (fact != null && fact.IsActive)
                fact.Reapply();
        }

        protected override void OnTurnOn() => RefreshTrapfinding();

        protected override void OnTurnOff()
        {
            var prev = s_TurningOffBuff;
            s_TurningOffBuff = Buff;
            try
            {
                RefreshTrapfinding();
            }
            finally
            {
                s_TurningOffBuff = prev;
            }
        }

        protected override void OnPostLoad() => RefreshTrapfinding();

        public void HandleUnitGainLevel()
        {
            if (Buff != null && Buff.IsActive && Buff.IsTurnedOn && !Buff.IsSuppressed)
                RefreshTrapfinding();
        }
    }
}
