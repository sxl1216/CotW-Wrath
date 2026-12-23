// War Hulk (战争巨人) 10-level prestige class — Wrath adaptation with user homebrew rules.
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Projectiles;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Kingmaker.Visual.Particles;
using Kingmaker.Visual.Trails;
using Owlcat.Runtime.Core.Utils;
using UnityEngine;
using static CallOfTheWild.Wrath.Prototype.PsychicAssets;

namespace CallOfTheWild.Wrath.Prototype
{
    internal static class WarHulk
    {
        internal const string ModuleName = "War Hulk";

        internal const string RootId = "2d77316c72b9ed44f888ceefc2a131f6";
        internal const string FighterClassId = "48ac8db94d5de7645906c7d0ad3bcfbd";
        internal const string SavesHighId = "ff4662bde9e75f145853417313842751";
        internal const string SavesLowId = "dc0c7c1aba755c54f96c089cdf7d14a3";
        internal const string CleaveFeatureId = "d809b6c4ff2aaff4fa70d712a70f7d7b";
        internal const string GreatCleaveFeatureId = "cc9c862ef2e03af4f89be5088851ea35";
        internal const string ToughnessFeatureId = "d09b20029e9abfe4480b356c92095623";
        internal const string FighterFeatSelectionId = "41c8486641f7d6d4283ca9dae4147a9f";
        internal const string GiantSubtypeId = "f9c388137f4faa74aac9065a68b56880";
        internal const string AwesomeBlowAbilityIconId = "86b6e08058694d14b9fe326b68604e9b";

        internal const string AshGiantRockThrowAbilityId = "58256c2db0b4ba6448a15a86b91ef293";
        internal const string RockThrowProjectileId = "0b84cce27ec7b2346935f1359882d74d";
        internal const string RockThrowTrajectoryId = "ff84362ad2ae2cf43830ee75d5b5a98d";
        internal const string RockThrowWeaponTypeId = "7d5254ebdffd64847ac34a9535fc30f1";
        internal const string HugeRockThrowWeaponId = "0f564b5f15d4cbf4db969e0cd1cb20de";

        private const string ClassDescription =
            "在战场上，战争巨人凭借压倒性的体格与蛮力正面迎击成群的敌军。他舍弃了{g|Encyclopedia:Mobility}灵巧{/g}的技巧与心智的磨砺，将全部潜能倾注于纯粹的破坏力之中——每一次挥击都能横扫周遭的敌人，每一次投掷巨石都能贯穿敌阵。";

        private const string ClassShortDescription =
            "放弃{g|Encyclopedia:BAB}基础攻击加值{/g}与部分心智技能，换取极高的力量成长、体型增大、范围顺势斩与巨石投掷能力的近战进阶职业。";

        private const string AbilityBoostDescription =
            "每当获得1级战争巨人职业等级（1至10级），战争巨人的力量永久获得 +3 固有加值。所有等级获得的该项加值相互叠加，在10级时累计提供 +30 力量。";

        private const string NoTimeToThinkDescription =
            "从1级起，战争巨人在所有以智力、感知或魅力为关键属性的技能检定中，其受训等级视为 0（仍保留属性调整值、专长与其他杂项加值）；威吓检定不受此限制。\n" +
            "此外，在判定是否满足专长的先决条件时，战争巨人将自身的战争巨人职业等级计入{g|Encyclopedia:BAB}基础攻击加值{/g}（例如，5级战士/10级战争巨人在选择专长时视为拥有 +15 {g|Encyclopedia:BAB}基础攻击加值{/g}）。";

        private const string MightyRockThrowingDescription =
            "从2级起，战争巨人可以以一个{g|Encyclopedia:Standard_Actions}标准动作{/g}向50英尺内的目标投掷巨石。该{g|Encyclopedia:RangedAttack}远程攻击{/g}使用力量调整值代替敏捷调整值进行{g|Encyclopedia:Attack}攻击检定{/g}，并在命中时造成 2d8 点{g|Encyclopedia:Damage_Type}钝击伤害{/g}（基础伤害骰随战争巨人当前体型调整）外加其力量调整值的伤害。";

        private const string GreatSwingDescription =
            "从3级起，每当战争巨人以{g|Encyclopedia:Standard_Actions}标准动作{/g}使用近战武器发动单次攻击并命中时（包括普通攻击、要害打击以及摔绊、冲撞等近战战技），均会触发一次顺势斩；若其拥有「强力顺势斩」专长，则改为触发强力顺势斩。";

        private const string AspectOfWarDescription =
            "在5级和10级时，战争巨人的体型增大一级（该体型变化可与法术等其他体型调整效果叠加），获得巨人亚种（Giant Subtype），力量获得 +4 固有加值，体质获得 +2 固有加值，敏捷、智力、感知与魅力则承受 -2 减值。此外，战争巨人在威吓检定上获得等于其体型调整值的额外加值（每提升一级体型获得 +4），且每点体质调整值额外为其每个{g|Encyclopedia:Hit_Dice}生命骰{/g}（HD）提供 +2 {g|Encyclopedia:HP}生命值{/g}。\n" +
            "至10级时，上述效果累计提供：体型 +2 级，力量 +8，体质 +4，敏捷/智力/感知/魅力 -4，且每点体质调整值额外为每个{g|Encyclopedia:Hit_Dice}生命骰{/g}提供 +4 {g|Encyclopedia:HP}生命值{/g}。";

        private const string SweepingBoulderDescription =
            "从5级起，战争巨人可以以一个{g|Encyclopedia:Standard_Actions}标准动作{/g}向50英尺直线区域投掷巨石，对路径上的所有敌人各自进行一次{g|Encyclopedia:RangedAttack}远程攻击{/g}检定并造成{g|Encyclopedia:Damage_Type}钝击伤害{/g}（基础伤害骰与巨石尺寸随自身体型调整；小型至大型体型时线宽为5英尺，体型每超过大型一级，线宽增加5英尺）。\n" +
            "获得此能力后，它将取代快捷栏中的普通「投石」能力。";

        private const string MightySwingDescription =
            "从6级起，每当战争巨人的{g|Encyclopedia:Attack_Of_Opportunity}借机攻击{/g}命中目标时，均会触发一次顺势斩；若其拥有「强力顺势斩」专长，则改为触发强力顺势斩。";

        private const string MassiveSweepingBoulderDescription =
            "从8级起，战争巨人可以以一个{g|Encyclopedia:Full_Round_Action}整轮动作{/g}，向50英尺直线区域连续投掷巨石进行整轮攻击（小型至大型体型时线宽为5英尺，体型每超过大型一级，线宽增加5英尺）。战争巨人将依照其迭代攻击与急速攻击次数，依次对直线路径上的所有敌人进行{g|Encyclopedia:RangedAttack}远程攻击{/g}检定并造成伤害。";

        private const string MassiveSwingDescription =
            "在10级时，每当战争巨人以近战武器发动整轮攻击且任意一次攻击命中时，均会触发一次顺势斩；若其拥有「强力顺势斩」专长，则改为触发强力顺势斩。";

        private const string AwesomeBlowDescription =
            "在10级时，战争巨人获得可自由开启或关闭的「震撼猛击」能力。开启后，每当体型小于战争巨人的目标被战争巨人的{g|Encyclopedia:MeleeAttack}近战攻击{/g}或投石攻击命中时，战争巨人自动对其发动一次{g|Encyclopedia:Combat_Maneuvers}战技{/g}{g|Encyclopedia:Check}检定{/g}。若检定成功，目标受到等于战争巨人力量调整值的{g|Encyclopedia:Damage_Type}钝击伤害{/g}，陷入{g|ConditionProne}倒地{/g}状态，并被向后击退（目标体型每小于战争巨人一级，击退5英尺）。\n" +
            "被击退的目标在移动路径上会直接穿过友军，但若撞到其他敌方生物，则会根据双方体型差触发连锁撞击。所有由撞击引发的{g|Encyclopedia:Combat_Maneuvers}战技{/g}{g|Encyclopedia:Check}检定{/g}均使用战争巨人的{g|Encyclopedia:CMB}战技加值{/g}（CMB），且撞击造成的{g|Encyclopedia:Damage_Type}钝击伤害{/g}为战争巨人力量调整值的一半（向下取整）：\n" +
            "• 目标体型更小：飞行中的目标穿过该生物并继续移动，但其剩余击退距离减少5英尺。若{g|Encyclopedia:Combat_Maneuvers}战技{/g}{g|Encyclopedia:Check}检定{/g}成功，被撞击的生物受到半额{g|Encyclopedia:Damage_Type}钝击伤害{/g}、陷入{g|ConditionProne}倒地{/g}状态，并被击退相当于两者体型差×5英尺的距离（不超过撞击发生时的剩余击退距离；若该距离至少为5英尺，则会继续触发后续撞击）。\n" +
            "• 目标体型相同：飞行中的目标在撞击位置立刻停止移动。若{g|Encyclopedia:Combat_Maneuvers}战技{/g}{g|Encyclopedia:Check}检定{/g}成功，被撞击的生物受到半额{g|Encyclopedia:Damage_Type}钝击伤害{/g}并陷入{g|ConditionProne}倒地{/g}状态；若撞击发生时的剩余击退距离至少为5英尺，被撞击的生物将继承该剩余距离继续被击退。\n" +
            "• 目标体型大一级：飞行中的目标在撞击位置立刻停止移动。若{g|Encyclopedia:Combat_Maneuvers}战技{/g}{g|Encyclopedia:Check}检定{/g}成功，被撞击的生物受到半额{g|Encyclopedia:Damage_Type}钝击伤害{/g}并陷入{g|ConditionProne}倒地{/g}状态，但不会被击退。\n" +
            "• 目标体型大两级或以上：飞行中的目标在撞击位置立刻停止移动，并因剧烈碰撞自身额外承受半额{g|Encyclopedia:Damage_Type}钝击伤害{/g}；被撞击的大型生物不会受到伤害、击退或{g|ConditionProne}倒地{/g}影响。";

        internal static string T(string token) => "WarHulk" + token;

        internal static BlueprintCharacterClass Class { get; private set; }
        internal static BlueprintFeature GreatCleaveFeature { get; private set; }
        internal static BlueprintFeature GreatSwingFeature { get; private set; }
        internal static BlueprintFeature MightySwingFeature { get; private set; }
        internal static BlueprintFeature MassiveSwingFeature { get; private set; }
        internal static BlueprintFeature AspectOfWarFeature { get; private set; }
        internal static BlueprintItemWeapon RockWeapon { get; private set; }
        internal static BlueprintProjectile RockProjectile { get; private set; }

        private static TN Native<TN>(BlueprintsCache cache, string id) where TN : SimpleBlueprint
            => cache.Load(BlueprintGuid.Parse(id)) as TN
               ?? throw new InvalidOperationException("War Hulk native dependency missing: " + id);

        private static LevelEntry Entry(int level, params BlueprintFeatureBase[] features)
        {
            var e = new LevelEntry { Level = level };
            e.SetFeatures(features);
            return e;
        }

        internal static void Register(BlueprintsCache cache)
        {
            if (cache.Load(Id(T("ClassAsset"))) is BlueprintCharacterClass existingClass)
            {
                Class = existingClass;
                GreatCleaveFeature = Native<BlueprintFeature>(cache, GreatCleaveFeatureId);
                GreatSwingFeature = cache.Load(Id(T("GreatSwing"))) as BlueprintFeature;
                MightySwingFeature = cache.Load(Id(T("MightySwing"))) as BlueprintFeature;
                MassiveSwingFeature = cache.Load(Id(T("MassiveSwing"))) as BlueprintFeature;
                AspectOfWarFeature = cache.Load(Id(T("AspectOfWar"))) as BlueprintFeature;
                RockWeapon = cache.Load(Id(T("RockWeapon"))) as BlueprintItemWeapon;
                RockProjectile = Native<BlueprintProjectile>(cache, RockThrowProjectileId);
                return;
            }

            var f = new PsychicAssets(cache);
            var root = Native<BlueprintRoot>(cache, RootId);
            var fighter = Native<BlueprintCharacterClass>(cache, FighterClassId);
            var savesHigh = Native<BlueprintStatProgression>(cache, SavesHighId);
            var savesLow = Native<BlueprintStatProgression>(cache, SavesLowId);
            var cleaveFeat = Native<BlueprintFeature>(cache, CleaveFeatureId);
            GreatCleaveFeature = Native<BlueprintFeature>(cache, GreatCleaveFeatureId);
            var toughnessFeat = Native<BlueprintFeature>(cache, ToughnessFeatureId);
            var fighterFeatSelection = Native<BlueprintFeatureSelection>(cache, FighterFeatSelectionId);
            var giantSubtype = Native<BlueprintFeature>(cache, GiantSubtypeId);
            var awesomeBlowIconAb = cache.Load(BlueprintGuid.Parse(AwesomeBlowAbilityIconId)) as BlueprintAbility;
            var ashGiantRock = Native<BlueprintAbility>(cache, AshGiantRockThrowAbilityId);
            RockProjectile = Native<BlueprintProjectile>(cache, RockThrowProjectileId);
            var rockTrajectory = Native<BlueprintProjectileTrajectory>(cache, RockThrowTrajectoryId);
            var rockWeaponTypeNative = Native<BlueprintWeaponType>(cache, RockThrowWeaponTypeId);
            var rockWeaponNative = Native<BlueprintItemWeapon>(cache, HugeRockThrowWeaponId);

            if (root.Progression == null)
                throw new InvalidOperationException("War Hulk native root progression missing.");

            var babZero = f.Add(new BlueprintStatProgression
            {
                Bonuses = new int[41]
            }, T("BABZero"), "", "");

            var cleaveReq = new PrerequisiteFeature { name = "WarHulkRequiresCleave", Group = Prerequisite.GroupType.All };
            Set(cleaveReq, "m_Feature", Ref<BlueprintFeatureReference>(cleaveFeat));

            Class = f.Add(new BlueprintCharacterClass
            {
                LocalizedName = Text(T("Class"), "name", "战争巨人"),
                LocalizedDescription = Text(T("Class"), "description", ClassDescription),
                LocalizedDescriptionShort = Text(T("Class"), "short", ClassShortDescription),
                SkillPoints = 2,
                PrestigeClass = true,
                HideInUI = false,
                ClassSkills = new[] { StatType.SkillAthletics },
                IsArcaneCaster = false,
                IsDivineCaster = false,
                RecommendedAttributes = new[] { StatType.Strength, StatType.Constitution },
                NotRecommendedAttributes = new[] { StatType.Intelligence, StatType.Wisdom, StatType.Charisma },
                PrimaryColor = fighter.PrimaryColor,
                SecondaryColor = fighter.SecondaryColor,
                StartingGold = fighter.StartingGold,
                MaleEquipmentEntities = fighter.MaleEquipmentEntities,
                FemaleEquipmentEntities = fighter.FemaleEquipmentEntities,
                ComponentsArray = new BlueprintComponent[]
                {
                    new PrerequisiteStatValue { name = "WarHulkReqBAB", Stat = StatType.BaseAttackBonus, Value = 5 },
                    cleaveReq,
                    new PrerequisiteStatValue { name = "WarHulkReqStr", Stat = StatType.Strength, Value = 19 },
                    new PrerequisiteStatValue { name = "WarHulkReqCon", Stat = StatType.Constitution, Value = 15 }
                }
            }, T("ClassAsset"), "", "");

            Set(Class, "HitDie", DiceType.D12);
            Set(Class, "m_BaseAttackBonus", Ref<BlueprintStatProgressionReference>(babZero));
            Set(Class, "m_FortitudeSave", Ref<BlueprintStatProgressionReference>(savesHigh));
            Set(Class, "m_ReflexSave", Ref<BlueprintStatProgressionReference>(savesLow));
            Set(Class, "m_WillSave", Ref<BlueprintStatProgressionReference>(savesLow));
            foreach (var field in new[] { "m_StartingItems", "m_EquipmentEntities", "m_Difficulty" })
                Set(Class, field, Get(fighter, field));
            Set(Class, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());

            // Custom Rock Weapon Type & Weapon (base 2d8 Medium, scales with unit size, Strength to hit & damage)
            var rockWeaponType = f.Clone(rockWeaponTypeNative, T("RockWeaponType"), "巨石", MightyRockThrowingDescription);
            SetEnum(rockWeaponType, "m_AttackType", "Ranged");
            Set(rockWeaponType, "m_AttackRange", new Feet(50));
            Set(rockWeaponType, "m_BaseDamage", new DiceFormula(2, DiceType.D8));
            Set(rockWeaponType, "m_CriticalRollEdge", 20);
            SetEnum(rockWeaponType, "m_CriticalModifier", "X2");
            Set(rockWeaponType, "m_IsTwoHanded", false);
            Set(rockWeaponType, "m_IsOneHanded", true);
            Set(rockWeaponType, "m_IsLight", false);
            Set(rockWeaponType, "m_OverrideAttackBonusStat", true);
            SetEnum(rockWeaponType, "m_AttackBonusStatOverride", "Strength");

            var flatTrajectory = f.Clone(rockTrajectory, T("RockFlatTrajectory"), "", "");
            flatTrajectory.UpOffset = rockTrajectory.PlaneOffset;

            var lineProjectile = f.Clone(RockProjectile, T("RockLineProjectile"), "", "");
            Set(lineProjectile, "m_Trajectory", Ref<BlueprintProjectileTrajectoryReference>(flatTrajectory));
            lineProjectile.Speed = 30f;

            RockWeapon = f.Clone(rockWeaponNative, T("RockWeapon"), "巨石", MightyRockThrowingDescription);
            Set(RockWeapon, "m_Type", Ref<BlueprintWeaponTypeReference>(rockWeaponType));
            Set(RockWeapon, "m_Size", Size.Medium);
            Set(RockWeapon, "m_OverrideDamageDice", true);
            Set(RockWeapon, "m_DamageDice", new DiceFormula(2, DiceType.D8));
            var vis = Get(RockWeapon, "m_VisualParameters");
            if (vis != null)
            {
                Set(vis, "m_Projectiles", new[] { Ref<BlueprintProjectileReference>(RockProjectile) });
                SetEnum(vis, "m_WeaponAnimationStyle", "ThrownArc");
                Set(RockWeapon, "m_VisualParameters", vis);
            }

            // 1. Ability Boost (+3 Str every level)
            var abilityBoost = f.Feature(T("AbilityBoost"), "能力增强", AbilityBoostDescription,
                new AddStatBonus
                {
                    name = "WarHulkAbilityBoostStr",
                    Stat = StatType.Strength,
                    Descriptor = ModifierDescriptor.UntypedStackable,
                    Value = 3
                });
            abilityBoost.Ranks = 10;
            abilityBoost.IsClassFeature = true;
            if (fighter.Icon != null) Set(abilityBoost, "m_Icon", fighter.Icon);

            // 2. Battle Instinct (formerly No Time to Think + BAB stacking for feat prerequisites)
            var babPrereqStack = new ReplaceStatForPrerequisites
            {
                name = "WarHulkBabPrerequisiteStack",
                OldStat = StatType.BaseAttackBonus,
                Policy = ReplaceStatForPrerequisites.StatReplacementPolicy.ClassLevelStacking
            };
            Set(babPrereqStack, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(Class));

            var noTimeToThink = f.Feature(T("NoTimeToThink"), "战场本能", NoTimeToThinkDescription,
                new WarHulkNoTimeToThinkComponent { name = "WarHulkNoTimeToThink" },
                babPrereqStack);
            noTimeToThink.IsClassFeature = true;

            // 3. Mighty Rock Throwing (2nd)
            var rockSingleAb = f.Ability(T("RockThrowAbility"), "投石", MightyRockThrowingDescription,
                AbilityType.Extraordinary, UnitCommand.CommandType.Standard, AbilityRange.Custom,
                new WarHulkRockThrowLogic
                {
                    name = "WarHulkRockThrowSingle",
                    Mode = RockThrowMode.Single,
                    Projectile = Ref<BlueprintProjectileReference>(RockProjectile)
                });
            rockSingleAb.CustomRange = new Feet(50);
            rockSingleAb.CanTargetEnemies = true;
            rockSingleAb.CanTargetFriends = false;
            rockSingleAb.CanTargetSelf = false;
            rockSingleAb.CanTargetPoint = false;
            rockSingleAb.NeedEquipWeapons = false;
            rockSingleAb.SpellResistance = false;
            Set(rockSingleAb, "ShouldTurnToTarget", true);
            SetEnum(rockSingleAb, "Animation", "Thrown");
            if (ashGiantRock.Icon != null) Set(rockSingleAb, "m_Icon", ashGiantRock.Icon);

            var mightyRockThrowing = f.Feature(T("MightyRockThrowing"), "投石", MightyRockThrowingDescription,
                Facts(rockSingleAb));
            mightyRockThrowing.IsClassFeature = true;
            if (ashGiantRock.Icon != null) Set(mightyRockThrowing, "m_Icon", ashGiantRock.Icon);

            // 4. Great Swing (3rd), Mighty Swing (6th), Massive Swing (10th)
            GreatSwingFeature = f.Feature(T("GreatSwing"), "旋风", GreatSwingDescription,
                new WarHulkSwingComponent { name = "WarHulkSwingRuntime" });
            GreatSwingFeature.IsClassFeature = true;
            if (cleaveFeat.Icon != null) Set(GreatSwingFeature, "m_Icon", cleaveFeat.Icon);

            MightySwingFeature = f.Feature(T("MightySwing"), "大旋风", MightySwingDescription);
            MightySwingFeature.IsClassFeature = true;
            if (cleaveFeat.Icon != null) Set(MightySwingFeature, "m_Icon", cleaveFeat.Icon);

            MassiveSwingFeature = f.Feature(T("MassiveSwing"), "超级旋风", MassiveSwingDescription);
            MassiveSwingFeature.IsClassFeature = true;
            if (GreatCleaveFeature.Icon != null) Set(MassiveSwingFeature, "m_Icon", GreatCleaveFeature.Icon);

            // 5. Aspect of War (5th, 10th)
            AspectOfWarFeature = f.Feature(T("AspectOfWar"), "战争化身", AspectOfWarDescription,
                new AddStatBonus { name = "WarHulkAspectStr", Stat = StatType.Strength, Descriptor = ModifierDescriptor.UntypedStackable, Value = 4 },
                new AddStatBonus { name = "WarHulkAspectCon", Stat = StatType.Constitution, Descriptor = ModifierDescriptor.UntypedStackable, Value = 2 },
                new AddStatBonus { name = "WarHulkAspectDex", Stat = StatType.Dexterity, Descriptor = ModifierDescriptor.UntypedStackable, Value = -2 },
                new AddStatBonus { name = "WarHulkAspectInt", Stat = StatType.Intelligence, Descriptor = ModifierDescriptor.UntypedStackable, Value = -2 },
                new AddStatBonus { name = "WarHulkAspectWis", Stat = StatType.Wisdom, Descriptor = ModifierDescriptor.UntypedStackable, Value = -2 },
                new AddStatBonus { name = "WarHulkAspectCha", Stat = StatType.Charisma, Descriptor = ModifierDescriptor.UntypedStackable, Value = -2 },
                Facts(giantSubtype),
                new WarHulkAspectSizeComponent { name = "WarHulkAspectSize" });
            AspectOfWarFeature.Ranks = 2;
            AspectOfWarFeature.IsClassFeature = true;

            // 5b. Awesome Blow (10th, toggleable)
            var awesomeBlowIcon = awesomeBlowIconAb?.Icon ?? GreatCleaveFeature.Icon;
            var awesomeBlowBuff = f.Buff(T("AwesomeBlowBuff"), "震撼猛击", AwesomeBlowDescription,
                new WarHulkAwesomeBlowComponent { name = "WarHulkAwesomeBlow" });
            awesomeBlowBuff.Stacking = StackingType.Replace;
            if (awesomeBlowIcon != null) Set(awesomeBlowBuff, "m_Icon", awesomeBlowIcon);

            var awesomeBlowToggle = f.Add(new BlueprintActivatableAbility
            {
                ActivationType = AbilityActivationType.Immediately,
                DeactivateImmediately = true,
                IsOnByDefault = true,
                DoNotTurnOffOnRest = true,
                Group = ActivatableAbilityGroup.None,
                WeightInGroup = 1,
                ComponentsArray = Array.Empty<BlueprintComponent>()
            }, T("AwesomeBlowToggle"), "震撼猛击", AwesomeBlowDescription);
            Set(awesomeBlowToggle, "m_Buff", Ref<BlueprintBuffReference>(awesomeBlowBuff));
            if (awesomeBlowIcon != null) Set(awesomeBlowToggle, "m_Icon", awesomeBlowIcon);

            var awesomeBlowFeature = f.Feature(T("AwesomeBlow"), "震撼猛击", AwesomeBlowDescription,
                Facts(awesomeBlowToggle));
            awesomeBlowFeature.IsClassFeature = true;
            if (awesomeBlowIcon != null) Set(awesomeBlowFeature, "m_Icon", awesomeBlowIcon);

            // 6. Sweeping Boulder (5th) & Massive Sweeping Boulder (8th)
            var rockLineDeliver = new WarHulkRockLineDeliver
            {
                name = "WarHulkRockThrowLine",
                Type = AbilityProjectileType.Line,
                IsFullAttack = false
            };
            Set(rockLineDeliver, "m_Projectiles", new[] { Ref<BlueprintProjectileReference>(lineProjectile) });
            Set(rockLineDeliver, "m_Length", new Feet(50));
            Set(rockLineDeliver, "m_LineWidth", new Feet(5));

            var rockLineAb = f.Ability(T("SweepingBoulderAbility"), "一石二鸟", SweepingBoulderDescription,
                AbilityType.Extraordinary, UnitCommand.CommandType.Standard, AbilityRange.Custom,
                rockLineDeliver);
            rockLineAb.CustomRange = new Feet(50);
            rockLineAb.CanTargetEnemies = true;
            rockLineAb.CanTargetFriends = false;
            rockLineAb.CanTargetSelf = false;
            rockLineAb.CanTargetPoint = true;
            rockLineAb.NeedEquipWeapons = false;
            rockLineAb.SpellResistance = false;
            Set(rockLineAb, "ShouldTurnToTarget", true);
            SetEnum(rockLineAb, "Animation", "Thrown");
            if (ashGiantRock.Icon != null) Set(rockLineAb, "m_Icon", ashGiantRock.Icon);

            var sweepingBoulder = f.Feature(T("SweepingBoulder"), "一石二鸟", SweepingBoulderDescription,
                Facts(rockLineAb));
            sweepingBoulder.IsClassFeature = true;
            if (ashGiantRock.Icon != null) Set(sweepingBoulder, "m_Icon", ashGiantRock.Icon);

            var hideSingleRock = new AbilityShowIfCasterHasFact
            {
                name = "WarHulkHideSingleRock",
                Not = true
            };
            Set(hideSingleRock, "m_UnitFact", Ref<BlueprintUnitFactReference>(sweepingBoulder));
            rockSingleAb.ComponentsArray = (rockSingleAb.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                .Concat(new BlueprintComponent[] { hideSingleRock })
                .ToArray();

            var rockFullLineDeliver = new WarHulkRockLineDeliver
            {
                name = "WarHulkRockThrowFullLine",
                Type = AbilityProjectileType.Line,
                IsFullAttack = true
            };
            Set(rockFullLineDeliver, "m_Projectiles", new[] { Ref<BlueprintProjectileReference>(lineProjectile) });
            Set(rockFullLineDeliver, "m_Length", new Feet(50));
            Set(rockFullLineDeliver, "m_LineWidth", new Feet(5));

            var rockFullLineAb = f.Ability(T("MassiveSweepingBoulderAbility"), "一石四鸟", MassiveSweepingBoulderDescription,
                AbilityType.Extraordinary, UnitCommand.CommandType.Standard, AbilityRange.Custom,
                rockFullLineDeliver);
            rockFullLineAb.CustomRange = new Feet(50);
            rockFullLineAb.CanTargetEnemies = true;
            rockFullLineAb.CanTargetFriends = false;
            rockFullLineAb.CanTargetSelf = false;
            rockFullLineAb.CanTargetPoint = true;
            rockFullLineAb.NeedEquipWeapons = false;
            rockFullLineAb.SpellResistance = false;
            Set(rockFullLineAb, "m_IsFullRoundAction", true);
            Set(rockFullLineAb, "ShouldTurnToTarget", true);
            SetEnum(rockFullLineAb, "Animation", "Thrown");
            if (ashGiantRock.Icon != null) Set(rockFullLineAb, "m_Icon", ashGiantRock.Icon);

            var massiveSweepingBoulder = f.Feature(T("MassiveSweepingBoulder"), "一石四鸟", MassiveSweepingBoulderDescription,
                Facts(rockFullLineAb));
            massiveSweepingBoulder.IsClassFeature = true;
            if (ashGiantRock.Icon != null) Set(massiveSweepingBoulder, "m_Icon", ashGiantRock.Icon);

            // Level Entries (1..10)
            var entries = Enumerable.Range(1, 10).Select(level =>
            {
                var list = new List<BlueprintFeatureBase> { abilityBoost };
                if (level == 1) list.Add(noTimeToThink);
                if (level == 2) list.Add(mightyRockThrowing);
                if (level == 3) list.Add(GreatSwingFeature);
                if (level == 4) list.Add(toughnessFeat);
                if (level == 5) { list.Add(AspectOfWarFeature); list.Add(sweepingBoulder); list.Add(fighterFeatSelection); }
                if (level == 6) list.Add(MightySwingFeature);
                if (level == 7) list.Add(fighterFeatSelection);
                if (level == 8) list.Add(massiveSweepingBoulder);
                if (level == 10) { list.Add(AspectOfWarFeature); list.Add(MassiveSwingFeature); list.Add(awesomeBlowFeature); }
                return Entry(level, list.ToArray());
            }).ToArray();

            var uiGroupRocks = new UIGroup();
            uiGroupRocks.Features.Add(mightyRockThrowing);
            uiGroupRocks.Features.Add(sweepingBoulder);
            uiGroupRocks.Features.Add(massiveSweepingBoulder);

            var uiGroupSwings = new UIGroup();
            uiGroupSwings.Features.Add(GreatSwingFeature);
            uiGroupSwings.Features.Add(MightySwingFeature);
            uiGroupSwings.Features.Add(MassiveSwingFeature);

            var progression = f.Add(new BlueprintProgression
            {
                Ranks = 1,
                LevelEntries = entries,
                UIGroups = new[] { uiGroupRocks, uiGroupSwings }
            }, T("Progression"), "", "");
            Set(progression, "m_Classes", new[] { new BlueprintProgression.ClassWithLevel { m_Class = Ref<BlueprintCharacterClassReference>(Class) } });
            Set(progression, "m_UIDeterminatorsGroup", new BlueprintFeatureBaseReference[]
            {
                Ref<BlueprintFeatureBaseReference>(noTimeToThink)
            });
            Set(Class, "m_Progression", Ref<BlueprintProgressionReference>(progression));

            var assets = f.Assets.Values.ToArray();
            foreach (var bp in assets) PsychicRepairComponents.UniqueNames(bp);
            f.Enable();
            var existing = assets.Select(bp => cache.Load(bp.AssetGuid)).ToArray();
            for (int i = 0; i < assets.Length; i++)
                if (existing[i] != null && existing[i].GetType() != assets[i].GetType())
                    throw new InvalidOperationException("War Hulk GUID belongs to unexpected content: " + assets[i].AssetGuid);
            if (existing.Any(bp => bp != null) && existing.Any(bp => bp == null))
                throw new InvalidOperationException("War Hulk registration is only partially present.");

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
                foreach (var bp in added) cache.RemoveCachedBlueprint(bp.AssetGuid);
                Set(root.Progression, "m_CharacterClasses", previousClasses);
                throw;
            }
        }

        internal static int AspectOfWarSizeDelta(UnitDescriptor unit)
        {
            if (unit == null || AspectOfWarFeature == null) return 0;
            var fact = unit.Progression?.Features?.GetFact(AspectOfWarFeature);
            return fact != null ? Math.Max(0, fact.GetRank()) : 0;
        }

        internal static void RefreshSize(UnitDescriptor unit)
        {
            if (unit == null) return;
            var part = unit.Get<UnitPartSizeModifier>();
            if (part != null)
            {
                AccessTools.Method(typeof(UnitPartSizeModifier), "UpdateSize")?.Invoke(part, null);
            }
            else
            {
                int delta = AspectOfWarSizeDelta(unit);
                unit.State.Size = delta > 0 ? unit.OriginalSize.Shift(delta, Size.Fine, Size.Colossal) : unit.OriginalSize;
            }
        }

        [HarmonyPatch(typeof(UnitPartSizeModifier), "UpdateSize")]
        private static class SizeStackingPatch
        {
            private static void Postfix(UnitPartSizeModifier __instance)
            {
                var owner = __instance?.Owner;
                if (owner == null) return;
                int delta = AspectOfWarSizeDelta(owner);
                if (delta <= 0) return;
                var shifted = owner.State.Size.Shift(delta, Size.Fine, Size.Colossal);
                if (owner.State.Size != shifted)
                    owner.State.Size = shifted;
            }
        }

        [HarmonyPatch(typeof(ModifiableValueHitPoints), "UpdateInternalModifiers")]
        private static class AspectHitPointsPatch
        {
            private static void Postfix(ModifiableValueHitPoints __instance)
            {
                var owner = __instance?.Owner;
                if (owner == null || AspectOfWarFeature == null) return;

                var fact = owner.Progression?.Features?.GetFact(AspectOfWarFeature);
                var sourceComp = fact?.Components.FirstOrDefault(c => c.SourceBlueprintComponent is WarHulkAspectSizeComponent);
                if (sourceComp != null)
                {
                    __instance.RemoveModifiersFrom(sourceComp);
                }

                int ranks = fact != null ? Math.Max(0, fact.GetRank()) : 0;
                if (ranks <= 0 || sourceComp == null) return;

                int conBonus = Math.Max(0, owner.Stats.Constitution.Bonus);
                int hd = Math.Max(0, owner.Progression.CharacterLevel);
                int bonusHp = ranks * 2 * conBonus * hd;
                if (bonusHp > 0)
                {
                    __instance.AddModifier(bonusHp, sourceComp, ModifierDescriptor.UntypedStackable);
                }
            }
        }

        private sealed class ScaledProjectileViewState
        {
            public Vector3 OriginalLocalScale;
            public (ParticleSystem Ps, ParticleSystemScalingMode Mode)[] ParticleModes;
            public (CompositeTrailRenderer Trail, float Width)[] TrailWidths;
            public (Light Light, float Range)[] LightRanges;
        }

        private static readonly Dictionary<int, ScaledProjectileViewState> s_ScaledProjectileViews =
            new Dictionary<int, ScaledProjectileViewState>();

        internal static float GetRockLineWidthFeet(Size size)
            => 5f + Math.Max(0, (int)size - (int)Size.Large) * 5f;

        internal static float GetRockLineWidthMeters(UnitDescriptor unit)
            => GetRockLineWidthFeet(unit?.State?.Size ?? Size.Medium).Feet().Meters;

        internal static float GetRockVisualScale(UnitDescriptor unit)
            => GetRockLineWidthFeet(unit?.State?.Size ?? Size.Medium) / 5f;

        internal static void ApplyRockProjectileScale(Projectile proj, UnitEntityData caster)
        {
            if (proj?.View == null || caster?.Descriptor == null) return;
            float scale = GetRockVisualScale(caster.Descriptor);
            if (scale <= 1.001f) return;

            var view = proj.View;
            int id = view.GetInstanceID();
            if (!s_ScaledProjectileViews.TryGetValue(id, out var state))
            {
                var particles = view.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
                var trails = view.GetComponentsInChildren<CompositeTrailRenderer>(includeInactive: true);
                var lights = view.GetComponentsInChildren<Light>(includeInactive: true);
                state = new ScaledProjectileViewState
                {
                    OriginalLocalScale = view.transform.localScale,
                    ParticleModes = particles.Select(ps => (ps, ps.main.scalingMode)).ToArray(),
                    TrailWidths = trails.Select(tr => (tr, tr.Width)).ToArray(),
                    LightRanges = lights.Select(l => (l, l.range)).ToArray()
                };
                s_ScaledProjectileViews[id] = state;
            }

            view.transform.localScale = state.OriginalLocalScale * scale;

            foreach (var entry in state.ParticleModes)
            {
                if (entry.Ps == null) continue;
                var main = entry.Ps.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                entry.Ps.Clear(withChildren: false);
                entry.Ps.Simulate(0f, withChildren: false, restart: true);
                entry.Ps.Play(withChildren: false);
            }

            foreach (var entry in state.TrailWidths)
            {
                if (entry.Trail != null)
                    entry.Trail.Width = entry.Width * scale;
            }

            foreach (var entry in state.LightRanges)
            {
                if (entry.Light != null)
                    entry.Light.range = entry.Range * scale;
            }
        }

        [HarmonyPatch(typeof(GameObjectsPool), nameof(GameObjectsPool.Release))]
        private static class RockProjectilePoolReleasePatch
        {
            private static void Prefix(GameObject instance)
            {
                if (instance == null) return;
                int id = instance.GetInstanceID();
                if (s_ScaledProjectileViews.TryGetValue(id, out var state))
                {
                    instance.transform.localScale = state.OriginalLocalScale;
                    if (state.ParticleModes != null)
                    {
                        foreach (var entry in state.ParticleModes)
                        {
                            if (entry.Ps == null) continue;
                            var main = entry.Ps.main;
                            main.scalingMode = entry.Mode;
                        }
                    }
                    if (state.TrailWidths != null)
                    {
                        foreach (var entry in state.TrailWidths)
                        {
                            if (entry.Trail != null)
                                entry.Trail.Width = entry.Width;
                        }
                    }
                    if (state.LightRanges != null)
                    {
                        foreach (var entry in state.LightRanges)
                        {
                            if (entry.Light != null)
                                entry.Light.range = entry.Range;
                        }
                    }
                    s_ScaledProjectileViews.Remove(id);
                }
            }
        }

        [HarmonyPatch(typeof(Kingmaker.UI.AbilityTarget.AbilityLineRange), "SetFirstSpecs")]
        private static class RockLineRangeWidthPatch
        {
            private static void Postfix(Kingmaker.UI.AbilityTarget.AbilityLineRange __instance, AbilityData ___Ability)
            {
                if (__instance?.Range == null || ___Ability == null) return;
                if (___Ability.Blueprint?.GetComponent<WarHulkRockLineDeliver>() == null) return;
                float widthMeters = GetRockLineWidthMeters(___Ability.Caster);
                var t = __instance.Range.transform;
                t.localScale = new Vector3(widthMeters, t.localScale.y, t.localScale.z);
            }
        }

        internal static ItemEntityWeapon CreateRockWeaponEntity(UnitEntityData unit)
        {
            var weapon = RockWeapon.CreateEntity<ItemEntityWeapon>();
            if (unit != null)
                Set(weapon, "m_WielderRef", new EntityRef<UnitEntityData>(unit));
            return weapon;
        }

        internal static bool IsIntWisChaSkill(StatType statType) =>
            statType == StatType.SkillKnowledgeArcana ||
            statType == StatType.SkillKnowledgeWorld ||
            statType == StatType.SkillLoreNature ||
            statType == StatType.SkillLoreReligion ||
            statType == StatType.SkillPerception ||
            statType == StatType.SkillUseMagicDevice ||
            statType == StatType.SkillPersuasion;
    }

    internal enum RockThrowMode
    {
        Single,
        LineSingle,
        LineFullAttack
    }

    [TypeId("d4a81f329b7c4e0a91b2000100000001")]
    public sealed class WarHulkNoTimeToThinkComponent : UnitFactComponentDelegate,
        IInitiatorRulebookHandler<RuleSkillCheck>
    {
        public void OnEventAboutToTrigger(RuleSkillCheck evt)
        {
            if (evt == null || Owner == null) return;
            if (!WarHulk.IsIntWisChaSkill(evt.StatType)) return;
            if (evt.StatType == StatType.CheckIntimidate) return;

            var skill = Owner.Stats.GetStat(evt.StatType) as ModifiableValueSkill;
            if (skill == null) return;

            int ranks = skill.BaseValue;
            int classBonus = (skill.ClassSkill && ranks > 0) ? 3 : 0;
            int penalty = ranks + classBonus;
            if (penalty > 0)
                evt.Bonus.AddModifier(-penalty, Runtime, ModifierDescriptor.UntypedStackable);
        }

        public void OnEventDidTrigger(RuleSkillCheck evt) { }
    }

    [TypeId("d4a81f329b7c4e0a91b2000100000002")]
    public sealed class WarHulkAspectSizeComponent : UnitFactComponentDelegate,
        IOwnerGainLevelHandler,
        IInitiatorRulebookHandler<RuleSkillCheck>
    {
        protected override void OnActivate()
        {
            WarHulk.RefreshSize(Owner);
            Owner?.Stats?.HitPoints?.UpdateValue();
        }

        protected override void OnDeactivate()
        {
            WarHulk.RefreshSize(Owner);
            Owner?.Stats?.HitPoints?.UpdateValue();
        }

        protected override void OnPostLoad()
        {
            WarHulk.RefreshSize(Owner);
            Owner?.Stats?.HitPoints?.UpdateValue();
        }

        public void HandleUnitGainLevel()
        {
            WarHulk.RefreshSize(Owner);
            Owner?.Stats?.HitPoints?.UpdateValue();
        }

        public void OnEventAboutToTrigger(RuleSkillCheck evt)
        {
            if (evt == null || Owner == null) return;
            if (evt.StatType != StatType.CheckIntimidate) return;
            int sizeBonus = ((int)Owner.State.Size - (int)Size.Medium) * 4;
            if (sizeBonus > 0)
                evt.Bonus.AddModifier(sizeBonus, Runtime, ModifierDescriptor.UntypedStackable);
        }

        public void OnEventDidTrigger(RuleSkillCheck evt) { }
    }

    [TypeId("d4a81f329b7c4e0a91b2000100000003")]
    public sealed class WarHulkSwingComponent : UnitFactComponentDelegate,
        IInitiatorRulebookHandler<RuleAttackWithWeapon>,
        IInitiatorRulebookHandler<RuleCombatManeuver>
    {
        [ThreadStatic]
        private static bool s_InSwing;

        public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }

        public void OnEventDidTrigger(RuleAttackWithWeapon evt)
        {
            if (s_InSwing || evt == null || Owner == null) return;
            if (evt.AttackRoll == null || !evt.AttackRoll.IsHit) return;
            if (evt.Weapon == null || evt.Weapon.Blueprint.IsRanged) return;

            var caster = Owner;
            bool allow = false;
            if (evt.IsAttackOfOpportunity)
            {
                allow = WarHulk.MightySwingFeature != null && Owner.Descriptor.HasFact(WarHulk.MightySwingFeature);
            }
            else if (evt.IsFullAttack)
            {
                allow = WarHulk.MassiveSwingFeature != null && Owner.Descriptor.HasFact(WarHulk.MassiveSwingFeature);
            }
            else
            {
                var currentCmd = caster.Commands?.Standard;
                bool isStandardAction = currentCmd == null || currentCmd.Type == UnitCommand.CommandType.Standard;
                allow = isStandardAction && !evt.ExtraAttack && !evt.IsRend;
            }

            if (allow)
                TriggerSwing(caster, evt.Target);
        }

        public void OnEventAboutToTrigger(RuleCombatManeuver evt) { }

        public void OnEventDidTrigger(RuleCombatManeuver evt)
        {
            if (s_InSwing || evt == null || Owner == null || !evt.Success) return;
            if (evt.Type != CombatManeuver.Trip && evt.Type != CombatManeuver.BullRush &&
                evt.Type != CombatManeuver.Disarm && evt.Type != CombatManeuver.SunderArmor &&
                evt.Type != CombatManeuver.DirtyTrickBlind && evt.Type != CombatManeuver.DirtyTrickEntangle &&
                evt.Type != CombatManeuver.DirtyTrickSickened)
                return;

            var caster = Owner;
            var currentCmd = caster.Commands?.Standard;
            if (currentCmd != null && currentCmd.Type != UnitCommand.CommandType.Standard) return;

            TriggerSwing(caster, evt.Target);
        }

        private static void TriggerSwing(UnitEntityData caster, UnitEntityData initialTarget)
        {
            var threatHand = caster.GetThreatHandMelee();
            if (threatHand?.MaybeWeapon == null) return;

            bool isGreater = WarHulk.GreatCleaveFeature != null && caster.Descriptor.HasFact(WarHulk.GreatCleaveFeature);
            var candidates = new List<UnitEntityData>();
            foreach (var info in caster.Memory.Enemies)
            {
                var u = info.Unit;
                if (u == null || u == initialTarget || u.View == null) continue;
                if (u.Descriptor.State.IsDead || !u.Descriptor.State.IsConscious || u.Descriptor.State.MarkedForDeath) continue;
                if (caster.IsReach(u, threatHand))
                    candidates.Add(u);
            }
            if (candidates.Count == 0) return;

            var anchor = initialTarget ?? caster;
            candidates.Sort((a, b) => a.SqrDistanceTo(anchor).CompareTo(b.SqrDistanceTo(anchor)));

            s_InSwing = true;
            try
            {
                int maxHits = isGreater ? candidates.Count : 1;
                for (int i = 0; i < maxHits; i++)
                {
                    var target = candidates[i];
                    if (target.Descriptor.State.IsDead) continue;
                    var atk = new RuleAttackWithWeapon(caster, target, threatHand.Weapon, 0)
                    {
                        ExtraAttack = true,
                        IsFullAttack = false,
                        IsFirstAttack = false,
                        SkipAnimation = true
                    };
                    Rulebook.Trigger(atk);
                    if (!isGreater) break;
                }
            }
            finally
            {
                s_InSwing = false;
            }
        }
    }

    [TypeId("d4a81f329b7c4e0a91b2000100000004")]
    public sealed class WarHulkRockThrowLogic : AbilityCustomLogic
    {
        internal RockThrowMode Mode;
        public BlueprintProjectileReference Projectile;

        public override bool IsEngageUnit => false;

        public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper target)
        {
            var caster = context.MaybeCaster;
            var projBp = Projectile?.Get() ?? WarHulk.RockProjectile;
            var unit = target.Unit;
            if (caster == null || projBp == null || unit == null) yield break;

            var weapon = WarHulk.CreateRockWeaponEntity(caster);
            var proj = Game.Instance.ProjectileController.Launch(caster, unit, projBp);
            proj.MaxRange = 50.Feet().Meters;
            proj.IsFirstProjectile = true;
            WarHulk.ApplyRockProjectileScale(proj, caster);

            while (!proj.IsHit && !proj.Cleared)
                yield return null;

            if (!proj.Cleared && !unit.Descriptor.State.IsDead)
            {
                var atk = new RuleAttackWithWeapon(caster, unit, weapon, 0)
                {
                    IsFirstAttack = true,
                    SkipAnimation = true
                };
                atk.WeaponStats.OverrideDamageBonusStat(StatType.Strength);
                atk.WeaponStats.OverrideDamageBonusStatMultiplier(1f);
                context.TriggerRule(atk);
                yield return new AbilityDeliveryTarget(unit) { AttackRoll = atk.AttackRoll, Projectile = proj };
            }
        }

        public override void Cleanup(AbilityExecutionContext context) { }
    }

    [TypeId("d4a81f329b7c4e0a91b2000100000005")]
    public sealed class WarHulkRockLineDeliver : AbilityDeliverProjectile
    {
        private static readonly System.Reflection.FieldInfo PassedDistanceField =
            AccessTools.Field(typeof(Projectile), "PassedDistance");

        public bool IsFullAttack;

        public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper target)
        {
            var caster = context.MaybeCaster;
            var projBp = Projectiles.Length > 0 ? Projectiles[0] : WarHulk.RockProjectile;
            if (caster == null || projBp == null) yield break;

            var weapon = WarHulk.CreateRockWeaponEntity(caster);

            Vector3 castPos = caster.EyePosition;
            Vector3 targetPos = target.IsUnit ? target.Unit.Position : target.Point;
            Vector2 dir2d = (targetPos - castPos).To2D().normalized;
            if (dir2d.sqrMagnitude < 0.0001f)
                dir2d = caster.OrientationDirection.To2D().normalized;

            float rangeMeters = Length.Meters > 0f ? Length.Meters : 50.Feet().Meters;
            float halfWidth = WarHulk.GetRockLineWidthMeters(caster.Descriptor) * 0.5f;
            Vector3 startPos = castPos + dir2d.To3D() * caster.Corpulence;
            Vector2 start2d = startPos.To2D();
            Vector3 endPoint = startPos + dir2d.To3D() * rangeMeters;
            var endTarget = new TargetWrapper(endPoint, target.Orientation);

            int attackCount = 1;
            int penalizedCount = 0;
            if (IsFullAttack)
            {
                var countRule = new RuleCalculateAttacksCount(caster)
                {
                    ForcePrimaryAttackWeapon = new RuleCalculateAttacksCount.WeaponData
                    {
                        IsPrimaryHand = true,
                        Weapon = weapon
                    }
                };
                context.TriggerRule(countRule);
                int bab = caster.Stats.BaseAttackBonus;
                int babAttacks = 1 + Math.Max(0, bab / 5 - (bab % 5 == 0 ? 1 : 0));
                int haste = countRule.Result.PrimaryHand.HasteAttacks;
                attackCount = Math.Max(1, babAttacks + haste);
                penalizedCount = Math.Max(0, babAttacks - 1);
            }

            var startTime = Game.Instance.TimeController.GameTime;
            var processes = new List<IEnumerator<AbilityDeliveryTarget>>(attackCount);
            for (int iter = 0; iter < attackCount; iter++)
            {
                int penalty = 0;
                if (IsFullAttack && iter > 0)
                {
                    int hasteCount = attackCount - (1 + penalizedCount);
                    if (iter > hasteCount)
                        penalty = 5 * (iter - hasteCount);
                }
                processes.Add(DeliverSingleLineProjectile(
                    context, caster, weapon, projBp, startPos, start2d, dir2d, endTarget,
                    rangeMeters, halfWidth, startTime, iter, attackCount, penalty));
            }

            while (processes.Count > 0)
            {
                for (int i = 0; i < processes.Count; i++)
                {
                    var p = processes[i];
                    if (p == null) continue;
                    bool hasNext;
                    while ((hasNext = p.MoveNext()) && p.Current != null)
                        yield return p.Current;
                    if (!hasNext)
                        processes[i] = null;
                }
                processes.RemoveAll(p => p == null);
                yield return null;
            }
        }

        private IEnumerator<AbilityDeliveryTarget> DeliverSingleLineProjectile(
            AbilityExecutionContext context,
            UnitEntityData caster,
            ItemEntityWeapon weapon,
            BlueprintProjectile projBp,
            Vector3 startPos,
            Vector2 start2d,
            Vector2 dir2d,
            TargetWrapper endTarget,
            float rangeMeters,
            float halfWidth,
            TimeSpan startTime,
            int iter,
            int attackCount,
            int penalty)
        {
            const float delayBetweenRocks = 0.2f;
            var delay = TimeSpan.FromSeconds(delayBetweenRocks * iter);
            while (Game.Instance.TimeController.GameTime - startTime < delay)
                yield return null;

            var proj = Game.Instance.ProjectileController.Launch(new TargetWrapper(startPos), endTarget, projBp);
            proj.MaxRange = rangeMeters;
            if (iter == 0)
                proj.IsFirstProjectile = true;
            WarHulk.ApplyRockProjectileScale(proj, caster);

            var hitUnits = new HashSet<UnitEntityData>();
            do
            {
                yield return null;
                if (proj.Cleared)
                    break;

                float rawPassed = PassedDistanceField != null ? (float)PassedDistanceField.GetValue(proj) : rangeMeters;
                float passed = Math.Min(rangeMeters, rawPassed);
                Vector2 segEnd = start2d + dir2d * passed;
                foreach (var u in Game.Instance.State.Units)
                {
                    if (u == null || u == caster || u.View == null) continue;
                    if (u.Descriptor.State.IsDead || !u.Descriptor.State.IsConscious) continue;
                    if (!caster.IsEnemy(u)) continue;
                    if (hitUnits.Contains(u)) continue;

                    float radius = halfWidth + u.View.Corpulence;
                    if (SqrDistancePointSegment2D(start2d, segEnd, u.Position.To2D()) <= radius * radius)
                    {
                        hitUnits.Add(u);
                        var atk = new RuleAttackWithWeapon(caster, u, weapon, penalty)
                        {
                            IsFirstAttack = iter == 0,
                            IsFullAttack = IsFullAttack,
                            AttackNumber = iter,
                            AttacksCount = attackCount,
                            SkipAnimation = true
                        };
                        atk.WeaponStats.OverrideDamageBonusStat(StatType.Strength);
                        atk.WeaponStats.OverrideDamageBonusStatMultiplier(1f);
                        context.TriggerRule(atk);
                        yield return new AbilityDeliveryTarget(u) { AttackRoll = atk.AttackRoll, Projectile = proj };
                    }
                }
            }
            while (!proj.IsHit);
        }

        public override bool WouldTargetUnit(AbilityData ability, Vector3 targetPos, UnitEntityData unit, AbilityParams cachedParams = null)
        {
            var caster = ability?.Caster?.Unit;
            if (caster == null || unit == null || unit == caster) return false;
            if (unit.Descriptor.State.IsDead || !unit.Descriptor.State.IsConscious) return false;
            if (!caster.IsEnemy(unit)) return false;

            Vector2 dir2d = (targetPos - caster.Position).To2D().normalized;
            if (dir2d.sqrMagnitude < 0.0001f)
                dir2d = caster.OrientationDirection.To2D().normalized;

            float rangeMeters = Length.Meters > 0f ? Length.Meters : 50.Feet().Meters;
            float halfWidth = WarHulk.GetRockLineWidthMeters(caster.Descriptor) * 0.5f;
            Vector2 start2d = caster.Position.To2D() + dir2d * caster.Corpulence;
            Vector2 end2d = start2d + dir2d * rangeMeters;
            float radius = halfWidth + unit.Corpulence;
            return SqrDistancePointSegment2D(start2d, end2d, unit.Position.To2D()) <= radius * radius;
        }

        private static float SqrDistancePointSegment2D(Vector2 a, Vector2 b, Vector2 p)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.000001f)
                return (p - a).sqrMagnitude;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            Vector2 proj = a + ab * t;
            return (p - proj).sqrMagnitude;
        }
    }

    [TypeId("d4a81f329b7c4e0a91b2000100000006")]
    public sealed class WarHulkAwesomeBlowComponent : UnitFactComponentDelegate,
        IInitiatorRulebookHandler<RuleAttackWithWeapon>
    {
        [ThreadStatic]
        private static bool s_InAwesomeBlow;

        [ThreadStatic]
        private static bool s_SuppressNativeApplyManeuver;

        [HarmonyPatch(typeof(RuleCombatManeuver), "ApplyManeuver")]
        private static class SuppressNativeAwesomeBlowPatch
        {
            private static bool Prefix() => !s_SuppressNativeApplyManeuver;
        }

        public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }

        public void OnEventDidTrigger(RuleAttackWithWeapon evt)
        {
            if (s_InAwesomeBlow || evt == null || Owner == null) return;
            if (evt.AttackRoll == null || !evt.AttackRoll.IsHit) return;
            if (evt.Target == null || evt.Target == Owner) return;
            if (evt.Weapon == null) return;

            bool isMelee = !evt.Weapon.Blueprint.IsRanged;
            bool isRock = WarHulk.RockWeapon != null && evt.Weapon.Blueprint == WarHulk.RockWeapon;
            if (!isMelee && !isRock) return;

            if ((int)evt.Target.Descriptor.State.Size >= (int)Owner.State.Size) return;

            s_InAwesomeBlow = true;
            try
            {
                var visited = new HashSet<UnitEntityData>();
                ExecuteAwesomeBlowPrimary(Owner, evt.Target, evt.AttackRoll.AttackBonusRule, visited);
            }
            finally
            {
                s_InAwesomeBlow = false;
            }
        }

        private static bool TriggerAwesomeBlowManeuver(
            UnitEntityData warHulk,
            UnitEntityData target,
            RuleCalculateAttackBonus attackRule)
        {
            var maneuver = new RuleCombatManeuver(warHulk, target, CombatManeuver.AwesomeBlow, attackRule);
            s_SuppressNativeApplyManeuver = true;
            try
            {
                return Rulebook.Trigger(maneuver).Success;
            }
            finally
            {
                s_SuppressNativeApplyManeuver = false;
            }
        }

        private static void ApplyAwesomeBlowDamageAndProne(UnitEntityData warHulk, UnitEntityData target, int damageAmount)
        {
            if (damageAmount > 0)
            {
                var dmg = new PhysicalDamage(new ModifiableDiceFormula(DiceFormula.Zero), damageAmount, PhysicalDamageForm.Bludgeoning);
                Rulebook.Trigger(new RuleDealDamage(warHulk, target, new DamageBundle(dmg)));
            }

            if (target.CanBeKnockedOff())
            {
                target.Descriptor.State.Prone.ShouldBeActive = true;
                EventBus.RaiseEvent<IKnockOffHandler>(h => h.HandleKnockOff(warHulk, target));
            }
        }

        private static void ExecuteAwesomeBlowPrimary(
            UnitEntityData warHulk,
            UnitEntityData target,
            RuleCalculateAttackBonus attackRule,
            HashSet<UnitEntityData> visited)
        {
            if (warHulk == null || target == null) return;
            if (!visited.Add(target)) return;
            if (target.Descriptor.State.IsDead || !target.Descriptor.State.IsConscious || target.Descriptor.State.MarkedForDeath) return;

            int sizeDiff = (int)warHulk.Descriptor.State.Size - (int)target.Descriptor.State.Size;
            if (sizeDiff <= 0) return;

            if (!TriggerAwesomeBlowManeuver(warHulk, target, attackRule)) return;

            int fullDamage = Math.Max(0, warHulk.Stats.Strength.Bonus);
            ApplyAwesomeBlowDamageAndProne(warHulk, target, fullDamage);

            Vector2 dir2d = (target.Position - warHulk.Position).To2D().normalized;
            if (dir2d.sqrMagnitude < 0.0001f)
                dir2d = warHulk.OrientationDirection.To2D().normalized;
            if (dir2d.sqrMagnitude < 0.0001f)
                dir2d = Vector2.right;

            float initialMeters = (sizeDiff * 5).Feet().Meters;
            SimulateFlightAndCollisions(warHulk, target, dir2d, initialMeters, visited);
        }

        private static void SimulateFlightAndCollisions(
            UnitEntityData warHulk,
            UnitEntityData flyer,
            Vector2 dir2d,
            float budgetMeters,
            HashSet<UnitEntityData> visited)
        {
            if (warHulk == null || flyer == null || budgetMeters <= 0.05f) return;

            Vector2 start2d = flyer.Position.To2D();
            float flyerCorpulence = flyer.View != null ? flyer.View.Corpulence : 0.5f;
            float fiveFeetMeters = 5.Feet().Meters;
            int halfDamage = Math.Max(0, warHulk.Stats.Strength.Bonus) / 2;

            var candidates = new List<(UnitEntityData Unit, float ProjDist, float HitRadius)>();
            foreach (var other in Game.Instance.State.Units)
            {
                if (other == null || other == warHulk || other == flyer || other.View == null) continue;
                if (visited.Contains(other)) continue;
                if (other.Descriptor.State.IsDead || !other.Descriptor.State.IsConscious || other.Descriptor.State.MarkedForDeath) continue;
                if (!warHulk.IsEnemy(other)) continue;

                Vector2 otherPos = other.Position.To2D();
                Vector2 rel = otherPos - start2d;
                float projDist = Vector2.Dot(rel, dir2d);
                float hitRadius = flyerCorpulence + other.View.Corpulence;
                if (projDist <= 0f || projDist > budgetMeters + hitRadius) continue;

                float perpSq = (rel - dir2d * projDist).sqrMagnitude;
                if (perpSq <= hitRadius * hitRadius)
                    candidates.Add((other, projDist, hitRadius));
            }

            candidates.Sort((a, b) => a.ProjDist.CompareTo(b.ProjDist));

            float actualPushMeters = budgetMeters;
            bool stopped = false;
            var secondaryFlights = new List<(UnitEntityData Unit, Vector2 Dir, float Distance)>();

            foreach (var c in candidates)
            {
                float impactDist = Math.Max(0f, c.ProjDist - c.HitRadius);
                if (impactDist > budgetMeters)
                    break;

                var other = c.Unit;
                visited.Add(other);

                float remainingAtImpact = Math.Max(0f, budgetMeters - impactDist);
                int diff = (int)flyer.Descriptor.State.Size - (int)other.Descriptor.State.Size;

                if (diff > 0)
                {
                    // Flyer crushes through smaller enemy, losing 5 ft of momentum
                    if (TriggerAwesomeBlowManeuver(warHulk, other, null))
                    {
                        ApplyAwesomeBlowDamageAndProne(warHulk, other, halfDamage);
                        float otherDist = Math.Min((diff * 5).Feet().Meters, remainingAtImpact);
                        if (otherDist >= fiveFeetMeters)
                        {
                            Vector2 impactPoint = start2d + dir2d * impactDist;
                            Vector2 otherDir = (other.Position.To2D() - impactPoint).normalized;
                            if (otherDir.sqrMagnitude < 0.0001f) otherDir = dir2d;
                            secondaryFlights.Add((other, otherDir, otherDist));
                        }
                    }

                    budgetMeters -= fiveFeetMeters;
                    if (budgetMeters <= impactDist)
                    {
                        actualPushMeters = impactDist;
                        stopped = true;
                        break;
                    }
                    actualPushMeters = budgetMeters;
                }
                else if (diff == 0)
                {
                    // Same size: flyer stops, transfers remaining momentum on successful CMB
                    actualPushMeters = impactDist;
                    stopped = true;
                    if (TriggerAwesomeBlowManeuver(warHulk, other, null))
                    {
                        ApplyAwesomeBlowDamageAndProne(warHulk, other, halfDamage);
                        if (remainingAtImpact >= fiveFeetMeters)
                        {
                            Vector2 impactPoint = start2d + dir2d * impactDist;
                            Vector2 otherDir = (other.Position.To2D() - impactPoint).normalized;
                            if (otherDir.sqrMagnitude < 0.0001f) otherDir = dir2d;
                            secondaryFlights.Add((other, otherDir, remainingAtImpact));
                        }
                    }
                    break;
                }
                else if (diff == -1)
                {
                    // Target is 1 size larger: flyer stops; on successful CMB target takes half damage and is knocked prone (no knockback)
                    actualPushMeters = impactDist;
                    stopped = true;
                    if (TriggerAwesomeBlowManeuver(warHulk, other, null))
                    {
                        ApplyAwesomeBlowDamageAndProne(warHulk, other, halfDamage);
                    }
                    break;
                }
                else
                {
                    // Target is 2+ sizes larger: flyer stops and takes half-damage recoil; target is unaffected
                    actualPushMeters = impactDist;
                    stopped = true;
                    if (halfDamage > 0 && !flyer.Descriptor.State.IsDead)
                    {
                        var recoil = new PhysicalDamage(new ModifiableDiceFormula(DiceFormula.Zero), halfDamage, PhysicalDamageForm.Bludgeoning);
                        Rulebook.Trigger(new RuleDealDamage(warHulk, flyer, new DamageBundle(recoil)));
                    }
                    break;
                }
            }

            if (!stopped)
                actualPushMeters = Math.Max(0f, budgetMeters);

            if (actualPushMeters > 0.05f && !flyer.Descriptor.State.IsDead)
                flyer.Ensure<UnitPartForceMove>().Push(dir2d.To3D(), actualPushMeters, provokeAttackOfOpportunity: false);

            foreach (var next in secondaryFlights)
                SimulateFlightAndCollisions(warHulk, next.Unit, next.Dir, next.Distance, visited);
        }
    }
}
