// COTW-0085 Phantom graph: private class, shared progression, six emotion
// archetypes and marked units, plus the 24 phantom emotion features and the
// master ability builders. Contract C-0085-20261115-r1. Native shared roots
// are read-only donors; every private asset carries the 0085 salt.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Designers.Mechanics.EquipmentEnchants;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.Designers.Mechanics.Buffs;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Alignments;
using Kingmaker.Designers.EventConditionActionSystem.Conditions;
using Kingmaker.ElementsSystem;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.RuleSystem;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.TargetCheckers;
using Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;
using Kingmaker.UnitLogic.Abilities.Components.AreaEffects;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.UnitLogic.Mechanics.Conditions;
using Kingmaker.UnitLogic.Mechanics.Properties;
using Kingmaker.Utility;
using static CallOfTheWild.Wrath.Prototype.PsychicAssets;
using static CallOfTheWild.Wrath.Prototype.Spiritualist0085Ids;

namespace CallOfTheWild.Wrath.Prototype
{
    internal static class Phantom0085
    {
        private static readonly int[] GrowthLevels = { 2, 4, 6, 8, 9, 12, 13, 15 };

        private static BlueprintGuid Id(string token) => Spiritualist0085Ids.Id(token);
        private static Kingmaker.Localization.LocalizedString Text(string token, string suffix, string value) =>
            PsychicAssets.Text("Spiritualist0085" + token, suffix, value);

        internal static string NameOf(BlueprintUnitFact fact) => PsychicAssets.PeekText(fact) ?? fact?.name ?? "";
        internal static string DescOf(BlueprintUnitFact fact) => PsychicAssets.PeekText(fact, true) ?? "";

        // CotW passed a per-emotion icon into createPhantom and reused it for the
        // emotion progression and the Potent Phantom capstone. The port builds
        // those blueprints from scratch, so the presentation layer needs the
        // donor spec explicitly.
        internal static string EmotionCn(string name) => name switch
        {
            "Anger" => "愤怒",
            "Despair" => "绝望",
            "Hatred" => "憎恨",
            "Fear" => "恐惧",
            "Zeal" => "狂热",
            "Kindness" => "仁慈",
            _ => name
        };

        internal static readonly Dictionary<string, string> EmotionIcon = new Dictionary<string, string>
        {
            { "Anger", "guid:97b991256e43bb140b263c326f690ce2" },
            { "Despair", "guid:4baf4109145de4345861fe0f2209d903" },
            { "Fear", "guid:f08a7239aa961f34c8301518e71d4cdf" },
            { "Hatred", "guid:08cb5f4c3b2695e44971bf5c45205df0" },
            { "Kindness", "guid:caae1dc6fcf7b37408686971ee27db13" },
            { "Zeal", "guid:87ab2fed7feaaff47b62a3320a57ad8d" }
        };

        // ---- Phantom class (data from Fighter/Animal donors) ----
        // The class must stay visible: CharGenClassPhaseVM builds the level-up
        // class list for a pet from ProgressionRoot.AvailablePetClasses filtered by
        // (MeetsPrerequisites || !HideIfRestricted) && !HideInUI. A hidden class is
        // therefore replaced by the only other pet class, the native animal
        // companion, which is exactly what the phantom's level-up used to offer.
        // The identity prerequisite keeps the class off every other pet: an animal
        // companion is a pet too, so PrerequisiteIsPet alone would let a druid's wolf
        // take phantom levels.
        internal static BlueprintCharacterClass BuildPhantomClass(FactoryShim f, BlueprintCharacterClass fighter,
            BlueprintCharacterClass animal, BlueprintCharacterClass druid, BlueprintStatProgression savesLow,
            BlueprintFeature identity)
        {
            const string ClassDescription = "成为唤魂师并非一种职业召唤，而是一种异象。唤魂师是一位强大魅影的主人，她能够将其召唤显形以听候差遣，并驾驭生死、思绪与梦魇、暗影与启示的力量。";
            var onlyPhantom = new PrerequisiteFeature { name = "Phantom0085OnlyPhantom" };
            Set(onlyPhantom, "m_Feature", Ref<BlueprintFeatureReference>(identity));
            var cls = f.Add(new BlueprintCharacterClass
            {
                LocalizedName = PsychicAssets.Text("Spiritualist0085Phantom", "name", "魅影"),
                LocalizedDescription = PsychicAssets.Text("Spiritualist0085Phantom", "description", ClassDescription),
                LocalizedDescriptionShort = PsychicAssets.Text("Spiritualist0085Phantom", "short", "唤魂师的灵质伙伴。"),
                // A phantom gets 2 + Int mod skill points per HD, and its low
                // Intelligence must not reduce that. The phantom's Int is fixed at
                // 7 (-2), so the base has to be 4 for the net to stay at 2.
                SkillPoints = 4,
                IsArcaneCaster = false, IsDivineCaster = false, PrestigeClass = false,
                HideInUI = false, HideIfRestricted = true,
                ClassSkills = new[] { StatType.SkillPersuasion, StatType.SkillPerception, StatType.SkillLoreReligion, StatType.SkillStealth },
                RecommendedAttributes = Array.Empty<StatType>(), NotRecommendedAttributes = Array.Empty<StatType>(),
                PrimaryColor = fighter.PrimaryColor, SecondaryColor = fighter.SecondaryColor,
                StartingGold = fighter.StartingGold,
                MaleEquipmentEntities = animal.MaleEquipmentEntities,
                FemaleEquipmentEntities = animal.FemaleEquipmentEntities,
                ComponentsArray = new BlueprintComponent[]
                {
                    new PrerequisiteIsPet { name = "Phantom0085OnlyPet" }, onlyPhantom
                }
            }, "PhantomClass", "魅影", ClassDescription);
            Set(cls, "HitDie", DiceType.D10);
            Set(cls, "m_BaseAttackBonus", Get(fighter, "m_BaseAttackBonus"));
            Set(cls, "m_FortitudeSave", Ref<BlueprintStatProgressionReference>(savesLow));
            Set(cls, "m_ReflexSave", Ref<BlueprintStatProgressionReference>(savesLow));
            Set(cls, "m_WillSave", Ref<BlueprintStatProgressionReference>(savesLow));
            Set(cls, "m_StartingItems", Get(animal, "m_StartingItems"));
            Set(cls, "m_EquipmentEntities", Get(animal, "m_EquipmentEntities"));
            Set(cls, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());
            Set(cls, "m_Icon", fighter.Icon);
            return cls;
        }

        // Hidden marker fact carried by every phantom unit. It exists so the native
        // animal companion class can be excluded from a phantom's level-up class
        // list without touching real animal companions.
        internal static BlueprintFeature BuildIdentity(FactoryShim f)
        {
            var identity = f.Feature("Phantom0085Identity", "魅影",
                "标记唤魂师的灵质伙伴。",
                new Phantom0085NoOp { name = "Phantom0085IdentityNoOp" });
            identity.HideInUI = true;
            identity.HideInCharacterSheetAndLevelUp = true;
            return identity;
        }

        internal static void ExcludeAnimalCompanionClass(BlueprintCharacterClass animal, BlueprintFeature identity)
        {
            if (animal == null || identity == null) return;
            if (animal.GetComponents<PrerequisiteNoFeature>().Any(p => p.Feature?.AssetGuid == identity.AssetGuid)) return;
            var gate = new PrerequisiteNoFeature { name = "Phantom0085NotAnAnimalCompanion" };
            Set(gate, "m_Feature", Ref<BlueprintFeatureReference>(identity));
            // The identity fact can be absent from a level-up preview clone even
            // though the underlying unit blueprint is a phantom. Keep the native
            // no-feature gate for ordinary runtime units and add a blueprint-based
            // prerequisite so AnimalCompanionClass is never selectable by phantoms.
            var blueprintGate = new Phantom0085NotPhantomPrerequisite
            {
                name = "Phantom0085AnimalClassBlueprintGate"
            };
            animal.ComponentsArray = animal.ComponentsArray.Concat(new BlueprintComponent[] { gate, blueprintGate }).ToArray();
        }

        // ---- Shared phantom progression (levels follow the master) ----
        internal static BlueprintProgression BuildPhantomProgression(FactoryShim f, BlueprintCharacterClass phantomClass)
        {
            var native = f.Cache;
            T Native<T>(string guid) where T : SimpleBlueprint => native.Load(BlueprintGuid.Parse(guid)) as T;

            var outsider = Native<BlueprintFeature>(OutsiderTypeId);
            var ray = Native<BlueprintFeature>(RayCalculateId);
            var touch = Native<BlueprintFeature>(TouchCalculateId);
            var devotion = Native<BlueprintFeature>(DevotionId);
            var undeadNature = f.Feature("PhantomUndeadNature", "灵体本质",
                "魅影没有体质属性，改用魅力调整值计算生命值与强韧豁免（并免疫体质伤害与吸取）。与常规不死生物不同，魅影不免疫睡眠、麻痹、震慑、影响心灵或需要强韧豁免的效果。受到引导正/负能量、治疗/造成伤害法术及类似效果影响时，魅影受到的结果与其唤魂师一致。",
                new UndeadHealth { name = "Phantom0085UndeadHealth" },
                new AddImmunityToAbilityScoreDamage
                {
                    name = "Phantom0085ConDamageImmunity",
                    Drain = true,
                    StatTypes = new[] { StatType.Constitution }
                },
                new Phantom0085UndeadNature { name = "Phantom0085UndeadNature" });
            undeadNature.IsClassFeature = true;
            Set(undeadNature, "m_Icon", Get(Native<BlueprintBuff>(GhostFxId), "m_Icon"));
            // Keep the phantom unit's rules-defined base +2 natural armor, and
            // grant +2 additional natural armor at each growth step (8 ranks total:
            // +4 at level 6, +16 at level 20, on top of the permanent base +2).
            // Using a ranked AddStatBonus feature makes each step visible on the
            // progression chart and automatically reapplies when Rank increments.
            var naturalArmor = f.Feature("PhantomNaturalArmor", "天生护甲成长",
                "魅影的基础+2天生护甲加值在2、5、7、10、12、15、17和20级时各再提高+2。",
                new AddStatBonus
                {
                    name = "Phantom0085NaturalArmorBonus",
                    Stat = StatType.AC,
                    Descriptor = ModifierDescriptor.NaturalArmor,
                    Value = 2
                });
            naturalArmor.Ranks = 8;
            naturalArmor.IsClassFeature = true;
            Set(naturalArmor, "m_Icon", Get(Native<BlueprintFeature>(NaturalArmorGrowthId), "m_Icon"));
            var attrGrowth = BuildAttributeGrowth(f, "PhantomDexChaGrowth", StatType.Dexterity);
            var rawMultiAttack = Native<BlueprintFeature>("a634f97d23662b347872ffcf580495b3");
            var multiAttack = f.Feature("PhantomMultiattack", "多重攻击",
                "7级时，魅影获得多重攻击作为奖励专长，使用天生武器进行次要攻击时仅承受-2减值（而非-5）。",
                (rawMultiAttack.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                    .Select(c => (BlueprintComponent)CopyData(c)).ToArray());
            Set(multiAttack, "m_Icon", Get(Native<BlueprintFeature>(NaturalArmorGrowthId), "m_Icon"));

            // DR 5/slashing at 1; DR magic 5/10/15 at 4/8/12; DR 15/- text at 15
            // (original component actually sets 5/slashing; contract keeps code).
            var drSlashing = f.Feature("PhantomDR5Slashing", "伤害减免 I", "魅影获得DR 5/挥砍。",
                new AddDamageResistancePhysical { name = "Phantom0085DR5Slashing", Value = new ContextValue { Value = 5 }, BypassedByForm = true, Form = PhysicalDamageForm.Slashing });
            CotWPresentation0099.ApplyIconSpec(drSlashing, "guid:9e1ad5d6f87d19e4d8883d63a6e35568");
            var drMagic = f.Feature("PhantomDRMagic", "伤害减免 II",
                "4级时，魅影获得DR 5/魔法。8级时提升至DR 10/魔法，12级时提升至DR 15/魔法。",
                new AddDamageResistancePhysical { name = "Phantom0085DRMagic", Value = new ContextValue { ValueType = ContextValueType.Rank }, BypassedByMagic = true },
                Rank(phantomClass, "Custom", 7, 5, 11, 10, 20, 15));
            CotWPresentation0099.ApplyIconSpec(drMagic, "guid:9e1ad5d6f87d19e4d8883d63a6e35568");
            // C-0085 revision: the original component actually set 5/slashing
            // while the prose says 15/-; the frozen contract implements 15/-.
            var dr15 = f.Feature("PhantomDR15", "伤害减免 III", "15级时，魅影的伤害减免变为DR 15/-。",
                new AddDamageResistancePhysical { name = "Phantom0085DR15", Value = new ContextValue { Value = 15 } });
            CotWPresentation0099.ApplyIconSpec(dr15, "guid:9e1ad5d6f87d19e4d8883d63a6e35568");

            // Slam dice: standard 1d6/1d8/1d10/2d6/2d8 at 1/4/7/10/13.
            var slamDice = f.Feature("PhantomSlamDamage", "挥击伤害",
                "魅影拥有两次挥击天生武器攻击。中型魅影的挥击伤害在1-3级为1d6，4-6级为1d8，7-9级为1d10，10-12级为2d6，13级及以上为2d8。",
                new AddProficiencies { name = "Phantom0085SlamProficiency", WeaponProficiencies = new[] { WeaponCategory.Slam } },
                new Phantom0085SlamDice { name = "Phantom0085SlamDice", Large = false, PhantomClass = Ref<BlueprintCharacterClassReference>(phantomClass) },
                SlamRank(phantomClass));
            slamDice.ReapplyOnLevelUp = true;
            var magicAttacks = f.Feature("PhantomMagicAttacks", "魔法攻击",
                "从3级开始，在克服伤害减免时，魅影的挥击攻击视作魔法武器。",
                new AddOutgoingPhysicalDamageProperty
                {
                    name = "Phantom0085MagicAttacks",
                    NaturalAttacks = true,
                    NotUnarmed = true,
                    AddMagic = true
                });
            var alignedAttacks = f.Feature("PhantomAlignedAttacks", "阵营攻击",
                "10级时，在克服伤害减免方面，魅影的所有武器视为具有与该魅影阵营相同的阵营属性。",
                new Phantom0085AlignedAttacks { name = "Phantom0085AlignedAttacks" });
            Set(alignedAttacks, "m_Icon", Get(Native<BlueprintFeature>(DevotionId), "m_Icon"));
            var deliverTouchDisplay = BuildDeliverTouchSpellsDisplay(f);
            var extraSkill = BuildExtraClassSkill(f);

            var progression = f.Progression("PhantomProgression", "魅影", "魅影职业进阶。",
                new[]
                {
                    Entry(1, outsider, undeadNature, drSlashing, slamDice, ray, touch),
                    Entry(2, naturalArmor, attrGrowth, extraSkill),
                    Entry(3, magicAttacks, deliverTouchDisplay),
                    Entry(4, attrGrowth, drMagic),
                    Entry(5, naturalArmor, devotion),
                    Entry(6, attrGrowth),
                    Entry(7, naturalArmor, multiAttack),
                    Entry(8, attrGrowth),
                    Entry(9, attrGrowth),
                    Entry(10, naturalArmor, alignedAttacks),
                    Entry(11),
                    Entry(12, naturalArmor, attrGrowth),
                    Entry(13, attrGrowth),
                    Entry(14),
                    Entry(15, naturalArmor, attrGrowth, dr15),
                    Entry(16),
                    Entry(17, naturalArmor),
                    Entry(18), Entry(19),
                    Entry(20, naturalArmor)
                },
                new[] { Group(slamDice, magicAttacks, alignedAttacks, deliverTouchDisplay, devotion), Group(drSlashing, drMagic, dr15), Group(naturalArmor), Group(attrGrowth) });
            Set(progression, "m_Classes", new[] { new BlueprintProgression.ClassWithLevel { m_Class = Ref<BlueprintCharacterClassReference>(phantomClass) } });
            Set(progression, "m_Icon", phantomClass.Icon);
            return progression;
        }

        private static BlueprintFeatureSelection BuildExtraClassSkill(FactoryShim f)
        {
            var selection = f.Native<BlueprintFeatureSelection>(SkillFocusSelectionId);
            var options = new List<BlueprintFeature>();
            foreach (var reference in (BlueprintFeatureReference[])Get(selection, "m_AllFeatures"))
            {
                var focus = f.Cache.Load(reference.Guid) as BlueprintFeature;
                var bonus = focus?.GetComponent<AddContextStatBonus>();
                if (bonus == null) continue;
                var stat = bonus.Stat;
                var option = f.Feature("PhantomExtraSkill" + stat, "额外本职技能：" + stat,
                    "魅影可以选择1项额外技能作为其本职技能。",
                    new AddClassSkill { name = "Phantom0085ExtraClassSkill" + stat, Skill = stat });
                options.Add(option);
            }
            var result = f.Add(new BlueprintFeatureSelection { Ranks = 1 }, "PhantomExtraClassSkill", "额外本职技能",
                "魅影可以选择1项额外技能作为其本职技能。");
            Set(result, "m_Features", options.Select(Ref<BlueprintFeatureReference>).ToArray());
            Set(result, "m_AllFeatures", options.Select(Ref<BlueprintFeatureReference>).ToArray());
            return result;
        }

        // ---- Marked private unit per emotion ----
        internal static BlueprintUnit BuildUnit(FactoryShim f, BlueprintsCache cache, BlueprintCharacterClass phantomClass, EmotionRow row)
        {
            var spectre = f.Native<BlueprintUnit>(SpectreUnitId);
            var smilodon = f.Native<BlueprintUnit>(SmilodonUnitId);
            var ghostFx = f.Native<BlueprintBuff>(GhostFxId);
            var naturalArmor2 = f.Native<BlueprintUnitFact>(NaturalArmor2Id);
            var slam = f.Native<BlueprintItemWeapon>(SlamWeaponId);
            var dog = f.Native<BlueprintUnit>("918939943bf32ba4a95470ea696c2ba5");
            var faction = f.Native<BlueprintFaction>(NeutralsFactionId);

            if (spectre == null || smilodon == null || ghostFx == null || naturalArmor2 == null || slam == null || dog == null)
                throw new InvalidOperationException("0085 unit donor missing: spectre=" + (spectre != null) + " smilodon=" + (smilodon != null) + " ghostFx=" + (ghostFx != null) + " armor2=" + (naturalArmor2 != null) + " slam=" + (slam != null) + " dog=" + (dog != null));
            if (spectre.Body == null)
                throw new InvalidOperationException("0085 spectre body not hydrated");
            // EntityCreationController.SpawnUnit + UnitDescriptor.Initialize touch far
            // more than the visible fields: Prefab (dereferenced first), Skills
            // (SetSkills reads every entry), StartingInventory (AddStartingInventory
            // enumerates it) and FactionOverrides (AttackFactions). A hand-built unit
            // left them null, so every spawn threw and no phantom ever appeared
            // (GameLog: ComponentRuntime[Spiritualist0085AddPet...], then
            // "Object reference not set ... UnitDescriptor.SetSkills"). Every donor
            // field the spawn path reads is copied below.
            var unit = f.Add(new BlueprintUnit
            {
                Alignment = Kingmaker.Enums.Alignment.TrueNeutral,
                Strength = row.Str, Dexterity = row.Dex, Constitution = 13, Intelligence = 7, Wisdom = 10, Charisma = 13,
                Speed = 30.Feet(),
                Faction = faction,
                ComponentsArray = new BlueprintComponent[]
                {
                    new AllowDyingCondition { name = "Phantom0085AllowDying" },
                    new AddResurrectOnRest { name = "Phantom0085ResurrectOnRest" },
                    new NPCWithAura { name = "Phantom0085NpcWithAura" },
                    new Phantom0085Marker { name = "Phantom0085Marker", Emotion = row.Name }
                }
            }, row.Name + "PhantomUnit", EmotionCn(row.Name) + "魅影", row.Description);
            foreach (var field in new[] { "Skills", "FactionOverrides", "m_Type", "Gender", "Color", "Size", "MaxHP", "BaseAttackBonus", "AlternativeBrains" })
                Set(unit, field, CopyData(Get(spectre, field)));
            Set(unit, "m_StartingInventory", Array.Empty<BlueprintItemReference>());
            // Every phantom has the rules-defined base +2 natural armor before
            // class-level growth. PhantomNaturalArmor supplies only the additional
            // progression bonus (+4 at level 6, for +6 total including this base).
            Set(unit, "m_AddFacts", new[] { Ref<BlueprintUnitFactReference>(naturalArmor2), Ref<BlueprintUnitFactReference>(ghostFx) });
            Set(unit, "m_Brain", Get(dog, "m_Brain"));
            Set(unit, "m_Race", null);
            var body = CopyData(spectre.Body);
            Set(body, "m_EmptyHandWeapon", Ref<BlueprintItemWeaponReference>(slam));
            Set(body, "m_PrimaryHand", null);
            Set(body, "m_SecondaryHand", null);
            body.DisableHands = false;
            Set(body, "m_AdditionalLimbs", Array.Empty<BlueprintItemWeaponReference>());
            Set(body, "m_AdditionalSecondaryLimbs", Array.Empty<BlueprintItemWeaponReference>());
            unit.Body = body;
            // SpawnUnit dereferences BlueprintUnit.Prefab before creating the view;
            // without a view link it NREs before any entity exists.
            var prefab = Get(spectre, "Prefab") as Kingmaker.ResourceLinks.UnitViewLink;
            if (prefab == null || string.IsNullOrEmpty(prefab.AssetId))
                throw new InvalidOperationException("0085 spectre prefab link missing");
            Set(unit, "Prefab", new Kingmaker.ResourceLinks.UnitViewLink { AssetId = prefab.AssetId });
            // Visual donor: Smilodon metadata with ghost footsteps and black blood.
            // The offline host may not hydrate nested visual settings; fall back
            // to a fresh instance so registration never depends on scene assets.
            // Copied, not shared: mutating the donor's Visual would also repaint
            // every smilodon in the game.
            var visual = (Kingmaker.Blueprints.UnitVisualParams)CopyData(
                Get(smilodon, "Visual") ?? Get(spectre, "Visual")) ?? new Kingmaker.Blueprints.UnitVisualParams();
            visual.BloodType = Kingmaker.Visual.HitSystem.BloodType.BlackUndead;
            visual.FootstepSoundSizeType = Kingmaker.Visual.Sound.FootstepSoundSizeType.Ghost;
            var spectreVisual = Get(spectre, "Visual");
            if (spectreVisual != null)
                // UnitVisualParams.Barks is a read-only property (Barks => m_Barks?.Get());
                // copying the backing reference is the only writable route.
                Set(visual, "m_Barks", Get(spectreVisual, "m_Barks"));
            unit.Visual = visual;
            Set(unit, "m_Portrait", Get(spectre, "m_Portrait"));
            return unit;
        }

        internal static BlueprintArchetype BuildArchetype(FactoryShim f, BlueprintCharacterClass phantomClass, EmotionRow row)
        {
            var savesHigh = f.Native<BlueprintStatProgression>(SavesHighId);
            var archetype = f.Add(new BlueprintArchetype
            {
                AddFeatures = Array.Empty<LevelEntry>(), RemoveFeatures = Array.Empty<LevelEntry>()
            }, row.Name + "PhantomArchetype", EmotionCn(row.Name), row.Description);
            Set(archetype, "m_ParentClass", phantomClass);
            if (row.Fort) Set(archetype, "m_FortitudeSave", Ref<BlueprintStatProgressionReference>(savesHigh));
            if (row.Ref) Set(archetype, "m_ReflexSave", Ref<BlueprintStatProgressionReference>(savesHigh));
            if (row.Will) Set(archetype, "m_WillSave", Ref<BlueprintStatProgressionReference>(savesHigh));

            // Emotion skills: class skills plus ranks equal to phantom level.
            var skillFeature = f.Feature(row.Name + "PhantomSkills", "", "",
                new AddClassSkill { name = "Phantom0085Skill" + row.Name + "A", Skill = row.Skills[0] },
                new AddClassSkill { name = "Phantom0085Skill" + row.Name + "B", Skill = row.Skills[1] },
                new Phantom0085SkillRanks { name = "Phantom0085SkillRanks" + row.Name, Skills = row.Skills });
            skillFeature.HideInUI = true;
            skillFeature.HideInCharacterSheetAndLevelUp = true;

            var add = new List<LevelEntry> { Entry(1, skillFeature) };
            var remove = new List<LevelEntry>();
            var baseTrait = BuildBaseTrait(f, phantomClass, row);
            if (baseTrait != null) add[0] = Entry(1, skillFeature, baseTrait);

            if (row.LargeSlam)
            {
                // Anger: STR/CHA growth replaces DEX/CHA (slam size increase moves to 4th-level Powerful Strike).
                var strCha = BuildAttributeGrowth(f, "PhantomStrChaGrowth", StatType.Strength);
                foreach (var level in GrowthLevels) add.Add(Entry(level, strCha));
                var dexCha = f.Find<BlueprintFeature>("PhantomDexChaGrowth");
                foreach (var level in GrowthLevels) remove.Add(Entry(level, dexCha));
            }
            archetype.AddFeatures = add.ToArray();
            archetype.RemoveFeatures = remove.ToArray();
            return archetype;
        }

        private static BlueprintFeature BuildAttributeGrowth(FactoryShim f, string token, StatType primary)
        {
            var primaryCn = primary == StatType.Strength ? "力量" : "敏捷";
            var growth = f.Feature(token, "魅影专精", "魅影的" + primaryCn + "和魅力各获得+1加值。",
                new AddStatBonus { name = token + "Primary", Stat = primary, Descriptor = ModifierDescriptor.None, Value = 1 },
                new AddStatBonus { name = token + "Charisma", Stat = StatType.Charisma, Descriptor = ModifierDescriptor.None, Value = 1 });
            growth.Ranks = GrowthLevels.Length;
            return growth;
        }

        private static BlueprintFeature BuildBaseTrait(FactoryShim f, BlueprintCharacterClass phantomClass, EmotionRow row)
        {
            switch (row.BaseTrait)
            {
                case "PowerAttack":
                    var sharedPa = f.Buff("AngerSharedPowerAttackBuff", "共享专长：猛力攻击",
                        "当魅影的情感羁绊为愤怒时，若唤魂师没有猛力攻击专长，则随时获得其好处。",
                        Facts(f.Native<BlueprintFeature>(PowerAttackId)));
                    SetEnum(sharedPa, "m_Flags", "HiddenInUi");
                    return f.Feature("AngerPhantomBase", "蛮力",
                        "该魅影在力量上获得+2加值，在敏捷上承受-2减值。随着唤魂师等级提升，愤怒灵不获得敏捷加值，而是改为获得力量加值。此外，该魅影获得猛力攻击作为奖励专长，且该奖励专长随时共享给唤魂师。",
                        new AddStatBonus { name = "Phantom0085AngerStr", Stat = StatType.Strength, Descriptor = ModifierDescriptor.UntypedStackable, Value = 2 },
                        new AddStatBonus { name = "Phantom0085AngerDex", Stat = StatType.Dexterity, Descriptor = ModifierDescriptor.UntypedStackable, Value = -2 },
                        Facts(f.Native<BlueprintFeature>(PowerAttackId)));
                case "IntimidatingProwess":
                    var sharedIp = f.Buff("DespairSharedIntimidatingProwessBuff", "共享专长：威逼",
                        "当魅影的情感羁绊为绝望（无望）时，若唤魂师没有威逼专长，则随时获得其好处。",
                        Facts(f.Native<BlueprintFeature>(IntimidatingProwessId)));
                    SetEnum(sharedIp, "m_Flags", "HiddenInUi");
                    return f.Feature("DespairPhantomBase", "威逼",
                        "该魅影获得威逼作为奖励专长，且该奖励专长随时共享给唤魂师。",
                        Facts(f.Native<BlueprintFeature>(IntimidatingProwessId)));
                case "WeaponFinesse":
                    var sharedWf = f.Buff("HatredSharedWeaponFinesseBuff", "共享专长：武器娴熟",
                        "当魅影的情感羁绊为憎恨时，若唤魂师没有武器娴熟专长，则随时获得其好处。",
                        Facts(f.Native<BlueprintFeature>(WeaponFinesseId)));
                    SetEnum(sharedWf, "m_Flags", "HiddenInUi");
                    return f.Feature("HatredPhantomBase", "武器娴熟",
                        "该魅影获得武器娴熟作为奖励专长，且该奖励专长随时共享给唤魂师。",
                        Facts(f.Native<BlueprintFeature>(WeaponFinesseId)));
                case "Stealthy":
                    var sharedStealthy = f.Buff("FearSharedStealthyBuff", "共享专长：藏踪匿迹",
                        "当魅影的情感羁绊为恐惧时，若唤魂师没有藏踪匿迹专长，则随时获得其好处。",
                        Facts(f.Native<BlueprintFeature>(StealthyId)));
                    SetEnum(sharedStealthy, "m_Flags", "HiddenInUi");
                    return f.Feature("FearPhantomBase", "藏踪匿迹",
                        "该魅影获得藏踪匿迹作为奖励专长，且该奖励专长随时共享给唤魂师。",
                        Facts(f.Native<BlueprintFeature>(StealthyId)));
                case "Diehard":
                    var sharedDh = f.Buff("ZealSharedDiehardBuff", "共享专长：顽强",
                        "当魅影的情感羁绊为狂热时，若唤魂师没有顽强专长，则随时获得其好处。",
                        Facts(f.Native<BlueprintFeature>(DiehardId)));
                    SetEnum(sharedDh, "m_Flags", "HiddenInUi");
                    return f.Feature("ZealPhantomBase", "顽强",
                        "该魅影获得顽强作为奖励专长，且该奖励专长随时共享给唤魂师。",
                        Facts(f.Native<BlueprintFeature>(DiehardId)));
                case "HelpfulAid":
                    var aidIcon = Get(f.Native<BlueprintFeature>(DevotionId), "m_Icon");
                    var helpfulAidFeat = f.Feature("HelpfulAidFeat", "协力援护",
                        "当你使用“援助他人”动作时，为盟友提供的攻击检定或AC加值（或对敌人施加的对应减值）额外提高2点。",
                        new FeatureTagsComponent { name = "Phantom0085HelpfulAidTags", FeatureTags = FeatureTag.Teamwork | FeatureTag.Defense });
                    helpfulAidFeat.Groups = new[] { FeatureGroup.Feat };
                    Set(helpfulAidFeat, "m_Icon", aidIcon);
                    var sharedHelpful = f.Buff("KindnessSharedHelpfulAidBuff", "共享专长：协力援护",
                        "当魅影的情感羁绊为仁慈时，若唤魂师没有协力援护专长，则随时获得其好处。",
                        Facts(helpfulAidFeat));
                    SetEnum(sharedHelpful, "m_Flags", "HiddenInUi");
                    Set(sharedHelpful, "m_Icon", aidIcon);
                    var kindnessBase = f.Feature("KindnessPhantomBase", "协力援护",
                        "该魅影获得协力援护作为奖励专长，且该奖励专长随时共享给唤魂师。",
                        Facts(helpfulAidFeat));
                    Set(kindnessBase, "m_Icon", aidIcon);
                    return kindnessBase;
                default:
                    return null;
            }
        }

        internal static void AttachArchetype(FactoryShim f, BlueprintUnit unit, BlueprintArchetype archetype,
            EmotionRow row, BlueprintFeature identity)
        {
            // No level is granted here: every phantom level, including the first,
            // is spent by the player in the level-up screen. The archetype is
            // attached to the class data separately by Phantom0085ArchetypeSeed,
            // so the emotion's features still arrive with the first level.
            var add = new AddClassLevels
            {
                name = "Phantom0085AddClassLevels",
                DoNotApplyAutomatically = false, Levels = 0,
                Skills = new[] { StatType.SkillAthletics, StatType.SkillMobility, StatType.SkillStealth,
                    StatType.SkillPersuasion, StatType.SkillKnowledgeArcana }.Except(row.Skills).ToArray(),
                Selections = Array.Empty<SelectionEntry>()
            };
            var facts = (BlueprintUnitFactReference[])Get(unit, "m_AddFacts") ?? Array.Empty<BlueprintUnitFactReference>();
            if (identity != null)
                facts = facts.Concat(new[] { Ref<BlueprintUnitFactReference>(identity) }).ToArray();
            // The two focus skills must have ranks equal to the phantom's HD from
            // level one on. Carrying the skill feature on the unit itself makes
            // that independent of how the level was granted.
            var skillFeature = f.Find<BlueprintFeature>(row.Name + "PhantomSkills");
            if (skillFeature != null && !facts.Any(r => r.Guid == skillFeature.AssetGuid))
                facts = facts.Concat(new[] { Ref<BlueprintUnitFactReference>(skillFeature) }).ToArray();
            Set(unit, "m_AddFacts", facts);
            Set(add, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(archetype.GetParentClass()));
            Set(add, "m_Archetypes", new[] { Ref<BlueprintArchetypeReference>(archetype) });
            Set(add, "m_MemorizeSpells", Array.Empty<BlueprintAbilityReference>());
            Set(add, "m_SelectSpells", Array.Empty<BlueprintAbilityReference>());
            var seed = new Phantom0085ArchetypeSeed { name = "Phantom0085ArchetypeSeed" + row.Name };
            seed.CharacterClass = Ref<BlueprintCharacterClassReference>(archetype.GetParentClass());
            seed.Archetype = Ref<BlueprintArchetypeReference>(archetype);
            unit.ComponentsArray = unit.ComponentsArray.Concat(new BlueprintComponent[] { add, seed }).ToArray();
        }

        // ---- Emotion features (shared between Phantom and Internalized Emotion) ----
        internal static BlueprintFeature[] BuildEmotionFeatures(FactoryShim f, BlueprintsCache cache,
            BlueprintCharacterClass character, BlueprintCharacterClass phantomClass, EmotionRow row,
            bool forMaster = false, BlueprintFeature[] petSources = null)
        {
            switch (row.Name)
            {
                case "Anger": return BuildAnger(f, character, phantomClass, forMaster, petSources);
                case "Despair": return BuildDespair(f, character, phantomClass, forMaster, petSources);
                case "Hatred": return BuildHatred(f, character, phantomClass, forMaster, petSources);
                case "Fear": return BuildFear(f, character, phantomClass, forMaster, petSources);
                case "Zeal": return BuildZeal(f, character, phantomClass, forMaster, petSources);
                case "Kindness": return BuildKindness(f, character, phantomClass, forMaster, petSources);
                default: throw new InvalidOperationException("0085 unknown emotion " + row.Name);
            }
        }

        private static void CopyPresentation(BlueprintUnitFact target, BlueprintUnitFact source)
        {
            if (target == null || source == null) return;
            Set(target, "m_DisplayName", Get(source, "m_DisplayName"));
            Set(target, "m_Description", Get(source, "m_Description"));
            Set(target, "m_Icon", Get(source, "m_Icon"));
        }


        private static ContextDurationValue SafeDuration(DurationRate rate, DiceType diceType, int diceCount, ContextValue bonus)
            => new ContextDurationValue
            {
                Rate = rate,
                DiceType = diceType,
                DiceCountValue = new ContextValue { ValueType = ContextValueType.Simple, Value = diceCount },
                BonusValue = bonus ?? new ContextValue { ValueType = ContextValueType.Simple, Value = 0 }
            };

        private static ContextActionApplyBuff Apply(BlueprintBuff buff, ContextDurationValue duration, string name, bool asChild = false)
        {
            var action = new ContextActionApplyBuff { name = name, DurationValue = duration ?? SafeDuration(DurationRate.Rounds, DiceType.Zero, 0, 0), AsChild = asChild };
            Set(action, "m_Buff", Ref<BlueprintBuffReference>(buff));
            return action;
        }

        private static AbilityAreaEffectBuff AreaBuff(BlueprintBuff buff, string name, params Condition[] conditions)
        {
            // Do NOT force StackingType.Stack here. A native area reapplies its
            // buff whenever a unit is found inside on a new round; with Stack
            // that piles up a fresh copy each time the area host is recreated
            // (phantom confine/manifest, rest, level-up) and the stale copies
            // keep their old SourceAreaEffectId so TryRemoveBuff can never find
            // them. The factory default Replace makes a reapplication overwrite
            // the same-blueprint buff instead, so there is only ever one.
            var area = new AbilityAreaEffectBuff
            {
                name = name,
                Condition = new ConditionsChecker { Conditions = conditions },
                CheckConditionEveryRound = conditions.Length > 0
            };
            Set(area, "m_Buff", Ref<BlueprintBuffReference>(buff));
            // Self-cleaning: on area-host recreation the old buff would otherwise
            // be orphaned (its SourceAreaEffectId points at a dead area) and a new
            // copy stacked on top. Keep exactly one live copy per unit.
            var existing = buff.ComponentsArray ?? Array.Empty<BlueprintComponent>();
            if (!existing.Any(c => c is Phantom0085AuraHygiene))
                buff.ComponentsArray = existing.Concat(new BlueprintComponent[]
                {
                    new Phantom0085AuraHygiene { name = "Phantom0085AuraHygiene" + name, AreaBacked = true }
                }).ToArray();
            return area;
        }

        private static ContextActionRemoveBuff RemoveFromCaster(BlueprintBuff buff, string name)
        {
            var action = new ContextActionRemoveBuff { name = name, OnlyFromCaster = true };
            Set(action, "m_Buff", Ref<BlueprintBuffReference>(buff));
            return action;
        }

        private static ContextConditionCasterHasFact HasFact(BlueprintUnitFact fact, string name, bool not = false)
        {
            var condition = new ContextConditionCasterHasFact { name = name, Not = not };
            Set(condition, "m_Fact", Ref<BlueprintUnitFactReference>(fact));
            return condition;
        }

        private static ContextConditionHasBuffFromCaster HasBuff(BlueprintBuff buff, string name, bool not = false)
        {
            var condition = new ContextConditionHasBuffFromCaster { name = name, Not = not };
            Set(condition, "m_Buff", Ref<BlueprintBuffReference>(buff));
            return condition;
        }

        private static ContextCalculateAbilityParamsBasedOnClass Params(BlueprintCharacterClass cls, StatType stat, string name)
        {
            var component = new ContextCalculateAbilityParamsBasedOnClass { name = name, StatType = stat };
            Set(component, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(cls));
            return component;
        }

        private static PrerequisiteNoFeature NoFeature(BlueprintFeature feature, string name)
        {
            var component = new PrerequisiteNoFeature { name = name };
            Set(component, "m_Feature", Ref<BlueprintFeatureReference>(feature));
            return component;
        }

        private static Conditional Cond(string name, Condition[] conditions, ActionList ifTrue, ActionList ifFalse)
            => new Conditional { name = name, ConditionsChecker = new ConditionsChecker { Conditions = conditions }, IfTrue = ifTrue, IfFalse = ifFalse };

        private static BlueprintActivatableAbility Toggle(FactoryShim f, string token, string name, string description,
            BlueprintBuff host, UnitCommand.CommandType command)
        {
            var toggle = f.Add(new BlueprintActivatableAbility
            {
                ActivationType = AbilityActivationType.WithUnitCommand,
                DeactivateIfOwnerDisabled = true
            }, token, name, description);
            Set(toggle, "m_ActivateWithUnitCommand", command);
            Set(toggle, "m_Buff", Ref<BlueprintBuffReference>(host));
            return toggle;
        }

        private static BlueprintFeature AuraFeature(FactoryShim f, string token, string name, string description,
            BlueprintAbilityAreaEffect area, UnitCommand.CommandType command, string iconPng = null, string iconSpec = null)
        {
            var host = AuraHost(f, token, name, description, area);
            var toggle = Toggle(f, token, name, description, host, command);
            var feature = f.Feature(token + "Feature", name, description, Facts(toggle));
            if (!string.IsNullOrEmpty(iconPng))
            {
                var sprite = PsychicOriginalIcons.Load(iconPng);
                Set(host, "m_Icon", sprite);
                Set(toggle, "m_Icon", sprite);
                Set(feature, "m_Icon", sprite);
            }
            else if (!string.IsNullOrEmpty(iconSpec))
            {
                CotWPresentation0099.ApplyIconSpec(host, iconSpec);
                CotWPresentation0099.ApplyIconSpec(toggle, iconSpec);
                CotWPresentation0099.ApplyIconSpec(feature, iconSpec);
            }
            return feature;
        }

        private static BlueprintBuff AuraHost(FactoryShim f, string token, string name, string description, BlueprintAbilityAreaEffect area)
        {
            var link = new AddAreaEffect { name = "Phantom0085AreaLink" + token };
            Set(link, "m_AreaEffect", Ref<BlueprintAbilityAreaEffectReference>(area));
            var host = f.Buff(token + "Host", name, description, link);
            SetEnum(host, "m_Flags", "HiddenInUi");
            return host;
        }

        private static ContextRankConfig Rank(BlueprintCharacterClass cls, string progression, params int[] thresholds)
            => ArchetypeBatch01445.Rank(cls, progression, thresholds);

        private static ContextRankConfig SlamRank(BlueprintCharacterClass cls)
            => Rank(cls, "Custom", 3, 0, 6, 1, 9, 2, 12, 3, 20, 4);

        private static ContextRankConfig RankMulti(BlueprintCharacterClass[] classes, string progression)
        {
            var r = new ContextRankConfig();
            SetEnum(r, "m_BaseValueType", "ClassLevel");
            SetEnum(r, "m_Progression", progression);
            Set(r, "m_Class", classes.Select(Ref<BlueprintCharacterClassReference>).ToArray());
            return r;
        }

        private static ActivatableAbilityResourceLogic BondedCost(BlueprintAbilityResource resource)
        {
            var c = new ActivatableAbilityResourceLogic { name = "Phantom0085BondedCost", SpendType = ActivatableAbilityResourceLogic.ResourceSpendType.NewRound };
            Set(c, "m_RequiredResource", Ref<BlueprintAbilityResourceReference>(resource));
            return c;
        }

        private static AddFeatureOnClassLevel ClassLevelGrant(BlueprintCharacterClass cls, int level, BlueprintFeature feature, string name)
        {
            var grant = new AddFeatureOnClassLevel { name = name, Level = level };
            Set(grant, "m_Class", Ref<BlueprintCharacterClassReference>(cls));
            Set(grant, "m_Feature", Ref<BlueprintFeatureReference>(feature));
            Set(grant, "m_AdditionalClasses", Array.Empty<BlueprintCharacterClassReference>());
            Set(grant, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());
            return grant;
        }

        private static LevelEntry Entry(int level, params BlueprintFeatureBase[] facts)
        {
            var e = new LevelEntry { Level = level };
            Set(e, "m_Features", facts.Select(Ref<BlueprintFeatureBaseReference>).ToList());
            return e;
        }

        private static UIGroup Group(params BlueprintFeatureBase[] facts)
        {
            var g = new UIGroup();
            Set(g, "m_Features", facts.Select(Ref<BlueprintFeatureBaseReference>).ToList());
            return g;
        }

        private static AddFacts Facts(params BlueprintUnitFact[] facts)
        {
            var result = new AddFacts { name = "Phantom0085GrantedFacts" };
            Set(result, "m_Facts", facts.Select(Ref<BlueprintUnitFactReference>).ToArray());
            return result;
        }

        internal static BlueprintFeatureSelection BuildAngerRagePowerSelection(FactoryShim f, BlueprintCharacterClass character, BlueprintCharacterClass phantomClass, bool forMaster)
        {
            var token = forMaster ? "InternalizedAngerRagePowerSelection" : "AngerPhantomRagePowerSelection";
            var nativePool = f.Native<BlueprintFeatureSelection>("28710502f46848d48b3f0d6132817c4e");
            var barbarian = f.Native<BlueprintCharacterClass>("f7d7eb166b3dd594fb330d085df41853");
            var sel = f.Add(new BlueprintFeatureSelection { Ranks = 1, IsClassFeature = true, IgnorePrerequisites = false },
                token, "狂怒扩展：狂暴之力",
                "选择一项狂暴之力与狂暴能力搭配使用；选择狂暴之力时将唤魂师等级视为野蛮人等级，计算狂暴之力效果时将魅影等级（或唤魂师等级）视为野蛮人等级。");
            Set(sel, "m_Icon", Get(nativePool, "m_Icon"));
            var nativeFeatures = ((BlueprintFeatureReference[])Get(nativePool, "m_AllFeatures") ?? Array.Empty<BlueprintFeatureReference>())
                .Select(r => f.Cache.Load(r.Guid) as BlueprintFeature)
                .Where(p => p != null)
                .ToArray();
            if (forMaster)
            {
                var refs = nativeFeatures.Select(Ref<BlueprintFeatureReference>).ToArray();
                Set(sel, "m_Features", refs);
                Set(sel, "m_AllFeatures", refs);
            }
            else
            {
                var prefix = "AngerPhantomRP";
                var choices = nativeFeatures.ToDictionary(
                    p => p.AssetGuid,
                    p => GrantToPet(f, prefix + p.name, p));
                foreach (var pair in choices)
                {
                    var nativePower = f.Cache.Load(pair.Key) as BlueprintFeature;
                    CopyPresentation(pair.Value, nativePower);
                    var prereqs = (nativePower.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                        .Where(c => c is Prerequisite)
                        .Select(c =>
                        {
                            var copy = (BlueprintComponent)CopyData(c);
                            if (copy is PrerequisiteFeature pf)
                            {
                                var reqRef = (BlueprintFeatureReference)Get(pf, "m_Feature");
                                if (reqRef != null && choices.TryGetValue(reqRef.Guid, out var mapped))
                                    Set(pf, "m_Feature", Ref<BlueprintFeatureReference>(mapped));
                            }
                            else if (copy is PrerequisiteFeaturesFromList pfl)
                            {
                                var reqRefs = (BlueprintFeatureReference[])Get(pfl, "m_Features") ?? Array.Empty<BlueprintFeatureReference>();
                                Set(pfl, "m_Features", reqRefs.Select(r => choices.TryGetValue(r.Guid, out var mapped) ? Ref<BlueprintFeatureReference>(mapped) : r).ToArray());
                            }
                            else if (copy is PrerequisiteNoFeature pnf)
                            {
                                var reqRef = (BlueprintFeatureReference)Get(pnf, "m_Feature");
                                if (reqRef != null && choices.TryGetValue(reqRef.Guid, out var mapped))
                                    Set(pnf, "m_Feature", Ref<BlueprintFeatureReference>(mapped));
                            }
                            return copy;
                        })
                        .ToList();
                    if (!prereqs.OfType<PrerequisiteNoFeature>().Any(pnf => ((BlueprintFeatureReference)Get(pnf, "m_Feature"))?.Guid == pair.Value.AssetGuid))
                    {
                        var noDup = new PrerequisiteNoFeature { name = "Phantom0085NoDup" + pair.Value.name };
                        Set(noDup, "m_Feature", Ref<BlueprintFeatureReference>(pair.Value));
                        prereqs.Add(noDup);
                    }
                    pair.Value.IsClassFeature = true;
                    pair.Value.ComponentsArray = pair.Value.ComponentsArray.Concat(prereqs).ToArray();
                }
                var options = choices.Values.Select(Ref<BlueprintFeatureReference>).ToArray();
                Set(sel, "m_Features", options);
                Set(sel, "m_AllFeatures", options);
            }
            var fakeLevels = new ClassLevelsForPrerequisites { name = "Phantom0085" + token + "FakeBarb", Modifier = 1.0, Summand = 0 };
            Set(fakeLevels, "m_FakeClass", Ref<BlueprintCharacterClassReference>(barbarian));
            Set(fakeLevels, "m_ActualClass", Ref<BlueprintCharacterClassReference>(character));
            Set(fakeLevels, "m_ForSelection", Ref<BlueprintFeatureSelectionReference>(sel));
            sel.ComponentsArray = new BlueprintComponent[] { fakeLevels };
            return sel;
        }

        private static BlueprintFeature[] BuildAnger(FactoryShim f, BlueprintCharacterClass character, BlueprintCharacterClass phantomClass,
            bool forMaster = false, BlueprintFeature[] petSources = null)
        {
            var prefix = forMaster ? "InternalizedAnger" : "Anger";
            var casterClass = forMaster ? character : phantomClass;
            var dcStat = forMaster ? StatType.Wisdom : StatType.Charisma;

            // 1st level: Strength Focus (Power Attack) + Spirit Rage
            var strengthFocus = f.Feature(prefix + "StrengthFocus", "蛮力",
                "该魅影在力量上获得+2加值，在敏捷上承受-2减值。随着唤魂师等级提升，愤怒灵不获得敏捷加值，而是改为获得力量加值。此外，该魅影获得猛力攻击作为奖励专长，且该奖励专长随时共享给唤魂师。",
                forMaster ? new BlueprintComponent[] { Facts(f.Native<BlueprintFeature>(PowerAttackId)) } : Array.Empty<BlueprintComponent>());

            var rageResource = f.Add(new BlueprintAbilityResource(), prefix + "SpiritRageResource", "", "");
            var rageAmount = Get(rageResource, "m_MaxAmount");
            Set(rageAmount, "BaseValue", 0);
            Set(rageAmount, "IncreasedByLevel", true);
            Set(rageAmount, "LevelIncrease", 2);
            Set(rageAmount, "IncreasedByStat", true);
            Set(rageAmount, "ResourceBonusStat", dcStat);
            Set(rageAmount, "m_Class", new[] { Ref<BlueprintCharacterClassReference>(casterClass) });
            Set(rageAmount, "m_ClassDiv", Array.Empty<BlueprintCharacterClassReference>());
            Set(rageAmount, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());
            Set(rageAmount, "m_ArchetypesDiv", Array.Empty<BlueprintArchetypeReference>());
            Set(rageResource, "m_MaxAmount", rageAmount);

            var nativeRageBuff = f.Native<BlueprintBuff>("da8ce41ac3cd74742b80984ccc3c9613");
            var rageBuff = CopyBlueprint(nativeRageBuff);
            rageBuff.AssetGuid = Id(prefix + "SpiritRageBuff");
            rageBuff.name = Spiritualist0085Ids.AssetPrefix + prefix + "SpiritRageBuff";
            f.Register(rageBuff, prefix + "SpiritRageBuff");

            var nativeRageToggle = f.Native<BlueprintActivatableAbility>("df6a2cce8e3a9bd4592fb1968b83f730");
            var rageToggle = CopyBlueprint(nativeRageToggle);
            rageToggle.AssetGuid = Id(prefix + "SpiritRageToggle");
            rageToggle.name = Spiritualist0085Ids.AssetPrefix + prefix + "SpiritRageToggle";
            Set(rageToggle, "m_Buff", Ref<BlueprintBuffReference>(rageBuff));
            rageToggle.ComponentsArray = (rageToggle.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                .Select(c => c is ActivatableAbilityResourceLogic l ? Rebind(l, rageResource) : (BlueprintComponent)CopyData(c))
                .ToArray();
            Set(rageToggle, "m_DisplayName", Text(prefix + "SpiritRageToggle", "name", "灵性狂暴"));
            Set(rageToggle, "m_Description", Text(prefix + "SpiritRageToggle", "description",
                "1级时，该魅影可以如同野蛮人一般进入狂暴状态，每日总轮数等于 魅影等级×2 + 其魅力调整值。在任何与狂暴相关的效果上，将其视为等级等同于唤魂师等级的野蛮人。"));
            f.Register(rageToggle, prefix + "SpiritRageToggle");

            var spiritRage = f.Feature(prefix + "SpiritRage", "灵性狂暴",
                "1级时，该魅影可以如同野蛮人一般进入狂暴状态，每日总轮数等于 魅影等级×2 + 其魅力调整值。在任何与狂暴相关的效果上，将其视为等级等同于唤魂师等级的野蛮人。",
                Facts(rageToggle), Grant(rageResource));
            Set(spiritRage, "m_Icon", Get(nativeRageToggle, "m_Icon"));

            // 4th level: Powerful Strike (weapon size +1)
            var powerfulStrike = f.Feature(prefix + "PowerfulStrikes", "强力打击",
                "4级时，该魅影的挥击攻击造成更高伤害。其挥击伤害视为比当前体型大一级的生物。",
                new MeleeWeaponSizeChange { name = "Phantom0085" + prefix + "PowerfulStrike", SizeCategoryChange = 1 });
            Set(powerfulStrike, "m_Icon", Get(f.Native<BlueprintFeature>(ImprovedUnarmedId), "m_Icon"));

            // 8th level: Aura of Fury
            var furyBuff = f.Buff(prefix + "AuraOfFuryEffect", "狂怒灵光",
                "灵光范围内的生物在近战攻击检定上获得+2加值，但在AC上承受-2减值。",
                new AddStatBonus { name = "Phantom0085" + prefix + "FuryAC", Stat = StatType.AC, Value = -2, Descriptor = ModifierDescriptor.UntypedStackable },
                new Phantom0085FuryAttackBonus { name = "Phantom0085" + prefix + "FuryAttack", Bonus = 2 });
            Set(furyBuff, "m_Icon", PsychicOriginalIcons.Load("AuraOfFury"));
            var furyAura = f.Add(new BlueprintAbilityAreaEffect
            {
                Shape = AreaEffectShape.Cylinder, Size = 20.Feet(), AffectEnemies = true,
                ComponentsArray = new BlueprintComponent[] { AreaBuff(furyBuff, "Phantom0085" + prefix + "FuryAura") }
            }, prefix + "AuraOfFuryArea", "狂怒灵光", "");
            var auraOfFury = AuraFeature(f, prefix + "AuraOfFury", "狂怒灵光",
                "8级时，以一个迅捷动作，该魅影可以发出半径20尺的狂怒灵光。灵光范围内的生物在近战攻击检定上获得+2加值，但在AC上承受-2减值。终止该灵光是一个自由动作。该魅影可以在灵质或虚灵态下使用此能力。",
                furyAura, UnitCommand.CommandType.Swift, iconPng: "AuraOfFury");

            // 12th level: Ferocious Mien (swift enlarge + rage; at 20th level with Furious Wail, also Frightful Presence 30ft for 5d6 rounds)
            var frightfulImmune = f.Buff(prefix + "FrightfulPresenceImmune", "", "", new Phantom0085NoOp { name = "Phantom0085" + prefix + "FrightfulImmuneMarker" });
            SetEnum(frightfulImmune, "m_Flags", "HiddenInUi");
            frightfulImmune.Stacking = StackingType.Stack;
            var frightfulShaken = Apply(f.Native<BlueprintBuff>(ShakenBuffId), SafeDuration(DurationRate.Rounds, DiceType.D6, 5, 0), "Phantom0085" + prefix + "FrightfulShaken");
            var frightfulSaveImmunity = Apply(frightfulImmune, SafeDuration(DurationRate.Days, DiceType.Zero, 0, 1), "Phantom0085" + prefix + "FrightfulImmuneApply");
            var frightfulSave = new ContextActionSavingThrow
            {
                name = "Phantom0085" + prefix + "FrightfulSave",
                Type = SavingThrowType.Will,
                Actions = PsychicAssets.Actions(new ContextActionConditionalSaved
                {
                    name = "Phantom0085" + prefix + "FrightfulSaved",
                    Succeed = PsychicAssets.Actions(frightfulSaveImmunity),
                    Failed = PsychicAssets.Actions(frightfulShaken)
                })
            };

            // 20th level: Furious Wail + Frightful Presence (via Ferocious Mien)
            var wailResource = FixedResource(f, prefix + "FuriousWailResource", 1);
            var wail = ConvertToSpellLike(f, f.Native<BlueprintAbility>(WailOfBansheeId), prefix + "FuriousWail", casterClass, dcStat, wailResource, supernatural: true);
            var furiousWail = f.Feature(prefix + "FuriousWailFeature", "狂怒哀嚎",
                "20级时，每日一次，以一个标准动作，该魅影可以发出一声愤怒的哀嚎，效果如同女妖之嚎（施法者等级等于其等级，豁免DC基于魅力/感知）。该魅影可以在灵质或虚灵态下使用此能力。此外，使用凶残之相时还会获得气势凶猛能力（范围30尺，持续5d6轮）。",
                Facts(wail), Grant(wailResource));

            var frightfulCheck = Cond("Phantom0085" + prefix + "FrightfulCheck",
                new Condition[]
                {
                    HasFact(furiousWail, "Phantom0085" + prefix + "HasFuriousWail"),
                    new ContextConditionIsEnemy { name = "Phantom0085" + prefix + "FrightfulEnemy" },
                    HasBuff(frightfulImmune, "Phantom0085" + prefix + "FrightfulNotImmune", not: true)
                },
                PsychicAssets.Actions(frightfulSave),
                PsychicAssets.Actions());
            var frightfulArea = f.Add(new BlueprintAbilityAreaEffect
            {
                Shape = AreaEffectShape.Cylinder,
                Size = 30.Feet(),
                AffectEnemies = true,
                ComponentsArray = new BlueprintComponent[]
                {
                    new AbilityAreaEffectRunAction
                    {
                        name = "Phantom0085" + prefix + "FrightfulAreaAction",
                        UnitEnter = PsychicAssets.Actions(frightfulCheck),
                        Round = PsychicAssets.Actions(frightfulCheck)
                    }
                }
            }, prefix + "FrightfulPresenceArea", "气势凶猛", "");
            var frightfulLink = new AddAreaEffect { name = "Phantom0085" + prefix + "FrightfulAreaLink" };
            Set(frightfulLink, "m_AreaEffect", Ref<BlueprintAbilityAreaEffectReference>(frightfulArea));

            var mienBuff = f.Buff(prefix + "FerociousMienEffect", "凶残之相",
                "体型变为比当前大一级（如同变巨术）并在战斗中更加凶猛（如同狂暴术）。");
            mienBuff.ComponentsArray = CopyComponents(f.Native<BlueprintBuff>(EnlargePersonBuffId))
                .Concat(CopyComponents(f.Native<BlueprintBuff>(RageBuffId)))
                .Concat(new BlueprintComponent[] { frightfulLink, Params(casterClass, dcStat, "Phantom0085" + prefix + "FrightfulParams") })
                .ToArray();
            CotWPresentation0099.ApplyIconSpec(mienBuff, "guid:4f139d125bb602f48bfaec3d3e1937cb");
            var mienResource = FixedResource(f, prefix + "FerociousMienResource", 3);
            var masterLevel = f.Add(new BlueprintUnitProperty
            {
                ComponentsArray = new BlueprintComponent[]
                {
                    new Phantom0085MasterClassLevel { name = "Phantom0085" + prefix + "MienLevel", CharacterClass = Ref<BlueprintCharacterClassReference>(character) }
                }
            }, prefix + "FerociousMienMasterLevel", "", "");
            var mienRounds = new ContextValue { ValueType = ContextValueType.CasterCustomProperty };
            Set(mienRounds, "m_CustomProperty", Ref<BlueprintUnitPropertyReference>(masterLevel));
            var mienAbility = f.Ability(prefix + "FerociousMienAbility", "凶残之相",
                "12级时，每日三次，以一个迅捷动作，该魅影可以变得更为凶残可怖。其体型变为比当前大一级（如同受到变巨术影响），并在战斗中更加凶猛（如同受到狂暴术影响），持续每唤魂师等级1轮。",
                AbilityType.Supernatural, UnitCommand.CommandType.Swift, AbilityRange.Personal,
                PsychicAssets.Run(Apply(mienBuff, SafeDuration(DurationRate.Rounds, DiceType.Zero, 0, mienRounds), "Phantom0085" + prefix + "MienApply")),
                Cost(mienResource));
            mienAbility.CanTargetSelf = true;
            CotWPresentation0099.ApplyIconSpec(mienAbility, "guid:4f139d125bb602f48bfaec3d3e1937cb");
            var ferociousMien = f.Feature(prefix + "FerociousMien", "凶残之相",
                "12级时，每日三次，以一个迅捷动作，该魅影可以变得更为凶残可怖。其体型变为比当前大一级（如同受到变巨术影响），并在战斗中更加凶猛（如同受到狂暴术影响），持续每唤魂师等级1轮。",
                Facts(mienAbility), Grant(mienResource));
            CotWPresentation0099.ApplyIconSpec(ferociousMien, "guid:4f139d125bb602f48bfaec3d3e1937cb");

            // 16th level: Expanded Fury (Greater Rage)
            var greaterRage = f.Native<BlueprintFeature>("ce49c579fe0bcc647a32c96929fae982");
            var expandedFury = f.Feature(prefix + "ExpandedFury", "狂怒扩展",
                "16级时，该魅影获得野蛮人的大狂暴（Greater Rage）职业特性。此外，该魅影选择四项狂暴之力，与其狂暴能力搭配使用；选择狂暴之力时将唤魂师等级视为野蛮人等级，计算狂暴之力效果时将魅影等级视为野蛮人等级。",
                Facts(greaterRage));
            Set(expandedFury, "m_Icon", Get(greaterRage, "m_Icon"));

            var result = new[] { strengthFocus, spiritRage, powerfulStrike, auraOfFury, ferociousMien, expandedFury, furiousWail };
            if (forMaster && petSources != null)
            {
                for (int i = 0; i < Math.Min(result.Length, petSources.Length); i++)
                    CopyPresentation(result[i], petSources[i]);
            }
            return result;
        }

        private static BlueprintComponent[] CopyComponents(BlueprintBuff donor)
            => (donor.ComponentsArray ?? Array.Empty<BlueprintComponent>()).Select(c => (BlueprintComponent)CopyData(c)).ToArray();

        private static BlueprintAbilityResource FixedResource(FactoryShim f, string token, int value)
        {
            var r = f.Add(new BlueprintAbilityResource(), token, "", "");
            var amount = Get(r, "m_MaxAmount");
            Set(amount, "BaseValue", value);
            Set(amount, "m_Class", Array.Empty<BlueprintCharacterClassReference>());
            Set(amount, "m_ClassDiv", Array.Empty<BlueprintCharacterClassReference>());
            Set(amount, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());
            Set(amount, "m_ArchetypesDiv", Array.Empty<BlueprintArchetypeReference>());
            Set(r, "m_MaxAmount", amount);
            return r;
        }

        internal static AddAbilityResources Grant(BlueprintAbilityResource resource)
        {
            var c = new AddAbilityResources { RestoreAmount = true };
            Set(c, "m_Resource", Ref<BlueprintAbilityResourceReference>(resource));
            return c;
        }

        private static AbilityResourceLogic Cost(BlueprintAbilityResource resource, int amount = 1)
        {
            var c = new AbilityResourceLogic { Amount = amount };
            Set(c, "m_IsSpendResource", true);
            Set(c, "m_RequiredResource", Ref<BlueprintAbilityResourceReference>(resource));
            return c;
        }

        // Convert a native spell root into a private spell-like/supernatural
        // ability with its own resource, class-based caster level and DC stat.
        internal static BlueprintAbility ConvertToSpellLike(FactoryShim f, BlueprintAbility root,
            string token, BlueprintCharacterClass casterClass, StatType dcStat,
            BlueprintAbilityResource resource, bool supernatural = false, int resourceCost = 1)
        {
            if (root == null) throw new InvalidOperationException("Missing spell-like ability variant for " + token);
            var ability = CopyBlueprint(root);
            ability.AssetGuid = Id(token);
            ability.name = Spiritualist0085Ids.AssetPrefix + token;
            ability.Type = supernatural ? AbilityType.Supernatural : AbilityType.SpellLike;
            ability.MaterialComponent = new BlueprintAbility.MaterialComponentData();
            if (supernatural)
            {
                ability.SpellResistance = false;
                ability.AvailableMetamagic = 0;
            }
            // Reuse the source spell's presentation verbatim. CopyBlueprint's
            // MemberwiseClone already carries m_DisplayName / m_Description /
            // m_Icon, so re-point them at the root's own LocalizedString objects
            // rather than composing fresh ones: NameOf/DescOf only read our own
            // Strings table and return null for native spells, which previously
            // left the SLA with the raw blueprint name and an empty description.
            Set(ability, "m_DisplayName", Get(root, "m_DisplayName"));
            Set(ability, "m_Description", Get(root, "m_Description"));
            Set(ability, "m_Icon", Get(root, "m_Icon"));
            ability.Parent = null;
            var components = new List<BlueprintComponent>();
            foreach (var c in ability.ComponentsArray ?? Array.Empty<BlueprintComponent>())
            {
                if (c is SpellListComponent || c is AbilityResourceLogic || c is ContextAbilityParamsCalculator ||
                    (supernatural && c is SpellComponent)) continue;
                if (c is AbilityVariants variants)
                {
                    var children = variants.Variants.Select((variant, i) =>
                        ConvertToSpellLike(f, variant, token + "Option" + i, casterClass, dcStat, resource, supernatural, resourceCost)).ToArray();
                    var menu = new AbilityVariants { name = variants.name };
                    Set(menu, "m_Variants", children.Select(Ref<BlueprintAbilityReference>).ToArray());
                    foreach (var child in children) child.Parent = ability;
                    components.Add(menu);
                    continue;
                }
                if (c is ContextRankConfig rank)
                {
                    var clone = (ContextRankConfig)CopyData(rank);
                    Set(clone, "m_Class", new[] { Ref<BlueprintCharacterClassReference>(casterClass) });
                    components.Add(clone);
                    continue;
                }
                components.Add(c);
            }
            components.Add(Params(casterClass, dcStat, "Phantom0085SlaParams" + token));
            if (!components.Any(c => c is AbilityVariants)) components.Add(Cost(resource, resourceCost));
            ability.ComponentsArray = components.ToArray();
            f.Register(ability, token);
            return ability;
        }

        private static BlueprintFeature[] BuildDespair(FactoryShim f, BlueprintCharacterClass character, BlueprintCharacterClass phantomClass,
            bool forMaster = false, BlueprintFeature[] petSources = null)
        {
            var prefix = forMaster ? "InternalizedDespair" : "Despair";
            var casterClass = forMaster ? character : phantomClass;
            var dcStat = forMaster ? StatType.Wisdom : StatType.Charisma;

            // 1st level: Power from Despair (and Intimidating Prowess when internalized by master)
            var powerFromDespairComps = new List<BlueprintComponent>
            {
                new Phantom0085PowerFromDespair { name = "Phantom0085" + prefix + "PowerFromDespair" }
            };
            if (forMaster) powerFromDespairComps.Add(Facts(f.Native<BlueprintFeature>(IntimidatingProwessId)));
            var powerFromDespair = f.Feature(prefix + "PowerFromDespair", "绝望之力",
                "1级时，该魅影在对处于战栗、惊恐、慌乱、畏缩状态，或受绝望灵光（无望灵气）、心灰意冷等效果影响的生物进行攻击和伤害检定时获得+2加值。",
                powerFromDespairComps.ToArray());

            // 4th level: Miserable Strike
            var miserableIcon = PsychicOriginalIcons.Load("MiserableStrike");
            var miserableBuff = f.Buff(prefix + "MiserableStrikesEffect", "悲惨打击",
                "该生物在攻击和伤害检定上承受-2减值，持续1轮。这是一个影响心智的恐惧和情绪效果。",
                new AddStatBonus { name = "Phantom0085" + prefix + "MiserableAttack", Stat = StatType.AdditionalAttackBonus, Value = -2, Descriptor = ModifierDescriptor.UntypedStackable },
                new AddStatBonus { name = "Phantom0085" + prefix + "MiserableDamage", Stat = StatType.AdditionalDamage, Value = -2, Descriptor = ModifierDescriptor.UntypedStackable },
                new SpellDescriptorComponent { name = "Phantom0085" + prefix + "MiserableDescriptor", Descriptor = Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.MindAffecting | Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Fear });
            Set(miserableBuff, "m_Icon", miserableIcon);
            var inescapable = f.Feature(prefix + "InescapableDespair", "无路可逃",
                "16级时，若该魅影的挥击攻击命中，被命中的生物无法通过豁免抵抗悲惨打击的效果。");
            CotWPresentation0099.ApplyIconSpec(inescapable, "guid:e6f2fc5d73d88064583cb828801212f4");
            var applyBuff = Apply(miserableBuff, SafeDuration(DurationRate.Rounds, DiceType.Zero, 0, 1), "Phantom0085" + prefix + "MiserableApply");
            var save = new ContextActionSavingThrow { name = "Phantom0085" + prefix + "MiserableSave", Type = SavingThrowType.Will, Actions = PsychicAssets.Actions(new ContextActionConditionalSaved { name = "Phantom0085" + prefix + "MiserableSaved", Failed = PsychicAssets.Actions(applyBuff) }) };
            var conditional = Cond("Phantom0085" + prefix + "MiserableConditional", new Condition[] { HasFact(inescapable, "Phantom0085" + prefix + "MiserableNoSave") }, PsychicAssets.Actions(applyBuff), PsychicAssets.Actions(save));
            var trigger = new AddInitiatorAttackWithWeaponTrigger { name = "Phantom0085" + prefix + "MiserableTrigger", OnlyHit = true, Action = PsychicAssets.Actions(conditional) };
            if (!forMaster) { trigger.CheckWeaponCategory = true; trigger.Category = WeaponCategory.Slam; }
            var miserableStrike = f.Feature(prefix + "MiserableStrike", "悲惨打击",
                "4级时，若该魅影的挥击攻击命中一个生物，该生物必须通过意志豁免（DC = 10 + 1/2魅影生命骰 + 魅力调整值），否则将在攻击和伤害检定上承受-2减值，持续1轮。这是一个影响心智的恐惧和情绪效果。多次命中的减值不叠加。",
                trigger,
                Params(casterClass, dcStat, "Phantom0085" + prefix + "MiserableParams"),
                new SpellDescriptorComponent { name = "Phantom0085" + prefix + "MiserableStrikeDescriptor", Descriptor = Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.MindAffecting | Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Fear });
            Set(miserableStrike, "m_Icon", miserableIcon);

            // 8th level: Aura of Despair (10-ft radius)
            var despairBuff = f.Buff(prefix + "AuraOfDespairEffect", "无望灵气",
                "灵光内的敌人在所有豁免检定上承受-2减值。这是一个恐惧效果。",
                new AddStatBonus { name = "Phantom0085" + prefix + "DespairFort", Stat = StatType.SaveFortitude, Value = -2, Descriptor = ModifierDescriptor.UntypedStackable },
                new AddStatBonus { name = "Phantom0085" + prefix + "DespairRef", Stat = StatType.SaveReflex, Value = -2, Descriptor = ModifierDescriptor.UntypedStackable },
                new AddStatBonus { name = "Phantom0085" + prefix + "DespairWill", Stat = StatType.SaveWill, Value = -2, Descriptor = ModifierDescriptor.UntypedStackable });
            Set(despairBuff, "m_Icon", PsychicOriginalIcons.Load("AuraOfDespair"));
            var despairAura = f.Add(new BlueprintAbilityAreaEffect
            {
                Shape = AreaEffectShape.Cylinder, Size = 10.Feet(), AffectEnemies = true,
                ComponentsArray = new BlueprintComponent[]
                {
                    AreaBuff(despairBuff, "Phantom0085" + prefix + "DespairAura", new ContextConditionIsEnemy { name = "Phantom0085" + prefix + "DespairEnemy" })
                }
            }, prefix + "AuraOfDespairArea", "无望灵气", "");
            var auraOfDespair = AuraFeature(f, prefix + "AuraOfDespair", "无望灵气",
                "8级时，以一个迅捷动作，该魅影可以发出半径10尺的无望灵气。灵光内的敌人在所有豁免检定上承受-2减值。这是一个恐惧效果。终止该灵光是一个自由动作。",
                despairAura, UnitCommand.CommandType.Swift, iconPng: "AuraOfDespair");

            // 12th level: Despairing Shout (Crushing Despair, 3/day)
            var shoutResource = FixedResource(f, prefix + "DespairingShoutResource", 3);
            var shout = ConvertToSpellLike(f, f.Native<BlueprintAbility>(CrushingDespairSpellId), prefix + "DespairingShout", casterClass, dcStat, shoutResource, supernatural: true);
            var despairingShout = f.Feature(prefix + "DespairingShoutFeature", "最期之吼",
                "12级时，每日三次，以一个标准动作，该魅影可以发出一道呼号，效果如同心灰意冷（施法者等级等于其等级，豁免DC基于魅力/感知）。该魅影可以在灵质或虚灵态下使用此能力。",
                Facts(shout), Grant(shoutResource));
            CotWPresentation0099.ApplyIconSpec(despairingShout, "guid:4baf4109145de4345861fe0f2209d903");

            // 20th level: Deathly Torment (Weird 1/day + immunity to mind-affecting fear & demoralize)
            var tormentResource = FixedResource(f, prefix + "DeathlyTormentResource", 1);
            var weird = ConvertToSpellLike(f, f.Native<BlueprintAbility>(WeirdSpellId), prefix + "DeathlyTormentAbility", casterClass, dcStat, tormentResource, supernatural: true);
            Set(weird, "m_DisplayName", Text(prefix + "DeathlyTormentAbility", "name", "致命折磨"));
            Set(weird, "m_Description", Text(prefix + "DeathlyTormentAbility", "description",
                "每日一次，以一个标准动作发出一道死亡折磨，效果如同诡影杀手（施法者等级等于其等级，豁免DC基于魅力/感知）。"));
            var deathlyTorment = f.Feature(prefix + "DeathlyTormentFeature", "致命折磨",
                "20级时，每日一次，该魅影可以发出一道死亡折磨，效果如同诡影杀手（施法者等级等于其等级，豁免DC基于魅力/感知）。此外，该魅影免疫所有影响心智的恐惧效果，且无法被挫败士气。",
                Facts(weird), Grant(tormentResource),
                new AddConditionImmunity { name = "Phantom0085" + prefix + "TormentShaken", Condition = UnitCondition.Shaken },
                new AddConditionImmunity { name = "Phantom0085" + prefix + "TormentFrightened", Condition = UnitCondition.Frightened },
                new BuffDescriptorImmunity { name = "Phantom0085" + prefix + "TormentBuffImmunity", Descriptor = Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Fear | Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Shaken | Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Frightened },
                new SpellImmunityToSpellDescriptor { name = "Phantom0085" + prefix + "TormentSpellImmunity", Descriptor = Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Fear | Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Shaken | Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Frightened });
            Set(deathlyTorment, "m_Icon", Get(weird, "m_Icon"));

            var result = new[] { powerFromDespair, miserableStrike, auraOfDespair, despairingShout, inescapable, deathlyTorment };
            if (forMaster && petSources != null)
                for (int i = 0; i < Math.Min(result.Length, petSources.Length); i++)
                    CopyPresentation(result[i], petSources[i]);
            return result;
        }

        private static BlueprintFeature[] BuildHatred(FactoryShim f, BlueprintCharacterClass character, BlueprintCharacterClass phantomClass,
            bool forMaster = false, BlueprintFeature[] petSources = null)
        {
            var prefix = forMaster ? "InternalizedHatred" : "Hatred";
            var casterClass = forMaster ? character : phantomClass;
            var rankClasses = forMaster ? new[] { character } : new[] { phantomClass, character };

            // 1st level: Power from Hate (Dex to melee damage; shared while confined in master's consciousness)
            if (!forMaster)
            {
                f.Buff("HatredSharedPowerFromHateBuff", "憎恨之力",
                    "当憎恨魅影寄宿在唤魂师的意识中时，唤魂师在近战伤害骰上以敏捷调整值取代力量调整值。",
                    new AnyWeaponDamageStatReplacement { name = "Phantom0085HatredSharedPowerFromHate", Stat = StatType.Dexterity, OnlyMelee = true });
            }
            var powerFromHateComps = new List<BlueprintComponent>
            {
                new AnyWeaponDamageStatReplacement { name = "Phantom0085" + prefix + "PowerFromHate", Stat = StatType.Dexterity, OnlyMelee = true }
            };
            if (forMaster) powerFromHateComps.Add(Facts(f.Native<BlueprintFeature>(WeaponFinesseId)));
            var powerFromHate = f.Feature(prefix + "PowerFromHate", "憎恨之力",
                "1级时，该魅影在近战伤害骰上以敏捷调整值取代力量调整值。当魅影寄宿在唤魂师的意识中时，魅影将同样的能力赋予唤魂师。",
                powerFromHateComps.ToArray());

            // 4th level: Hated Target (+2 atk, +1/2 level dmg; -2 atk vs others before 7th level; swift at 7th; free at 20th)
            var hatedBuff = f.Buff(prefix + "HatedTargetEffect", "憎恨目标",
                "对憎恨目标的攻击检定获得+2加值，伤害骰获得等于其等级一半的加值（最低1点）。同时只能维持一个憎恨目标，持续至目标死亡或离开视线至少1分钟。",
                new AttackBonusAgainstTarget { name = "Phantom0085" + prefix + "HatedAttack", Value = new ContextValue { Value = 2 }, CheckCaster = true },
                new DamageBonusAgainstTarget { name = "Phantom0085" + prefix + "HatedDamage", Value = new ContextValue { ValueType = ContextValueType.Rank }, CheckCaster = true },
                RankMulti(rankClasses, "Div2"),
                new UniqueBuff { name = "Phantom0085" + prefix + "HatedUnique" });
            SetEnum(hatedBuff, "m_Flags", "RemoveOnRest");
            hatedBuff.Stacking = StackingType.Stack;
            Set(hatedBuff, "m_Icon", PsychicOriginalIcons.Load("HatedTarget"));
            var markTarget = Apply(hatedBuff, new ContextDurationValue(), "Phantom0085" + prefix + "HatedApply");
            markTarget.Permanent = true;

            var sharedHatred = f.Feature(prefix + "SharedHatred", "传递忌恨",
                "16级时，当魅影指定一个憎恨目标时，其盟友对该敌人的攻击检定也获得+2加值，伤害骰获得+4加值。此外，即使处于虚灵态，魅影也可以使用其憎恨目标能力，并对作为憎恨目标的实体生物造成挥击伤害。");
            CotWPresentation0099.ApplyIconSpec(sharedHatred, "guid:08cb5f4c3b2695e44971bf5c45205df0");

            var abilityComps = new List<BlueprintComponent>
            {
                PsychicAssets.Run(markTarget)
            };
            if (!forMaster)
            {
                abilityComps.Add(new Phantom0085HatedTargetCasterCheck
                {
                    name = "Phantom0085" + prefix + "HatedEctoOnly",
                    SharedHatred = Ref<BlueprintFeatureReference>(sharedHatred)
                });
            }
            var hatedMove = f.Ability(prefix + "HatedTargetAbility", "憎恨目标",
                "4级时，以一个移动动作，该魅影可以指定视线范围内的一个生物为憎恨目标。魅影对其憎恨目标的攻击检定获得+2加值，伤害骰获得等于生命骰数一半的加值（最低1点）；7级前对所有其他生物的攻击检定承受-2减值。7级起改为迅捷动作使用且不再承受对其他目标的减值。20级起改为自由动作使用。魅影必须以灵质态显形才能使用此能力。",
                AbilityType.Supernatural, forMaster ? UnitCommand.CommandType.Swift : UnitCommand.CommandType.Move, AbilityRange.Medium,
                abilityComps.ToArray());
            hatedMove.CanTargetEnemies = true;
            hatedMove.CanTargetFriends = false;
            Set(hatedMove, "m_Icon", PsychicOriginalIcons.Load("HatedTarget"));

            var targetFeatureComps = new List<BlueprintComponent> { Facts(hatedMove) };
            if (!forMaster)
            {
                targetFeatureComps.Add(new Phantom0085HatedTargetPenalty
                {
                    name = "Phantom0085" + prefix + "HatedOtherPenalty",
                    Hated = Ref<BlueprintBuffReference>(hatedBuff),
                    PhantomClass = Ref<BlueprintCharacterClassReference>(phantomClass)
                });
            }
            var hatedTarget = f.Feature(prefix + "HatedTarget", "憎恨目标", NameOf(hatedMove), targetFeatureComps.ToArray());
            Set(hatedTarget, "m_Icon", PsychicOriginalIcons.Load("HatedTarget"));

            // 8th level: Hateful Aura (20-ft radius)
            var hatefulBuff = f.Buff(prefix + "HatefulAuraEffect", "恨意灵气",
                "灵光内的敌人在对憎恨灵或唤魂师造成伤害时，都会承受相当于憎恨灵魅力调整值的伤害，这是一个影响心灵的效果。",
                new Phantom0085HatefulAura { name = "Phantom0085" + prefix + "HatefulAura" },
                new SpellDescriptorComponent { name = "Phantom0085" + prefix + "HatefulDescriptor", Descriptor = Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.MindAffecting | Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Death });
            CotWPresentation0099.ApplyIconSpec(hatefulBuff, "guid:b48674cef2bff5e478a007cf57d8345b");
            var hatefulAura = f.Add(new BlueprintAbilityAreaEffect
            {
                Shape = AreaEffectShape.Cylinder, Size = 20.Feet(), AffectEnemies = true,
                ComponentsArray = new BlueprintComponent[]
                {
                    AreaBuff(hatefulBuff, "Phantom0085" + prefix + "HatefulArea", new ContextConditionIsEnemy { name = "Phantom0085" + prefix + "HatefulEnemy" })
                }
            }, prefix + "HatefulAuraArea", "恨意灵气", "");
            var hatefulAuraFeature = AuraFeature(f, prefix + "HatefulAura", "恨意灵气",
                "8级时，以一个迅捷动作，该魅影可以发出半径20尺的恨意灵气，对那些胆敢伤害它或其主人的心智施加痛苦。任何被灵气影响的敌人在对憎恨灵或唤魂师造成伤害时，都会承受相当于憎恨灵魅力调整值的伤害，这是一个影响心灵的效果。憎恨灵可以在任何形态下使用本能力。",
                hatefulAura, UnitCommand.CommandType.Swift, iconSpec: "guid:b48674cef2bff5e478a007cf57d8345b");

            // 12th level: Sneak Attack (+3d6; +5d6 at 20th level)
            var sneakAttack = f.Feature(prefix + "SneakAttack", "偷袭",
                "12级时，该魅影获得偷袭+3d6。",
                new Phantom0085HatredSneakAttack
                {
                    name = "Phantom0085" + prefix + "SneakAttack",
                    CasterClass = Ref<BlueprintCharacterClassReference>(casterClass),
                    ActualizedToken = prefix + "ActualizedHate"
                },
                Rank(casterClass, "Custom", 19, 3, 20, 5));
            sneakAttack.ReapplyOnLevelUp = true;
            CotWPresentation0099.ApplyIconSpec(sneakAttack, "guid:9b9eac6709e1c084cb18c3a366e0ec87");

            // 16th level: Shared Hatred
            var sharedBuff = f.Buff(prefix + "SharedHatredEffect", "传递忌恨",
                "当魅影指定一个憎恨目标时，其盟友对该敌人的攻击检定也获得+2加值，伤害骰获得+4加值。",
                new AttackBonusAgainstTarget { name = "Phantom0085" + prefix + "SharedAttack", Value = new ContextValue { Value = 2 }, CheckCasterFriend = true },
                new DamageBonusAgainstTarget { name = "Phantom0085" + prefix + "SharedDamage", Value = new ContextValue { Value = 4 }, CheckCasterFriend = true });
            sharedBuff.Stacking = StackingType.Stack;
            Set(sharedBuff, "m_Icon", PsychicOriginalIcons.Load("SharedHatred"));
            var grantShared = Apply(sharedBuff, new ContextDurationValue(), "Phantom0085" + prefix + "SharedApply", asChild: true);
            grantShared.Permanent = true;
            var sharedConditional = Cond("Phantom0085" + prefix + "SharedConditional", new Condition[] { HasFact(sharedHatred, "Phantom0085" + prefix + "SharedCheck") },
                PsychicAssets.Actions(grantShared), PsychicAssets.Actions());
            hatedBuff.ComponentsArray = hatedBuff.ComponentsArray.Concat(new BlueprintComponent[]
            {
                new AddFactContextActions { name = "Phantom0085" + prefix + "ShareHatedTarget", Activated = PsychicAssets.Actions(sharedConditional) }
            }).ToArray();

            // 20th level: Actualized Hate (Sneak Attack -> +5d6, Hated Target -> Free Action)
            var actualizedHate = f.Feature(prefix + "ActualizedHate", "具现化憎恨",
                "20级时，该魅影的偷袭伤害提升至+5d6。此外，魅影可以以一个自由动作使用憎恨目标能力。");
            Set(actualizedHate, "m_Icon", Get(f.Native<BlueprintFeature>(SneakAttackId), "m_Icon"));

            var result = new[] { powerFromHate, hatedTarget, hatefulAuraFeature, sneakAttack, sharedHatred, actualizedHate };
            if (forMaster && petSources != null)
                for (int i = 0; i < Math.Min(result.Length, petSources.Length); i++)
                    CopyPresentation(result[i], petSources[i]);
            return result;
        }

        private static BlueprintFeature[] BuildFear(FactoryShim f, BlueprintCharacterClass character, BlueprintCharacterClass phantomClass,
            bool forMaster = false, BlueprintFeature[] petSources = null)
        {
            var prefix = forMaster ? "InternalizedFear" : "Fear";
            var casterClass = forMaster ? character : phantomClass;
            var rankClasses = forMaster ? new[] { character } : new[] { phantomClass, character };
            var dcStat = forMaster ? StatType.Wisdom : StatType.Charisma;

            var shaken = f.Native<BlueprintBuff>(ShakenBuffId);
            var frightened = f.Native<BlueprintBuff>(FrightenedBuffId);
            var scareIcon = Get(f.Native<BlueprintAbility>("08cb5f4c3b2695e44971bf5c45205df0"), "m_Icon");
            var frightfulAspectBp = f.Native<BlueprintAbility>(FrightfulAspectSpellId);

            // 1st level: Horror Ghost (+1/2 level, min 1 on Intimidate checks; shared while confined in master's consciousness)
            if (!forMaster)
            {
                var sharedRank = Rank(character, "Div2");
                Set(sharedRank, "m_UseMin", true);
                Set(sharedRank, "m_Min", 1);
                var sharedHorrorBuff = f.Buff("FearSharedHorrorGhostBuff", "恐怖幽灵",
                    "当恐惧魅影寄宿在唤魂师的意识中时，唤魂师在威吓检定上获得等同于等级一半的加值（最低+1）。",
                    new AddContextStatBonus
                    {
                        name = "Phantom0085FearSharedHorrorGhost",
                        Stat = StatType.CheckIntimidate,
                        Descriptor = ModifierDescriptor.UntypedStackable,
                        Value = new ContextValue { ValueType = ContextValueType.Rank }
                    },
                    sharedRank);
                sharedHorrorBuff.IsClassFeature = true;
                Set(sharedHorrorBuff, "m_Icon", Get(shaken, "m_Icon"));
            }
            var horrorRank = RankMulti(rankClasses, "Div2");
            Set(horrorRank, "m_UseMin", true);
            Set(horrorRank, "m_Min", 1);
            var horrorComps = new List<BlueprintComponent>
            {
                new AddContextStatBonus
                {
                    name = "Phantom0085" + prefix + "HorrorGhostBonus",
                    Stat = StatType.CheckIntimidate,
                    Descriptor = ModifierDescriptor.UntypedStackable,
                    Value = new ContextValue { ValueType = ContextValueType.Rank }
                },
                horrorRank
            };
            if (forMaster) horrorComps.Add(Facts(f.Native<BlueprintFeature>(StealthyId)));
            var horrorGhost = f.Feature(prefix + "HorrorGhost", "恐怖幽灵",
                "1级时，该魅影在威吓检定上获得等同于魅影等级一半的加值（最低+1）。当魅影寄宿在唤魂师的意识中时，唤魂师在威吓检定上同样获得等同于其唤魂师等级一半的加值（最低+1）。",
                horrorComps.ToArray());
            horrorGhost.ReapplyOnLevelUp = true;
            Set(horrorGhost, "m_Icon", Get(shaken, "m_Icon"));

            // 12th level: Frightful Attack (passive: failed save -> Frightened 1d4 rounds; successful save -> Shaken 1d4 rounds)
            var frightfulAttack = f.Feature(prefix + "FrightfulAttackFeature", "骇人攻击",
                "12级时，当该魅影的“惊骇打击”命中时，若目标未能通过意志豁免，则直接陷入惊恐，持续1d4轮（替代战栗）；即使目标通过了豁免，仍会陷入战栗，持续1d4轮。这是一个影响心智的恐惧效果。");
            Set(frightfulAttack, "m_Icon", Get(frightened, "m_Icon"));

            // 20th level: Mortal Terror (Frightful Aspect 1/day + +1 base crit range [doubled by Improved Critical] and +1 crit multiplier vs Frightened targets)
            var terrorResource = FixedResource(f, prefix + "MortalTerrorResource", 1);
            var frightfulAspect = ConvertToSpellLike(f, frightfulAspectBp, prefix + "MortalTerrorAbility", casterClass, dcStat, terrorResource, supernatural: true);
            Set(frightfulAspect, "m_DisplayName", Text(prefix + "MortalTerrorAbility", "name", "致命恐惧"));
            Set(frightfulAspect, "m_Description", Text(prefix + "MortalTerrorAbility", "description",
                "每日一次，以一个标准动作发出一声恐怖咆哮，产生如同“可怖外表”法术的效果（施法者等级等于其等级，豁免DC基于魅力/感知）。"));
            var mortalTerror = f.Feature(prefix + "MortalTerrorFeature", "致命恐惧",
                "20级时，每日一次，该魅影可以发出一声恐怖咆哮，产生如同“可怖外表”法术的效果（施法者等级等于其等级，豁免DC基于魅力/感知）。该魅影可以在灵质态或虚灵态下使用此能力。此外，当该魅影攻击处于惊恐状态的敌人时，基础重击范围+1（可被精通重击翻倍），重击倍率+1。",
                Facts(frightfulAspect), Grant(terrorResource),
                new Phantom0085MortalTerrorCrit { name = "Phantom0085" + prefix + "MortalTerrorCrit" });
            Set(mortalTerror, "m_Icon", Get(frightfulAspectBp, "m_Icon"));

            // 4th level: Horrifying Strike
            var applyShaken = Apply(shaken, SafeDuration(DurationRate.Rounds, DiceType.D4, 1, 0), "Phantom0085" + prefix + "HorrifyingShaken");
            var applyFrightened = Apply(frightened, SafeDuration(DurationRate.Rounds, DiceType.D4, 1, 0), "Phantom0085" + prefix + "HorrifyingFrightened");
            var saveShaken = new ContextActionSavingThrow { name = "Phantom0085" + prefix + "HorrifyingSaveShaken", Type = SavingThrowType.Will, Actions = PsychicAssets.Actions(new ContextActionConditionalSaved { name = "Phantom0085" + prefix + "HorrifyingSavedShaken", Failed = PsychicAssets.Actions(applyShaken) }) };
            var saveFrightful = new ContextActionSavingThrow { name = "Phantom0085" + prefix + "HorrifyingSaveFrightful", Type = SavingThrowType.Will, Actions = PsychicAssets.Actions(new ContextActionConditionalSaved { name = "Phantom0085" + prefix + "HorrifyingSavedFrightful", Succeed = PsychicAssets.Actions(applyShaken), Failed = PsychicAssets.Actions(applyFrightened) }) };
            var effect = Cond("Phantom0085" + prefix + "HorrifyingChoice",
                new Condition[] { HasFact(frightfulAttack, "Phantom0085" + prefix + "HorrifyingFrightful") },
                PsychicAssets.Actions(saveFrightful), PsychicAssets.Actions(saveShaken));
            var trigger = new AddInitiatorAttackWithWeaponTrigger { name = "Phantom0085" + prefix + "HorrifyingTrigger", OnlyHit = true, Action = PsychicAssets.Actions(effect) };
            if (!forMaster) { trigger.CheckWeaponCategory = true; trigger.Category = WeaponCategory.Slam; }
            var horrifyingStrike = f.Feature(prefix + "HorrifyingStrike", "惊骇打击",
                "4级时，当该魅影用挥击攻击命中一个生物时，该生物必须通过一次意志豁免（DC = 10 + 1/2魅影生命骰 + 魅影魅力调整值），否则陷入战栗，持续1d4轮。对同一生物的多次攻击不会使其陷入惊恐。这是一个影响心智的恐惧效果。",
                trigger,
                Params(casterClass, dcStat, "Phantom0085" + prefix + "HorrifyingParams"),
                new SpellDescriptorComponent { name = "Phantom0085" + prefix + "HorrifyingDescriptor", Descriptor = Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.MindAffecting | Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Fear | Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Shaken });
            Set(horrifyingStrike, "m_Icon", Get(shaken, "m_Icon"));

            // 8th level: Increase Fear (Aura of Fear, 20-ft radius, swift action) & 16th level: Shelter Allies
            var immuneBuff = f.Buff(prefix + "IncreaseFearImmune", "", "", new Phantom0085NoOp { name = "Phantom0085" + prefix + "FearImmuneMarker" });
            SetEnum(immuneBuff, "m_Flags", "HiddenInUi");
            immuneBuff.Stacking = StackingType.Stack;
            var frightenedAura = CopyBlueprint(frightened);
            frightenedAura.AssetGuid = Id(prefix + "IncreaseFearAuraBuff");
            frightenedAura.name = Spiritualist0085Ids.AssetPrefix + prefix + "IncreaseFearAuraBuff";
            frightenedAura.Stacking = StackingType.Replace;
            frightenedAura.ComponentsArray = (frightenedAura.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                .Concat(new BlueprintComponent[]
                {
                    new Phantom0085AuraHygiene { name = "Phantom0085" + prefix + "AuraHygieneIncreaseFear", AreaBacked = true }
                }).ToArray();
            f.Register(frightenedAura, prefix + "IncreaseFearAuraBuff");

            var removeFearIcon = Get(f.Native<BlueprintBuff>(RemoveFearBuffId), "m_Icon");
            var shelterBuff = f.Buff(prefix + "ShelterAlliesEffect", "庇护盟友",
                "位于魅影恐惧灵气范围内的盟友免疫恐惧效果（战栗、惊恐）。",
                new AddConditionImmunity { name = "Phantom0085" + prefix + "ShelterShaken", Condition = UnitCondition.Shaken },
                new AddConditionImmunity { name = "Phantom0085" + prefix + "ShelterFrightened", Condition = UnitCondition.Frightened },
                new BuffDescriptorImmunity { name = "Phantom0085" + prefix + "ShelterDescriptor", Descriptor = Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Fear | Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Shaken | Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Frightened },
                new SpellImmunityToSpellDescriptor { name = "Phantom0085" + prefix + "ShelterSpell", Descriptor = Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Fear | Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Shaken | Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Frightened });
            Set(shelterBuff, "m_Icon", removeFearIcon);

            if (!forMaster)
            {
                var sharedShelterBuff = f.Buff("FearSharedShelterAlliesBuff", "庇护盟友",
                    "只要恐惧魅影未被放逐，唤魂师即免疫恐惧效果（战栗、惊恐）。",
                    new AddConditionImmunity { name = "Phantom0085FearSharedShelterShaken", Condition = UnitCondition.Shaken },
                    new AddConditionImmunity { name = "Phantom0085FearSharedShelterFrightened", Condition = UnitCondition.Frightened },
                    new BuffDescriptorImmunity { name = "Phantom0085FearSharedShelterDescriptor", Descriptor = Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Fear | Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Shaken | Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Frightened },
                    new SpellImmunityToSpellDescriptor { name = "Phantom0085FearSharedShelterSpell", Descriptor = Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Fear | Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Shaken | Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Frightened });
                Set(sharedShelterBuff, "m_Icon", removeFearIcon);
            }

            var shelterComps = forMaster
                ? new BlueprintComponent[]
                {
                    new AddConditionImmunity { name = "Phantom0085" + prefix + "MasterShelterShaken", Condition = UnitCondition.Shaken },
                    new AddConditionImmunity { name = "Phantom0085" + prefix + "MasterShelterFrightened", Condition = UnitCondition.Frightened },
                    new BuffDescriptorImmunity { name = "Phantom0085" + prefix + "MasterShelterDescriptor", Descriptor = Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Fear | Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Shaken | Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Frightened },
                    new SpellImmunityToSpellDescriptor { name = "Phantom0085" + prefix + "MasterShelterSpell", Descriptor = Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Fear | Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Shaken | Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Frightened }
                }
                : Array.Empty<BlueprintComponent>();
            var shelterAllies = f.Feature(prefix + "ShelterAllies", "庇护盟友",
                "16级时，该魅影保护盟友免受恐惧侵袭。位于魅影恐惧灵气范围内的盟友只要处于灵气内便免疫恐惧效果（战栗、惊恐），而位于灵气范围内的敌人则会失去对恐惧效果的免疫。此外，只要魅影未被放逐至星界，该能力还会赋予其唤魂师主人恐惧免疫。",
                shelterComps);
            Set(shelterAllies, "m_Icon", removeFearIcon);

            var shelterEnemyBuff = f.Buff(prefix + "ShelterAlliesEnemyEffect", "庇护盟友",
                "处于魅影恐惧灵气范围内的敌人失去对恐惧效果的免疫。",
                new Phantom0085StripFearImmunity { name = "Phantom0085" + prefix + "StripFearImmunity" });
            Set(shelterEnemyBuff, "m_Icon", scareIcon);

            var fearDifficulty = f.Add(new BlueprintUnitProperty
            {
                ComponentsArray = new BlueprintComponent[] { new Phantom0085FearDifficulty { name = "Phantom0085" + prefix + "FearDC" } }
            }, prefix + "IncreaseFearDifficulty", "", "");
            var difficulty = new ContextValue { ValueType = ContextValueType.CasterCustomProperty };
            Set(difficulty, "m_CustomProperty", Ref<BlueprintUnitPropertyReference>(fearDifficulty));
            var fearImmunity = Apply(immuneBuff, SafeDuration(DurationRate.Days, DiceType.Zero, 0, 1),
                "Phantom0085" + prefix + "IncreaseFearImmuneApply");
            var amplifyFear = Apply(frightenedAura, new ContextDurationValue(), "Phantom0085" + prefix + "IncreaseFearFrightenedApply", asChild: true);
            amplifyFear.Permanent = true;
            var enemySave = new ContextActionSavingThrow
            {
                name = "Phantom0085" + prefix + "IncreaseFearSave", Type = SavingThrowType.Will, HasCustomDC = true, CustomDC = difficulty,
                Actions = PsychicAssets.Actions(new ContextActionConditionalSaved
                {
                    name = "Phantom0085" + prefix + "IncreaseFearSaved",
                    Succeed = PsychicAssets.Actions(fearImmunity),
                    Failed = PsychicAssets.Actions(amplifyFear)
                })
            };
            var enemyEffect = Cond("Phantom0085" + prefix + "IncreaseFearEnemyCheck",
                new Condition[]
                {
                    HasBuff(immuneBuff, "Phantom0085" + prefix + "IncreaseFearNotImmune", not: true),
                    HasBuff(frightenedAura, "Phantom0085" + prefix + "IncreaseFearNotFrightened", not: true)
                },
                PsychicAssets.Actions(enemySave), PsychicAssets.Actions());
            var auraAction = Cond("Phantom0085" + prefix + "IncreaseFearAuraAction",
                new Condition[] { new ContextConditionIsEnemy { name = "Phantom0085" + prefix + "IncreaseFearIsEnemy" } },
                PsychicAssets.Actions(Cond("Phantom0085" + prefix + "IncreaseFearShakenCheck",
                    new Condition[] { new ContextConditionHasBuffWithDescriptor { name = "Phantom0085" + prefix + "IncreaseFearShaken", SpellDescriptor = Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Shaken } },
                    PsychicAssets.Actions(enemyEffect),
                    PsychicAssets.Actions(RemoveFromCaster(frightenedAura, "Phantom0085" + prefix + "IncreaseFearRemoveFrightened")))),
                PsychicAssets.Actions());
            var removeAction = RemoveFromCaster(frightenedAura, "Phantom0085" + prefix + "IncreaseFearRemoveFrightened2");
            var frightenedAmpBuff = f.Buff(prefix + "IncreaseFearFrightenedAmp", "恐惧灵气",
                "处于恐惧灵气范围内且陷入惊恐状态的敌人移动速度减半，且惊恐造成的减值额外+2。",
                new Phantom0085FrightenedAmplify { name = "Phantom0085" + prefix + "FrightenedAmplify" });
            SetEnum(frightenedAmpBuff, "m_Flags", "HiddenInUi");

            var increaseAura = f.Add(new BlueprintAbilityAreaEffect
            {
                Shape = AreaEffectShape.Cylinder, Size = 20.Feet(), AffectEnemies = true,
                ComponentsArray = new BlueprintComponent[]
                {
                    new AbilityAreaEffectRunAction { name = "Phantom0085" + prefix + "IncreaseFearArea", UnitEnter = PsychicAssets.Actions(auraAction), UnitExit = PsychicAssets.Actions(removeAction), Round = PsychicAssets.Actions(auraAction) },
                    AreaBuff(frightenedAmpBuff, "Phantom0085" + prefix + "IncreaseFearAmpCheck",
                        new ContextConditionIsEnemy { name = "Phantom0085" + prefix + "IncreaseFearAmpIsEnemy" }),
                    AreaBuff(shelterBuff, "Phantom0085" + prefix + "IncreaseFearShelterCheck",
                        new ContextConditionIsAlly { name = "Phantom0085" + prefix + "IncreaseFearIsAlly" },
                        HasFact(shelterAllies, "Phantom0085" + prefix + "IncreaseFearHasShelter")),
                    AreaBuff(shelterEnemyBuff, "Phantom0085" + prefix + "IncreaseFearShelterEnemyCheck",
                        new ContextConditionIsEnemy { name = "Phantom0085" + prefix + "IncreaseFearShelterIsEnemy" },
                        HasFact(shelterAllies, "Phantom0085" + prefix + "IncreaseFearHasShelterEnemy"))
                }
            }, prefix + "IncreaseFearArea", "恐惧灵气", "");
            var increaseFear = AuraFeature(f, prefix + "IncreaseFear", "恐惧灵气",
                "8级时，以一个迅捷动作，该魅影可以散发出半径20尺的灵气，若灵气内的敌人未能通过意志豁免（DC = 10 + 1/2魅影生命骰 + 魅影魅力调整值），则会放大其恐惧状态：处于战栗状态的敌人将变为惊恐。此外，灵气内所有处于惊恐状态的敌人移动速度减半，且惊恐造成的减值额外+2。成功通过豁免的生物在24小时内免疫同一魅影的此效果。这是一个影响心智的恐惧效果。魅影在灵质态或虚灵态下均可使用此能力。",
                increaseAura, UnitCommand.CommandType.Swift);
            Set(increaseFear, "m_Icon", scareIcon);

            var result = new[] { horrorGhost, horrifyingStrike, increaseFear, frightfulAttack, shelterAllies, mortalTerror };
            if (forMaster && petSources != null)
                for (int i = 0; i < Math.Min(result.Length, petSources.Length); i++)
                    CopyPresentation(result[i], petSources[i]);
            return result;
        }

        private static BlueprintFeature[] BuildZeal(FactoryShim f, BlueprintCharacterClass character, BlueprintCharacterClass phantomClass,
            bool forMaster = false, BlueprintFeature[] petSources = null)
        {
            var prefix = forMaster ? "InternalizedZeal" : "Zeal";
            var casterClass = forMaster ? character : phantomClass;
            var dcStat = forMaster ? StatType.Wisdom : StatType.Charisma;

            // 1st level: Zealous Judgment (+2 AB and damage vs opposing alignment; Diehard when internalized)
            var judgmentComps = new List<BlueprintComponent>
            {
                new Phantom0085ZealousJudgment { name = "Phantom0085" + prefix + "ZealousJudgment" }
            };
            if (forMaster) judgmentComps.Add(Facts(f.Native<BlueprintFeature>(DiehardId)));
            var zealousJudgment = f.Feature(prefix + "ZealousJudgment", "狂热裁决",
                "1级时，该魅影对阵营与自身存在至少一个轴向对立（善良与邪恶对立，或守序与混乱对立）的敌人发起攻击时，攻击检定和伤害骰获得+2加值。",
                judgmentComps.ToArray());
            Set(zealousJudgment, "m_Icon", Get(f.Native<BlueprintFeature>(DiehardId), "m_Icon"));

            // 4th level: Ruthless Combatant (+1 base crit range before Improved Critical doubling; x3 crit multiplier at 11th level)
            var ruthlessCombatant = f.Feature(prefix + "RuthlessCombatant", "无情压制",
                "4级时，该魅影的挥击基础重击范围+1（与精通重击叠加，且在精通重击之前生效并可被其翻倍）。11级时，该魅影挥击的基础重击倍率提升至×3。",
                new Phantom0085ZealCritBoost
                {
                    name = "Phantom0085" + prefix + "RuthlessCritBoost",
                    EdgeBonus = 1,
                    MultMinLevel = 11,
                    CasterClass = Ref<BlueprintCharacterClassReference>(casterClass),
                    AllowAnyMelee = forMaster
                });
            CotWPresentation0099.ApplyIconSpec(ruthlessCombatant, "guid:7812ad3672a4b9a4fb894ea402095167");

            // 8th level: Determination Aura (20-ft radius, swift action, +2 competence AB & saves)
            var determinationBuff = f.Buff(prefix + "DeterminationAuraEffect", "决心灵光",
                "灵光内的盟友在攻击检定和豁免检定上获得+2表现加值。",
                new AddStatBonus { name = "Phantom0085" + prefix + "DeterminationAttack", Stat = StatType.AdditionalAttackBonus, Value = 2, Descriptor = ModifierDescriptor.Competence },
                new AddStatBonus { name = "Phantom0085" + prefix + "DeterminationFort", Stat = StatType.SaveFortitude, Value = 2, Descriptor = ModifierDescriptor.Competence },
                new AddStatBonus { name = "Phantom0085" + prefix + "DeterminationRef", Stat = StatType.SaveReflex, Value = 2, Descriptor = ModifierDescriptor.Competence },
                new AddStatBonus { name = "Phantom0085" + prefix + "DeterminationWill", Stat = StatType.SaveWill, Value = 2, Descriptor = ModifierDescriptor.Competence });
            CotWPresentation0099.ApplyIconSpec(determinationBuff, "guid:87ab2fed7feaaff47b62a3320a57ad8d");
            var determinationAura = f.Add(new BlueprintAbilityAreaEffect
            {
                Shape = AreaEffectShape.Cylinder, Size = 20.Feet(), AffectEnemies = true,
                ComponentsArray = new BlueprintComponent[]
                {
                    AreaBuff(determinationBuff, "Phantom0085" + prefix + "DeterminationArea", new ContextConditionIsAlly { name = "Phantom0085" + prefix + "DeterminationAlly" })
                }
            }, prefix + "DeterminationAuraArea", "决心灵光", "");
            var determinationAuraFeature = AuraFeature(f, prefix + "DeterminationAura", "决心灵光",
                "8级时，以一个迅捷动作，该魅影可以散发半径20尺的决心灵光。灵光范围内的盟友在攻击检定和豁免检定上获得+2表现加值。解除灵光为自由动作。",
                determinationAura, UnitCommand.CommandType.Swift, iconSpec: "guid:87ab2fed7feaaff47b62a3320a57ad8d");

            // 12th level: Haste (3/day SLA)
            var hasteResource = FixedResource(f, prefix + "HasteResource", 3);
            var haste = ConvertToSpellLike(f, f.Native<BlueprintAbility>(HasteSpellId), prefix + "Haste", casterClass, dcStat, hasteResource);
            var zealHaste = f.Feature(prefix + "HasteFeature", "加速术",
                "12级时，该魅影每日3次可以以一个标准动作施放“加速术”作为类法术能力，以自身生命骰作为施法者等级。",
                Facts(haste), Grant(hasteResource));
            Set(zealHaste, "m_Icon", Get(haste, "m_Icon"));

            // 16th level: Zeal's Resolve (3/day swift action, 1 round: roll twice take best on all attack rolls & saving throws)
            var resolveResource = FixedResource(f, prefix + "ZealsResolveResource", 3);
            var luckIcon = Get(f.Native<BlueprintBuff>(LuckDomainBuffId), "m_Icon");
            var resolveBuff = f.Buff(prefix + "ZealsResolveBuff", "狂热者之力",
                "1轮内，该魅影的所有攻击检定和豁免检定均投掷两次并取较高结果。",
                new ModifyD20 { name = "Phantom0085" + prefix + "ResolveAttackD20", Rule = RuleType.AttackRoll, RollsAmount = 1, TakeBest = true },
                new ModifyD20 { name = "Phantom0085" + prefix + "ResolveSaveD20", Rule = RuleType.SavingThrow, RollsAmount = 1, TakeBest = true });
            Set(resolveBuff, "m_Icon", luckIcon);
            var resolveAbility = f.Ability(prefix + "ZealsResolveAbility", "狂热者之力",
                "16级时，每日3次，以一个迅捷动作，该魅影在1轮内的所有攻击检定和豁免检定均可投掷两次并取较高结果。",
                AbilityType.Supernatural, UnitCommand.CommandType.Swift, AbilityRange.Personal,
                PsychicAssets.Run(Apply(resolveBuff, SafeDuration(DurationRate.Rounds, DiceType.Zero, 0, 1), "Phantom0085" + prefix + "ResolveApply")),
                Cost(resolveResource, 1));
            resolveAbility.CanTargetSelf = true;
            Set(resolveAbility, "m_Icon", luckIcon);
            var zealsResolve = f.Feature(prefix + "ZealsResolve", "狂热者之力",
                "16级时，每日3次，以一个迅捷动作，该魅影在1轮内的所有攻击检定和豁免检定均可投掷两次并取较高结果。",
                Facts(resolveAbility), Grant(resolveResource));
            Set(zealsResolve, "m_Icon", luckIcon);

            // 20th level: Perfect Guardian (Fast Healing 5 + extra +1 base crit range when master HP < 25%)
            var guardianBuff = f.Buff(prefix + "PerfectGuardianEffect", "完美护卫",
                "主人生命值低于25%时，魅影获得快速愈合5，且挥击基础重击范围额外+1（可被精通重击翻倍）。",
                new AddEffectFastHealing { name = "Phantom0085" + prefix + "GuardianFastHealing", Heal = 5 },
                new Phantom0085ZealCritBoost
                {
                    name = "Phantom0085" + prefix + "GuardianCritBoost",
                    EdgeBonus = 1,
                    MultMinLevel = 0,
                    CasterClass = Ref<BlueprintCharacterClassReference>(casterClass),
                    AllowAnyMelee = forMaster
                });
            Set(guardianBuff, "m_Icon", luckIcon);
            var perfectGuardian = f.Feature(prefix + "PerfectGuardian", "完美护卫",
                "20级时，当主人的生命值低于25%时，该魅影获得快速愈合5，且其挥击基础重击范围额外+1（与无情压制及精通重击叠加，且在精通重击之前生效并可被其翻倍）。",
                new Phantom0085PerfectGuardian
                {
                    name = "Phantom0085" + prefix + "PerfectGuardianLogic",
                    GuardianBuff = Ref<BlueprintBuffReference>(guardianBuff),
                    ForMaster = forMaster
                });
            Set(perfectGuardian, "m_Icon", luckIcon);

            var result = new[] { zealousJudgment, ruthlessCombatant, determinationAuraFeature, zealHaste, zealsResolve, perfectGuardian };
            if (forMaster && petSources != null)
                for (int i = 0; i < Math.Min(result.Length, petSources.Length); i++)
                    CopyPresentation(result[i], petSources[i]);
            return result;
        }

        private static BlueprintFeature[] BuildKindness(FactoryShim f, BlueprintCharacterClass character, BlueprintCharacterClass phantomClass,
            bool forMaster = false, BlueprintFeature[] petSources = null)
        {
            var prefix = forMaster ? "InternalizedKindness" : "Kindness";
            var casterClass = forMaster ? character : phantomClass;
            var dcStat = forMaster ? StatType.Wisdom : StatType.Charisma;

            var benevolentComps = new List<BlueprintComponent>
            {
                new Phantom0085Benevolent
                {
                    name = "Phantom0085" + prefix + "Benevolent"
                }
            };
            if (forMaster)
                benevolentComps.Add(Facts(f.Find<BlueprintFeature>("HelpfulAidFeat")));
            var benevolent = f.Feature(prefix + "Benevolent", "仁善之心",
                "1级时，该魅影获得“援助他人”能力。当它使用援助他人动作时，其效果不再仅生效一次，而是持续整整1轮。",
                benevolentComps.ToArray());
            Set(benevolent, "m_Icon", Get(f.Native<BlueprintFeature>(DevotionId), "m_Icon"));

            var healingResource = f.Add(new BlueprintAbilityResource(), prefix + "EthericHealingResource", "", "");
            var amount = Get(healingResource, "m_MaxAmount");
            Set(amount, "BaseValue", 0);
            Set(amount, "IncreasedByLevelStartPlusDivStep", true);
            Set(amount, "StartingLevel", 2); Set(amount, "StartingIncrease", 1); Set(amount, "LevelStep", 2); Set(amount, "PerStepIncrease", 1);
            Set(amount, "IncreasedByStat", true); Set(amount, "ResourceBonusStat", dcStat);
            Set(amount, "m_ClassDiv", new[] { Ref<BlueprintCharacterClassReference>(casterClass) });
            Set(amount, "m_Class", Array.Empty<BlueprintCharacterClassReference>());
            Set(amount, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());
            Set(amount, "m_ArchetypesDiv", Array.Empty<BlueprintArchetypeReference>());
            Set(healingResource, "m_MaxAmount", amount);
            var laySelf = CopyBlueprint(f.Native<BlueprintAbility>(LayOnHandsSelfId));
            laySelf.AssetGuid = Id(prefix + "EthericHealingSelf");
            laySelf.name = Spiritualist0085Ids.AssetPrefix + prefix + "EthericHealingSelf";
            if (!forMaster)
            {
                laySelf.Range = AbilityRange.Touch;
                laySelf.CanTargetSelf = true;
                laySelf.CanTargetFriends = true;
                laySelf.CanTargetEnemies = false;
            }
            var laySelfComps = laySelf.ComponentsArray
                .Where(c => !(c is AbilityCasterAlignment))
                .Select(c => c is ContextRankConfig r ? Rebind(r, casterClass) : c is AbilityResourceLogic l ? Rebind(l, healingResource) : c);
            if (!forMaster)
                laySelfComps = laySelfComps.Concat(new BlueprintComponent[] { new Phantom0085TargetSelfOrMaster { name = "Phantom0085HealSelfOrMaster" } });
            laySelf.ComponentsArray = laySelfComps.ToArray();
            Set(laySelf, "m_DisplayName", Text(prefix + "EthericHealingSelf", "name", forMaster ? "灵能治疗：自身" : "灵能治疗：自身或主人"));
            f.Register(laySelf, prefix + "EthericHealingSelf");
            var layOthers = CopyBlueprint(f.Native<BlueprintAbility>(LayOnHandsOthersId));
            layOthers.AssetGuid = Id(prefix + "EthericHealing");
            layOthers.name = Spiritualist0085Ids.AssetPrefix + prefix + "EthericHealing";
            layOthers.ComponentsArray = layOthers.ComponentsArray
                .Where(c => !(c is AbilityCasterAlignment))
                .Select(c => c is ContextRankConfig r ? Rebind(r, casterClass) : c is AbilityResourceLogic l ? Rebind(l, healingResource) : c)
                .ToArray();
            Set(layOthers, "m_DisplayName", Text(prefix + "EthericHealing", "name", "灵能治疗"));
            f.Register(layOthers, prefix + "EthericHealing");
            var ethericHealing = f.Feature(prefix + "EthericHealingFeature", "灵能治疗",
                "4级时，该魅影获得圣武士的圣疗能力（等效圣武士等级等于其生命骰；每日使用次数为1/2等级+魅力调整值）。对自身或唤魂师使用时为迅捷动作，对其他目标为标准动作。",
                Facts(layOthers, laySelf), Grant(healingResource));
            Set(ethericHealing, "m_Icon", Get(layOthers, "m_Icon"));

            // 8th level: Merciful Aura (20-ft radius, swift action, Fast Healing 5 + 1.5x healing received)
            var mercifulBuff = f.Buff(prefix + "MercifulAuraEffect", "仁慈灵光",
                "位于仁慈灵光内的盟友获得快速愈合5，且受到的治疗效果提升50%（×1.5）。",
                new AddEffectFastHealing { name = "Phantom0085" + prefix + "MercifulFastHealing", Heal = 5 },
                new Phantom0085MercifulAuraHealing { name = "Phantom0085" + prefix + "MercifulHealing" });
            Set(mercifulBuff, "m_Icon", PsychicOriginalIcons.Load("MercifulAura"));
            var mercifulAura = f.Add(new BlueprintAbilityAreaEffect
            {
                Shape = AreaEffectShape.Cylinder, Size = 20.Feet(), AffectEnemies = false,
                ComponentsArray = new BlueprintComponent[]
                {
                    AreaBuff(mercifulBuff, "Phantom0085" + prefix + "MercifulArea", new ContextConditionIsAlly { name = "Phantom0085" + prefix + "MercifulAlly" })
                }
            }, prefix + "MercifulAuraArea", "仁慈灵光", "");
            var mercifulAuraFeature = AuraFeature(f, prefix + "MercifulAura", "仁慈灵光",
                "8级时，以一个迅捷动作，该魅影可以散发半径20尺的仁慈灵光。灵光范围内的盟友获得快速愈合5，同时受到的治疗效果提升50%（×1.5）。解除灵光为自由动作。",
                mercifulAura, UnitCommand.CommandType.Swift, iconPng: "MercifulAura");

            var expandedAid = f.Feature(prefix + "ExpandedAid", "拓展协助",
                "12级时，该魅影可以以一个移动动作使用援助他人动作，且援助他人提供的加值（或对敌人的减值）额外提高2点。此外，唤魂师为魅影选择4项12级圣武士可用的恩惠，加入其灵能治疗中。",
                new Phantom0085AidAnotherActionType { name = "Phantom0085" + prefix + "ExpandedAid", ActionType = UnitCommand.CommandType.Move });
            Set(expandedAid, "m_Icon", Get(f.Native<BlueprintFeature>(DevotionId), "m_Icon"));

            var exceptionalAid = f.Feature(prefix + "ExceptionalAid", "卓绝协助",
                "16级时，该魅影可以以一个迅捷动作使用援助他人动作，且每次使用援助他人时可同时对近战触及范围内的所有目标生效。",
                new Phantom0085AidAnotherActionType { name = "Phantom0085" + prefix + "ExceptionalAid", ActionType = UnitCommand.CommandType.Swift });
            Set(exceptionalAid, "m_Icon", Get(f.Native<BlueprintFeature>(DevotionId), "m_Icon"));

            var selflessSanctuary = f.Feature(prefix + "SelflessSanctuary", "无私庇护",
                "20级时，当仁慈灵光范围内的盟友受到伤害时，由该魅影（或内化此情感的唤魂师）代为承受其中一半的伤害；同时，仁慈灵光范围内的盟友受到的治疗效果自动极效化（与8级×1.5效果叠加）。",
                new Phantom0085NoOp { name = "Phantom0085" + prefix + "SelflessSanctuary" });
            Set(selflessSanctuary, "m_Icon", PsychicOriginalIcons.Load("PhantomSanctuaryAura"));

            var result = new[] { benevolent, ethericHealing, mercifulAuraFeature, expandedAid, exceptionalAid, selflessSanctuary };
            if (forMaster && petSources != null)
                for (int i = 0; i < Math.Min(result.Length, petSources.Length); i++)
                    CopyPresentation(result[i], petSources[i]);
            return result;
        }

        internal static BlueprintFeatureSelection BuildKindnessMercySelection(FactoryShim f, bool forMaster = false)
        {
            var prefix = forMaster ? "InternalizedKindnessMercy" : "KindnessPhantomMercy";
            var mercySelection = f.Native<BlueprintFeatureSelection>(MercySelectionId);
            var phantomMercy = f.Add(new BlueprintFeatureSelection { Ranks = 1, IsClassFeature = true }, prefix + "Selection", "灵能恩惠",
                "魅影选择一项12级圣武士可用的恩惠，将其加入自身的灵能治疗能力中。");
            var choices = ((BlueprintFeatureReference[])Get(mercySelection, "m_AllFeatures"))
                .Select(r => f.Cache.Load(r.Guid) as BlueprintFeature)
                .Where(mercy => mercy != null && (mercy.GetComponent<PrerequisiteClassLevel>()?.Level ?? 0) <= 12)
                .ToDictionary(mercy => mercy.AssetGuid, mercy => forMaster
                    ? f.Feature(prefix + mercy.name, NameOf(mercy), DescOf(mercy), Facts(mercy))
                    : GrantToPet(f, prefix + mercy.name, mercy));
            foreach (var pair in choices)
            {
                var nativeMercy = f.Cache.Load(pair.Key) as BlueprintFeature;
                CopyPresentation(pair.Value, nativeMercy);
                var prerequisites = nativeMercy.GetComponents<PrerequisiteFeature>().Select(p =>
                {
                    var copy = (PrerequisiteFeature)CopyData(p);
                    var nativeReference = (BlueprintFeatureReference)Get(p, "m_Feature");
                    if (nativeReference != null && choices.TryGetValue(nativeReference.Guid, out var prerequisite))
                        Set(copy, "m_Feature", Ref<BlueprintFeatureReference>(prerequisite));
                    return copy;
                });
                pair.Value.IsClassFeature = true;
                pair.Value.ComponentsArray = pair.Value.ComponentsArray.Concat(prerequisites).ToArray();
            }
            var options = choices.Values.Select(Ref<BlueprintFeatureReference>).ToArray();
            Set(phantomMercy, "m_Features", options);
            Set(phantomMercy, "m_AllFeatures", options);
            return phantomMercy;
        }

        private static ContextRankConfig Rebind(ContextRankConfig source, BlueprintCharacterClass cls)
        {
            var clone = (ContextRankConfig)CopyData(source);
            Set(clone, "m_Class", new[] { Ref<BlueprintCharacterClassReference>(cls) });
            return clone;
        }

        private static AbilityResourceLogic Rebind(AbilityResourceLogic source, BlueprintAbilityResource resource)
        {
            var clone = (AbilityResourceLogic)CopyData(source);
            Set(clone, "m_RequiredResource", Ref<BlueprintAbilityResourceReference>(resource));
            return clone;
        }

        private static ActivatableAbilityResourceLogic Rebind(ActivatableAbilityResourceLogic source, BlueprintAbilityResource resource)
        {
            var clone = (ActivatableAbilityResourceLogic)CopyData(source);
            Set(clone, "m_RequiredResource", Ref<BlueprintAbilityResourceReference>(resource));
            return clone;
        }

        internal static BlueprintFeature GrantToPet(FactoryShim f, string token, BlueprintFeature feature)
        {
            var grant = new Phantom0085BoundGrant { name = "Phantom0085Grant" + token, Feature = Ref<BlueprintFeatureReference>(feature) };
            return f.Feature(token, NameOf(feature), DescOf(feature), grant);
        }

        // ---- Master ability builders (runtime lives in PhantomRuntime0085) ----
        internal static BlueprintBuff BuildConfinedBuff(FactoryShim f)
        {
            var untargetableMech = new AddMechanicsFeature { name = "Phantom0085ConfinedUntargetableMech" };
            SetEnum(untargetableMech, "m_Feature", "IsUntargetable");
            var ignoredCombat = new AddMechanicsFeature { name = "Phantom0085ConfinedIgnoredCombat" };
            SetEnum(ignoredCombat, "m_Feature", "IsIgnoredByCombat");
            var hiddenMech = new AddMechanicsFeature { name = "Phantom0085ConfinedHidden" };
            SetEnum(hiddenMech, "m_Feature", "Hidden");
            var confined = f.Buff("PhantomConfinedBuff", "寄宿意识中",
                "魅影正寄宿在唤魂师的意识之中，无法被选中或受到任何效果影响，但身上的状态持续时间正常流逝。",
                new Untargetable { name = "Phantom0085ConfinedUntargetable" },
                untargetableMech,
                ignoredCombat,
                hiddenMech,
                new AddCondition { name = "Phantom0085ConfinedCantAct", Condition = UnitCondition.CantAct },
                new AddCondition { name = "Phantom0085ConfinedCantMove", Condition = UnitCondition.CantMove },
                new AddCondition { name = "Phantom0085ConfinedNoAoO", Condition = UnitCondition.DisableAttacksOfOpportunity },
                new AddCondition { name = "Phantom0085ConfinedUnlootable", Condition = UnitCondition.Unlootable },
                new Phantom0085ConfinedState { name = "Phantom0085ConfinedState" });
            SetEnum(confined, "m_Flags", "HiddenInUi");
            confined.IsClassFeature = true;
            Set(confined, "m_Icon", PsychicOriginalIcons.Load("PhantomConfineToggle"));
            return confined;
        }

        internal static BlueprintFeature BuildPhantomForm(FactoryShim f, BlueprintCharacterClass phantomClass, BlueprintFeature naturalArmor)
        {
            const string title = "切换魅影形态";
            const string formDesc = "唤魂师可以按一下此能力切换魅影的形态（灵质态或虚灵态）。切换形态需要消耗1个移动动作；若魅影正寄宿在唤魂师的意识中，则仅消耗1个迅捷动作。\n灵质态与虚灵态各自赋予魅影不同的能力，同时也会自动决定「联结显形」激活时所提供的加成种类（12级获得双重羁绊后，无论魅影处于何种形态，联结显形均同时获得双态加成）。";
            const string ectoTitle = "当前魅影形态：灵质态";
            const string ectoDesc = "魅影当前处于实体灵质形态：\n【魅影收益】\n• 拥有实体，可对所有实体与魔法生物造成全额挥击伤害；\n• 获得随等级成长的天生护甲加值（1级基础+2，20级额外+16，合计+18）；\n• 获得伤害减免（1级DR 5/挥砍；4/8/12级DR 5/10/15/魔法；15级DR 15/-）；\n• 3级起挥击视为魔法武器，10级起视为具有与魅影相同的阵营属性。\n【联结显形对应加成】\n• 3级：+2盾牌AC（同时适用于对抗虚体接触攻击）；\n• 8级：获得一对灵质触须（迅捷动作1次挥击、标准动作2次挥击，使用魅影进行攻击检定与伤害）；\n• 13级：额外获得+4护甲AC；\n• 18级：唤魂师整轮攻击后，魅影对目标（或触及内最近敌人）进行一次整轮攻击（攻击检定两次取高）。";
            const string incorpTitle = "当前魅影形态：虚灵态";
            const string incorpDesc = "魅影当前处于半透明虚体形态：\n【魅影收益】\n• 获得虚体亚种（免疫非魔法物理攻击，魔法物理与大多数能量伤害减半）；\n• 在防御等级上获得相当于魅力调整值的闪避（Dodge）加值，且基础+2天生护甲加值变为+2闪避加值（成长天生防御仍转为等额偏斜AC加值）；\n• 9级时获得完整飞行特性（+10尺移速，免疫困难地形与地面效果，对地面敌人近战/接触获得+3闪避AC）；\n• 虚灵态下无法对实体生物造成攻击伤害，但可对虚体生物造成全额幽冥攻击伤害，且仍可正常传递接触法术。\n【联结显形对应加成】\n• 3级：对抗远程攻击获得20%隐蔽；\n• 8级：近战武器与徒手打击视作具有“幽冥”附魔；\n• 13级：可以标准动作施放隐形术；\n• 18级：获得虚体亚种与30尺飞行速度。";

            var ectoIcon = Get(f.Native<BlueprintFeature>(NaturalArmorGrowthId), "m_Icon");
            var incorpIcon = Get(f.Native<BlueprintBuff>(GhostFxId), "m_Icon");

            var flightBuff = f.Buff("PhantomIncorporealFlightBuff", "幽魂飞行",
                "9级时，处于虚灵态的魅影获得飞行特性（+10尺移速，免疫困难地形与地面效果，并对未飞行的地面敌人的近战与接触攻击获得+3闪避AC）。",
                PsychicTravelSpells.Flight());
            Set(flightBuff, "m_Icon", Get(f.Native<BlueprintFeature>("70cffb448c132fa409e49156d013b175"), "m_Icon"));

            var petIncorpBuff = f.Buff("PhantomIncorporealFormEffect", incorpTitle, incorpDesc,
                new Phantom0085IncorporealForm
                {
                    name = "Phantom0085IncorporealForm",
                    NaturalArmorFeature = Ref<BlueprintFeatureReference>(naturalArmor),
                    PhantomClass = Ref<BlueprintCharacterClassReference>(phantomClass),
                    FlightBuff = Ref<BlueprintBuffReference>(flightBuff)
                });
            Set(petIncorpBuff, "m_Icon", incorpIcon);

            var displayEctoBuff = f.Buff("PhantomFormDisplayEctoplasmicBuff", ectoTitle, ectoDesc);
            Set(displayEctoBuff, "m_Icon", ectoIcon);
            displayEctoBuff.IsClassFeature = true;

            var displayIncorpBuff = f.Buff("PhantomFormDisplayIncorporealBuff", incorpTitle, incorpDesc);
            Set(displayIncorpBuff, "m_Icon", incorpIcon);
            displayIncorpBuff.IsClassFeature = true;

            var switchAbility = f.Ability("SwitchPhantomFormAbility", title, formDesc,
                AbilityType.Supernatural, UnitCommand.CommandType.Move, AbilityRange.Personal,
                PsychicAssets.Run(new Phantom0085SwitchForm { name = "Phantom0085SwitchForm" }));
            switchAbility.CanTargetSelf = true;
            Set(switchAbility, "m_Icon", PsychicOriginalIcons.Load("PhantomFormSwitch"));

            var feature = f.Feature("PhantomFormFeature", title, formDesc,
                Facts(switchAbility),
                new Phantom0085FormInitializer { name = "Phantom0085FormInitializer" });
            Set(feature, "m_Icon", PsychicOriginalIcons.Load("PhantomFormSwitch"));
            return feature;
        }

        internal static void BuildConsciousnessGrants(FactoryShim f, BlueprintCharacterClass character, BlueprintCharacterClass phantomClass,
            BlueprintFeatureSelection selection, List<BlueprintProgression> emotions, BlueprintFeature shared, BlueprintFeature fused)
        {
            var sharedSave = f.Buff("SharedConsciousnessSave", "共享意识", "",
                new SavingThrowBonusAgainstDescriptor { name = "Phantom0085SharedSave", SpellDescriptor = Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.MindAffecting, Bonus = new ContextValue { Value = 2 }, ModifierDescriptor = ModifierDescriptor.UntypedStackable });
            SetEnum(sharedSave, "m_Flags", "HiddenInUi");
            sharedSave.IsClassFeature = true;
            var fusedSave = f.Buff("FusedConsciousnessSave", "意识融合", "",
                new SavingThrowBonusAgainstDescriptor { name = "Phantom0085FusedSave", SpellDescriptor = Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.MindAffecting, Bonus = new ContextValue { ValueType = ContextValueType.Rank }, ModifierDescriptor = ModifierDescriptor.UntypedStackable },
                Rank(character, "Custom", 11, 2, 20, 4));
            SetEnum(fusedSave, "m_Flags", "HiddenInUi");
            fusedSave.IsClassFeature = true;
            foreach (var row in Emotions)
            {
                var emotion = emotions.First(e => e.name == Spiritualist0085Ids.AssetPrefix + row.Name + "Emotion");
                var skillRank = Rank(character, "Div2");
                Set(skillRank, "m_UseMin", true);
                Set(skillRank, "m_Min", 1);
                var skillComponents = row.Skills.Select(skill => (BlueprintComponent)new AddContextStatBonus
                {
                    name = "Phantom0085ConsciousnessSkill" + row.Name + skill,
                    Stat = skill,
                    Descriptor = ModifierDescriptor.UntypedStackable,
                    Value = new ContextValue { ValueType = ContextValueType.Rank }
                }).Concat(new BlueprintComponent[] { skillRank }).ToArray();
                var skillBuff = f.Buff(row.Name + "ConsciousnessSkills", "共享意识", "", skillComponents);
                SetEnum(skillBuff, "m_Flags", "HiddenInUi");
                skillBuff.IsClassFeature = true;

                var sharedGrant = new Phantom0085ConsciousnessGrant { name = "Phantom0085SharedFocus" + row.Name, Emotion = Ref<BlueprintProgressionReference>(emotion), SkillBuff = Ref<BlueprintBuffReference>(skillBuff), Fused = Ref<BlueprintFeatureReference>(fused), SaveBuff = Ref<BlueprintBuffReference>(sharedSave), Permanent = false };
                var fusedGrant = new Phantom0085ConsciousnessGrant { name = "Phantom0085FusedFocus" + row.Name, Emotion = Ref<BlueprintProgressionReference>(emotion), SkillBuff = Ref<BlueprintBuffReference>(skillBuff), Fused = Ref<BlueprintFeatureReference>(fused), SaveBuff = Ref<BlueprintBuffReference>(fusedSave), Permanent = true };
                shared.ComponentsArray = shared.ComponentsArray.Concat(new BlueprintComponent[] { sharedGrant }).ToArray();
                fused.ComponentsArray = fused.ComponentsArray.Concat(new BlueprintComponent[] { fusedGrant }).ToArray();
            }
        }

        internal static BlueprintFeature BuildDeliverTouchSpellsDisplay(FactoryShim f)
        {
            const string title = "传递接触法术";
            const string description = "3级时，只要魅影在唤魂师30尺内（12级时扩大至50尺）完全显形，唤魂师施放的单体接触法术可由魅影在其近战触及范围内直接传递。法术使用唤魂师的施法者等级、DC与法术效果，仅由魅影代为执行近战接触攻击（对友方目标免攻击检定直接生效）。切换开关位于唤魂师的能力栏中。";
            var touchIcon = Get(f.Native<BlueprintFeature>(TouchCalculateId), "m_Icon");
            var display = f.Feature("DeliverTouchSpellsDisplay", title, description);
            Set(display, "m_Icon", touchIcon);
            return display;
        }

        internal static BlueprintFeature BuildDeliverTouchSpells(FactoryShim f)
        {
            const string title = "传递接触法术";
            const string description = "3级时，只要魅影在唤魂师30尺内（12级时扩大至50尺）完全显形，唤魂师施放的单体接触法术可由魅影在其近战触及范围内直接传递。法术使用唤魂师的施法者等级、DC与法术效果，仅由魅影代为执行近战接触攻击（对友方目标免攻击检定直接生效）。开启此开关时将自动尝试通过魅影传递接触法术。";
            var touchIcon = Get(f.Native<BlueprintFeature>(TouchCalculateId), "m_Icon");
            var buff = f.Buff("DeliverTouchSpellsEffect", title, description,
                new Phantom0085DeliverTouchEnabled { name = "Phantom0085DeliverTouchEnabled" });
            SetEnum(buff, "m_Flags", "HiddenInUi");
            Set(buff, "m_Icon", touchIcon);
            var toggle = f.Add(new BlueprintActivatableAbility
            {
                ActivationType = AbilityActivationType.Immediately,
                DeactivateImmediately = true,
                DeactivateIfOwnerDisabled = false,
                IsOnByDefault = true
            }, "DeliverTouchSpellsToggle", title, description);
            Set(toggle, "m_ActivateWithUnitCommand", UnitCommand.CommandType.Free);
            Set(toggle, "m_Buff", Ref<BlueprintBuffReference>(buff));
            Set(toggle, "m_Icon", touchIcon);
            var feature = f.Feature("DeliverTouchSpells", title, description, Facts(toggle));
            Set(feature, "m_Icon", touchIcon);
            feature.HideInUI = true;
            feature.HideInCharacterSheetAndLevelUp = true;
            return feature;
        }

        internal static BlueprintFeature BuildTetherToggle(FactoryShim f, BlueprintCharacterClass character, string token, string name, string description, bool spiritualBond)
        {
            var tetherIcon = PsychicOriginalIcons.Load("SpiritTether");
            var buff = f.Buff(token + "Effect", name, description,
                new Phantom0085DamageTransfer { name = "Phantom0085Transfer" + token, SpiritualBond = spiritualBond });
            Set(buff, "m_Icon", tetherIcon);
            var toggle = f.Add(new BlueprintActivatableAbility
            {
                ActivationType = AbilityActivationType.Immediately,
                DeactivateImmediately = true,
                Group = ActivatableAbilityGroup.None,
                WeightInGroup = 1
            }, token, name, description);
            Set(toggle, "m_ActivateWithUnitCommand", UnitCommand.CommandType.Free);
            Set(toggle, "m_Buff", Ref<BlueprintBuffReference>(buff));
            Set(toggle, "m_Icon", tetherIcon);
            toggle.ComponentsArray = new BlueprintComponent[]
            {
                new Phantom0085DamageLinkRestriction { name = "Phantom0085" + token + "RequiresManifestedPet" }
            };
            var feature = f.Feature(token + "Feature", name, description, Facts(toggle));
            Set(feature, "m_Icon", tetherIcon);
            return feature;
        }

        internal static BlueprintFeature BuildBondedManifestation(FactoryShim f, BlueprintCharacterClass character, BlueprintCharacterClass phantomClass,
            BlueprintFeatureSelection selection, out BlueprintFeature dualBond)
        {
            const string bondedDesc = "3级时，只要唤魂师的魅影寄宿在她意识之中（被解消），唤魂师便会自动在自己身体上部分显形出魅影的特性，并根据当前魅影形态（灵质态或虚灵态）自动获得对应加成。\n灵质态显形：获得+2盾牌AC（也适用于对抗虚体接触攻击）；8级获得一对灵质触须（迅捷动作1次挥击、标准动作2次挥击，由魅影执行攻击检定与伤害）；13级额外获得+4护甲AC；18级每当唤魂师进行整轮攻击后，魅影自动对目标（若已死亡则为触及内最近敌人）进行一次整轮攻击（攻击检定两次取高）。\n虚灵态显形：对抗远程攻击获得20%隐蔽；8级近战武器与徒手打击视作具有“幽冥”附魔；13级可以标准动作施放隐形术；18级获得虚体亚种与30尺飞行速度。";
            const string ectoDesc = "灵质态显形：获得+2盾牌AC（也适用于对抗虚体接触攻击）；8级获得一对灵质触须（迅捷/标准动作使用魅影攻击）；13级额外获得+4护甲AC；18级在唤魂师整轮攻击后，魅影自动对目标进行一次整轮攻击且攻击检定两次取高。";
            const string incorpDesc = "虚灵态显形：对抗远程攻击获得20%隐蔽；8级近战武器与徒手打击视作具有“幽冥”附魔；13级可以标准动作施放隐形术；18级获得虚体亚种与30尺飞行速度。";

            var armorRank = Rank(character, "Custom", 12, 0, 20, 4);
            SetEnum(armorRank, "m_Type", "DamageBonus");

            var ectoSubBuff = f.Buff("BondedEctoplasmicSubBuff", "联结显形：灵质态", ectoDesc,
                new AddContextStatBonus { name = "Phantom0085BondedShield", Stat = StatType.AC, Descriptor = ModifierDescriptor.Shield, Value = new ContextValue { ValueType = ContextValueType.Rank } },
                Rank(character, "Custom", 20, 2),
                new AddContextStatBonus { name = "Phantom0085BondedArmor", Stat = StatType.AC, Descriptor = ModifierDescriptor.Armor, Value = new ContextValue { ValueType = ContextValueType.Rank, ValueRank = AbilityRankType.DamageBonus } },
                armorRank,
                new Phantom0085ShieldToIncorporealTouch { name = "Phantom0085BondedIncorporealTouch" });
            SetEnum(ectoSubBuff, "m_Flags", "HiddenInUi");

            var incorpIcon = Get(f.Native<BlueprintBuff>(GhostFxId), "m_Icon");
            var incorpSubBuff = f.Buff("BondedIncorporealSubBuff", "联结显形：虚灵态", incorpDesc,
                new AddConcealment
                {
                    name = "Phantom0085BondedConcealment",
                    Descriptor = ConcealmentDescriptor.Blur,
                    Concealment = Concealment.Partial,
                    CheckWeaponRangeType = true,
                    RangeType = WeaponRangeType.Ranged,
                    OnlyForAttacks = true
                },
                new Phantom0085BondedGhostTouch { name = "Phantom0085BondedGhostTouch", CharacterClass = Ref<BlueprintCharacterClassReference>(character) },
                new Phantom0085BondedIncorporeal18 { name = "Phantom0085BondedIncorporeal18", CharacterClass = Ref<BlueprintCharacterClassReference>(character) });
            SetEnum(incorpSubBuff, "m_Flags", "HiddenInUi");
            Set(incorpSubBuff, "m_Icon", incorpIcon);

            var dualBondPrereq = new PrerequisiteClassLevel { name = "Phantom0085DualBondLevel12", Level = 12 };
            Set(dualBondPrereq, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(character));
            dualBond = f.Feature("DualBond", "双重羁绊",
                "拥有此玄奥技艺的唤魂师在触发联结显形时，无论魅影处于何种形态，都可以同时获得虚灵态和灵质态的加成。\n先决条件：唤魂师12级。",
                dualBondPrereq);
            Set(dualBond, "m_Icon", Get(f.Native<BlueprintFeature>(DevotionId), "m_Icon"));

            var controller = new Phantom0085BondedController
            {
                name = "Phantom0085BondedController",
                EctoSubBuff = Ref<BlueprintBuffReference>(ectoSubBuff),
                IncorpSubBuff = Ref<BlueprintBuffReference>(incorpSubBuff),
                DualBond = Ref<BlueprintFeatureReference>(dualBond)
            };

            var mainBuff = f.Buff("BondedManifestationEffect", "联结显形", bondedDesc,
                controller,
                new Phantom0085AuraHygiene { name = "Phantom0085BondedHygiene" });
            CotWPresentation0099.ApplyIconSpec(mainBuff, "guid:68a9e6d7256f1354289a39003a46d826");

            var tendril8 = BuildTendril8(f, character, ectoSubBuff);
            var tendril18 = BuildTendril18(f, ectoSubBuff);

            var invisSource = f.Native<BlueprintAbility>("89940cde01689fb46946b2f8cd7b66b7");
            var invisAbility = CopyBlueprint(invisSource);
            invisAbility.AssetGuid = Id("BondedIncorporealInvisibilityAbility");
            invisAbility.name = Spiritualist0085Ids.AssetPrefix + "BondedIncorporealInvisibilityAbility";
            invisAbility.Type = AbilityType.Supernatural;
            invisAbility.ActionType = UnitCommand.CommandType.Standard;
            var requiresIncorp = new AbilityCasterHasFacts { name = "Phantom0085BondedInvisRequiresIncorp" };
            Set(requiresIncorp, "m_Facts", new[] { Ref<BlueprintUnitFactReference>(incorpSubBuff) });
            invisAbility.ComponentsArray = (invisAbility.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                .Where(c => !(c is SpellListComponent) && !(c is AbilityResourceLogic) && !(c is ContextRankConfig))
                .Concat(new BlueprintComponent[] { requiresIncorp, Rank(character, "AsIs") })
                .ToArray();
            Set(invisAbility, "m_DisplayName", Text("BondedIncorporealInvisibilityAbility", "name", "联结显形：隐形术"));
            Set(invisAbility, "m_Description", Text("BondedIncorporealInvisibilityAbility", "description", "13级时，处于虚灵态联结显形下的唤魂师可以以一个标准动作变为隐形，如同隐形术。"));
            f.Register(invisAbility, "BondedIncorporealInvisibilityAbility");
            var invis13 = f.Feature("BondedIncorporealInvisibility", "联结显形：隐形术",
                "13级时，处于虚灵态联结显形下的唤魂师可以以一个标准动作变为隐形，如同隐形术。",
                Facts(invisAbility));
            Set(invis13, "m_Icon", Get(invisSource, "m_Icon"));

            var bonded = f.Feature("BondedManifestationFeature", "联结显形", bondedDesc,
                new Phantom0085BondedAuto { name = "Phantom0085BondedAuto" },
                ClassLevelGrant(character, 8, tendril8, "Phantom0085Tendrils8Grant"),
                ClassLevelGrant(character, 13, invis13, "Phantom0085Invis13Grant"),
                ClassLevelGrant(character, 18, tendril18, "Phantom0085Tendrils18Grant"));
            CotWPresentation0099.ApplyIconSpec(bonded, "guid:" + Spiritualist0085Ids.GhostFxId);
            return bonded;
        }

        internal static BlueprintFeature BuildMetaphysicalPool(FactoryShim f, BlueprintCharacterClass character, out BlueprintAbilityResource poolResource)
        {
            const string title = "玄奥池";
            const string desc = "传奇唤魂师获得一个玄奥能量池，她可以利用其中的能量驱动玄奥技艺和其他能力。此玄奥池的点数等于 1/2 传奇唤魂师等级 + 感知调整值（最少1点）。该池在传奇唤魂师每天休息时刷新。";
            poolResource = f.Add(new BlueprintAbilityResource(), "MetaphysicalPoolResource", title, desc);
            var amount = Get(poolResource, "m_MaxAmount");
            Set(amount, "BaseValue", 0);
            Set(amount, "IncreasedByLevel", false);
            Set(amount, "IncreasedByLevelStartPlusDivStep", true);
            Set(amount, "StartingLevel", 2);
            Set(amount, "StartingIncrease", 1);
            Set(amount, "LevelStep", 2);
            Set(amount, "PerStepIncrease", 1);
            Set(amount, "MinClassLevelIncrease", 0);
            Set(amount, "m_Class", Array.Empty<BlueprintCharacterClassReference>());
            Set(amount, "m_ClassDiv", new[] { Ref<BlueprintCharacterClassReference>(character) });
            Set(amount, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());
            Set(amount, "m_ArchetypesDiv", Array.Empty<BlueprintArchetypeReference>());
            Set(amount, "IncreasedByStat", true);
            Set(amount, "ResourceBonusStat", StatType.Wisdom);
            Set(poolResource, "m_MaxAmount", amount);
            if (AccessTools.Field(poolResource.GetType(), "m_Min") != null)
                Set(poolResource, "m_Min", 1);
            var icon = Get(f.Native<BlueprintFeature>(DetectMagicId), "m_Icon");
            var feature = f.Feature("MetaphysicalPool", title, desc, Grant(poolResource));
            Set(feature, "m_Icon", icon);
            return feature;
        }

        internal static BlueprintFeature BuildChannelSpirit(FactoryShim f, BlueprintCharacterClass character, BlueprintAbilityResource poolResource)
        {
            const string title = "引导灵力";
            const string desc = "1级时，唤魂师可以从她的玄奥池中消耗1点，如同牧师一样引导能量。然而，唤魂师的引导只影响不死生物。善良的唤魂师可以伤害不死生物，而邪恶的唤魂师可以治疗不死生物。中立的唤魂师可以选择使用哪种效果。伤害或治疗的点数等于1d6点，之后每3个唤魂师等级再增加1d6点（4级时2d6，7级时3d6，以此类推）。对抗唤魂师引导能量的豁免DC等于 10 + 唤魂师等级的一半 + 她的感知调整值。";

            BlueprintAbility CloneChannel(string donorId, string token, string abilityName, AlignmentMaskType alignmentMask)
            {
                var donor = f.Native<BlueprintAbility>(donorId);
                var ability = CopyBlueprint(donor);
                ability.AssetGuid = Id(token);
                ability.name = Spiritualist0085Ids.AssetPrefix + token;
                var components = (ability.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                    .Where(c => c != null &&
                                c.GetType().Name != "AbilityUseOnRest" &&
                                !(c is ContextCalculateAbilityParamsBasedOnClass) &&
                                !(c is AbilityCasterAlignment))
                    .Select(c =>
                    {
                        if (c is AbilityResourceLogic resLogic)
                        {
                            var clone = (AbilityResourceLogic)CopyData(resLogic);
                            Set(clone, "m_RequiredResource", Ref<BlueprintAbilityResourceReference>(poolResource));
                            Set(clone, "Amount", 1);
                            return clone;
                        }
                        if (c is ContextRankConfig rank && (AbilityRankType)Get(rank, "m_Type") == AbilityRankType.Default)
                        {
                            var clone = (ContextRankConfig)CopyData(rank);
                            SetEnum(clone, "m_BaseValueType", "ClassLevel");
                            SetEnum(clone, "m_Progression", "StartPlusDivStep");
                            Set(clone, "m_StartLevel", 1);
                            Set(clone, "m_StepLevel", 3);
                            Set(clone, "m_Class", new[] { Ref<BlueprintCharacterClassReference>(character) });
                            return clone;
                        }
                        return c;
                    })
                    .ToList();

                var paramsComp = new ContextCalculateAbilityParamsBasedOnClass
                {
                    name = "Phantom0085ChannelParams" + token,
                    StatType = StatType.Wisdom
                };
                Set(paramsComp, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(character));
                components.Add(paramsComp);
                components.Add(new AbilityCasterAlignment { name = "Phantom0085ChannelAlign" + token, Alignment = alignmentMask });
                ability.ComponentsArray = components.ToArray();
                Set(ability, "m_Parent", null);
                Set(ability, "m_DisplayName", Text(token, "name", abilityName));
                Set(ability, "m_Description", Text(token, "description", desc));
                f.Register(ability, token);
                return ability;
            }

            var harm = CloneChannel("279447a6bf2d3544d93a0a39c3b8e91d", "ChannelSpiritHarm", "引导灵力（伤害不死）",
                AlignmentMaskType.Good | AlignmentMaskType.LawfulNeutral | AlignmentMaskType.TrueNeutral | AlignmentMaskType.ChaoticNeutral);
            var heal = CloneChannel("9be3aa47a13d5654cbcb8dbd40c325f2", "ChannelSpiritHeal", "引导灵力（治疗不死）",
                AlignmentMaskType.Evil | AlignmentMaskType.LawfulNeutral | AlignmentMaskType.TrueNeutral | AlignmentMaskType.ChaoticNeutral);

            var feature = f.Feature("ChannelSpirit", title, desc, Facts(harm, heal));
            Set(feature, "m_Icon", harm.Icon);
            return feature;
        }

        private static BlueprintFeature BuildTendril8(FactoryShim f, BlueprintCharacterClass character, BlueprintBuff ectoSubBuff)
        {
            var slam = f.Native<BlueprintItemWeapon>(Spiritualist0085Ids.SlamWeaponId);
            var requiresEcto = new AbilityCasterHasFacts { name = "Phantom0085BondedTendrils8RequiresBonded" };
            Set(requiresEcto, "m_Facts", new[] { Ref<BlueprintUnitFactReference>(ectoSubBuff) });

            var swiftAbility = f.Ability("BondedTendrils8SwiftAbility", "灵质触须：迅捷挥击",
                "8级时，处于灵质态联结显形下的唤魂师可以以一个迅捷动作，让寄宿在意识中的魅影伸出触须对近战触及范围内的一个敌人发动1次挥击（使用魅影的攻击加值与伤害）。",
                AbilityType.Supernatural, UnitCommand.CommandType.Swift, AbilityRange.Touch,
                requiresEcto,
                PsychicAssets.Run(new Phantom0085TendrilAttack
                {
                    name = "Phantom0085TendrilSwift",
                    SwingCount = 1,
                    Slam = Ref<BlueprintItemWeaponReference>(slam)
                }));
            swiftAbility.CanTargetFriends = false;
            swiftAbility.CanTargetEnemies = true;
            CotWPresentation0099.ApplyIconSpec(swiftAbility, "png:PhantomTendril");

            var standardAbility = f.Ability("BondedTendrils8StandardAbility", "灵质触须：双连挥击",
                "8级时，处于灵质态联结显形下的唤魂师可以以一个标准动作，让寄宿在意识中的魅影伸出触须对近战触及范围内的一个敌人连续发动2次挥击（使用魅影的攻击加值与伤害）。",
                AbilityType.Supernatural, UnitCommand.CommandType.Standard, AbilityRange.Touch,
                requiresEcto,
                PsychicAssets.Run(new Phantom0085TendrilAttack
                {
                    name = "Phantom0085TendrilStandard",
                    SwingCount = 2,
                    Slam = Ref<BlueprintItemWeaponReference>(slam)
                }));
            standardAbility.CanTargetFriends = false;
            standardAbility.CanTargetEnemies = true;
            CotWPresentation0099.ApplyIconSpec(standardAbility, "png:PhantomTendril");

            var feature = f.Feature("BondedTendrils8", "灵质触须攻击",
                "8级时，处于灵质态联结显形下的唤魂师体表滋生出一对灵质触须。她可以以一个迅捷动作让魅影发动1次挥击，或以一个标准动作让魅影发动2次挥击（均使用魅影的攻击加值与伤害）。",
                Facts(swiftAbility, standardAbility));
            CotWPresentation0099.ApplyIconSpec(feature, "png:PhantomTendril");
            return feature;
        }

        private static BlueprintFeature BuildTendril18(FactoryShim f, BlueprintBuff ectoSubBuff)
        {
            var rerollBuff = f.Buff("BondedTendrils18Reroll", "", "",
                new ModifyD20 { name = "Phantom0085TendrilReroll", Rule = RuleType.AttackRoll, RollsAmount = 1, TakeBest = true });
            SetEnum(rerollBuff, "m_Flags", "HiddenInUi");
            var feature = f.Feature("BondedTendrils18", "灵质触须横扫",
                "18级时，每当处于灵质态联结显形下的唤魂师执行一次整轮攻击后，寄宿在她意识中的魅影会自动对目标敌人（若该目标已死亡则改为魅影触及范围内最近的敌人）执行一次整轮攻击，且魅影的所有攻击检定投两次骰子取较高结果。",
                new Phantom0085NoOp { name = "Phantom0085Tendrils18Passive" });
            CotWPresentation0099.ApplyIconSpec(feature, "png:PhantomTendril");
            return feature;
        }

        internal static BlueprintFeature BuildSpiritualInterference(FactoryShim f, BlueprintCharacterClass character, BlueprintAbilityResource poolResource)
        {
            const string title = "魅影加护";
            const string desc = "每当唤魂师处于她灵质态显形的魅影的近战触及范围内时，她可以消耗1点玄奥池点数，在1分钟内获得AC的+2盾牌加值和豁免检定的+2环境加值（当灵质态显形的魅影处于擒抱、无助或昏迷状态时无法获得）。如果唤魂师处于她虚灵态显形的魅影30尺内且魅影未昏迷，她改为在对抗影响心灵效果的豁免检定上获得+2环境加值。\n先决条件：唤魂师5级。";
            var buff = f.Buff("SpiritualInterferenceEffect", title, desc,
                new Phantom0085InferenceBonus { name = "Phantom0085InferenceSelfBonus", Greater = false, ForMaster = true, Bonus = 2, ActiveSelfBuff = true });
            var ability = f.Ability("SpiritualInterferenceAbility", title, desc,
                AbilityType.Supernatural, UnitCommand.CommandType.Swift, AbilityRange.Personal,
                PsychicAssets.Run(Apply(buff, SafeDuration(DurationRate.Minutes, DiceType.Zero, 0, 1), "Phantom0085InterferenceApply")),
                Cost(poolResource, 1));
            ability.CanTargetSelf = true;
            var prereqLevel = new PrerequisiteClassLevel { name = "Phantom0085InterferenceLevel5", Level = 5 };
            Set(prereqLevel, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(character));
            var feature = f.Feature("SpiritualInference", title, desc, Facts(ability), prereqLevel);
            CotWPresentation0099.ApplyIconSpec(feature, "guid:" + TouchCalculateId);
            Set(buff, "m_Icon", feature.Icon);
            Set(ability, "m_Icon", feature.Icon);
            return feature;
        }

        internal static BlueprintFeature BuildGreaterSpiritualInterference(FactoryShim f, BlueprintCharacterClass character, BlueprintFeature baseInterference)
        {
            const string title = "高等魅影加护";
            const string desc = "每当盟友处于魅影的近战触及范围内时，只要显形的魅影处于灵质态（且未处于擒抱、无助或昏迷状态），每个盟友在AC上获得+2盾牌加值，在豁免检定上获得+2环境加值；对于唤魂师本人，这些加值提升至+4。当魅影以虚灵态显形且未昏迷时，处于魅影30尺内的盟友在对抗影响心灵效果的豁免检定上获得+2环境加值；对于唤魂师本人，此加值提升至+4。\n先决条件：唤魂师13级，魅影加护。";
            var inferenceBuffIcon = PsychicOriginalIcons.Load("GreaterSpiritualInference");
            var ownerBuff = f.Buff("GreaterSpiritualInferenceOwner", title, desc,
                new Phantom0085InferenceBonus { name = "Phantom0085InferenceOwnerBonus", Greater = true, ForMaster = true, Bonus = 4 });
            Set(ownerBuff, "m_Icon", inferenceBuffIcon);
            var allyBuff = f.Buff("GreaterSpiritualInferenceAlly", title, desc,
                new Phantom0085InferenceBonus { name = "Phantom0085InferenceAllyBonus", Greater = true, ForMaster = false, Bonus = 2 });
            Set(allyBuff, "m_Icon", inferenceBuffIcon);
            var aura = f.Add(new BlueprintAbilityAreaEffect
            {
                Shape = AreaEffectShape.Cylinder, Size = 45.Feet(), AffectEnemies = false,
                ComponentsArray = new BlueprintComponent[]
                {
                    AreaBuff(ownerBuff, "Phantom0085InferenceOwnerArea",
                        new Phantom0085InferenceCondition { name = "Phantom0085InferenceOwnerEligible", Greater = true, ForMaster = true }),
                    AreaBuff(allyBuff, "Phantom0085InferenceAllyArea",
                        new Phantom0085InferenceCondition { name = "Phantom0085InferenceAllyEligible", Greater = true, ForMaster = false })
                }
            }, "GreaterSpiritualInferenceArea", title, "");
            var host = AuraHost(f, "GreaterSpiritualInference", title, desc, aura);
            var spawn = new AuraFeatureComponent { name = "Phantom0085InferenceHostGreater" };
            Set(spawn, "m_Buff", Ref<BlueprintBuffReference>(host));
            var petFeature = f.Feature("GreaterSpiritualInferencePet", title, desc, spawn);
            var prereqLevel = new PrerequisiteClassLevel { name = "Phantom0085GreaterInterferenceLevel13", Level = 13 };
            Set(prereqLevel, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(character));
            var prereqBase = new PrerequisiteFeature { name = "Phantom0085GreaterInterferenceBase" };
            Set(prereqBase, "m_Feature", Ref<BlueprintFeatureReference>(baseInterference));
            var feature = f.Feature("GreaterSpiritualInference", title, desc,
                new Phantom0085BoundGrant { name = "Phantom0085GrantGreaterInference", Feature = Ref<BlueprintFeatureReference>(petFeature) },
                prereqLevel, prereqBase);
            return feature;
        }

        internal static BlueprintFeature BuildSpiritSpell(FactoryShim f, BlueprintCharacterClass character)
        {
            const string title = "心想异能";
            const string desc = "唤魂师能够通过消耗2点玄奥池点数，以类法术能力施放与她魅影的情感羁绊对应的法术。选择此玄奥技艺后，唤魂师在1级、7级、9级和16级时自动解锁对应阶位的类法术能力（次级/初等/高等/超凡）。";
            var feature = f.Feature("SpiritSpell", title, desc,
                new Phantom0085SpiritSpellGrant
                {
                    name = "Phantom0085SpiritSpellGrant",
                    CharacterClass = Ref<BlueprintCharacterClassReference>(character)
                });
            Set(feature, "m_Icon", Get(f.Native<BlueprintFeature>(DetectMagicId), "m_Icon"));
            return feature;
        }

        internal static BlueprintFeature BuildBanefulManifestation(FactoryShim f)
        {
            const string title = "祸害显形";
            const string desc = "当唤魂师使用她的虚灵态联结显形时，她的徒手打击和近战武器攻击被视为具有“破敌”附魔。唤魂师必须为此能力选择不死生物或异界生物。如果她选择异界生物，则必须指定一个亚种阵营（混乱/邪恶/善良/守序/中立）。此项玄奥技艺可以多次选取；每次选取针对不同的生物类型或亚种赋予破敌能力。";
            var icon = Get(f.Native<BlueprintBuff>(GhostFxId), "m_Icon");

            var specs = new[]
            {
                (Token: "BanefulUndead", Name: "祸害显形：不死生物", Desc: "虚灵态联结显形期间，近战武器与徒手打击对不死生物视作具有破敌（+2增强加值与+2d6力场伤害）。", EnchantId: BaneUndeadId),
                (Token: "BanefulOutsiderChaotic", Name: "祸害显形：混乱异界生物", Desc: "虚灵态联结显形期间，近战武器与徒手打击对混乱异界生物视作具有破敌（+2增强加值与+2d6力场伤害）。", EnchantId: BaneOutsiderChaoticId),
                (Token: "BanefulOutsiderEvil", Name: "祸害显形：邪恶异界生物", Desc: "虚灵态联结显形期间，近战武器与徒手打击对邪恶异界生物视作具有破敌（+2增强加值与+2d6力场伤害）。", EnchantId: BaneOutsiderEvilId),
                (Token: "BanefulOutsiderGood", Name: "祸害显形：善良异界生物", Desc: "虚灵态联结显形期间，近战武器与徒手打击对善良异界生物视作具有破敌（+2增强加值与+2d6力场伤害）。", EnchantId: BaneOutsiderGoodId),
                (Token: "BanefulOutsiderLawful", Name: "祸害显形：守序异界生物", Desc: "虚灵态联结显形期间，近战武器与徒手打击对守序异界生物视作具有破敌（+2增强加值与+2d6力场伤害）。", EnchantId: BaneOutsiderLawfulId),
                (Token: "BanefulOutsiderNeutral", Name: "祸害显形：中立异界生物", Desc: "虚灵态联结显形期间，近战武器与徒手打击对中立异界生物视作具有破敌（+2增强加值与+2d6力场伤害）。", EnchantId: BaneOutsiderNeutralId),
            };

            var options = new List<BlueprintFeature>(specs.Length);
            foreach (var s in specs)
            {
                var baneEnchant = f.Native<BlueprintWeaponEnchantment>(s.EnchantId);
                var comp = new Phantom0085BanefulManifestation
                {
                    name = "Phantom0085" + s.Token,
                    Enchantment = Ref<BlueprintItemEnchantmentReference>(baneEnchant)
                };
                var opt = f.Feature(s.Token, s.Name, s.Desc, comp);
                opt.IsClassFeature = true;
                opt.ComponentsArray = opt.ComponentsArray.Concat(new BlueprintComponent[]
                {
                    NoFeature(opt, "Phantom0085NoDup" + s.Token)
                }).ToArray();
                Set(opt, "m_Icon", icon);
                options.Add(opt);
            }

            var selection = f.Add(new BlueprintFeatureSelection
            {
                Ranks = 6,
                IsClassFeature = true,
                IgnorePrerequisites = false
            }, "BanefulManifestation", title, desc);
            var refs = options.Select(Ref<BlueprintFeatureReference>).ToArray();
            Set(selection, "m_Features", refs);
            Set(selection, "m_AllFeatures", refs);
            Set(selection, "m_Icon", icon);
            return selection;
        }

        internal static BlueprintFeature BuildGrimReaper(FactoryShim f)
        {
            const string title = "死神";
            const string desc = "唤魂师将她挥舞的任何镰刀或巨镰视为比实际尺寸大一级以决定其伤害骰。此外，唤魂师将她挥舞的任何镰刀或巨镰的重击威胁范围增加1；此效果会在使武器重击威胁范围翻倍的效果生效后使用。";
            var feature = f.Feature("GrimReaper", title, desc,
                new WeaponSizeChange { name = "Phantom0085GrimReaperSickleSize", CheckWeaponCategory = true, Category = WeaponCategory.Sickle, SizeCategoryChange = 1 },
                new WeaponSizeChange { name = "Phantom0085GrimReaperScytheSize", CheckWeaponCategory = true, Category = WeaponCategory.Scythe, SizeCategoryChange = 1 },
                new Phantom0085GrimReaperCrit { name = "Phantom0085GrimReaperCrit" });
            feature.IsClassFeature = true;
            Set(feature, "m_Icon", Get(f.Native<BlueprintFeature>(ScytheProficiencyId), "m_Icon"));
            return feature;
        }

        internal static BlueprintFeature BuildPhantomFeat(FactoryShim f)
        {
            const string title = "魅影专长";
            const string desc = "唤魂师的魅影获得一个奖励专长。此项玄奥技艺可以多次选取；每次选取获得一个不同的专长。";
            var basic = f.Native<BlueprintFeatureSelection>(BasicFeatsId);
            var icon = Get(basic, "m_Icon");
            var pool = ((BlueprintFeatureReference[])Get(basic, "m_AllFeatures") ?? Array.Empty<BlueprintFeatureReference>()).ToArray();

            var petSelection = f.Add(new BlueprintFeatureSelection
            {
                Ranks = 6,
                IsClassFeature = true,
                Group = FeatureGroup.Feat,
                IgnorePrerequisites = false
            }, "PhantomBonusFeatSelection", "魅影奖励专长", "魅影从可选专长列表中获得一个奖励专长（必须满足先决条件）。");
            Set(petSelection, "m_Features", pool);
            Set(petSelection, "m_AllFeatures", pool);
            Set(petSelection, "m_Icon", icon);

            var masterFeature = f.Feature("PhantomFeat", title, desc,
                new Phantom0085NoOp { name = "Phantom0085PhantomFeatMarker" });
            masterFeature.Ranks = 6;
            masterFeature.IsClassFeature = true;
            Set(masterFeature, "m_Icon", icon);
            return masterFeature;
        }

        internal static BlueprintFeature BuildPossessObject(FactoryShim f, BlueprintCharacterClass character)
        {
            const string title = "附身物体";
            const string desc = "唤魂师可以让她的魅影附身她正在持握的物体。如果所选物体不是人造武器（或主手为空），则生成一把合适的单手临时武器发挥作用，且不承受临时武器惩罚。附身持续期间，武器获得+1增强加值（8级+2，13级+3，18级+4）；8级和18级时伤害骰各视为大一级；13级时同时获得“感心之刃”法术的好处（幽冥与自选恶毒/锐利/残暴/觅心/威胁之一）。\n先决条件：唤魂师3级。";

            var clubDonor = f.Native<BlueprintItemWeapon>(StandardClubId);
            var club = CopyBlueprint(clubDonor);
            club.AssetGuid = Id("PossessedImprovisedClub");
            club.name = Spiritualist0085Ids.AssetPrefix + "PossessedImprovisedClub";
            Set(club, "m_DisplayNameText", Text("PossessedImprovisedClub", "name", "附身物体（临时武器）"));
            Set(club, "m_DescriptionText", Text("PossessedImprovisedClub", "description", desc));
            Set(club, "m_Cost", 0);
            Set(club, "m_Weight", 0f);
            Set(club, "m_IsNotable", false);
            f.Register(club, "PossessedImprovisedClub");

            var anchorDonor = f.Native<BlueprintWeaponEnchantment>(EnchantmentAnchorDonorId);
            var anchor = CopyBlueprint(anchorDonor);
            anchor.AssetGuid = Id("PossessObjectAnchorEnchantment");
            anchor.name = Spiritualist0085Ids.AssetPrefix + "PossessObjectAnchorEnchantment";
            anchor.ComponentsArray = Array.Empty<BlueprintComponent>();
            Set(anchor, "m_EnchantmentCost", 0);
            Set(anchor, "m_EnchantName", new Kingmaker.Localization.LocalizedString());
            Set(anchor, "m_Description", new Kingmaker.Localization.LocalizedString());
            anchor.WeaponFxPrefab = new Kingmaker.ResourceLinks.PrefabLink();
            Set(anchor, "m_HiddenInUI", true);
            Set(anchor, "m_Prefix", new Kingmaker.Localization.LocalizedString());
            Set(anchor, "m_Suffix", new Kingmaker.Localization.LocalizedString());
            f.Register(anchor, "PossessObjectAnchorEnchantment");

            var menacingFeature = f.Feature("PossessObjectMenacingFeature", "威胁",
                "当你与正在夹击某名敌人的盟友相邻时，这些夹击该敌人的盟友对其发动的攻击检定获得+2加值。",
                new PsychicMenacing { name = "Phantom0085PossessMenacing" });
            menacingFeature.HideInUI = true;
            menacingFeature.HideInCharacterSheetAndLevelUp = true;
            var menacingEquip = new AddUnitFeatureEquipment { name = "Phantom0085PossessMenacingEquip" };
            Set(menacingEquip, "m_Feature", Ref<BlueprintFeatureReference>(menacingFeature));
            var menacingDonor = f.Native<BlueprintWeaponEnchantment>(MenacingEnchantmentDonorId);
            var menacingEnchant = CopyBlueprint(menacingDonor);
            menacingEnchant.AssetGuid = Id("PossessObjectMenacingEnchantment");
            menacingEnchant.name = Spiritualist0085Ids.AssetPrefix + "PossessObjectMenacingEnchantment";
            menacingEnchant.ComponentsArray = new BlueprintComponent[] { menacingEquip };
            Set(menacingEnchant, "m_EnchantmentCost", 0);
            Set(menacingEnchant, "m_EnchantName", Text("PossessObjectMenacingEnchantment", "name", "威胁"));
            Set(menacingEnchant, "m_Description", Text("PossessObjectMenacingEnchantment", "description", "威胁"));
            Set(menacingEnchant, "m_Prefix", Text("PossessObjectMenacingEnchantment", "prefix", "威胁"));
            Set(menacingEnchant, "m_Suffix", Text("PossessObjectMenacingEnchantment", "suffix", ""));
            f.Register(menacingEnchant, "PossessObjectMenacingEnchantment");

            var enhancements = new[]
            {
                f.Native<BlueprintWeaponEnchantment>("d42fc23b92c640846ac137dc26e000d4"),
                f.Native<BlueprintWeaponEnchantment>("eb2faccc4c9487d43b3575d7e77ff3f5"),
                f.Native<BlueprintWeaponEnchantment>("80bb8a737579e35498177e1e3c75899b"),
                f.Native<BlueprintWeaponEnchantment>("783d7d496da6ac44f9511011fc5f1979")
            };
            var ghostTouch = f.Native<BlueprintWeaponEnchantment>(GhostTouchEnchantmentId);
            var styleEnchants = new[]
            {
                f.Native<BlueprintWeaponEnchantment>(ViciousEnchantmentId),
                f.Native<BlueprintWeaponEnchantment>(KeenEnchantmentId),
                f.Native<BlueprintWeaponEnchantment>(CruelEnchantmentId),
                f.Native<BlueprintWeaponEnchantment>(HeartseekerEnchantmentId),
                menacingEnchant
            };
            var styleLabels = new[] { "Vicious", "Keen", "Cruel", "Heartseeker", "Menacing" };
            var styleCn = new[] { "恶毒", "锐利", "残暴", "觅心", "威胁" };
            var styleIcons = new[]
            {
                PsychicOriginalIcons.Load("HWVicious"),
                PsychicOriginalIcons.Load("SpiritualWeapon"),
                PsychicOriginalIcons.Load("HWCruel"),
                PsychicOriginalIcons.Load("SpiritualWeapon"),
                PsychicOriginalIcons.Load("HWMenacing")
            };
            var styleBuffs = new BlueprintBuff[styleLabels.Length];
            var styleToggles = new BlueprintActivatableAbility[styleLabels.Length];
            for (int i = 0; i < styleLabels.Length; i++)
            {
                var styleBuff = f.Buff("PossessObjectStyle" + styleLabels[i] + "Buff",
                    "附身物体（感心之刃：" + styleCn[i] + "）",
                    "13级时，附身物体期间武器额外获得幽冥与“" + styleCn[i] + "”属性。",
                    new Phantom0085PossessStyleBuff { name = "Phantom0085PossessStyle" + styleLabels[i] });
                SetEnum(styleBuff, "m_Flags", "HiddenInUi");
                Set(styleBuff, "m_Icon", styleIcons[i]);
                styleBuffs[i] = styleBuff;

                var styleToggle = f.Add(new BlueprintActivatableAbility
                {
                    ActivationType = AbilityActivationType.Immediately,
                    DeactivateImmediately = true,
                    Group = ActivatableAbilityGroup.None,
                    DoNotTurnOffOnRest = true,
                    DeactivateIfCombatEnded = false,
                    IsOnByDefault = i == 1,
                    HiddenInUI = true,
                    ActionBarAutoFillIgnored = true
                }, "PossessObjectStyle" + styleLabels[i] + "Toggle",
                    "感心之刃偏好：" + styleCn[i],
                    "选择13级附身物体附加的感心之刃属性为“" + styleCn[i] + "”（与幽冥共存）。");
                Set(styleToggle, "m_ActivateWithUnitCommand", UnitCommand.CommandType.Free);
                Set(styleToggle, "m_Buff", Ref<BlueprintBuffReference>(styleBuff));
                Set(styleToggle, "m_Icon", styleIcons[i]);
                styleToggles[i] = styleToggle;
            }
            var allStyleRefs = styleBuffs.Select(Ref<BlueprintBuffReference>).ToArray();
            foreach (var sb in styleBuffs)
                sb.GetComponent<Phantom0085PossessStyleBuff>().Siblings = allStyleRefs;

            var styleGrant13 = f.Feature("PossessObjectSpiritBoundBlade", "附身物体：感心之刃",
                "13级时，附身物体期间武器获得幽冥与自选感心之刃属性（恶毒/锐利/残暴/觅心/威胁）。",
                Facts(styleToggles));
            styleGrant13.HideInUI = true;
            styleGrant13.HideInCharacterSheetAndLevelUp = true;

            var mainIcon = PsychicOriginalIcons.Load("SpiritualWeapon")
                ?? Get(f.Native<BlueprintFeature>(DetectMagicId), "m_Icon");
            var possessComp = new Phantom0085PossessObject
            {
                name = "Phantom0085PossessObject",
                CharacterClass = Ref<BlueprintCharacterClassReference>(character),
                ImprovisedClub = Ref<BlueprintItemWeaponReference>(club),
                Anchor = Ref<BlueprintItemEnchantmentReference>(anchor),
                Enhancements = enhancements.Select(Ref<BlueprintItemEnchantmentReference>).ToArray(),
                GhostTouch = Ref<BlueprintItemEnchantmentReference>(ghostTouch),
                StyleEnchantments = styleEnchants.Select(Ref<BlueprintItemEnchantmentReference>).ToArray(),
                StyleBuffs = allStyleRefs
            };
            var buff = f.Buff("PossessObjectBuff", title, desc, possessComp);
            Set(buff, "m_Icon", mainIcon);

            var variants = new ActivatableAbilityVariants { name = "Phantom0085PossessObjectVariants" };
            Set(variants, "m_Variants", styleToggles.Select(Ref<BlueprintActivatableAbilityReference>).ToArray());
            var toggle = f.Add(new BlueprintActivatableAbility
            {
                ActivationType = AbilityActivationType.Immediately,
                DeactivateImmediately = true,
                DoNotTurnOffOnRest = true,
                DeactivateIfOwnerDisabled = true,
                Group = ActivatableAbilityGroup.None,
                ComponentsArray = new BlueprintComponent[]
                {
                    new Phantom0085PossessObjectRestriction { name = "Phantom0085PossessObjectRestriction" },
                    variants
                }
            }, "PossessObjectToggle", title, desc);
            Set(toggle, "m_ActivateWithUnitCommand", UnitCommand.CommandType.Free);
            Set(toggle, "m_Buff", Ref<BlueprintBuffReference>(buff));
            Set(toggle, "m_Icon", mainIcon);

            var prereq3 = new PrerequisiteClassLevel { name = "Phantom0085PossessObjectLevel3", Level = 3 };
            Set(prereq3, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(character));
            var feature = f.Feature("PossessObject", title, desc,
                Facts(toggle),
                ClassLevelGrant(character, 13, styleGrant13, "Phantom0085PossessStyle13Grant"),
                prereq3);
            feature.IsClassFeature = true;
            Set(feature, "m_Icon", mainIcon);
            return feature;
        }

        internal static BlueprintFeature BuildSizeIncrease(FactoryShim f, BlueprintCharacterClass character)
        {
            const string title = "体型增大";
            const string desc = "唤魂师的魅影体型增大到下一级（从小型或中型变为大型）。力量获得+8加值，体质获得+4加值，天生护甲获得+2加值，并拥有10尺触及范围，敏捷受到-2减值（以及对应的体型AC/攻击/CMB/CMD/隐匿调整）。\n先决条件：唤魂师9级。";
            var icon = Get(f.Native<BlueprintBuff>(EnlargePersonBuffId), "m_Icon");

            var petFeature = f.Feature("PhantomSizeIncreasePet", title, desc,
                new ChangeUnitSize { name = "Phantom0085SizeIncreaseDelta", SizeDelta = 1 },
                new AddStatBonus { name = "Phantom0085SizeIncreaseStr", Stat = StatType.Strength, Descriptor = ModifierDescriptor.UntypedStackable, Value = 8 },
                new AddStatBonus { name = "Phantom0085SizeIncreaseDex", Stat = StatType.Dexterity, Descriptor = ModifierDescriptor.UntypedStackable, Value = -2 },
                new AddStatBonus { name = "Phantom0085SizeIncreaseCon", Stat = StatType.Constitution, Descriptor = ModifierDescriptor.UntypedStackable, Value = 4 },
                new AddStatBonus { name = "Phantom0085SizeIncreaseNA", Stat = StatType.AC, Descriptor = ModifierDescriptor.NaturalArmor, Value = 2 });
            petFeature.IsClassFeature = true;
            Set(petFeature, "m_Icon", icon);

            var prereq9 = new PrerequisiteClassLevel { name = "Phantom0085SizeIncreaseLevel9", Level = 9 };
            Set(prereq9, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(character));
            var feature = f.Feature("SizeIncrease", title, desc,
                new Phantom0085BoundGrant { name = "Phantom0085GrantSizeIncrease", Feature = Ref<BlueprintFeatureReference>(petFeature) },
                prereq9);
            feature.IsClassFeature = true;
            Set(feature, "m_Icon", icon);
            return feature;
        }

        internal static BlueprintFeature BuildWeaponOfAfterlife(FactoryShim f)
        {
            const string title = "来世武器";
            const string desc = "唤魂师的魅影可以使用武器，并擅长所有简易武器。随着唤魂师等级提升，魅影升级时可以从专长中选择擅长军用武器和擅长异种武器。";
            var simpleProf = f.Native<BlueprintFeature>("e70ecf1ed95ca2f40b754f1adb22bbdd");
            var icon = Get(f.Native<BlueprintFeature>(MartialWeaponProficiencyId), "m_Icon");

            var petFeature = f.Feature("PhantomWeaponOfAfterlifePet", title, desc,
                Facts(simpleProf));
            petFeature.IsClassFeature = true;
            Set(petFeature, "m_Icon", icon);

            var feature = GrantToPet(f, "WeaponOfAfterlife", petFeature);
            feature.IsClassFeature = true;
            Set(feature, "m_Icon", icon);
            return feature;
        }

        private static bool HasField(object obj, string field) =>
            obj != null && CachedField(obj.GetType(), field) != null;

        private static bool ShouldCloneSubBlueprint(SimpleBlueprint bp) =>
            bp is BlueprintAbility
            || bp is BlueprintActivatableAbility
            || bp is BlueprintBuff
            || bp is BlueprintAbilityAreaEffect
            || bp is BlueprintAbilityResource
            || bp is BlueprintUnitProperty;

        private static T CloneReboundBlueprint<T>(FactoryShim f, T donor, string tokenPrefix,
            BlueprintCharacterClass sourceClass, BlueprintCharacterClass targetClass,
            BlueprintAbilityResource sourceResource, BlueprintAbilityResource targetResource,
            Dictionary<BlueprintGuid, BlueprintScriptableObject> clones) where T : BlueprintScriptableObject
        {
            if (donor == null) return null;
            if (clones.TryGetValue(donor.AssetGuid, out var existing)) return existing as T;

            var clone = CopyBlueprint(donor);
            var token = tokenPrefix + "_" + donor.AssetGuid.ToString().Replace("-", "");
            clone.AssetGuid = Id(token);
            clone.name = Spiritualist0085Ids.AssetPrefix + token;
            f.Register(clone, token);
            clones[donor.AssetGuid] = clone;

            if (clone is BlueprintAbility ability && HasField(ability, "m_Parent"))
            {
                var parentRef = Get(ability, "m_Parent") as BlueprintAbilityReference;
                var parentDonor = parentRef?.Get();
                if (parentDonor != null && clones.TryGetValue(parentDonor.AssetGuid, out var clonedParent))
                    Set(ability, "m_Parent", Ref<BlueprintAbilityReference>(clonedParent));
                else
                    Set(ability, "m_Parent", null);
            }

            if (clone is BlueprintAbilityResource res)
            {
                var maxAmount = Get(res, "m_MaxAmount");
                if (maxAmount != null && sourceClass != null && targetClass != null)
                {
                    foreach (var clsField in new[] { "m_Class", "m_ClassDiv" })
                    {
                        if (!HasField(maxAmount, clsField)) continue;
                        var arr = Get(maxAmount, clsField) as BlueprintCharacterClassReference[];
                        if (arr != null && arr.Any(r => r != null && r.Guid == sourceClass.AssetGuid))
                            Set(maxAmount, clsField, arr.Select(r => r != null && r.Guid == sourceClass.AssetGuid
                                ? Ref<BlueprintCharacterClassReference>(targetClass)
                                : r).ToArray());
                    }
                }
            }

            var seen = new HashSet<object>(IdentityComparer);
            WalkGraph(clone.ComponentsArray, seen, obj =>
            {
                if (obj is Prerequisite) return;

                var type = obj.GetType();
                var typeName = type.Name;

                if (obj is ContextRankConfig rank && sourceClass != null && targetClass != null && HasField(rank, "m_Class"))
                {
                    var arr = Get(rank, "m_Class") as BlueprintCharacterClassReference[];
                    if (arr != null && arr.Any(r => r != null && r.Guid == sourceClass.AssetGuid))
                        Set(rank, "m_Class", arr.Select(r => r != null && r.Guid == sourceClass.AssetGuid
                            ? Ref<BlueprintCharacterClassReference>(targetClass)
                            : r).ToArray());
                }
                else if (obj is ContextCalculateAbilityParamsBasedOnClass calc && sourceClass != null && targetClass != null)
                {
                    var clsRef = HasField(calc, "m_CharacterClass") ? Get(calc, "m_CharacterClass") as BlueprintCharacterClassReference : null;
                    if (clsRef != null && clsRef.Guid == sourceClass.AssetGuid)
                    {
                        Set(calc, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(targetClass));
                        if (HasField(calc, "StatType")) Set(calc, "StatType", StatType.Wisdom);
                    }
                }
                else if (obj is ClassLevelGetter clg && sourceClass != null && targetClass != null && HasField(clg, "m_Class"))
                {
                    var clsRef = Get(clg, "m_Class") as BlueprintCharacterClassReference;
                    if (clsRef != null && clsRef.Guid == sourceClass.AssetGuid)
                        Set(clg, "m_Class", Ref<BlueprintCharacterClassReference>(targetClass));
                }
                else if (obj is AddFeatureOnClassLevel afocl && sourceClass != null && targetClass != null && HasField(afocl, "m_Class"))
                {
                    var clsRef = Get(afocl, "m_Class") as BlueprintCharacterClassReference;
                    if (clsRef != null && clsRef.Guid == sourceClass.AssetGuid)
                        Set(afocl, "m_Class", Ref<BlueprintCharacterClassReference>(targetClass));
                }
                else if ((typeName == "AbilityResourceLogic" || typeName == "ActivatableAbilityResourceLogic")
                    && HasField(obj, "m_RequiredResource"))
                {
                    var resRef = Get(obj, "m_RequiredResource") as BlueprintAbilityResourceReference;
                    var resDonor = resRef?.Get();
                    if (resDonor != null)
                    {
                        if (sourceResource != null && targetResource != null && resDonor.AssetGuid == sourceResource.AssetGuid)
                        {
                            Set(obj, "m_RequiredResource", Ref<BlueprintAbilityResourceReference>(targetResource));
                        }
                        else
                        {
                            var clonedRes = CloneReboundBlueprint(f, resDonor, tokenPrefix, sourceClass, targetClass, sourceResource, targetResource, clones);
                            if (clonedRes != null)
                                Set(obj, "m_RequiredResource", Ref<BlueprintAbilityResourceReference>(clonedRes));
                        }
                    }
                }
                else if (typeName == "AddAbilityResources" && HasField(obj, "m_Resource"))
                {
                    var resRef = Get(obj, "m_Resource") as BlueprintAbilityResourceReference;
                    var resDonor = resRef?.Get();
                    if (resDonor != null)
                    {
                        if (sourceResource != null && targetResource != null && resDonor.AssetGuid == sourceResource.AssetGuid)
                        {
                            Set(obj, "m_Resource", Ref<BlueprintAbilityResourceReference>(targetResource));
                        }
                        else
                        {
                            var clonedRes = CloneReboundBlueprint(f, resDonor, tokenPrefix, sourceClass, targetClass, sourceResource, targetResource, clones);
                            if (clonedRes != null)
                                Set(obj, "m_Resource", Ref<BlueprintAbilityResourceReference>(clonedRes));
                        }
                    }
                }

                for (var t = type; t != null && t != typeof(object) && t != typeof(BlueprintComponent) && t != typeof(Element); t = t.BaseType)
                {
                    foreach (var fi in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        if (fi.IsStatic) continue;
                        var val = fi.GetValue(obj);
                        if (val is BlueprintReferenceBase singleRef)
                        {
                            var target = ResourcesLibrary.TryGetBlueprint<BlueprintScriptableObject>(singleRef.Guid);
                            if (ShouldCloneSubBlueprint(target))
                            {
                                var subClone = CloneReboundBlueprint(f, target, tokenPrefix, sourceClass, targetClass, sourceResource, targetResource, clones);
                                if (subClone != null)
                                    fi.SetValue(obj, ConvertReference(fi.FieldType, subClone) ?? singleRef);
                            }
                        }
                        else if (val is Array arr && arr.GetType().GetElementType() is Type elemType && typeof(BlueprintReferenceBase).IsAssignableFrom(elemType))
                        {
                            for (int i = 0; i < arr.Length; i++)
                            {
                                if (arr.GetValue(i) is BlueprintReferenceBase elemRef)
                                {
                                    var target = ResourcesLibrary.TryGetBlueprint<BlueprintScriptableObject>(elemRef.Guid);
                                    if (ShouldCloneSubBlueprint(target))
                                    {
                                        var subClone = CloneReboundBlueprint(f, target, tokenPrefix, sourceClass, targetClass, sourceResource, targetResource, clones);
                                        if (subClone != null)
                                        {
                                            var converted = ConvertReference(elemType, subClone);
                                            if (converted != null) arr.SetValue(converted, i);
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            });

            if (HasField(clone, "m_AllElements"))
            {
                var elements = SpellBatch01447.Elements(clone.ComponentsArray, new HashSet<object>(IdentityComparer)).ToList();
                Set(clone, "m_AllElements", elements);
            }
            if (clone is BlueprintAbility ab) SpellBatch01447.ResetAbilityCaches(ab);
            PsychicRepairComponents.UniqueNames(clone);
            return clone;
        }

        private static void WalkGraph(object value, HashSet<object> seen, Action<object> visit)
        {
            if (value == null || value is string || value is Type || value is Delegate ||
                value.GetType().IsValueType || value is SimpleBlueprint ||
                value is BlueprintReferenceBase || value is UnityEngine.Object) return;
            if (value is Prerequisite) return;
            if (!seen.Add(value)) return;
            visit(value);
            if (value is System.Collections.IEnumerable items)
            {
                foreach (var item in items) WalkGraph(item, seen, visit);
                return;
            }
            for (var t = value.GetType(); t != null && t != typeof(object) &&
                 t != typeof(BlueprintComponent) && t != typeof(Element); t = t.BaseType)
                foreach (var fi in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (!fi.IsStatic) WalkGraph(fi.GetValue(value), seen, visit);
        }

        private static object ConvertReference(Type refType, SimpleBlueprint target)
        {
            if (refType == null || target == null) return null;
            var instance = Activator.CreateInstance(refType) as BlueprintReferenceBase;
            if (instance == null) return null;
            instance.ReadGuidFromJson(target.AssetGuid.ToString());
            return instance;
        }

        internal static BlueprintFeatureSelection BuildShamanHex(FactoryShim f, BlueprintCharacterClass character)
        {
            const string title = "萨满巫术";
            const string desc = "唤魂师在所有方面被视为萨满以获得并使用一项萨满巫术（但不包括精魄巫术，且所有效果以唤魂师等级和感知调整值计算）。此项玄奥技艺可以多次选取；每次选取获得一项新的萨满巫术。";
            var shamanClass = f.Native<BlueprintCharacterClass>(ShamanClassId);
            var hexSelection = f.Native<BlueprintFeatureSelection>(ShamanHexSelectionId);
            var icon = Get(hexSelection, "m_Icon");
            var clones = new Dictionary<BlueprintGuid, BlueprintScriptableObject>();
            var options = new List<BlueprintFeature>();

            var allNative = (BlueprintFeatureReference[])Get(hexSelection, "m_AllFeatures") ?? Array.Empty<BlueprintFeatureReference>();
            foreach (var r in allNative)
            {
                var donor = r?.Get();
                if (donor == null) continue;
                // 仅保留通用萨满巫术（无 PrerequisiteFeature 精魄前置限制）
                if ((donor.ComponentsArray ?? Array.Empty<BlueprintComponent>()).Any(c => c is PrerequisiteFeature))
                    continue;

                BlueprintFeature clonedHex;
                if (donor is BlueprintFeatureSelection donorSel)
                {
                    var selClone = CopyBlueprint(donorSel);
                    var token = "ShamanHex_" + donorSel.AssetGuid.ToString().Replace("-", "");
                    selClone.AssetGuid = Id(token);
                    selClone.name = Spiritualist0085Ids.AssetPrefix + token;
                    selClone.Ranks = 1;
                    f.Register(selClone, token);
                    clones[donorSel.AssetGuid] = selClone;
                    clonedHex = selClone;
                }
                else
                {
                    clonedHex = CloneReboundBlueprint(f, donor, "ShamanHex", shamanClass, character, null, null, clones);
                }

                if (clonedHex == null) continue;
                if (!(clonedHex.ComponentsArray ?? Array.Empty<BlueprintComponent>()).OfType<PrerequisiteNoFeature>()
                    .Any(p => ((BlueprintFeatureReference)Get(p, "m_Feature"))?.Guid == clonedHex.AssetGuid))
                {
                    clonedHex.ComponentsArray = (clonedHex.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                        .Concat(new BlueprintComponent[] { NoFeature(clonedHex, "Phantom0085NoDup" + clonedHex.name) })
                        .ToArray();
                }
                options.Add(clonedHex);
            }

            var selection = f.Add(new BlueprintFeatureSelection
            {
                Ranks = 6,
                IsClassFeature = true,
                IgnorePrerequisites = false
            }, "MetaphysicalShamanHex", title, desc);
            var refs = options.Select(Ref<BlueprintFeatureReference>).ToArray();
            Set(selection, "m_Features", refs);
            Set(selection, "m_AllFeatures", refs);
            Set(selection, "m_Icon", icon);
            return selection;
        }

        internal static BlueprintFeatureSelection BuildMetaphysicalFamiliar(FactoryShim f)
        {
            const string title = "魔宠";
            const string desc = "唤魂师获得一个魔宠，视为法师的奥法连结职业特性，并以她的唤魂师等级作为法师等级。";
            var donor = f.Native<BlueprintFeatureSelection>(WitchFamiliarSelectionId);
            var icon = Get(donor, "m_Icon");
            var pool = ((BlueprintFeatureReference[])Get(donor, "m_AllFeatures") ?? Array.Empty<BlueprintFeatureReference>()).ToArray();

            var selection = f.Add(new BlueprintFeatureSelection
            {
                Ranks = 1,
                IsClassFeature = true,
                IgnorePrerequisites = false
            }, "MetaphysicalFamiliar", title, desc);
            Set(selection, "m_Features", pool);
            Set(selection, "m_AllFeatures", pool);
            Set(selection, "m_Icon", icon);
            selection.ComponentsArray = new BlueprintComponent[]
            {
                NoFeature(selection, "Phantom0085NoDupFamiliar")
            };
            return selection;
        }

        internal static BlueprintFeatureSelection BuildDivineBlessing(FactoryShim f, BlueprintCharacterClass character,
            BlueprintAbilityResource poolResource, out BlueprintFeature improvedDivineBlessing)
        {
            const string title = "神圣祝福";
            const string desc = "唤魂师必须信仰一位神祇，且自身阵营在所信仰神祇阵营的一阶以内。她可以选择一个属于其信仰神祇的领域祝福（如同战斗祭司职业特性），并以唤魂师等级作为战斗祭司等级、感知调整值决定法术效果与豁免DC。使用次级祝福能力需消耗1点玄奥池点数。\n先决条件：信仰神祇（非无神论）。";
            const string improvedTitle = "高等神圣祝福";
            const string improvedDesc = "唤魂师解锁她通过“神圣祝福”所选领域的高等祝福能力，并以唤魂师等级作为战斗祭司等级、感知调整值决定法术效果与豁免DC。使用高等祝福能力需消耗2点玄奥池点数。\n先决条件：唤魂师10级，神圣祝福。";

            var warpriestClass = f.Native<BlueprintCharacterClass>(WarpriestClassId);
            var blessingSelection = f.Native<BlueprintFeatureSelection>(BlessingSelectionId);
            var blessingResource = f.Native<BlueprintAbilityResource>(BlessingResourceId);
            var atheism = f.Native<BlueprintFeature>(AtheismFeatureId);
            var icon = Get(blessingSelection, "m_Icon");

            var clones = new Dictionary<BlueprintGuid, BlueprintScriptableObject>();
            var minorOptions = new List<BlueprintFeature>();
            var improvedGrants = new List<BlueprintComponent>();

            var allNative = (BlueprintFeatureReference[])Get(blessingSelection, "m_AllFeatures") ?? Array.Empty<BlueprintFeatureReference>();
            foreach (var r in allNative)
            {
                var donor = r?.Get();
                if (donor == null) continue;

                // 提取原生 AddFeatureOnClassLevel 中的高等祝福特性，并从次级祝福中移除自动10级解锁
                var majorDonorRef = (donor.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                    .OfType<AddFeatureOnClassLevel>()
                    .Select(c => Get(c, "m_Feature") as BlueprintFeatureReference)
                    .FirstOrDefault(mr => mr?.Get() != null);
                var majorDonor = majorDonorRef?.Get();

                var minorClone = CloneReboundBlueprint(f, donor, "DivineBlessingMinor", warpriestClass, character, blessingResource, poolResource, clones);
                if (minorClone == null) continue;
                minorClone.ComponentsArray = (minorClone.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                    .Where(c => !(c is AddFeatureOnClassLevel))
                    .Concat(new BlueprintComponent[] { NoFeature(minorClone, "Phantom0085NoDup" + minorClone.name) })
                    .ToArray();
                minorOptions.Add(minorClone);

                if (majorDonor != null)
                {
                    var majorClone = CloneReboundBlueprint(f, majorDonor, "DivineBlessingMajor", warpriestClass, character, blessingResource, poolResource, clones);
                    if (majorClone != null)
                    {
                        var grantIf = new AddFeatureIfHasFact { name = "Phantom0085ImprovedGrant_" + donor.AssetGuid.ToString().Replace("-", "") };
                        Set(grantIf, "m_CheckedFact", Ref<BlueprintUnitFactReference>(minorClone));
                        Set(grantIf, "m_Feature", Ref<BlueprintUnitFactReference>(majorClone));
                        improvedGrants.Add(grantIf);
                    }
                }
            }

            var selection = f.Add(new BlueprintFeatureSelection
            {
                Ranks = 1,
                IsClassFeature = true,
                IgnorePrerequisites = false
            }, "MetaphysicalDivineBlessing", title, desc);
            var refs = minorOptions.Select(Ref<BlueprintFeatureReference>).ToArray();
            Set(selection, "m_Features", refs);
            Set(selection, "m_AllFeatures", refs);
            Set(selection, "m_Icon", icon);
            selection.ComponentsArray = new BlueprintComponent[]
            {
                NoFeature(atheism, "Phantom0085DivineBlessingNotAtheist"),
                NoFeature(selection, "Phantom0085NoDupDivineBlessing")
            };

            var prereqLevel10 = new PrerequisiteClassLevel { name = "Phantom0085ImprovedDivineBlessingLevel10", Level = 10 };
            Set(prereqLevel10, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(character));
            var prereqBase = new PrerequisiteFeature { name = "Phantom0085ImprovedDivineBlessingReqBase" };
            Set(prereqBase, "m_Feature", Ref<BlueprintFeatureReference>(selection));

            improvedDivineBlessing = f.Feature("MetaphysicalDivineBlessingImproved", improvedTitle, improvedDesc);
            improvedDivineBlessing.IsClassFeature = true;
            Set(improvedDivineBlessing, "m_Icon", icon);
            improvedDivineBlessing.ComponentsArray = improvedGrants
                .Concat(new BlueprintComponent[]
                {
                    prereqLevel10,
                    prereqBase,
                    NoFeature(improvedDivineBlessing, "Phantom0085NoDupImprovedDivineBlessing")
                })
                .ToArray();

            return selection;
        }

        internal static BlueprintFeatureSelection BuildMetaphysicalArts(FactoryShim f, params BlueprintFeature[] arts)
        {
            var selection = f.Add(new BlueprintFeatureSelection
            {
                Ranks = 6,
                IsClassFeature = true,
                IgnorePrerequisites = false
            }, "MetaphysicalArtsSelection", "玄奥技艺",
                "在第3级以及之后每3级（3/6/9/12/15/18级），传奇唤魂师学会一项能够让她与魅影以及冥界灵体更好相处的新能力。");
            var refs = arts.Select(Ref<BlueprintFeatureReference>).ToArray();
            Set(selection, "m_Features", refs);
            Set(selection, "m_AllFeatures", refs);
            return selection;
        }

        internal static BlueprintFeature BuildRecall(FactoryShim f, BlueprintCharacterClass character)
        {
            var resource = f.Add(new BlueprintAbilityResource(), "PhantomRecallResource", "", "");
            var amount = Get(resource, "m_MaxAmount");
            Set(amount, "BaseValue", 0);
            Set(amount, "IncreasedByLevelStartPlusDivStep", true);
            Set(amount, "StartingLevel", 6); Set(amount, "StartingIncrease", 1); Set(amount, "LevelStep", 4); Set(amount, "PerStepIncrease", 1);
            Set(amount, "m_ClassDiv", new[] { Ref<BlueprintCharacterClassReference>(character) });
            Set(amount, "m_Class", Array.Empty<BlueprintCharacterClassReference>());
            Set(amount, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());
            Set(amount, "m_ArchetypesDiv", Array.Empty<BlueprintArchetypeReference>());
            Set(resource, "m_MaxAmount", amount);
            var cost = new Phantom0085RecallCost { name = "Phantom0085RecallCost" };
            Set(cost, "m_RequiredResource", Ref<BlueprintAbilityResourceReference>(resource));
            Set(cost, "m_IsSpendResource", true);
            var ability = f.Ability("PhantomRecallAbility", "魅影召回",
                "6级时，唤魂师可以以一个迅捷动作将完全显形的魅影召唤到自己身边。这如同任意门一样运作，使用唤魂师的施法者等级。魅影会出现在唤魂师相邻的位置（或尽可能靠近）。在6级时每日可使用1次，之后每4个唤魂师等级每日可额外使用1次。",
                AbilityType.Supernatural, UnitCommand.CommandType.Swift, AbilityRange.Personal,
                PsychicAssets.Run(new Phantom0085Recall { name = "Phantom0085Recall" }), cost);
            ability.CanTargetSelf = true;
            CotWPresentation0099.ApplyIconSpec(ability, "guid:a5ec7892fb1c2f74598b3a82f3fd679f");
            var recallFeature = f.Feature("PhantomRecall", "魅影召回", NameOf(ability), Facts(ability), Grant(resource));
            CotWPresentation0099.ApplyIconSpec(recallFeature, "guid:a5ec7892fb1c2f74598b3a82f3fd679f");
            return recallFeature;
        }

        internal static BlueprintFeatureSelection BuildSupremeMetaphysicalArt(FactoryShim f, BlueprintCharacterClass character, BlueprintCharacterClass phantomClass, List<BlueprintProgression> emotions)
        {
            var potentOptions = new List<BlueprintFeature>();
            var internalOptions = new List<BlueprintFeature>();

            foreach (var row in Emotions)
            {
                var emotion = emotions.First(e => e.name == Spiritualist0085Ids.AssetPrefix + row.Name + "Emotion");
                var cn = EmotionCn(row.Name);
                var token = row.Name + "PotentPhantom";
                var name = "强力魅影：" + cn;
                var desc = "强力魅影：唤魂师的魅影获得第二个情感羁绊（" + cn + "）。这不会改变魅影的豁免检定，但魅影在其他方面获得该情感羁绊的所有技能和能力。";
                var grant = new Phantom0085PotentGrant { name = "Phantom0085Potent" + row.Name, Emotion = Ref<BlueprintProgressionReference>(emotion) };
                var prerequisite = NoFeature(emotion, "Phantom0085PotentNotPrimary" + row.Name);
                var emotionEntries = emotion.LevelEntries
                    .OrderBy(e => e.Level)
                    .SelectMany(e => e.Features)
                    .Where(feat => feat is BlueprintFeatureSelection || feat?.GetComponent<Phantom0085BoundGrant>() != null)
                    .ToArray();
                var withEmotion = f.Progression(token, name, desc,
                    new[] { Entry(20, emotionEntries) }, Array.Empty<UIGroup>());
                Set(withEmotion, "m_Classes", new[] { new BlueprintProgression.ClassWithLevel { m_Class = Ref<BlueprintCharacterClassReference>(character) } });
                withEmotion.ComponentsArray = new BlueprintComponent[] { grant, prerequisite };
                withEmotion.IsClassFeature = true;
                BlueprintFeature capstone = withEmotion;
                CotWPresentation0099.ApplyIconSpec(capstone, EmotionIcon[row.Name]);
                potentOptions.Add(capstone);

                var petSources = emotion.LevelEntries
                    .OrderBy(e => e.Level)
                    .SelectMany(e => e.Features)
                    .OfType<BlueprintFeature>()
                    .Select(feat => feat.GetComponent<Phantom0085BoundGrant>()?.Feature?.Get())
                    .Where(feat => feat != null)
                    .Distinct()
                    .ToArray();
                var internalFeatures = BuildEmotionFeatures(f, f.Cache, character, phantomClass, row, forMaster: true, petSources: petSources);
                var internalToken = row.Name + "InternalizedEmotion";
                var internalName = "内化情感：" + cn;
                var internalDesc = "内化情感：唤魂师接触到了自己的情感力量，可以如同她是魅影一样直接使用该情感羁绊（" + cn + "）的能力（以唤魂师等级与感知计算）。她可以选择与她魅影相同的情感羁绊或不同的一个。";
                BlueprintFeature internalCapstone;
                if (row.Name == "Kindness")
                {
                    var masterMercy = BuildKindnessMercySelection(f, forMaster: true);
                    var withMercies = f.Progression(internalToken, internalName, internalDesc,
                        new[] { Entry(20, masterMercy, masterMercy, masterMercy, masterMercy) }, Array.Empty<UIGroup>());
                    Set(withMercies, "m_Classes", new[] { new BlueprintProgression.ClassWithLevel { m_Class = Ref<BlueprintCharacterClassReference>(character) } });
                    withMercies.ComponentsArray = new BlueprintComponent[] { Facts(internalFeatures) };
                    withMercies.IsClassFeature = true;
                    internalCapstone = withMercies;
                }
                else if (row.Name == "Anger")
                {
                    var masterRageSel = BuildAngerRagePowerSelection(f, character, phantomClass, forMaster: true);
                    var withRage = f.Progression(internalToken, internalName, internalDesc,
                        new[] { Entry(20, masterRageSel, masterRageSel, masterRageSel, masterRageSel) }, Array.Empty<UIGroup>());
                    Set(withRage, "m_Classes", new[] { new BlueprintProgression.ClassWithLevel { m_Class = Ref<BlueprintCharacterClassReference>(character) } });
                    withRage.ComponentsArray = new BlueprintComponent[] { Facts(internalFeatures) };
                    withRage.IsClassFeature = true;
                    internalCapstone = withRage;
                }
                else
                {
                    internalCapstone = f.Feature(internalToken, internalName, internalDesc, Facts(internalFeatures));
                }
                CotWPresentation0099.ApplyIconSpec(internalCapstone, EmotionIcon[row.Name]);
                internalOptions.Add(internalCapstone);
            }

            var potentParent = f.Add(new BlueprintFeatureSelection { Ranks = 1, IsClassFeature = true },
                "PotentPhantomSelection", "强力魅影",
                "唤魂师的魅影在显形方面变得更加复杂和精密。魅影获得第二个情感羁绊（这不会改变魅影的豁免检定，但魅影在其他方面获得该情感羁绊的所有技能和能力）。");
            Set(potentParent, "m_Features", potentOptions.Select(Ref<BlueprintFeatureReference>).ToArray());
            Set(potentParent, "m_AllFeatures", potentOptions.Select(Ref<BlueprintFeatureReference>).ToArray());
            Set(potentParent, "m_Icon", Get(f.Native<BlueprintFeature>(DevotionId), "m_Icon"));

            var internalParent = f.Add(new BlueprintFeatureSelection { Ranks = 1, IsClassFeature = true },
                "InternalizedEmotionSelection", "内化情感",
                "唤魂师对她魅影的激烈情感的熟悉使她接触到了自己的情感力量。她可以如同她是魅影一样直接使用情感羁绊能力（以唤魂师等级与感知计算）。她可以选择与她魅影相同的情感羁绊或不同的一个。");
            Set(internalParent, "m_Features", internalOptions.Select(Ref<BlueprintFeatureReference>).ToArray());
            Set(internalParent, "m_AllFeatures", internalOptions.Select(Ref<BlueprintFeatureReference>).ToArray());
            Set(internalParent, "m_Icon", Get(f.Native<BlueprintFeature>(DetectMagicId), "m_Icon"));

            var selection = f.Add(new BlueprintFeatureSelection { Ranks = 1, IsClassFeature = true }, "SupremeMetaphysicalArt", "至高玄奥技艺",
                "20级时，唤魂师掌握一项至高玄奥技艺（强力魅影或内化情感），以真正惊人的方式操纵灵魂能量。");
            var parentRefs = new[] { Ref<BlueprintFeatureReference>(potentParent), Ref<BlueprintFeatureReference>(internalParent) };
            Set(selection, "m_Features", parentRefs);
            Set(selection, "m_AllFeatures", parentRefs);
            return selection;
        }

        internal static BlueprintFeature BuildManifestOrConfine(FactoryShim f, BlueprintCharacterClass character)
        {
            const string title = "显形 / 解消魅影";
            const string desc = "在唤魂师的意识中解消魅影或使魅影完全显形。当魅影处于完全显形状态时，点击此能力会以一个标准动作将魅影解消并收纳回意识中；当魅影处于意识中时，点击此能力会以一个整轮动作使魅影完全显形。";
            var ability = f.Ability("ManifestOrConfinePhantom", title, desc,
                AbilityType.Supernatural, UnitCommand.CommandType.Standard, AbilityRange.Personal,
                new Phantom0085ToggleManifestRestriction { name = "Phantom0085ToggleManifestRestriction" },
                PsychicAssets.Run(new Phantom0085ToggleManifest { name = "Phantom0085ToggleManifest" }));
            ability.CanTargetSelf = true;
            CotWPresentation0099.ApplyIconSpec(ability, "png:PhantomConfineToggle");
            var feature = f.Feature("ManifestOrConfinePhantomFeature", title, desc, Facts(ability));
            CotWPresentation0099.ApplyIconSpec(feature, "png:PhantomConfineToggle");
            return feature;
        }

        // Single private factory for the whole 0085 graph: own salt, own asset
        // prefix, atomic publication through Spiritualist0085.Register.
        internal sealed class FactoryShim
        {
            internal readonly BlueprintsCache Cache;
            internal readonly Dictionary<string, BlueprintScriptableObject> Assets = new Dictionary<string, BlueprintScriptableObject>();
            internal FactoryShim(BlueprintsCache cache) { Cache = cache; }
            internal T Native<T>(string guid) where T : SimpleBlueprint => Cache.Load(BlueprintGuid.Parse(guid)) as T;
            internal bool Has(string token) => Assets.ContainsKey(token);
            internal T Find<T>(string token) where T : BlueprintScriptableObject => (T)Assets[token];
            internal T Add<T>(T obj, string token, string name, string description) where T : BlueprintScriptableObject
            {
                obj.AssetGuid = Id(token);
                obj.name = Spiritualist0085Ids.AssetPrefix + token;
                if (obj is BlueprintUnitFact fact)
                {
                    Set(fact, "m_DisplayName", Text(token, "name", name));
                    Set(fact, "m_Description", Text(token, "description", description));
                    // COTW-0099/0085: CotW's verbatim text, art and cast visual.
                    // The key stays the bare token, matching the two writes above.
                    CotWPresentation0099.Apply(fact, token, name, description,
                        (key, suffix, value) => Text(token, suffix, value),
                        (key, suffix, value) => Text(token, suffix, value));
                }
                Register(obj, token);
                // Area effects are plain ScriptableObjects, so Apply() skips them.
                CotWPresentation0099.ApplyAreaFx(obj, token);
                return obj;
            }
            internal void Register(BlueprintScriptableObject obj, string token)
            {
                if (Assets.ContainsKey(token)) throw new InvalidOperationException("0085 duplicate token: " + token);
                Assets.Add(token, obj);
            }
            internal void Enable() { foreach (var bp in Assets.Values) bp.OnEnable(); }
            internal BlueprintFeature Feature(string token, string name, string description, params BlueprintComponent[] components)
                => Add(new BlueprintFeature { Ranks = 1, ComponentsArray = components }, token, name, description);
            internal BlueprintBuff Buff(string token, string name, string description, params BlueprintComponent[] components)
                => Add(new BlueprintBuff
                {
                    Stacking = StackingType.Replace,
                    FxOnStart = new Kingmaker.ResourceLinks.PrefabLink(),
                    FxOnRemove = new Kingmaker.ResourceLinks.PrefabLink(),
                    ComponentsArray = components
                }, token, name, description);
            internal BlueprintAbility Ability(string token, string name, string description, AbilityType type,
                UnitCommand.CommandType action, AbilityRange range, params BlueprintComponent[] components)
                => Add(new BlueprintAbility
                {
                    Type = type, ActionType = action, Range = range,
                    CanTargetSelf = range == AbilityRange.Personal,
                    CanTargetFriends = range != AbilityRange.Personal,
                    CanTargetEnemies = range != AbilityRange.Personal,
                    EffectOnEnemy = AbilityEffectOnUnit.Harmful, EffectOnAlly = AbilityEffectOnUnit.Helpful,
                    ComponentsArray = components
                }, token, name, description);
            internal BlueprintProgression Progression(string token, string name, string description, LevelEntry[] entries, UIGroup[] groups)
                => Add(new BlueprintProgression { LevelEntries = entries, UIGroups = groups, Ranks = 1 }, token, name, description);
        }
    }
}
