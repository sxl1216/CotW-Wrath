// Spheres of Power: Destruction Sphere (破坏魔域) & initial talents + custom spellbook slots.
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
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Projectiles;
using Kingmaker.Controllers.Units;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.ResourceLinks;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UI.Common;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Kingmaker.View;
using Kingmaker.Visual;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using Kingmaker.Visual.HitSystem;
using Kingmaker.Visual.Particles;
using Kingmaker.Visual.Particles.FxSpawnSystem;
using Kingmaker.Visual.Trails;
using TurnBased.Controllers;
using UnityEngine;
using static CallOfTheWild.Wrath.Prototype.PsychicAssets;

namespace CallOfTheWild.Wrath.Prototype
{
    internal static class SphereDestruction
    {
        internal const string ModuleName = "Spheres of Power: Destruction Sphere";
        internal const int CustomSlotsPerShape = 4;

        // Native donor GUIDs (used only for active spell FX / icons / deliveries)
        private const string FireballIconId = "2d81362af43aeac4387a3d4fced489c3";
        private const string FireDomainRayId = "4ecdf240d81533f47a5279f5075296b9";
        private const string AcidRayId = "435222be97067a447b2b40d3c58a058e";
        private const string ColdRayId = "7ef096fdc8394e149a9e8dced7576fee";
        private const string ElecRayId = "96ca3143601d6b242802655336620d91";
        private const string FireRayId = "cdb106d53c65bbc4086183d54c3b97c7";       // ScorchingRay
        private const string LightningBoltId = "d2cff9243a7ee804cb6d5be47af30c73"; // LightningBolt
        private const string SilverDartsId = "b0ffc8eaff404f2e9e0a3ee9f4c35486";   // SilverDarts
        private const string ConeLineProjectileId = "868f9126707bdc5428528dd492524d52";
        private const string ChainLightningId = "645558d63604747428d55f0dd3a4cb58";
        private const string TouchWeaponId = "bb337517547de1a4189518d404ec49d4";
        private const string BurningBuffId = "e92ecaa76b5db674fa5b0aaff5b21bc9";

        internal static BlueprintFeature BaseFeature { get; private set; }
        internal static BlueprintAbility BlastParent { get; private set; }
        internal static BlueprintAbility BlastRay { get; private set; }
        internal static BlueprintAbility BlastTouch { get; private set; }
        internal static BlueprintAbility BlastOrb { get; private set; }
        internal static BlueprintAbility BlastCone { get; private set; }
        internal static BlueprintAbility BlastLine { get; private set; }
        internal static BlueprintAbility BlastChain { get; private set; }
        internal static BlueprintAbility BlastEnergyAura { get; private set; }

        // Talents (passive features — no icons)
        internal static BlueprintFeature AcidBlastTalent { get; private set; }
        internal static BlueprintFeature FrostBlastTalent { get; private set; }
        internal static BlueprintFeature ElectricBlastTalent { get; private set; }
        internal static BlueprintFeature FireBlastTalent { get; private set; }
        internal static BlueprintFeature ForceBlastTalent { get; private set; }
        internal static BlueprintFeature SculptBlastTalent { get; private set; }
        internal static BlueprintFeature ExplosiveOrbTalent { get; private set; }
        internal static BlueprintFeature ChainBlastTalent { get; private set; }
        internal static BlueprintFeature EnergyAuraTalent { get; private set; }
        internal static BlueprintFeature ExtendedRangeTalent { get; private set; }
        internal static BlueprintFeature GatherEnergyTalent { get; private set; }
        internal static BlueprintFeature AdmixtureTalent { get; private set; }
        internal static BlueprintFeature CascadeFailureTalent { get; private set; }
        internal static BlueprintFeature CraftedBlastTalent { get; private set; }
        internal static BlueprintFeature FocusedBlastTalent { get; private set; }

        // Status buffs for blast types
        internal static BlueprintBuff AcidDotBuff { get; private set; }
        internal static BlueprintBuff FrostStaggeredBuff { get; private set; }
        internal static BlueprintBuff ElectricMetalDebuff { get; private set; }
        internal static BlueprintBuff FireBurningBuff { get; private set; }
        internal static BlueprintBuff ForceProneBuff { get; private set; }
        internal static BlueprintBuff CascadeFailureDebuff { get; private set; }
        internal static BlueprintBuff EnergyAuraBuff { get; private set; }

        // Custom spellbook slot blueprints keyed by shapeId -> array of CustomSlotsPerShape
        private static readonly Dictionary<string, BlueprintAbility[]> CustomSlots = new Dictionary<string, BlueprintAbility[]>();

        // Cached sprites for dynamic blast icons
        private static Sprite iconBludgeon;
        private static Sprite iconAcid;
        private static Sprite iconCold;
        private static Sprite iconElec;
        private static Sprite iconFire;
        private static Sprite iconForce;

        internal static readonly string[] BlastTypes = { "Bludgeoning", "Acid", "Cold", "Electricity", "Fire", "Force" };
        internal static readonly string[] BlastShapes = { "Ray", "Touch", "ExplosiveOrb", "SculptCone", "SculptLine", "Chain", "EnergyAura" };

        private static readonly List<SphereTalentEntry> TalentCatalogue = new List<SphereTalentEntry>();

        internal static IReadOnlyList<SphereTalentEntry> AllTalentEntries() => TalentCatalogue;

        internal static BlueprintFeature FindTalentByToken(string token)
        {
            if (string.IsNullOrEmpty(token)) return null;
            return TalentCatalogue.FirstOrDefault(e => e.Token == token)?.GetFeature();
        }

        internal static BlueprintAbility GetCustomSlotBlueprint(string shapeId, int slotIndex)
        {
            if (string.IsNullOrEmpty(shapeId) || slotIndex < 0 || slotIndex >= CustomSlotsPerShape) return null;
            return CustomSlots.TryGetValue(shapeId, out var arr) ? arr[slotIndex] : null;
        }

        internal static Sprite GetBlastIcon(string typeId)
        {
            switch (typeId)
            {
                case "Acid": return iconAcid ?? iconBludgeon;
                case "Cold": return iconCold ?? iconBludgeon;
                case "Electricity": return iconElec ?? iconBludgeon;
                case "Fire": return iconFire ?? iconBludgeon;
                case "Force": return iconForce ?? iconBludgeon;
                default: return iconBludgeon;
            }
        }

        internal static string BlastTypeLabel(string typeId)
        {
            switch (typeId)
            {
                case "Bludgeoning": return "基础钝击";
                case "Acid": return "强酸轰击";
                case "Cold": return "霜冻轰击";
                case "Electricity": return "电流轰击";
                case "Fire": return "火焰轰击";
                case "Force": return "力场轰击";
                default: return typeId;
            }
        }

        internal static string BlastShapeLabel(string shapeId)
        {
            switch (shapeId)
            {
                case "Ray": return "远程射线";
                case "Touch": return "近战接触";
                case "ExplosiveOrb": return "爆裂球体";
                case "SculptCone": return "雕刻锥形";
                case "SculptLine": return "雕刻线形";
                case "Chain": return "链式轰击";
                case "EnergyAura": return "能量光环";
                default: return shapeId;
            }
        }

        internal static bool HasBlastType(UnitDescriptor unit, string typeId)
        {
            if (unit == null) return false;
            switch (typeId)
            {
                case "Bludgeoning": return true;
                case "Acid": return AcidBlastTalent != null && unit.HasFact(AcidBlastTalent);
                case "Cold": return FrostBlastTalent != null && unit.HasFact(FrostBlastTalent);
                case "Electricity": return ElectricBlastTalent != null && unit.HasFact(ElectricBlastTalent);
                case "Fire": return FireBlastTalent != null && unit.HasFact(FireBlastTalent);
                case "Force": return ForceBlastTalent != null && unit.HasFact(ForceBlastTalent);
                default: return false;
            }
        }

        internal static SpellDescriptor GetBlastTypeDescriptor(string typeId)
        {
            switch (typeId)
            {
                case "Acid": return SpellDescriptor.Acid;
                case "Cold": return SpellDescriptor.Cold;
                case "Electricity": return SpellDescriptor.Electricity;
                case "Fire": return SpellDescriptor.Fire;
                case "Force": return SpellDescriptor.Force;
                default: return SpellDescriptor.None;
            }
        }

        internal static SpellDescriptor GetRecipeSpellDescriptor(UnitDescriptor unit, SphereAbilityRecipe recipe)
        {
            if (recipe == null) return SpellDescriptor.None;
            string t1 = recipe.GetSelection("BlastType1", "Bludgeoning");
            if (unit != null && !HasBlastType(unit, t1))
                t1 = "Bludgeoning";

            SpellDescriptor desc = GetBlastTypeDescriptor(t1);
            bool hasAdmixture = AdmixtureTalent != null && unit != null && unit.HasFact(AdmixtureTalent);
            if (hasAdmixture)
            {
                string t2 = recipe.GetSelection("BlastType2", "");
                if (!string.IsNullOrEmpty(t2) && t2 != t1 && HasBlastType(unit, t2))
                    desc |= GetBlastTypeDescriptor(t2);
            }
            return desc;
        }

        internal static SpellDescriptor GetBlastSpellDescriptor(UnitDescriptor unit, BlueprintAbility ability)
        {
            if (unit == null || ability?.GetComponent<SphereAbilityComponent>()?.IsDestructiveBlast != true)
                return SpellDescriptor.None;
            var recipe = ResolveRecipe(unit, ability);
            return GetRecipeSpellDescriptor(unit, recipe);
        }

        internal static bool HasShape(UnitDescriptor unit, string shapeId)
        {
            if (unit == null) return false;
            switch (shapeId)
            {
                case "Ray":
                case "Touch":
                    return true;
                case "ExplosiveOrb":
                    return ExplosiveOrbTalent != null && unit.HasFact(ExplosiveOrbTalent);
                case "SculptCone":
                case "SculptLine":
                    return SculptBlastTalent != null && unit.HasFact(SculptBlastTalent);
                case "Chain":
                    return ChainBlastTalent != null && unit.HasFact(ChainBlastTalent);
                case "EnergyAura":
                    return EnergyAuraTalent != null && unit.HasFact(EnergyAuraTalent);
                default:
                    return false;
            }
        }

        internal static SphereAbilityRecipe ResolveRecipe(UnitDescriptor unit, BlueprintAbility ability, string fallbackShape = "Ray")
        {
            var part = unit?.Unit?.Get<UnitPartSpheres>();
            if (part == null) return CreateDefaultRecipe(fallbackShape);
            var comp = ability?.GetComponent<SphereAbilityComponent>();
            if (comp != null && comp.IsCustomRegisteredSlot)
            {
                var reg = part.FindRegisteredSpell(ability.AssetGuid);
                if (reg != null) return reg.GetEffectiveRecipe();
            }
            var provider = SphereWorkbenchRegistry.GetProvider(SphereIds.Destruction);
            var draft = provider != null ? part.GetDraftRecipe(unit, provider) : CreateDefaultRecipe(fallbackShape);
            if (!string.IsNullOrEmpty(fallbackShape))
            {
                var clone = draft.Clone();
                clone.TemplateKey = fallbackShape;
                return clone;
            }
            return draft;
        }

        internal static SphereAbilityRecipe CreateDefaultRecipe(string shapeId = "Ray")
        {
            var r = new SphereAbilityRecipe
            {
                SphereId = SphereIds.Destruction,
                TemplateKey = string.IsNullOrEmpty(shapeId) ? "Ray" : shapeId
            };
            r.SetSelection("BlastType1", "Bludgeoning");
            r.SetSelection("BlastType2", "");
            return r;
        }

        internal static void NormalizeRecipe(UnitDescriptor unit, SphereAbilityRecipe recipe)
        {
            if (recipe == null) return;
            recipe.SphereId = SphereIds.Destruction;
            if (string.IsNullOrEmpty(recipe.TemplateKey) || !HasShape(unit, recipe.TemplateKey))
                recipe.TemplateKey = "Ray";

            string t1 = recipe.GetSelection("BlastType1", "Bludgeoning");
            if (string.IsNullOrEmpty(t1) || !HasBlastType(unit, t1))
                t1 = "Bludgeoning";
            recipe.SetSelection("BlastType1", t1);

            bool hasAdmixture = AdmixtureTalent != null && unit != null && unit.HasFact(AdmixtureTalent);
            string t2 = recipe.GetSelection("BlastType2", "");
            if (!hasAdmixture || string.IsNullOrEmpty(t2) || t2 == t1 || !HasBlastType(unit, t2))
                recipe.SetSelection("BlastType2", "");

            if (GatherEnergyTalent == null || unit == null || !unit.HasFact(GatherEnergyTalent))
                recipe.SetFlag("GatherEnergy", false);

            if (ExplosiveOrbTalent == null || unit == null || !unit.HasFact(ExplosiveOrbTalent) || recipe.TemplateKey != "ExplosiveOrb")
                recipe.SetFlag("ExpandOrb", false);
        }

        internal static int CalculateRecipeCost(UnitDescriptor unit, SphereAbilityRecipe recipe, string overrideShape = null)
        {
            if (recipe == null) return 0;
            int cost = 0;
            if (recipe.HasFlag("EnhanceDamage")) cost += 1;
            string t1 = recipe.GetSelection("BlastType1", "Bludgeoning");
            if (t1 == "Force") cost += 1;

            string t2 = recipe.GetSelection("BlastType2", "");
            bool hasAdmixture = AdmixtureTalent != null && unit != null && unit.HasFact(AdmixtureTalent)
                && !string.IsNullOrEmpty(t2)
                && t2 != t1
                && HasBlastType(unit, t2);
            if (hasAdmixture)
            {
                cost += 1;
                if (t2 == "Force") cost += 1;
            }

            string shape = overrideShape ?? recipe.TemplateKey;
            if (shape == "SculptCone" || shape == "SculptLine" || shape == "Chain" || shape == "EnergyAura") cost += 1;
            else if (shape == "ExplosiveOrb" && recipe.HasFlag("ExpandOrb")) cost += 1;

            if (recipe.HasFlag("GatherEnergy") && GatherEnergyTalent != null && unit != null && unit.HasFact(GatherEnergyTalent))
                cost = Math.Max(0, cost - 1);

            return cost;
        }

        internal static string DescribeRecipe(UnitDescriptor unit, SphereAbilityRecipe recipe)
        {
            if (recipe == null) return BaseDesc;
            string shapeId = string.IsNullOrEmpty(recipe.TemplateKey) ? "Ray" : recipe.TemplateKey;
            int cl = SpheresRules.s_TooltipOverrideCL ?? (unit != null ? SpheresRules.GetSphereCasterLevel(unit, SphereIds.Destruction) : 1);
            bool enhanced = recipe.HasFlag("EnhanceDamage");
            int dice = enhanced ? Math.Max(2, cl) : Math.Min(10, 1 + Math.Max(0, cl - 1) / 2);
            int cost = CalculateRecipeCost(unit, recipe, shapeId);

            string t1 = recipe.GetSelection("BlastType1", "Bludgeoning");
            string t2 = recipe.GetSelection("BlastType2", "");
            string typeStr = BlastTypeLabel(t1);
            if (!string.IsNullOrEmpty(t2) && t2 != t1)
                typeStr += " + " + BlastTypeLabel(t2);

            string dmgText = shapeId == "EnergyAura" ? $"{dice} 点（最小伤害，{dice}d6 取 1）" : $"{dice}d6";
            SpellDescriptor descFlags = GetRecipeSpellDescriptor(unit, recipe);
            string descLine = descFlags != SpellDescriptor.None
                ? $"• 法术描述符：{UIUtilityTexts.GetSpellDescriptor(descFlags)}\n"
                : "";

            return $"破坏魔域自定义法术\n" +
                   $"• 形状：{BlastShapeLabel(shapeId)}\n" +
                   $"• 轰击类型：{typeStr}\n" +
                   descLine +
                   $"• 伤害：{dmgText}\n" +
                   $"• 魔力点消耗：{cost} SP";
        }

        internal static DestructionBlastPreset ResolvePreset(UnitDescriptor unit, BlueprintAbility ability)
        {
            var r = ResolveRecipe(unit, ability);
            return new DestructionBlastPreset
            {
                ShapeId = r.TemplateKey,
                BlastType1 = r.GetSelection("BlastType1", "Bludgeoning"),
                BlastType2 = r.GetSelection("BlastType2", ""),
                EnhanceDamage = r.HasFlag("EnhanceDamage"),
                GatherEnergy = r.HasFlag("GatherEnergy"),
                ExpandOrb = r.HasFlag("ExpandOrb")
            };
        }

        internal static int CalculatePresetCost(UnitDescriptor unit, DestructionBlastPreset preset, string overrideShape = null)
        {
            if (preset == null) return 0;
            var r = new SphereAbilityRecipe
            {
                SphereId = SphereIds.Destruction,
                TemplateKey = overrideShape ?? preset.ShapeId
            };
            r.SetSelection("BlastType1", preset.BlastType1);
            r.SetSelection("BlastType2", preset.BlastType2);
            r.SetFlag("EnhanceDamage", preset.EnhanceDamage);
            r.SetFlag("GatherEnergy", preset.GatherEnergy);
            r.SetFlag("ExpandOrb", preset.ExpandOrb);
            return CalculateRecipeCost(unit, r, overrideShape);
        }

        internal static string DescribePreset(UnitDescriptor unit, DestructionBlastPreset preset, string shapeId)
        {
            if (preset == null) return BaseDesc;
            var r = new SphereAbilityRecipe
            {
                SphereId = SphereIds.Destruction,
                TemplateKey = shapeId
            };
            r.SetSelection("BlastType1", preset.BlastType1);
            r.SetSelection("BlastType2", preset.BlastType2);
            r.SetFlag("EnhanceDamage", preset.EnhanceDamage);
            r.SetFlag("GatherEnergy", preset.GatherEnergy);
            r.SetFlag("ExpandOrb", preset.ExpandOrb);
            return DescribeRecipe(unit, r);
        }

        internal const Metamagic SphereAvailableMetamagic =
            Metamagic.Empower | Metamagic.Maximize | Metamagic.Quicken | Metamagic.Extend |
            Metamagic.Reach | Metamagic.CompletelyNormal | Metamagic.Persistent |
            Metamagic.Selective | Metamagic.Bolstered | Metamagic.Piercing | Metamagic.Intensified |
            PsychicCasting.Logical | TopplingSpell.Metamagic;

        private const string BaseDesc =
            "当你获得破坏魔域时，你获得「破坏轰击」。\n" +
            "以一个标准动作，你可以通过近战或远程接触攻击对近距（25尺 + 5尺/2CL）内的一个目标释放破坏轰击，造成 1d6 钝击伤害（每奇数施法者等级额外 +1d6，19 级达到 10d6）。\n" +
            "使用时可选择消耗 1 魔力点，将伤害提升至每施法者等级 1d6（至少 2d6）。破坏轰击受法术抗力影响。\n" +
            "可在魔域工作台（法术书界面按钮或 F8）中自由组合轰击形态、类型与增幅，并自定义命名登录至法术书（0~10 环）。";

        internal static void Register(BlueprintsCache cache)
        {
            EnsureCatalogueInitialized();
            SphereWorkbenchRegistry.RegisterProvider(new DestructionWorkbenchProvider());

            if (cache.Load(Id("DestructionSphereFeature")) is BlueprintFeature existing)
            {
                BaseFeature = existing;
                BlastParent = cache.Load(Id("DestructiveBlastParent")) as BlueprintAbility;
                BlastRay = cache.Load(Id("DestructiveBlastRay")) as BlueprintAbility;
                BlastTouch = cache.Load(Id("DestructiveBlastTouch")) as BlueprintAbility;
                BlastOrb = cache.Load(Id("DestructiveBlastOrb")) as BlueprintAbility;
                BlastCone = cache.Load(Id("DestructiveBlastCone")) as BlueprintAbility;
                BlastLine = cache.Load(Id("DestructiveBlastLine")) as BlueprintAbility;
                BlastChain = cache.Load(Id("DestructiveBlastChain")) as BlueprintAbility;
                BlastEnergyAura = cache.Load(Id("DestructiveBlastEnergyAura")) as BlueprintAbility;
                AcidBlastTalent = cache.Load(Id("DestructionTalentAcid")) as BlueprintFeature;
                FrostBlastTalent = cache.Load(Id("DestructionTalentFrost")) as BlueprintFeature;
                ElectricBlastTalent = cache.Load(Id("DestructionTalentElectric")) as BlueprintFeature;
                FireBlastTalent = cache.Load(Id("DestructionTalentFire")) as BlueprintFeature;
                ForceBlastTalent = cache.Load(Id("DestructionTalentForce")) as BlueprintFeature;
                SculptBlastTalent = cache.Load(Id("DestructionTalentSculpt")) as BlueprintFeature;
                ExplosiveOrbTalent = cache.Load(Id("DestructionTalentExplosiveOrb")) as BlueprintFeature;
                ChainBlastTalent = cache.Load(Id("DestructionTalentChain")) as BlueprintFeature;
                EnergyAuraTalent = cache.Load(Id("DestructionTalentEnergyAura")) as BlueprintFeature;
                ExtendedRangeTalent = cache.Load(Id("DestructionTalentExtendedRange")) as BlueprintFeature;
                GatherEnergyTalent = cache.Load(Id("DestructionTalentGatherEnergy")) as BlueprintFeature;
                AdmixtureTalent = cache.Load(Id("DestructionTalentAdmixture")) as BlueprintFeature;
                CascadeFailureTalent = cache.Load(Id("DestructionTalentCascadeFailure")) as BlueprintFeature;
                CraftedBlastTalent = cache.Load(Id("DestructionTalentCraftedBlast")) as BlueprintFeature;
                FocusedBlastTalent = cache.Load(Id("DestructionTalentFocusedBlast")) as BlueprintFeature;
                AcidDotBuff = cache.Load(Id("DestructionAcidDotBuff")) as BlueprintBuff;
                FrostStaggeredBuff = cache.Load(Id("DestructionFrostStaggeredBuff")) as BlueprintBuff;
                ElectricMetalDebuff = cache.Load(Id("DestructionElectricMetalDebuff")) as BlueprintBuff;
                FireBurningBuff = cache.Load(Id("DestructionFireBurningBuff")) as BlueprintBuff;
                ForceProneBuff = cache.Load(Id("DestructionForceProneBuff")) as BlueprintBuff;
                CascadeFailureDebuff = cache.Load(Id("DestructionCascadeFailureDebuff")) as BlueprintBuff;
                EnergyAuraBuff = cache.Load(Id("DestructionEnergyAuraBuff")) as BlueprintBuff;

                foreach (var shapeId in BlastShapes)
                {
                    var arr = new BlueprintAbility[CustomSlotsPerShape];
                    for (int i = 0; i < CustomSlotsPerShape; i++)
                        arr[i] = cache.Load(Id($"DestructionCustom_{shapeId}_{i}")) as BlueprintAbility;
                    CustomSlots[shapeId] = arr;
                }
                return;
            }

            var f = new PsychicAssets(cache);
            var fireball = f.Native<BlueprintAbility>(FireballIconId);
            var fireRay = f.Native<BlueprintAbility>(FireDomainRayId);
            var scorchingRay = f.Native<BlueprintAbility>(FireRayId);
            var lightningBolt = f.Native<BlueprintAbility>(LightningBoltId);
            var silverDarts = f.Native<BlueprintAbility>(SilverDartsId);
            var acidRay = f.Native<BlueprintAbility>(AcidRayId);
            var coldRay = f.Native<BlueprintAbility>(ColdRayId);
            var elecRay = f.Native<BlueprintAbility>(ElecRayId);
            var coneProj = f.Native<BlueprintProjectile>(ConeLineProjectileId);
            var chainLightning = f.Native<BlueprintAbility>(ChainLightningId);
            var touchWeapon = f.Native<BlueprintItemWeapon>(TouchWeaponId);
            var nativeBurn = f.Native<BlueprintBuff>(BurningBuffId);

            iconBludgeon = fireRay.Icon;
            iconAcid = acidRay.Icon;
            iconCold = coldRay.Icon;
            iconElec = elecRay.Icon;
            iconFire = fireball.Icon;
            iconForce = fireRay.Icon;

            // 1. Status buffs for blast types (keep buff icons for combat status bar clarity)
            AcidDotBuff = f.Buff("DestructionAcidDotBuff", "强酸腐蚀", "受到强酸轰击腐蚀，下回合开始时承受额外强酸伤害。",
                new DestructionAcidDotComponent { name = "DestructionAcidDotComp" });
            AcidDotBuff.Stacking = StackingType.Replace;
            if (acidRay.Icon != null) Set(AcidDotBuff, "m_Icon", acidRay.Icon);

            FrostStaggeredBuff = f.Buff("DestructionFrostStaggeredBuff", "霜冻恍惚", "受到霜冻轰击影响而恍惚 1 轮。",
                new AddCondition { name = "DestructionFrostStaggeredCond", Condition = UnitCondition.Staggered },
                new SpellDescriptorComponent { name = "DestructionFrostStaggeredDesc", Descriptor = SpellDescriptor.Cold });
            FrostStaggeredBuff.Stacking = StackingType.Replace;
            if (coldRay.Icon != null) Set(FrostStaggeredBuff, "m_Icon", coldRay.Icon);

            ElectricMetalDebuff = f.Buff("DestructionElectricMetalDebuff", "感电失衡", "因穿戴金属护甲受到电流轰击，AC 与豁免检定受到 -3 减值。",
                new AddStatBonus { name = "DestructionElecAC", Stat = StatType.AC, Value = -3, Descriptor = ModifierDescriptor.UntypedStackable },
                new AddStatBonus { name = "DestructionElecFort", Stat = StatType.SaveFortitude, Value = -3, Descriptor = ModifierDescriptor.UntypedStackable },
                new AddStatBonus { name = "DestructionElecRef", Stat = StatType.SaveReflex, Value = -3, Descriptor = ModifierDescriptor.UntypedStackable },
                new AddStatBonus { name = "DestructionElecWill", Stat = StatType.SaveWill, Value = -3, Descriptor = ModifierDescriptor.UntypedStackable });
            ElectricMetalDebuff.Stacking = StackingType.Replace;
            if (elecRay.Icon != null) Set(ElectricMetalDebuff, "m_Icon", elecRay.Icon);

            FireBurningBuff = f.Clone(nativeBurn, "DestructionFireBurningBuff", "火焰燃烧", "被火焰轰击点燃，每回合承受 1d6 火焰伤害，每轮可进行反射豁免扑灭。");
            FireBurningBuff.Stacking = StackingType.Replace;

            ForceProneBuff = f.Buff("DestructionForceProneBuff", "力场击倒", "被力场轰击击倒在地。",
                new AddCondition { name = "DestructionForceProneCond", Condition = UnitCondition.Prone });
            ForceProneBuff.Stacking = StackingType.Replace;
            if (fireRay.Icon != null) Set(ForceProneBuff, "m_Icon", fireRay.Icon);

            CascadeFailureDebuff = f.Buff("DestructionCascadeFailureDebuff", "倾泻破灭",
                "因受到破坏轰击伤害，在施法者下一轮结束前，对其破坏轰击的所有豁免检定承受 -1 减值（可叠加）。",
                new DestructionCascadeFailureComponent { name = "DestructionCascadeFailureComp" });
            CascadeFailureDebuff.Stacking = StackingType.Stack;
            if (fireball.Icon != null) Set(CascadeFailureDebuff, "m_Icon", fireball.Icon);

            EnergyAuraBuff = f.Buff("DestructionEnergyAuraBuff", "能量光环",
                "环绕破坏能量光环，持续相当于施法主属性调整值轮（至少 1 轮，可受延时超魔影响）。每回合结束时对周围 5 尺 + 5 尺/10 施法者等级内的敌对生物造成破坏轰击最小伤害（反射豁免可完全抵消）。",
                new DestructionEnergyAuraComponent { name = "DestructionEnergyAuraComp" });
            EnergyAuraBuff.Stacking = StackingType.Replace;
            if (fireball.Icon != null) Set(EnergyAuraBuff, "m_Icon", fireball.Icon);

            // 2. Destructive Blast delivery templates
            var scorchingDeliver = scorchingRay.GetComponent<AbilityDeliverProjectile>();
            var rayProj = scorchingDeliver != null
                ? CopyData(scorchingDeliver)
                : CopyData(fireRay.GetComponent<AbilityDeliverProjectile>());
            var rayProjRefs = Get(rayProj, "m_Projectiles") as BlueprintProjectileReference[];
            if (rayProjRefs != null && rayProjRefs.Length > 1)
                Set(rayProj, "m_Projectiles", new[] { rayProjRefs[0] });
            rayProj.UseMaxProjectilesCount = false;
            rayProj.DelayBetweenProjectiles = 0f;

            BlastRay = MakeBlastVariant(f, "DestructiveBlastRay", "破坏轰击：远程射线", BaseDesc, fireRay.Icon,
                AbilityRange.Close, isAoE: false, shapeId: "Ray", requiredFeature: null,
                isCustomSlot: false, slotIndex: -1, rayProj);
            BlastRay.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Directional;
            BlastRay.CanTargetEnemies = true;
            BlastRay.CanTargetFriends = true;
            BlastRay.CanTargetSelf = false;

            var touchDelivery = new AbilityDeliverTouch { name = "DestructiveBlastTouchDelivery" };
            Set(touchDelivery, "m_TouchWeapon", Ref<BlueprintItemWeaponReference>(touchWeapon));
            BlastTouch = MakeBlastVariant(f, "DestructiveBlastTouch", "破坏轰击：近战接触", BaseDesc, fireRay.Icon,
                AbilityRange.Touch, isAoE: false, shapeId: "Touch", requiredFeature: null,
                isCustomSlot: false, slotIndex: -1, touchDelivery);
            BlastTouch.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Touch;
            BlastTouch.CanTargetEnemies = true;
            BlastTouch.CanTargetFriends = true;
            BlastTouch.CanTargetSelf = false;

            // 3. Base Feature & Talents (NO icons on passive sphere/talent features)
            var variantsComp = new AbilityVariants { name = "DestructiveBlastVariants" };
            BlastParent = f.Ability("DestructiveBlastParent", "破坏轰击", BaseDesc,
                AbilityType.Spell, UnitCommand.CommandType.Standard, AbilityRange.Close,
                variantsComp,
                new SpellComponent { name = "DestructiveBlastParentSpell", School = SpellSchool.Evocation },
                new SphereAbilityComponent { name = "DestructiveBlastParentSphere", SphereId = SphereIds.Destruction, IsDestructiveBlast = true });
            BlastParent.CanTargetEnemies = true;
            BlastParent.CanTargetFriends = true;
            BlastParent.CanTargetPoint = true;
            BlastParent.EffectOnEnemy = AbilityEffectOnUnit.Harmful;
            BlastParent.EffectOnAlly = AbilityEffectOnUnit.Harmful;
            BlastParent.SpellResistance = true;
            BlastParent.AvailableMetamagic = SphereAvailableMetamagic;
            if (fireball.Icon != null) Set(BlastParent, "m_Icon", fireball.Icon);

            BaseFeature = f.Feature("DestructionSphereFeature", "破坏魔域", BaseDesc,
                new DestructionBaseSpellSyncComponent { name = "DestructionBaseSpellSync" });
            BaseFeature.IsClassFeature = true;
            BaseFeature.Groups = new[] { FeatureGroup.Feat };

            var reqBase = new PrerequisiteFeature { name = "ReqDestructionBase", Group = Prerequisite.GroupType.All };
            Set(reqBase, "m_Feature", Ref<BlueprintFeatureReference>(BaseFeature));

            AcidBlastTalent = MakeTalent(f, "DestructionTalentAcid", "强酸轰击（轰击类型）",
                "将破坏轰击改为造成强酸伤害。任何被你的强酸轰击伤害的生物在下一回合承受每伤害骰 1 点强酸伤害。",
                reqBase);

            FrostBlastTalent = MakeTalent(f, "DestructionTalentFrost", "霜冻轰击（轰击类型）",
                "将破坏轰击改为造成寒冷伤害。任何被霜冻轰击伤害的生物必须进行强韧豁免，未通过则恍惚 1 轮。",
                reqBase);

            ElectricBlastTalent = MakeTalent(f, "DestructionTalentElectric", "电流轰击（轰击类型）",
                "将破坏轰击改为造成电击伤害。此轰击在攻击穿金属盔甲或主要由金属组成的敌人，或此类敌人对此轰击进行豁免检定时，承受 -3 减值。",
                reqBase);

            FireBlastTalent = MakeTalent(f, "DestructionTalentFire", "火焰轰击（轰击类型）",
                "将破坏轰击改为造成火焰伤害。受到火焰轰击伤害的目标必须进行反射豁免，未通过则被点燃（每回合 1d6 火焰伤害）。",
                reqBase);

            ForceBlastTalent = MakeTalent(f, "DestructionTalentForce", "力场轰击（轰击类型）",
                "消耗 +1 魔力点，将破坏轰击改为造成力场伤害。任何被力场轰击伤害的生物必须进行反射豁免，未通过则倒地。",
                reqBase);

            SculptBlastTalent = MakeTalent(f, "DestructionTalentSculpt", "雕刻轰击（轰击形状）",
                "消耗 +1 魔力点，将破坏轰击变为近距（30 尺）锥形或中距（60 尺）线形（以自己为起点）。无需攻击检定，范围内目标可进行反射豁免减半。",
                reqBase);

            ExplosiveOrbTalent = MakeTalent(f, "DestructionTalentExplosiveOrb", "爆裂球体（轰击形状）",
                "在射程内任意一点引发 5 尺半径破坏轰击爆炸；可消耗 +1 魔力点将爆炸半径提升至 10 尺 + 5 尺/施法者等级。范围内目标可进行反射豁免减半。",
                reqBase);

            ExtendedRangeTalent = f.Feature("DestructionTalentExtendedRange", "轰击及远",
                "将你的破坏轰击射程提升 1 档（近距→中距→远距）。可多次选取（最多 2 次），效果叠加。",
                CopyData(reqBase));
            ExtendedRangeTalent.Ranks = 2;
            ExtendedRangeTalent.Groups = new[] { FeatureGroup.Feat };

            GatherEnergyTalent = MakeTalent(f, "DestructionTalentGatherEnergy", "聚集能量",
                "将破坏轰击的施法时间提升 1 档（标准动作→整轮动作），使本次破坏轰击的魔力点消耗降低 1 点（最低 0 点）。",
                reqBase);

            AdmixtureTalent = MakeTalent(f, "DestructionTalentAdmixture", "混合轰击（轰击类型）",
                "额外消耗 1 魔力点，在一次破坏轰击中同时应用两种轰击类型（伤害各占一半，并同时附加两者的效果）。",
                reqBase);

            CascadeFailureTalent = MakeTalent(f, "DestructionTalentCascadeFailure", "倾泻破灭",
                "当一个生物因你的破坏轰击受到伤害，在你的下一轮结束前，其对你的破坏轰击的所有豁免检定承受 -1 减值。如果目标在同一轮内多次受到你的破坏轰击伤害，此减值会叠加。",
                reqBase);

            CraftedBlastTalent = MakeTalent(f, "DestructionTalentCraftedBlast", "调整轰击",
                "当你使用未受轰击类型天赋修正的破坏轰击时，此轰击的伤害类型视为钝击、穿刺和挥砍，并且将所有骰出的 1 或 2 视为 3。",
                reqBase);

            FocusedBlastTalent = MakeTalent(f, "DestructionTalentFocusedBlast", "收束轰击",
                "当破坏轰击不被轰击形状天赋修正时，破坏轰击的每一个伤害骰都获得 +1 的额外伤害奖励。",
                reqBase);

            ChainBlastTalent = MakeTalent(f, "DestructionTalentChain", "链式轰击（轰击形状）",
                "额外消耗 1 魔力点，对至多 1 + 1/2 施法者等级（至少 2 个）目标依次进行远程接触攻击（每目标间距不超过 10 尺 + 5 尺/5 施法者等级，每个目标最多攻击 1 次）。若未命中、被法术抗力抵消或因豁免/免疫未能造成伤害，则链条中断。",
                reqBase);

            EnergyAuraTalent = MakeTalent(f, "DestructionTalentEnergyAura", "能量光环（轰击形状）",
                "以移动动作消耗 1 魔力点开启破坏能量光环，持续相当于施法主属性调整值轮。每回合结束时对自身周围 5 尺 + 5 尺/10 施法者等级内的所有敌对生物造成等同于破坏轰击最小伤害的伤害（反射豁免可完全抵消）。同时只能激活一个能量光环。",
                reqBase);

            // AoE Variants
            var fireballDeliverSrc = fireball.GetComponent<AbilityDeliverProjectile>();
            var orbProj = fireballDeliverSrc != null ? CopyData(fireballDeliverSrc) : null;
            if (orbProj != null)
            {
                orbProj.name = "DestructiveBlastOrbProjectile";
                orbProj.NeedAttackRoll = false;
                orbProj.UseMaxProjectilesCount = false;
                orbProj.DelayBetweenProjectiles = 0f;
            }
            var orbTargets = new AbilityTargetsAround { name = "DestructiveBlastOrbTargets" };
            Set(orbTargets, "m_Radius", new Feet(5));
            SetEnum(orbTargets, "m_TargetType", "Any");
            Set(orbTargets, "m_Condition", new ConditionsChecker { Conditions = Array.Empty<Condition>() });
            var orbComps = orbProj != null
                ? new BlueprintComponent[] { orbProj, orbTargets }
                : new BlueprintComponent[] { orbTargets };
            BlastOrb = MakeBlastVariant(f, "DestructiveBlastOrb", "破坏轰击：爆裂球体",
                "在目标点引爆破坏轰击（默认 5 尺半径，开启扩展后为 10 尺 + 5 尺/CL），范围内目标可进行反射豁免减半。",
                fireball.Icon, AbilityRange.Close, isAoE: true, shapeId: "ExplosiveOrb", requiredFeature: ExplosiveOrbTalent,
                isCustomSlot: false, slotIndex: -1, orbComps);
            BlastOrb.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Directional;
            BlastOrb.CanTargetPoint = true;
            BlastOrb.CanTargetEnemies = true;
            BlastOrb.CanTargetFriends = true;
            BlastOrb.CanTargetSelf = true;

            var coneDeliverSrc = silverDarts.GetComponent<AbilityDeliverProjectile>();
            if (coneDeliverSrc != null && coneDeliverSrc.Length.Meters > 0.1f)
                s_NativeConeBaseMeters = coneDeliverSrc.Length.Meters;
            var coneDelivery = coneDeliverSrc != null
                ? CopyData(coneDeliverSrc)
                : new AbilityDeliverProjectile { name = "DestructiveBlastConeDelivery" };
            coneDelivery.name = "DestructiveBlastConeDelivery";
            coneDelivery.Type = AbilityProjectileType.Cone;
            Set(coneDelivery, "m_Length", new Feet(30));
            Set(coneDelivery, "m_LineWidth", new Feet(5));
            if (coneDeliverSrc == null)
                Set(coneDelivery, "m_Projectiles", new[] { Ref<BlueprintProjectileReference>(coneProj) });
            BlastCone = MakeBlastVariant(f, "DestructiveBlastCone", "破坏轰击：雕刻锥形",
                "消耗 +1 魔力点，释放 30 尺锥形破坏轰击。无需攻击检定，范围内目标可进行反射豁免减半。",
                fireball.Icon, AbilityRange.Projectile, isAoE: true, shapeId: "SculptCone", requiredFeature: SculptBlastTalent,
                isCustomSlot: false, slotIndex: -1, coneDelivery);
            BlastCone.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Directional;
            BlastCone.CanTargetPoint = true;
            BlastCone.CanTargetEnemies = true;
            BlastCone.CanTargetFriends = true;

            var lineDeliverSrc = lightningBolt.GetComponent<AbilityDeliverProjectile>();
            if (lineDeliverSrc != null && lineDeliverSrc.Length.Meters > 0.1f)
                s_NativeLineBaseMeters = lineDeliverSrc.Length.Meters;
            var lineDelivery = lineDeliverSrc != null
                ? CopyData(lineDeliverSrc)
                : new AbilityDeliverProjectile { name = "DestructiveBlastLineDelivery" };
            lineDelivery.name = "DestructiveBlastLineDelivery";
            lineDelivery.Type = AbilityProjectileType.Line;
            Set(lineDelivery, "m_Length", new Feet(60));
            Set(lineDelivery, "m_LineWidth", new Feet(5));
            if (lineDeliverSrc == null)
                Set(lineDelivery, "m_Projectiles", new[] { Ref<BlueprintProjectileReference>(coneProj) });
            BlastLine = MakeBlastVariant(f, "DestructiveBlastLine", "破坏轰击：雕刻线形",
                "消耗 +1 魔力点，释放 60 尺线形破坏轰击。无需攻击检定，范围内目标可进行反射豁免减半。",
                fireball.Icon, AbilityRange.Projectile, isAoE: true, shapeId: "SculptLine", requiredFeature: SculptBlastTalent,
                isCustomSlot: false, slotIndex: -1, lineDelivery);
            BlastLine.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Directional;
            BlastLine.CanTargetPoint = true;
            BlastLine.CanTargetEnemies = true;
            BlastLine.CanTargetFriends = true;

            var chainSrc = chainLightning.GetComponent<AbilityDeliverChain>();
            BlueprintProjectile chainFirstProj = chainSrc?.ProjectileFirst ?? (rayProjRefs != null && rayProjRefs.Length > 0 ? rayProjRefs[0]?.Get() : null);
            BlueprintProjectile chainJumpProj = chainSrc?.Projectile ?? chainFirstProj;
            var chainDelivery = new AbilityDeliverDestructionChain
            {
                name = "DestructiveBlastChainDelivery",
                ProjectileFirstRef = Ref<BlueprintProjectileReference>(chainFirstProj),
                ProjectileRef = Ref<BlueprintProjectileReference>(chainJumpProj)
            };
            BlastChain = MakeBlastVariant(f, "DestructiveBlastChain", "破坏轰击：链式轰击",
                "消耗 +1 魔力点，对至多 1 + 1/2 CL（至少 2 个）目标依次进行远程接触攻击（间距不超过 10 尺 + 5 尺/5 CL）。未命中、被法术抗力抵消或未造成伤害时链条中断。",
                elecRay.Icon ?? fireball.Icon, AbilityRange.Close, isAoE: false, shapeId: "Chain", requiredFeature: ChainBlastTalent,
                isCustomSlot: false, slotIndex: -1, chainDelivery);
            BlastChain.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Directional;
            BlastChain.CanTargetEnemies = true;
            BlastChain.CanTargetFriends = true;
            BlastChain.CanTargetSelf = false;

            BlastEnergyAura = MakeBlastVariant(f, "DestructiveBlastEnergyAura", "破坏轰击：能量光环",
                "以移动动作消耗 +1 魔力点开启破坏能量光环，每回合结束时对 5 尺 + 5 尺/10 CL 内敌对目标造成最小破坏轰击伤害（反射豁免可抵消），持续施法主属性调整值轮。",
                fireball.Icon, AbilityRange.Personal, isAoE: false, shapeId: "EnergyAura", requiredFeature: EnergyAuraTalent,
                isCustomSlot: false, slotIndex: -1);
            BlastEnergyAura.ActionType = UnitCommand.CommandType.Move;
            BlastEnergyAura.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Self;
            BlastEnergyAura.CanTargetEnemies = false;
            BlastEnergyAura.CanTargetFriends = false;
            BlastEnergyAura.CanTargetPoint = false;
            BlastEnergyAura.CanTargetSelf = true;
            BlastEnergyAura.EffectOnEnemy = AbilityEffectOnUnit.None;
            BlastEnergyAura.EffectOnAlly = AbilityEffectOnUnit.Helpful;
            BlastEnergyAura.SpellResistance = false;

            var children = new[] { BlastRay, BlastTouch, BlastOrb, BlastCone, BlastLine, BlastChain, BlastEnergyAura };
            Set(variantsComp, "m_Variants", children.Select(Ref<BlueprintAbilityReference>).ToArray());
            foreach (var child in children)
                Set(child, "m_Parent", Ref<BlueprintAbilityReference>(BlastParent));

            // 4. Pre-register custom spellbook slots (Spell type) for each shape
            CustomSlots.Clear();
            foreach (var shapeId in BlastShapes)
            {
                var arr = new BlueprintAbility[CustomSlotsPerShape];
                for (int i = 0; i < CustomSlotsPerShape; i++)
                {
                    BlueprintComponent[] deliveries = null;
                    AbilityRange rng = AbilityRange.Close;
                    bool isAoE = false;
                    bool canTargetPoint = false;
                    bool canTargetSelf = false;
                    Sprite slotIcon = fireball.Icon;

                    if (shapeId == "Ray")
                    {
                        deliveries = new BlueprintComponent[] { CopyData(rayProj) };
                        slotIcon = fireRay.Icon;
                    }
                    else if (shapeId == "Touch")
                    {
                        deliveries = new BlueprintComponent[] { CopyData(touchDelivery) };
                        rng = AbilityRange.Touch;
                        slotIcon = fireRay.Icon;
                    }
                    else if (shapeId == "ExplosiveOrb")
                    {
                        deliveries = orbProj != null
                            ? new BlueprintComponent[] { CopyData(orbProj), CopyData(orbTargets) }
                            : new BlueprintComponent[] { CopyData(orbTargets) };
                        isAoE = true;
                        canTargetPoint = true;
                        canTargetSelf = true;
                    }
                    else if (shapeId == "SculptCone")
                    {
                        deliveries = new BlueprintComponent[] { CopyData(coneDelivery) };
                        rng = AbilityRange.Projectile;
                        isAoE = true;
                        canTargetPoint = true;
                    }
                    else if (shapeId == "SculptLine")
                    {
                        deliveries = new BlueprintComponent[] { CopyData(lineDelivery) };
                        rng = AbilityRange.Projectile;
                        isAoE = true;
                        canTargetPoint = true;
                    }
                    else if (shapeId == "Chain")
                    {
                        deliveries = new BlueprintComponent[] { CopyData(chainDelivery) };
                        slotIcon = elecRay.Icon ?? fireball.Icon;
                    }
                    else // EnergyAura
                    {
                        deliveries = null;
                        rng = AbilityRange.Personal;
                        canTargetSelf = true;
                    }

                    var slotAb = deliveries != null
                        ? MakeBlastVariant(f, $"DestructionCustom_{shapeId}_{i}",
                            $"自定义破坏轰击 ({BlastShapeLabel(shapeId)} #{i + 1})",
                            BaseDesc, slotIcon, rng, isAoE, shapeId, requiredFeature: null,
                            isCustomSlot: true, slotIndex: i, deliveries)
                        : MakeBlastVariant(f, $"DestructionCustom_{shapeId}_{i}",
                            $"自定义破坏轰击 ({BlastShapeLabel(shapeId)} #{i + 1})",
                            BaseDesc, slotIcon, rng, isAoE, shapeId, requiredFeature: null,
                            isCustomSlot: true, slotIndex: i);
                    slotAb.Type = AbilityType.Spell;
                    if (shapeId == "EnergyAura")
                    {
                        slotAb.ActionType = UnitCommand.CommandType.Move;
                        slotAb.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Self;
                        slotAb.CanTargetEnemies = false;
                        slotAb.CanTargetFriends = false;
                        slotAb.CanTargetPoint = false;
                        slotAb.CanTargetSelf = true;
                        slotAb.EffectOnEnemy = AbilityEffectOnUnit.None;
                        slotAb.EffectOnAlly = AbilityEffectOnUnit.Helpful;
                        slotAb.SpellResistance = false;
                    }
                    else
                    {
                        slotAb.Animation = shapeId == "Touch"
                            ? UnitAnimationActionCastSpell.CastAnimationStyle.Touch
                            : UnitAnimationActionCastSpell.CastAnimationStyle.Directional;
                        slotAb.CanTargetEnemies = true;
                        slotAb.CanTargetFriends = true;
                        slotAb.CanTargetPoint = canTargetPoint;
                        slotAb.CanTargetSelf = canTargetSelf;
                    }
                    arr[i] = slotAb;
                }
                CustomSlots[shapeId] = arr;
            }

            foreach (var bp in f.Assets.Values)
                PsychicRepairComponents.UniqueNames(bp);
            f.Enable();
            foreach (var bp in f.Assets.Values)
                if (cache.Load(bp.AssetGuid) == null)
                    cache.AddCachedBlueprint(bp.AssetGuid, bp);

            SpheresCore.SyncTalentSelections();
        }

        private static void EnsureCatalogueInitialized()
        {
            if (TalentCatalogue.Count > 0) return;
            bool HasBase(UnitDescriptor u) => u != null && BaseFeature != null && u.HasFact(BaseFeature);

            void AddEntry(SphereTalentEntry entry)
            {
                TalentCatalogue.Add(entry);
                SphereTalentRegistry.Register(entry);
            }

            AddEntry(new SphereTalentEntry("DestructionSphereFeature", SphereIds.Destruction, "破坏魔域（基础）",
                "解锁破坏魔域与基础破坏轰击能力。", () => BaseFeature, u => u != null && !HasBase(u)));
            AddEntry(new SphereTalentEntry("DestructionTalentAcid", SphereIds.Destruction, "强酸轰击（轰击类型）",
                "将破坏轰击改为造成强酸伤害，下回合额外承受每骰 1 点强酸伤害。", () => AcidBlastTalent, HasBase));
            AddEntry(new SphereTalentEntry("DestructionTalentFrost", SphereIds.Destruction, "霜冻轰击（轰击类型）",
                "将破坏轰击改为造成寒冷伤害，强韧豁免未通过则恍惚 1 轮。", () => FrostBlastTalent, HasBase));
            AddEntry(new SphereTalentEntry("DestructionTalentElectric", SphereIds.Destruction, "电流轰击（轰击类型）",
                "将破坏轰击改为造成电击伤害，穿金属盔甲或主要由金属组成的敌人对抗此轰击承受 -3 减值。", () => ElectricBlastTalent, HasBase));
            AddEntry(new SphereTalentEntry("DestructionTalentFire", SphereIds.Destruction, "火焰轰击（轰击类型）",
                "将破坏轰击改为造成火焰伤害，反射豁免未通过则被点燃（每轮 1d6）。", () => FireBlastTalent, HasBase));
            AddEntry(new SphereTalentEntry("DestructionTalentForce", SphereIds.Destruction, "力场轰击（轰击类型）",
                "消耗 +1 SP 造成力场伤害，反射豁免未通过则倒地。", () => ForceBlastTalent, HasBase));
            AddEntry(new SphereTalentEntry("DestructionTalentSculpt", SphereIds.Destruction, "雕刻轰击（轰击形状）",
                "消耗 +1 SP 将轰击变为 30 尺锥形或 60 尺线形（反射减半）。", () => SculptBlastTalent, HasBase));
            AddEntry(new SphereTalentEntry("DestructionTalentExplosiveOrb", SphereIds.Destruction, "爆裂球体（轰击形状）",
                "在目标点引发 5 尺半径爆炸（反射减半），可 +1 SP 扩展为 10 尺 + 5 尺/CL。", () => ExplosiveOrbTalent, HasBase));
            AddEntry(new SphereTalentEntry("DestructionTalentChain", SphereIds.Destruction, "链式轰击（轰击形状）",
                "额外消耗 1 SP，对至多 1 + 1/2 CL（至少 2 个）目标依次进行远程接触攻击（间距不超过 10 尺 + 5 尺/5 CL），未命中、被抗力或未造成伤害则中断。", () => ChainBlastTalent, HasBase));
            AddEntry(new SphereTalentEntry("DestructionTalentEnergyAura", SphereIds.Destruction, "能量光环（轰击形状）",
                "移动动作 +1 SP 开启，每回合结束对 5 尺 + 5 尺/10 CL 内敌对生物造成最小轰击伤害（反射豁免抵消），持续施法主属性调整值轮。", () => EnergyAuraTalent, HasBase));
            AddEntry(new SphereTalentEntry("DestructionTalentExtendedRange", SphereIds.Destruction, "轰击及远（可学 2 次）",
                "将破坏轰击射程提升 1 档（近距→中距→远距），最多可学 2 次。", () => ExtendedRangeTalent, HasBase));
            AddEntry(new SphereTalentEntry("DestructionTalentGatherEnergy", SphereIds.Destruction, "聚集能量",
                "施法时间提升为整轮动作，使本次轰击魔力点消耗 -1（最低 0）。", () => GatherEnergyTalent, HasBase));
            AddEntry(new SphereTalentEntry("DestructionTalentAdmixture", SphereIds.Destruction, "混合轰击（轰击类型）",
                "额外消耗 +1 SP，同时融合两种轰击类型（伤害各半、效果叠加）。", () => AdmixtureTalent, HasBase));
            AddEntry(new SphereTalentEntry("DestructionTalentCascadeFailure", SphereIds.Destruction, "倾泻破灭",
                "目标因破坏轰击受伤后，在你的下一轮结束前对你破坏轰击的豁免承受 -1 减值（可叠加）。", () => CascadeFailureTalent, HasBase));
            AddEntry(new SphereTalentEntry("DestructionTalentCraftedBlast", SphereIds.Destruction, "调整轰击",
                "未受轰击类型天赋修正的破坏轰击视为钝击、穿刺与挥砍伤害，且骰出的 1 或 2 视为 3。", () => CraftedBlastTalent, HasBase));
            AddEntry(new SphereTalentEntry("DestructionTalentFocusedBlast", SphereIds.Destruction, "收束轰击",
                "未受轰击形状天赋修正的破坏轰击每个伤害骰获得 +1 额外伤害。", () => FocusedBlastTalent, HasBase));
        }

        private static BlueprintFeature MakeTalent(PsychicAssets f, string token, string name, string desc, Prerequisite req)
        {
            var feat = f.Feature(token, name, desc, CopyData(req));
            feat.IsClassFeature = true;
            feat.Groups = new[] { FeatureGroup.Feat };
            return feat;
        }

        private static BlueprintAbility MakeBlastVariant(
            PsychicAssets f,
            string token,
            string name,
            string desc,
            UnityEngine.Sprite icon,
            AbilityRange range,
            bool isAoE,
            string shapeId,
            BlueprintFeature requiredFeature,
            bool isCustomSlot,
            int slotIndex,
            params BlueprintComponent[] delivery)
        {
            var resLogic = new SpheresDestructionResourceLogic { name = token + "ResLogic", ShapeId = shapeId };
            Set(resLogic, "m_RequiredResource", Ref<BlueprintAbilityResourceReference>(SpheresCore.SpellPoolResource));
            Set(resLogic, "m_IsSpendResource", true);
            var comps = new List<BlueprintComponent>
            {
                new SpellComponent { name = token + "SpellSchool", School = SpellSchool.Evocation },
                new SphereAbilityComponent
                {
                    name = token + "SphereComp",
                    SphereId = SphereIds.Destruction,
                    IsDestructiveBlast = true,
                    IsCustomRegisteredSlot = isCustomSlot,
                    SlotShapeId = shapeId,
                    SlotIndex = slotIndex
                },
                resLogic,
                Run(new ContextActionDestructiveBlast { name = token + "Action", IsAoE = isAoE, ShapeId = shapeId })
            };
            if (!isCustomSlot)
            {
                comps.Add(new DestructionShapeVisibility
                {
                    name = token + "Visibility",
                    RequiredFeature = requiredFeature != null ? Ref<BlueprintFeatureReference>(requiredFeature) : null
                });
            }
            comps.AddRange(delivery);

            var ab = f.Ability(token, name, desc, AbilityType.Spell, UnitCommand.CommandType.Standard, range, comps.ToArray());
            ab.EffectOnEnemy = AbilityEffectOnUnit.Harmful;
            ab.EffectOnAlly = AbilityEffectOnUnit.Harmful;
            ab.SpellResistance = true;
            ab.AvailableMetamagic = SphereAvailableMetamagic;
            if (icon != null) Set(ab, "m_Icon", icon);
            return ab;
        }

        // ---------- Runtime helpers & Harmony patches ----------

        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.Range), MethodType.Getter)]
        private static class DestructionRangePatch
        {
            private static void Postfix(AbilityData __instance, ref AbilityRange __result)
            {
                if (__instance?.Blueprint?.GetComponent<SphereAbilityComponent>()?.IsDestructiveBlast != true) return;
                if (__instance.Blueprint == BlastTouch || __instance.Blueprint == BlastEnergyAura) return;
                var comp = __instance.Blueprint.GetComponent<SphereAbilityComponent>();
                if (comp.IsCustomRegisteredSlot && (comp.SlotShapeId == "Touch" || comp.SlotShapeId == "EnergyAura")) return;
                var unit = __instance.Caster;
                if (unit == null || ExtendedRangeTalent == null) return;
                var fact = unit.GetFact(ExtendedRangeTalent);
                int steps = fact?.GetRank() ?? 0;
                if (steps <= 0) return;
                for (int i = 0; i < steps; i++)
                {
                    if (__result == AbilityRange.Close) __result = AbilityRange.Medium;
                    else if (__result == AbilityRange.Medium) __result = AbilityRange.Long;
                }
            }
        }

        [HarmonyPatch(typeof(MechanicActionBarSlotSpell), nameof(MechanicActionBarSlotSpell.GetConvertedAbilityData))]
        private static class DestructionSpellSlotConversionPatch
        {
            private static void Postfix(MechanicActionBarSlotSpell __instance, ref SlotConversion __result)
            {
                var spell = __instance?.Spell;
                if (spell?.Blueprint != BlastParent) return;
                var visible = spell.GetConversions().Where(a => a.IsVisible()).ToList();
                __result = new SlotConversion(visible);
            }
        }

        [HarmonyPatch(typeof(AbilityTargetsAround), nameof(AbilityTargetsAround.AoERadius), MethodType.Getter)]
        private static class ExplosiveOrbRadiusPatch
        {
            private static void Postfix(AbilityTargetsAround __instance, ref Feet __result)
            {
                var ownerBp = __instance?.OwnerBlueprint as BlueprintAbility;
                if (ownerBp == null) return;
                var comp = ownerBp.GetComponent<SphereAbilityComponent>();
                if (ownerBp != BlastOrb && !(comp != null && comp.IsCustomRegisteredSlot && comp.SlotShapeId == "ExplosiveOrb"))
                    return;

                var prop = Kingmaker.Game.Instance?.SelectionCharacter?.SelectedUnit;
                var caster = prop != null ? prop.Value.Value : null;
                if (caster?.Descriptor != null)
                {
                    var preset = ResolvePreset(caster.Descriptor, ownerBp);
                    if (preset?.ExpandOrb == true)
                    {
                        int cl = SpheresRules.GetSphereCasterLevel(caster.Descriptor, SphereIds.Destruction);
                        __result = new Feet(10 + 5 * cl);
                    }
                }
            }
        }

        [HarmonyPatch(typeof(AbilityTargetsAround), nameof(AbilityTargetsAround.Select))]
        private static class ExplosiveOrbSelectTargetsPatch
        {
            private static bool Prefix(AbilityTargetsAround __instance, AbilityExecutionContext context, TargetWrapper anchor, ref IEnumerable<TargetWrapper> __result)
            {
                var ownerBp = (__instance?.OwnerBlueprint as BlueprintAbility) ?? context?.AbilityBlueprint;
                if (ownerBp == null) return true;
                var comp = ownerBp.GetComponent<SphereAbilityComponent>();
                if (ownerBp != BlastOrb && !(comp != null && comp.IsCustomRegisteredSlot && comp.SlotShapeId == "ExplosiveOrb"))
                    return true;

                var caster = context?.MaybeCaster;
                if (caster?.Descriptor == null) return true;
                var preset = ResolvePreset(caster.Descriptor, ownerBp);
                if (preset?.ExpandOrb != true) return true;

                int cl = context.Params?.CasterLevel ?? SpheresRules.GetSphereCasterLevel(caster.Descriptor, SphereIds.Destruction);
                var radius = new Feet(10 + 5 * cl);
                var center = anchor.IsUnit ? anchor.Unit.EyePosition : anchor.Point;
                IEnumerable<UnitEntityData> source = Kingmaker.Designers.GameHelper.GetTargetsAround(center, radius, checkLOS: true, includeDead: false);

                if (context.HasMetamagic(Metamagic.Selective))
                    source = source.Where(caster.IsEnemy);

                __result = source.Select(u => new TargetWrapper(u)).ToList();
                return false;
            }
        }

        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.SpellDescriptor), MethodType.Getter)]
        private static class DestructionAbilitySpellDescriptorPatch
        {
            private static void Postfix(AbilityData __instance, ref SpellDescriptor __result)
            {
                if (__instance?.Caster == null || __instance.Blueprint == null) return;
                if (__instance.Blueprint.GetComponent<SphereAbilityComponent>()?.IsDestructiveBlast != true) return;
                __result |= GetBlastSpellDescriptor(__instance.Caster, __instance.Blueprint);
            }
        }

        [HarmonyPatch(typeof(AbilityExecutionContext), MethodType.Constructor,
            new[] { typeof(AbilityData), typeof(AbilityParams), typeof(TargetWrapper), typeof(RulebookEventContext), typeof(UnitEntityData) })]
        private static class DestructionExecutionContextDescriptorPatch
        {
            private static void Postfix(AbilityExecutionContext __instance, AbilityData ability)
            {
                if (__instance == null || ability?.Blueprint == null) return;
                if (ability.Blueprint.GetComponent<SphereAbilityComponent>()?.IsDestructiveBlast != true) return;
                var desc = ability.SpellDescriptor;
                if (desc != SpellDescriptor.None)
                    __instance.AddSpellDescriptor(desc);
            }
        }

        [HarmonyPatch(typeof(IncreaseSpellDescriptorDC), nameof(IncreaseSpellDescriptorDC.OnEventAboutToTrigger))]
        private static class DestructionIncreaseDescriptorDCPatch
        {
            private static void Postfix(IncreaseSpellDescriptorDC __instance, Kingmaker.RuleSystem.Rules.Abilities.RuleCalculateAbilityParams evt)
            {
                if (__instance == null || evt?.AbilityData?.Blueprint == null) return;
                if (__instance.SpellsOnly && evt.Spellbook == null) return;
                if (evt.AbilityData.Blueprint.GetComponent<SphereAbilityComponent>()?.IsDestructiveBlast != true) return;
                if (evt.Spell.GetComponent<SpellDescriptorComponent>() != null) return;

                var desc = evt.AbilityData.SpellDescriptor;
                if (evt.Initiator != null)
                    desc = UnitPartChangeSpellElementalDamage.ReplaceSpellDescriptorIfCan(evt.Initiator, desc);
                if (desc.HasAnyFlag(__instance.Descriptor))
                    evt.AddBonusDC(__instance.BonusDC, __instance.ModifierDescriptor);
            }
        }

        [HarmonyPatch(typeof(IncreaseSpellDescriptorCasterLevel), nameof(IncreaseSpellDescriptorCasterLevel.OnEventAboutToTrigger))]
        private static class DestructionIncreaseDescriptorCLPatch
        {
            private static void Postfix(IncreaseSpellDescriptorCasterLevel __instance, Kingmaker.RuleSystem.Rules.Abilities.RuleCalculateAbilityParams evt)
            {
                if (__instance == null || evt?.AbilityData?.Blueprint == null) return;
                if (__instance.SpellsOnly && evt.Spellbook == null) return;
                if (evt.AbilityData.Blueprint.GetComponent<SphereAbilityComponent>()?.IsDestructiveBlast != true) return;
                if (evt.Spell.GetComponent<SpellDescriptorComponent>() != null) return;

                var desc = evt.AbilityData.SpellDescriptor;
                if (evt.Initiator != null)
                    desc = UnitPartChangeSpellElementalDamage.ReplaceSpellDescriptorIfCan(evt.Initiator, desc);
                if (desc.HasAnyFlag(__instance.Descriptor))
                    evt.AddBonusCasterLevel(__instance.BonusCasterLevel, __instance.ModifierDescriptor);
            }
        }

        [HarmonyPatch]
        private static class DestructionAddContextCLBonusPatch
        {
            private static Type s_TargetType;
            private static FieldInfo s_SpellsOnlyField;
            private static FieldInfo s_DescriptorField;
            private static FieldInfo s_BonusCLField;
            private static FieldInfo s_ModifierDescriptorField;
            private static MethodInfo s_ContextGetter;

            [HarmonyPrepare]
            private static bool Prepare()
            {
                s_TargetType = AccessTools.TypeByName("TabletopTweaks.Core.NewComponents.AddContextCasterLevelBonus");
                if (s_TargetType == null) return false;
                s_SpellsOnlyField = AccessTools.Field(s_TargetType, "SpellsOnly");
                s_DescriptorField = AccessTools.Field(s_TargetType, "Descriptor");
                s_BonusCLField = AccessTools.Field(s_TargetType, "BonusCasterLevel");
                s_ModifierDescriptorField = AccessTools.Field(s_TargetType, "ModifierDescriptor");
                s_ContextGetter = AccessTools.PropertyGetter(typeof(UnitFactComponentDelegate), "Context");
                return s_SpellsOnlyField != null && s_DescriptorField != null && s_BonusCLField != null && s_ModifierDescriptorField != null;
            }

            [HarmonyTargetMethod]
            private static MethodBase TargetMethod() => AccessTools.Method(s_TargetType, "OnEventAboutToTrigger", new[] { typeof(Kingmaker.RuleSystem.Rules.Abilities.RuleCalculateAbilityParams) });

            private static void Postfix(object __instance, Kingmaker.RuleSystem.Rules.Abilities.RuleCalculateAbilityParams evt)
            {
                if (__instance == null || evt?.AbilityData?.Blueprint == null) return;
                bool spellsOnly = (bool)s_SpellsOnlyField.GetValue(__instance);
                if (spellsOnly && evt.Spellbook == null) return;
                if (evt.AbilityData.Blueprint.GetComponent<SphereAbilityComponent>()?.IsDestructiveBlast != true) return;
                if (evt.Spell.GetComponent<SpellDescriptorComponent>() != null) return;

                var desc = evt.AbilityData.SpellDescriptor;
                if (evt.Initiator != null)
                    desc = UnitPartChangeSpellElementalDamage.ReplaceSpellDescriptorIfCan(evt.Initiator, desc);

                var targetWrapper = (SpellDescriptorWrapper)s_DescriptorField.GetValue(__instance);
                if (desc.HasAnyFlag(targetWrapper.Value))
                {
                    var bonusVal = s_BonusCLField.GetValue(__instance) as ContextValue;
                    var modDesc = (ModifierDescriptor)s_ModifierDescriptorField.GetValue(__instance);
                    var ctx = s_ContextGetter?.Invoke(__instance, null) as MechanicsContext;
                    int bonus = bonusVal != null ? bonusVal.Calculate(ctx) : 0;
                    if (bonus != 0)
                        evt.AddBonusCasterLevel(bonus, modDesc);
                }
            }
        }

        private const string DruidClassGuid = "610d836f3a3a9ed42a4349b62f002e96";
        private const string ConstructTypeGuid = "fd389783027d63343b4a5634bd81645f";

        internal static bool IsElectricBlastContext(MechanicsContext ctx, UnitEntityData caster)
        {
            if (ctx?.SourceAbility == null || caster?.Descriptor == null) return false;
            if (ctx.SourceAbility.GetComponent<SphereAbilityComponent>()?.IsDestructiveBlast != true) return false;
            if (ElectricBlastTalent == null || !caster.Descriptor.HasFact(ElectricBlastTalent)) return false;

            var recipe = ResolveRecipe(caster.Descriptor, ctx.SourceAbility);
            if (recipe == null) return false;
            string t1 = recipe.GetSelection("BlastType1", "Bludgeoning");
            if (t1 == "Electricity") return true;
            if (AdmixtureTalent != null && caster.Descriptor.HasFact(AdmixtureTalent))
            {
                string t2 = recipe.GetSelection("BlastType2", "");
                if (!string.IsNullOrEmpty(t2) && t2 != t1 && t2 == "Electricity")
                    return true;
            }
            return false;
        }

        internal static bool IsTargetMetalOrWearingMetalArmor(UnitEntityData target)
        {
            if (target == null) return false;

            var armor = target.Body?.Armor?.MaybeArmor;
            if (armor?.Blueprint != null)
            {
                foreach (var rest in armor.Blueprint.GetComponents<Kingmaker.Blueprints.Items.Components.EquipmentRestrictionClass>())
                {
                    if (rest.Not && rest.Class != null && rest.Class.AssetGuid.ToString() == DruidClassGuid)
                        return true;
                }
                if (armor.Blueprint.ProficiencyGroup == Kingmaker.Blueprints.Items.Armors.ArmorProficiencyGroup.Heavy)
                    return true;
            }

            var bpName = target.Blueprint?.name ?? "";
            var raceName = target.Descriptor?.Progression?.Race?.name ?? "";
            bool isConstruct = false;
            var constructBp = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(BlueprintGuid.Parse(ConstructTypeGuid));
            if (constructBp != null && target.Descriptor != null && target.Descriptor.HasFact(constructBp))
                isConstruct = true;

            if (isConstruct)
            {
                if (ContainsMetalCreatureKeyword(bpName) || ContainsMetalCreatureKeyword(raceName))
                    return true;
            }

            return false;
        }

        private static bool ContainsMetalCreatureKeyword(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return name.IndexOf("IronGolem", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("GolemIron", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("AdamantineGolem", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("GolemAdamantine", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("MithralGolem", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("GolemMithral", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Clockwork", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Automaton", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Inevitable", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Kolyarut", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Marut", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Zelekhut", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        [HarmonyPatch(typeof(RuleCalculateAC), nameof(RuleCalculateAC.OnTrigger))]
        private static class ElectricBlastACPenaltyPatch
        {
            private static void Prefix(RuleCalculateAC __instance)
            {
                if (__instance?.Initiator == null || __instance.Target == null) return;
                if (!(Rulebook.CurrentContext?.PreviousEvent is RuleAttackRoll atk)) return;
                var ctx = atk.Reason?.Context;
                if (!IsElectricBlastContext(ctx, __instance.Initiator)) return;
                if (!IsTargetMetalOrWearingMetalArmor(__instance.Target)) return;

                var fact = __instance.Initiator.GetFact(ElectricBlastTalent);
                if (fact != null)
                    __instance.AddModifier(-3, fact, ModifierDescriptor.UntypedStackable);
            }
        }

        [HarmonyPatch(typeof(RuleSavingThrow), nameof(RuleSavingThrow.OnTrigger))]
        private static class ElectricBlastSavePenaltyPatch
        {
            private static void Prefix(RuleSavingThrow __instance)
            {
                if (__instance?.Initiator == null) return;
                var ctx = __instance.Reason?.Context;
                var caster = ctx?.MaybeCaster;
                if (caster == null || __instance.Initiator == caster) return;
                if (!IsElectricBlastContext(ctx, caster)) return;
                if (!IsTargetMetalOrWearingMetalArmor(__instance.Initiator)) return;

                var stat = __instance.Initiator.Stats?.GetStat(RuleSavingThrow.GetStatFromSavingThrow(__instance.Type));
                var fact = caster.GetFact(ElectricBlastTalent);
                if (stat != null && fact != null)
                    __instance.AddTemporaryModifier(stat.AddModifier(-3, fact, ModifierDescriptor.UntypedStackable));
            }
        }

        internal sealed class ChainBlastState
        {
            public bool LastTargetDamaged;
        }

        internal static readonly ConditionalWeakTable<MechanicsContext, ChainBlastState> ChainStates =
            new ConditionalWeakTable<MechanicsContext, ChainBlastState>();

        internal static readonly ConditionalWeakTable<BaseDamage, object> CraftedBlastDamages =
            new ConditionalWeakTable<BaseDamage, object>();

        [ThreadStatic]
        private static bool s_InCraftedBlastDamage;

        [ThreadStatic]
        internal static bool s_InMinimizedBlastDamage;

        [HarmonyPatch(typeof(RuleCalculateDamage), "CalculateDamageValue")]
        private static class CraftedBlastCalculateDamageValuePatch
        {
            private static void Prefix(BaseDamage damage, out bool __state)
            {
                __state = s_InCraftedBlastDamage;
                if (damage != null && CraftedBlastDamages.TryGetValue(damage, out _))
                    s_InCraftedBlastDamage = true;
            }

            private static void Finalizer(bool __state)
            {
                s_InCraftedBlastDamage = __state;
            }
        }

        [HarmonyPatch(typeof(RuleCalculateDamage), "Roll")]
        private static class CraftedBlastRollPatch
        {
            private static bool Prefix(DiceFormula damageFormula, int unitsCount, DamageCalculationType calculationType, ref int __result)
            {
                if (!s_InCraftedBlastDamage && !s_InMinimizedBlastDamage) return true;
                if (damageFormula == DiceFormula.Zero || damageFormula.Dice == DiceType.Zero || damageFormula.Rolls <= 0 || unitsCount <= 0)
                {
                    __result = 0;
                    return false;
                }
                if (s_InMinimizedBlastDamage)
                {
                    int minDie = s_InCraftedBlastDamage ? 3 : 1;
                    __result = damageFormula.Rolls * unitsCount * minDie;
                    return false;
                }
                if (calculationType == DamageCalculationType.Maximized)
                    return true;

                int totalDice = damageFormula.Rolls * unitsCount;
                int sum = 0;
                for (int i = 0; i < totalDice; i++)
                {
                    int die = calculationType == DamageCalculationType.Minimized
                        ? 1
                        : RulebookEvent.Dice.D(new DiceFormula(1, damageFormula.Dice));
                    if (die <= 2) die = 3;
                    sum += die;
                }
                __result = sum;
                return false;
            }
        }

        // ---------- Runtime FX / Projectile Tinting by Damage Type (Option B) ----------

        private sealed class BoxedColor
        {
            public Color Value;
        }

        private sealed class TintedFxState
        {
            public (ParticleSystem Ps, ParticleSystem.MinMaxGradient StartColor, bool ColorOverLifetimeEnabled, ParticleSystem.MinMaxGradient ColorOverLifetime)[] Particles;
            public (LineRenderer Lr, Gradient ColorGradient)[] LineRenderers;
            public (RayView Ray, Gradient OriginGradient)[] RayViews;
            public (TrailRenderer Trail, Gradient ColorGradient)[] TrailRenderers;
            public (CompositeTrailRenderer Trail, Color MultiplyColor, Gradient ColorOverLifetime, Gradient ColorOverLength)[] CompositeTrails;
            public (Light Light, Color Color)[] Lights;
            public (Material Mat, int PropId, Color OrigColor)[] MaterialColors;
        }

        private sealed class ScaledFxState
        {
            public Vector3 OriginalLocalScale;
            public (ParticleSystem Ps, ParticleSystemScalingMode Mode, ParticleSystemSimulationSpace SimSpace, float StartSpeedMultiplier)[] ParticleModes;
            public (CompositeTrailRenderer Trail, float Width)[] TrailWidths;
            public (Light Light, float Range)[] LightRanges;
        }

        private static float s_NativeConeBaseMeters = 15.Feet().Meters;
        private static float s_NativeLineBaseMeters = 120.Feet().Meters;

        [ThreadStatic]
        private static Color? s_ActiveBlastTint;

        [ThreadStatic]
        private static float? s_ActiveBlastScale;

        private static readonly ConditionalWeakTable<Projectile, BoxedColor> s_ProjectileTints =
            new ConditionalWeakTable<Projectile, BoxedColor>();

        private static readonly Dictionary<int, TintedFxState> s_TintedFxStates =
            new Dictionary<int, TintedFxState>();

        private static readonly Dictionary<int, ScaledFxState> s_ScaledFxStates =
            new Dictionary<int, ScaledFxState>();

        private static readonly int[] s_ColorPropIds =
        {
            Shader.PropertyToID("_TintColor"),
            Shader.PropertyToID("_BaseColor"),
            Shader.PropertyToID("_Color"),
            Shader.PropertyToID("_EmissionColor"),
            Shader.PropertyToID("_RimColor")
        };

        private static readonly FieldInfo RayViewOriginGradientField =
            AccessTools.Field(typeof(RayView), "m_ColorGradientOrigin");

        private static Color GetSingleTypeTint(string typeId)
        {
            switch (typeId)
            {
                case "Acid": return new Color(0.28f, 0.92f, 0.22f, 1f);
                case "Cold": return new Color(0.32f, 0.78f, 1.00f, 1f);
                case "Electricity": return new Color(0.25f, 0.62f, 1.00f, 1f);
                case "Fire": return new Color(1.00f, 0.36f, 0.12f, 1f);
                case "Force": return new Color(0.76f, 0.34f, 1.00f, 1f);
                default: return new Color(0.95f, 0.72f, 0.34f, 1f);
            }
        }

        internal static Color GetBlastTintColor(SphereAbilityRecipe recipe)
        {
            string t1 = recipe?.GetSelection("BlastType1", "Bludgeoning") ?? "Bludgeoning";
            string t2 = recipe?.GetSelection("BlastType2", "") ?? "";
            Color c1 = GetSingleTypeTint(t1);
            if (!string.IsNullOrEmpty(t2) && t2 != t1)
                return Color.Lerp(c1, GetSingleTypeTint(t2), 0.35f);
            return c1;
        }

        private static Color TintColorPreserveAlpha(Color orig, Color tint)
        {
            float lum = Mathf.Clamp(orig.maxColorComponent, 0.35f, 1f);
            return new Color(tint.r * lum, tint.g * lum, tint.b * lum, orig.a);
        }

        private static Gradient CloneGradient(Gradient src)
        {
            if (src == null) return null;
            var g = new Gradient { mode = src.mode };
            g.SetKeys(src.colorKeys.ToArray(), src.alphaKeys.ToArray());
            return g;
        }

        private static Gradient TintGradient(Gradient src, Color tint)
        {
            if (src == null) return null;
            var g = new Gradient { mode = src.mode };
            var ck = src.colorKeys.ToArray();
            for (int i = 0; i < ck.Length; i++)
                ck[i].color = TintColorPreserveAlpha(ck[i].color, tint);
            g.SetKeys(ck, src.alphaKeys.ToArray());
            return g;
        }

        private static ParticleSystem.MinMaxGradient TintMinMaxGradient(ParticleSystem.MinMaxGradient src, Color tint)
        {
            switch (src.mode)
            {
                case ParticleSystemGradientMode.Color:
                    return new ParticleSystem.MinMaxGradient(TintColorPreserveAlpha(src.color, tint));
                case ParticleSystemGradientMode.TwoColors:
                    return new ParticleSystem.MinMaxGradient(
                        TintColorPreserveAlpha(src.colorMin, tint),
                        TintColorPreserveAlpha(src.colorMax, tint));
                case ParticleSystemGradientMode.Gradient:
                    return new ParticleSystem.MinMaxGradient(TintGradient(src.gradient, tint));
                case ParticleSystemGradientMode.TwoGradients:
                    return new ParticleSystem.MinMaxGradient(
                        TintGradient(src.gradientMin, tint),
                        TintGradient(src.gradientMax, tint));
                default:
                    return src;
            }
        }

        private static ParticleSystem.MinMaxGradient CloneMinMaxGradient(ParticleSystem.MinMaxGradient src)
        {
            switch (src.mode)
            {
                case ParticleSystemGradientMode.Gradient:
                    return new ParticleSystem.MinMaxGradient(CloneGradient(src.gradient));
                case ParticleSystemGradientMode.TwoGradients:
                    return new ParticleSystem.MinMaxGradient(
                        CloneGradient(src.gradientMin),
                        CloneGradient(src.gradientMax));
                default:
                    return src;
            }
        }

        internal static void ApplyFxTint(GameObject root, Color tint)
        {
            if (root == null) return;
            int id = root.GetInstanceID();
            if (!s_TintedFxStates.TryGetValue(id, out var state))
            {
                var particles = root.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
                var lrs = root.GetComponentsInChildren<LineRenderer>(includeInactive: true);
                var rays = root.GetComponentsInChildren<RayView>(includeInactive: true);
                var trails = root.GetComponentsInChildren<TrailRenderer>(includeInactive: true);
                var compTrails = root.GetComponentsInChildren<CompositeTrailRenderer>(includeInactive: true);
                var lights = root.GetComponentsInChildren<Light>(includeInactive: true);
                var renderers = root.GetComponentsInChildren<Renderer>(includeInactive: true);
                var matColors = new List<(Material Mat, int PropId, Color OrigColor)>();
                var seenMats = new HashSet<int>();
                foreach (var rend in renderers)
                {
                    if (rend == null) continue;
                    var mats = rend.materials;
                    if (mats == null) continue;
                    foreach (var mat in mats)
                    {
                        if (mat == null || !seenMats.Add(mat.GetInstanceID())) continue;
                        foreach (int propId in s_ColorPropIds)
                        {
                            if (mat.HasProperty(propId))
                                matColors.Add((mat, propId, mat.GetColor(propId)));
                        }
                    }
                }

                state = new TintedFxState
                {
                    Particles = particles.Select(ps =>
                    {
                        var col = ps.colorOverLifetime;
                        return (ps, CloneMinMaxGradient(ps.main.startColor), col.enabled, CloneMinMaxGradient(col.color));
                    }).ToArray(),
                    LineRenderers = lrs.Select(lr => (lr, CloneGradient(lr.colorGradient))).ToArray(),
                    RayViews = rays.Select(r =>
                    {
                        var orig = RayViewOriginGradientField?.GetValue(r) as Gradient;
                        return (r, CloneGradient(orig));
                    }).ToArray(),
                    TrailRenderers = trails.Select(tr => (tr, CloneGradient(tr.colorGradient))).ToArray(),
                    CompositeTrails = compTrails.Select(ct =>
                        (ct, ct.MultiplyColor, CloneGradient(ct.ColorOverLifetime), CloneGradient(ct.ColorOverLength))).ToArray(),
                    Lights = lights.Select(l => (l, l.color)).ToArray(),
                    MaterialColors = matColors.ToArray()
                };
                s_TintedFxStates[id] = state;
            }

            foreach (var entry in state.Particles)
            {
                if (entry.Ps == null) continue;
                var main = entry.Ps.main;
                main.startColor = TintMinMaxGradient(entry.StartColor, tint);
                var col = entry.Ps.colorOverLifetime;
                if (entry.ColorOverLifetimeEnabled)
                    col.color = TintMinMaxGradient(entry.ColorOverLifetime, tint);
                entry.Ps.Clear(withChildren: false);
                entry.Ps.Simulate(0f, withChildren: false, restart: true);
                entry.Ps.Play(withChildren: false);
            }

            foreach (var entry in state.LineRenderers)
            {
                if (entry.Lr != null && entry.ColorGradient != null)
                    entry.Lr.colorGradient = TintGradient(entry.ColorGradient, tint);
            }

            if (RayViewOriginGradientField != null)
            {
                foreach (var entry in state.RayViews)
                {
                    if (entry.Ray != null && entry.OriginGradient != null)
                        RayViewOriginGradientField.SetValue(entry.Ray, TintGradient(entry.OriginGradient, tint));
                }
            }

            foreach (var entry in state.TrailRenderers)
            {
                if (entry.Trail != null && entry.ColorGradient != null)
                    entry.Trail.colorGradient = TintGradient(entry.ColorGradient, tint);
            }

            foreach (var entry in state.CompositeTrails)
            {
                if (entry.Trail == null) continue;
                entry.Trail.MultiplyColor = new Color(1f, 1f, 1f, entry.MultiplyColor.a);
                if (entry.ColorOverLifetime != null)
                    entry.Trail.ColorOverLifetime = TintGradient(entry.ColorOverLifetime, tint);
                if (entry.ColorOverLength != null)
                    entry.Trail.ColorOverLength = TintGradient(entry.ColorOverLength, tint);
            }

            foreach (var entry in state.Lights)
            {
                if (entry.Light != null)
                    entry.Light.color = tint;
            }

            if (state.MaterialColors != null)
            {
                foreach (var entry in state.MaterialColors)
                {
                    if (entry.Mat != null)
                        entry.Mat.SetColor(entry.PropId, TintColorPreserveAlpha(entry.OrigColor, tint));
                }
            }
        }

        internal static void ApplyFxScale(GameObject root, float scale)
        {
            if (root == null || Mathf.Abs(scale - 1f) <= 0.01f) return;
            // RayView already stretches its LineRenderer between SourcePoint and TargetPoint (exact Length.Meters).
            if (root.GetComponentInChildren<RayView>(includeInactive: true) != null) return;
            int id = root.GetInstanceID();
            if (!s_ScaledFxStates.TryGetValue(id, out var state))
            {
                var particles = root.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
                var trails = root.GetComponentsInChildren<CompositeTrailRenderer>(includeInactive: true);
                var lights = root.GetComponentsInChildren<Light>(includeInactive: true);
                state = new ScaledFxState
                {
                    OriginalLocalScale = root.transform.localScale,
                    ParticleModes = particles.Select(ps =>
                    {
                        var m = ps.main;
                        return (ps, m.scalingMode, m.simulationSpace, m.startSpeedMultiplier);
                    }).ToArray(),
                    TrailWidths = trails.Select(tr => (tr, tr.Width)).ToArray(),
                    LightRanges = lights.Select(l => (l, l.range)).ToArray()
                };
                s_ScaledFxStates[id] = state;
            }

            root.transform.localScale = state.OriginalLocalScale * scale;

            foreach (var entry in state.ParticleModes)
            {
                if (entry.Ps == null) continue;
                var main = entry.Ps.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                if (entry.SimSpace == ParticleSystemSimulationSpace.World)
                    main.startSpeedMultiplier = entry.StartSpeedMultiplier * scale;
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

        private static IEnumerator<AbilityDeliveryTarget> WrapBlastDelivery(IEnumerator<AbilityDeliveryTarget> inner, Color tint, float? scale)
        {
            while (true)
            {
                bool moved;
                Color? prevTint = s_ActiveBlastTint;
                float? prevScale = s_ActiveBlastScale;
                s_ActiveBlastTint = tint;
                s_ActiveBlastScale = scale;
                try
                {
                    moved = inner.MoveNext();
                }
                finally
                {
                    s_ActiveBlastTint = prevTint;
                    s_ActiveBlastScale = prevScale;
                }
                if (!moved) yield break;
                yield return inner.Current;
            }
        }

        [HarmonyPatch(typeof(AbilityDeliverProjectile), nameof(AbilityDeliverProjectile.Deliver), new[] { typeof(AbilityExecutionContext), typeof(TargetWrapper) })]
        private static class DestructionDeliverTintPatch
        {
            private static void Postfix(AbilityDeliverProjectile __instance, AbilityExecutionContext context, ref IEnumerator<AbilityDeliveryTarget> __result)
            {
                if (__result == null) return;
                var bp = context?.AbilityBlueprint;
                if (bp?.GetComponent<SphereAbilityComponent>()?.IsDestructiveBlast != true) return;
                var caster = context.MaybeCaster?.Descriptor;
                if (caster == null) return;
                var recipe = ResolveRecipe(caster, bp);
                Color tint = GetBlastTintColor(recipe);

                float? scale = null;
                if (__instance != null)
                {
                    if (__instance.Type == AbilityProjectileType.Cone && s_NativeConeBaseMeters > 0.1f)
                        scale = Mathf.Clamp(__instance.Length.Meters / s_NativeConeBaseMeters, 0.25f, 4f);
                }

                __result = WrapBlastDelivery(__result, tint, scale);
            }
        }

        [HarmonyPatch(typeof(AbilityDeliverDestructionChain), nameof(AbilityDeliverDestructionChain.Deliver), new[] { typeof(AbilityExecutionContext), typeof(TargetWrapper) })]
        private static class DestructionDeliverChainTintPatch
        {
            private static void Postfix(AbilityExecutionContext context, ref IEnumerator<AbilityDeliveryTarget> __result)
            {
                if (__result == null) return;
                var bp = context?.AbilityBlueprint;
                if (bp?.GetComponent<SphereAbilityComponent>()?.IsDestructiveBlast != true) return;
                var caster = context.MaybeCaster?.Descriptor;
                if (caster == null) return;
                var recipe = ResolveRecipe(caster, bp);
                Color tint = GetBlastTintColor(recipe);
                __result = WrapBlastDelivery(__result, tint, null);
            }
        }

        [HarmonyPatch(typeof(ProjectileController), "CreateView")]
        private static class DestructionProjectileCreateViewPatch
        {
            private static void Postfix(Projectile projectile)
            {
                if (projectile == null) return;
                if (s_ActiveBlastTint.HasValue)
                {
                    Color tint = s_ActiveBlastTint.Value;
                    s_ProjectileTints.GetValue(projectile, _ => new BoxedColor()).Value = tint;
                    if (projectile.View != null)
                        ApplyFxTint(projectile.View, tint);
                }
                if (s_ActiveBlastScale.HasValue && projectile.View != null)
                {
                    ApplyFxScale(projectile.View, s_ActiveBlastScale.Value);
                }
            }
        }

        [HarmonyPatch(typeof(FxHelper), nameof(FxHelper.SpawnFx))]
        private static class DestructionSpawnFxTintPatch
        {
            private static void Postfix(IFxHandle __result)
            {
                if ((!s_ActiveBlastTint.HasValue && !s_ActiveBlastScale.HasValue) || __result == null) return;
                Color? tint = s_ActiveBlastTint;
                float? scale = s_ActiveBlastScale;
                __result.RunAfterSpawn(go =>
                {
                    if (tint.HasValue) ApplyFxTint(go, tint.Value);
                    if (scale.HasValue) ApplyFxScale(go, scale.Value);
                });
            }
        }

        [HarmonyPatch(typeof(HitPlayer), nameof(HitPlayer.PlayProjectileHit))]
        private static class DestructionProjectileHitTintPatch
        {
            private static void Prefix(Projectile projectile, out (bool Changed, Color? Prev) __state)
            {
                if (projectile != null && s_ProjectileTints.TryGetValue(projectile, out var boxed))
                {
                    __state = (true, s_ActiveBlastTint);
                    s_ActiveBlastTint = boxed.Value;
                }
                else
                {
                    __state = (false, null);
                }
            }

            private static void Finalizer((bool Changed, Color? Prev) __state)
            {
                if (__state.Changed)
                    s_ActiveBlastTint = __state.Prev;
            }
        }

        [HarmonyPatch(typeof(GameObjectsPool), nameof(GameObjectsPool.Release))]
        private static class DestructionFxPoolReleasePatch
        {
            private static void Prefix(GameObject instance)
            {
                if (instance == null) return;
                int id = instance.GetInstanceID();
                if (!s_TintedFxStates.TryGetValue(id, out var state)) return;

                if (state.Particles != null)
                {
                    foreach (var entry in state.Particles)
                    {
                        if (entry.Ps == null) continue;
                        var main = entry.Ps.main;
                        main.startColor = entry.StartColor;
                        var col = entry.Ps.colorOverLifetime;
                        col.enabled = entry.ColorOverLifetimeEnabled;
                        col.color = entry.ColorOverLifetime;
                    }
                }
                if (state.LineRenderers != null)
                {
                    foreach (var entry in state.LineRenderers)
                    {
                        if (entry.Lr != null && entry.ColorGradient != null)
                            entry.Lr.colorGradient = entry.ColorGradient;
                    }
                }
                if (RayViewOriginGradientField != null && state.RayViews != null)
                {
                    foreach (var entry in state.RayViews)
                    {
                        if (entry.Ray != null && entry.OriginGradient != null)
                            RayViewOriginGradientField.SetValue(entry.Ray, entry.OriginGradient);
                    }
                }
                if (state.TrailRenderers != null)
                {
                    foreach (var entry in state.TrailRenderers)
                    {
                        if (entry.Trail != null && entry.ColorGradient != null)
                            entry.Trail.colorGradient = entry.ColorGradient;
                    }
                }
                if (state.CompositeTrails != null)
                {
                    foreach (var entry in state.CompositeTrails)
                    {
                        if (entry.Trail == null) continue;
                        entry.Trail.MultiplyColor = entry.MultiplyColor;
                        if (entry.ColorOverLifetime != null)
                            entry.Trail.ColorOverLifetime = entry.ColorOverLifetime;
                        if (entry.ColorOverLength != null)
                            entry.Trail.ColorOverLength = entry.ColorOverLength;
                    }
                }
                if (state.Lights != null)
                {
                    foreach (var entry in state.Lights)
                    {
                        if (entry.Light != null)
                            entry.Light.color = entry.Color;
                    }
                }
                if (state.MaterialColors != null)
                {
                    foreach (var entry in state.MaterialColors)
                    {
                        if (entry.Mat != null)
                            entry.Mat.SetColor(entry.PropId, entry.OrigColor);
                    }
                }

                s_TintedFxStates.Remove(id);
            }
        }

        [HarmonyPatch(typeof(GameObjectsPool), nameof(GameObjectsPool.Release))]
        private static class DestructionScaledFxPoolReleasePatch
        {
            private static void Prefix(GameObject instance)
            {
                if (instance == null) return;
                int id = instance.GetInstanceID();
                if (!s_ScaledFxStates.TryGetValue(id, out var state)) return;

                instance.transform.localScale = state.OriginalLocalScale;
                if (state.ParticleModes != null)
                {
                    foreach (var entry in state.ParticleModes)
                    {
                        if (entry.Ps == null) continue;
                        var main = entry.Ps.main;
                        main.scalingMode = entry.Mode;
                        main.startSpeedMultiplier = entry.StartSpeedMultiplier;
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

                s_ScaledFxStates.Remove(id);
            }
        }
    }

    [TypeId("b7a1c0024d9a4c1b8e21a00100000001")]
    public sealed class DestructionShapeVisibility : BlueprintComponent, IAbilityVisibilityProvider
    {
        public BlueprintFeatureReference RequiredFeature;

        public bool IsAbilityVisible(AbilityData ability)
        {
            var req = RequiredFeature?.Get();
            if (req == null) return true;
            return ability?.Caster != null && ability.Caster.HasFact(req);
        }
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("b7a1c0024d9a4c1b8e21a00100000008")]
    public sealed class DestructionBaseSpellSyncComponent : UnitFactComponentDelegate
    {
        protected override void OnActivate() => Sync();
        protected override void OnPostLoad() => Sync();

        protected override void OnDeactivate()
        {
            if (Owner?.Descriptor == null || SpheresCore.SpheresSpellbook == null || SphereDestruction.BlastParent == null)
                return;
            var sb = Owner.Descriptor.GetSpellbook(SpheresCore.SpheresSpellbook);
            if (sb != null && sb.IsKnown(SphereDestruction.BlastParent))
                sb.RemoveSpell(SphereDestruction.BlastParent);
        }

        private void Sync()
        {
            if (Owner?.Descriptor == null || SphereDestruction.BlastParent == null) return;

            foreach (var ab in Owner.Abilities.Enumerable.Where(a => a.Blueprint == SphereDestruction.BlastParent).ToArray())
                Owner.RemoveFact(ab);

            if (SpheresCore.SpheresSpellbook != null)
            {
                SpheresRules.EnsureSpheresSpellbook(Owner.Descriptor);
            }
        }
    }

    [TypeId("b7a1c0024d9a4c1b8e21a00100000002")]
    public sealed class SpheresDestructionResourceLogic : AbilityResourceLogic
    {
        public string ShapeId = "Ray";

        public override int CalculateCost(AbilityData ability)
        {
            var unit = ability?.Caster;
            if (unit?.Unit == null) return 0;
            var recipe = SphereDestruction.ResolveRecipe(unit, ability.Blueprint, ShapeId);
            int baseCost = SphereDestruction.CalculateRecipeCost(unit, recipe, recipe.TemplateKey);
            return baseCost + SpheresRules.GetMetamagicExtraSpCost(ability);
        }

        public override bool IsAbilityRestrictionPassed(AbilityData ability)
        {
            var unit = ability?.Caster;
            if (unit == null) return false;
            var part = unit.Unit?.Get<UnitPartSpheres>();
            if (part == null || !part.TraditionLocked) return false;
            int cost = CalculateCost(ability);
            return SpheresRules.HasEnoughSP(unit, SphereIds.Destruction, cost);
        }

        public override void Spend(AbilityData ability)
        {
            var unit = ability?.Caster;
            if (unit == null) return;
            int cost = CalculateCost(ability);
            SpheresRules.SpendSP(unit, SphereIds.Destruction, cost);
        }
    }

    [Serializable]
    public sealed class DestructionAcidDotData
    {
        [Newtonsoft.Json.JsonProperty] public int DamageAmount = 1;
    }

    [TypeId("b7a1c0024d9a4c1b8e21a00100000003")]
    public sealed class DestructionAcidDotComponent : UnitBuffComponentDelegate<DestructionAcidDotData>, ITickEachRound
    {
        public void OnNewRound()
        {
            if (Owner == null || Context == null) return;
            int amount = Math.Max(1, Data.DamageAmount);
            var dmg = new EnergyDamage(new DiceFormula(0, DiceType.Zero), amount, DamageEnergyType.Acid);
            var caster = Context.MaybeCaster ?? Owner;
            var deal = new RuleDealDamage(caster, Owner, new DamageBundle(dmg));
            Context.TriggerRule(deal);
            if (deal.Result > 0 && Context.MaybeCaster != null)
                ContextActionDestructiveBlast.TryApplyCascadeFailure(Context, Context.MaybeCaster, Owner);
            Buff?.Remove();
        }
    }

    [Serializable]
    public sealed class DestructionCascadeFailureData
    {
        [Newtonsoft.Json.JsonProperty] public int RemainingCasterTurnEnds = 2;
        [Newtonsoft.Json.JsonProperty] public TimeSpan Expires;
        [Newtonsoft.Json.JsonProperty] public bool Initialized;
    }

    [TypeId("b7a1c0024d9a4c1b8e21a00100000005")]
    public sealed class DestructionCascadeFailureComponent : UnitBuffComponentDelegate<DestructionCascadeFailureData>,
        IInitiatorRulebookHandler<RuleSavingThrow>, IInitiatorRulebookSubscriber,
        ITurnBasedUnitTurnEndedHandler, ITickEachRound, IGlobalSubscriber
    {
        protected override void OnTurnOn()
        {
            base.OnTurnOn();
            if (Data.Initialized) return;
            Data.Initialized = true;
            var caster = Context?.MaybeCaster;
            var currentTurn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            bool isCastersTurn = CombatController.IsInTurnBasedCombat() && caster != null && currentTurn != null
                && (ReferenceEquals(currentTurn.Rider, caster) || ReferenceEquals(currentTurn.Mount, caster));
            Data.RemainingCasterTurnEnds = isCastersTurn ? 2 : 1;
            var now = Game.Instance?.TimeController?.GameTime ?? TimeSpan.Zero;
            Data.Expires = now + TimeSpan.FromSeconds(12);
        }

        private bool IsExpired()
        {
            var caster = Context?.MaybeCaster;
            if (caster == null || caster.State.IsDead) return true;
            if (CombatController.IsInTurnBasedCombat())
                return Data.RemainingCasterTurnEnds <= 0;
            var now = Game.Instance?.TimeController?.GameTime ?? TimeSpan.Zero;
            return now >= Data.Expires;
        }

        public void OnEventAboutToTrigger(RuleSavingThrow evt)
        {
            if (evt == null || Owner == null || evt.Initiator != Owner) return;
            if (IsExpired())
            {
                Buff?.Remove();
                return;
            }
            var ctx = evt.Reason?.Context;
            var caster = Context?.MaybeCaster;
            if (ctx == null || caster == null || ctx.MaybeCaster != caster) return;
            if (ctx.SourceAbility?.GetComponent<SphereAbilityComponent>()?.IsDestructiveBlast != true) return;

            var stat = Owner.Stats?.GetStat(RuleSavingThrow.GetStatFromSavingThrow(evt.Type));
            if (stat != null && Fact != null)
                evt.AddTemporaryModifier(stat.AddModifier(-1, Fact, ModifierDescriptor.UntypedStackable));
        }

        public void OnEventDidTrigger(RuleSavingThrow evt) { }

        public void HandleUnitTurnEnded(UnitEntityData unit)
        {
            if (!CombatController.IsInTurnBasedCombat()) return;
            var caster = Context?.MaybeCaster;
            if (caster == null || unit != caster) return;
            Data.RemainingCasterTurnEnds--;
            if (Data.RemainingCasterTurnEnds <= 0)
                Buff?.Remove();
        }

        public void OnNewRound()
        {
            if (IsExpired())
                Buff?.Remove();
        }
    }

    [TypeId("b7a1c0024d9a4c1b8e21a00100000006")]
    public sealed class AbilityDeliverDestructionChain : AbilityDeliverEffect
    {
        public BlueprintProjectileReference ProjectileFirstRef;
        public BlueprintProjectileReference ProjectileRef;

        public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper target)
        {
            var caster = context?.MaybeCaster;
            var currentTarget = target?.Unit;
            if (caster == null || currentTarget == null) yield break;

            int cl = context.Params?.CasterLevel ?? SpheresRules.GetSphereCasterLevel(caster.Descriptor, SphereIds.Destruction);
            int maxTargets = Math.Max(2, 1 + cl / 2);
            float jumpMeters = (10 + 5 * (cl / 5)).Feet().Meters;

            var usedTargets = new HashSet<UnitEntityData> { currentTarget };
            var state = SphereDestruction.ChainStates.GetValue(context, _ => new SphereDestruction.ChainBlastState());
            UnitEntityData currentLauncher = caster;

            var firstProjBp = ProjectileFirstRef?.Get();
            var jumpProjBp = ProjectileRef?.Get() ?? firstProjBp;
            var rayWeapon = BlueprintRoot.Instance?.SystemMechanics?.RayWeapon;

            for (int i = 0; i < maxTargets; i++)
            {
                var projBp = i == 0 ? firstProjBp : jumpProjBp;
                if (projBp != null)
                {
                    var proj = Game.Instance.ProjectileController.Launch(currentLauncher, currentTarget, projBp);
                    while (!proj.IsHit)
                    {
                        if (proj.Cleared) yield break;
                        yield return null;
                    }
                }

                RuleAttackRoll attackRoll = null;
                if (rayWeapon != null)
                {
                    attackRoll = new RuleAttackRoll(caster, currentTarget, rayWeapon.CreateEntity<ItemEntityWeapon>(), 0);
                    context.TriggerRule(attackRoll);
                    attackRoll.ConsumeMirrorImageIfNecessary();
                }

                state.LastTargetDamaged = false;
                yield return new AbilityDeliveryTarget(currentTarget) { AttackRoll = attackRoll };

                if (attackRoll != null && !attackRoll.IsHit)
                    yield break;
                if (!state.LastTargetDamaged)
                    yield break;

                if (i + 1 < maxTargets)
                {
                    UnitEntityData nextTarget = null;
                    float bestDist = float.MaxValue;
                    var originPos = currentTarget.Position;
                    foreach (var unit in Game.Instance.State.Units)
                    {
                        if (unit == null || unit.Descriptor.State.IsDead || usedTargets.Contains(unit)) continue;
                        if (!caster.IsEnemy(unit)) continue;
                        float dist = Math.Max(0f, (unit.Position - originPos).magnitude - unit.Corpulence - currentTarget.Corpulence);
                        if (dist <= jumpMeters && dist < bestDist)
                        {
                            bestDist = dist;
                            nextTarget = unit;
                        }
                    }
                    if (nextTarget == null) yield break;
                    usedTargets.Add(nextTarget);
                    currentLauncher = currentTarget;
                    currentTarget = nextTarget;
                }
            }
        }
    }

    [Serializable]
    public sealed class DestructionEnergyAuraData
    {
        [Newtonsoft.Json.JsonProperty] public int RemainingRounds = 1;
        [Newtonsoft.Json.JsonProperty] public bool Initialized;
        [Newtonsoft.Json.JsonProperty] public string BlastType1 = "Bludgeoning";
        [Newtonsoft.Json.JsonProperty] public string BlastType2 = "";
        [Newtonsoft.Json.JsonProperty] public bool EnhanceDamage;
    }

    [TypeId("b7a1c0024d9a4c1b8e21a00100000007")]
    public sealed class DestructionEnergyAuraComponent : UnitBuffComponentDelegate<DestructionEnergyAuraData>,
        ITurnBasedUnitTurnEndedHandler, ITickEachRound, IGlobalSubscriber
    {
        [ThreadStatic]
        internal static SphereAbilityRecipe PendingRecipe;

        private IFxHandle m_AuraFxHandle;

        protected override void OnTurnOn()
        {
            base.OnTurnOn();
            if (!Data.Initialized)
            {
                Data.Initialized = true;
                int mod = Owner?.Descriptor != null ? SpheresRules.GetCastingModifier(Owner.Descriptor) : 0;
                int rounds = Math.Max(1, mod);
                if (Context != null && Context.HasMetamagic(Metamagic.Extend))
                    rounds *= 2;
                Data.RemainingRounds = rounds;
                if (PendingRecipe != null)
                {
                    Data.BlastType1 = PendingRecipe.GetSelection("BlastType1", "Bludgeoning");
                    Data.BlastType2 = PendingRecipe.GetSelection("BlastType2", "");
                    Data.EnhanceDamage = PendingRecipe.HasFlag("EnhanceDamage");
                }
            }
            RefreshVisual();
        }

        protected override void OnPostLoad()
        {
            base.OnPostLoad();
            RefreshVisual();
        }

        protected override void OnTurnOff()
        {
            if (m_AuraFxHandle != null)
            {
                FxHelper.Destroy(m_AuraFxHandle);
                m_AuraFxHandle = null;
            }
            base.OnTurnOff();
        }

        internal void RefreshVisual()
        {
            if (m_AuraFxHandle != null)
            {
                FxHelper.Destroy(m_AuraFxHandle);
                m_AuraFxHandle = null;
            }

            if (Owner?.View == null || Owner.State.IsDead) return;
            var prefab = new PrefabLink { AssetId = AuraRadiusVisual01458.RingAsset }.Load();
            if (prefab == null) return;

            var handle = FxHelper.SpawnFxOnUnit(prefab, Owner.View);
            if (handle == null) return;
            m_AuraFxHandle = handle;

            int cl = Owner.Descriptor != null ? SpheresRules.GetSphereCasterLevel(Owner.Descriptor, SphereIds.Destruction) : 1;
            float radiusFeet = 5f + 5f * (cl / 10);
            float scaleFactor = Mathf.Clamp(radiusFeet / AuraRadiusVisual01458.SourceRadiusFeet, 0.1f, 4f);

            var recipe = new SphereAbilityRecipe
            {
                SphereId = SphereIds.Destruction,
                TemplateKey = "EnergyAura"
            };
            recipe.SetSelection("BlastType1", Data.BlastType1);
            recipe.SetSelection("BlastType2", Data.BlastType2);
            Color tint = SphereDestruction.GetBlastTintColor(recipe);

            handle.RunAfterSpawn(go =>
            {
                if (go == null || handle.IsDestroyed) return;
                SphereDestruction.ApplyFxScale(go, scaleFactor);
                SphereDestruction.ApplyFxTint(go, tint);
            });
        }

        public void HandleUnitTurnEnded(UnitEntityData unit)
        {
            if (!CombatController.IsInTurnBasedCombat()) return;
            if (Owner == null || unit != Owner) return;
            PulseAndTick();
        }

        public void OnNewRound()
        {
            if (CombatController.IsInTurnBasedCombat()) return;
            PulseAndTick();
        }

        private void PulseAndTick()
        {
            if (Owner == null || Owner.State.IsDead || Context == null)
            {
                Buff?.Remove();
                return;
            }

            int cl = Context.Params?.CasterLevel ?? SpheresRules.GetSphereCasterLevel(Owner.Descriptor, SphereIds.Destruction);
            int dc = Context.Params?.DC ?? SpheresRules.GetSphereDC(Owner.Descriptor, SphereIds.Destruction);
            float radiusMeters = (5 + 5 * (cl / 10)).Feet().Meters;

            var recipe = new SphereAbilityRecipe
            {
                SphereId = SphereIds.Destruction,
                TemplateKey = "EnergyAura"
            };
            recipe.SetSelection("BlastType1", Data.BlastType1);
            recipe.SetSelection("BlastType2", Data.BlastType2);
            recipe.SetFlag("EnhanceDamage", Data.EnhanceDamage);

            var targets = Game.Instance.State.Units
                .Where(u => u != null && !u.Descriptor.State.IsDead && Owner.IsEnemy(u)
                    && Math.Max(0f, (u.Position - Owner.Position).magnitude - u.Corpulence - Owner.Corpulence) <= radiusMeters)
                .ToList();

            foreach (var target in targets)
            {
                var sr = Context.TriggerRule(new RuleSpellResistanceCheck(Context, target));
                if (sr.IsSpellResisted) continue;

                var save = Context.TriggerRule(new RuleSavingThrow(target, SavingThrowType.Reflex, dc));
                if (save.IsPassed && Context.HasMetamagic(Metamagic.Persistent))
                    save = Context.TriggerRule(new RuleSavingThrow(target, SavingThrowType.Reflex, dc) { PersistentSpell = true });
                if (save.Success) continue;

                bool prevMin = SphereDestruction.s_InMinimizedBlastDamage;
                SphereDestruction.s_InMinimizedBlastDamage = true;
                try
                {
                    ContextActionDestructiveBlast.ExecuteBlast(Context, Owner, target, recipe, isAoE: false, applyEnergyAuraBuff: false);
                }
                finally
                {
                    SphereDestruction.s_InMinimizedBlastDamage = prevMin;
                }
            }

            Data.RemainingRounds--;
            if (Data.RemainingRounds <= 0)
                Buff?.Remove();
        }
    }

    [TypeId("b7a1c0024d9a4c1b8e21a00100000004")]
    public sealed class ContextActionDestructiveBlast : ContextAction
    {
        public bool IsAoE = false;
        public string ShapeId = "Ray";

        public override string GetCaption() => "Destructive Blast";

        public override void RunAction()
        {
            var caster = Context?.MaybeCaster;
            var target = Target?.Unit;
            if (caster?.Descriptor == null || target == null) return;

            var recipe = SphereDestruction.ResolveRecipe(caster.Descriptor, Context?.SourceAbility, ShapeId);
            ExecuteBlast(Context, caster, target, recipe, IsAoE);
        }

        internal static void ExecuteBlast(MechanicsContext context, UnitEntityData caster, UnitEntityData target, SphereAbilityRecipe recipe, bool isAoE, bool applyEnergyAuraBuff = true)
        {
            if (context == null || caster?.Descriptor == null || recipe == null) return;

            string shapeKey = string.IsNullOrEmpty(recipe.TemplateKey) ? "Ray" : recipe.TemplateKey;
            if (applyEnergyAuraBuff && shapeKey == "EnergyAura")
            {
                if (SphereDestruction.EnergyAuraBuff != null)
                {
                    var prevPending = DestructionEnergyAuraComponent.PendingRecipe;
                    DestructionEnergyAuraComponent.PendingRecipe = recipe;
                    try
                    {
                        int mod = SpheresRules.GetCastingModifier(caster.Descriptor);
                        int rounds = Math.Max(1, mod);
                        if (context.HasMetamagic(Metamagic.Extend))
                            rounds *= 2;
                        var auraBuff = caster.Descriptor.AddBuff(SphereDestruction.EnergyAuraBuff, context, TimeSpan.FromSeconds(rounds * 6));
                        var runtime = auraBuff?.Components.FirstOrDefault(c => c.SourceBlueprintComponent is DestructionEnergyAuraComponent);
                        var data = runtime?.GetData<DestructionEnergyAuraData>();
                        if (data != null)
                        {
                            data.BlastType1 = recipe.GetSelection("BlastType1", "Bludgeoning");
                            data.BlastType2 = recipe.GetSelection("BlastType2", "");
                            data.EnhanceDamage = recipe.HasFlag("EnhanceDamage");
                        }
                    }
                    finally
                    {
                        DestructionEnergyAuraComponent.PendingRecipe = prevPending;
                    }
                }
                return;
            }

            if (target == null) return;
            if (isAoE && context.HasMetamagic(Metamagic.Selective) && !caster.IsEnemy(target))
                return;

            int cl = context.Params?.CasterLevel ?? SpheresRules.GetSphereCasterLevel(caster.Descriptor, SphereIds.Destruction);
            int dc = context.Params?.DC ?? SpheresRules.GetSphereDC(caster.Descriptor, SphereIds.Destruction);
            bool enhanceDamage = recipe.HasFlag("EnhanceDamage");
            int maxBaseDice = context.HasMetamagic(Metamagic.Intensified) ? 15 : 10;
            int diceCount = enhanceDamage ? Math.Max(2, cl) : (1 + Math.Max(0, cl - 1) / 2);
            if (!enhanceDamage && diceCount > maxBaseDice) diceCount = maxBaseDice;

            string rawType1 = recipe.GetSelection("BlastType1", "Bludgeoning");
            string rawType2 = recipe.GetSelection("BlastType2", "");
            bool hasAdmixture = SphereDestruction.AdmixtureTalent != null
                && caster.Descriptor.HasFact(SphereDestruction.AdmixtureTalent)
                && !string.IsNullOrEmpty(rawType2)
                && rawType2 != rawType1
                && SphereDestruction.HasBlastType(caster.Descriptor, rawType2);

            string type1 = SphereDestruction.HasBlastType(caster.Descriptor, rawType1) ? rawType1 : "Bludgeoning";
            string type2 = hasAdmixture ? rawType2 : null;

            int perDieBonus = 0;
            if (Incanter.Class != null && Incanter.DestructionSpecFeature != null && caster.Descriptor.HasFact(Incanter.DestructionSpecFeature))
            {
                int incLevel = caster.Descriptor.Progression.GetClassLevel(Incanter.Class);
                if (incLevel >= 11) perDieBonus += 2;
                else if (incLevel >= 3) perDieBonus += 1;
            }

            bool isUnshaped = shapeKey == "Ray" || shapeKey == "Touch";
            if (isUnshaped && SphereDestruction.FocusedBlastTalent != null && caster.Descriptor.HasFact(SphereDestruction.FocusedBlastTalent))
                perDieBonus += 1;

            bool isBolstered = context.HasMetamagic(Metamagic.Bolstered);
            if (isBolstered)
                perDieBonus += 2;

            bool isEmpower = context.HasMetamagic(Metamagic.Empower);
            bool isMaximize = context.HasMetamagic(Metamagic.Maximize);

            bool useCrafted = type2 == null && type1 == "Bludgeoning"
                && SphereDestruction.CraftedBlastTalent != null
                && caster.Descriptor.HasFact(SphereDestruction.CraftedBlastTalent);

            bool savedHalf = false;
            if (isAoE)
            {
                var saveRule = context.TriggerRule(new RuleSavingThrow(target, SavingThrowType.Reflex, dc));
                if (saveRule.IsPassed && context.HasMetamagic(Metamagic.Persistent))
                    saveRule = context.TriggerRule(new RuleSavingThrow(target, SavingThrowType.Reflex, dc) { PersistentSpell = true });
                savedHalf = saveRule.Success;
            }

            void ApplyDamageMetamagic(BaseDamage dmg)
            {
                if (dmg == null) return;
                if (isEmpower) dmg.EmpowerBonus.Set(1.5f, Metamagic.Empower);
                if (isMaximize) dmg.CalculationType.Set(DamageCalculationType.Maximized, Metamagic.Maximize);
            }

            void TryTriggerBolsteredAoE(BaseDamage primaryDmg, int diceForBolster)
            {
                if (!isBolstered) return;
                var abCtx = context as AbilityExecutionContext ?? (context.SourceAbilityContext as AbilityExecutionContext);
                if (abCtx == null) return;
                abCtx.BolsteredMetamagicTargets.Add(target);
                int bolsteredBonus = 2 * diceForBolster;
                var dmgTypeDesc = primaryDmg.CreateTypeDescription();
                foreach (var nearby in MetamagicHelper.GetBolsteredAreaEffectUnits(target.Position))
                {
                    if (nearby == null || abCtx.BolsteredMetamagicTargets.Contains(nearby)) continue;
                    if (!nearby.IsEnemy(caster) || nearby.Descriptor.State.IsFinallyDead) continue;
                    nearby.Ensure<UnitPartBolsteredAoE>().AddDamage(abCtx, dmgTypeDesc, bolsteredBonus);
                }
            }

            void TryTriggerToppling(int dealtDamage)
            {
                if (dealtDamage <= 0 || target.HPLeft <= 0) return;
                if (type1 != "Force" && type2 != "Force") return;
                if (!context.HasMetamagic(TopplingSpell.Metamagic)) return;
                if (!s_ToppledTargets.GetValue(context, _ => new HashSet<string>()).Add(target.UniqueId)) return;
                var stat = SpheresRules.GetCastingAbility(caster.Descriptor);
                context.TriggerRule(new RuleCombatManeuver(caster, target, CombatManeuver.Trip)
                {
                    Reason = new RuleReason(context),
                    ReplaceBaseStat = stat,
                    ReplaceAttackBonus = cl,
                    IgnoreConcealment = true
                });
            }

            if (type2 == null)
            {
                var dmg = BuildDamage(type1, diceCount, perDieBonus * diceCount, useCrafted);
                ApplyDamageMetamagic(dmg);
                var deal = new RuleDealDamage(caster, target, new DamageBundle(dmg))
                {
                    HalfBecauseSavingThrow = savedHalf,
                    DisablePrecisionDamage = isBolstered
                };
                context.TriggerRule(deal);
                TryTriggerBolsteredAoE(dmg, diceCount);
                if (deal.Result > 0)
                {
                    if (SphereDestruction.ChainStates.TryGetValue(context, out var chainState))
                        chainState.LastTargetDamaged = true;
                    TryApplyCascadeFailure(context, caster, target);
                }
                ApplyTypeEffect(context, caster, target, type1, diceCount, dc);
                TryTriggerToppling(deal.Result);
            }
            else
            {
                int dice1 = Math.Max(1, diceCount / 2);
                int dice2 = Math.Max(1, diceCount - dice1);
                var dmg1 = BuildDamage(type1, dice1, perDieBonus * dice1, false);
                var dmg2 = BuildDamage(type2, dice2, perDieBonus * dice2, false);
                ApplyDamageMetamagic(dmg1);
                ApplyDamageMetamagic(dmg2);
                var deal = new RuleDealDamage(caster, target, new DamageBundle(dmg1, dmg2))
                {
                    HalfBecauseSavingThrow = savedHalf,
                    DisablePrecisionDamage = isBolstered
                };
                context.TriggerRule(deal);
                TryTriggerBolsteredAoE(dmg1, diceCount);
                if (deal.Result > 0)
                {
                    if (SphereDestruction.ChainStates.TryGetValue(context, out var chainState))
                        chainState.LastTargetDamaged = true;
                    TryApplyCascadeFailure(context, caster, target);
                }
                ApplyTypeEffect(context, caster, target, type1, dice1, dc);
                ApplyTypeEffect(context, caster, target, type2, dice2, dc);
                TryTriggerToppling(deal.Result);
            }
        }

        internal static void TryApplyCascadeFailure(MechanicsContext context, UnitEntityData caster, UnitEntityData target)
        {
            if (context == null || caster?.Descriptor == null || target?.Descriptor == null) return;
            if (target.HPLeft <= 0) return;
            if (SphereDestruction.CascadeFailureTalent == null || SphereDestruction.CascadeFailureDebuff == null) return;
            if (!caster.Descriptor.HasFact(SphereDestruction.CascadeFailureTalent)) return;
            target.Descriptor.AddBuff(SphereDestruction.CascadeFailureDebuff, context, null);
        }

        private static BaseDamage BuildDamage(string typeId, int dice, int bonus, bool crafted)
        {
            var formula = new DiceFormula(dice, DiceType.D6);
            switch (typeId)
            {
                case "Acid":
                    return new EnergyDamage(formula, bonus, DamageEnergyType.Acid);
                case "Cold":
                    return new EnergyDamage(formula, bonus, DamageEnergyType.Cold);
                case "Electricity":
                    return new EnergyDamage(formula, bonus, DamageEnergyType.Electricity);
                case "Fire":
                    return new EnergyDamage(formula, bonus, DamageEnergyType.Fire);
                case "Force":
                    return new ForceDamage(new ModifiableDiceFormula(formula), bonus);
                default:
                {
                    var form = crafted
                        ? (PhysicalDamageForm.Bludgeoning | PhysicalDamageForm.Piercing | PhysicalDamageForm.Slashing)
                        : PhysicalDamageForm.Bludgeoning;
                    var phys = new PhysicalDamage(new ModifiableDiceFormula(formula), bonus, form);
                    if (crafted)
                        SphereDestruction.CraftedBlastDamages.Add(phys, new object());
                    return phys;
                }
            }
        }

        private static readonly ConditionalWeakTable<MechanicsContext, HashSet<string>> s_ToppledTargets =
            new ConditionalWeakTable<MechanicsContext, HashSet<string>>();

        private static void ApplyTypeEffect(MechanicsContext context, UnitEntityData caster, UnitEntityData target, string typeId, int diceCount, int dc)
        {
            if (target.HPLeft <= 0) return;
            int mult = context != null && context.HasMetamagic(Metamagic.Extend) ? 2 : 1;
            switch (typeId)
            {
                case "Acid":
                {
                    var buff = target.Descriptor.AddBuff(SphereDestruction.AcidDotBuff, context, TimeSpan.FromSeconds(6 * mult));
                    var runtime = buff?.Components.FirstOrDefault(c => c.SourceBlueprintComponent is DestructionAcidDotComponent);
                    var data = runtime?.GetData<DestructionAcidDotData>();
                    if (data != null) data.DamageAmount = Math.Max(1, diceCount);
                    break;
                }
                case "Cold":
                {
                    var save = context.TriggerRule(new RuleSavingThrow(target, SavingThrowType.Fortitude, dc));
                    if (save.IsPassed && context.HasMetamagic(Metamagic.Persistent))
                        save = context.TriggerRule(new RuleSavingThrow(target, SavingThrowType.Fortitude, dc) { PersistentSpell = true });
                    if (!save.Success)
                        target.Descriptor.AddBuff(SphereDestruction.FrostStaggeredBuff, context, TimeSpan.FromSeconds(6 * mult));
                    break;
                }
                case "Electricity":
                {
                    // Electric Blast penalty (-3) applies directly to attack rolls and saving throws against this blast,
                    // not as a lingering debuff after hit.
                    break;
                }
                case "Fire":
                {
                    var save = context.TriggerRule(new RuleSavingThrow(target, SavingThrowType.Reflex, dc));
                    if (save.IsPassed && context.HasMetamagic(Metamagic.Persistent))
                        save = context.TriggerRule(new RuleSavingThrow(target, SavingThrowType.Reflex, dc) { PersistentSpell = true });
                    if (!save.Success)
                        target.Descriptor.AddBuff(SphereDestruction.FireBurningBuff, context, TimeSpan.FromSeconds(18 * mult));
                    break;
                }
                case "Force":
                {
                    var save = context.TriggerRule(new RuleSavingThrow(target, SavingThrowType.Reflex, dc));
                    if (save.IsPassed && context.HasMetamagic(Metamagic.Persistent))
                        save = context.TriggerRule(new RuleSavingThrow(target, SavingThrowType.Reflex, dc) { PersistentSpell = true });
                    if (!save.Success && SphereDestruction.ForceProneBuff != null)
                        target.Descriptor.AddBuff(SphereDestruction.ForceProneBuff, context, TimeSpan.FromSeconds(6 * mult));
                    break;
                }
            }
        }
    }

    internal sealed class DestructionWorkbenchProvider : ISphereWorkbenchProvider
    {
        public string SphereId => SphereIds.Destruction;
        public string DisplayName => "破坏魔域";

        public bool IsUnlocked(UnitDescriptor unit) => SpheresCore.HasDestructionSphere(unit);

        public SphereAbilityRecipe CreateDefaultRecipe() => SphereDestruction.CreateDefaultRecipe();

        public void NormalizeRecipe(UnitDescriptor unit, SphereAbilityRecipe recipe) =>
            SphereDestruction.NormalizeRecipe(unit, recipe);

        public IReadOnlyList<WorkbenchTemplateOption> GetTemplates(UnitDescriptor unit)
        {
            var list = new List<WorkbenchTemplateOption>();
            foreach (var shapeId in SphereDestruction.BlastShapes)
            {
                if (!SphereDestruction.HasShape(unit, shapeId)) continue;
                string desc;
                switch (shapeId)
                {
                    case "Ray": desc = "远程接触攻击（默认形态），近距射程"; break;
                    case "Touch": desc = "近战接触攻击，接触射程"; break;
                    case "ExplosiveOrb": desc = "指定点 5 尺半径爆炸（反射豁免减半）"; break;
                    case "SculptCone": desc = "30 尺锥形范围伤害（+1 SP，反射豁免减半）"; break;
                    case "SculptLine": desc = "60 尺线形范围伤害（+1 SP，反射豁免减半）"; break;
                    case "Chain": desc = "链式远程接触攻击（+1 SP，至多 1 + 1/2 CL 个目标，未命中或未伤则中断）"; break;
                    case "EnergyAura": desc = "移动动作开启能量光环（+1 SP），每回合结束对周围敌对生物造成最小伤害（反射抵消）"; break;
                    default: desc = ""; break;
                }
                list.Add(new WorkbenchTemplateOption(shapeId, SphereDestruction.BlastShapeLabel(shapeId), desc));
            }
            return list;
        }

        public IReadOnlyList<WorkbenchChoiceGroup> GetChoiceGroups(UnitDescriptor unit, SphereAbilityRecipe recipe)
        {
            var groups = new List<WorkbenchChoiceGroup>();

            string BlastDesc(string typeId)
            {
                switch (typeId)
                {
                    case "Bludgeoning": return "默认钝击伤害，无额外消耗";
                    case "Acid": return "强酸伤害，下回合额外承受每骰 1 点酸伤";
                    case "Cold": return "寒冷伤害，强韧豁免未通过则恍惚 1 轮";
                    case "Electricity": return "电击伤害，穿金属甲或金属构成敌人对抗此轰击承受 -3 减值";
                    case "Fire": return "火焰伤害，反射豁免未通过则点燃（1d6/轮）";
                    case "Force": return "力场伤害（+1 SP），反射未通过则倒地";
                    default: return "";
                }
            }

            var primaryItems = new List<WorkbenchOptionItem>();
            foreach (var typeId in SphereDestruction.BlastTypes)
            {
                if (!SphereDestruction.HasBlastType(unit, typeId)) continue;
                int extra = typeId == "Force" ? 1 : 0;
                primaryItems.Add(new WorkbenchOptionItem(typeId, SphereDestruction.BlastTypeLabel(typeId), BlastDesc(typeId), extra));
            }
            groups.Add(new WorkbenchChoiceGroup("BlastType1", "主轰击类型", false, "", primaryItems));

            if (SphereDestruction.AdmixtureTalent != null && unit != null && unit.HasFact(SphereDestruction.AdmixtureTalent))
            {
                string t1 = recipe?.GetSelection("BlastType1", "Bludgeoning") ?? "Bludgeoning";
                var secItems = new List<WorkbenchOptionItem>();
                foreach (var typeId in SphereDestruction.BlastTypes)
                {
                    if (typeId == t1 || !SphereDestruction.HasBlastType(unit, typeId)) continue;
                    int extra = 1 + (typeId == "Force" ? 1 : 0);
                    secItems.Add(new WorkbenchOptionItem(typeId, SphereDestruction.BlastTypeLabel(typeId), "混合副类型（+1 SP，伤害各半、效果叠加）", extra));
                }
                groups.Add(new WorkbenchChoiceGroup("BlastType2", "混合轰击副类型 (+1 SP)", true, "无", secItems));
            }

            return groups;
        }

        public IReadOnlyList<WorkbenchOptionItem> GetToggleOptions(UnitDescriptor unit, SphereAbilityRecipe recipe)
        {
            var list = new List<WorkbenchOptionItem>
            {
                new WorkbenchOptionItem("EnhanceDamage", "强化伤害 (+1 SP)", "将破坏轰击伤害提升至每施法者等级 1d6（至少 2d6）", 1)
            };
            if (SphereDestruction.GatherEnergyTalent != null && unit != null && unit.HasFact(SphereDestruction.GatherEnergyTalent))
                list.Add(new WorkbenchOptionItem("GatherEnergy", "聚集能量 (-1 SP)", "施法动作升为整轮动作，本次魔力点消耗 -1（最低 0）", -1));
            if (SphereDestruction.ExplosiveOrbTalent != null && unit != null && unit.HasFact(SphereDestruction.ExplosiveOrbTalent) && recipe?.TemplateKey == "ExplosiveOrb")
                list.Add(new WorkbenchOptionItem("ExpandOrb", "扩展爆裂球体 (+1 SP)", "将爆炸半径提升至 10 尺 + 5 尺/CL", 1));
            return list;
        }

        public int CalculateCost(UnitDescriptor unit, SphereAbilityRecipe recipe) =>
            SphereDestruction.CalculateRecipeCost(unit, recipe, recipe?.TemplateKey);

        public bool IsFullRound(UnitDescriptor unit, SphereAbilityRecipe recipe) =>
            recipe != null && recipe.TemplateKey != "EnergyAura" && recipe.HasFlag("GatherEnergy")
            && SphereDestruction.GatherEnergyTalent != null && unit != null && unit.HasFact(SphereDestruction.GatherEnergyTalent);

        public string DescribeRecipe(UnitDescriptor unit, SphereAbilityRecipe recipe) =>
            SphereDestruction.DescribeRecipe(unit, recipe);

        public Sprite GetIcon(SphereAbilityRecipe recipe) =>
            SphereDestruction.GetBlastIcon(recipe?.GetSelection("BlastType1", "Bludgeoning") ?? "Bludgeoning");

        public int GetCustomSlotCount(string templateKey) => SphereDestruction.CustomSlotsPerShape;

        public BlueprintAbility GetCustomSlotBlueprint(string templateKey, int slotIndex) =>
            SphereDestruction.GetCustomSlotBlueprint(templateKey, slotIndex);

        public void ExecuteRecipe(SphereAbilityRecipe recipe, MechanicsContext context, TargetWrapper target)
        {
            bool isAoE = recipe?.TemplateKey == "ExplosiveOrb" || recipe?.TemplateKey == "SculptCone" || recipe?.TemplateKey == "SculptLine";
            ContextActionDestructiveBlast.ExecuteBlast(context, context?.MaybeCaster, target?.Unit, recipe, isAoE);
        }
    }
}
