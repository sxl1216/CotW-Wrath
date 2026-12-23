// Twinweave (双源织法者 / 三源织法者) 10-level original prestige class:
// Tri-tradition (Arcane + Divine + Psychic) prepared Magic Deceiver-style spellbook fusing up to 3 spells (with metamagic).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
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
using Kingmaker.Controllers.Units;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UI;
using Kingmaker.UI.Common;
using Kingmaker.UI.MVVM._PCView.ServiceWindows.Spellbook.Metamagic;
using Kingmaker.UI.MVVM._VM.ActionBar;
using Kingmaker.UI.MVVM._VM.InfoWindow;
using Kingmaker.UI.MVVM._VM.ServiceWindows.Spellbook.KnownSpells;
using Kingmaker.UI.MVVM._VM.ServiceWindows.Spellbook.MagicHack;
using Kingmaker.UI.MVVM._VM.Tooltip.Templates;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.TargetCheckers;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Class.LevelUp.Actions;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Newtonsoft.Json;
using Owlcat.Runtime.UI.Controls.Button;
using Owlcat.Runtime.UI.Controls.Other;
using TMPro;
using UniRx;
using UnityEngine;
using static CallOfTheWild.Wrath.Prototype.PsychicAssets;

namespace CallOfTheWild.Wrath.Prototype
{
    internal static class Twinweave
    {
        internal const string ModuleName = "Twinweave";

        internal const string RootId = "2d77316c72b9ed44f888ceefc2a131f6";
        internal const string WizardClassId = "ba34257984f4c41408ce1dc2004e342e";
        internal const string WizardSpellbookId = "5a38c9ac8607890409fcb8f6342da6f4";
        internal const string MagicDeceiverSpellbookId = "587066af76a74f47a904bb017697ba08";
        internal const string SavesHighId = "ff4662bde9e75f145853417313842751";
        internal const string SavesLowId = "dc0c7c1aba755c54f96c089cdf7d14a3";

        private const string ClassDescription =
            "双源织法者舍弃了常规施法体系的界限，将奥术、神术与异能三种截然不同的施法根基强行编织为一体。就职后，他不再直接施放原本三种职业的法术，而是将它们的全部奥秘与超魔技艺汇聚至一本全新的融合法术书之中，以凝聚的{g|Encyclopedia:Caster_Level}施法者等级{/g}与三重交融的法术效果横扫战场。";

        private const string ClassShortDescription =
            "将奥术、神术与异能三种施法体系融为一体的9环准备施法进阶职业：可同步三本源法术书的已知、领域/学派与超魔法术，并使用三槽融合面板将最多三个超魔法术相互融合。";

        private const string DualBindingDescription =
            "1级起，双源织法者必须选定自身已有的三本分别属于奥术、神术与异能体系的非神话施法法术书（其中主法术书须至少能施放2环法术，两本副法术书须至少能施放1环法术）。这三本源法术书将被禁止直接施法并从快捷法术栏隐藏，但仍保留在法术书界面中用于升级学习新法术、抄写卷轴以及制作超魔法术。\n" +
            "作为替代，双源织法者获得一本独立的9环准备法术书「双源织法法术书」：\n" +
            "• 基础{g|Encyclopedia:Caster_Level}施法者等级{/g}等于双源织法者职业等级的 2 倍（至多不超过角色总等级）；\n" +
            "• 施法关键属性实时取三本源法术书对应属性的平均值（向下取整）；\n" +
            "• 每环每日法术位相较常规9环准备施法者少 1 个（无保底）；\n" +
            "• 自动同步三本源法术书的已知法术、领域/学派特殊法术以及超魔法术（可直接准备施放，也可在1级起即解锁的三槽魔法改造面板中将2个或3个法术互相融合，并保留各方的超魔效果）；\n" +
            "• 同时继承三本源法术书的施法体系限制（奥术失败率、异能情绪/思维限制，以及阵营或护甲禁用限制）。";

        private const string AllAdvanceDescription =
            "在 1、4、7、10 级，双源织法者选定的三本源法术书的{g|Encyclopedia:Caster_Level}施法者等级{/g}与每日法术/已知法术进度均提升 1 级（不获得源职业的其他能力）。";

        private const string DualAdvanceDescription =
            "在 2、5、8 级，双源织法者从三本源法术书中任选两本，使其{g|Encyclopedia:Caster_Level}施法者等级{/g}与每日法术/已知法术进度各提升 1 级（不获得源职业的其他能力）。";

        private const string SingleAdvanceDescription =
            "在 3、6、9 级，双源织法者从三本源法术书中任选其一，使其{g|Encyclopedia:Caster_Level}施法者等级{/g}与每日法术/已知法术进度提升 1 级（不获得源职业的其他能力）。";

        private const string FleshDecayDescription =
            "双源织法者将凡躯献祭于三重魔法的熔炉。每提升 1 级双源织法者职业等级，力量、敏捷与体质均承受 -1 固值减值（10级累计 -10，最低降至 1，不会因此致死），同时智力、感知与魅力均获得 +1 固值加值（10级累计 +10）。";

        private const string StatReplacementDescription =
            "在 3、5、7 级时，双源织法者可从以下精神替代肉体的升华中任选一项：\n" +
            "• 灵觉代敏：以感知调整值替代敏捷调整值（用于护甲等级、{g|Encyclopedia:Saving_Throw}反射豁免{/g}、{g|Encyclopedia:Initiative}先攻{/g}、远程与灵巧武器{g|Encyclopedia:Attack}攻击检定{/g}、{g|Encyclopedia:Mobility}灵巧{/g}/{g|Encyclopedia:Trickery}巧手{/g}/{g|Encyclopedia:Stealth}隐匿{/g}技能以及{g|Encyclopedia:CMD}战技防御{/g}）。\n" +
            "• 心魄代体：以魅力调整值替代体质调整值（用于{g|Encyclopedia:HP}生命值{/g}与{g|Encyclopedia:Saving_Throw}强韧豁免{/g}）。\n" +
            "• 智识代力：以智力调整值替代力量调整值（用于{g|Encyclopedia:MeleeAttack}近战攻击{/g}与伤害、{g|Encyclopedia:Athletics}运动{/g}技能、负重上限以及战技攻击与{g|Encyclopedia:CMD}战技防御{/g}）。";

        private const string SpellResistanceDescription =
            "3级起，双源织法者获得可与其他来源叠加的{g|Encyclopedia:Spell_Resistance}法术抗力{/g}，数值等于双源织法者职业等级。每当你的{g|Encyclopedia:Spell_Resistance}法术抗力{/g}成功抵消一个法术或类法术能力时，你在接下来等同于被抵消法术环位的轮数内，获得等同于「被抵消法术环位 × 5」的{g|Encyclopedia:Temporary_HP}临时生命值{/g}，以及等同于被抵消法术环位的全豁免加值。";

        private const string SpellEchoDescription =
            "6级起，每当你通过{g|Encyclopedia:Spell_Resistance}法术抗力{/g}或反制灵光成功抵消一个法术时，在接下来的 1 轮内，你施放的下一个低于被抵消法术环位的法术不会消耗法术位（1 轮内抵消多个法术时仅取最高环位，不会多次免费）。";

        private const string CounterAuraDescription =
            "9级起，双源织法者周身环绕着 30 尺的反制灵光。每轮首次有敌人在灵光范围内施展任意敌对法术时，你自动进行一次{g|Encyclopedia:Caster_Level}施法者等级{/g}{g|Encyclopedia:Check}检定{/g}（DC = 11 + 目标法术的{g|Encyclopedia:Caster_Level}施法者等级{/g}），成功则直接反制该法术，并触发与抵消法术相同的全部收益。";

        private const string AscensionDescription =
            "10级时，双源织法者彻底脱离凡人肉身，生物类型视为异怪而非类人生物，免疫流血、疾病、毒素、{g|ConditionParalyzed}麻痹{/g}、睡眠、衰老与{g|ConditionFatigued}疲劳{/g}/{g|ConditionExhausted}力竭{/g}；同时彻底失去力量、敏捷与体质属性，并全面以智力、感知与魅力替代对应的肉体属性。\n" +
            "此外，你获得 1 个独立的永久特殊融合槽位：在三槽融合面板中点击「永固升华」将当前融合法术铭刻锁定后，该槽位即永久不可更改（仅洗点可重置），你将根据该法术的全部法术描述符永久获得对应的飞升加成与学派法术位。";

        internal const string AberrationTypeId = "3bec99efd9a363242a6c8d9957b75e91";
        internal const string SubtypeFireId = "23dc7b90d148b9d439f48e015a520a9c";
        internal const string SubtypeColdId = "5e4d22d5cb6869e499f5fdc82e2127ad";
        internal const string SubtypeAirId = "dd3d0c7f4f57f304cbdbb68170b1b775";
        internal const string SubtypeEarthId = "e147258e5b7c40643893d80c9f2816e8";
        internal const string NauseatedBuffId = "956331dba5125ef48afe41875a00ca0e";
        internal const string UndeadTypeId = "734a29b693e9ec346ba2951b27987e33";
        internal const string ConstructTypeId = "fd389783027d63343b4a5634bd81645f";
        internal const string PlantTypeId = "706e61781d692a042b35941f14bc41c5";
        internal const string VerminTypeId = "09478937695300944a179530664e42ec";

        internal static string T(string token) => "Twinweave" + token;

        internal static BlueprintCharacterClass Class { get; private set; }
        internal static BlueprintSpellbook TwinweaveSpellbook { get; private set; }
        internal static BlueprintFeatureSelection PrimarySelection { get; private set; }
        internal static BlueprintFeatureSelection SecondarySelection { get; private set; }
        internal static BlueprintFeatureSelection TertiarySelection { get; private set; }
        internal static BlueprintFeatureSelection DualAdvanceSelection { get; private set; }
        internal static BlueprintFeatureSelection SingleAdvanceSelection { get; private set; }
        internal static BlueprintFeatureSelection StatReplacementSelection { get; private set; }
        internal static BlueprintFeature SpellResistanceFeature { get; private set; }
        internal static BlueprintFeature SpellEchoFeature { get; private set; }
        internal static BlueprintFeature CounterAuraFeature { get; private set; }
        internal static BlueprintFeature AscensionFeature { get; private set; }
        internal static BlueprintBuff SrRewardBuff { get; private set; }
        internal static BlueprintBuff CurseDebuffBuff { get; private set; }
        internal static BlueprintBuff FearNoMoraleBuff { get; private set; }
        internal static BlueprintBuff CompulsionPenaltyBuff { get; private set; }
        internal static BlueprintBuff CharmPenaltyBuff { get; private set; }
        internal static BlueprintBuff SummonBlessingBuff { get; private set; }
        internal static BlueprintFeature AdvancePrimaryOption { get; private set; }
        internal static BlueprintFeature AdvanceSecondaryOption { get; private set; }
        internal static BlueprintFeature AdvanceTertiaryOption { get; private set; }
        internal static BlueprintFeature AdvancePriSecOption { get; private set; }
        internal static BlueprintFeature AdvancePriTerOption { get; private set; }
        internal static BlueprintFeature AdvanceSecTerOption { get; private set; }

        private static readonly Dictionary<BlueprintGuid, BlueprintFeature> PrimaryBookOptions =
            new Dictionary<BlueprintGuid, BlueprintFeature>();
        private static readonly Dictionary<BlueprintGuid, BlueprintFeature> SecondaryBookOptions =
            new Dictionary<BlueprintGuid, BlueprintFeature>();
        private static readonly Dictionary<BlueprintGuid, BlueprintFeature> TertiaryBookOptions =
            new Dictionary<BlueprintGuid, BlueprintFeature>();
        private static readonly HashSet<BlueprintGuid> PreloadedClasses = new HashSet<BlueprintGuid>();
        private static BlueprintsCache Cache;
        private static bool Pending = true;
        private static int SelectionOpens;

        private static TN Native<TN>(BlueprintsCache cache, string id) where TN : SimpleBlueprint
            => cache.Load(BlueprintGuid.Parse(id)) as TN
               ?? throw new InvalidOperationException("Twinweave native dependency missing: " + id);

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
                TwinweaveSpellbook = cache.Load(Id(T("Spellbook"))) as BlueprintSpellbook;
                PrimarySelection = cache.Load(Id(T("PrimaryBookSelection"))) as BlueprintFeatureSelection;
                SecondarySelection = cache.Load(Id(T("SecondaryBookSelection"))) as BlueprintFeatureSelection;
                TertiarySelection = cache.Load(Id(T("TertiaryBookSelection"))) as BlueprintFeatureSelection;
                DualAdvanceSelection = cache.Load(Id(T("DualAdvanceSelection"))) as BlueprintFeatureSelection;
                SingleAdvanceSelection = cache.Load(Id(T("SingleAdvanceSelection"))) as BlueprintFeatureSelection;
                StatReplacementSelection = cache.Load(Id(T("StatReplacementSelection"))) as BlueprintFeatureSelection;
                SpellResistanceFeature = cache.Load(Id(T("SpellResistance"))) as BlueprintFeature;
                SpellEchoFeature = cache.Load(Id(T("SpellEcho"))) as BlueprintFeature;
                CounterAuraFeature = cache.Load(Id(T("CounterAura"))) as BlueprintFeature;
                AscensionFeature = cache.Load(Id(T("Ascension"))) as BlueprintFeature;
                SrRewardBuff = cache.Load(Id(T("SrRewardBuff"))) as BlueprintBuff;
                CurseDebuffBuff = cache.Load(Id(T("CurseDebuffBuff"))) as BlueprintBuff;
                FearNoMoraleBuff = cache.Load(Id(T("FearNoMoraleBuff"))) as BlueprintBuff;
                CompulsionPenaltyBuff = cache.Load(Id(T("CompulsionPenaltyBuff"))) as BlueprintBuff;
                CharmPenaltyBuff = cache.Load(Id(T("CharmPenaltyBuff"))) as BlueprintBuff;
                SummonBlessingBuff = cache.Load(Id(T("SummonBlessingBuff"))) as BlueprintBuff;
                AdvancePrimaryOption = cache.Load(Id(T("AdvancePrimaryOption"))) as BlueprintFeature;
                AdvanceSecondaryOption = cache.Load(Id(T("AdvanceSecondaryOption"))) as BlueprintFeature;
                AdvanceTertiaryOption = cache.Load(Id(T("AdvanceTertiaryOption"))) as BlueprintFeature;
                AdvancePriSecOption = cache.Load(Id(T("AdvancePriSecOption"))) as BlueprintFeature;
                AdvancePriTerOption = cache.Load(Id(T("AdvancePriTerOption"))) as BlueprintFeature;
                AdvanceSecTerOption = cache.Load(Id(T("AdvanceSecTerOption"))) as BlueprintFeature;
                Reconcile(cache);
                return;
            }

            var f = new PsychicAssets(cache);
            var root = Native<BlueprintRoot>(cache, RootId);
            var wizard = Native<BlueprintCharacterClass>(cache, WizardClassId);
            var wizardBook = Native<BlueprintSpellbook>(cache, WizardSpellbookId);
            var deceiverBook = Native<BlueprintSpellbook>(cache, MagicDeceiverSpellbookId);
            var savesHigh = Native<BlueprintStatProgression>(cache, SavesHighId);
            var savesLow = Native<BlueprintStatProgression>(cache, SavesLowId);

            if (root.Progression == null)
                throw new InvalidOperationException("Twinweave native root progression missing.");

            // Third spellbook: 9-circle prepared spellbook with Magic Deceiver fusion UI (no damage dice cap).
            TwinweaveSpellbook = f.Clone(wizardBook, T("Spellbook"), "双源织法法术书", DualBindingDescription);
            TwinweaveSpellbook.Spontaneous = false;
            TwinweaveSpellbook.AllSpellsKnown = false;
            TwinweaveSpellbook.SpellsPerLevel = 0;
            TwinweaveSpellbook.CanCopyScrolls = false;
            TwinweaveSpellbook.IsArcanist = false;
            TwinweaveSpellbook.IsArcane = false;
            TwinweaveSpellbook.IsMythic = false;
            TwinweaveSpellbook.HasSpecialSpellList = false;
            TwinweaveSpellbook.CantripsType = CantripsType.Cantrips;
            TwinweaveSpellbook.CastingAttribute = StatType.Intelligence;

            var emptyList = f.Add(new BlueprintSpellList
            {
                IsMythic = false,
                SpellsByLevel = Enumerable.Range(0, 11).Select(l => new SpellLevelList(l)).ToArray()
            }, T("EmptySpellList"), "", "");
            // BlueprintSpellList.MaxLevel throws InvalidOperationException ("Sequence contains no elements")
            // if HasSpells is true (SpellsByLevel.Length > 0) while all SpellsFiltered lists are empty.
            Set(emptyList, "m_MaxLevel", 9);
            Set(TwinweaveSpellbook, "m_SpellList", Ref<BlueprintSpellListReference>(emptyList));

            var deceiverMagicHack = deceiverBook.GetComponent<MagicHackSpellbookComponent>();
            if (deceiverMagicHack == null)
                throw new InvalidOperationException("MagicDeceiverSpellbook missing MagicHackSpellbookComponent.");
            var magicHackComp = CopyData(deceiverMagicHack);
            magicHackComp.name = "TwinweaveMagicHackComponent";
            Set(magicHackComp, "m_MaxDamageDicesPerAction", Enumerable.Repeat(999, 10).ToArray());
            TwinweaveSpellbook.ComponentsArray = new BlueprintComponent[] { magicHackComp };

            Class = f.Add(new BlueprintCharacterClass
            {
                LocalizedName = Text(T("Class"), "name", "双源织法者"),
                LocalizedDescription = Text(T("Class"), "description", ClassDescription),
                LocalizedDescriptionShort = Text(T("Class"), "short", ClassShortDescription),
                SkillPoints = 2,
                PrestigeClass = true,
                HideInUI = false,
                ClassSkills = new[]
                {
                    StatType.SkillKnowledgeWorld,
                    StatType.SkillKnowledgeArcana,
                    StatType.SkillLoreNature,
                    StatType.SkillLoreReligion,
                    StatType.SkillPerception,
                    StatType.SkillUseMagicDevice
                },
                IsArcaneCaster = true,
                IsDivineCaster = true,
                RecommendedAttributes = new[] { StatType.Intelligence, StatType.Wisdom, StatType.Charisma },
                NotRecommendedAttributes = Array.Empty<StatType>(),
                PrimaryColor = wizard.PrimaryColor,
                SecondaryColor = wizard.SecondaryColor,
                StartingGold = wizard.StartingGold,
                MaleEquipmentEntities = wizard.MaleEquipmentEntities,
                FemaleEquipmentEntities = wizard.FemaleEquipmentEntities,
                ComponentsArray = new BlueprintComponent[]
                {
                    new TwinweaveSpellcastingPrerequisite { name = "TwinweaveSpellcastingPrereq", Group = Prerequisite.GroupType.All }
                }
            }, T("ClassAsset"), "", "");

            Set(Class, "HitDie", DiceType.D6);
            Set(Class, "m_BaseAttackBonus", Get(wizard, "m_BaseAttackBonus"));
            Set(Class, "m_FortitudeSave", Ref<BlueprintStatProgressionReference>(savesLow));
            Set(Class, "m_ReflexSave", Ref<BlueprintStatProgressionReference>(savesLow));
            Set(Class, "m_WillSave", Ref<BlueprintStatProgressionReference>(savesHigh));
            foreach (var field in new[] { "m_StartingItems", "m_EquipmentEntities", "m_Difficulty" })
                Set(Class, field, Get(wizard, field));
            Set(Class, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());
            Set(Class, "m_Spellbook", Ref<BlueprintSpellbookReference>(TwinweaveSpellbook));
            Set(TwinweaveSpellbook, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(Class));

            // 1st level: choose two source spellbooks
            PrimarySelection = f.Add(new BlueprintFeatureSelection
            {
                Ranks = 1,
                IsClassFeature = true,
                Group = FeatureGroup.ReplaceSpellbook,
                Groups = new[] { FeatureGroup.ReplaceSpellbook }
            }, T("PrimaryBookSelection"),
                "选择主施法职业（至少2环）",
                "选择你已有的第一本非神话施法法术书（至少能施放 2 环法术）。选定后该法术书将被禁止直接施法，并融入双源织法法术书。");
            Set(PrimarySelection, "m_AllFeatures", Array.Empty<BlueprintFeatureReference>());
            Set(PrimarySelection, "m_Features", Array.Empty<BlueprintFeatureReference>());

            SecondarySelection = f.Add(new BlueprintFeatureSelection
            {
                Ranks = 1,
                IsClassFeature = true,
                Group = FeatureGroup.ReplaceSpellbook,
                Groups = new[] { FeatureGroup.ReplaceSpellbook }
            }, T("SecondaryBookSelection"),
                "选择第一副施法职业（至少1环）",
                "选择你已有的第二本非神话施法法术书（至少能施放 1 环法术，且施法体系不同于主施法职业）。选定后该法术书将被禁止直接施法，并融入双源织法法术书。");
            Set(SecondarySelection, "m_AllFeatures", Array.Empty<BlueprintFeatureReference>());
            Set(SecondarySelection, "m_Features", Array.Empty<BlueprintFeatureReference>());

            TertiarySelection = f.Add(new BlueprintFeatureSelection
            {
                Ranks = 1,
                IsClassFeature = true,
                Group = FeatureGroup.ReplaceSpellbook,
                Groups = new[] { FeatureGroup.ReplaceSpellbook }
            }, T("TertiaryBookSelection"),
                "选择第二副施法职业（至少1环）",
                "选择你已有的第三本非神话施法法术书（至少能施放 1 环法术，且施法体系不同于前两本法术书）。选定后该法术书将被禁止直接施法，并融入双源织法法术书。");
            Set(TertiarySelection, "m_AllFeatures", Array.Empty<BlueprintFeatureReference>());
            Set(TertiarySelection, "m_Features", Array.Empty<BlueprintFeatureReference>());

            var dualBindingFeature = f.Feature(T("DualBinding"), "三源织法", DualBindingDescription,
                new TwinweaveRuntimeComponent { name = "TwinweaveRuntime" });
            dualBindingFeature.IsClassFeature = true;
            if (wizard.Icon != null) Set(dualBindingFeature, "m_Icon", wizard.Icon);

            var fleshDecayFeature = f.Feature(T("FleshDecay"), "肉体衰败", FleshDecayDescription,
                new TwinweaveFleshDecayComponent { name = "TwinweaveFleshDecay" });
            fleshDecayFeature.IsClassFeature = true;

            var wisForDexFeature = f.Feature(T("WisForDex"), "灵觉代敏",
                "以感知调整值替代敏捷调整值（用于护甲等级、{g|Encyclopedia:Saving_Throw}反射豁免{/g}、{g|Encyclopedia:Initiative}先攻{/g}、远程与灵巧武器{g|Encyclopedia:Attack}攻击检定{/g}、{g|Encyclopedia:Mobility}灵巧{/g}/{g|Encyclopedia:Trickery}巧手{/g}/{g|Encyclopedia:Stealth}隐匿{/g}技能以及{g|Encyclopedia:CMD}战技防御{/g}）。",
                new TwinweaveWisForDexComponent { name = "TwinweaveWisForDex" });
            wisForDexFeature.Ranks = 1;

            var chaForConFeature = f.Feature(T("ChaForCon"), "心魄代体",
                "以魅力调整值替代体质调整值（用于{g|Encyclopedia:HP}生命值{/g}与{g|Encyclopedia:Saving_Throw}强韧豁免{/g}）。",
                new TwinweaveChaForConComponent { name = "TwinweaveChaForCon" });
            chaForConFeature.Ranks = 1;

            var intForStrFeature = f.Feature(T("IntForStr"), "智识代力",
                "以智力调整值替代力量调整值（用于{g|Encyclopedia:MeleeAttack}近战攻击{/g}与伤害、{g|Encyclopedia:Athletics}运动{/g}技能、负重上限以及战技攻击与{g|Encyclopedia:CMD}战技防御{/g}）。",
                new TwinweaveIntForStrComponent { name = "TwinweaveIntForStr" });
            intForStrFeature.Ranks = 1;

            StatReplacementSelection = f.Add(new BlueprintFeatureSelection { Ranks = 3, IsClassFeature = true },
                T("StatReplacementSelection"),
                "精神代体",
                StatReplacementDescription);
            var statRepRefs = new[]
            {
                Ref<BlueprintFeatureReference>(wisForDexFeature),
                Ref<BlueprintFeatureReference>(chaForConFeature),
                Ref<BlueprintFeatureReference>(intForStrFeature)
            };
            Set(StatReplacementSelection, "m_AllFeatures", statRepRefs);
            Set(StatReplacementSelection, "m_Features", statRepRefs);

            SrRewardBuff = f.Buff(T("SrRewardBuff"), "魔网抵消馈赠",
                "成功抵消或反制敌方法术后获得的{g|Encyclopedia:Temporary_HP}临时生命值{/g}与豁免加值。",
                new TwinweaveSrRewardBuffComponent { name = "TwinweaveSrRewardBuffComp" });
            SrRewardBuff.Stacking = StackingType.Replace;

            CurseDebuffBuff = f.Buff(T("CurseDebuffBuff"), "纯魔诅咒灵光",
                "{g|Encyclopedia:Armor_Class}防御等级{/g}、属性检定、{g|Encyclopedia:Attack}攻击检定{/g}、{g|Encyclopedia:Saving_Throw}豁免检定{/g}与技能检定承受 -4 减值。",
                new TwinweaveCurseDebuffComponent { name = "TwinweaveCurseDebuffComp" });
            CurseDebuffBuff.Stacking = StackingType.Replace;

            FearNoMoraleBuff = f.Buff(T("FearNoMoraleBuff"), "威慑剥夺",
                "被纯魔恐惧灵光剥夺斗志，无法受益于任何士气加值。",
                new TwinweaveFearNoMoraleComponent { name = "TwinweaveFearNoMoraleComp" });
            FearNoMoraleBuff.Stacking = StackingType.Replace;
            SetEnum(FearNoMoraleBuff, "m_Flags", "HiddenInUi");

            CompulsionPenaltyBuff = f.Buff(T("CompulsionPenaltyBuff"), "胁迫震慑",
                "在对抗施法者或其盟友的攻击与{g|Encyclopedia:Saving_Throw}豁免检定{/g}中承受 -4 减值。",
                new TwinweaveCompulsionPenaltyComponent { name = "TwinweaveCompulsionPenaltyComp" });
            CompulsionPenaltyBuff.Stacking = StackingType.Replace;
            SetEnum(CompulsionPenaltyBuff, "m_Flags", "Harmful");

            CharmPenaltyBuff = f.Buff(T("CharmPenaltyBuff"), "魅惑慑服",
                "对施法者的攻击与{g|Encyclopedia:Saving_Throw}豁免检定{/g}承受 -4 减值，且施法者对其{g|Encyclopedia:Attack}攻击检定{/g}额外获得 +4 加值。",
                new TwinweaveCharmPenaltyComponent { name = "TwinweaveCharmPenaltyComp" });
            CharmPenaltyBuff.Stacking = StackingType.Replace;
            SetEnum(CharmPenaltyBuff, "m_Flags", "Harmful");

            SummonBlessingBuff = f.Buff(T("SummonBlessingBuff"), "法身赐福",
                "力量、敏捷、体质各 +4，每{g|Encyclopedia:Hit_Dice}生命骰{/g} +2 {g|Encyclopedia:HP}生命值{/g}，攻击视同魔法与全阵营穿透并附带 1d6 {g|Encyclopedia:Energy_Damage}力场伤害{/g}。",
                new TwinweaveSummonBlessingComponent { name = "TwinweaveSummonBlessingComp" });
            SummonBlessingBuff.Stacking = StackingType.Replace;

            SpellResistanceFeature = f.Feature(T("SpellResistance"), "魔法抗拒", SpellResistanceDescription,
                new TwinweaveSpellResistanceComponent { name = "TwinweaveSpellResistanceComp" });
            SpellResistanceFeature.IsClassFeature = true;

            SpellEchoFeature = f.Feature(T("SpellEcho"), "魔网回响", SpellEchoDescription);
            SpellEchoFeature.IsClassFeature = true;

            CounterAuraFeature = f.Feature(T("CounterAura"), "反制灵光", CounterAuraDescription,
                new TwinweaveCounterAuraComponent { name = "TwinweaveCounterAuraComp" });
            CounterAuraFeature.IsClassFeature = true;

            AscensionFeature = f.Feature(T("Ascension"), "纯魔飞升", AscensionDescription,
                new TwinweaveAscensionComponent { name = "TwinweaveAscensionComp" },
                new TwinweaveAscensionDescriptorPart1Component { name = "TwinweaveAscensionDesc1" },
                new TwinweaveAscensionDescriptorPart2Component { name = "TwinweaveAscensionDesc2" },
                new TwinweaveAscensionDescriptorPart3Component { name = "TwinweaveAscensionDesc3" },
                new AddConditionImmunity { name = "TwinweaveImmFatigued", Condition = UnitCondition.Fatigued },
                new AddConditionImmunity { name = "TwinweaveImmExhausted", Condition = UnitCondition.Exhausted },
                new AddConditionImmunity { name = "TwinweaveImmParalyzed", Condition = UnitCondition.Paralyzed },
                new AddConditionImmunity { name = "TwinweaveImmSleeping", Condition = UnitCondition.Sleeping },
                new BuffDescriptorImmunity
                {
                    name = "TwinweaveImmDescriptors",
                    Descriptor = SpellDescriptor.Bleed | SpellDescriptor.VilderavnBleed | SpellDescriptor.Disease |
                                 SpellDescriptor.Poison | SpellDescriptor.Paralysis | SpellDescriptor.Sleep |
                                 SpellDescriptor.Fatigue | SpellDescriptor.Exhausted
                },
                new SpellImmunityToSpellDescriptor
                {
                    name = "TwinweaveSpellImmDescriptors",
                    Descriptor = SpellDescriptor.Bleed | SpellDescriptor.VilderavnBleed | SpellDescriptor.Disease |
                                 SpellDescriptor.Poison | SpellDescriptor.Paralysis | SpellDescriptor.Sleep |
                                 SpellDescriptor.Fatigue | SpellDescriptor.Exhausted
                });
            AscensionFeature.IsClassFeature = true;

            // 1, 4, 7, 10: all three bound books +1 SCL
            var allAdvanceByLevel = new Dictionary<int, BlueprintFeature>();
            foreach (int lvl in new[] { 1, 4, 7, 10 })
            {
                var feat = f.Feature(T("AllBooksAdvance_L" + lvl), "三源施法等级提升", AllAdvanceDescription,
                    new TwinweaveAdvanceBothComponent { name = "TwinweaveAdvanceAll_L" + lvl });
                feat.Ranks = 1;
                feat.IsClassFeature = true;
                allAdvanceByLevel[lvl] = feat;
            }

            // 2, 5, 8: choose 2 of 3 bound books +1 SCL
            AdvancePriSecOption = f.Feature(T("AdvancePriSecOption"),
                "提升主施法职业与第一副施法职业",
                "使你选定的主施法职业与第一副施法职业法术书的{g|Encyclopedia:Caster_Level}施法者等级{/g}与每日/已知法术进度各提升 1 级。",
                new TwinweaveAdvanceOneComponent { name = "TwinweaveAdvancePriSec_0", SlotIndex = 0, ViaSelection = true },
                new TwinweaveAdvanceOneComponent { name = "TwinweaveAdvancePriSec_1", SlotIndex = 1, ViaSelection = true });
            AdvancePriSecOption.Ranks = 3;

            AdvancePriTerOption = f.Feature(T("AdvancePriTerOption"),
                "提升主施法职业与第二副施法职业",
                "使你选定的主施法职业与第二副施法职业法术书的{g|Encyclopedia:Caster_Level}施法者等级{/g}与每日/已知法术进度各提升 1 级。",
                new TwinweaveAdvanceOneComponent { name = "TwinweaveAdvancePriTer_0", SlotIndex = 0, ViaSelection = true },
                new TwinweaveAdvanceOneComponent { name = "TwinweaveAdvancePriTer_2", SlotIndex = 2, ViaSelection = true });
            AdvancePriTerOption.Ranks = 3;

            AdvanceSecTerOption = f.Feature(T("AdvanceSecTerOption"),
                "提升第一副施法职业与第二副施法职业",
                "使你选定的第一副施法职业与第二副施法职业法术书的{g|Encyclopedia:Caster_Level}施法者等级{/g}与每日/已知法术进度各提升 1 级。",
                new TwinweaveAdvanceOneComponent { name = "TwinweaveAdvanceSecTer_1", SlotIndex = 1, ViaSelection = true },
                new TwinweaveAdvanceOneComponent { name = "TwinweaveAdvanceSecTer_2", SlotIndex = 2, ViaSelection = true });
            AdvanceSecTerOption.Ranks = 3;

            DualAdvanceSelection = f.Add(new BlueprintFeatureSelection { Ranks = 3, IsClassFeature = true },
                T("DualAdvanceSelection"),
                "双源施法等级提升",
                DualAdvanceDescription);
            var dualRefs = new[]
            {
                Ref<BlueprintFeatureReference>(AdvancePriSecOption),
                Ref<BlueprintFeatureReference>(AdvancePriTerOption),
                Ref<BlueprintFeatureReference>(AdvanceSecTerOption)
            };
            Set(DualAdvanceSelection, "m_AllFeatures", dualRefs);
            Set(DualAdvanceSelection, "m_Features", dualRefs);

            // 3, 6, 9: choose 1 of 3 bound books +1 SCL
            AdvancePrimaryOption = f.Feature(T("AdvancePrimaryOption"),
                "提升主施法职业施法等级",
                "使你选定的主施法职业法术书的{g|Encyclopedia:Caster_Level}施法者等级{/g}与每日/已知法术进度提升 1 级。",
                new TwinweaveAdvanceOneComponent { name = "TwinweaveAdvancePrimary", SlotIndex = 0, ViaSelection = true });
            AdvancePrimaryOption.Ranks = 3;

            AdvanceSecondaryOption = f.Feature(T("AdvanceSecondaryOption"),
                "提升第一副施法职业施法等级",
                "使你选定的第一副施法职业法术书的{g|Encyclopedia:Caster_Level}施法者等级{/g}与每日/已知法术进度提升 1 级。",
                new TwinweaveAdvanceOneComponent { name = "TwinweaveAdvanceSecondary", SlotIndex = 1, ViaSelection = true });
            AdvanceSecondaryOption.Ranks = 3;

            AdvanceTertiaryOption = f.Feature(T("AdvanceTertiaryOption"),
                "提升第二副施法职业施法等级",
                "使你选定的第二副施法职业法术书的{g|Encyclopedia:Caster_Level}施法者等级{/g}与每日/已知法术进度提升 1 级。",
                new TwinweaveAdvanceOneComponent { name = "TwinweaveAdvanceTertiary", SlotIndex = 2, ViaSelection = true });
            AdvanceTertiaryOption.Ranks = 3;

            SingleAdvanceSelection = f.Add(new BlueprintFeatureSelection { Ranks = 3, IsClassFeature = true },
                T("SingleAdvanceSelection"),
                "单源施法等级提升",
                SingleAdvanceDescription);
            var singleRefs = new[]
            {
                Ref<BlueprintFeatureReference>(AdvancePrimaryOption),
                Ref<BlueprintFeatureReference>(AdvanceSecondaryOption),
                Ref<BlueprintFeatureReference>(AdvanceTertiaryOption)
            };
            Set(SingleAdvanceSelection, "m_AllFeatures", singleRefs);
            Set(SingleAdvanceSelection, "m_Features", singleRefs);

            var entries = Enumerable.Range(1, 10).Select(lvl =>
            {
                var list = new List<BlueprintFeatureBase>();
                if (lvl == 1)
                {
                    list.Add(PrimarySelection);
                    list.Add(SecondarySelection);
                    list.Add(TertiarySelection);
                    list.Add(dualBindingFeature);
                    list.Add(fleshDecayFeature);
                    list.Add(allAdvanceByLevel[1]);
                }
                else if (lvl == 4 || lvl == 7 || lvl == 10)
                    list.Add(allAdvanceByLevel[lvl]);
                else if (lvl == 2 || lvl == 5 || lvl == 8)
                    list.Add(DualAdvanceSelection);
                else
                    list.Add(SingleAdvanceSelection);

                if (lvl == 3 || lvl == 5 || lvl == 7)
                    list.Add(StatReplacementSelection);
                if (lvl == 3)
                    list.Add(SpellResistanceFeature);
                if (lvl == 6)
                    list.Add(SpellEchoFeature);
                if (lvl == 9)
                    list.Add(CounterAuraFeature);
                if (lvl == 10)
                    list.Add(AscensionFeature);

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
                Ref<BlueprintFeatureBaseReference>(PrimarySelection),
                Ref<BlueprintFeatureBaseReference>(SecondarySelection),
                Ref<BlueprintFeatureBaseReference>(TertiarySelection),
                Ref<BlueprintFeatureBaseReference>(dualBindingFeature)
            });
            Set(Class, "m_Progression", Ref<BlueprintProgressionReference>(progression));

            var assets = f.Assets.Values.ToArray();
            foreach (var bp in assets) PsychicRepairComponents.UniqueNames(bp);
            f.Enable();

            var existing = assets.Select(bp => cache.Load(bp.AssetGuid)).ToArray();
            for (int i = 0; i < assets.Length; i++)
                if (existing[i] != null && existing[i].GetType() != assets[i].GetType())
                    throw new InvalidOperationException("Twinweave GUID belongs to unexpected content: " + assets[i].AssetGuid);
            if (existing.Any(bp => bp != null) && existing.Any(bp => bp == null))
                throw new InvalidOperationException("Twinweave registration is only partially present.");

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

            Reconcile(cache);
        }

        internal enum SpellTradition
        {
            None,
            Arcane,
            Divine,
            Psychic
        }

        internal static SpellTradition GetTradition(BlueprintSpellbook book)
        {
            if (!EligibleBook(book)) return SpellTradition.None;
            if (PsychicCasting.IsPsychic(book)) return SpellTradition.Psychic;
            return book.IsArcane ? SpellTradition.Arcane : SpellTradition.Divine;
        }

        internal static bool EligibleBook(BlueprintSpellbook book)
        {
            if (book == null || book.IsMythic || book.IsAlchemist) return false;
            if (book == TwinweaveSpellbook) return false;
            if (book.CharacterClass == null) return false;
            if (book.CharacterClass == Class) return false;
            if (book.SpellList == null || book.SpellsPerDay == null) return false;
            return true;
        }

        private static BlueprintFeature BuildBookOption(BlueprintsCache cache, PsychicAssets f, BlueprintSpellbook book, int slotIndex)
        {
            string prefix = slotIndex == 0 ? "BookOptPri_" : slotIndex == 1 ? "BookOptSec_" : "BookOptTer_";
            string tag = prefix + book.AssetGuid;
            var map = slotIndex == 0 ? PrimaryBookOptions : slotIndex == 1 ? SecondaryBookOptions : TertiaryBookOptions;
            if (map.TryGetValue(book.AssetGuid, out var cached)) return cached;

            if (cache.Load(Id(T(tag))) is BlueprintFeature existing)
            {
                map[book.AssetGuid] = existing;
                return existing;
            }

            var cls = book.CharacterClass;
            string name = !string.IsNullOrEmpty(cls?.Name) ? cls.Name : (!string.IsNullOrEmpty(book.Name) ? (string)book.Name : book.name);
            if (cls != null && cls.Spellbook != book && !string.IsNullOrEmpty(book.Name))
                name = $"{cls.Name}（{book.Name}）";

            string slotLabel = slotIndex == 0 ? "主施法职业" : slotIndex == 1 ? "第一副施法职业" : "第二副施法职业";
            string desc = $"选定「{name}」作为双源织法者的{slotLabel}法术书。该法术书将被禁止直接施法，但保留在法术书界面中用于升级学法术、抄写卷轴与制作超魔法术，其法术与{{g|Encyclopedia:Caster_Level}}施法者等级{{/g}}将融入双源织法法术书。";

            var option = f.Feature(T(tag), name, desc,
                new TwinweaveSelectBookComponent
                {
                    name = "TwinweaveSelect_" + tag,
                    Book = Ref<BlueprintSpellbookReference>(book),
                    SlotIndex = slotIndex
                },
                new TwinweaveBookOwnedPrerequisite
                {
                    name = "TwinweaveOwned_" + tag,
                    Book = Ref<BlueprintSpellbookReference>(book),
                    SlotIndex = slotIndex
                });
            option.Groups = new[] { FeatureGroup.ReplaceSpellbook };
            if (cls?.Icon != null) Set(option, "m_Icon", cls.Icon);
            PsychicRepairComponents.UniqueNames(option);
            option.OnEnable();
            cache.AddCachedBlueprint(option.AssetGuid, option);
            map[book.AssetGuid] = option;
            return option;
        }

        internal static void Reconcile(BlueprintsCache cache)
        {
            if (cache == null || PrimarySelection == null || SecondarySelection == null || TertiarySelection == null) return;
            try
            {
                PreloadClassSpellbooks(cache);
                var snapshot = SublimeChord.Snapshot(cache);
                var f = new PsychicAssets(cache);

                var books = snapshot.OfType<BlueprintSpellbook>().Where(EligibleBook).ToArray();
                AppendMissing(PrimarySelection, books.Select(b => BuildBookOption(cache, f, b, 0)));
                AppendMissing(SecondarySelection, books.Select(b => BuildBookOption(cache, f, b, 1)));
                AppendMissing(TertiarySelection, books.Select(b => BuildBookOption(cache, f, b, 2)));
            }
            catch (Exception ex)
            {
                ModEntry.TraceNatureTarget("Twinweave.Reconcile warning: " + ex.Message);
            }
        }

        private static void PreloadClassSpellbooks(BlueprintsCache cache)
        {
            var root = cache.Load(BlueprintGuid.Parse(RootId)) as BlueprintRoot;
            var classes = (Get(root?.Progression, "m_CharacterClasses") as BlueprintCharacterClassReference[])
                ?? Array.Empty<BlueprintCharacterClassReference>();
            foreach (var clsRef in classes)
            {
                var cls = clsRef?.Get();
                if (cls == null || !PreloadedClasses.Add(cls.AssetGuid)) continue;
                _ = cls.Spellbook;
                var archRefs = Get(cls, "m_Archetypes") as BlueprintArchetypeReference[];
                if (archRefs != null)
                {
                    foreach (var archRef in archRefs)
                        _ = archRef?.Get()?.ReplaceSpellbook;
                }
            }
        }

        private static void AppendMissing(BlueprintFeatureSelection selection, IEnumerable<BlueprintFeature> items)
        {
            var existingAll = (Get(selection, "m_AllFeatures") as BlueprintFeatureReference[]) ?? Array.Empty<BlueprintFeatureReference>();
            var existingFeat = (Get(selection, "m_Features") as BlueprintFeatureReference[]) ?? Array.Empty<BlueprintFeatureReference>();
            var seen = new HashSet<BlueprintGuid>(existingAll.Where(r => r != null).Select(r => r.Guid));
            var listAll = existingAll.ToList();
            var listFeat = existingFeat.ToList();
            foreach (var item in items)
            {
                if (item != null && seen.Add(item.AssetGuid))
                {
                    var r = Ref<BlueprintFeatureReference>(item);
                    listAll.Add(r);
                    listFeat.Add(r);
                }
            }
            Set(selection, "m_AllFeatures", listAll.ToArray());
            Set(selection, "m_Features", listFeat.ToArray());
        }

        private static BlueprintFeatureReference[] NarrowBooks(BlueprintFeatureSelection selection, Dictionary<BlueprintGuid, BlueprintFeature> map)
        {
            var descriptor = Game.Instance?.LevelUpController?.Preview?.Descriptor
                ?? Game.Instance?.LevelUpController?.Unit?.Descriptor;
            if (descriptor == null) return null;

            var allowed = new HashSet<BlueprintGuid>();
            foreach (var sb in descriptor.Spellbooks)
            {
                if (sb?.Blueprint != null && map.TryGetValue(sb.Blueprint.AssetGuid, out var opt))
                    allowed.Add(opt.AssetGuid);
            }
            foreach (var cd in descriptor.Progression.Classes)
            {
                var def = cd?.CharacterClass?.Spellbook;
                if (def != null && map.TryGetValue(def.AssetGuid, out var opt))
                    allowed.Add(opt.AssetGuid);
                foreach (var arch in cd?.Archetypes ?? Enumerable.Empty<BlueprintArchetype>())
                {
                    if (arch?.ReplaceSpellbook != null && map.TryGetValue(arch.ReplaceSpellbook.AssetGuid, out var aopt))
                        allowed.Add(aopt.AssetGuid);
                }
            }
            if (allowed.Count == 0) return null;
            var current = (Get(selection, "m_AllFeatures") as BlueprintFeatureReference[]) ?? Array.Empty<BlueprintFeatureReference>();
            return current.Where(r => r != null && allowed.Contains(r.Guid)).ToArray();
        }

        internal static bool IsTwinweaveBook(BlueprintSpellbook book)
            => book != null && TwinweaveSpellbook != null && book == TwinweaveSpellbook;

        internal static Spellbook[] ResolveSourceBooks(UnitDescriptor unit)
        {
            if (unit == null) return Array.Empty<Spellbook>();
            var part = unit.Get<UnitPartTwinweave>();
            if (part == null) return Array.Empty<Spellbook>();

            var list = new List<Spellbook>(3);
            foreach (var bp in new[] { part.PrimaryBook, part.SecondaryBook, part.TertiaryBook })
            {
                if (bp == null) continue;
                var sb = unit.Spellbooks.FirstOrDefault(b => b?.Blueprint == bp);
                if (sb != null && !list.Contains(sb))
                    list.Add(sb);
            }
            return list.ToArray();
        }

        internal static int StatModifierFromScore(int score)
            => score >= 10 ? (score - 10) / 2 : (score - 11) / 2;

        internal static int GetAverageCastingStatValue(UnitDescriptor unit, bool permanentWithoutTempBuffs)
        {
            if (unit == null) return 10;
            var sources = ResolveSourceBooks(unit);
            if (sources.Length == 0)
            {
                var defStat = unit.Stats.GetStat<ModifiableValueAttributeStat>(TwinweaveSpellbook?.CastingAttribute ?? StatType.Intelligence);
                if (defStat == null) return 10;
                return permanentWithoutTempBuffs
                    ? (unit.IsPlayerFaction ? defStat.CalculatePermanentValueWithoutTempBuffs() : defStat.BaseValue)
                    : defStat.ModifiedValue;
            }

            int sum = 0;
            foreach (var src in sources)
            {
                var stat = unit.Stats.GetStat<ModifiableValueAttributeStat>(src.Blueprint.CastingAttribute);
                if (stat == null)
                {
                    sum += 10;
                    continue;
                }
                sum += permanentWithoutTempBuffs
                    ? (unit.IsPlayerFaction ? stat.CalculatePermanentValueWithoutTempBuffs() : stat.BaseValue)
                    : stat.ModifiedValue;
            }
            return (int)Math.Floor((double)sum / sources.Length);
        }

        internal static int GetAverageCastingStatBonus(UnitDescriptor unit)
            => StatModifierFromScore(GetAverageCastingStatValue(unit, false));

        internal static StatType GetBestCastingStat(UnitDescriptor unit)
        {
            var sources = ResolveSourceBooks(unit);
            if (sources.Length == 0)
                return TwinweaveSpellbook?.CastingAttribute ?? StatType.Intelligence;

            StatType best = sources[0].Blueprint.CastingAttribute;
            int bestBonus = unit.Stats.GetStat<ModifiableValueAttributeStat>(best)?.Bonus ?? int.MinValue;
            for (int i = 1; i < sources.Length; i++)
            {
                StatType st = sources[i].Blueprint.CastingAttribute;
                int bonus = unit.Stats.GetStat<ModifiableValueAttributeStat>(st)?.Bonus ?? int.MinValue;
                if (bonus > bestBonus)
                {
                    bestBonus = bonus;
                    best = st;
                }
            }
            return best;
        }

        internal static bool HasArcaneSource(UnitDescriptor unit)
            => ResolveSourceBooks(unit).Any(b => b?.Blueprint != null && b.Blueprint.IsArcane && !PsychicCasting.IsPsychic(b.Blueprint));

        internal static bool HasPsychicSource(UnitDescriptor unit)
            => ResolveSourceBooks(unit).Any(b => b?.Blueprint != null && PsychicCasting.IsPsychic(b.Blueprint));

        internal static bool IsExternalForbidden(UnitDescriptor unit, BlueprintSpellbook book)
        {
            if (unit == null || book == null) return false;

            // Vanilla ForbidSpellbookOnAlignmentDeviation skips applying when m_IgnoreFact is null
            // (e.g. DruidAlignmentRestriction), so evaluate active alignment-deviation components directly.
            if (unit.IsPlayerFaction)
            {
                foreach (var fact in unit.Facts.List)
                {
                    if (fact == null || !fact.Active) continue;
                    foreach (var comp in fact.Blueprint.ComponentsArray)
                    {
                        if (comp is ForbidSpellbookOnAlignmentDeviation forbid &&
                            forbid.Spellbooks.HasReference(book) &&
                            (unit.Alignment.ValueRaw.ToMask() & forbid.Alignment) == 0 &&
                            (forbid.IgnoreFact == null || !unit.HasFact(forbid.IgnoreFact)))
                        {
                            return true;
                        }
                    }
                }
            }

            var forbidden = unit.Get<UnitPartForbiddenSpellbooks>();
            if (forbidden == null) return false;
            var entries = AccessTools.Field(typeof(UnitPartForbiddenSpellbooks), "m_Entries")?.GetValue(forbidden) as System.Collections.IList;
            if (entries == null) return false;

            var part = unit.Get<UnitPartTwinweave>();
            bool isTwinweaveManaged = part != null && (part.PrimaryBook == book || part.SecondaryBook == book || part.TertiaryBook == book);
            foreach (var entry in entries)
            {
                if (entry == null) continue;
                var entryBook = AccessTools.Field(entry.GetType(), "Spellbook")?.GetValue(entry) as BlueprintSpellbook;
                if (entryBook != book) continue;
                var reasonObj = AccessTools.Field(entry.GetType(), "Reason")?.GetValue(entry);
                var reason = reasonObj is ForbidSpellbookReason r ? r : ForbidSpellbookReason.Other;
                if (!isTwinweaveManaged || reason != ForbidSpellbookReason.Other)
                    return true;
            }
            return false;
        }

        internal static void SyncTwinweaveSpellbook(UnitDescriptor unit)
        {
            if (unit == null || TwinweaveSpellbook == null) return;
            if (Class == null || unit.Progression.GetClassLevel(Class) <= 0) return;

            var sources = ResolveSourceBooks(unit);
            if (sources.Length == 0) return;

            var twinBook = unit.DemandSpellbook(TwinweaveSpellbook);
            if (twinBook == null) return;

            var part = unit.Ensure<UnitPartTwinweave>();

            // 1. Sync known spells & special lists (domains, school specializations)
            foreach (var src in sources)
            {
                int maxLvl = Math.Min(9, src.MaxSpellLevel);
                if (src.Blueprint.AllSpellsKnown && src.Blueprint.SpellList != null)
                {
                    for (int lvl = 0; lvl <= maxLvl; lvl++)
                    {
                        var list = src.Blueprint.SpellList.GetSpells(lvl);
                        if (list == null) continue;
                        foreach (var sp in list)
                        {
                            if (sp != null && !twinBook.IsKnown(sp))
                                twinBook.AddKnown(lvl, sp, raiseLearnSpellEvent: false);
                        }
                    }
                }
                else
                {
                    for (int lvl = 0; lvl <= maxLvl; lvl++)
                    {
                        foreach (var ad in src.GetKnownSpells(lvl).ToArray())
                        {
                            if (ad?.Blueprint != null && !ad.IsTemporary && !twinBook.IsKnown(ad.Blueprint))
                                twinBook.AddKnown(lvl, ad.Blueprint, raiseLearnSpellEvent: false);
                        }
                    }
                }

                for (int lvl = 0; lvl <= maxLvl; lvl++)
                {
                    foreach (var sp in src.GetSpecialSpells(lvl).ToArray())
                    {
                        if (sp?.Blueprint != null && !twinBook.IsKnown(sp.Blueprint))
                            twinBook.AddKnown(lvl, sp.Blueprint, raiseLearnSpellEvent: false);
                    }
                }
            }

            // 2. Sync non-MagicHack custom (metamagic) spells from source books
            var desiredCustom = new List<(BlueprintAbility Bp, int BaseLevel, int FinalLevel, MetamagicData Meta)>();
            foreach (var src in sources)
            {
                foreach (var custom in src.GetAllCustomSpells().ToArray())
                {
                    if (custom?.Blueprint == null || custom.MagicHackData != null) continue;
                    if (custom.MetamagicData == null || !custom.MetamagicData.NotEmpty) continue;
                    int finalLvl = Math.Min(9, Math.Max(0, src.GetSpellLevel(custom)));
                    int cost = custom.MetamagicData.SpellLevelCost;
                    int baseLvl = Math.Max(0, finalLvl - cost);
                    bool dup = desiredCustom.Any(d => d.Bp == custom.Blueprint && MetamagicEquals(d.Meta, custom.MetamagicData) && d.FinalLevel == finalLvl);
                    if (!dup)
                        desiredCustom.Add((custom.Blueprint, baseLvl, finalLvl, custom.MetamagicData.Clone()));
                }
            }

            var existingCustom = twinBook.GetAllCustomSpells().Where(c => c != null && c.MagicHackData == null).ToArray();
            foreach (var ec in existingCustom)
            {
                int ecLvl = twinBook.GetSpellLevel(ec);
                bool stillWanted = desiredCustom.Any(d => d.Bp == ec.Blueprint && d.FinalLevel == ecLvl && MetamagicEquals(d.Meta, ec.MetamagicData));
                if (!stillWanted)
                    twinBook.RemoveCustomSpell(ec);
            }

            foreach (var d in desiredCustom)
            {
                bool exists = twinBook.GetAllCustomSpells().Any(c =>
                    c != null && c.MagicHackData == null && c.Blueprint == d.Bp &&
                    twinBook.GetSpellLevel(c) == d.FinalLevel && MetamagicEquals(c.MetamagicData, d.Meta));
                if (!exists)
                {
                    var clone = new AbilityData(d.Bp, twinBook, d.BaseLevel)
                    {
                        MetamagicData = d.Meta.Clone()
                    };
                    twinBook.AddCustomSpell(clone);
                }
            }

            // 3. Reapply stored MagicHack fused Spell3 & metamagics after load
            foreach (var custom in twinBook.GetAllCustomSpells().ToArray())
            {
                if (custom?.MagicHackData == null || custom.Blueprint == null) continue;
                if (part.FusedMetamagicEntries.TryGetValue(custom.Blueprint.AssetGuid.ToString(), out var entry))
                {
                    if (entry.Spell3Ref?.Get() != null)
                        SetHackSpell3(custom.MagicHackData, entry.Spell3Ref.Get());
                    var combined = CombineMetamagic(entry.Spell1Meta, entry.Spell2Meta, entry.Spell3Meta);
                    if (combined != null)
                        custom.MetamagicData = combined;
                }
            }

            twinBook.UpdateAllSlotsSize(allowShrink: true);
        }

        internal static bool MetamagicEquals(MetamagicData a, MetamagicData b)
        {
            if (a == null && b == null) return true;
            if (a == null || b == null) return false;
            return a.MetamagicMask == b.MetamagicMask && a.SpellLevelCost == b.SpellLevelCost && a.HeightenLevel == b.HeightenLevel;
        }

        internal static MetamagicData CombineMetamagic(params MetamagicData[] metas)
        {
            Metamagic mask = 0;
            if (metas != null)
            {
                foreach (var m in metas)
                {
                    if (m != null)
                        mask |= m.MetamagicMask;
                }
            }
            if (mask == 0) return null;
            var res = new MetamagicData();
            res.Add(mask);
            // Fused spell's SpellLevel already equals Max(lvl1_with_meta, lvl2_with_meta, lvl3_with_meta);
            // keep SpellLevelCost=0 and HeightenLevel=0 so RuleCalculateAbilityParams does not shift it again.
            res.SpellLevelCost = 0;
            res.HeightenLevel = 0;
            return res;
        }

        // ---------------- MagicHack 3-Slot Storage ----------------
        private sealed class BoxedSpell3
        {
            public BlueprintAbility Spell3;
        }

        private static readonly ConditionalWeakTable<MagicHackData, BoxedSpell3> s_HackSpell3 =
            new ConditionalWeakTable<MagicHackData, BoxedSpell3>();

        internal static BlueprintAbility GetHackSpell3(MagicHackData data)
            => data != null && s_HackSpell3.TryGetValue(data, out var box) ? box.Spell3 : null;

        internal static void SetHackSpell3(MagicHackData data, BlueprintAbility spell3)
        {
            if (data == null) return;
            if (spell3 == null)
                s_HackSpell3.Remove(data);
            else
                s_HackSpell3.GetOrCreateValue(data).Spell3 = spell3;
        }

        private static AbilityEffectRunAction GetSpellRunAction(BlueprintAbility spell)
        {
            if (spell == null) return null;
            return spell.GetComponent<AbilityEffectRunAction>()
                ?? spell.GetComponent<AbilityEffectStickyTouch>()?.TouchDeliveryAbility?.GetComponent<AbilityEffectRunAction>();
        }

        // ---------------- Harmony Patches ----------------

        [HarmonyPatch(typeof(BlueprintsCache), nameof(BlueprintsCache.AddCachedBlueprint))]
        private static class BlueprintPublishedPatch
        {
            private static void Postfix(SimpleBlueprint __1)
            {
                if (__1 is BlueprintSpellbook b && EligibleBook(b))
                {
                    Pending = true;
                    if (Cache != null && PrimarySelection != null && SecondarySelection != null && TertiarySelection != null)
                    {
                        var f = new PsychicAssets(Cache);
                        AppendMissing(PrimarySelection, new[] { BuildBookOption(Cache, f, b, 0) });
                        AppendMissing(SecondarySelection, new[] { BuildBookOption(Cache, f, b, 1) });
                        AppendMissing(TertiarySelection, new[] { BuildBookOption(Cache, f, b, 2) });
                    }
                }
            }
        }

        [HarmonyPatch(typeof(BlueprintFeatureSelection), "get_AllFeatures")]
        private static class SelectionOpenedPatch
        {
            private static void Postfix(BlueprintFeatureSelection __instance,
                ref ReferenceArrayProxy<BlueprintFeature, BlueprintFeatureReference> __result)
            {
                if (Cache == null || Class == null) return;
                if (Pending || SelectionOpens < 6)
                {
                    Pending = false;
                    Reconcile(Cache);
                }
                SelectionOpens++;

                if (__instance == PrimarySelection)
                {
                    var narrowed = NarrowBooks(PrimarySelection, PrimaryBookOptions);
                    if (narrowed != null) __result = new ReferenceArrayProxy<BlueprintFeature, BlueprintFeatureReference>(narrowed);
                }
                else if (__instance == SecondarySelection)
                {
                    var narrowed = NarrowBooks(SecondarySelection, SecondaryBookOptions);
                    if (narrowed != null) __result = new ReferenceArrayProxy<BlueprintFeature, BlueprintFeatureReference>(narrowed);
                }
                else if (__instance == TertiarySelection)
                {
                    var narrowed = NarrowBooks(TertiarySelection, TertiaryBookOptions);
                    if (narrowed != null) __result = new ReferenceArrayProxy<BlueprintFeature, BlueprintFeatureReference>(narrowed);
                }
            }
        }

        [HarmonyPatch(typeof(Spellbook), "get_CasterLevel")]
        private static class TwinweaveCasterLevelPatch
        {
            private static void Postfix(Spellbook __instance, ref int __result)
            {
                if (__instance?.Owner == null || !IsTwinweaveBook(__instance.Blueprint)) return;
                if (Class == null) return;
                int classLevel = __instance.Owner.Progression.GetClassLevel(Class);
                if (classLevel <= 0) return;

                int charLevel = __instance.Owner.Progression.CharacterLevel;
                int baseCl = Math.Min(charLevel, classLevel * 2);
                int mythicBonus = Math.Max(0, __result - __instance.BaseLevel);
                __result = baseCl + mythicBonus;
            }
        }

        [HarmonyPatch(typeof(Spellbook), nameof(Spellbook.GetSpellsPerDay))]
        private static class TwinweaveSpellsPerDayStatPatch
        {
            private static bool Prefix(Spellbook __instance, int spellLevel, ref int __result)
            {
                if (__instance?.Owner == null || !IsTwinweaveBook(__instance.Blueprint)) return true;
                if (spellLevel < 0 || spellLevel > 9)
                {
                    __result = 0;
                    return false;
                }

                int avgMod = GetAverageCastingStatValue(__instance.Owner, false);
                int avgPerm = GetAverageCastingStatValue(__instance.Owner, true);
                if (!__instance.IsStandaloneMythic && Mathf.Min(avgMod, avgPerm) < 10 + spellLevel)
                {
                    __result = 0;
                    return false;
                }

                int count = __instance.Blueprint.SpellsPerDay.GetCount(__instance.CasterLevel, spellLevel);
                if (count == -1)
                {
                    __result = 0;
                    return false;
                }

                int num = count;
                if (!__instance.IsStandaloneMythic)
                {
                    num += __instance.Owner.Get<UnitPartExtraSpellsPerDay>()?.BonusSpells.Get(spellLevel, 0) ?? 0;
                    int num2 = StatModifierFromScore(avgPerm) - spellLevel;
                    if (num2 >= 0 && spellLevel > 0)
                        num += num2 / 4 + 1;
                }

                __result = Math.Max(0, num - 1);
                return false;
            }
        }

        [HarmonyPatch(typeof(Spellbook), nameof(Spellbook.HasEnoughCastingStat))]
        private static class TwinweaveHasEnoughStatPatch
        {
            private static bool Prefix(Spellbook __instance, int currentLevel, ref bool __result)
            {
                if (__instance?.Owner == null || !IsTwinweaveBook(__instance.Blueprint)) return true;
                if (__instance.IsStandaloneMythic)
                {
                    __result = true;
                    return false;
                }
                __result = GetAverageCastingStatValue(__instance.Owner, false) - 10 >= currentLevel;
                return false;
            }
        }

        [HarmonyPatch(typeof(Spellbook), "SpendInternal")]
        private static class TwinweaveSpendStatPatch
        {
            private static bool Prefix(Spellbook __instance, BlueprintAbility blueprint, AbilityData spell, ref bool __result, out StatType? __state)
            {
                __state = null;
                if (__instance?.Owner == null || !IsTwinweaveBook(__instance.Blueprint)) return true;
                if (!__instance.IsStandaloneMythic)
                {
                    int lvl = spell != null ? __instance.GetSpellLevel(spell) : __instance.GetMinSpellLevel(blueprint);
                    if (lvl >= 0 && GetAverageCastingStatValue(__instance.Owner, false) < 10 + lvl)
                    {
                        __result = false;
                        return false;
                    }
                }
                __state = __instance.Blueprint.CastingAttribute;
                __instance.Blueprint.CastingAttribute = GetBestCastingStat(__instance.Owner);
                return true;
            }

            private static void Finalizer(Spellbook __instance, StatType? __state)
            {
                if (__state.HasValue && __instance?.Blueprint != null)
                    __instance.Blueprint.CastingAttribute = __state.Value;
            }
        }

        [HarmonyPatch(typeof(RuleCalculateAbilityParams), nameof(RuleCalculateAbilityParams.OnTrigger))]
        private static class TwinweaveAbilityParamsPatch
        {
            [HarmonyPriority(Priority.First)]
            private static void Prefix(RuleCalculateAbilityParams __instance)
            {
                if (__instance?.Initiator?.Descriptor == null) return;
                var part = __instance.Initiator.Descriptor.Get<UnitPartTwinweave>();
                if (part != null && part.AscensionSpellLocked)
                {
                    if (part.HasAscensionDescriptor(SpellDescriptor.Emotion) &&
                        HasPositiveEmotionBuff(__instance.Initiator.Descriptor))
                    {
                        __instance.AddBonusCasterLevel(1, ModifierDescriptor.UntypedStackable);
                        __instance.AddBonusConcentration(10);
                    }

                    if (part.HasAscensionDescriptor(SpellDescriptor.MindAffecting))
                    {
                        var desc = (__instance.Spell?.SpellDescriptor ?? SpellDescriptor.None) |
                                   (__instance.AbilityData?.Blueprint?.SpellDescriptor ?? SpellDescriptor.None);
                        if ((desc & SpellDescriptor.MindAffecting) != 0)
                            __instance.AddBonusDC(2, ModifierDescriptor.UntypedStackable);
                    }
                }

                if (!IsTwinweaveBook(__instance.Spellbook?.Blueprint)) return;
                if (!__instance.ReplaceStatBonusModifier.HasValue && !__instance.ReplaceStat.HasValue)
                    __instance.ReplaceStatBonusModifier = GetAverageCastingStatBonus(__instance.Initiator.Descriptor);
                if (HasPsychicSource(__instance.Initiator.Descriptor) &&
                    __instance.AbilityData?.SourceItem == null &&
                    !__instance.Initiator.Descriptor.Buffs.Enumerable.Any(b =>
                        b != null && PsychicCasting.CenterBuffs.Contains(b.Blueprint.AssetGuid) && !b.IsSuppressed && b.IsTurnedOn))
                {
                    __instance.AddBonusConcentration(-10);
                }
            }
        }

        [HarmonyPatch(typeof(MagicHackSpellbookComponent), nameof(MagicHackSpellbookComponent.GetMaxDamageDicesForAction))]
        private static class TwinweaveUncapMagicHackDicePatch
        {
            private static bool Prefix(MagicHackSpellbookComponent __instance, ref int __result)
            {
                if (__instance != null && __instance.name == "TwinweaveMagicHackComponent")
                {
                    __result = int.MaxValue;
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(Spellbook), nameof(Spellbook.CalcSlotsLimit))]
        private static class TwinweaveSpecialSlotLimitPatch
        {
            private static void Postfix(Spellbook __instance, int spellLevel, SpellSlotType slotType, ref int __result)
            {
                if (__instance?.Owner == null || !IsTwinweaveBook(__instance.Blueprint)) return;
                if (slotType != SpellSlotType.Favorite || spellLevel < 1 || spellLevel > __instance.MaxSpellLevel) return;
                var part = __instance.Owner.Get<UnitPartTwinweave>();
                if (part == null || !part.AscensionSpellLocked) return;
                var school = part.ActiveAscensionSchool;
                if (school != SpellSchool.None && school != SpellSchool.Universalist)
                    __result = Math.Max(__result, 1);
            }
        }

        [HarmonyPatch(typeof(Spellbook), nameof(Spellbook.GetMemorizeSlots))]
        private static class TwinweaveMemorizeFusedPatch
        {
            private static void Postfix(Spellbook __instance, List<SpellSlot> spells, AbilityData spellData, SpellSlot slot, ref SpellSlot[] __result)
            {
                if (__instance == null || !IsTwinweaveBook(__instance.Blueprint) || spellData == null || spells == null) return;

                var part = __instance.Owner?.Get<UnitPartTwinweave>();
                var ascSchool = part != null && part.AscensionSpellLocked ? part.ActiveAscensionSchool : SpellSchool.None;
                bool matchesAscSchool = ascSchool != SpellSchool.None && ascSchool != SpellSchool.Universalist &&
                                        spellData.SpellSchool == ascSchool;

                if (matchesAscSchool && slot != null && slot.Type == SpellSlotType.Favorite)
                {
                    __result = new[] { slot };
                    return;
                }

                if (__result != null) return;
                if (spellData.MagicHackData == null) return;

                if (slot != null)
                {
                    if (slot.Type == SpellSlotType.Favorite || slot.Type == SpellSlotType.Domain)
                        return;
                    __result = new[] { slot };
                    return;
                }

                var freeSlot = (matchesAscSchool
                        ? spells.FirstOrDefault(s => s != null && s.SpellShell == null && s.Type == SpellSlotType.Favorite)
                        : null)
                    ?? spells.FirstOrDefault(s =>
                        s != null && s.SpellShell == null &&
                        (s.Type == SpellSlotType.Common || s.Type == SpellSlotType.DomainAndCommon))
                    ?? spells.FirstOrDefault(s => s != null && s.SpellShell == null && s.Type == SpellSlotType.Opposite);
                if (freeSlot != null)
                    __result = new[] { freeSlot };
            }
        }

        [HarmonyPatch(typeof(ActionBarSpellbookHelper), nameof(ActionBarSpellbookHelper.Fetch))]
        private static class TwinweaveActionBarFilterPatch
        {
            private static void Postfix(UnitEntityData unit, ref List<MechanicActionBarSlotSpell> __result)
            {
                if (unit?.Descriptor == null || __result == null || __result.Count == 0) return;
                if (Class == null || unit.Descriptor.Progression.GetClassLevel(Class) <= 0) return;
                var part = unit.Descriptor.Get<UnitPartTwinweave>();
                if (part == null) return;

                var primary = part.PrimaryBook;
                var secondary = part.SecondaryBook;
                var tertiary = part.TertiaryBook;
                if (primary == null && secondary == null && tertiary == null) return;

                __result.RemoveAll(slot =>
                {
                    var book = slot?.Spell?.Spellbook?.Blueprint;
                    return book != null && (book == primary || book == secondary || book == tertiary);
                });
            }
        }

        [HarmonyPatch(typeof(AbilityData), "get_IsAffectedByArcaneSpellFailure")]
        private static class TwinweaveArcaneSpellFailurePatch
        {
            private static void Postfix(AbilityData __instance, ref bool __result)
            {
                if (__instance == null || __instance.Caster == null) return;
                if (!IsTwinweaveBook(__instance.Spellbook?.Blueprint)) return;
                if (!HasArcaneSource(__instance.Caster))
                {
                    __result = false;
                    return;
                }
                if (__instance.Blueprint != null && __instance.Blueprint.GetComponent<AbilityDeliverTouch>() == null)
                    __result = true;
            }
        }

        [HarmonyPatch(typeof(AbilityData), "get_IsAvailableForCast")]
        private static class TwinweaveAvailabilityPatch
        {
            private static void Postfix(AbilityData __instance, ref bool __result)
            {
                if (!__result || __instance?.Caster == null) return;
                if (!IsTwinweaveBook(__instance.Spellbook?.Blueprint)) return;

                var unit = __instance.Caster;
                foreach (var src in ResolveSourceBooks(unit))
                {
                    if (src != null && IsExternalForbidden(unit, src.Blueprint))
                    {
                        __result = false;
                        return;
                    }
                }

                if (HasPsychicSource(unit) && !__instance.HasMetamagic(PsychicCasting.Logical) &&
                    unit.Get<UnitPartTwinweave>()?.HasAscensionDescriptor(SpellDescriptor.Emotion) != true)
                {
                    if (unit.State?.HasCondition(UnitCondition.Frightened) == true ||
                        unit.Buffs.Enumerable.Any(b => b != null && !b.IsSuppressed && b.IsTurnedOn &&
                            ((b.Context?.SpellDescriptor ?? SpellDescriptor.None) & PsychicCasting.EmotionBlock) != 0))
                    {
                        __result = false;
                    }
                }
            }
        }

        internal static bool HasPositiveEmotionBuff(UnitDescriptor unit)
        {
            if (unit?.Buffs == null) return false;
            foreach (var b in unit.Buffs.Enumerable)
            {
                if (b == null || !b.IsTurnedOn || b.IsSuppressed) continue;
                var desc = (b.Context?.SpellDescriptor ?? SpellDescriptor.None) |
                           (b.Blueprint?.SpellDescriptor ?? SpellDescriptor.None);
                if ((desc & SpellDescriptor.Emotion) == 0) continue;
                if ((desc & SpellDescriptor.NegativeEmotion) != 0) continue;
                if (b.Blueprint != null && b.Blueprint.Harmful) continue;
                return true;
            }
            return false;
        }

        internal static bool IsMindImmuneCreatureType(UnitDescriptor unit)
        {
            if (unit == null) return false;
            foreach (var idStr in new[] { UndeadTypeId, ConstructTypeId, PlantTypeId, VerminTypeId })
            {
                var bp = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(BlueprintGuid.Parse(idStr));
                if (bp != null && unit.HasFact(bp)) return true;
            }
            return false;
        }

        [HarmonyPatch(typeof(PsychicCasting), nameof(PsychicCasting.IsEmotionBlocked))]
        private static class TwinweaveEmotionUnblockPatch
        {
            private static void Postfix(AbilityData spell, ref bool __result)
            {
                if (__result && spell?.Caster?.Get<UnitPartTwinweave>()?.HasAscensionDescriptor(SpellDescriptor.Emotion) == true)
                    __result = false;
            }
        }

        private static class AscensionBypassHelper
        {
            private const SpellDescriptor FearMask = SpellDescriptor.Fear | SpellDescriptor.Shaken | SpellDescriptor.Frightened;
            private const SpellDescriptor MindMask = SpellDescriptor.MindAffecting | SpellDescriptor.Charm | SpellDescriptor.Compulsion;

            internal static bool ShouldBypass(UnitEntityData caster, SpellDescriptor targetImmunity, SpellDescriptor incoming)
            {
                if (caster == null) return false;
                var part = caster.Get<UnitPartTwinweave>();
                if (part == null || !part.AscensionSpellLocked) return false;

                if (part.HasAscensionDescriptor(SpellDescriptor.Fear) &&
                    (incoming & FearMask) != 0 && (targetImmunity & FearMask) != 0 &&
                    (targetImmunity & incoming & ~FearMask) == 0)
                    return true;

                if (part.HasAscensionDescriptor(SpellDescriptor.MindAffecting) &&
                    (incoming & SpellDescriptor.MindAffecting) != 0 && (targetImmunity & MindMask) != 0 &&
                    (targetImmunity & incoming & ~MindMask) == 0)
                    return true;

                if (part.HasAscensionDescriptor(SpellDescriptor.Charm) &&
                    (incoming & SpellDescriptor.Charm) != 0 && (targetImmunity & SpellDescriptor.Charm) != 0 &&
                    (targetImmunity & incoming & ~SpellDescriptor.Charm) == 0)
                    return true;

                return false;
            }

            internal static UnitEntityData GetOwner(object component)
            {
                if (component == null) return null;
                var m = AccessTools.Method(component.GetType(), "get_Owner");
                var v = m?.Invoke(component, null);
                return v as UnitEntityData ?? (v as UnitDescriptor)?.Unit;
            }
        }

        [HarmonyPatch(typeof(BuffDescriptorImmunity), "IsImmune")]
        private static class TwinweaveAscensionBuffImmunityPatch
        {
            private static void Postfix(BuffDescriptorImmunity __instance, MechanicsContext context, ref bool __result)
            {
                if (!__result || __instance == null || context?.MaybeCaster == null) return;
                if (AscensionBypassHelper.ShouldBypass(context.MaybeCaster, __instance.Descriptor.Value, context.SpellDescriptor))
                    __result = false;
            }
        }

        [HarmonyPatch]
        private static class TwinweaveAscensionSpellImmunityPatch
        {
            private static MethodBase TargetMethod() =>
                AccessTools.Method(typeof(UnitPartSpellResistance), "CanApply",
                    new[] { typeof(UnitPartSpellResistance.SpellImmunity), typeof(MechanicsContext) });

            private static bool Prefix(UnitPartSpellResistance __instance, UnitPartSpellResistance.SpellImmunity immunity, MechanicsContext context, ref bool __result)
            {
                if (context?.MaybeCaster == null || immunity.Type != SpellImmunityType.SpellDescriptor) return true;
                if (AscensionBypassHelper.ShouldBypass(context.MaybeCaster, immunity.SpellDescriptor, context.SpellDescriptor))
                {
                    __result = false;
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(UnitState), nameof(UnitState.HasConditionImmunity))]
        private static class TwinweaveAscensionConditionImmunityPatch
        {
            private static void Postfix(UnitCondition condition, ref bool __result)
            {
                if (!__result) return;
                if (condition != UnitCondition.Shaken && condition != UnitCondition.Frightened && condition != UnitCondition.Cowering)
                    return;
                var ctx = ContextData<MechanicsContext.Data>.Current?.Context;
                if (ctx?.MaybeCaster == null) return;
                if (ctx.MaybeCaster.Get<UnitPartTwinweave>()?.HasAscensionDescriptor(SpellDescriptor.Fear) == true &&
                    (ctx.SpellDescriptor & (SpellDescriptor.Fear | SpellDescriptor.Shaken | SpellDescriptor.Frightened)) != 0)
                {
                    __result = false;
                }
            }
        }

        private static class MindTargetRestrictionHelper
        {
            private static readonly string[] MindImmuneIds = { UndeadTypeId, ConstructTypeId, PlantTypeId, VerminTypeId };

            internal static bool ShouldAllow(AbilityData ability, UnitEntityData caster, UnitEntityData target, BlueprintUnitFact[] checkedFacts, BlueprintComponent instance)
            {
                if (caster == null || target == null || checkedFacts == null) return false;
                if (caster.Get<UnitPartTwinweave>()?.HasAscensionDescriptor(SpellDescriptor.MindAffecting) != true) return false;
                if (ability != null && (ability.SpellDescriptor & SpellDescriptor.MindAffecting) == 0) return false;
                if (ability != null && ability.Blueprint?.TargetRestrictions != null &&
                    !ability.Blueprint.TargetRestrictions.Any(r => ReferenceEquals(r, instance)))
                    return false;

                var guids = new HashSet<BlueprintGuid>(MindImmuneIds.Select(BlueprintGuid.Parse));
                bool hasAnyMindType = checkedFacts.Any(f => f != null && guids.Contains(f.AssetGuid));
                if (!hasAnyMindType) return false;

                foreach (var f in checkedFacts)
                {
                    if (f == null || guids.Contains(f.AssetGuid)) continue;
                    if (target.HasFact(f)) return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(AbilityTargetHasFact), nameof(AbilityTargetHasFact.IsTargetRestrictionPassed))]
        private static class TwinweaveMindTargetFactPatch
        {
            private static void Postfix(AbilityTargetHasFact __instance, UnitEntityData caster, TargetWrapper target, ref bool __result)
            {
                if (__result || !__instance.Inverted || __instance.FromCaster) return;
                var a = NatureTargeting01448.Current;
                if (MindTargetRestrictionHelper.ShouldAllow(a, caster, target?.Unit, __instance.CheckedFacts.ToArray(), __instance))
                    __result = true;
            }
        }

        [HarmonyPatch(typeof(AbilityTargetHasNoFactUnless), nameof(AbilityTargetHasNoFactUnless.IsTargetRestrictionPassed))]
        private static class TwinweaveMindTargetUnlessPatch
        {
            private static void Postfix(AbilityTargetHasNoFactUnless __instance, UnitEntityData caster, TargetWrapper target, ref bool __result)
            {
                if (__result) return;
                var a = NatureTargeting01448.Current;
                if (MindTargetRestrictionHelper.ShouldAllow(a, caster, target?.Unit, __instance.CheckedFacts.ToArray(), __instance))
                    __result = true;
            }
        }

        [HarmonyPatch(typeof(RuleRollDice), nameof(RuleRollDice.OnTrigger))]
        private static class TwinweaveMindSaveRerollPatch
        {
            private static readonly ConditionalWeakTable<RuleRollDice, object> s_Seen = new ConditionalWeakTable<RuleRollDice, object>();

            private static void Prefix(RuleRollDice __instance, RulebookEventContext context)
            {
                if (!(__instance is RuleRollD20) || s_Seen.TryGetValue(__instance, out _)) return;
                if (!(context?.PreviousEvent is RuleSavingThrow save) || save.Initiator == null) return;
                var part = save.Initiator.Get<UnitPartTwinweave>();
                if (part == null || !part.HasAscensionDescriptor(SpellDescriptor.MindAffecting)) return;

                var desc = (save.Reason?.Context?.SpellDescriptor ?? SpellDescriptor.None) |
                           (save.Reason?.Context?.SourceAbility?.SpellDescriptor ?? SpellDescriptor.None) |
                           (save.Buff?.SpellDescriptor ?? SpellDescriptor.None);
                if ((desc & SpellDescriptor.MindAffecting) == 0) return;

                s_Seen.Add(__instance, new object());
                var fact = AscensionFeature != null ? save.Initiator.GetFact(AscensionFeature) : null;
                __instance.AddReroll(1, true, fact);
            }
        }

        [HarmonyPatch(typeof(ContextActionApplyBuff), "CalculateDuration")]
        private static class TwinweaveCompulsionDurationPatch
        {
            private static void Postfix(ContextActionApplyBuff __instance, MechanicsContext context, ref TimeSpan? __result)
            {
                if (!__result.HasValue || __instance.Permanent || __instance.SameDuration) return;
                var caster = context?.MaybeCaster;
                if (caster == null || caster.Get<UnitPartTwinweave>()?.HasAscensionDescriptor(SpellDescriptor.Compulsion) != true) return;
                var desc = (context.SpellDescriptor) |
                           (context.SourceAbility?.SpellDescriptor ?? SpellDescriptor.None) |
                           (__instance.Buff?.SpellDescriptor ?? SpellDescriptor.None);
                if ((desc & SpellDescriptor.Compulsion) != 0)
                    __result = __result.Value + __result.Value;
            }
        }

        [HarmonyPatch(typeof(ModifiableValue), nameof(ModifiableValue.AddModifier), new[] { typeof(ModifiableValue.Modifier) })]
        private static class TwinweaveEmotionModifierPatch
        {
            private static readonly ConditionalWeakTable<ModifiableValue.Modifier, object> s_Amplified =
                new ConditionalWeakTable<ModifiableValue.Modifier, object>();

            private static void Prefix(ModifiableValue.Modifier mod)
            {
                if (mod == null || mod.ModValue == 0 || s_Amplified.TryGetValue(mod, out _)) return;
                var ctx = mod.Source?.MaybeContext;
                if (ctx?.MaybeCaster == null) return;
                if (ctx.MaybeCaster.Get<UnitPartTwinweave>()?.HasAscensionDescriptor(SpellDescriptor.Emotion) != true) return;

                var desc = ctx.SpellDescriptor |
                           (ctx.SourceAbility?.SpellDescriptor ?? SpellDescriptor.None) |
                           ((ctx.AssociatedBlueprint as BlueprintBuff)?.SpellDescriptor ?? SpellDescriptor.None) |
                           ((ctx.AssociatedBlueprint as BlueprintAbility)?.SpellDescriptor ?? SpellDescriptor.None);
                if ((desc & SpellDescriptor.Emotion) == 0) return;

                s_Amplified.Add(mod, new object());
                if (mod.ModValue > 0) mod.ModValue += 2;
                else mod.ModValue -= 2;
            }
        }

        [HarmonyPatch(typeof(Polymorph), nameof(Polymorph.KeepSlots), MethodType.Getter)]
        private static class TwinweavePolymorphKeepSlotsGetterPatch
        {
            private static readonly PropertyInfo OwnerProp =
                AccessTools.Property(typeof(Polymorph), "Owner");

            private static void Postfix(Polymorph __instance, ref bool __result)
            {
                if (__result || __instance == null) return;
                var owner = OwnerProp?.GetValue(__instance) as UnitEntityData;
                if (owner?.Get<UnitPartTwinweave>()?.HasAscensionDescriptor(SpellDescriptor.Polymorph) == true)
                    __result = true;
            }
        }

        [HarmonyPatch(typeof(UnitBody), nameof(UnitBody.ApplyPolymorphEffect))]
        private static class TwinweavePolymorphKeepSlotsBodyPatch
        {
            private static void Prefix(UnitBody __instance, ref bool keepSlots)
            {
                if (keepSlots) return;
                if (__instance?.Owner?.Get<UnitPartTwinweave>()?.HasAscensionDescriptor(SpellDescriptor.Polymorph) == true)
                    keepSlots = true;
            }
        }

        [HarmonyPatch(typeof(Polymorph), "OnActivate")]
        private static class TwinweavePolymorphBonusPatch
        {
            private static readonly PropertyInfo OwnerProp =
                AccessTools.Property(typeof(Polymorph), "Owner");
            private static readonly PropertyInfo RuntimeProp =
                AccessTools.Property(typeof(Polymorph), "Runtime");
            private static readonly PropertyInfo DataProp =
                AccessTools.Property(typeof(UnitBuffComponentDelegate<PolymorphData>), "Data");

            private static void Postfix(Polymorph __instance)
            {
                if (__instance == null) return;
                var owner = OwnerProp?.GetValue(__instance) as UnitEntityData;
                if (owner == null) return;
                if (owner.Get<UnitPartTwinweave>()?.HasAscensionDescriptor(SpellDescriptor.Polymorph) != true) return;
                var data = DataProp?.GetValue(__instance) as PolymorphData;
                var runtime = RuntimeProp?.GetValue(__instance) as EntityFactComponent;
                if (data == null || runtime == null) return;

                if (__instance.StrengthBonus != 0)
                {
                    var m = owner.Stats.Strength.AddModifier(4, runtime, ModifierDescriptor.UntypedStackable);
                    if (m != null) data.AppliedModifiers.Add(m);
                }
                if (__instance.DexterityBonus != 0)
                {
                    var m = owner.Stats.Dexterity.AddModifier(4, runtime, ModifierDescriptor.UntypedStackable);
                    if (m != null) data.AppliedModifiers.Add(m);
                }
                if (__instance.ConstitutionBonus != 0)
                {
                    var m = owner.Stats.Constitution.AddModifier(4, runtime, ModifierDescriptor.UntypedStackable);
                    if (m != null) data.AppliedModifiers.Add(m);
                }
                if (__instance.NaturalArmor != 0)
                {
                    var m = owner.Stats.AC.AddModifier(2, runtime, ModifierDescriptor.UntypedStackable);
                    if (m != null) data.AppliedModifiers.Add(m);
                }
            }
        }

        [HarmonyPatch(typeof(Spellbook), nameof(Spellbook.AddCustomSpell))]
        private static class TwinweaveSyncOnAddCustomPatch
        {
            private static void Postfix(Spellbook __instance)
            {
                if (__instance?.Owner == null || IsTwinweaveBook(__instance.Blueprint)) return;
                if (ResolveSourceBooks(__instance.Owner).Contains(__instance))
                    SyncTwinweaveSpellbook(__instance.Owner);
            }
        }

        [HarmonyPatch(typeof(Spellbook), nameof(Spellbook.RemoveCustomSpell))]
        private static class TwinweaveSyncOnRemoveCustomPatch
        {
            private static void Postfix(Spellbook __instance)
            {
                if (__instance?.Owner == null || IsTwinweaveBook(__instance.Blueprint)) return;
                if (ResolveSourceBooks(__instance.Owner).Contains(__instance))
                    SyncTwinweaveSpellbook(__instance.Owner);
            }
        }

        [HarmonyPatch(typeof(SelectFeature), nameof(SelectFeature.Apply))]
        private static class TwinweaveSelectAdvancePatch
        {
            private static void Postfix(SelectFeature __instance, UnitDescriptor unit)
            {
                if (unit == null) return;
                var feature = __instance?.Item?.Feature;
                if (feature == null) return;
                foreach (var c in feature.GetComponents<TwinweaveAdvanceOneComponent>())
                {
                    if (c.ViaSelection)
                        unit.Ensure<UnitPartTwinweave>().AdvanceOne(c.SlotIndex);
                }
            }
        }

        // MagicHack 3-Slot Runtime, Descriptor, Description & Execution
        [ThreadStatic]
        private static BlueprintAbility s_ActiveMagicHackSpell3;

        [HarmonyPatch(typeof(MagicHackData), nameof(MagicHackData.Clone))]
        private static class MagicHackClonePatch
        {
            private static void Postfix(MagicHackData __instance, MagicHackData __result)
            {
                var sp3 = GetHackSpell3(__instance);
                if (sp3 != null && __result != null)
                    SetHackSpell3(__result, sp3);
            }
        }

        [HarmonyPatch(typeof(MagicHackData), nameof(MagicHackData.IsSameHack))]
        private static class MagicHackIsSamePatch
        {
            private static void Postfix(MagicHackData __instance, MagicHackData otherHack, ref bool __result)
            {
                if (__result)
                    __result = GetHackSpell3(__instance) == GetHackSpell3(otherHack);
            }
        }

        [HarmonyPatch(typeof(MagicHackData), nameof(MagicHackData.GetDefaultName))]
        private static class MagicHackDefaultNamePatch
        {
            private static void Postfix(MagicHackData __instance, ref string __result)
            {
                var sp3 = GetHackSpell3(__instance);
                if (sp3 != null)
                    __result = __result + "/" + sp3.Name;
            }
        }

        [HarmonyPatch(typeof(AbilityData), "get_SpellDescriptor")]
        private static class MagicHackDescriptorPatch
        {
            private static void Postfix(AbilityData __instance, ref SpellDescriptor __result)
            {
                var sp3 = GetHackSpell3(__instance?.MagicHackData);
                if (sp3 != null)
                    __result |= sp3.SpellDescriptor;
            }
        }

        [HarmonyPatch(typeof(AbilityData), "GetDescriptionForMagickHack")]
        private static class MagicHackDescriptionPatch
        {
            private static void Postfix(AbilityData __instance, ref string __result)
            {
                var sp3 = GetHackSpell3(__instance?.MagicHackData);
                if (sp3 == null || string.IsNullOrEmpty(__result)) return;
                string acronym = sp3.GetComponent<AbilityEffectStickyTouch>()?.TouchDeliveryAbility?.NameForAcronym
                    ?? sp3.NameForAcronym
                    ?? string.Empty;
                string clean = System.Text.RegularExpressions.Regex.Replace(acronym, @"\s+", string.Empty);
                string link = $"<b><color=#703565><link=\"Spells{clean}\">{sp3.Name}</link></color></b>";
                __result = __result + "\n+ " + link;
            }
        }

        [HarmonyPatch(typeof(AbilityEffectRunAction), nameof(AbilityEffectRunAction.Apply))]
        private static class MagicHackRunActionApplyPatch
        {
            private static void Prefix(AbilityExecutionContext context, out BlueprintAbility __state)
            {
                __state = s_ActiveMagicHackSpell3;
                s_ActiveMagicHackSpell3 = GetHackSpell3(context?.Ability?.MagicHackData);
            }

            private static void Finalizer(BlueprintAbility __state)
            {
                s_ActiveMagicHackSpell3 = __state;
            }
        }

        [HarmonyPatch(typeof(ActionList), MethodType.Constructor, new[] { typeof(ActionList), typeof(ActionList) })]
        private static class MagicHackActionListConcatPatch
        {
            private static void Postfix(ActionList __instance)
            {
                var sp3 = s_ActiveMagicHackSpell3;
                if (sp3 == null || __instance == null) return;
                s_ActiveMagicHackSpell3 = null;
                var actions3 = GetSpellRunAction(sp3)?.Actions?.Actions;
                if (actions3 != null && actions3.Length > 0)
                    __instance.Actions = (__instance.Actions ?? Array.Empty<GameAction>()).Concat(actions3).ToArray();
            }
        }

        // MagicHack Mixer 3-Slot & Metamagic Preservation
        private sealed class MixerMetamagicState
        {
            public AbilityData Spell1;
            public AbilityData Spell2;
            public AbilityData Spell3;
            public BlueprintAbility Spell3Bp;
            public BlueprintAbility SavedSpell3Bp;
            public MetamagicData Spell1MetaOverride;
            public MetamagicData Spell2MetaOverride;
            public MetamagicData Spell3MetaOverride;
            public readonly ReactiveProperty<AbilityDataVM> Spell3Prop = new ReactiveProperty<AbilityDataVM>();
        }

        private sealed class MixerViewState
        {
            public Transform Spell3Root;
            public SpellbookMixerSlotPCView Spell3Slot;
            public IDisposable Spell3Sub;
            public IDisposable DropSub;
            public OwlcatButton AscensionLockBtn;
            public TextMeshProUGUI AscensionLockLabel;
            public IDisposable AscensionSub1;
            public IDisposable AscensionSub2;
            public bool SavedTransforms;
            public Transform Slot1Root;
            public Transform Slot2Root;
            public Vector3 Spell1Pos;
            public Vector3 Spell2Pos;
            public Vector3 Spell1Scale;
            public Vector3 Spell2Scale;
        }

        private sealed class TwinweaveRightClickClear : MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler
        {
            public Action OnRightClick;

            public void OnPointerClick(UnityEngine.EventSystems.PointerEventData eventData)
            {
                if (eventData != null && eventData.button == UnityEngine.EventSystems.PointerEventData.InputButton.Right)
                    OnRightClick?.Invoke();
            }
        }

        private static readonly ConditionalWeakTable<SpellbookMagicHackMixerVM, MixerMetamagicState> s_MixerStates =
            new ConditionalWeakTable<SpellbookMagicHackMixerVM, MixerMetamagicState>();

        private static readonly ConditionalWeakTable<object, SpellbookMagicHackMixerVM> s_InputToVm =
            new ConditionalWeakTable<object, SpellbookMagicHackMixerVM>();

        private static readonly ConditionalWeakTable<SpellbookMagicHackMixerPCView, MixerViewState> s_ViewStates =
            new ConditionalWeakTable<SpellbookMagicHackMixerPCView, MixerViewState>();

        private static readonly System.Reflection.FieldInfo MixerCurrentInputField =
            AccessTools.Field(typeof(SpellbookMagicHackMixerVM), "m_CurrentInput");

        private static readonly System.Reflection.MethodInfo MixerUpdateResultMethod =
            AccessTools.Method(typeof(SpellbookMagicHackMixerVM), "UpdateResult");

        private static void RegisterMixerInput(SpellbookMagicHackMixerVM vm)
        {
            if (vm == null) return;
            var input = MixerCurrentInputField?.GetValue(vm);
            if (input != null)
            {
                s_InputToVm.Remove(input);
                s_InputToVm.Add(input, vm);
            }
        }

        private static void TrySelectSpell3(SpellbookMagicHackMixerVM vm, AbilityData abilityData)
        {
            if (vm?.Spellbook?.Value == null || !IsTwinweaveBook(vm.Spellbook.Value.Blueprint)) return;
            if (abilityData != null && (abilityData.SpellLevel == 0 || abilityData.MagicHackData != null)) return;

            RegisterMixerInput(vm);
            var book = vm.Spellbook.Value;
            var st = s_MixerStates.GetOrCreateValue(vm);
            var input = MixerCurrentInputField?.GetValue(vm);
            var bp = abilityData?.Blueprint;

            if (input != null && bp != null)
            {
                var sp1Prop = AccessTools.Field(input.GetType(), "Spell_1")?.GetValue(input) as ReactiveProperty<BlueprintAbility>;
                var sp2Prop = AccessTools.Field(input.GetType(), "Spell_2")?.GetValue(input) as ReactiveProperty<BlueprintAbility>;
                if (sp1Prop != null && sp1Prop.Value == bp)
                {
                    sp1Prop.Value = st.Spell3Bp;
                    var prev1 = st.Spell1;
                    var prev1Meta = st.Spell1MetaOverride;
                    st.Spell1 = st.Spell3;
                    st.Spell1MetaOverride = st.Spell3MetaOverride;
                    st.Spell3 = prev1;
                    st.Spell3MetaOverride = prev1Meta;
                }
                else if (sp2Prop != null && sp2Prop.Value == bp)
                {
                    sp2Prop.Value = st.Spell3Bp;
                    var prev2 = st.Spell2;
                    var prev2Meta = st.Spell2MetaOverride;
                    st.Spell2 = st.Spell3;
                    st.Spell2MetaOverride = st.Spell3MetaOverride;
                    st.Spell3 = prev2;
                    st.Spell3MetaOverride = prev2Meta;
                }
            }

            st.Spell3 = abilityData;
            st.Spell3Bp = bp;
            st.Spell3MetaOverride = abilityData?.MetamagicData?.Clone();
            st.Spell3Prop.Value = new AbilityDataVM(abilityData ?? (bp != null ? book.GetKnownSpell(bp) : null), book, null);

            if (input != null)
                AccessTools.Method(input.GetType(), "Validate")?.Invoke(input, null);
            MixerUpdateResultMethod?.Invoke(vm, null);
            vm.Reset.Execute();
        }

        private static void MergeSpell3IntoValidation(object reactiveData, BlueprintAbility sp3)
        {
            if (reactiveData == null || sp3 == null) return;
            var t = reactiveData.GetType();
            var schools = AccessTools.Field(t, "m_Schools")?.GetValue(reactiveData) as List<SpellSchool>;
            var throwTypes = AccessTools.Field(t, "m_ThrowTypes")?.GetValue(reactiveData) as List<SavingThrowType>;
            var targetTypes = AccessTools.Field(t, "m_TargetTypes")?.GetValue(reactiveData) as List<SpellTargetType>;
            var targetSources = AccessTools.Field(t, "m_TargetTypeSource")?.GetValue(reactiveData) as Dictionary<SpellTargetType, BlueprintAbility>;

            if (schools != null)
            {
                var sc = sp3.GetComponent<SpellComponent>();
                if (sc != null && sc.School != SpellSchool.None && sc.School != SpellSchool.Universalist && !schools.Contains(sc.School))
                    schools.Add(sc.School);
            }

            if (throwTypes != null)
            {
                var tmp = new List<SavingThrowType>();
                SpellbookMagicHackUtility.FetchThrowTypes(sp3, null, tmp);
                foreach (var tt in tmp)
                {
                    if (tt != SavingThrowType.Unknown && !throwTypes.Contains(tt))
                        throwTypes.Add(tt);
                }
            }

            if (targetTypes != null && targetSources != null)
            {
                var tmpTypes = new List<SpellTargetType>();
                var tmpSources = new Dictionary<SpellTargetType, BlueprintAbility>();
                SpellbookMagicHackUtility.FetchTargetTypes(sp3, null, tmpTypes, tmpSources);
                foreach (var tt in tmpTypes)
                {
                    if (!targetTypes.Contains(tt))
                        targetTypes.Add(tt);
                    if (!targetSources.ContainsKey(tt) && tmpSources.TryGetValue(tt, out var srcBp))
                        targetSources[tt] = srcBp;
                }
            }

            var schoolProp = AccessTools.Field(t, "School")?.GetValue(reactiveData) as ReactiveProperty<SpellSchool>;
            if (schoolProp != null && schools != null && !schools.Contains(schoolProp.Value))
                schoolProp.Value = schools.FirstOrDefault();

            var throwProp = AccessTools.Field(t, "ThrowType")?.GetValue(reactiveData) as ReactiveProperty<SavingThrowType>;
            if (throwProp != null && throwTypes != null && !throwTypes.Contains(throwProp.Value))
                throwProp.Value = throwTypes.FirstOrDefault();

            var targetProp = AccessTools.Field(t, "TargetType")?.GetValue(reactiveData) as ReactiveProperty<SpellTargetType>;
            if (targetProp != null && targetTypes != null)
            {
                if (!targetTypes.Contains(targetProp.Value))
                    targetProp.Value = targetTypes.FirstOrDefault();
                var srcProp = AccessTools.Field(t, "Spell_TargetType_Source")?.GetValue(reactiveData) as ReactiveProperty<BlueprintAbility>;
                if (srcProp != null && targetSources != null)
                    srcProp.Value = targetSources.TryGetValue(targetProp.Value, out var srcBp) ? srcBp : null;
            }
        }

        [HarmonyPatch]
        private static class MixerReactiveValidatePatch
        {
            private static System.Reflection.MethodBase TargetMethod()
                => AccessTools.Method(typeof(SpellbookMagicHackMixerVM).GetNestedType("ReactiveData", System.Reflection.BindingFlags.NonPublic), "Validate");

            private static void Postfix(object __instance)
            {
                if (__instance == null || !s_InputToVm.TryGetValue(__instance, out var vm)) return;
                if (vm?.Spellbook?.Value == null || !IsTwinweaveBook(vm.Spellbook.Value.Blueprint)) return;
                var st = s_MixerStates.GetOrCreateValue(vm);
                if (st.Spell3Bp != null)
                    MergeSpell3IntoValidation(__instance, st.Spell3Bp);
            }
        }

        [HarmonyPatch]
        private static class MixerReactiveIsEqualPatch
        {
            private static System.Reflection.MethodBase TargetMethod()
                => AccessTools.Method(typeof(SpellbookMagicHackMixerVM).GetNestedType("ReactiveData", System.Reflection.BindingFlags.NonPublic), "IsEqual");

            private static void Postfix(object __instance, ref bool __result)
            {
                if (!__result || __instance == null || !s_InputToVm.TryGetValue(__instance, out var vm)) return;
                if (vm?.Spellbook?.Value == null || !IsTwinweaveBook(vm.Spellbook.Value.Blueprint)) return;
                var st = s_MixerStates.GetOrCreateValue(vm);
                if (st.Spell3Bp != st.SavedSpell3Bp)
                    __result = false;
            }
        }

        [HarmonyPatch(typeof(SpellbookMagicHackMixerVM), MethodType.Constructor, new[] { typeof(IReactiveProperty<UnitDescriptor>), typeof(IReactiveProperty<Spellbook>) })]
        private static class MixerCtorPatch
        {
            private static void Postfix(SpellbookMagicHackMixerVM __instance)
            {
                if (__instance?.Spellbook?.Value == null || !IsTwinweaveBook(__instance.Spellbook.Value.Blueprint)) return;
                RegisterMixerInput(__instance);
            }
        }

        private static readonly System.Reflection.PropertyInfo MixerViewModelProp =
            AccessTools.Property(typeof(Owlcat.Runtime.UI.MVVM.ViewBase<SpellbookMagicHackMixerVM>), "ViewModel")
            ?? AccessTools.Property(typeof(SpellbookMagicHackMixerView), "ViewModel");

        private static bool FindSlotRoots(Transform t1, Transform t2, Transform stopAt, out Transform root1, out Transform root2)
        {
            root1 = t1;
            root2 = t2;
            if (t1 == null || t2 == null) return false;

            var ancestors1 = new HashSet<Transform>();
            for (var p = t1; p != null; p = p.parent)
            {
                ancestors1.Add(p);
                if (p == stopAt) break;
            }

            Transform lca = null;
            for (var p = t2; p != null; p = p.parent)
            {
                if (ancestors1.Contains(p))
                {
                    lca = p;
                    break;
                }
                if (p == stopAt) break;
            }
            if (lca == null) return false;

            root1 = t1;
            while (root1 != null && root1.parent != lca)
                root1 = root1.parent;

            root2 = t2;
            while (root2 != null && root2.parent != lca)
                root2 = root2.parent;

            return root1 != null && root2 != null && root1 != root2;
        }

        [HarmonyPatch(typeof(SpellbookMagicHackMixerPCView), "BindViewImplementation")]
        private static class MixerViewBindPatch
        {
            private static void Postfix(SpellbookMagicHackMixerPCView __instance)
            {
                if (__instance == null) return;
                var vm = MixerViewModelProp?.GetValue(__instance) as SpellbookMagicHackMixerVM;
                var vs = s_ViewStates.GetOrCreateValue(__instance);
                vs.Spell3Sub?.Dispose();
                vs.DropSub?.Dispose();
                vs.Spell3Sub = null;
                vs.DropSub = null;

                var spell1View = AccessTools.Field(typeof(SpellbookMagicHackMixerView), "m_Spell1")?.GetValue(__instance) as SpellbookMixerSlotView;
                var spell2View = AccessTools.Field(typeof(SpellbookMagicHackMixerView), "m_Spell2")?.GetValue(__instance) as SpellbookMixerSlotView;
                if (spell1View == null || spell2View == null)
                    return;

                if (!vs.SavedTransforms)
                {
                    if (!FindSlotRoots(spell1View.transform, spell2View.transform, __instance.transform, out vs.Slot1Root, out vs.Slot2Root))
                    {
                        vs.Slot1Root = spell1View.transform;
                        vs.Slot2Root = spell2View.transform;
                    }
                    vs.SavedTransforms = true;
                    vs.Spell1Pos = vs.Slot1Root.localPosition;
                    vs.Spell2Pos = vs.Slot2Root.localPosition;
                    vs.Spell1Scale = vs.Slot1Root.localScale;
                    vs.Spell2Scale = vs.Slot2Root.localScale;
                }

                bool isTwinweave = vm?.Spellbook?.Value != null && IsTwinweaveBook(vm.Spellbook.Value.Blueprint);
                if (!isTwinweave)
                {
                    vs.Slot1Root.localPosition = vs.Spell1Pos;
                    vs.Slot1Root.localScale = vs.Spell1Scale;
                    vs.Slot2Root.localPosition = vs.Spell2Pos;
                    vs.Slot2Root.localScale = vs.Spell2Scale;
                    if (vs.Spell3Root != null)
                        vs.Spell3Root.gameObject.SetActive(false);
                    return;
                }

                if (vs.Spell3Slot == null)
                {
                    var cloneObj = UnityEngine.Object.Instantiate(vs.Slot2Root.gameObject, vs.Slot2Root.parent, false);
                    cloneObj.name = "TwinweaveSpell3Slot";
                    vs.Spell3Root = cloneObj.transform;
                    vs.Spell3Root.SetSiblingIndex(vs.Slot2Root.GetSiblingIndex() + 1);
                    vs.Spell3Slot = cloneObj.GetComponentInChildren<SpellbookMixerSlotPCView>(true);
                    if (vs.Spell3Slot != null)
                    {
                        var rightClick = vs.Spell3Slot.gameObject.GetComponent<TwinweaveRightClickClear>()
                            ?? vs.Spell3Slot.gameObject.AddComponent<TwinweaveRightClickClear>();
                        rightClick.OnRightClick = () =>
                        {
                            var curVm = MixerViewModelProp?.GetValue(__instance) as SpellbookMagicHackMixerVM;
                            if (curVm != null) TrySelectSpell3(curVm, null);
                        };
                    }
                }

                if (vs.Spell3Slot != null && vs.Spell3Root != null)
                {
                    const float slotScale = 0.74f;
                    var parentLayout = vs.Slot2Root.parent != null
                        ? vs.Slot2Root.parent.GetComponent<UnityEngine.UI.LayoutGroup>()
                        : null;

                    vs.Spell3Root.gameObject.SetActive(true);
                    vs.Slot1Root.localScale = vs.Spell1Scale * slotScale;
                    vs.Slot2Root.localScale = vs.Spell2Scale * slotScale;
                    vs.Spell3Root.localScale = vs.Spell2Scale * slotScale;

                    if (parentLayout == null)
                    {
                        Vector3 span = vs.Spell2Pos - vs.Spell1Pos;
                        if (span.sqrMagnitude > 1f)
                        {
                            Vector3 dir = span.normalized;
                            float halfSpan = span.magnitude * 0.5f;
                            Vector3 center = (vs.Spell1Pos + vs.Spell2Pos) * 0.5f;
                            // Keep the center result slot unobstructed: place Spell1 & Spell2 on the left wing, Spell3 on the right wing.
                            vs.Slot1Root.localPosition = center - dir * (halfSpan * 1.42f);
                            vs.Slot2Root.localPosition = center - dir * (halfSpan * 0.80f);
                            vs.Spell3Root.localPosition = vs.Spell2Pos;
                        }
                    }
                    else if (vs.Slot2Root.parent is RectTransform parentRt)
                    {
                        UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(parentRt);
                    }

                    var st = s_MixerStates.GetOrCreateValue(vm);
                    if (st.Spell3Prop.Value == null)
                        st.Spell3Prop.Value = new AbilityDataVM(null, vm.Spellbook.Value, null);
                    vs.Spell3Sub = st.Spell3Prop.Subscribe(x => vs.Spell3Slot.Bind(x));
                    vs.DropSub = vs.Spell3Slot.OnDropCommand.Subscribe(x => TrySelectSpell3(vm, x?.SpellData));
                }

                BindAscensionLockButton(__instance, vm, vs);
            }
        }

        private static void BindAscensionLockButton(SpellbookMagicHackMixerPCView view, SpellbookMagicHackMixerVM vm, MixerViewState vs)
        {
            vs.AscensionSub1?.Dispose();
            vs.AscensionSub2?.Dispose();
            vs.AscensionSub1 = null;
            vs.AscensionSub2 = null;

            var unit = vm?.Unit?.Value;
            bool hasAscension = unit != null && AscensionFeature != null && unit.HasFact(AscensionFeature);
            if (!hasAscension)
            {
                if (vs.AscensionLockBtn != null)
                    vs.AscensionLockBtn.gameObject.SetActive(false);
                return;
            }

            if (vs.AscensionLockBtn == null)
            {
                var writeBtn = AccessTools.Field(typeof(SpellbookMagicHackMixerView), "m_WriteSpellButton")?.GetValue(view) as OwlcatButton;
                if (writeBtn == null) return;
                var cloneGo = UnityEngine.Object.Instantiate(writeBtn.gameObject, writeBtn.transform.parent, false);
                cloneGo.name = "TwinweaveAscensionLockButton";
                var rt = cloneGo.transform as RectTransform;
                var srcRt = writeBtn.transform as RectTransform;
                if (rt != null && srcRt != null)
                    rt.anchoredPosition = srcRt.anchoredPosition + new Vector2(0f, srcRt.rect.height + 8f);
                vs.AscensionLockBtn = cloneGo.GetComponent<OwlcatButton>();
                vs.AscensionLockLabel = cloneGo.GetComponentInChildren<TextMeshProUGUI>(true);
            }

            if (vs.AscensionLockBtn == null) return;
            vs.AscensionLockBtn.gameObject.SetActive(true);
            vs.AscensionLockBtn.OnLeftClick.RemoveAllListeners();
            vs.AscensionLockBtn.OnLeftClick.AddListener(() => OnAscensionLockClicked(vm, vs));

            Action refreshBtn = () =>
            {
                var curUnit = vm?.Unit?.Value;
                var part = curUnit?.Get<UnitPartTwinweave>();
                if (part != null && part.AscensionSpellLocked)
                {
                    string spName = part.AscensionSpellRef?.Get()?.Name ?? "已锁定法术";
                    if (vs.AscensionLockLabel != null)
                        vs.AscensionLockLabel.text = "已永固：" + spName;
                    vs.AscensionLockBtn.Interactable = false;
                }
                else
                {
                    if (vs.AscensionLockLabel != null)
                        vs.AscensionLockLabel.text = "永固升华";
                    var spell = vm?.Result?.Value?.SpellData;
                    vs.AscensionLockBtn.Interactable = spell?.MagicHackData != null;
                }
            };

            vs.AscensionSub1 = vm.Result.Subscribe(_ => refreshBtn());
            vs.AscensionSub2 = vm.CanCombine.Subscribe(_ => refreshBtn());
            refreshBtn();
        }

        private static void OnAscensionLockClicked(SpellbookMagicHackMixerVM vm, MixerViewState vs)
        {
            var unit = vm?.Unit?.Value;
            var book = vm?.Spellbook?.Value;
            if (unit == null || book == null || !IsTwinweaveBook(book.Blueprint)) return;
            var part = unit.Ensure<UnitPartTwinweave>();
            if (part.AscensionSpellLocked) return;

            var spellData = vm.Result?.Value?.SpellData;
            if (spellData?.MagicHackData == null) return;

            string msg = "【不可逆警告】确定要将当前融合法术铭刻入「永固之印」吗？\n\n一旦确认定型，该特殊融合槽位将被永久锁定，除洗点外无法以任何方式清空、替换或修改。你将在本局游戏中永久获得该融合法术所含全部法术描述符与学派对应的飞升加成。";
            UIUtility.ShowMessageBox(msg, MessageModalBase.ModalType.Dialog, btn =>
            {
                if (btn != MessageModalBase.ButtonType.Yes) return;

                if (vm.CanCombine.Value)
                    vm.TryWriteNewSpell();

                var finalSpell = vm.Result?.Value?.SpellData ?? spellData;
                if (finalSpell?.Blueprint == null || finalSpell.MagicHackData == null) return;

                var hack = finalSpell.MagicHackData;
                var sp3 = GetHackSpell3(hack);
                SpellDescriptor allDesc = finalSpell.SpellDescriptor;
                if (hack.Spell1 != null) allDesc |= hack.Spell1.SpellDescriptor;
                if (hack.Spell2 != null) allDesc |= hack.Spell2.SpellDescriptor;
                if (sp3 != null) allDesc |= sp3.SpellDescriptor;

                part.AscensionSpellLocked = true;
                part.AscensionSpellRef = Ref<BlueprintAbilityReference>(finalSpell.Blueprint);
                part.AscensionDescriptors = (long)allDesc;
                part.AscensionSchool = (int)hack.SpellSchool;
                part.AscensionSpellLevel = Math.Max(1, finalSpell.SpellLevel);
                part.AscensionMetamagicMask = (long)(finalSpell.MetamagicData?.MetamagicMask ?? 0);

                RefreshAscensionEffects(unit);
                if (vs?.AscensionLockLabel != null)
                    vs.AscensionLockLabel.text = "已永固：" + (finalSpell.Blueprint.Name ?? "已锁定法术");
                if (vs?.AscensionLockBtn != null)
                    vs.AscensionLockBtn.Interactable = false;
            });
        }

        internal static void RefreshAscensionEffects(UnitDescriptor unit)
        {
            if (unit == null) return;
            if (AscensionFeature != null)
            {
                var fact = unit.Facts.Get(AscensionFeature);
                fact?.SelectComponents<TwinweaveAscensionComponent>().ForEach(c => c.RefreshTypeFacts());
            }
            SyncTwinweaveSpellbook(unit);
        }

        [HarmonyPatch(typeof(SpellbookMagicHackMixerView), "DestroyViewImplementation")]
        private static class MixerViewDestroyPatch
        {
            private static void Postfix(SpellbookMagicHackMixerView __instance)
            {
                if (__instance is SpellbookMagicHackMixerPCView pcView && s_ViewStates.TryGetValue(pcView, out var vs))
                {
                    vs.Spell3Sub?.Dispose();
                    vs.DropSub?.Dispose();
                    vs.AscensionSub1?.Dispose();
                    vs.AscensionSub2?.Dispose();
                    vs.Spell3Sub = null;
                    vs.DropSub = null;
                    vs.AscensionSub1 = null;
                    vs.AscensionSub2 = null;
                    if (vs.AscensionLockBtn != null)
                        vs.AscensionLockBtn.gameObject.SetActive(false);
                }
            }
        }

        [HarmonyPatch(typeof(SpellbookMagicHackMixerVM), nameof(SpellbookMagicHackMixerVM.TrySelectSpell1))]
        private static class MixerSelect1Patch
        {
            private static void Postfix(SpellbookMagicHackMixerVM __instance, AbilityData abilityData)
            {
                if (__instance?.Spellbook?.Value == null || !IsTwinweaveBook(__instance.Spellbook.Value.Blueprint)) return;
                if (abilityData != null && (abilityData.SpellLevel == 0 || abilityData.MagicHackData != null)) return;
                RegisterMixerInput(__instance);
                var st = s_MixerStates.GetOrCreateValue(__instance);
                if (abilityData?.Blueprint != null && st.Spell3Bp == abilityData.Blueprint)
                {
                    st.Spell3 = st.Spell1;
                    st.Spell3Bp = st.Spell1?.Blueprint;
                    st.Spell3MetaOverride = st.Spell1MetaOverride;
                    st.Spell3Prop.Value = new AbilityDataVM(st.Spell3, __instance.Spellbook.Value, null);
                }
                st.Spell1 = abilityData;
                st.Spell1MetaOverride = abilityData?.MetamagicData?.Clone();
                ReapplyMixerMetamagic(__instance);
            }
        }

        [HarmonyPatch(typeof(SpellbookMagicHackMixerVM), nameof(SpellbookMagicHackMixerVM.TrySelectSpell2))]
        private static class MixerSelect2Patch
        {
            private static void Postfix(SpellbookMagicHackMixerVM __instance, AbilityData abilityData)
            {
                if (__instance?.Spellbook?.Value == null || !IsTwinweaveBook(__instance.Spellbook.Value.Blueprint)) return;
                if (abilityData != null && (abilityData.SpellLevel == 0 || abilityData.MagicHackData != null)) return;
                RegisterMixerInput(__instance);
                var st = s_MixerStates.GetOrCreateValue(__instance);
                if (abilityData?.Blueprint != null && st.Spell3Bp == abilityData.Blueprint)
                {
                    st.Spell3 = st.Spell2;
                    st.Spell3Bp = st.Spell2?.Blueprint;
                    st.Spell3MetaOverride = st.Spell2MetaOverride;
                    st.Spell3Prop.Value = new AbilityDataVM(st.Spell3, __instance.Spellbook.Value, null);
                }
                st.Spell2 = abilityData;
                st.Spell2MetaOverride = abilityData?.MetamagicData?.Clone();
                ReapplyMixerMetamagic(__instance);
            }
        }

        [HarmonyPatch(typeof(SpellbookMagicHackMixerVM), nameof(SpellbookMagicHackMixerVM.ResetCurrentInputToSlot))]
        private static class MixerResetPatch
        {
            private static void Postfix(SpellbookMagicHackMixerVM __instance)
            {
                if (__instance?.Spellbook?.Value == null || !IsTwinweaveBook(__instance.Spellbook.Value.Blueprint)) return;
                RegisterMixerInput(__instance);
                var book = __instance.Spellbook.Value;
                var st = s_MixerStates.GetOrCreateValue(__instance);
                st.Spell1 = null;
                st.Spell2 = null;
                st.Spell3 = null;
                st.Spell3Bp = null;
                st.SavedSpell3Bp = null;
                st.Spell1MetaOverride = null;
                st.Spell2MetaOverride = null;
                st.Spell3MetaOverride = null;

                var unit = __instance.Unit?.Value;
                var part = unit?.Get<UnitPartTwinweave>();
                var currentSpell = AccessTools.Field(typeof(SpellbookMagicHackMixerVM), "m_CurrentSpell")?.GetValue(__instance) as AbilityData;
                if (part != null && currentSpell?.Blueprint != null &&
                    part.FusedMetamagicEntries.TryGetValue(currentSpell.Blueprint.AssetGuid.ToString(), out var saved))
                {
                    st.Spell1MetaOverride = saved.Spell1Meta?.Clone();
                    st.Spell2MetaOverride = saved.Spell2Meta?.Clone();
                    st.Spell3MetaOverride = saved.Spell3Meta?.Clone();
                    st.Spell3Bp = saved.Spell3Ref?.Get();
                    st.SavedSpell3Bp = st.Spell3Bp;
                    if (st.Spell3Bp != null)
                        st.Spell3 = book.GetKnownSpell(st.Spell3Bp);

                    st.Spell3Prop.Value = new AbilityDataVM(st.Spell3, book, null);
                    var input = MixerCurrentInputField?.GetValue(__instance);
                    if (input != null && st.Spell3Bp != null)
                        AccessTools.Method(input.GetType(), "Validate")?.Invoke(input, null);

                    ReapplyMixerMetamagic(__instance);
                    __instance.HasChanges.Value = false;
                    __instance.CanCombine.Value = false;
                }
                else
                {
                    st.Spell3Prop.Value = new AbilityDataVM(null, book, null);
                }
            }
        }

        [HarmonyPatch(typeof(SpellbookMagicHackMixerVM), "UpdateResult")]
        private static class MixerUpdateResultPatch
        {
            private static void Postfix(SpellbookMagicHackMixerVM __instance)
            {
                if (__instance?.Spellbook?.Value == null || !IsTwinweaveBook(__instance.Spellbook.Value.Blueprint)) return;
                RegisterMixerInput(__instance);
                ReapplyMixerMetamagic(__instance);
            }
        }

        [HarmonyPatch(typeof(SpellbookMagicHackMixerVM), nameof(SpellbookMagicHackMixerVM.TryWriteNewSpell))]
        private static class MixerWritePatch
        {
            private static void Prefix(SpellbookMagicHackMixerVM __instance)
            {
                if (__instance?.Spellbook?.Value == null || !IsTwinweaveBook(__instance.Spellbook.Value.Blueprint)) return;
                if (!__instance.CanCombine.Value) return;
                var unit = __instance.Unit?.Value;
                var spell = __instance.Result?.Value?.SpellData;
                if (unit == null || spell?.Blueprint == null) return;

                var st = s_MixerStates.GetOrCreateValue(__instance);
                var part = unit.Ensure<UnitPartTwinweave>();
                string key = spell.Blueprint.AssetGuid.ToString();
                bool hasMeta = (st.Spell1MetaOverride != null && st.Spell1MetaOverride.NotEmpty) ||
                               (st.Spell2MetaOverride != null && st.Spell2MetaOverride.NotEmpty) ||
                               (st.Spell3MetaOverride != null && st.Spell3MetaOverride.NotEmpty);
                if (hasMeta || st.Spell3Bp != null)
                {
                    part.FusedMetamagicEntries[key] = new FusedMetamagicEntry
                    {
                        Spell1Meta = st.Spell1MetaOverride?.Clone(),
                        Spell2Meta = st.Spell2MetaOverride?.Clone(),
                        Spell3Meta = st.Spell3MetaOverride?.Clone(),
                        Spell3Ref = st.Spell3Bp != null ? Ref<BlueprintAbilityReference>(st.Spell3Bp) : null
                    };
                }
                else
                {
                    part.FusedMetamagicEntries.Remove(key);
                }
                st.SavedSpell3Bp = st.Spell3Bp;
            }
        }

        private static void ReapplyMixerMetamagic(SpellbookMagicHackMixerVM vm)
        {
            if (vm == null) return;
            var book = vm.Spellbook?.Value;
            if (book == null || !IsTwinweaveBook(book.Blueprint)) return;

            var currentSpellField = AccessTools.Field(typeof(SpellbookMagicHackMixerVM), "m_CurrentSpell");
            var currentSpell = currentSpellField?.GetValue(vm) as AbilityData;
            if (currentSpell?.MagicHackData == null) return;

            var st = s_MixerStates.GetOrCreateValue(vm);
            if (st.Spell3Bp != null)
                SetHackSpell3(currentSpell.MagicHackData, st.Spell3Bp);
            else
                SetHackSpell3(currentSpell.MagicHackData, null);

            if (currentSpell.MagicHackData.AdditionalAoeBlueprint == null &&
                st.Spell3Bp != null &&
                st.Spell3Bp != currentSpell.MagicHackData.DeliverBlueprint &&
                st.Spell3Bp.GetComponent<AdditionalAoeForMagicHack>() != null)
            {
                currentSpell.MagicHackData.AdditionalAoeBlueprint = st.Spell3Bp;
            }

            var m1 = st.Spell1MetaOverride;
            var m2 = st.Spell2MetaOverride;
            var m3 = st.Spell3MetaOverride;
            var combined = CombineMetamagic(m1, m2, m3);

            int base1 = book.GetSpellLevel(book.GetKnownSpell(currentSpell.MagicHackData.Spell1));
            int base2 = book.GetSpellLevel(book.GetKnownSpell(currentSpell.MagicHackData.Spell2));
            int lvl1 = st.Spell1 != null ? book.GetSpellLevel(st.Spell1) : base1;
            int lvl2 = st.Spell2 != null ? book.GetSpellLevel(st.Spell2) : base2;
            if (m1 != null) lvl1 = Math.Max(lvl1, base1 + m1.SpellLevelCost);
            if (m2 != null) lvl2 = Math.Max(lvl2, base2 + m2.SpellLevelCost);

            int lvl3 = 0;
            if (st.Spell3Bp != null)
            {
                int base3 = book.GetSpellLevel(book.GetKnownSpell(st.Spell3Bp));
                lvl3 = st.Spell3 != null ? book.GetSpellLevel(st.Spell3) : base3;
                if (m3 != null) lvl3 = Math.Max(lvl3, base3 + m3.SpellLevelCost);
            }

            int fusedLevel = Math.Min(9, Math.Max(1, Math.Max(lvl1, Math.Max(lvl2, lvl3))));
            currentSpell.MagicHackData.SpellLevel = fusedLevel;
            var newData = new AbilityData(currentSpell.Blueprint, book, fusedLevel)
            {
                MagicHackData = currentSpell.MagicHackData,
                MetamagicData = combined
            };
            currentSpellField.SetValue(vm, newData);
            vm.Result.Value = new AbilityDataVM(newData, book, null);
            vm.HasChanges.Value = true;
            vm.CanCombine.Value = true;
        }

        // ---------------- Flesh Decay & Stat Replacement Helpers ----------------
        internal static bool HasWisForDex(UnitDescriptor unit)
            => unit?.Get<UnitPartTwinweave>()?.WisForDexCount > 0;

        internal static bool HasChaForCon(UnitDescriptor unit)
            => unit?.Get<UnitPartTwinweave>()?.ChaForConCount > 0;

        internal static bool HasIntForStr(UnitDescriptor unit)
            => unit?.Get<UnitPartTwinweave>()?.IntForStrCount > 0;

        private static bool HasWisForDex(CharacterStats stats)
            => stats?.Owner != null && HasWisForDex(stats.Owner);

        private static bool HasChaForCon(CharacterStats stats)
            => stats?.Owner != null && HasChaForCon(stats.Owner);

        private static readonly System.Reflection.FieldInfo ModifiableValueStatsField =
            AccessTools.Field(typeof(ModifiableValue), "m_Stats");

        private static CharacterStats GetStats(ModifiableValue mv)
            => mv != null ? ModifiableValueStatsField?.GetValue(mv) as CharacterStats : null;

        [HarmonyPatch(typeof(ModifiableValueSavingThrow), "CalculateBaseValue")]
        private static class TwinweaveSavingThrowBasePatch
        {
            private static bool Prefix(ModifiableValueSavingThrow __instance, int baseValue, ref int __result)
            {
                var stats = GetStats(__instance);
                if (stats == null) return true;
                if (__instance.Type == StatType.SaveReflex && HasWisForDex(stats))
                {
                    __result = baseValue + stats.Wisdom.Bonus;
                    return false;
                }
                if (__instance.Type == StatType.SaveFortitude && HasChaForCon(stats))
                {
                    __result = baseValue + stats.Charisma.Bonus;
                    return false;
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(ModifiableValueInitiative), "UpdateInternalModifiers")]
        private static class TwinweaveInitiativeStatPatch
        {
            private static readonly System.Reflection.FieldInfo DexBonusField =
                AccessTools.Field(typeof(ModifiableValueInitiative), "m_DexBonus");

            private static void Postfix(ModifiableValueInitiative __instance)
            {
                var stats = GetStats(__instance);
                if (stats == null || !HasWisForDex(stats)) return;
                var oldMod = DexBonusField?.GetValue(__instance) as ModifiableValue.Modifier;
                oldMod?.Remove();
                var newMod = __instance.AddModifier(stats.Wisdom.Bonus, ModifierDescriptor.DexterityBonus);
                DexBonusField?.SetValue(__instance, newMod);
            }
        }

        [HarmonyPatch(typeof(RuleCalculateAttackBonusWithoutTarget), nameof(RuleCalculateAttackBonusWithoutTarget.OnTrigger))]
        private static class TwinweaveAttackStatPatch
        {
            [HarmonyPriority(Priority.First)]
            private static void Prefix(RuleCalculateAttackBonusWithoutTarget __instance)
            {
                var unit = __instance?.Initiator?.Descriptor;
                if (unit == null) return;
                StatType effective = ContextData<AttackBonusStatReplacement>.Current?.Stat ?? __instance.AttackBonusStat;
                bool isRanged = __instance.Weapon?.Blueprint?.IsRanged ?? false;

                if (HasWisForDex(unit) && (effective == StatType.Dexterity || (effective == StatType.Unknown && isRanged)))
                {
                    __instance.AttackBonusStat = StatType.Wisdom;
                }
                else if (HasIntForStr(unit) && (effective == StatType.Strength || (effective == StatType.Unknown && !isRanged)))
                {
                    __instance.AttackBonusStat = StatType.Intelligence;
                }
            }
        }

        [HarmonyPatch(typeof(RuleCalculateBaseCMB), nameof(RuleCalculateBaseCMB.OnTrigger))]
        private static class TwinweaveCmbStatPatch
        {
            [HarmonyPriority(Priority.First)]
            private static void Prefix(RuleCalculateBaseCMB __instance)
            {
                var unit = __instance?.Initiator?.Descriptor;
                if (unit == null) return;
                if (HasIntForStr(unit) && (!__instance.ReplaceStrength.HasValue || __instance.ReplaceStrength.Value == StatType.Strength))
                    __instance.ReplaceStrength = StatType.Intelligence;
            }
        }

        [HarmonyPatch(typeof(RuleCalculateBaseCMD), nameof(RuleCalculateBaseCMD.OnTrigger))]
        private static class TwinweaveCmdStatPatch
        {
            [HarmonyPriority(Priority.First)]
            private static void Prefix(RuleCalculateBaseCMD __instance)
            {
                var unit = __instance?.Initiator?.Descriptor;
                if (unit == null) return;
                if (HasIntForStr(unit) && (!__instance.ReplaceStrength.HasValue || __instance.ReplaceStrength.Value == StatType.Strength))
                    __instance.ReplaceStrength = StatType.Intelligence;
                if (HasWisForDex(unit) && (!__instance.ReplaceDexterity.HasValue || __instance.ReplaceDexterity.Value == StatType.Dexterity))
                    __instance.ReplaceDexterity = StatType.Wisdom;
            }
        }

        [HarmonyPatch(typeof(EncumbranceHelper), nameof(EncumbranceHelper.GetCarryingCapacity), new[] { typeof(UnitDescriptor) })]
        private static class TwinweaveCarryingCapacityPatch
        {
            private static readonly System.Reflection.MethodInfo CombineWeightMethod =
                AccessTools.Method(typeof(EncumbranceHelper), "CombineWeight");
            private static readonly System.Reflection.PropertyInfo LightProp =
                AccessTools.Property(typeof(EncumbranceHelper.CarryingCapacity), nameof(EncumbranceHelper.CarryingCapacity.Light));
            private static readonly System.Reflection.PropertyInfo MediumProp =
                AccessTools.Property(typeof(EncumbranceHelper.CarryingCapacity), nameof(EncumbranceHelper.CarryingCapacity.Medium));
            private static readonly System.Reflection.PropertyInfo HeavyProp =
                AccessTools.Property(typeof(EncumbranceHelper.CarryingCapacity), nameof(EncumbranceHelper.CarryingCapacity.Heavy));
            private static readonly System.Reflection.PropertyInfo CurrentWeightProp =
                AccessTools.Property(typeof(EncumbranceHelper.CarryingCapacity), nameof(EncumbranceHelper.CarryingCapacity.CurrentWeight));

            private static void Postfix(UnitDescriptor unit, ref EncumbranceHelper.CarryingCapacity __result)
            {
                if (unit == null || !HasIntForStr(unit)) return;
                int intScore = unit.Stats.Intelligence;
                int extra = unit.Get<UnitPartAdditionalEncumbrance>()?.AdditionalEncumbrance ?? 0;
                object boxed = EncumbranceHelper.GetCarryingCapacity(intScore);
                var baseCap = (EncumbranceHelper.CarryingCapacity)boxed;
                if (extra != 0 && CombineWeightMethod != null)
                {
                    LightProp?.SetValue(boxed, (int)CombineWeightMethod.Invoke(null, new object[] { baseCap.Light, extra, 333333333 }));
                    MediumProp?.SetValue(boxed, (int)CombineWeightMethod.Invoke(null, new object[] { baseCap.Medium, extra, 666666666 }));
                    HeavyProp?.SetValue(boxed, (int)CombineWeightMethod.Invoke(null, new object[] { baseCap.Heavy, extra, 1000000000 }));
                }
                CurrentWeightProp?.SetValue(boxed, __result.CurrentWeight);
                __result = (EncumbranceHelper.CarryingCapacity)boxed;
            }
        }

        // ---------------- 3/6/9 Level: SR, Spell Echo & Counter Aura ----------------
        internal static void TriggerSpellNegatedReward(UnitDescriptor unit, int spellLevel)
        {
            if (unit == null || spellLevel <= 0) return;
            var part = unit.Ensure<UnitPartTwinweave>();
            int lvl = Class != null ? unit.Progression.GetClassLevel(Class) : 0;

            if (lvl >= 3 && SrRewardBuff != null)
            {
                part.PendingSrRewardLevel = spellLevel;
                var existing = unit.Buffs.GetBuff(SrRewardBuff);
                existing?.Remove();
                unit.AddBuff(SrRewardBuff, unit.Unit, spellLevel.Rounds().Seconds);
            }

            if (lvl >= 6)
            {
                var now = Game.Instance.TimeController.GameTime;
                if (now > part.FreeCastExpireTime)
                    part.FreeCastMaxLevel = spellLevel;
                else
                    part.FreeCastMaxLevel = Math.Max(part.FreeCastMaxLevel, spellLevel);
                part.FreeCastExpireTime = now + 1.Rounds().Seconds;
            }
        }

        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.SpendFromSpellbook))]
        private static class TwinweaveFreeCastPatch
        {
            private static bool Prefix(AbilityData __instance)
            {
                if (__instance?.Spellbook == null || __instance.Caster == null) return true;
                if (__instance.SaveSpellbookSlot) return true;
                if (!IsTwinweaveBook(__instance.Spellbook.Blueprint)) return true;

                var part = __instance.Caster.Get<UnitPartTwinweave>();
                if (part == null || part.FreeCastMaxLevel <= 0) return true;

                var now = Game.Instance.TimeController.GameTime;
                if (now <= part.FreeCastExpireTime && __instance.SpellLevel < part.FreeCastMaxLevel)
                {
                    part.FreeCastMaxLevel = 0;
                    part.FreeCastExpireTime = TimeSpan.Zero;
                    return false;
                }
                return true;
            }
        }
    }

    public sealed class FusedMetamagicEntry
    {
        [JsonProperty]
        public MetamagicData Spell1Meta;

        [JsonProperty]
        public MetamagicData Spell2Meta;

        [JsonProperty]
        public MetamagicData Spell3Meta;

        [JsonProperty]
        public BlueprintAbilityReference Spell3Ref;
    }

    public sealed class TwinweaveSpellcastingPrerequisite : Prerequisite
    {
        protected override bool CheckInternal(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            if (unit == null) return false;
            var eligible = unit.Spellbooks
                .Where(b => b != null && Twinweave.EligibleBook(b.Blueprint) && b.MaxSpellLevel >= 1)
                .ToArray();
            if (!eligible.Any(b => b.MaxSpellLevel >= 2)) return false;

            bool hasArcane = eligible.Any(b => Twinweave.GetTradition(b.Blueprint) == Twinweave.SpellTradition.Arcane);
            bool hasDivine = eligible.Any(b => Twinweave.GetTradition(b.Blueprint) == Twinweave.SpellTradition.Divine);
            bool hasPsychic = eligible.Any(b => Twinweave.GetTradition(b.Blueprint) == Twinweave.SpellTradition.Psychic);
            return hasArcane && hasDivine && hasPsychic;
        }

        protected override string GetUITextInternal(UnitDescriptor unit)
            => "同时拥有奥术、神术与异能三种非神话施法能力（至少一种可施放 2 环法术，另两种至少可施放 1 环法术）";
    }

    public sealed class TwinweaveBookOwnedPrerequisite : Prerequisite
    {
        public BlueprintSpellbookReference Book;
        public int SlotIndex;

        private static bool HasSelectedBookOrTradition(UnitDescriptor unit, LevelUpState state, int maxSlotExclusive,
            BlueprintSpellbook book, Twinweave.SpellTradition tradition)
        {
            var part = unit.Get<UnitPartTwinweave>();
            if (part != null)
            {
                if (maxSlotExclusive >= 1 && part.PrimaryBook != null &&
                    (part.PrimaryBook == book || Twinweave.GetTradition(part.PrimaryBook) == tradition))
                    return true;
                if (maxSlotExclusive >= 2 && part.SecondaryBook != null &&
                    (part.SecondaryBook == book || Twinweave.GetTradition(part.SecondaryBook) == tradition))
                    return true;
            }
            if (state != null)
            {
                foreach (var sel in state.Selections)
                {
                    if (sel?.SelectedItem?.Feature == null) continue;
                    var comp = sel.SelectedItem.Feature.GetComponent<TwinweaveSelectBookComponent>();
                    if (comp == null || comp.SlotIndex >= maxSlotExclusive) continue;
                    var chosen = comp.Book?.Get();
                    if (chosen != null && (chosen == book || Twinweave.GetTradition(chosen) == tradition))
                        return true;
                }
            }
            return false;
        }

        protected override bool CheckInternal(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            var book = Book?.Get();
            if (unit == null || book == null) return false;

            var sb = unit.Spellbooks.FirstOrDefault(b => b?.Blueprint == book);
            if (sb == null) return false;

            var tradition = Twinweave.GetTradition(book);
            if (tradition == Twinweave.SpellTradition.None) return false;

            if (SlotIndex == 0)
                return sb.MaxSpellLevel >= 2;

            if (HasSelectedBookOrTradition(unit, state, SlotIndex, book, tradition))
                return false;

            return sb.MaxSpellLevel >= 1;
        }

        protected override string GetUITextInternal(UnitDescriptor unit)
            => SlotIndex == 0
                ? "已拥有该法术书（至少可施放 2 环法术）"
                : "已拥有该法术书（至少可施放 1 环法术，且施法体系不同于已选法术书）";
    }

    public sealed class UnitPartTwinweave : OldStyleUnitPart, IUnitCompleteLevelUpHandler
    {
        [JsonProperty]
        public BlueprintSpellbookReference PrimaryBookRef;

        [JsonProperty]
        public BlueprintSpellbookReference SecondaryBookRef;

        [JsonProperty]
        public BlueprintSpellbookReference TertiaryBookRef;

        [JsonProperty]
        public int AppliedPrimaryAdvances;

        [JsonProperty]
        public int TargetPrimaryAdvances;

        [JsonProperty]
        public int AppliedSecondaryAdvances;

        [JsonProperty]
        public int TargetSecondaryAdvances;

        [JsonProperty]
        public int AppliedTertiaryAdvances;

        [JsonProperty]
        public int TargetTertiaryAdvances;

        [JsonProperty]
        public Dictionary<string, FusedMetamagicEntry> FusedMetamagicEntries =
            new Dictionary<string, FusedMetamagicEntry>();

        [JsonProperty]
        public bool AscensionSpellLocked;

        [JsonProperty]
        public BlueprintAbilityReference AscensionSpellRef;

        [JsonProperty]
        public long AscensionDescriptors;

        [JsonProperty]
        public int AscensionSchool;

        [JsonProperty]
        public int AscensionSpellLevel;

        [JsonProperty]
        public long AscensionMetamagicMask;

        public int WisForDexCount;
        public int ChaForConCount;
        public int IntForStrCount;
        public int PendingSrRewardLevel;
        public int FreeCastMaxLevel;
        public TimeSpan FreeCastExpireTime;

        public readonly Dictionary<string, TimeSpan> CurseImmunityUntil = new Dictionary<string, TimeSpan>();
        public readonly Dictionary<string, TimeSpan> CharmCheckedUntil = new Dictionary<string, TimeSpan>();

        public SpellDescriptor ActiveAscensionDescriptors
            => AscensionSpellLocked ? (SpellDescriptor)AscensionDescriptors : SpellDescriptor.None;

        public SpellSchool ActiveAscensionSchool
            => AscensionSpellLocked ? (SpellSchool)AscensionSchool : SpellSchool.None;

        public bool HasAscensionDescriptor(SpellDescriptor desc)
            => AscensionSpellLocked && ((ActiveAscensionDescriptors & desc) != 0);

        public int GetAscensionDc(UnitDescriptor unit)
        {
            int spellLvl = Math.Max(1, AscensionSpellLevel);
            int statBonus = Twinweave.GetAverageCastingStatBonus(unit);
            int bonusDc = 0;
            if (unit != null)
            {
                var book = Twinweave.TwinweaveSpellbook != null ? unit.GetSpellbook(Twinweave.TwinweaveSpellbook) : null;
                var sp = AscensionSpellRef?.Get();
                if (sp != null && book != null)
                {
                    var ad = new AbilityData(sp, book, spellLvl);
                    if (AscensionMetamagicMask != 0)
                    {
                        var md = new MetamagicData();
                        md.Add((Metamagic)AscensionMetamagicMask);
                        ad.MetamagicData = md;
                    }
                    var p = Rulebook.Trigger(new RuleCalculateAbilityParams(unit.Unit, ad));
                    return Math.Max(10 + spellLvl + statBonus, p.Result.DC);
                }
            }
            return 10 + spellLvl + statBonus + bonusDc;
        }

        public BlueprintSpellbook PrimaryBook => PrimaryBookRef?.Get();
        public BlueprintSpellbook SecondaryBook => SecondaryBookRef?.Get();
        public BlueprintSpellbook TertiaryBook => TertiaryBookRef?.Get();

        public void AdvanceBoth()
        {
            if (Owner == null) return;
            TargetPrimaryAdvances++;
            TargetSecondaryAdvances++;
            TargetTertiaryAdvances++;
            Reconcile();
        }

        public void AdvanceOne(int slotIndex)
        {
            if (Owner == null) return;
            if (slotIndex == 0) TargetPrimaryAdvances++;
            else if (slotIndex == 1) TargetSecondaryAdvances++;
            else TargetTertiaryAdvances++;
            Reconcile();
        }

        public void Reconcile()
        {
            if (Owner == null) return;
            var state = Game.Instance?.LevelUpController?.State;

            var pri = PrimaryBook;
            if (pri != null)
            {
                while (AppliedPrimaryAdvances < TargetPrimaryAdvances)
                {
                    AdvanceSpellbook(pri, state);
                    AppliedPrimaryAdvances++;
                }
                EnsureForbidden(pri);
            }

            var sec = SecondaryBook;
            if (sec != null)
            {
                while (AppliedSecondaryAdvances < TargetSecondaryAdvances)
                {
                    AdvanceSpellbook(sec, state);
                    AppliedSecondaryAdvances++;
                }
                EnsureForbidden(sec);
            }

            var ter = TertiaryBook;
            if (ter != null)
            {
                while (AppliedTertiaryAdvances < TargetTertiaryAdvances)
                {
                    AdvanceSpellbook(ter, state);
                    AppliedTertiaryAdvances++;
                }
                EnsureForbidden(ter);
            }

            Twinweave.SyncTwinweaveSpellbook(Owner);
        }

        private void EnsureForbidden(BlueprintSpellbook book)
        {
            if (Owner == null || book == null) return;
            var part = Owner.Ensure<UnitPartForbiddenSpellbooks>();
            if (!part.IsForbidden(book))
                part.Add(book, ForbidSpellbookReason.Other);
        }

        private void AdvanceSpellbook(BlueprintSpellbook bookBp, LevelUpState state)
        {
            if (bookBp == null) return;
            var spellbook = Owner.DemandSpellbook(bookBp);
            int prevLevel = spellbook.BaseLevel;
            spellbook.AddBaseLevel();
            int nextLevel = spellbook.BaseLevel;
            if (nextLevel <= prevLevel || state == null) return;

            var selectionData = state.DemandSpellSelection(bookBp, bookBp.SpellList);
            if (bookBp.SpellsKnown != null)
            {
                for (int i = 0; i <= 10; i++)
                {
                    int prevCount = Math.Max(0, bookBp.SpellsKnown.GetCount(prevLevel, i));
                    int nextCount = Math.Max(0, bookBp.SpellsKnown.GetCount(nextLevel, i));
                    selectionData.SetLevelSpells(i, Math.Max(0, nextCount - prevCount));
                }
            }

            if (bookBp.SpellsPerLevel > 0)
            {
                int maxSpellLevel = spellbook.MaxSpellLevel;
                if (prevLevel == 0)
                {
                    selectionData.SetExtraSpells(0, maxSpellLevel);
                    selectionData.ExtraByStat = true;
                    selectionData.UpdateMaxLevelSpells(Owner);
                }
                else
                {
                    selectionData.SetExtraSpells(bookBp.SpellsPerLevel, maxSpellLevel);
                }
            }
        }

        public void HandleUnitCompleteLevelup(UnitEntityData unit)
        {
            if (unit?.Descriptor == Owner)
                Reconcile();
        }
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("e41a2b90c7f34a0192b1000200000001")]
    public sealed class TwinweaveSelectBookComponent : UnitFactComponentDelegate
    {
        public BlueprintSpellbookReference Book;
        public int SlotIndex;

        protected override void OnActivate()
        {
            var book = Book?.Get();
            if (Owner == null || book == null) return;
            var part = Owner.Ensure<UnitPartTwinweave>();
            if (SlotIndex == 0) part.PrimaryBookRef = Book;
            else if (SlotIndex == 1) part.SecondaryBookRef = Book;
            else part.TertiaryBookRef = Book;
            part.Reconcile();
        }
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("e41a2b90c7f34a0192b1000200000002")]
    public sealed class TwinweaveRuntimeComponent : UnitFactComponentDelegate,
        ILearnSpellHandler, IUnitCompleteLevelUpHandler, IUnitRestHandler
    {
        protected override void OnActivate() => Owner?.Get<UnitPartTwinweave>()?.Reconcile();
        protected override void OnPostLoad() => Owner?.Get<UnitPartTwinweave>()?.Reconcile();
        public void HandleLearnSpell() => Twinweave.SyncTwinweaveSpellbook(Owner);

        public void HandleUnitCompleteLevelup(UnitEntityData unit)
        {
            if (unit?.Descriptor == Owner)
                Owner?.Get<UnitPartTwinweave>()?.Reconcile();
        }

        public void HandleUnitRest(UnitEntityData unit)
        {
            if (unit?.Descriptor == Owner)
                Twinweave.SyncTwinweaveSpellbook(Owner);
        }
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("e41a2b90c7f34a0192b1000200000003")]
    public sealed class TwinweaveAdvanceBothComponent : UnitFactComponentDelegate
    {
        protected override void OnActivate() => Owner?.Ensure<UnitPartTwinweave>().AdvanceBoth();
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [AllowMultipleComponents]
    [TypeId("e41a2b90c7f34a0192b1000200000004")]
    public sealed class TwinweaveAdvanceOneComponent : UnitFactComponentDelegate
    {
        public int SlotIndex;
        public bool ViaSelection;

        protected override void OnActivate()
        {
            if (Owner == null || ViaSelection) return;
            Owner.Ensure<UnitPartTwinweave>().AdvanceOne(SlotIndex);
        }
    }

    public sealed class TwinweaveFleshDecayData
    {
        public List<ModifiableValue.Modifier> Modifiers = new List<ModifiableValue.Modifier>();
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("e41a2b90c7f34a0192b1000200000005")]
    public sealed class TwinweaveFleshDecayComponent : UnitFactComponentDelegate<TwinweaveFleshDecayData>,
        IUnitCompleteLevelUpHandler
    {
        private static readonly StatType[] PhysicalStats = { StatType.Strength, StatType.Dexterity, StatType.Constitution };
        private static readonly StatType[] MentalStats = { StatType.Intelligence, StatType.Wisdom, StatType.Charisma };

        protected override void OnTurnOn() => ApplyModifiers();
        protected override void OnPostLoad() => ApplyModifiers();

        protected override void OnTurnOff()
        {
            ClearModifiers();
        }

        public void HandleUnitCompleteLevelup(UnitEntityData unit)
        {
            if (unit?.Descriptor == Owner)
                ApplyModifiers();
        }

        private void ClearModifiers()
        {
            if (Data?.Modifiers == null) return;
            foreach (var m in Data.Modifiers)
                m?.Remove();
            Data.Modifiers.Clear();
        }

        private void ApplyModifiers()
        {
            ClearModifiers();
            if (Owner == null || Twinweave.Class == null) return;
            int lvl = Owner.Progression.GetClassLevel(Twinweave.Class);
            if (lvl <= 0) return;

            foreach (var st in PhysicalStats)
            {
                var mod = Owner.Stats.GetStat(st)?.AddModifier(-lvl, Fact, ModifierDescriptor.UntypedStackable);
                if (mod != null) Data.Modifiers.Add(mod);
            }
            foreach (var st in MentalStats)
            {
                var mod = Owner.Stats.GetStat(st)?.AddModifier(lvl, Fact, ModifierDescriptor.UntypedStackable);
                if (mod != null) Data.Modifiers.Add(mod);
            }
        }
    }

    public sealed class TwinweaveStatReplaceData
    {
        public List<StatType> ReplacedStats = new List<StatType>();
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("e41a2b90c7f34a0192b1000200000006")]
    public sealed class TwinweaveWisForDexComponent : UnitFactComponentDelegate<TwinweaveStatReplaceData>
    {
        private static readonly StatType[] Targets =
        {
            StatType.AC, StatType.SkillMobility, StatType.SkillThievery, StatType.SkillStealth
        };

        protected override void OnTurnOn()
        {
            if (Owner == null) return;
            Owner.Ensure<UnitPartTwinweave>().WisForDexCount++;
            Data.ReplacedStats.Clear();
            foreach (var st in Targets)
            {
                if (Owner.Stats.GetStat(st) is IModifiableValueReplaceBaseStat rep && !rep.TryGetBaseAttributeReplacement(out _))
                {
                    rep.ReplaceBaseAttribute(StatType.Wisdom, false);
                    Data.ReplacedStats.Add(st);
                }
            }
            Owner.Stats.Wisdom.AddDependentValue(Owner.Stats.SaveReflex);
            Owner.Stats.Wisdom.AddDependentValue(Owner.Stats.Initiative);
            Owner.Stats.SaveReflex.UpdateValue();
            Owner.Stats.Initiative.UpdateValue();
        }

        protected override void OnTurnOff()
        {
            if (Owner == null) return;
            var part = Owner.Get<UnitPartTwinweave>();
            if (part != null && part.WisForDexCount > 0) part.WisForDexCount--;
            foreach (var st in Data.ReplacedStats)
            {
                if (Owner.Stats.GetStat(st) is IModifiableValueReplaceBaseStat rep &&
                    rep.TryGetBaseAttributeReplacement(out var cur) && cur == StatType.Wisdom)
                {
                    rep.RemoveBaseAttributeReplacement(StatType.Wisdom);
                }
            }
            Data.ReplacedStats.Clear();
            Owner.Stats.Wisdom.RemoveDependentValue(Owner.Stats.SaveReflex);
            Owner.Stats.Wisdom.RemoveDependentValue(Owner.Stats.Initiative);
            Owner.Stats.SaveReflex.UpdateValue();
            Owner.Stats.Initiative.UpdateValue();
        }
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("e41a2b90c7f34a0192b1000200000007")]
    public sealed class TwinweaveChaForConComponent : UnitFactComponentDelegate
    {
        protected override void OnTurnOn()
        {
            if (Owner == null) return;
            Owner.Ensure<UnitPartTwinweave>().ChaForConCount++;
            Owner.Stats.HitPoints.BaseStat = HitPointsBaseStat.Charisma;
            Owner.Stats.Charisma.AddDependentValue(Owner.Stats.SaveFortitude);
            Owner.Stats.SaveFortitude.UpdateValue();
        }

        protected override void OnTurnOff()
        {
            if (Owner == null) return;
            var part = Owner.Get<UnitPartTwinweave>();
            if (part != null && part.ChaForConCount > 0) part.ChaForConCount--;
            if (part == null || part.ChaForConCount <= 0)
            {
                Owner.Stats.HitPoints.BaseStat = HitPointsBaseStat.Constitution;
                Owner.Stats.Charisma.RemoveDependentValue(Owner.Stats.SaveFortitude);
                Owner.Stats.SaveFortitude.UpdateValue();
            }
        }
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("e41a2b90c7f34a0192b1000200000008")]
    public sealed class TwinweaveIntForStrComponent : UnitFactComponentDelegate<TwinweaveStatReplaceData>,
        IInitiatorRulebookHandler<RuleCalculateWeaponStats>, IRulebookHandler<RuleCalculateWeaponStats>,
        ISubscriber, IInitiatorRulebookSubscriber
    {
        protected override void OnTurnOn()
        {
            if (Owner == null) return;
            Owner.Ensure<UnitPartTwinweave>().IntForStrCount++;
            Data.ReplacedStats.Clear();
            if (Owner.Stats.GetStat(StatType.SkillAthletics) is IModifiableValueReplaceBaseStat rep &&
                !rep.TryGetBaseAttributeReplacement(out _))
            {
                rep.ReplaceBaseAttribute(StatType.Intelligence, false);
                Data.ReplacedStats.Add(StatType.SkillAthletics);
            }
        }

        protected override void OnTurnOff()
        {
            if (Owner == null) return;
            var part = Owner.Get<UnitPartTwinweave>();
            if (part != null && part.IntForStrCount > 0) part.IntForStrCount--;
            foreach (var st in Data.ReplacedStats)
            {
                if (Owner.Stats.GetStat(st) is IModifiableValueReplaceBaseStat rep &&
                    rep.TryGetBaseAttributeReplacement(out var cur) && cur == StatType.Intelligence)
                {
                    rep.RemoveBaseAttributeReplacement(StatType.Intelligence);
                }
            }
            Data.ReplacedStats.Clear();
        }

        public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt)
        {
            if (evt?.Weapon?.Blueprint == null) return;
            bool isCompBow = evt.Weapon.Blueprint.Category == WeaponCategory.Longbow ||
                             evt.Weapon.Blueprint.Category == WeaponCategory.Shortbow;
            if (!evt.DamageBonusStat.HasValue)
            {
                if (!evt.Weapon.Blueprint.IsRanged || isCompBow)
                    evt.OverrideDamageBonusStat(StatType.Intelligence);
            }
            else if (evt.DamageBonusStat.Value == StatType.Strength)
            {
                evt.OverrideDamageBonusStat(StatType.Intelligence);
            }

            if (evt.DamageBonusStat == StatType.Intelligence &&
                evt.Weapon.HoldInTwoHands && !evt.IsSecondary && !evt.HalfDamageBonus && !evt.OverrideDamageBonus.HasValue)
            {
                evt.OverrideDamageBonusStatMultiplier(1.5f);
            }
        }

        public void OnEventDidTrigger(RuleCalculateWeaponStats evt) { }
    }

    public sealed class TwinweaveSrData
    {
        public int? AppliedBonusId;
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("e41a2b90c7f34a0192b1000200000009")]
    public sealed class TwinweaveSpellResistanceComponent : UnitFactComponentDelegate<TwinweaveSrData>,
        IUnitCompleteLevelUpHandler, ITargetRulebookHandler<RuleSpellResistanceCheck>,
        IRulebookHandler<RuleSpellResistanceCheck>, ISubscriber, ITargetRulebookSubscriber
    {
        protected override void OnTurnOn() => ApplySr();
        protected override void OnPostLoad() => ApplySr();

        protected override void OnTurnOff()
        {
            if (Owner != null && Data.AppliedBonusId.HasValue)
            {
                Owner.Get<UnitPartSpellResistance>()?.RemoveBonus(Data.AppliedBonusId.Value);
                Data.AppliedBonusId = null;
            }
        }

        public void HandleUnitCompleteLevelup(UnitEntityData unit)
        {
            if (unit?.Descriptor == Owner)
                ApplySr();
        }

        private void ApplySr()
        {
            if (Owner == null || Twinweave.Class == null) return;
            var srPart = Owner.Ensure<UnitPartSpellResistance>();
            if (Data.AppliedBonusId.HasValue)
            {
                srPart.RemoveBonus(Data.AppliedBonusId.Value);
                Data.AppliedBonusId = null;
            }
            int lvl = Owner.Progression.GetClassLevel(Twinweave.Class);
            if (lvl > 0)
                Data.AppliedBonusId = srPart.SetBonus(lvl);
        }

        public void OnEventAboutToTrigger(RuleSpellResistanceCheck evt) { }

        public void OnEventDidTrigger(RuleSpellResistanceCheck evt)
        {
            if (Owner == null || evt == null) return;
            if (!evt.HasResistanceRoll || !evt.IsSpellResisted || evt.TargetIsImmune) return;
            int spellLevel = Math.Max(0, evt.Context?.Params?.SpellLevel ?? evt.Context?.SourceAbilityContext?.Ability?.SpellLevel ?? 0);
            if (spellLevel > 0)
                Twinweave.TriggerSpellNegatedReward(Owner, spellLevel);
        }
    }

    public sealed class TwinweaveSrRewardBuffData
    {
        public ModifiableValue.Modifier TempHpMod;
        public List<ModifiableValue.Modifier> SaveMods = new List<ModifiableValue.Modifier>();
    }

    [AllowedOn(typeof(BlueprintBuff), false)]
    [TypeId("e41a2b90c7f34a0192b100020000000a")]
    public sealed class TwinweaveSrRewardBuffComponent : UnitBuffComponentDelegate<TwinweaveSrRewardBuffData>
    {
        protected override void OnTurnOn()
        {
            if (Owner == null) return;
            int level = Math.Max(1, Owner.Get<UnitPartTwinweave>()?.PendingSrRewardLevel ?? 1);
            Data.TempHpMod = Owner.Stats.TemporaryHitPoints.AddModifier(level * 5, Runtime, ModifierDescriptor.UntypedStackable);
            foreach (var st in new[] { StatType.SaveFortitude, StatType.SaveReflex, StatType.SaveWill })
            {
                var mod = Owner.Stats.GetStat(st)?.AddModifier(level, Runtime, ModifierDescriptor.UntypedStackable);
                if (mod != null) Data.SaveMods.Add(mod);
            }
        }

        protected override void OnTurnOff()
        {
            Data.TempHpMod?.Remove();
            Data.TempHpMod = null;
            if (Data.SaveMods != null)
            {
                foreach (var m in Data.SaveMods)
                    m?.Remove();
                Data.SaveMods.Clear();
            }
        }
    }

    public sealed class TwinweaveCounterAuraData
    {
        public TimeSpan LastTriggerTime;
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("e41a2b90c7f34a0192b100020000000b")]
    public sealed class TwinweaveCounterAuraComponent : UnitFactComponentDelegate<TwinweaveCounterAuraData>,
        IGlobalRulebookHandler<RuleCastSpell>, IRulebookHandler<RuleCastSpell>,
        ISubscriber, IGlobalRulebookSubscriber
    {
        public void OnEventAboutToTrigger(RuleCastSpell evt)
        {
            if (Owner?.Descriptor == null || evt?.Initiator == null || evt.Spell?.Blueprint == null) return;
            if (!Owner.Descriptor.State.IsConscious || evt.IsCutscene || evt.ForceFail) return;
            if (evt.Spell.Blueprint.Type != AbilityType.Spell) return;
            if (!evt.Initiator.IsEnemy(Owner)) return;
            if (evt.Initiator.DistanceTo(Owner) > 30.Feet().Meters) return;

            var now = Game.Instance.TimeController.GameTime;
            if (now < Data.LastTriggerTime + 1.Rounds().Seconds) return;
            Data.LastTriggerTime = now;

            var twBook = Twinweave.TwinweaveSpellbook != null ? Owner.Descriptor.GetSpellbook(Twinweave.TwinweaveSpellbook) : null;
            int myCl = twBook?.EffectiveCasterLevel ?? Owner.Descriptor.Progression.CharacterLevel;
            int enemyCl = Math.Max(1, evt.Context?.Params?.CasterLevel ?? evt.Spell.Caster?.Progression?.CharacterLevel ?? 1);
            int dc = 11 + enemyCl;

            int roll = Rulebook.Trigger(new RuleRollD20(Owner)).Result;
            if (roll + myCl >= dc)
            {
                evt.ForceFail = true;
                int spellLevel = Math.Max(1, evt.Spell.SpellLevel);
                Twinweave.TriggerSpellNegatedReward(Owner.Descriptor, spellLevel);
            }
        }

        public void OnEventDidTrigger(RuleCastSpell evt) { }
    }

    public sealed class TwinweaveAscensionData
    {
        public bool DisabledPhysical;
        public bool AddedWisForDex;
        public bool AddedChaForCon;
        public bool AddedIntForStr;
        public bool RetainedPolymorphCasting;
        public ModifiableValue.Modifier PolymorphNatArmorMod;
        public List<StatType> ReplacedStats = new List<StatType>();
        public List<EntityFact> AddedTypeFacts = new List<EntityFact>();
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("e41a2b90c7f34a0192b100020000000c")]
    public sealed class TwinweaveAscensionComponent : UnitFactComponentDelegate<TwinweaveAscensionData>
    {
        private static readonly StatType[] PhysicalStats = { StatType.Strength, StatType.Dexterity, StatType.Constitution };
        private static readonly StatType[] WisDexTargets = { StatType.AC, StatType.SkillMobility, StatType.SkillThievery, StatType.SkillStealth };

        protected override void OnTurnOn()
        {
            if (Owner == null) return;
            var part = Owner.Ensure<UnitPartTwinweave>();

            // 1. Disable Str, Dex, Con permanently while ascended
            if (!Data.DisabledPhysical)
            {
                foreach (var st in PhysicalStats)
                {
                    Owner.Stats.GetStat<ModifiableValueAttributeStat>(st)?.RetainDisabled();
                }
                Data.DisabledPhysical = true;
            }

            // 2. Ensure all 3 mental-for-physical replacements are active
            Data.ReplacedStats.Clear();
            if (!Data.AddedWisForDex)
            {
                part.WisForDexCount++;
                Data.AddedWisForDex = true;
            }
            foreach (var st in WisDexTargets)
            {
                if (Owner.Stats.GetStat(st) is IModifiableValueReplaceBaseStat rep && !rep.TryGetBaseAttributeReplacement(out _))
                {
                    rep.ReplaceBaseAttribute(StatType.Wisdom, false);
                    Data.ReplacedStats.Add(st);
                }
            }
            Owner.Stats.Wisdom.AddDependentValue(Owner.Stats.SaveReflex);
            Owner.Stats.Wisdom.AddDependentValue(Owner.Stats.Initiative);
            Owner.Stats.SaveReflex.UpdateValue();
            Owner.Stats.Initiative.UpdateValue();

            if (!Data.AddedChaForCon)
            {
                part.ChaForConCount++;
                Data.AddedChaForCon = true;
            }
            Owner.Stats.HitPoints.BaseStat = HitPointsBaseStat.Charisma;
            Owner.Stats.Charisma.AddDependentValue(Owner.Stats.SaveFortitude);
            Owner.Stats.SaveFortitude.UpdateValue();

            if (!Data.AddedIntForStr)
            {
                part.IntForStrCount++;
                Data.AddedIntForStr = true;
            }
            if (Owner.Stats.GetStat(StatType.SkillAthletics) is IModifiableValueReplaceBaseStat athRep &&
                !athRep.TryGetBaseAttributeReplacement(out _))
            {
                athRep.ReplaceBaseAttribute(StatType.Intelligence, false);
                Data.ReplacedStats.Add(StatType.SkillAthletics);
            }

            RefreshTypeFacts();
        }

        protected override void OnPostLoad()
        {
            if (Owner == null) return;
            RefreshTypeFacts();
        }

        protected override void OnTurnOff()
        {
            if (Owner == null) return;
            var part = Owner.Get<UnitPartTwinweave>();

            if (Data.DisabledPhysical)
            {
                foreach (var st in PhysicalStats)
                {
                    Owner.Stats.GetStat<ModifiableValueAttributeStat>(st)?.ReleaseDisabled();
                }
                Data.DisabledPhysical = false;
            }

            if (Data.AddedWisForDex)
            {
                if (part != null && part.WisForDexCount > 0) part.WisForDexCount--;
                Data.AddedWisForDex = false;
            }
            if (Data.AddedChaForCon)
            {
                if (part != null && part.ChaForConCount > 0) part.ChaForConCount--;
                Data.AddedChaForCon = false;
            }
            if (Data.AddedIntForStr)
            {
                if (part != null && part.IntForStrCount > 0) part.IntForStrCount--;
                Data.AddedIntForStr = false;
            }

            foreach (var st in Data.ReplacedStats)
            {
                if (Owner.Stats.GetStat(st) is IModifiableValueReplaceBaseStat rep &&
                    rep.TryGetBaseAttributeReplacement(out var cur) &&
                    (cur == StatType.Wisdom || cur == StatType.Intelligence))
                {
                    rep.RemoveBaseAttributeReplacement(cur);
                }
            }
            Data.ReplacedStats.Clear();

            if (part == null || part.ChaForConCount <= 0)
            {
                Owner.Stats.HitPoints.BaseStat = HitPointsBaseStat.Constitution;
                Owner.Stats.Charisma.RemoveDependentValue(Owner.Stats.SaveFortitude);
                Owner.Stats.SaveFortitude.UpdateValue();
            }
            if (part == null || part.WisForDexCount <= 0)
            {
                Owner.Stats.Wisdom.RemoveDependentValue(Owner.Stats.SaveReflex);
                Owner.Stats.Wisdom.RemoveDependentValue(Owner.Stats.Initiative);
                Owner.Stats.SaveReflex.UpdateValue();
                Owner.Stats.Initiative.UpdateValue();
            }

            ClearAddedTypeFacts();

            if (Data.RetainedPolymorphCasting)
            {
                Owner.State.Features.NaturalSpell.Release();
                Owner.State.Features.PolymorphSpellcasting.Release();
                Data.RetainedPolymorphCasting = false;
            }
            if (Data.PolymorphNatArmorMod != null)
            {
                Data.PolymorphNatArmorMod.Remove();
                Data.PolymorphNatArmorMod = null;
            }
        }

        internal void RefreshTypeFacts()
        {
            if (Owner == null) return;
            var part = Owner.Get<UnitPartTwinweave>();
            var desired = new List<string> { Twinweave.AberrationTypeId };
            if (part != null && part.AscensionSpellLocked)
            {
                var d = part.ActiveAscensionDescriptors;
                if ((d & SpellDescriptor.Fire) != 0) desired.Add(Twinweave.SubtypeFireId);
                if ((d & SpellDescriptor.Electricity) != 0) desired.Add(Twinweave.SubtypeAirId);
                if ((d & SpellDescriptor.Cold) != 0) desired.Add(Twinweave.SubtypeColdId);
                if ((d & SpellDescriptor.Acid) != 0) desired.Add(Twinweave.SubtypeEarthId);
            }

            foreach (var guidStr in desired)
            {
                var guid = BlueprintGuid.Parse(guidStr);
                var bp = ResourcesLibrary.TryGetBlueprint<BlueprintUnitFact>(guid);
                if (bp != null && !Owner.HasFact(bp))
                {
                    var added = Owner.AddFact(bp);
                    if (added != null) Data.AddedTypeFacts.Add(added);
                }
            }

            if (part != null && part.HasAscensionDescriptor(SpellDescriptor.Polymorph))
            {
                if (!Data.RetainedPolymorphCasting)
                {
                    Owner.State.Features.NaturalSpell.Retain();
                    Owner.State.Features.PolymorphSpellcasting.Retain();
                    Data.RetainedPolymorphCasting = true;
                }
                if (Data.PolymorphNatArmorMod == null)
                {
                    Data.PolymorphNatArmorMod = Owner.Stats.AC.AddModifier(4, Fact, ModifierDescriptor.NaturalArmor);
                }
            }
        }

        private void ClearAddedTypeFacts()
        {
            if (Owner == null || Data.AddedTypeFacts == null) return;
            foreach (var f in Data.AddedTypeFacts)
            {
                if (f != null) Owner.RemoveFact(f);
            }
            Data.AddedTypeFacts.Clear();
        }
    }

    [AllowedOn(typeof(BlueprintBuff), false)]
    [TypeId("e41a2b90c7f34a0192b100020000000d")]
    public sealed class TwinweaveCurseDebuffComponent : UnitBuffComponentDelegate,
        ITargetRulebookHandler<RuleCalculateAC>, IRulebookHandler<RuleCalculateAC>,
        IInitiatorRulebookHandler<RuleCalculateAttackBonus>, IRulebookHandler<RuleCalculateAttackBonus>,
        IInitiatorRulebookHandler<RuleSavingThrow>, IRulebookHandler<RuleSavingThrow>,
        IInitiatorRulebookHandler<RuleSkillCheck>, IRulebookHandler<RuleSkillCheck>,
        ISubscriber, ITargetRulebookSubscriber, IInitiatorRulebookSubscriber
    {
        public void OnEventAboutToTrigger(RuleCalculateAC evt)
            => evt?.AddModifier(-4, Fact, ModifierDescriptor.UntypedStackable);
        public void OnEventDidTrigger(RuleCalculateAC evt) { }

        public void OnEventAboutToTrigger(RuleCalculateAttackBonus evt)
            => evt?.AddModifier(-4, Fact, ModifierDescriptor.UntypedStackable);
        public void OnEventDidTrigger(RuleCalculateAttackBonus evt) { }

        public void OnEventAboutToTrigger(RuleSavingThrow evt)
            => evt?.AddModifier(-4, Fact, ModifierDescriptor.UntypedStackable);
        public void OnEventDidTrigger(RuleSavingThrow evt) { }

        public void OnEventAboutToTrigger(RuleSkillCheck evt)
            => evt?.Bonus.AddModifier(-4, Fact, ModifierDescriptor.UntypedStackable);
        public void OnEventDidTrigger(RuleSkillCheck evt) { }
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("e41a2b90c7f34a0192b100020000000e")]
    public sealed class TwinweaveAscensionDescriptorPart1Component : UnitFactComponentDelegate,
        ITickEachRound,
        IGlobalRulebookHandler<RuleCalculateDamage>, IRulebookHandler<RuleCalculateDamage>,
        IInitiatorRulebookHandler<RuleCalculateAttackBonus>, IRulebookHandler<RuleCalculateAttackBonus>,
        ITargetRulebookHandler<RuleCalculateAC>, IRulebookHandler<RuleCalculateAC>,
        ITargetRulebookHandler<RuleDrainEnergy>, IRulebookHandler<RuleDrainEnergy>,
        IGlobalRulebookHandler<RuleCanApplyBuff>, IRulebookHandler<RuleCanApplyBuff>,
        IGlobalRulebookHandler<RuleSavingThrow>, IRulebookHandler<RuleSavingThrow>,
        IGlobalRulebookHandler<RuleDealStatDamage>, IRulebookHandler<RuleDealStatDamage>,
        ISubscriber, ITargetRulebookSubscriber, IInitiatorRulebookSubscriber, IGlobalRulebookSubscriber
    {
        private static readonly ConditionalWeakTable<BaseDamage, object> s_AddedPerDie =
            new ConditionalWeakTable<BaseDamage, object>();
        private static readonly ConditionalWeakTable<RuleCalculateDamage, object> s_AddedAlignDmg =
            new ConditionalWeakTable<RuleCalculateDamage, object>();

        [ThreadStatic]
        private static bool s_InExtraDiseaseDamage;

        private static bool IsOppositeAlignment(UnitPartTwinweave part, UnitDescriptor other)
        {
            if (part == null || !part.AscensionSpellLocked || other == null) return false;
            var d = part.ActiveAscensionDescriptors;
            var al = other.Alignment.ValueRaw;
            if ((d & SpellDescriptor.Law) != 0 && al.HasComponent(AlignmentComponent.Chaotic)) return true;
            if ((d & SpellDescriptor.Chaos) != 0 && al.HasComponent(AlignmentComponent.Lawful)) return true;
            if ((d & SpellDescriptor.Good) != 0 && al.HasComponent(AlignmentComponent.Evil)) return true;
            if ((d & SpellDescriptor.Evil) != 0 && al.HasComponent(AlignmentComponent.Good)) return true;
            return false;
        }

        private static bool HasEnergyImmunity(SpellDescriptor d, DamageEnergyType energy)
        {
            switch (energy)
            {
                case DamageEnergyType.Fire: return (d & SpellDescriptor.Fire) != 0;
                case DamageEnergyType.Electricity: return (d & SpellDescriptor.Electricity) != 0;
                case DamageEnergyType.Cold: return (d & SpellDescriptor.Cold) != 0;
                case DamageEnergyType.Acid: return (d & SpellDescriptor.Acid) != 0;
                case DamageEnergyType.Sonic: return (d & SpellDescriptor.Sonic) != 0;
                default: return false;
            }
        }

        private static SpellDescriptor GetEventDescriptor(MechanicsContext ctx)
        {
            if (ctx == null) return SpellDescriptor.None;
            var desc = ctx.SpellDescriptor;
            if (ctx.SourceAbility != null) desc |= ctx.SourceAbility.SpellDescriptor;
            if (ctx.AssociatedBlueprint is BlueprintAbility ab) desc |= ab.SpellDescriptor;
            if (ctx.AssociatedBlueprint is BlueprintBuff bf) desc |= bf.SpellDescriptor;
            return desc;
        }

        public void OnNewRound()
        {
            if (Owner == null || !Owner.State.IsConscious) return;
            var part = Owner.Get<UnitPartTwinweave>();
            if (part == null || !part.HasAscensionDescriptor(SpellDescriptor.Curse)) return;
            if (Twinweave.CurseDebuffBuff == null) return;

            var now = Game.Instance.TimeController.GameTime;
            int dc = part.GetAscensionDc(Owner);
            int durRounds = Math.Max(1, 3 + Twinweave.GetAverageCastingStatBonus(Owner));

            foreach (var unit in Game.Instance.State.Units)
            {
                if (unit == null || unit.Descriptor == null || unit.Descriptor.State.IsDead) continue;
                if (!unit.IsEnemy(Owner)) continue;
                if (unit.DistanceTo(Owner) > 30.Feet().Meters) continue;
                if (unit.Descriptor.Buffs.GetBuff(Twinweave.CurseDebuffBuff) != null) continue;
                if (part.CurseImmunityUntil.TryGetValue(unit.UniqueId, out var until) && now < until) continue;

                var save = Rulebook.Trigger(new RuleSavingThrow(unit, SavingThrowType.Will, dc));
                if (save.IsPassed)
                {
                    unit.Descriptor.AddBuff(Twinweave.CurseDebuffBuff, Owner, 1.Rounds().Seconds);
                    part.CurseImmunityUntil[unit.UniqueId] = now + TimeSpan.FromHours(24);
                }
                else
                {
                    unit.Descriptor.AddBuff(Twinweave.CurseDebuffBuff, Owner, durRounds.Rounds().Seconds);
                }
            }
        }

        // Global RuleCalculateDamage: Target Elemental/Force immunity & Death negative-energy conversion;
        // Initiator Elemental/Force +1/die on spells & Opposite alignment +4 damage
        public void OnEventAboutToTrigger(RuleCalculateDamage evt)
        {
            if (evt == null || Owner == null) return;
            var part = Owner.Get<UnitPartTwinweave>();
            if (part == null || !part.AscensionSpellLocked) return;
            var d = part.ActiveAscensionDescriptors;

            if (evt.Target == Owner)
            {
                foreach (var dmg in evt.DamageBundle)
                {
                    if (dmg == null) continue;
                    if (dmg is EnergyDamage ed)
                    {
                        if (HasEnergyImmunity(d, ed.EnergyType))
                        {
                            ed.AddDecline(new DamageDecline(DamageDeclineType.Total, Fact));
                        }
                        else if (ed.EnergyType == DamageEnergyType.NegativeEnergy && (d & SpellDescriptor.Death) != 0)
                        {
                            ed.AddDecline(new DamageDecline(DamageDeclineType.Total, Fact));
                            int diceRoll = ed.Dice.ModifiedValue.Rolls > 0
                                ? Rulebook.Trigger(new RuleRollDice(Owner, ed.Dice.ModifiedValue)).Result
                                : 0;
                            int healAmt = Math.Max(0, diceRoll + ed.Bonus);
                            if (healAmt > 0)
                                Rulebook.Trigger(new RuleHealDamage(Owner, Owner, healAmt));
                        }
                    }
                    else if (dmg is ForceDamage && (d & SpellDescriptor.Force) != 0)
                    {
                        dmg.AddDecline(new DamageDecline(DamageDeclineType.Total, Fact));
                    }
                }
            }

            if (evt.Initiator == Owner)
            {
                var ctx = evt.Reason?.Context;
                var spellBp = ctx?.SourceAbilityContext?.Ability?.Blueprint ?? ctx?.SourceAbility;
                bool isSpell = spellBp != null && spellBp.Type == AbilityType.Spell;

                if (isSpell)
                {
                    foreach (var dmg in evt.DamageBundle)
                    {
                        if (dmg == null || dmg.Dice.ModifiedValue.Rolls <= 0) continue;
                        bool matches = (dmg is EnergyDamage ed && HasEnergyImmunity(d, ed.EnergyType)) ||
                                       (dmg is ForceDamage && (d & SpellDescriptor.Force) != 0);
                        if (matches && !s_AddedPerDie.TryGetValue(dmg, out _))
                        {
                            s_AddedPerDie.Add(dmg, new object());
                            dmg.AddModifier(new Modifier(dmg.Dice.ModifiedValue.Rolls, Fact, ModifierDescriptor.UntypedStackable));
                        }
                    }
                }

                if (evt.Target != null && IsOppositeAlignment(part, evt.Target.Descriptor) &&
                    !s_AddedAlignDmg.TryGetValue(evt, out _))
                {
                    var first = evt.DamageBundle?.FirstOrDefault();
                    if (first != null)
                    {
                        s_AddedAlignDmg.Add(evt, new object());
                        first.AddModifier(new Modifier(4, Fact, ModifierDescriptor.UntypedStackable));
                    }
                }
            }
        }

        public void OnEventDidTrigger(RuleCalculateDamage evt) { }

        // Alignment: +4 AB vs opposite alignment
        public void OnEventAboutToTrigger(RuleCalculateAttackBonus evt)
        {
            if (evt?.Target == null || Owner == null) return;
            var part = Owner.Get<UnitPartTwinweave>();
            if (IsOppositeAlignment(part, evt.Target.Descriptor))
                evt.AddModifier(4, Fact, ModifierDescriptor.UntypedStackable);
        }
        public void OnEventDidTrigger(RuleCalculateAttackBonus evt) { }

        // Alignment: +4 AC vs opposite alignment
        public void OnEventAboutToTrigger(RuleCalculateAC evt)
        {
            if (evt?.Initiator == null || Owner == null) return;
            var part = Owner.Get<UnitPartTwinweave>();
            if (IsOppositeAlignment(part, evt.Initiator.Descriptor))
                evt.AddModifier(4, Fact, ModifierDescriptor.UntypedStackable);
        }
        public void OnEventDidTrigger(RuleCalculateAC evt) { }

        // Death: Energy drain immunity
        public void OnEventAboutToTrigger(RuleDrainEnergy evt)
        {
            if (evt == null || Owner == null) return;
            if (Owner.Get<UnitPartTwinweave>()?.HasAscensionDescriptor(SpellDescriptor.Death) == true)
                evt.TargetIsImmune = true;
        }
        public void OnEventDidTrigger(RuleDrainEnergy evt) { }

        // Global RuleCanApplyBuff: Death/Curse self-immunity & Disease/Poison bypass enemy immunity
        public void OnEventAboutToTrigger(RuleCanApplyBuff evt)
        {
            if (evt == null || Owner == null) return;
            var part = Owner.Get<UnitPartTwinweave>();
            if (part == null || !part.AscensionSpellLocked) return;
            var desc = GetEventDescriptor(evt.Context) | (evt.Blueprint?.SpellDescriptor ?? SpellDescriptor.None);

            if (evt.Initiator == Owner)
            {
                if ((part.HasAscensionDescriptor(SpellDescriptor.Death) && (desc & SpellDescriptor.Death) != 0) ||
                    (part.HasAscensionDescriptor(SpellDescriptor.Curse) && (desc & SpellDescriptor.Curse) != 0))
                {
                    evt.Immunity = true;
                }
            }

            if (evt.Context?.MaybeCaster == Owner && evt.Initiator != null && evt.Initiator.IsEnemy(Owner))
            {
                if ((part.HasAscensionDescriptor(SpellDescriptor.Disease) && (desc & SpellDescriptor.Disease) != 0) ||
                    (part.HasAscensionDescriptor(SpellDescriptor.Poison) && (desc & SpellDescriptor.Poison) != 0))
                {
                    evt.IgnoreImmunity = true;
                }
            }
        }
        public void OnEventDidTrigger(RuleCanApplyBuff evt) { }

        // Global RuleSavingThrow: Death/Curse self-immunity, Alignment +4 self/-2 enemy, Disease/Poison -4 enemy within 30 ft
        public void OnEventAboutToTrigger(RuleSavingThrow evt)
        {
            if (evt?.Initiator == null || Owner == null) return;
            var part = Owner.Get<UnitPartTwinweave>();
            if (part == null || !part.AscensionSpellLocked) return;

            var desc = GetEventDescriptor(evt.Reason?.Context) | (evt.Buff?.SpellDescriptor ?? SpellDescriptor.None);

            if (evt.Initiator == Owner)
            {
                if ((part.HasAscensionDescriptor(SpellDescriptor.Death) && (desc & SpellDescriptor.Death) != 0) ||
                    (part.HasAscensionDescriptor(SpellDescriptor.Curse) && (desc & SpellDescriptor.Curse) != 0))
                {
                    evt.AutoPass = true;
                }
                if (evt.Reason?.Caster != null && IsOppositeAlignment(part, evt.Reason.Caster.Descriptor))
                {
                    evt.AddModifier(4, Fact, ModifierDescriptor.UntypedStackable);
                }
                return;
            }

            if (evt.Initiator.IsEnemy(Owner))
            {
                var caster = evt.Reason?.Caster;
                var spellBp = evt.Reason?.Context?.SourceAbilityContext?.Ability?.Blueprint ?? evt.Reason?.Context?.SourceAbility;
                if (caster == Owner && spellBp != null && spellBp.Type == AbilityType.Spell &&
                    IsOppositeAlignment(part, evt.Initiator.Descriptor))
                {
                    evt.AddModifier(-2, Fact, ModifierDescriptor.UntypedStackable);
                }

                if (evt.Initiator.DistanceTo(Owner) <= 30.Feet().Meters)
                {
                    if (part.HasAscensionDescriptor(SpellDescriptor.Disease) && (desc & SpellDescriptor.Disease) != 0)
                        evt.AddModifier(-4, Fact, ModifierDescriptor.UntypedStackable);
                    if (part.HasAscensionDescriptor(SpellDescriptor.Poison) && (desc & SpellDescriptor.Poison) != 0)
                        evt.AddModifier(-4, Fact, ModifierDescriptor.UntypedStackable);
                }
            }
        }
        public void OnEventDidTrigger(RuleSavingThrow evt) { }

        // Death (target): Ability drain immunity
        // Global RuleDealStatDamage: Disease/Poison bypass enemy immunity, Disease extra stat damage & Poison Nauseated 1 round
        public void OnEventAboutToTrigger(RuleDealStatDamage evt)
        {
            if (evt == null || Owner == null) return;
            var part = Owner.Get<UnitPartTwinweave>();
            if (part == null || !part.AscensionSpellLocked) return;

            if (evt.Target == Owner && evt.IsDrain && part.HasAscensionDescriptor(SpellDescriptor.Death))
            {
                evt.Immune = true;
            }

            if (evt.Initiator == Owner)
            {
                var desc = GetEventDescriptor(evt.Reason?.Context);
                if ((part.HasAscensionDescriptor(SpellDescriptor.Disease) && (desc & SpellDescriptor.Disease) != 0) ||
                    (part.HasAscensionDescriptor(SpellDescriptor.Poison) && (desc & SpellDescriptor.Poison) != 0))
                {
                    evt.Immune = false;
                }
            }
        }

        public void OnEventDidTrigger(RuleDealStatDamage evt)
        {
            if (evt == null || Owner == null || evt.Initiator != Owner || evt.Target == null || evt.Result <= 0) return;
            var part = Owner.Get<UnitPartTwinweave>();
            if (part == null || !part.AscensionSpellLocked) return;
            var desc = GetEventDescriptor(evt.Reason?.Context);

            if (!s_InExtraDiseaseDamage && part.HasAscensionDescriptor(SpellDescriptor.Disease) && (desc & SpellDescriptor.Disease) != 0)
            {
                s_InExtraDiseaseDamage = true;
                try
                {
                    if (evt.Stat != null)
                        Rulebook.Trigger(new RuleDealStatDamage(Owner, evt.Target, evt.Stat.Type, evt.Dices, evt.Bonus));
                }
                finally
                {
                    s_InExtraDiseaseDamage = false;
                }
            }

            if (part.HasAscensionDescriptor(SpellDescriptor.Poison) && (desc & SpellDescriptor.Poison) != 0)
            {
                var nauseated = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(BlueprintGuid.Parse(Twinweave.NauseatedBuffId));
                if (nauseated != null)
                    evt.Target.Descriptor.AddBuff(nauseated, Owner, 1.Rounds().Seconds);
            }
        }
    }

    [AllowedOn(typeof(BlueprintBuff), false)]
    [TypeId("e41a2b90c7f34a0192b100020000000f")]
    public sealed class TwinweaveFearNoMoraleComponent : UnitBuffComponentDelegate
    {
        protected override void OnTurnOn()
        {
            if (Owner?.Stats?.AllStats == null) return;
            foreach (var st in Owner.Stats.AllStats)
                st?.MoraleDisable();
        }

        protected override void OnTurnOff()
        {
            if (Owner?.Stats?.AllStats == null) return;
            foreach (var st in Owner.Stats.AllStats)
                st?.MoraleEnable();
        }
    }

    [AllowedOn(typeof(BlueprintBuff), false)]
    [TypeId("e41a2b90c7f34a0192b1000200000010")]
    public sealed class TwinweaveCompulsionPenaltyComponent : UnitBuffComponentDelegate,
        ITargetRulebookHandler<RuleCalculateAC>, IRulebookHandler<RuleCalculateAC>,
        IInitiatorRulebookHandler<RuleSavingThrow>, IRulebookHandler<RuleSavingThrow>,
        ISubscriber, ITargetRulebookSubscriber, IInitiatorRulebookSubscriber
    {
        private bool IsCasterOrAlly(UnitEntityData other)
        {
            var caster = Buff?.Context?.MaybeCaster;
            return caster != null && other != null && (other == caster || !other.IsEnemy(caster));
        }

        public void OnEventAboutToTrigger(RuleCalculateAC evt)
        {
            if (evt != null && IsCasterOrAlly(evt.Initiator))
                evt.AddModifier(-4, Fact, ModifierDescriptor.UntypedStackable);
        }
        public void OnEventDidTrigger(RuleCalculateAC evt) { }

        public void OnEventAboutToTrigger(RuleSavingThrow evt)
        {
            if (evt != null && IsCasterOrAlly(evt.Reason?.Caster))
                evt.AddModifier(-4, Fact, ModifierDescriptor.UntypedStackable);
        }
        public void OnEventDidTrigger(RuleSavingThrow evt) { }
    }

    [AllowedOn(typeof(BlueprintBuff), false)]
    [TypeId("e41a2b90c7f34a0192b1000200000011")]
    public sealed class TwinweaveCharmPenaltyComponent : UnitBuffComponentDelegate,
        IInitiatorRulebookHandler<RuleCalculateAttackBonus>, IRulebookHandler<RuleCalculateAttackBonus>,
        IInitiatorRulebookHandler<RuleSavingThrow>, IRulebookHandler<RuleSavingThrow>,
        ITargetRulebookHandler<RuleCalculateAC>, IRulebookHandler<RuleCalculateAC>,
        ISubscriber, IInitiatorRulebookSubscriber, ITargetRulebookSubscriber
    {
        public void OnEventAboutToTrigger(RuleCalculateAttackBonus evt)
        {
            var caster = Buff?.Context?.MaybeCaster;
            if (evt != null && caster != null && evt.Target == caster)
                evt.AddModifier(-4, Fact, ModifierDescriptor.UntypedStackable);
        }
        public void OnEventDidTrigger(RuleCalculateAttackBonus evt) { }

        public void OnEventAboutToTrigger(RuleSavingThrow evt)
        {
            var caster = Buff?.Context?.MaybeCaster;
            if (evt != null && caster != null && evt.Reason?.Caster == caster)
                evt.AddModifier(-4, Fact, ModifierDescriptor.UntypedStackable);
        }
        public void OnEventDidTrigger(RuleSavingThrow evt) { }

        public void OnEventAboutToTrigger(RuleCalculateAC evt)
        {
            var caster = Buff?.Context?.MaybeCaster;
            if (evt != null && caster != null && evt.Initiator == caster)
                evt.AddModifier(-4, Fact, ModifierDescriptor.UntypedStackable);
        }
        public void OnEventDidTrigger(RuleCalculateAC evt) { }
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("e41a2b90c7f34a0192b1000200000012")]
    public sealed class TwinweaveAscensionDescriptorPart2Component : UnitFactComponentDelegate,
        ITickEachRound,
        IInitiatorRulebookHandler<RuleSkillCheck>, IRulebookHandler<RuleSkillCheck>,
        IGlobalRulebookHandler<RuleCanApplyBuff>, IRulebookHandler<RuleCanApplyBuff>,
        IGlobalRulebookHandler<RuleSavingThrow>, IRulebookHandler<RuleSavingThrow>,
        ITargetRulebookHandler<RuleAttackRoll>, IRulebookHandler<RuleAttackRoll>,
        IGlobalRulebookHandler<RuleCastSpell>, IRulebookHandler<RuleCastSpell>,
        ITargetRulebookHandler<RuleDealDamage>, IRulebookHandler<RuleDealDamage>,
        ISubscriber, IInitiatorRulebookSubscriber, ITargetRulebookSubscriber, IGlobalRulebookSubscriber
    {
        private static SpellDescriptor GetEventDescriptor(MechanicsContext ctx)
        {
            if (ctx == null) return SpellDescriptor.None;
            var desc = ctx.SpellDescriptor;
            if (ctx.SourceAbility != null) desc |= ctx.SourceAbility.SpellDescriptor;
            if (ctx.AssociatedBlueprint is BlueprintAbility ab) desc |= ab.SpellDescriptor;
            if (ctx.AssociatedBlueprint is BlueprintBuff bf) desc |= bf.SpellDescriptor;
            return desc;
        }

        private static bool IsHarmfulEffect(MechanicsContext ctx, BlueprintBuff buff)
        {
            if (buff != null && buff.Harmful) return true;
            var desc = GetEventDescriptor(ctx) | (buff?.SpellDescriptor ?? SpellDescriptor.None);
            return desc.IsNegativeEffect();
        }

        public void OnNewRound()
        {
            if (Owner == null || !Owner.State.IsConscious) return;
            var part = Owner.Get<UnitPartTwinweave>();
            if (part == null || !part.HasAscensionDescriptor(SpellDescriptor.Fear)) return;
            if (Twinweave.FearNoMoraleBuff == null) return;

            foreach (var unit in Game.Instance.State.Units)
            {
                if (unit == null || unit.Descriptor == null || unit.Descriptor.State.IsDead) continue;
                if (!unit.IsEnemy(Owner)) continue;
                if (unit.DistanceTo(Owner) <= 30.Feet().Meters)
                    unit.Descriptor.AddBuff(Twinweave.FearNoMoraleBuff, Owner, 1.Rounds().Seconds);
            }
        }

        // Fear -> Intimidate +CharLevel; Charm -> Diplomacy +CharLevel
        public void OnEventAboutToTrigger(RuleSkillCheck evt)
        {
            if (evt == null || Owner == null) return;
            var part = Owner.Get<UnitPartTwinweave>();
            if (part == null || !part.AscensionSpellLocked) return;
            int charLvl = Math.Max(1, Owner.Progression.CharacterLevel);

            if (part.HasAscensionDescriptor(SpellDescriptor.Fear) && evt.StatType == StatType.CheckIntimidate)
                evt.Bonus.AddModifier(charLvl, Fact, ModifierDescriptor.UntypedStackable);
            if (part.HasAscensionDescriptor(SpellDescriptor.Charm) && evt.StatType == StatType.CheckDiplomacy)
                evt.Bonus.AddModifier(charLvl, Fact, ModifierDescriptor.UntypedStackable);
        }
        public void OnEventDidTrigger(RuleSkillCheck evt) { }

        // Self-immunities (Fear, negative Compulsion, Charm) & Enemy bypass (Fear, MindAffecting, Charm)
        public void OnEventAboutToTrigger(RuleCanApplyBuff evt)
        {
            if (evt == null || Owner == null) return;
            var part = Owner.Get<UnitPartTwinweave>();
            if (part == null || !part.AscensionSpellLocked) return;
            var desc = GetEventDescriptor(evt.Context) | (evt.Blueprint?.SpellDescriptor ?? SpellDescriptor.None);

            if (evt.Initiator == Owner)
            {
                if (part.HasAscensionDescriptor(SpellDescriptor.Fear) &&
                    (desc & (SpellDescriptor.Fear | SpellDescriptor.Shaken | SpellDescriptor.Frightened)) != 0)
                {
                    evt.Immunity = true;
                }
                if (part.HasAscensionDescriptor(SpellDescriptor.Compulsion) &&
                    (desc & SpellDescriptor.Compulsion) != 0 &&
                    IsHarmfulEffect(evt.Context, evt.Blueprint))
                {
                    evt.Immunity = true;
                }
                if (part.HasAscensionDescriptor(SpellDescriptor.Charm) &&
                    (desc & SpellDescriptor.Charm) != 0)
                {
                    evt.Immunity = true;
                }
            }

            if (evt.Context?.MaybeCaster == Owner && evt.Initiator != null && evt.Initiator.IsEnemy(Owner))
            {
                if ((part.HasAscensionDescriptor(SpellDescriptor.Fear) &&
                     (desc & (SpellDescriptor.Fear | SpellDescriptor.Shaken | SpellDescriptor.Frightened)) != 0) ||
                    (part.HasAscensionDescriptor(SpellDescriptor.MindAffecting) &&
                     (desc & SpellDescriptor.MindAffecting) != 0) ||
                    (part.HasAscensionDescriptor(SpellDescriptor.Charm) &&
                     (desc & SpellDescriptor.Charm) != 0))
                {
                    evt.IgnoreImmunity = true;
                }
            }
        }
        public void OnEventDidTrigger(RuleCanApplyBuff evt) { }

        // Self AutoPass (Fear, negative Compulsion, Charm) & MindAffecting +4 save for normally immune creatures
        public void OnEventAboutToTrigger(RuleSavingThrow evt)
        {
            if (evt?.Initiator == null || Owner == null) return;
            var part = Owner.Get<UnitPartTwinweave>();
            if (part == null || !part.AscensionSpellLocked) return;
            var desc = GetEventDescriptor(evt.Reason?.Context) | (evt.Buff?.SpellDescriptor ?? SpellDescriptor.None);

            if (evt.Initiator == Owner)
            {
                if ((part.HasAscensionDescriptor(SpellDescriptor.Fear) &&
                     (desc & (SpellDescriptor.Fear | SpellDescriptor.Shaken | SpellDescriptor.Frightened)) != 0) ||
                    (part.HasAscensionDescriptor(SpellDescriptor.Compulsion) &&
                     (desc & SpellDescriptor.Compulsion) != 0 &&
                     IsHarmfulEffect(evt.Reason?.Context, evt.Buff)) ||
                    (part.HasAscensionDescriptor(SpellDescriptor.Charm) &&
                     (desc & SpellDescriptor.Charm) != 0))
                {
                    evt.AutoPass = true;
                }
                return;
            }

            if (evt.Reason?.Caster == Owner && evt.Initiator.IsEnemy(Owner))
            {
                if (part.HasAscensionDescriptor(SpellDescriptor.MindAffecting) &&
                    (desc & SpellDescriptor.MindAffecting) != 0 &&
                    Twinweave.IsMindImmuneCreatureType(evt.Initiator.Descriptor))
                {
                    evt.AddModifier(4, Fact, ModifierDescriptor.UntypedStackable);
                }
            }
        }

        // Compulsion: failed save against owner's Compulsion spell -> -4 AC/Save vs owner & allies
        public void OnEventDidTrigger(RuleSavingThrow evt)
        {
            if (evt?.Initiator == null || Owner == null || evt.IsPassed) return;
            if (evt.Reason?.Caster != Owner || !evt.Initiator.IsEnemy(Owner)) return;
            var part = Owner.Get<UnitPartTwinweave>();
            if (part == null || !part.HasAscensionDescriptor(SpellDescriptor.Compulsion)) return;
            if (Twinweave.CompulsionPenaltyBuff == null) return;

            var spellBp = evt.Reason?.Context?.SourceAbilityContext?.Ability?.Blueprint ?? evt.Reason?.Context?.SourceAbility;
            if (spellBp == null || spellBp.Type != AbilityType.Spell) return;
            var desc = GetEventDescriptor(evt.Reason?.Context) | (evt.Buff?.SpellDescriptor ?? SpellDescriptor.None);
            if ((desc & SpellDescriptor.Compulsion) != 0)
                evt.Initiator.Descriptor.AddBuff(Twinweave.CompulsionPenaltyBuff, Owner, TimeSpan.FromMinutes(1));
        }

        // Charm: 24h first hostile attack / spell / damage triggers Will save vs locked DC
        private void TryTriggerCharmWillSave(UnitEntityData attacker)
        {
            if (attacker == null || Owner == null || !attacker.IsEnemy(Owner)) return;
            if (Twinweave.CharmPenaltyBuff == null) return;
            var part = Owner.Get<UnitPartTwinweave>();
            if (part == null || !part.HasAscensionDescriptor(SpellDescriptor.Charm)) return;

            var now = Game.Instance.TimeController.GameTime;
            if (part.CharmCheckedUntil.TryGetValue(attacker.UniqueId, out var until) && now < until) return;
            part.CharmCheckedUntil[attacker.UniqueId] = now + TimeSpan.FromHours(24);

            int dc = part.GetAscensionDc(Owner);
            var save = Rulebook.Trigger(new RuleSavingThrow(attacker, SavingThrowType.Will, dc));
            if (!save.IsPassed)
                attacker.Descriptor.AddBuff(Twinweave.CharmPenaltyBuff, Owner, TimeSpan.FromHours(24));
        }

        public void OnEventAboutToTrigger(RuleAttackRoll evt) => TryTriggerCharmWillSave(evt?.Initiator);
        public void OnEventDidTrigger(RuleAttackRoll evt) { }

        public void OnEventAboutToTrigger(RuleCastSpell evt)
        {
            if (evt?.SpellTarget?.Unit == Owner)
                TryTriggerCharmWillSave(evt.Initiator);
        }
        public void OnEventDidTrigger(RuleCastSpell evt) { }

        public void OnEventAboutToTrigger(RuleDealDamage evt) => TryTriggerCharmWillSave(evt?.Initiator);
        public void OnEventDidTrigger(RuleDealDamage evt) { }
    }

    public sealed class TwinweaveSummonBlessingData
    {
        public List<ModifiableValue.Modifier> Modifiers = new List<ModifiableValue.Modifier>();
    }

    [AllowedOn(typeof(BlueprintBuff), false)]
    [TypeId("e41a2b90c7f34a0192b1000200000013")]
    public sealed class TwinweaveSummonBlessingComponent : UnitBuffComponentDelegate<TwinweaveSummonBlessingData>,
        IInitiatorRulebookHandler<RulePrepareDamage>, IRulebookHandler<RulePrepareDamage>,
        ISubscriber, IInitiatorRulebookSubscriber
    {
        private static readonly ConditionalWeakTable<RulePrepareDamage, object> s_AddedForce =
            new ConditionalWeakTable<RulePrepareDamage, object>();

        protected override void OnTurnOn() => ApplyBonuses();
        protected override void OnPostLoad() => ApplyBonuses();

        protected override void OnTurnOff()
        {
            ClearBonuses();
        }

        private void ClearBonuses()
        {
            if (Data?.Modifiers == null) return;
            foreach (var m in Data.Modifiers)
                m?.Remove();
            Data.Modifiers.Clear();
        }

        private void ApplyBonuses()
        {
            ClearBonuses();
            if (Owner == null) return;
            foreach (var st in new[] { StatType.Strength, StatType.Dexterity, StatType.Constitution })
            {
                var mod = Owner.Stats.GetStat(st)?.AddModifier(4, Fact, ModifierDescriptor.UntypedStackable);
                if (mod != null) Data.Modifiers.Add(mod);
            }
            int hd = Math.Max(1, Owner.Progression.CharacterLevel);
            var hpMod = Owner.Stats.HitPoints.AddModifier(hd * 2, Fact, ModifierDescriptor.UntypedStackable);
            if (hpMod != null) Data.Modifiers.Add(hpMod);
        }

        public void OnEventAboutToTrigger(RulePrepareDamage evt)
        {
            if (evt == null || Owner == null) return;
            foreach (var dmg in evt.DamageBundle)
            {
                if (dmg is PhysicalDamage pd)
                {
                    if (pd.Enchantment < 1)
                    {
                        pd.Enchantment = 1;
                        pd.EnchantmentTotal++;
                    }
                    pd.AddAlignment(DamageAlignment.Good | DamageAlignment.Evil | DamageAlignment.Chaotic | DamageAlignment.Lawful);
                }
            }

            if (evt.DamageBundle?.Weapon != null && !s_AddedForce.TryGetValue(evt, out _))
            {
                s_AddedForce.Add(evt, new object());
                evt.Add(new ForceDamage(new ModifiableDiceFormula(new DiceFormula(1, DiceType.D6)), 0));
            }
        }

        public void OnEventDidTrigger(RulePrepareDamage evt) { }
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("e41a2b90c7f34a0192b1000200000014")]
    public sealed class TwinweaveAscensionDescriptorPart3Component : UnitFactComponentDelegate,
        ITickEachRound,
        IInitiatorRulebookHandler<RuleSummonUnit>, IRulebookHandler<RuleSummonUnit>,
        IInitiatorRulebookHandler<RuleHealDamage>, IRulebookHandler<RuleHealDamage>,
        IGlobalRulebookHandler<RuleCalculateDamage>, IRulebookHandler<RuleCalculateDamage>,
        ITargetRulebookHandler<RuleAttackRoll>, IRulebookHandler<RuleAttackRoll>,
        ITargetRulebookHandler<RuleDealStatDamage>, IRulebookHandler<RuleDealStatDamage>,
        IInitiatorRulebookHandler<RuleCalculateWeaponStats>, IRulebookHandler<RuleCalculateWeaponStats>,
        ISubscriber, IInitiatorRulebookSubscriber, ITargetRulebookSubscriber, IGlobalRulebookSubscriber
    {
        private static readonly ConditionalWeakTable<BaseDamage, object> s_DoubledUndeadCure =
            new ConditionalWeakTable<BaseDamage, object>();

        private static SpellDescriptor GetEventDescriptor(MechanicsContext ctx)
        {
            if (ctx == null) return SpellDescriptor.None;
            var desc = ctx.SpellDescriptor;
            if (ctx.SourceAbility != null) desc |= ctx.SourceAbility.SpellDescriptor;
            if (ctx.AssociatedBlueprint is BlueprintAbility ab) desc |= ab.SpellDescriptor;
            if (ctx.AssociatedBlueprint is BlueprintBuff bf) desc |= bf.SpellDescriptor;
            return desc;
        }

        private static bool IsCureSpell(MechanicsContext ctx)
        {
            if (ctx == null) return false;
            var bp = ctx.SourceAbilityContext?.Ability?.Blueprint ?? ctx.SourceAbility;
            if (bp == null || bp.Type != AbilityType.Spell) return false;
            return (GetEventDescriptor(ctx) & SpellDescriptor.Cure) != 0;
        }

        // Cure: Fast Healing = max(TwinweaveLevel, AvgCastingStatBonus * 2)
        public void OnNewRound()
        {
            if (Owner == null || Owner.State.IsDead || Owner.Damage <= 0) return;
            var part = Owner.Get<UnitPartTwinweave>();
            if (part == null || !part.HasAscensionDescriptor(SpellDescriptor.Cure)) return;
            int lvl = Twinweave.Class != null ? Owner.Progression.GetClassLevel(Twinweave.Class) : 0;
            int heal = Math.Max(lvl, Twinweave.GetAverageCastingStatBonus(Owner) * 2);
            if (heal > 0)
                Rulebook.Trigger(new RuleHealDamage(Owner, Owner, DiceFormula.Zero, heal) { SourceFact = Fact });
        }

        // Summoning: double duration + Avatar Blessing buff
        public void OnEventAboutToTrigger(RuleSummonUnit evt)
        {
            if (evt == null || Owner == null) return;
            var part = Owner.Get<UnitPartTwinweave>();
            if (part == null || !part.HasAscensionDescriptor(SpellDescriptor.Summoning)) return;
            var bp = evt.Context?.SourceAbilityContext?.Ability?.Blueprint ?? evt.Context?.SourceAbility;
            if (bp != null && bp.Type == AbilityType.Spell)
                evt.BonusDuration += evt.Duration;
        }

        public void OnEventDidTrigger(RuleSummonUnit evt)
        {
            if (evt?.SummonedUnit == null || Owner == null) return;
            var part = Owner.Get<UnitPartTwinweave>();
            if (part == null || !part.HasAscensionDescriptor(SpellDescriptor.Summoning)) return;
            if (Twinweave.SummonBlessingBuff == null) return;
            var buff = evt.SummonedUnit.Descriptor.AddBuff(Twinweave.SummonBlessingBuff, Owner, null);
            buff?.MakePermanent();
        }

        // Cure: auto-Maximize + overflow to TemporaryHitPoints (cap 50% target MaxHP)
        public void OnEventAboutToTrigger(RuleHealDamage evt)
        {
            if (evt == null || Owner == null) return;
            var part = Owner.Get<UnitPartTwinweave>();
            if (part == null || !part.HasAscensionDescriptor(SpellDescriptor.Cure)) return;
            if (IsCureSpell(evt.Reason?.Context))
                evt.CalculationType.Set(DamageCalculationType.Maximized, Fact);
        }

        public void OnEventDidTrigger(RuleHealDamage evt)
        {
            if (evt == null || evt.IsFake || Owner == null || evt.Target == null || evt.Target.Descriptor.State.IsDead) return;
            var part = Owner.Get<UnitPartTwinweave>();
            if (part == null || !part.HasAscensionDescriptor(SpellDescriptor.Cure)) return;
            if (!IsCureSpell(evt.Reason?.Context)) return;

            int overflow = Math.Max(0, evt.ValueWithoutReduction - evt.Value);
            if (overflow <= 0) return;

            int cap = Math.Max(1, evt.Target.MaxHP / 2);
            var thp = evt.Target.Stats.TemporaryHitPoints;
            if (thp == null) return;

            int existingVal = 0;
            foreach (var m in thp.Modifiers)
            {
                if (m.Source == Fact && m.SourceComponent == Runtime.SourceBlueprintComponentName)
                    existingVal += m.ModValue;
            }
            thp.RemoveModifiersFrom(Runtime);
            int nextVal = Math.Min(cap, existingVal + overflow);
            if (nextVal > 0)
                thp.AddModifier(nextVal, Runtime, ModifierDescriptor.UntypedStackable);
        }

        // Polymorph: immunity to critical hits & sneak attack / precision damage
        public void OnEventAboutToTrigger(RuleAttackRoll evt)
        {
            if (evt == null || Owner == null) return;
            if (Owner.Get<UnitPartTwinweave>()?.HasAscensionDescriptor(SpellDescriptor.Polymorph) == true)
            {
                evt.ImmuneToCriticalHit = true;
                evt.ImmuneToSneakAttack = true;
            }
        }
        public void OnEventDidTrigger(RuleAttackRoll evt) { }

        public void OnEventAboutToTrigger(RuleDealStatDamage evt)
        {
            if (evt == null || Owner == null) return;
            if (Owner.Get<UnitPartTwinweave>()?.HasAscensionDescriptor(SpellDescriptor.Polymorph) == true)
                evt.CriticalModifier = null;
        }
        public void OnEventDidTrigger(RuleDealStatDamage evt) { }

        // Polymorph: natural weapon damage dice +1 size step while polymorphed
        public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt)
        {
            if (evt?.Weapon?.Blueprint == null || Owner == null) return;
            if (!Owner.Body.IsPolymorphed || !evt.Weapon.Blueprint.IsNatural) return;
            if (Owner.Get<UnitPartTwinweave>()?.HasAscensionDescriptor(SpellDescriptor.Polymorph) == true)
            {
                var curSize = evt.WeaponSize;
                var nextSize = curSize.Shift(1);
                if (nextSize != curSize)
                {
                    var scaled = Kingmaker.Blueprints.Items.Weapons.WeaponDamageScaleTable.Scale(
                        evt.WeaponDamageDice.ModifiedValue, nextSize, curSize, evt.Weapon.Blueprint);
                    if (scaled != evt.WeaponDamageDice.ModifiedValue)
                        evt.WeaponDamageDice.Modify(scaled, Fact);
                }
            }
        }
        public void OnEventDidTrigger(RuleCalculateWeaponStats evt) { }

        // Global RuleCalculateDamage:
        // - Target Polymorph: critical hit immunity & precision damage immunity
        // - Initiator Cure vs Undead: double maximized damage
        public void OnEventAboutToTrigger(RuleCalculateDamage evt)
        {
            if (evt == null || Owner == null) return;
            var part = Owner.Get<UnitPartTwinweave>();
            if (part == null || !part.AscensionSpellLocked) return;

            if (evt.Target == Owner && part.HasAscensionDescriptor(SpellDescriptor.Polymorph))
            {
                evt.CritImmunity = true;
                foreach (var dmg in evt.DamageBundle)
                {
                    if (dmg != null && dmg.Precision)
                        dmg.AddDecline(new DamageDecline(DamageDeclineType.Total, Fact));
                }
            }

            if (evt.Initiator == Owner && evt.Target != null && evt.Target.Descriptor.IsUndead &&
                part.HasAscensionDescriptor(SpellDescriptor.Cure) && IsCureSpell(evt.Reason?.Context))
            {
                foreach (var dmg in evt.DamageBundle)
                {
                    if (dmg == null || s_DoubledUndeadCure.TryGetValue(dmg, out _)) continue;
                    s_DoubledUndeadCure.Add(dmg, new object());
                    dmg.CalculationType.Set(DamageCalculationType.Maximized, Fact);
                    dmg.BonusPercent += 100;
                }
            }
        }

        public void OnEventDidTrigger(RuleCalculateDamage evt) { }
    }
}
