// Enhancement Sphere (附魔魔域) for Spheres of Power:
// - Base ability: Enhance (近距, 标准动作, 专注维持; +1 SP 免专注持续 1 分钟/CL; 敌对目标意志豁免无效)
// - Enhance Equipment: 强化主手武器 / 副手武器 / 盔甲 / 盾牌 (+1 + floor(CL/5) 增强加值, 上限 +5; 不与原有增强加值叠加)
// - Talents: Mass Enhancement, Greater Enhancement, Dual Enhancement, Deep Enhancement,
//            Alter Movement (Speed/Slow), Mental Enhancement (Int/Wis/Cha), Physical Enhancement (Str/Dex/Con)
// - Workbench: Single effect-free base template "Enhance", with Effect1 / Effect2 (Dual) sub-options and toggles
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Designers;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.ResourceLinks;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Kingmaker.ElementsSystem;
using Kingmaker.Visual.Particles;
using Kingmaker.Visual.Particles.FxSpawnSystem;
using Newtonsoft.Json;
using TurnBased.Controllers;
using UnityEngine;
using static CallOfTheWild.Wrath.Prototype.PsychicAssets;

namespace CallOfTheWild.Wrath.Prototype
{
    internal static class SphereEnhancement
    {
        internal const string ModuleName = "Spheres of Power: Enhancement Sphere";
        internal const int CustomSlotsCount = 8;

        // Native icon & enchantment donors
        private const string MagicWeaponGreaterId = "0f92caa35619f234298d95a4b6dda90d";
        private const string MagicalVestmentId = "2d4263d80f5136b4296d6eb43a221d7d";
        private const string ExpeditiousRetreatId = "4f8181e7a7f1d904fbaea64220e83379";
        private const string SlowId = "f492622e473d34747806bdb39356eb89";
        private const string BullsStrengthId = "4c3d08935262b6544ae97599b3a9556d";
        private const string CatsGraceId = "de7a025d48ad5da4991e7d3c682cf69d";
        private const string BearsEnduranceId = "a900628aea19aa74aad0ece0e65d091a";
        private const string FoxsCunningId = "ae4d3ad6a8fda1542acf2e9bbc13d113";
        private const string OwlsWisdomId = "f0455c9295b53904f9e02fc571dd2ce1";
        private const string EaglesSplendorId = "446f7bf201dc1934f96ac0a26e324803";

        private static readonly string[] NativeWeaponPlusIds =
        {
            "d704f90f54f813043a525f304f6c0050", // +1
            "9e9bab3020ec5f64499e007880b37e52", // +2
            "d072b841ba0668846adeb007f623bd6c", // +3
            "6a6a0901d799ceb49b33d4851ff72132", // +4
            "746ee366e50611146821d61e391edf16"  // +5
        };

        private static readonly string[] NativeArmorPlusIds =
        {
            "a9ea95c5e02f9b7468447bc1010fe152", // +1
            "758b77a97640fd747abf149f5bf538d0", // +2
            "9448d3026111d6d49b31fc85e7f3745a", // +3
            "eaeb89df5be2b784c96181552414ae5a", // +4
            "6628f9d77fd07b54c911cd8930c0d531"  // +5
        };

        // Effect option IDs
        internal const string OptEquipMain = "EquipMainHand";
        internal const string OptEquipOff = "EquipOffHand";
        internal const string OptEquipArmor = "EquipArmor";
        internal const string OptEquipShield = "EquipShield";
        internal const string OptMoveFast = "MoveFast";
        internal const string OptMoveSlow = "MoveSlow";
        internal const string OptMentalInt = "MentalInt";
        internal const string OptMentalWis = "MentalWis";
        internal const string OptMentalCha = "MentalCha";
        internal const string OptPhysStr = "PhysicalStr";
        internal const string OptPhysDex = "PhysicalDex";
        internal const string OptPhysCon = "PhysicalCon";

        internal static readonly string[] AllEffectIds =
        {
            OptEquipMain, OptEquipOff, OptEquipArmor, OptEquipShield,
            OptMoveFast, OptMoveSlow,
            OptMentalInt, OptMentalWis, OptMentalCha,
            OptPhysStr, OptPhysDex, OptPhysCon
        };

        // Features
        internal static BlueprintFeature BaseFeature { get; private set; }
        internal static BlueprintFeature MassTalent { get; private set; }
        internal static BlueprintFeature GreaterTalent { get; private set; }
        internal static BlueprintFeature DualTalent { get; private set; }
        internal static BlueprintFeature DeepTalent { get; private set; }
        internal static BlueprintFeature AlterMovementTalent { get; private set; }
        internal static BlueprintFeature MentalTalent { get; private set; }
        internal static BlueprintFeature PhysicalTalent { get; private set; }

        // Abilities
        internal static BlueprintAbility EnhanceParent { get; private set; }
        internal static BlueprintAbility[] CustomSlots { get; private set; }
        internal static BlueprintAbility VariantEquipMain { get; private set; }
        internal static BlueprintAbility VariantEquipOff { get; private set; }
        internal static BlueprintAbility VariantEquipArmor { get; private set; }
        internal static BlueprintAbility VariantEquipShield { get; private set; }
        internal static BlueprintAbility VariantMoveFast { get; private set; }
        internal static BlueprintAbility VariantMoveSlow { get; private set; }
        internal static BlueprintAbility VariantMentalInt { get; private set; }
        internal static BlueprintAbility VariantMentalWis { get; private set; }
        internal static BlueprintAbility VariantMentalCha { get; private set; }
        internal static BlueprintAbility VariantPhysStr { get; private set; }
        internal static BlueprintAbility VariantPhysDex { get; private set; }
        internal static BlueprintAbility VariantPhysCon { get; private set; }

        // Enchantments (+1..+6)
        internal static BlueprintWeaponEnchantment[] WeaponEnchantments { get; private set; }
        internal static BlueprintArmorEnchantment[] ArmorEnchantments { get; private set; }

        // Buffs
        internal static BlueprintBuff EnhanceBuffPrimary { get; private set; }
        internal static BlueprintBuff EnhanceBuffSecondary { get; private set; }
        internal static BlueprintBuff EnhanceBuffDebuff { get; private set; }

        // Icons
        private static Sprite iconWeapon;
        private static Sprite iconArmor;
        private static Sprite iconFast;
        private static Sprite iconSlow;
        private static Sprite iconInt;
        private static Sprite iconWis;
        private static Sprite iconCha;
        private static Sprite iconStr;
        private static Sprite iconDex;
        private static Sprite iconCon;

        // Reused native VFX per EffectId (from icon donor spells)
        internal sealed class EnhanceFxSpec
        {
            internal PrefabLink CastFx;
            internal PrefabLink BuffFx;
        }

        private static readonly Dictionary<string, EnhanceFxSpec> EffectFxMap = new Dictionary<string, EnhanceFxSpec>();

        private const string BaseDesc =
            "你可以将魔法效果施加到生物或者物体上，从而改变他们的属性。\n" +
            "以一个标准动作，你可以使用「结附」影响一个近距（25尺 + 5尺/2CL）内的生物或装备，结附效果随着你维持专注一直存在；" +
            "你可以消耗 1 点魔力点来让效果在无需专注的情形下持续 1 分钟/CL。如果目标是敌人，该生物可以进行一次意志豁免无效你的强化。\n" +
            "当你获得附魔魔域时，你自动获得「强化装备」结附效果：强化一件武器、盔甲或盾牌，使其获得 +1 增强加值（每 5 CL 再 +1，20 级达到 +5，不与装备原有增强加值叠加）。\n" +
            "可在魔域工作台（法术书界面按钮或 P 键）中以「结附」为基础底板组合各结附效果、双重附魔、群体附魔与深度/免专注选项，并登录至法术书（0~10 环）。";

        internal static void Register(BlueprintsCache cache)
        {
            SphereWorkbenchRegistry.RegisterProvider(new EnhancementWorkbenchProvider());

            if (cache.Load(Id("EnhancementSphereFeature")) is BlueprintFeature existingBase)
            {
                BaseFeature = existingBase;
                MassTalent = cache.Load(Id("EnhancementTalentMass")) as BlueprintFeature;
                GreaterTalent = cache.Load(Id("EnhancementTalentGreater")) as BlueprintFeature;
                DualTalent = cache.Load(Id("EnhancementTalentDual")) as BlueprintFeature;
                DeepTalent = cache.Load(Id("EnhancementTalentDeep")) as BlueprintFeature;
                AlterMovementTalent = cache.Load(Id("EnhancementTalentAlterMovement")) as BlueprintFeature;
                MentalTalent = cache.Load(Id("EnhancementTalentMental")) as BlueprintFeature;
                PhysicalTalent = cache.Load(Id("EnhancementTalentPhysical")) as BlueprintFeature;

                EnhanceParent = cache.Load(Id("EnhanceParentAbility")) as BlueprintAbility;
                EnhanceBuffPrimary = cache.Load(Id("EnhanceEffectBuffPrimary")) as BlueprintBuff;
                EnhanceBuffSecondary = cache.Load(Id("EnhanceEffectBuffSecondary")) as BlueprintBuff;
                EnhanceBuffDebuff = cache.Load(Id("EnhanceEffectBuffDebuff")) as BlueprintBuff;

                CustomSlots = new BlueprintAbility[CustomSlotsCount];
                for (int i = 0; i < CustomSlotsCount; i++)
                    CustomSlots[i] = cache.Load(Id("EnhanceCustomSlot" + i)) as BlueprintAbility;

                WeaponEnchantments = new BlueprintWeaponEnchantment[6];
                ArmorEnchantments = new BlueprintArmorEnchantment[6];
                for (int i = 0; i < 5; i++)
                {
                    WeaponEnchantments[i] = cache.Load(BlueprintGuid.Parse(NativeWeaponPlusIds[i])) as BlueprintWeaponEnchantment;
                    ArmorEnchantments[i] = cache.Load(BlueprintGuid.Parse(NativeArmorPlusIds[i])) as BlueprintArmorEnchantment;
                }
                WeaponEnchantments[5] = cache.Load(Id("EnhanceWeaponPlus6")) as BlueprintWeaponEnchantment;
                ArmorEnchantments[5] = cache.Load(Id("EnhanceArmorPlus6")) as BlueprintArmorEnchantment;

                EnsureEffectFxMapLoaded(cache);
                EnsureTalentEntriesRegistered();
                SpheresCore.SyncTalentSelections();
                return;
            }

            var f = new PsychicAssets(cache);
            var magicWeapon = f.Native<BlueprintAbility>(MagicWeaponGreaterId);
            var magicalVestment = f.Native<BlueprintAbility>(MagicalVestmentId);
            var expRetreat = f.Native<BlueprintAbility>(ExpeditiousRetreatId);
            var slow = f.Native<BlueprintAbility>(SlowId);
            var bullsStr = f.Native<BlueprintAbility>(BullsStrengthId);
            var catsGrace = f.Native<BlueprintAbility>(CatsGraceId);
            var bearsEnd = f.Native<BlueprintAbility>(BearsEnduranceId);
            var foxsCun = f.Native<BlueprintAbility>(FoxsCunningId);
            var owlsWis = f.Native<BlueprintAbility>(OwlsWisdomId);
            var eaglesSpl = f.Native<BlueprintAbility>(EaglesSplendorId);

            iconWeapon = magicWeapon.Icon;
            iconArmor = magicalVestment.Icon;
            iconFast = expRetreat.Icon;
            iconSlow = slow.Icon;
            iconStr = bullsStr.Icon;
            iconDex = catsGrace.Icon;
            iconCon = bearsEnd.Icon;
            iconInt = foxsCun.Icon;
            iconWis = owlsWis.Icon;
            iconCha = eaglesSpl.Icon;

            PopulateEffectFxMap(magicWeapon, magicalVestment, expRetreat, slow, bullsStr, catsGrace, bearsEnd, foxsCun, owlsWis, eaglesSpl);

            // 1. Enchantments (+1..+5 native, +6 cloned)
            WeaponEnchantments = new BlueprintWeaponEnchantment[6];
            ArmorEnchantments = new BlueprintArmorEnchantment[6];
            for (int i = 0; i < 5; i++)
            {
                WeaponEnchantments[i] = f.Native<BlueprintWeaponEnchantment>(NativeWeaponPlusIds[i]);
                ArmorEnchantments[i] = f.Native<BlueprintArmorEnchantment>(NativeArmorPlusIds[i]);
            }

            var w6 = f.Clone(WeaponEnchantments[4], "EnhanceWeaponPlus6", "强化武器 +6", "武器获得 +6 增强加值。");
            w6.ComponentsArray = new BlueprintComponent[]
            {
                new WeaponEnhancementBonus { name = "EnhanceWeaponPlus6Comp", EnhancementBonus = 6, Stack = false }
            };
            Set(w6, "m_EnchantmentCost", 6);
            WeaponEnchantments[5] = w6;

            var a6 = f.Clone(ArmorEnchantments[4], "EnhanceArmorPlus6", "强化防具 +6", "盔甲或盾牌获得 +6 增强加值。");
            a6.ComponentsArray = new BlueprintComponent[]
            {
                new ArmorEnhancementBonus { name = "EnhanceArmorPlus6Comp", EnhancementValue = 6 }
            };
            Set(a6, "m_EnchantmentCost", 6);
            ArmorEnchantments[5] = a6;

            // 2. Effect Buffs (Primary, Secondary for Dual, Debuff for Slow)
            EnhanceBuffPrimary = CreateEnhanceBuff(f, "EnhanceEffectBuffPrimary", "结附强化",
                "处于附魔魔域的结附强化效果下。", iconWeapon, isDebuff: false);
            EnhanceBuffSecondary = CreateEnhanceBuff(f, "EnhanceEffectBuffSecondary", "结附强化（双重）",
                "处于附魔魔域的双重附魔第二效果下。", iconWeapon, isDebuff: false);
            EnhanceBuffDebuff = CreateEnhanceBuff(f, "EnhanceEffectBuffDebuff", "结附减速",
                "处于附魔魔域的变速结附（减速）效果下：所有移动速度减半（最低 5 尺），进行五尺快步时须通过灵巧检定对抗施法者 MSD，否则引发借机攻击。", iconSlow, isDebuff: true);

            // 3. Base Feature & Talents
            BaseFeature = f.Feature("EnhancementSphereFeature", "附魔魔域", BaseDesc,
                new EnhancementBaseSpellSyncComponent { name = "EnhancementBaseSpellSync" });
            BaseFeature.IsClassFeature = true;
            BaseFeature.Groups = new[] { FeatureGroup.Feat };

            var reqBase = new PrerequisiteFeature { name = "ReqEnhancementBase", Group = Prerequisite.GroupType.All };
            Set(reqBase, "m_Feature", Ref<BlueprintFeatureReference>(BaseFeature));

            MassTalent = MakeTalent(f, "EnhancementTalentMass", "群体附魔",
                "施放结附时可额外消耗 1 魔力点，额外影响至多 1 个/2 CL（最低 1 个）范围内的同阵营目标，全部获得相同结附效果。",
                reqBase);

            GreaterTalent = MakeTalent(f, "EnhancementTalentGreater", "高等附魔",
                "使用强化装备时，增强加值 +1（最高可达 +6）。且当你消耗魔力点免除专注时，强化装备改为持续 10 分钟/CL（若同时拥有深度附魔，改为持续 1 小时/CL）。",
                reqBase);

            DualTalent = MakeTalent(f, "EnhancementTalentDual", "双重附魔",
                "使用结附时可额外消耗 1 魔力点，同时选择两个不同的结附子选项（可来自同一结附天赋，例如强化肉体同时强化力量与体质，或强化两件装备）。",
                reqBase);

            DeepTalent = MakeTalent(f, "EnhancementTalentDeep", "深度附魔",
                "当你消耗 1 魔力点免除专注时，结附改为持续 10 分钟/CL；当你以专注维持结附时，停止或打断专注后效果额外持续 2 轮；并可选择直接免专注持续 2 轮（不额外消耗魔力点）。",
                reqBase);

            AlterMovementTalent = MakeTalent(f, "EnhancementTalentAlterMovement", "变速结附（结附）",
                "解锁加速与减速两种变速结附：\n" +
                "• 加速：移动速度获得 +10 尺增强加值，灵巧与运动检定获得 +2 增强加值；5 CL 起每次再 +10 尺与 +2，此后每 5 CL 再增加一次（上限 +50 尺 / +10）。\n" +
                "• 减速：目标所有移动速度减半（最低 5 尺），进行五尺快步时会引发借机攻击，除非成功通过一次灵巧检定对抗你的 MSD。",
                reqBase);

            MentalTalent = MakeTalent(f, "EnhancementTalentMental", "强化精神（结附）",
                "解锁智力、感知与魅力结附：令目标选定的一项精神属性获得 +2 增强加值（每 7 CL 额外 +2）。",
                reqBase);

            PhysicalTalent = MakeTalent(f, "EnhancementTalentPhysical", "强化肉体（结附）",
                "解锁力量、敏捷与体质结附：令目标选定的一项肉体属性获得 +2 增强加值（每 7 CL 额外 +2）。",
                reqBase);

            // 4. Parent ability & variants
            var variantsComp = new AbilityVariants { name = "EnhanceAbilityVariants" };
            EnhanceParent = f.Ability("EnhanceParentAbility", "结附", BaseDesc,
                AbilityType.Spell, UnitCommand.CommandType.Standard, AbilityRange.Close,
                variantsComp,
                new SpellComponent { name = "EnhanceParentSpellSchool", School = SpellSchool.Transmutation },
                new SphereAbilityComponent { name = "EnhanceParentSphereComp", SphereId = SphereIds.Enhancement });
            EnhanceParent.CanTargetSelf = true;
            EnhanceParent.CanTargetFriends = true;
            EnhanceParent.CanTargetEnemies = true;
            EnhanceParent.CanTargetPoint = false;
            EnhanceParent.EffectOnAlly = AbilityEffectOnUnit.Helpful;
            EnhanceParent.EffectOnEnemy = AbilityEffectOnUnit.Harmful;
            EnhanceParent.SpellResistance = true;
            EnhanceParent.AvailableMetamagic = SphereDestruction.SphereAvailableMetamagic;
            if (iconWeapon != null) Set(EnhanceParent, "m_Icon", iconWeapon);

            VariantEquipMain = MakeEnhanceVariant(f, "EnhanceVariantEquipMain", "结附：强化主手武器",
                "强化目标主手武器，提供 +1（每 5 CL +1，上限 +5；高等附魔 +1）增强加值。专注维持，不消耗魔力点。",
                iconWeapon, OptEquipMain, null, isCustomSlot: false, slotIndex: -1);
            VariantEquipOff = MakeEnhanceVariant(f, "EnhanceVariantEquipOff", "结附：强化副手武器",
                "强化目标副手武器，提供 +1（每 5 CL +1，上限 +5；高等附魔 +1）增强加值。专注维持，不消耗魔力点。",
                iconWeapon, OptEquipOff, null, isCustomSlot: false, slotIndex: -1);
            VariantEquipArmor = MakeEnhanceVariant(f, "EnhanceVariantEquipArmor", "结附：强化盔甲",
                "强化目标盔甲，提供 +1（每 5 CL +1，上限 +5；高等附魔 +1）增强加值。专注维持，不消耗魔力点。",
                iconArmor, OptEquipArmor, null, isCustomSlot: false, slotIndex: -1);
            VariantEquipShield = MakeEnhanceVariant(f, "EnhanceVariantEquipShield", "结附：强化盾牌",
                "强化目标盾牌，提供 +1（每 5 CL +1，上限 +5；高等附魔 +1）增强加值。专注维持，不消耗魔力点。",
                iconArmor, OptEquipShield, null, isCustomSlot: false, slotIndex: -1);

            VariantMoveFast = MakeEnhanceVariant(f, "EnhanceVariantMoveFast", "结附：变速（加速）",
                "令目标移动速度获得 +10 尺（5 CL 起每 5 CL +10 尺，上限 +50 尺）及灵巧/运动 +2（每 5 CL +2，上限 +10）增强加值。",
                iconFast, OptMoveFast, AlterMovementTalent, isCustomSlot: false, slotIndex: -1);
            VariantMoveSlow = MakeEnhanceVariant(f, "EnhanceVariantMoveSlow", "结附：变速（减速）",
                "令目标移动速度减半（最低 5 尺），进行五尺快步时须通过灵巧检定对抗你的 MSD 否则引发借机攻击。",
                iconSlow, OptMoveSlow, AlterMovementTalent, isCustomSlot: false, slotIndex: -1);

            VariantMentalInt = MakeEnhanceVariant(f, "EnhanceVariantMentalInt", "结附：强化智力",
                "令目标智力获得 +2（每 7 CL 额外 +2）增强加值。",
                iconInt, OptMentalInt, MentalTalent, isCustomSlot: false, slotIndex: -1);
            VariantMentalWis = MakeEnhanceVariant(f, "EnhanceVariantMentalWis", "结附：强化感知",
                "令目标感知获得 +2（每 7 CL 额外 +2）增强加值。",
                iconWis, OptMentalWis, MentalTalent, isCustomSlot: false, slotIndex: -1);
            VariantMentalCha = MakeEnhanceVariant(f, "EnhanceVariantMentalCha", "结附：强化魅力",
                "令目标魅力获得 +2（每 7 CL 额外 +2）增强加值。",
                iconCha, OptMentalCha, MentalTalent, isCustomSlot: false, slotIndex: -1);

            VariantPhysStr = MakeEnhanceVariant(f, "EnhanceVariantPhysStr", "结附：强化力量",
                "令目标力量获得 +2（每 7 CL 额外 +2）增强加值。",
                iconStr, OptPhysStr, PhysicalTalent, isCustomSlot: false, slotIndex: -1);
            VariantPhysDex = MakeEnhanceVariant(f, "EnhanceVariantPhysDex", "结附：强化敏捷",
                "令目标敏捷获得 +2（每 7 CL 额外 +2）增强加值。",
                iconDex, OptPhysDex, PhysicalTalent, isCustomSlot: false, slotIndex: -1);
            VariantPhysCon = MakeEnhanceVariant(f, "EnhanceVariantPhysCon", "结附：强化体质",
                "令目标体质获得 +2（每 7 CL 额外 +2）增强加值。",
                iconCon, OptPhysCon, PhysicalTalent, isCustomSlot: false, slotIndex: -1);

            var allVariants = new[]
            {
                VariantEquipMain, VariantEquipOff, VariantEquipArmor, VariantEquipShield,
                VariantMoveFast, VariantMoveSlow,
                VariantMentalInt, VariantMentalWis, VariantMentalCha,
                VariantPhysStr, VariantPhysDex, VariantPhysCon
            };
            Set(variantsComp, "m_Variants", allVariants.Select(Ref<BlueprintAbilityReference>).ToArray());
            foreach (var v in allVariants)
                Set(v, "m_Parent", Ref<BlueprintAbilityReference>(EnhanceParent));

            // 5. Custom spellbook slots (for Workbench custom Enhance recipes)
            CustomSlots = new BlueprintAbility[CustomSlotsCount];
            for (int i = 0; i < CustomSlotsCount; i++)
            {
                CustomSlots[i] = MakeEnhanceVariant(f, "EnhanceCustomSlot" + i,
                    $"自定义结附 #{i + 1}", BaseDesc, iconWeapon, OptEquipMain, null, isCustomSlot: true, slotIndex: i);
            }

            foreach (var bp in f.Assets.Values)
                PsychicRepairComponents.UniqueNames(bp);
            f.Enable();
            foreach (var bp in f.Assets.Values)
                if (cache.Load(bp.AssetGuid) == null)
                    cache.AddCachedBlueprint(bp.AssetGuid, bp);

            EnsureTalentEntriesRegistered();
            SpheresCore.SyncTalentSelections();
        }

        private static BlueprintBuff CreateEnhanceBuff(PsychicAssets f, string token, string name, string desc, Sprite icon, bool isDebuff)
        {
            var buff = f.Buff(token, name, desc, new SphereEnhancementBuffComponent { name = token + "Comp" });
            buff.Stacking = StackingType.Stack;
            Set(buff, "m_Flags", Enum.ToObject(
                typeof(BlueprintBuff).GetNestedType("Flags", BindingFlags.NonPublic),
                isDebuff ? 0x40 : 0)); // Harmful for debuff
            if (icon != null) Set(buff, "m_Icon", icon);
            return buff;
        }

        private static BlueprintFeature MakeTalent(PsychicAssets f, string token, string name, string desc, Prerequisite req)
        {
            var feat = f.Feature(token, name, desc, CopyData(req));
            feat.IsClassFeature = true;
            feat.Groups = new[] { FeatureGroup.Feat };
            return feat;
        }

        private static BlueprintAbility MakeEnhanceVariant(
            PsychicAssets f,
            string token,
            string name,
            string desc,
            Sprite icon,
            string effectId,
            BlueprintFeature requiredFeature,
            bool isCustomSlot,
            int slotIndex)
        {
            var resLogic = new SpheresEnhancementResourceLogic { name = token + "ResLogic", FallbackEffectId = effectId };
            Set(resLogic, "m_RequiredResource", Ref<BlueprintAbilityResourceReference>(SpheresCore.SpellPoolResource));
            Set(resLogic, "m_IsSpendResource", true);

            var comps = new List<BlueprintComponent>
            {
                new SpellComponent { name = token + "SpellSchool", School = SpellSchool.Transmutation },
                new SphereAbilityComponent
                {
                    name = token + "SphereComp",
                    SphereId = SphereIds.Enhancement,
                    IsDestructiveBlast = false,
                    IsCustomRegisteredSlot = isCustomSlot,
                    SlotShapeId = "Enhance",
                    SlotIndex = slotIndex
                },
                resLogic,
                Run(new ContextActionSphereEnhance { name = token + "Action", FallbackEffectId = effectId })
            };

            if (!isCustomSlot && requiredFeature != null)
            {
                comps.Add(new EnhancementOptionVisibility
                {
                    name = token + "Visibility",
                    RequiredFeature = Ref<BlueprintFeatureReference>(requiredFeature)
                });
            }

            var ab = f.Ability(token, name, desc, AbilityType.Spell, UnitCommand.CommandType.Standard, AbilityRange.Close, comps.ToArray());
            ab.CanTargetSelf = true;
            ab.CanTargetFriends = true;
            ab.CanTargetEnemies = true;
            ab.CanTargetPoint = false;
            ab.EffectOnAlly = AbilityEffectOnUnit.Helpful;
            ab.EffectOnEnemy = AbilityEffectOnUnit.Harmful;
            ab.SpellResistance = true;
            ab.AvailableMetamagic = SphereDestruction.SphereAvailableMetamagic;
            if (icon != null) Set(ab, "m_Icon", icon);
            return ab;
        }

        private static void EnsureTalentEntriesRegistered()
        {
            bool HasBase(UnitDescriptor u) => u != null && BaseFeature != null && u.HasFact(BaseFeature);
            void Add(string token, string name, string desc, Func<BlueprintFeature> get, Func<UnitDescriptor, bool> req)
                => SphereTalentRegistry.Register(new SphereTalentEntry(token, SphereIds.Enhancement, name, desc, get, req));

            Add("EnhancementSphereFeature", "附魔魔域（基础）",
                "解锁附魔魔域与结附（强化装备）能力。", () => BaseFeature, u => u != null && !HasBase(u));
            Add("EnhancementTalentMass", "群体附魔",
                "额外消耗 1 SP，可同时影响至多 1 + 1/2 CL（最低额外 1 个）个同阵营目标。", () => MassTalent, HasBase);
            Add("EnhancementTalentGreater", "高等附魔",
                "强化装备加值 +1（上限 +6），免专注持续时间提升为 10 分钟/CL（配合深度附魔为 1 小时/CL）。", () => GreaterTalent, HasBase);
            Add("EnhancementTalentDual", "双重附魔",
                "额外消耗 1 SP，在同一次结附中同时选择两个不同的结附效果。", () => DualTalent, HasBase);
            Add("EnhancementTalentDeep", "深度附魔",
                "免专注持续时间提升为 10 分钟/CL；停止专注后效果额外持续 2 轮；并可免专注直接持续 2 轮。", () => DeepTalent, HasBase);
            Add("EnhancementTalentAlterMovement", "变速结附（结附）",
                "解锁加速（移速/灵巧/运动增强）与减速（移速减半，5尺快步须灵巧对抗 MSD）结附。", () => AlterMovementTalent, HasBase);
            Add("EnhancementTalentMental", "强化精神（结附）",
                "解锁智力、感知与魅力属性增强结附（+2 + 2/7 CL）。", () => MentalTalent, HasBase);
            Add("EnhancementTalentPhysical", "强化肉体（结附）",
                "解锁力量、敏捷与体质属性增强结附（+2 + 2/7 CL）。", () => PhysicalTalent, HasBase);
        }

        internal static BlueprintAbility GetCustomSlotBlueprint(int slotIndex)
        {
            if (CustomSlots == null || slotIndex < 0 || slotIndex >= CustomSlots.Length) return null;
            return CustomSlots[slotIndex];
        }

        // ---------- Option Metadata & Scaling ----------

        internal static bool HasEffectUnlocked(UnitDescriptor unit, string effectId)
        {
            switch (effectId)
            {
                case OptEquipMain:
                case OptEquipOff:
                case OptEquipArmor:
                case OptEquipShield:
                    return true;
                case OptMoveFast:
                case OptMoveSlow:
                    return unit != null && AlterMovementTalent != null && unit.HasFact(AlterMovementTalent);
                case OptMentalInt:
                case OptMentalWis:
                case OptMentalCha:
                    return unit != null && MentalTalent != null && unit.HasFact(MentalTalent);
                case OptPhysStr:
                case OptPhysDex:
                case OptPhysCon:
                    return unit != null && PhysicalTalent != null && unit.HasFact(PhysicalTalent);
                default:
                    return false;
            }
        }

        internal static string EffectLabel(string effectId)
        {
            switch (effectId)
            {
                case OptEquipMain: return "强化装备：主手武器";
                case OptEquipOff: return "强化装备：副手武器";
                case OptEquipArmor: return "强化装备：盔甲";
                case OptEquipShield: return "强化装备：盾牌";
                case OptMoveFast: return "变速结附：加速";
                case OptMoveSlow: return "变速结附：减速";
                case OptMentalInt: return "强化精神：智力";
                case OptMentalWis: return "强化精神：感知";
                case OptMentalCha: return "强化精神：魅力";
                case OptPhysStr: return "强化肉体：力量";
                case OptPhysDex: return "强化肉体：敏捷";
                case OptPhysCon: return "强化肉体：体质";
                default: return effectId ?? "强化装备：主手武器";
            }
        }

        internal static string EffectShortDescription(string effectId)
        {
            switch (effectId)
            {
                case OptEquipMain: return "主手武器获得 +1 + 1/5 CL（上限 +5；高等附魔 +1）增强加值";
                case OptEquipOff: return "副手武器获得 +1 + 1/5 CL（上限 +5；高等附魔 +1）增强加值";
                case OptEquipArmor: return "盔甲获得 +1 + 1/5 CL（上限 +5；高等附魔 +1）增强加值";
                case OptEquipShield: return "盾牌获得 +1 + 1/5 CL（上限 +5；高等附魔 +1）增强加值";
                case OptMoveFast: return "移速 +10~+50 尺，灵巧与运动 +2~+10（增强加值）";
                case OptMoveSlow: return "移动速度减半（最低 5 尺），5 尺快步须灵巧检定对抗 MSD 否则引发借机";
                case OptMentalInt: return "智力获得 +2 + 2/7 CL 增强加值";
                case OptMentalWis: return "感知获得 +2 + 2/7 CL 增强加值";
                case OptMentalCha: return "魅力获得 +2 + 2/7 CL 增强加值";
                case OptPhysStr: return "力量获得 +2 + 2/7 CL 增强加值";
                case OptPhysDex: return "敏捷获得 +2 + 2/7 CL 增强加值";
                case OptPhysCon: return "体质获得 +2 + 2/7 CL 增强加值";
                default: return "";
            }
        }

        internal static Sprite GetEffectIcon(string effectId)
        {
            switch (effectId)
            {
                case OptEquipArmor:
                case OptEquipShield:
                    return iconArmor;
                case OptMoveFast: return iconFast;
                case OptMoveSlow: return iconSlow;
                case OptMentalInt: return iconInt;
                case OptMentalWis: return iconWis;
                case OptMentalCha: return iconCha;
                case OptPhysStr: return iconStr;
                case OptPhysDex: return iconDex;
                case OptPhysCon: return iconCon;
                default: return iconWeapon;
            }
        }

        private static void EnsureEffectFxMapLoaded(BlueprintsCache cache)
        {
            if (EffectFxMap.Count > 0 || cache == null) return;
            var f = new PsychicAssets(cache);
            PopulateEffectFxMap(
                f.Native<BlueprintAbility>(MagicWeaponGreaterId),
                f.Native<BlueprintAbility>(MagicalVestmentId),
                f.Native<BlueprintAbility>(ExpeditiousRetreatId),
                f.Native<BlueprintAbility>(SlowId),
                f.Native<BlueprintAbility>(BullsStrengthId),
                f.Native<BlueprintAbility>(CatsGraceId),
                f.Native<BlueprintAbility>(BearsEnduranceId),
                f.Native<BlueprintAbility>(FoxsCunningId),
                f.Native<BlueprintAbility>(OwlsWisdomId),
                f.Native<BlueprintAbility>(EaglesSplendorId));
        }

        private static void PopulateEffectFxMap(
            BlueprintAbility magicWeapon,
            BlueprintAbility magicalVestment,
            BlueprintAbility expRetreat,
            BlueprintAbility slow,
            BlueprintAbility bullsStr,
            BlueprintAbility catsGrace,
            BlueprintAbility bearsEnd,
            BlueprintAbility foxsCun,
            BlueprintAbility owlsWis,
            BlueprintAbility eaglesSpl)
        {
            var weaponFx = ExtractFxSpec(magicWeapon);
            var armorFx = ExtractFxSpec(magicalVestment);
            var fastFx = ExtractFxSpec(expRetreat);
            var slowFx = ExtractFxSpec(slow);
            var strFx = ExtractFxSpec(bullsStr);
            var dexFx = ExtractFxSpec(catsGrace);
            var conFx = ExtractFxSpec(bearsEnd);
            var intFx = ExtractFxSpec(foxsCun);
            var wisFx = ExtractFxSpec(owlsWis);
            var chaFx = ExtractFxSpec(eaglesSpl);

            EffectFxMap[OptEquipMain] = weaponFx;
            EffectFxMap[OptEquipOff] = weaponFx;
            EffectFxMap[OptEquipArmor] = armorFx;
            EffectFxMap[OptEquipShield] = armorFx;
            EffectFxMap[OptMoveFast] = fastFx;
            EffectFxMap[OptMoveSlow] = slowFx;
            EffectFxMap[OptPhysStr] = strFx;
            EffectFxMap[OptPhysDex] = dexFx;
            EffectFxMap[OptPhysCon] = conFx;
            EffectFxMap[OptMentalInt] = intFx;
            EffectFxMap[OptMentalWis] = wisFx;
            EffectFxMap[OptMentalCha] = chaFx;
        }

        private static EnhanceFxSpec ExtractFxSpec(BlueprintAbility donor)
        {
            var spec = new EnhanceFxSpec();
            if (donor == null) return spec;

            var castLink = FindFirstSpawnFxLink(donor);
            if (castLink != null && !string.IsNullOrEmpty(castLink.AssetId))
                spec.CastFx = new PrefabLink { AssetId = castLink.AssetId };

            var buffLink = FindFirstBuffFxLink(donor);
            if (buffLink != null && !string.IsNullOrEmpty(buffLink.AssetId))
                spec.BuffFx = new PrefabLink { AssetId = buffLink.AssetId };

            return spec;
        }

        private static PrefabLink FindFirstSpawnFxLink(BlueprintAbility ability)
        {
            if (ability == null) return null;
            var fx = ability.GetComponent<AbilitySpawnFx>();
            if (fx?.PrefabLink != null && !string.IsNullOrEmpty(fx.PrefabLink.AssetId))
                return fx.PrefabLink;

            var variants = ability.GetComponent<AbilityVariants>();
            if (variants?.Variants != null)
            {
                foreach (var v in variants.Variants)
                {
                    if (v == null) continue;
                    var vfx = v.GetComponent<AbilitySpawnFx>();
                    if (vfx?.PrefabLink != null && !string.IsNullOrEmpty(vfx.PrefabLink.AssetId))
                        return vfx.PrefabLink;
                }
            }
            return null;
        }

        private static PrefabLink FindFirstBuffFxLink(BlueprintAbility ability)
        {
            if (ability == null) return null;
            var link = FindFirstBuffFxInActions(ability.GetComponent<AbilityEffectRunAction>()?.Actions);
            if (link != null) return link;

            var variants = ability.GetComponent<AbilityVariants>();
            if (variants?.Variants != null)
            {
                foreach (var v in variants.Variants)
                {
                    if (v == null) continue;
                    link = FindFirstBuffFxInActions(v.GetComponent<AbilityEffectRunAction>()?.Actions);
                    if (link != null) return link;
                }
            }
            return null;
        }

        private static PrefabLink FindFirstBuffFxInActions(ActionList actionList)
        {
            if (actionList?.Actions == null) return null;
            foreach (var action in actionList.Actions)
            {
                if (action == null) continue;
                if (action is ContextActionApplyBuff apply && apply.Buff?.FxOnStart != null && !string.IsNullOrEmpty(apply.Buff.FxOnStart.AssetId))
                    return apply.Buff.FxOnStart;
                if (action is ContextActionConditionalSaved saved)
                {
                    var found = FindFirstBuffFxInActions(saved.Failed) ?? FindFirstBuffFxInActions(saved.Succeed);
                    if (found != null) return found;
                }
                else if (action is ContextActionSavingThrow st)
                {
                    var found = FindFirstBuffFxInActions(st.Actions);
                    if (found != null) return found;
                }
            }
            return null;
        }

        internal static EnhanceFxSpec GetEffectFx(string effectId)
        {
            if (string.IsNullOrEmpty(effectId)) return null;
            return EffectFxMap.TryGetValue(effectId, out var spec) ? spec : null;
        }

        internal static void SpawnEffectCastFx(string effectId, UnitEntityData target)
        {
            if (target?.View == null || target.Descriptor?.State?.IsDead == true) return;
            var spec = GetEffectFx(effectId);
            var link = spec?.CastFx;
            if (link == null || string.IsNullOrEmpty(link.AssetId)) return;
            try
            {
                var prefab = link.Load();
                if (prefab != null)
                    FxHelper.SpawnFxOnUnit(prefab, target.View);
            }
            catch { }
        }

        internal static bool IsEquipmentEffect(string effectId)
            => effectId == OptEquipMain || effectId == OptEquipOff || effectId == OptEquipArmor || effectId == OptEquipShield;

        internal static string GetEffectGroup(string effectId)
        {
            switch (effectId)
            {
                case OptEquipMain:
                case OptEquipOff:
                case OptEquipArmor:
                case OptEquipShield:
                    return "Equip";
                case OptMoveFast:
                case OptMoveSlow:
                    return "Move";
                case OptMentalInt:
                case OptMentalWis:
                case OptMentalCha:
                    return "Mental";
                case OptPhysStr:
                case OptPhysDex:
                case OptPhysCon:
                    return "Physical";
                default:
                    return "";
            }
        }

        internal static bool IsSameEffectGroup(string effectA, string effectB)
        {
            string ga = GetEffectGroup(effectA);
            return !string.IsNullOrEmpty(ga) && ga == GetEffectGroup(effectB);
        }

        internal static bool IsDebuffEffect(string effectId)
            => effectId == OptMoveSlow;

        internal static int GetEquipmentEnhancementBonus(UnitDescriptor caster, int cl)
        {
            int bonus = Math.Min(5, 1 + Math.Max(0, cl) / 5);
            if (caster != null && GreaterTalent != null && caster.HasFact(GreaterTalent))
                bonus += 1;
            return Math.Max(1, Math.Min(6, bonus));
        }

        internal static int GetAbilityScoreBonus(int cl) => 2 + 2 * (Math.Max(0, cl) / 7);

        internal static int GetSpeedStep(int cl) => Math.Min(5, 1 + Math.Max(0, cl) / 5);

        internal static int GetMassExtraTargets(int cl) => Math.Max(1, Math.Max(1, cl) / 2);

        // ---------- Recipe Helpers ----------

        internal static SphereAbilityRecipe CreateDefaultRecipe()
        {
            return new SphereAbilityRecipe
            {
                SphereId = SphereIds.Enhancement,
                TemplateKey = "Enhance"
            };
        }

        internal static void NormalizeRecipe(UnitDescriptor unit, SphereAbilityRecipe recipe)
        {
            if (recipe == null) return;
            recipe.SphereId = SphereIds.Enhancement;
            recipe.TemplateKey = "Enhance";

            string e1 = recipe.GetSelection("Effect1", "");
            if (!string.IsNullOrEmpty(e1) && !HasEffectUnlocked(unit, e1))
                e1 = "";
            recipe.SetSelection("Effect1", e1);

            bool hasDual = unit != null && DualTalent != null && unit.HasFact(DualTalent);
            string e2 = recipe.GetSelection("Effect2", "");
            if (!hasDual || string.IsNullOrEmpty(e1) || string.IsNullOrEmpty(e2) || e2 == e1
                || !HasEffectUnlocked(unit, e2) || !IsSameEffectGroup(e1, e2))
            {
                recipe.SetSelection("Effect2", "");
            }

            if (unit == null || MassTalent == null || !unit.HasFact(MassTalent))
                recipe.SetFlag("Mass", false);

            bool hasDeep = unit != null && DeepTalent != null && unit.HasFact(DeepTalent);
            if (!hasDeep)
                recipe.SetFlag("DeepTwoRounds", false);

            if (recipe.HasFlag("DeepTwoRounds") && recipe.HasFlag("NoConcentration"))
                recipe.SetFlag("NoConcentration", false);
        }

        internal static SphereAbilityRecipe ResolveRecipe(UnitDescriptor unit, BlueprintAbility ability, string fallbackEffectId = OptEquipMain)
        {
            if (unit?.Unit != null && ability != null)
            {
                var comp = ability.GetComponent<SphereAbilityComponent>();
                if (comp != null && comp.IsCustomRegisteredSlot)
                {
                    var reg = unit.Unit.Get<UnitPartSpheres>()?.FindRegisteredSpell(ability.AssetGuid);
                    if (reg != null)
                    {
                        var r = reg.GetEffectiveRecipe().Clone();
                        NormalizeRecipe(unit, r);
                        return r;
                    }
                }
            }

            var fb = CreateDefaultRecipe();
            fb.SetSelection("Effect1", string.IsNullOrEmpty(fallbackEffectId) ? OptEquipMain : fallbackEffectId);
            NormalizeRecipe(unit, fb);
            return fb;
        }

        internal static int CalculateRecipeCost(UnitDescriptor unit, SphereAbilityRecipe recipe)
        {
            if (recipe == null) return 0;
            int cost = 0;
            if (recipe.HasFlag("NoConcentration")) cost += 1;
            if (recipe.HasFlag("Mass")) cost += 1;
            string e2 = recipe.GetSelection("Effect2", "");
            if (!string.IsNullOrEmpty(e2)) cost += 1;
            return cost;
        }

        internal static string DescribeDuration(UnitDescriptor unit, SphereAbilityRecipe recipe, int cl)
        {
            bool hasDeep = unit != null && DeepTalent != null && unit.HasFact(DeepTalent);
            bool hasGreater = unit != null && GreaterTalent != null && unit.HasFact(GreaterTalent);
            string e1 = recipe?.GetSelection("Effect1", OptEquipMain) ?? OptEquipMain;
            string e2 = recipe?.GetSelection("Effect2", "") ?? "";
            bool hasEquip = IsEquipmentEffect(e1) || (!string.IsNullOrEmpty(e2) && IsEquipmentEffect(e2));

            if (recipe != null && recipe.HasFlag("DeepTwoRounds") && hasDeep)
                return "2 轮（无需专注）";

            if (recipe != null && recipe.HasFlag("NoConcentration"))
            {
                if (hasEquip && hasGreater && hasDeep)
                    return $"{Math.Max(1, cl)} 小时（1 小时/CL，无需专注）";
                if ((hasEquip && hasGreater) || hasDeep)
                    return $"{Math.Max(1, cl) * 10} 分钟（10 分钟/CL，无需专注）";
                return $"{Math.Max(1, cl)} 分钟（1 分钟/CL，无需专注）";
            }

            return hasDeep
                ? "专注维持（停止专注后额外持续 2 轮）"
                : "专注维持";
        }

        internal static string DescribeEffectCurrentValue(UnitDescriptor unit, string effectId, int cl)
        {
            switch (GetEffectGroup(effectId))
            {
                case "Equip":
                    return $"装备增强加值 +{GetEquipmentEnhancementBonus(unit, cl)}";
                case "Move":
                    if (effectId == OptMoveSlow)
                    {
                        int msd = unit != null ? SpheresRules.GetMSD(unit) : 11;
                        return $"移动速度减半（最低 5 尺），5 尺快步须灵巧对抗 MSD {msd}";
                    }
                    int spdStep = GetSpeedStep(cl);
                    return $"移速 +{spdStep * 10} 尺，灵巧/运动 +{spdStep * 2}";
                case "Mental":
                case "Physical":
                    return $"属性增强加值 +{GetAbilityScoreBonus(cl)}";
                default:
                    return "";
            }
        }

        internal static string DescribeRecipe(UnitDescriptor unit, SphereAbilityRecipe recipe)
        {
            var r = recipe?.Clone() ?? CreateDefaultRecipe();
            NormalizeRecipe(unit, r);
            int cl = SpheresRules.s_TooltipOverrideCL ?? (unit != null ? SpheresRules.GetSphereCasterLevel(unit, SphereIds.Enhancement) : 1);
            int cost = CalculateRecipeCost(unit, r);

            string e1 = r.GetSelection("Effect1", "");
            string e2 = r.GetSelection("Effect2", "");
            if (string.IsNullOrEmpty(e1))
            {
                return $"施法者等级：{cl}    消耗：{cost} SP\n" +
                       "• 请先在上方选择主结附效果（未选择时施放默认为强化主手武器）\n" +
                       $"• 当前数值：{DescribeEffectCurrentValue(unit, OptEquipMain, cl)}";
            }

            string effectsDesc = $"• 主效果：{EffectLabel(e1)} — {EffectShortDescription(e1)}";
            if (!string.IsNullOrEmpty(e2))
                effectsDesc += $"\n• 副效果（双重附魔）：{EffectLabel(e2)} — {EffectShortDescription(e2)}";

            var valueParts = new List<string>();
            string v1 = DescribeEffectCurrentValue(unit, e1, cl);
            if (!string.IsNullOrEmpty(v1))
                valueParts.Add(v1);
            if (!string.IsNullOrEmpty(e2))
            {
                string v2 = DescribeEffectCurrentValue(unit, e2, cl);
                if (!string.IsNullOrEmpty(v2) && !valueParts.Contains(v2))
                    valueParts.Add(v2);
            }

            string valueLine = valueParts.Count > 0 ? $"\n• 当前数值：{string.Join(" | ", valueParts)}" : "";

            return $"施法者等级：{cl}    消耗：{cost} SP\n" +
                   effectsDesc +
                   valueLine;
        }

        // ---------- Harmony Patches (Slow speed halving & 5ft-step AoO check) ----------

        [HarmonyPatch(typeof(ModifiableValueSpeed), "OnUpdate")]
        private static class EnhancementSpeedHalvedPatch
        {
            private static readonly PropertyInfo ModifiedValueProp = AccessTools.Property(typeof(ModifiableValue), nameof(ModifiableValue.ModifiedValue));

            private static void Postfix(ModifiableValueSpeed __instance)
            {
                var unit = __instance?.Owner?.Unit;
                if (unit == null) return;
                var part = unit.Get<UnitPartSphereMovementAlter>();
                if (part == null || !part.IsSlowed) return;

                int cur = __instance.ModifiedValue;
                int halved = Math.Max(5, cur / 2);
                ModifiedValueProp?.SetValue(__instance, halved, null);
            }
        }

        [HarmonyPatch(typeof(TurnController), "TickMovement")]
        private static class EnhancementSlowFiveFootStepPatch
        {
            private static readonly PropertyInfo ImmuneAoOProp = AccessTools.Property(typeof(TurnController), nameof(TurnController.ImmuneAttackOfOpportunityOnDisengage));

            private static void Postfix(TurnController __instance, UnitEntityData unit)
            {
                if (__instance == null || unit == null) return;
                if (!CombatController.IsInTurnBasedCombat()) return;
                if (!__instance.GetEnabledFiveFootStep(unit)) return;

                var part = unit.Get<UnitPartSphereMovementAlter>();
                if (part == null || !part.IsSlowed) return;

                if (__instance.GetMetersMovedByFiveFootStep(unit) <= 0.01f) return;

                int round = Game.Instance?.TurnBasedCombatController?.RoundNumber ?? 0;
                if (part.LastCheckedTurnRound != round)
                {
                    part.LastCheckedTurnRound = round;
                    int msd = part.SlowCasterMsd > 0 ? part.SlowCasterMsd : 11;
                    var check = new RuleSkillCheck(unit, StatType.SkillMobility, msd) { ShowAnyway = true };
                    bool success = Rulebook.Trigger(check).Success;
                    part.FiveFootStepProvoked = !success;
                    if (!success)
                    {
                        Game.Instance?.CombatEngagementController?.ProvokeAttackOfOpportunity(unit);
                    }
                }

                if (part.FiveFootStepProvoked)
                    ImmuneAoOProp?.SetValue(__instance, false, null);
            }
        }
    }

    // ---------- Supporting Runtime Components ----------

    [TypeId("b7a1c0034d9a4c1b8e21a00300000001")]
    public sealed class UnitPartSphereMovementAlter : UnitPart
    {
        [JsonProperty] public int SlowCount;
        [JsonProperty] public int SlowCasterMsd;
        [JsonProperty] public int LastCheckedTurnRound = -1;
        [JsonProperty] public bool FiveFootStepProvoked;

        public bool IsSlowed => SlowCount > 0;
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("b7a1c0034d9a4c1b8e21a00300000002")]
    public sealed class EnhancementBaseSpellSyncComponent : UnitFactComponentDelegate
    {
        protected override void OnActivate() => Sync();
        protected override void OnPostLoad() => Sync();

        protected override void OnDeactivate()
        {
            if (Owner?.Descriptor == null || SpheresCore.SpheresSpellbook == null || SphereEnhancement.EnhanceParent == null)
                return;
            var sb = Owner.Descriptor.GetSpellbook(SpheresCore.SpheresSpellbook);
            if (sb != null && sb.IsKnown(SphereEnhancement.EnhanceParent))
                sb.RemoveSpell(SphereEnhancement.EnhanceParent);
        }

        private void Sync()
        {
            if (Owner?.Descriptor == null || SphereEnhancement.EnhanceParent == null) return;
            foreach (var ab in Owner.Abilities.Enumerable.Where(a => a.Blueprint == SphereEnhancement.EnhanceParent).ToArray())
                Owner.RemoveFact(ab);

            if (SpheresCore.SpheresSpellbook != null)
            {
                SpheresRules.EnsureSpheresSpellbook(Owner.Descriptor);
            }
        }
    }

    [TypeId("b7a1c0034d9a4c1b8e21a00300000003")]
    public sealed class EnhancementOptionVisibility : BlueprintComponent, IAbilityVisibilityProvider
    {
        public BlueprintFeatureReference RequiredFeature;

        public bool IsAbilityVisible(AbilityData ability)
        {
            var unit = ability?.Caster;
            if (unit == null) return false;
            var feat = RequiredFeature?.Get();
            return feat == null || unit.HasFact(feat);
        }
    }

    [TypeId("b7a1c0034d9a4c1b8e21a00300000004")]
    public sealed class SpheresEnhancementResourceLogic : AbilityResourceLogic
    {
        public string FallbackEffectId = SphereEnhancement.OptEquipMain;

        public override int CalculateCost(AbilityData ability)
        {
            var unit = ability?.Caster;
            if (unit?.Unit == null) return 0;
            var recipe = SphereEnhancement.ResolveRecipe(unit, ability.Blueprint, FallbackEffectId);
            return SphereEnhancement.CalculateRecipeCost(unit, recipe) + SpheresRules.GetMetamagicExtraSpCost(ability);
        }

        public override bool IsAbilityRestrictionPassed(AbilityData ability)
        {
            var unit = ability?.Caster;
            if (unit == null) return false;
            var part = unit.Unit?.Get<UnitPartSpheres>();
            if (part == null || !part.TraditionLocked) return false;
            return SpheresRules.HasEnoughSP(unit, SphereIds.Enhancement, CalculateCost(ability));
        }

        public override void Spend(AbilityData ability)
        {
            var unit = ability?.Caster;
            if (unit == null) return;
            SpheresRules.SpendSP(unit, SphereIds.Enhancement, CalculateCost(ability));
        }
    }

    [Serializable]
    public sealed class SphereEnhancementBuffData
    {
        [JsonProperty] public string EffectId = "";
        [JsonProperty] public int CasterLevel = 1;
        [JsonProperty] public int EquipBonus = 1;
        [JsonProperty] public int CasterMsd = 11;
        [JsonProperty] public ItemEntity EnchantedItem;
        [JsonIgnore] internal ItemEnchantment AppliedEnchantment;
    }

    [AllowedOn(typeof(BlueprintBuff), false)]
    [TypeId("b7a1c0034d9a4c1b8e21a00300000005")]
    public sealed class SphereEnhancementBuffComponent : UnitBuffComponentDelegate<SphereEnhancementBuffData>,
        IUnitEquipmentHandler, IUnitActiveEquipmentSetHandler, IGlobalSubscriber, ISubscriber
    {
        private IFxHandle m_BuffFxHandle;
        private string m_BuffFxAssetId;

        protected override void OnTurnOn() => ApplyEffect();
        protected override void OnTurnOff() => RemoveEffect();

        protected override void OnDeactivate()
        {
            if (Buff == null || !Buff.IsReapplying)
                RemoveEffect();
        }

        public void HandleEquipmentSlotUpdated(ItemSlot slot, ItemEntity previousItem)
        {
            if (slot?.Owner != Owner) return;
            if (SphereEnhancement.IsEquipmentEffect(Data.EffectId))
                ApplyEffect();
        }

        public void HandleUnitChangeActiveEquipmentSet(UnitDescriptor unit)
        {
            if (unit != Owner) return;
            if (SphereEnhancement.IsEquipmentEffect(Data.EffectId))
                ApplyEffect();
        }

        internal void ConfigureAndApply(string effectId, int cl, int equipBonus, int casterMsd)
        {
            RemoveEffect();
            Data.EffectId = effectId;
            Data.CasterLevel = cl;
            Data.EquipBonus = equipBonus;
            Data.CasterMsd = casterMsd;
            ApplyEffect();
        }

        private void ApplyEffect()
        {
            if (Owner == null || string.IsNullOrEmpty(Data.EffectId)) return;
            RemoveEffect(keepFxIfSame: true);
            EnsureBuffFx();

            switch (Data.EffectId)
            {
                case SphereEnhancement.OptEquipMain:
                case SphereEnhancement.OptEquipOff:
                case SphereEnhancement.OptEquipArmor:
                case SphereEnhancement.OptEquipShield:
                    ApplyEquipmentEnchant();
                    break;
                case SphereEnhancement.OptMoveFast:
                {
                    int step = SphereEnhancement.GetSpeedStep(Data.CasterLevel);
                    Owner.Stats.Speed.AddModifierUnique(step * 10, Runtime, ModifierDescriptor.Enhancement);
                    Owner.Stats.GetStat(StatType.SkillMobility)?.AddModifierUnique(step * 2, Runtime, ModifierDescriptor.Enhancement);
                    Owner.Stats.GetStat(StatType.SkillAthletics)?.AddModifierUnique(step * 2, Runtime, ModifierDescriptor.Enhancement);
                    break;
                }
                case SphereEnhancement.OptMoveSlow:
                {
                    var part = Owner.Ensure<UnitPartSphereMovementAlter>();
                    part.SlowCount++;
                    part.SlowCasterMsd = Math.Max(part.SlowCasterMsd, Data.CasterMsd);
                    Owner.Stats.Speed.UpdateValue();
                    break;
                }
                case SphereEnhancement.OptMentalInt:
                    Owner.Stats.Intelligence.AddModifierUnique(SphereEnhancement.GetAbilityScoreBonus(Data.CasterLevel), Runtime, ModifierDescriptor.Enhancement);
                    break;
                case SphereEnhancement.OptMentalWis:
                    Owner.Stats.Wisdom.AddModifierUnique(SphereEnhancement.GetAbilityScoreBonus(Data.CasterLevel), Runtime, ModifierDescriptor.Enhancement);
                    break;
                case SphereEnhancement.OptMentalCha:
                    Owner.Stats.Charisma.AddModifierUnique(SphereEnhancement.GetAbilityScoreBonus(Data.CasterLevel), Runtime, ModifierDescriptor.Enhancement);
                    break;
                case SphereEnhancement.OptPhysStr:
                    Owner.Stats.Strength.AddModifierUnique(SphereEnhancement.GetAbilityScoreBonus(Data.CasterLevel), Runtime, ModifierDescriptor.Enhancement);
                    break;
                case SphereEnhancement.OptPhysDex:
                    Owner.Stats.Dexterity.AddModifierUnique(SphereEnhancement.GetAbilityScoreBonus(Data.CasterLevel), Runtime, ModifierDescriptor.Enhancement);
                    break;
                case SphereEnhancement.OptPhysCon:
                    Owner.Stats.Constitution.AddModifierUnique(SphereEnhancement.GetAbilityScoreBonus(Data.CasterLevel), Runtime, ModifierDescriptor.Enhancement);
                    break;
            }
        }

        private void EnsureBuffFx()
        {
            if (Owner?.View == null || Owner.State.IsDead) return;
            var link = SphereEnhancement.GetEffectFx(Data.EffectId)?.BuffFx;
            if (link == null || string.IsNullOrEmpty(link.AssetId))
            {
                DestroyBuffFx();
                return;
            }
            if (m_BuffFxHandle != null && !m_BuffFxHandle.IsDestroyed && m_BuffFxAssetId == link.AssetId)
                return;

            DestroyBuffFx();
            try
            {
                var prefab = link.Load();
                if (prefab == null) return;
                var handle = FxHelper.SpawnFxOnUnit(prefab, Owner.View);
                if (handle != null)
                {
                    m_BuffFxHandle = handle;
                    m_BuffFxAssetId = link.AssetId;
                }
            }
            catch { }
        }

        private void DestroyBuffFx()
        {
            if (m_BuffFxHandle != null)
            {
                try { FxHelper.Destroy(m_BuffFxHandle); } catch { }
                m_BuffFxHandle = null;
            }
            m_BuffFxAssetId = null;
        }

        private void RemoveEffect(bool keepFxIfSame = false)
        {
            if (Owner == null) return;

            var desiredFxId = keepFxIfSame ? SphereEnhancement.GetEffectFx(Data.EffectId)?.BuffFx?.AssetId : null;
            if (!keepFxIfSame || m_BuffFxAssetId != desiredFxId)
                DestroyBuffFx();

            if (Data.AppliedEnchantment != null)
            {
                try
                {
                    Data.AppliedEnchantment.Owner?.RemoveEnchantment(Data.AppliedEnchantment);
                }
                catch { }
                Data.AppliedEnchantment = null;
                Data.EnchantedItem = null;
            }

            Owner.Stats?.Speed?.RemoveModifiersFrom(Runtime);
            Owner.Stats?.GetStat(StatType.SkillMobility)?.RemoveModifiersFrom(Runtime);
            Owner.Stats?.GetStat(StatType.SkillAthletics)?.RemoveModifiersFrom(Runtime);
            Owner.Stats?.Intelligence?.RemoveModifiersFrom(Runtime);
            Owner.Stats?.Wisdom?.RemoveModifiersFrom(Runtime);
            Owner.Stats?.Charisma?.RemoveModifiersFrom(Runtime);
            Owner.Stats?.Strength?.RemoveModifiersFrom(Runtime);
            Owner.Stats?.Dexterity?.RemoveModifiersFrom(Runtime);
            Owner.Stats?.Constitution?.RemoveModifiersFrom(Runtime);

            var part = Owner?.Get<UnitPartSphereMovementAlter>();
            if (part != null && Data.EffectId == SphereEnhancement.OptMoveSlow && part.SlowCount > 0)
            {
                part.SlowCount--;
                if (part.SlowCount <= 0)
                {
                    part.SlowCount = 0;
                    part.SlowCasterMsd = 0;
                    part.LastCheckedTurnRound = -1;
                    part.FiveFootStepProvoked = false;
                }
                Owner.Stats?.Speed?.UpdateValue();
            }
        }

        private void ApplyEquipmentEnchant()
        {
            if (Owner?.Body == null || Context == null) return;
            int idx = Math.Max(0, Math.Min(5, Data.EquipBonus - 1));

            if (Data.EffectId == SphereEnhancement.OptEquipMain || Data.EffectId == SphereEnhancement.OptEquipOff)
            {
                var hand = Data.EffectId == SphereEnhancement.OptEquipOff ? Owner.Body.SecondaryHand : Owner.Body.PrimaryHand;
                ItemEntity weapon = hand?.MaybeWeapon;
                if (weapon == null && hand?.MaybeShield?.WeaponComponent != null)
                    weapon = hand.MaybeShield.WeaponComponent;
                if (weapon == null) return;

                var bpEnch = SphereEnhancement.WeaponEnchantments?[idx];
                if (bpEnch == null) return;
                Data.EnchantedItem = weapon;
                Data.AppliedEnchantment = weapon.AddEnchantment(bpEnch, Context, null);
                return;
            }

            ItemEntityArmor armor = null;
            if (Data.EffectId == SphereEnhancement.OptEquipArmor)
                armor = Owner.Body.Armor?.MaybeArmor;
            else if (Data.EffectId == SphereEnhancement.OptEquipShield)
                armor = Owner.Body.SecondaryHand?.MaybeShield?.ArmorComponent;

            if (armor == null) return;
            var bpArmorEnch = SphereEnhancement.ArmorEnchantments?[idx];
            if (bpArmorEnch == null) return;
            Data.EnchantedItem = armor;
            Data.AppliedEnchantment = armor.AddEnchantment(bpArmorEnch, Context, null);
        }
    }

    [TypeId("b7a1c0034d9a4c1b8e21a00300000006")]
    public sealed class ContextActionSphereEnhance : ContextAction
    {
        public string FallbackEffectId = SphereEnhancement.OptEquipMain;

        public override string GetCaption() => "附魔魔域：结附";

        public override void RunAction()
        {
            var caster = Context?.MaybeCaster;
            var primaryTarget = Target?.Unit;
            if (caster?.Descriptor == null || primaryTarget?.Descriptor == null) return;

            var recipe = SphereEnhancement.ResolveRecipe(caster.Descriptor, Context?.SourceAbility, FallbackEffectId);
            ExecuteEnhance(Context, caster, primaryTarget, recipe);
        }

        internal static void ExecuteEnhance(MechanicsContext context, UnitEntityData caster, UnitEntityData primaryTarget, SphereAbilityRecipe recipe)
        {
            if (context == null || caster?.Descriptor == null || primaryTarget?.Descriptor == null || recipe == null) return;

            int cl = context.Params?.CasterLevel ?? SpheresRules.GetSphereCasterLevel(caster.Descriptor, SphereIds.Enhancement);
            int dc = context.Params?.DC ?? SpheresRules.GetSphereDC(caster.Descriptor, SphereIds.Enhancement);
            int equipBonus = SphereEnhancement.GetEquipmentEnhancementBonus(caster.Descriptor, cl);
            int msd = SpheresRules.GetMSD(caster.Descriptor);

            string effect1 = recipe.GetSelection("Effect1", "");
            if (string.IsNullOrEmpty(effect1))
                effect1 = SphereEnhancement.OptEquipMain;
            string effect2 = recipe.GetSelection("Effect2", "");

            bool hasDeep = SphereEnhancement.DeepTalent != null && caster.Descriptor.HasFact(SphereEnhancement.DeepTalent);
            bool hasGreater = SphereEnhancement.GreaterTalent != null && caster.Descriptor.HasFact(SphereEnhancement.GreaterTalent);
            bool hasEquip = SphereEnhancement.IsEquipmentEffect(effect1) || (!string.IsNullOrEmpty(effect2) && SphereEnhancement.IsEquipmentEffect(effect2));

            bool isDeepTwoRounds = hasDeep && recipe.HasFlag("DeepTwoRounds");
            bool isNoConc = !isDeepTwoRounds && recipe.HasFlag("NoConcentration");
            bool isConcentration = !isDeepTwoRounds && !isNoConc;

            TimeSpan? duration;
            if (isDeepTwoRounds)
            {
                int rounds = context.HasMetamagic(Metamagic.Extend) ? 4 : 2;
                duration = TimeSpan.FromSeconds(rounds * 6);
            }
            else if (isNoConc)
            {
                double baseMinutes;
                if (hasEquip && hasGreater && hasDeep)
                    baseMinutes = Math.Max(1, cl) * 60.0;
                else if ((hasEquip && hasGreater) || hasDeep)
                    baseMinutes = Math.Max(1, cl) * 10.0;
                else
                    baseMinutes = Math.Max(1, cl);

                if (context.HasMetamagic(Metamagic.Extend))
                    baseMinutes *= 2.0;

                duration = TimeSpan.FromMinutes(baseMinutes);
            }
            else
            {
                duration = null; // Maintained via SphereConcentrationManager
            }

            if (isConcentration)
            {
                int lingerSeconds = hasDeep ? 12 : 0;
                string label = string.IsNullOrEmpty(effect2)
                    ? SphereEnhancement.EffectLabel(effect1)
                    : $"{SphereEnhancement.EffectLabel(effect1)} + {SphereEnhancement.EffectLabel(effect2)}";
                SphereConcentrationManager.BeginConcentration(caster, context.SourceAbilityContext?.Ability, label, 0, null, lingerSeconds);
            }

            var targets = GatherTargets(caster, primaryTarget, recipe.HasFlag("Mass"), cl, context);
            foreach (var target in targets)
            {
                if (target?.Descriptor == null || target.Descriptor.State.IsDead) continue;

                if (target.IsEnemy(caster))
                {
                    var sr = context.TriggerRule(new RuleSpellResistanceCheck(context, target));
                    if (sr.IsSpellResisted) continue;

                    var save = context.TriggerRule(new RuleSavingThrow(target, SavingThrowType.Will, dc));
                    if (context.HasMetamagic(Metamagic.Persistent) && !save.Success)
                        save = context.TriggerRule(new RuleSavingThrow(target, SavingThrowType.Will, dc) { PersistentSpell = true });
                    if (save.Success) continue;
                }

                ApplySingleEffect(context, caster, target, effect1, isPrimarySlot: true, duration, cl, equipBonus, msd, isConcentration);
                SphereEnhancement.SpawnEffectCastFx(effect1, target);
                if (!string.IsNullOrEmpty(effect2) && effect2 != effect1)
                {
                    ApplySingleEffect(context, caster, target, effect2, isPrimarySlot: false, duration, cl, equipBonus, msd, isConcentration);
                    string fx1 = SphereEnhancement.GetEffectFx(effect1)?.CastFx?.AssetId;
                    string fx2 = SphereEnhancement.GetEffectFx(effect2)?.CastFx?.AssetId;
                    if (!string.IsNullOrEmpty(fx2) && fx2 != fx1)
                        SphereEnhancement.SpawnEffectCastFx(effect2, target);
                }
            }
        }

        private static void ApplySingleEffect(
            MechanicsContext context,
            UnitEntityData caster,
            UnitEntityData target,
            string effectId,
            bool isPrimarySlot,
            TimeSpan? duration,
            int cl,
            int equipBonus,
            int msd,
            bool registerToConcentration)
        {
            var buffBp = SphereEnhancement.IsDebuffEffect(effectId)
                ? SphereEnhancement.EnhanceBuffDebuff
                : (isPrimarySlot ? SphereEnhancement.EnhanceBuffPrimary : SphereEnhancement.EnhanceBuffSecondary);
            if (buffBp == null) return;

            var buff = target.Descriptor.AddBuff(buffBp, context, duration);
            if (buff == null) return;

            foreach (var c in buff.Components)
            {
                if (c is EntityFactComponent entityComp && entityComp.SourceBlueprintComponent is SphereEnhancementBuffComponent)
                {
                    var dataProp = entityComp.GetType().GetProperty("Data", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (dataProp?.GetValue(entityComp) is SphereEnhancementBuffData data)
                    {
                        data.EffectId = effectId;
                        data.CasterLevel = cl;
                        data.EquipBonus = equipBonus;
                        data.CasterMsd = msd;
                    }
                    entityComp.TurnOff();
                    entityComp.TurnOn();
                }
            }

            if (registerToConcentration)
                SphereConcentrationManager.RegisterBuff(caster, buff);
        }

        private static List<UnitEntityData> GatherTargets(UnitEntityData caster, UnitEntityData primaryTarget, bool isMass, int cl, MechanicsContext context)
        {
            var result = new List<UnitEntityData> { primaryTarget };
            if (!isMass) return result;

            int extraMax = SphereEnhancement.GetMassExtraTargets(cl);
            bool targetIsEnemy = primaryTarget.IsEnemy(caster);
            var rangeFeet = new Feet(25 + 5 * (Math.Max(0, cl) / 2));
            if (context.HasMetamagic(Metamagic.Reach))
                rangeFeet = new Feet(100 + 10 * cl);

            float maxDist = rangeFeet.Meters + caster.View.Corpulence;
            var candidates = Game.Instance.State.Units
                .Where(u => u != null && u != primaryTarget && !u.Descriptor.State.IsDead &&
                            u.IsInCombat == primaryTarget.IsInCombat &&
                            u.IsEnemy(caster) == targetIsEnemy &&
                            caster.DistanceTo(u) <= maxDist + u.View.Corpulence)
                .OrderBy(u => u.DistanceTo(primaryTarget))
                .Take(extraMax);

            result.AddRange(candidates);
            return result;
        }
    }

    internal sealed class EnhancementWorkbenchProvider : ISphereWorkbenchProvider
    {
        public string SphereId => SphereIds.Enhancement;
        public string DisplayName => "附魔魔域";

        public bool IsUnlocked(UnitDescriptor unit) => SpheresCore.HasEnhancementSphere(unit);

        public SphereAbilityRecipe CreateDefaultRecipe() => SphereEnhancement.CreateDefaultRecipe();

        public void NormalizeRecipe(UnitDescriptor unit, SphereAbilityRecipe recipe) =>
            SphereEnhancement.NormalizeRecipe(unit, recipe);

        public IReadOnlyList<WorkbenchTemplateOption> GetTemplates(UnitDescriptor unit) =>
            new[]
            {
                new WorkbenchTemplateOption("Enhance", "结附（基础底板）", "近距标准动作结附，可通过下方子选项决定具体强化或削弱效果")
            };

        public IReadOnlyList<WorkbenchChoiceGroup> GetChoiceGroups(UnitDescriptor unit, SphereAbilityRecipe recipe)
        {
            var groups = new List<WorkbenchChoiceGroup>();

            var items1 = new List<WorkbenchOptionItem>();
            foreach (var eid in SphereEnhancement.AllEffectIds)
            {
                if (!SphereEnhancement.HasEffectUnlocked(unit, eid)) continue;
                items1.Add(new WorkbenchOptionItem(eid, SphereEnhancement.EffectLabel(eid), SphereEnhancement.EffectShortDescription(eid), 0));
            }
            groups.Add(new WorkbenchChoiceGroup("Effect1", "主结附效果", false, "", items1));

            if (SphereEnhancement.DualTalent != null && unit != null && unit.HasFact(SphereEnhancement.DualTalent))
            {
                string e1 = recipe?.GetSelection("Effect1", "") ?? "";
                if (!string.IsNullOrEmpty(e1))
                {
                    var items2 = new List<WorkbenchOptionItem>();
                    foreach (var eid in SphereEnhancement.AllEffectIds)
                    {
                        if (eid == e1 || !SphereEnhancement.HasEffectUnlocked(unit, eid)) continue;
                        if (!SphereEnhancement.IsSameEffectGroup(e1, eid)) continue;
                        items2.Add(new WorkbenchOptionItem(eid, SphereEnhancement.EffectLabel(eid),
                            "双重附魔第二效果（+1 SP，仅限同一结附）：" + SphereEnhancement.EffectShortDescription(eid), 1));
                    }
                    if (items2.Count > 0)
                        groups.Add(new WorkbenchChoiceGroup("Effect2", "双重附魔副效果 (+1 SP)", true, "无", items2));
                }
            }

            return groups;
        }

        public IReadOnlyList<WorkbenchOptionItem> GetToggleOptions(UnitDescriptor unit, SphereAbilityRecipe recipe)
        {
            var list = new List<WorkbenchOptionItem>
            {
                new WorkbenchOptionItem("NoConcentration", "免专注持续 (+1 SP)", "消耗 1 点魔力点免除专注，持续 1 分钟/CL（深度附魔或高等装备为 10 分钟/CL，兼具为 1 小时/CL）", 1)
            };

            if (SphereEnhancement.DeepTalent != null && unit != null && unit.HasFact(SphereEnhancement.DeepTalent))
            {
                list.Add(new WorkbenchOptionItem("DeepTwoRounds", "深度附魔：直接持续 2 轮 (+0 SP)",
                    "无需维持专注且不额外消耗魔力点，结附直接持续 2 轮（与「免专注持续」互斥）", 0));
            }

            if (SphereEnhancement.MassTalent != null && unit != null && unit.HasFact(SphereEnhancement.MassTalent))
            {
                list.Add(new WorkbenchOptionItem("Mass", "群体附魔 (+1 SP)",
                    "额外消耗 1 点魔力点，额外影响近距内至多 1/2 CL（最低 1 个）名同阵营目标", 1));
            }

            return list;
        }

        public int CalculateCost(UnitDescriptor unit, SphereAbilityRecipe recipe) =>
            SphereEnhancement.CalculateRecipeCost(unit, recipe);

        public bool IsFullRound(UnitDescriptor unit, SphereAbilityRecipe recipe) => false;

        public string DescribeRecipe(UnitDescriptor unit, SphereAbilityRecipe recipe) =>
            SphereEnhancement.DescribeRecipe(unit, recipe);

        public Sprite GetIcon(SphereAbilityRecipe recipe)
        {
            string e1 = recipe?.GetSelection("Effect1", "");
            return SphereEnhancement.GetEffectIcon(string.IsNullOrEmpty(e1) ? SphereEnhancement.OptEquipMain : e1);
        }

        public int GetCustomSlotCount(string templateKey) => SphereEnhancement.CustomSlotsCount;

        public BlueprintAbility GetCustomSlotBlueprint(string templateKey, int slotIndex) =>
            SphereEnhancement.GetCustomSlotBlueprint(slotIndex);

        public void ExecuteRecipe(SphereAbilityRecipe recipe, MechanicsContext context, TargetWrapper target) =>
            ContextActionSphereEnhance.ExecuteEnhance(context, context?.MaybeCaster, target?.Unit, recipe);
    }
}
