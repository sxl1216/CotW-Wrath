// Abjurant Champion (否决之刃) prestige class — original Wrath content.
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
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Utility;
using static CallOfTheWild.Wrath.Prototype.PsychicAssets;

namespace CallOfTheWild.Wrath.Prototype
{
    internal static class AbjurantChampion
    {
        internal const string ModuleName = "Abjurant Champion";

        internal const string FighterClassId = "48ac8db94d5de7645906c7d0ad3bcfbd";
        internal const string WizardClassId = "ba34257984f4c41408ce1dc2004e342e";
        internal const string WizardSpellbookId = "5a38c9ac8607890409fcb8f6342da6f4";
        internal const string ClericClassId = "67819271767a9dd4fbfd4ae700befea0";
        internal const string ClericSpellbookId = "4673d19a0cf2fab4f885cc4d1353da33";
        internal const string RootId = "2d77316c72b9ed44f888ceefc2a131f6";
        internal const string CombatCastingFeatId = "06964d468fde1dc4aa71a92ea04d930d";
        internal const string ShieldSpellId = "ef768022b0785eb43a18969903c537c4";

        private const string ClassDescription =
            "否决之刃是专注于防护魔法的施法战士，将魔法护盾与近战武艺融为一体，无论其力量源自奥术、神术还是异能，皆能以更坚固的魔法甲胄、更持久且迅速的防护法术，以及牺牲法术位换取的瞬间战力驰骋战场。";

        private const string ClassShortDescription =
            "满{g|Encyclopedia:BAB}基础攻击加值{/g}、高{g|Encyclopedia:Saving_Throw}意志豁免{/g}且全施法进阶（支持奥术、神术与异能）的近战防护系进阶职业。";

        private const string AbjurantArmorDescription =
            "1级起，当你施展提供护甲加值或盾牌加值的防护系法术时，其提供的护甲或盾牌{g|Encyclopedia:Armor_Class}防御等级{/g}加值额外提高等于你否决之刃职业等级的数值。";

        private const string ExtendedAbjurationDescription =
            "1级起，你施展的所有防护系法术自动视为受到「{g|FeatureExtendSpell}法术延时{/g}」超魔效果影响（持续时间翻倍），且不提高法术环位或改变施法时间。";

        private const string SwiftAbjurationDescription =
            "2级起，你可以以一个{g|Encyclopedia:Swift_Action}迅捷动作{/g}施展环位不超过你否决之刃职业等级一半（向上取整：2级为1环，3–4级为2环，5级为3环）的防护系法术，且不提高法术环位。";

        private const string ArcaneBoostDescription =
            "4级起，你可以以一个{g|Encyclopedia:Swift_Action}迅捷动作{/g}牺牲一个至少1环的未消耗法术位（任意非神话、非炼金术士法术体系，通过法术栏法术的转换子选项发动，不触发原法术效果），在2轮内同时获得等于牺牲法术环位 L 的以下全部五项增益：\n" +
            "• 攻击加值：武器与法术{g|Encyclopedia:Attack}攻击检定{/g}获得 +L 洞察加值；\n" +
            "• 武器伤害：武器{g|Encyclopedia:Damage}伤害检定{/g}获得 +2L 加值；\n" +
            "• 偏斜防御：{g|Encyclopedia:Armor_Class}防御等级{/g}获得 +L 偏斜加值；\n" +
            "• 豁免抗力：所有{g|Encyclopedia:Saving_Throw}豁免检定{/g}获得 +L 抗力加值；\n" +
            "• 能量抗力：获得 5×L 点酸蚀、寒冷、闪电、火焰与音波{g|Encyclopedia:Energy_Resistance}伤害抗力{/g}。";

        private const string MartialArcanistDescription =
            "5级起，你施放法术时（奥术、神术与异能，不含神话与炼金术士），若你的{g|Encyclopedia:BAB}基础攻击加值{/g}高于该法术书的{g|Encyclopedia:Caster_Level}施法者等级{/g}，则该次施法的{g|Encyclopedia:Caster_Level}施法者等级{/g}（用于计算法术效果、持续时间与施法者/{g|Encyclopedia:Spell_Resistance}法术抗力{/g}检定等，不改变法术书界面的法术环位与每日法术位）视为等于你的{g|Encyclopedia:BAB}基础攻击加值{/g}；若你的{g|Encyclopedia:BAB}基础攻击加值{/g}低于所选法术书的基础{g|Encyclopedia:Caster_Level}施法者等级{/g}，则你的{g|Encyclopedia:BAB}基础攻击加值{/g}提升至等于该基础{g|Encyclopedia:Caster_Level}施法者等级{/g}。";

        internal static string T(string token) => "AbjurantChampion" + token;

        internal static BlueprintCharacterClass Class { get; private set; }
        internal static BlueprintFeatureSelection SpellbookSelection { get; private set; }
        internal static BlueprintFeature AbjurantArmorFeature { get; private set; }
        internal static BlueprintFeature ExtendedAbjurationFeature { get; private set; }
        internal static BlueprintFeature SwiftAbjurationFeature { get; private set; }
        internal static BlueprintFeature ArcaneBoostFeature { get; private set; }
        internal static BlueprintFeature MartialArcanistFeature { get; private set; }

        internal static BlueprintAbility BoostAbility { get; private set; }
        internal static BlueprintBuff BoostBuff { get; private set; }

        [ThreadStatic] private static bool InModifierHook;
        private static BlueprintsCache CachedCache;
        private static readonly HashSet<BlueprintGuid> InjectedPsychicBooks = new HashSet<BlueprintGuid>();
        private static bool PendingPsychicSync = true;

        private static TN Native<TN>(BlueprintsCache cache, string id) where TN : SimpleBlueprint
            => cache.Load(BlueprintGuid.Parse(id)) as TN
               ?? throw new InvalidOperationException("Abjurant Champion native dependency missing: " + id);

        private static LevelEntry Entry(int level, params BlueprintFeatureBase[] features)
        {
            var e = new LevelEntry { Level = level };
            e.SetFeatures(features);
            return e;
        }

        internal static void Register(BlueprintsCache cache)
        {
            CachedCache = cache;
            if (cache.Load(Id(T("ClassAsset"))) is BlueprintCharacterClass existingClass)
            {
                Class = existingClass;
                SpellbookSelection = cache.Load(Id(T("SpellbookSelection"))) as BlueprintFeatureSelection;
                AbjurantArmorFeature = cache.Load(Id(T("AbjurantArmor"))) as BlueprintFeature;
                ExtendedAbjurationFeature = cache.Load(Id(T("ExtendedAbjuration"))) as BlueprintFeature;
                SwiftAbjurationFeature = cache.Load(Id(T("SwiftAbjuration"))) as BlueprintFeature;
                ArcaneBoostFeature = cache.Load(Id(T("ArcaneBoost"))) as BlueprintFeature;
                MartialArcanistFeature = cache.Load(Id(T("MartialArcanist"))) as BlueprintFeature;
                BoostAbility = cache.Load(Id(T("ArcaneBoostAbility"))) as BlueprintAbility;
                BoostBuff = cache.Load(Id(T("ArcaneBoostBuff"))) as BlueprintBuff;
                ReconcilePsychicSpellbooks(cache);
                return;
            }

            var f = new PsychicAssets(cache);
            var fighter = Native<BlueprintCharacterClass>(cache, FighterClassId);
            var wizard = Native<BlueprintCharacterClass>(cache, WizardClassId);
            var wizardBook = Native<BlueprintSpellbook>(cache, WizardSpellbookId);
            var cleric = Native<BlueprintCharacterClass>(cache, ClericClassId);
            var clericBook = Native<BlueprintSpellbook>(cache, ClericSpellbookId);
            var root = Native<BlueprintRoot>(cache, RootId);
            var combatCasting = Native<BlueprintFeature>(cache, CombatCastingFeatId);
            var shieldSpell = cache.Load(BlueprintGuid.Parse(ShieldSpellId)) as BlueprintUnitFact;

            if (root.Progression == null)
                throw new InvalidOperationException("Abjurant Champion native root progression missing.");

            var needCombatCasting = new PrerequisiteFeature { name = "AbjurantChampionRequiresCombatCasting", Group = Prerequisite.GroupType.All };
            Set(needCombatCasting, "m_Feature", Ref<BlueprintFeatureReference>(combatCasting));

            Class = f.Add(new BlueprintCharacterClass
            {
                LocalizedName = Text(T("Class"), "name", "否决之刃"),
                LocalizedDescription = Text(T("Class"), "description", ClassDescription),
                LocalizedDescriptionShort = Text(T("Class"), "short", ClassShortDescription),
                SkillPoints = 2,
                PrestigeClass = true,
                HideInUI = false,
                ClassSkills = new[]
                {
                    StatType.SkillAthletics,
                    StatType.SkillKnowledgeArcana,
                    StatType.SkillKnowledgeWorld,
                    StatType.SkillLoreReligion,
                    StatType.SkillPerception
                },
                IsArcaneCaster = true,
                IsDivineCaster = true,
                RecommendedAttributes = new[] { StatType.Strength, StatType.Intelligence, StatType.Wisdom, StatType.Charisma },
                NotRecommendedAttributes = Array.Empty<StatType>(),
                PrimaryColor = fighter.PrimaryColor,
                SecondaryColor = fighter.SecondaryColor,
                StartingGold = fighter.StartingGold,
                MaleEquipmentEntities = fighter.MaleEquipmentEntities,
                FemaleEquipmentEntities = fighter.FemaleEquipmentEntities,
                ComponentsArray = new BlueprintComponent[]
                {
                    new PrerequisiteStatValue { name = "AbjurantChampionRequiresBAB5", Stat = StatType.BaseAttackBonus, Value = 5, Group = Prerequisite.GroupType.All },
                    needCombatCasting,
                    new AbjurantChampionSpellPrerequisite { name = "AbjurantChampionRequiresAbjurationSpell", Group = Prerequisite.GroupType.All },
                    new AbjurantChampionMartialWeaponPrerequisite { name = "AbjurantChampionRequiresMartialWeapon", Group = Prerequisite.GroupType.All }
                }
            }, T("ClassAsset"), "", "");

            Set(Class, "HitDie", Get(fighter, "HitDie"));                        // d10
            Set(Class, "m_BaseAttackBonus", Get(fighter, "m_BaseAttackBonus"));   // BABFull (+1..+5)
            Set(Class, "m_FortitudeSave", Get(wizard, "m_FortitudeSave"));       // SavesLow (+0..+1)
            Set(Class, "m_ReflexSave", Get(wizard, "m_ReflexSave"));             // SavesLow (+0..+1)
            Set(Class, "m_WillSave", Get(wizard, "m_WillSave"));                 // SavesHigh (+2..+4)
            foreach (var field in new[] { "m_StartingItems", "m_EquipmentEntities", "m_Difficulty" })
                Set(Class, field, Get(fighter, field));
            Set(Class, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());

            var spellbookSelection = BuildSpellbookSelection(f, wizard, wizardBook, cleric, clericBook);
            SpellbookSelection = spellbookSelection;

            // 1st level: Abjurant Armor & Extended Abjuration
            AbjurantArmorFeature = f.Feature(T("AbjurantArmor"), "防护之甲", AbjurantArmorDescription);
            AbjurantArmorFeature.IsClassFeature = true;
            if (shieldSpell?.Icon != null) Set(AbjurantArmorFeature, "m_Icon", shieldSpell.Icon);

            ExtendedAbjurationFeature = f.Feature(T("ExtendedAbjuration"), "延迟防护", ExtendedAbjurationDescription,
                new AbjurantChampionExtendedComponent { name = "AbjurantChampionExtendedComponent" });
            ExtendedAbjurationFeature.IsClassFeature = true;
            if (combatCasting.Icon != null) Set(ExtendedAbjurationFeature, "m_Icon", combatCasting.Icon);

            // 2nd level: Swift Abjuration
            SwiftAbjurationFeature = f.Feature(T("SwiftAbjuration"), "迅捷防护", SwiftAbjurationDescription);
            SwiftAbjurationFeature.IsClassFeature = true;
            if (shieldSpell?.Icon != null) Set(SwiftAbjurationFeature, "m_Icon", shieldSpell.Icon);

            // 4th level: Arcane Boost (via spell-slot conversion sub-options)
            ArcaneBoostFeature = BuildArcaneBoost(f, PsychicOriginalIcons.Load("ArcaneBoost") ?? combatCasting.Icon);

            // 5th level: Martial Arcanist
            MartialArcanistFeature = f.Feature(T("MartialArcanist"), "暴力奥法", MartialArcanistDescription,
                new AbjurantChampionMartialArcanistComponent { name = "AbjurantChampionMartialArcanistComponent" });
            MartialArcanistFeature.IsClassFeature = true;
            if (fighter.m_Icon != null) Set(MartialArcanistFeature, "m_Icon", fighter.m_Icon);

            var entries = Enumerable.Range(1, 5).Select(level =>
            {
                var grant = new List<BlueprintFeatureBase>();
                if (level == 1)
                {
                    grant.Add(spellbookSelection);
                    grant.Add(AbjurantArmorFeature);
                    grant.Add(ExtendedAbjurationFeature);
                }
                if (level == 2) grant.Add(SwiftAbjurationFeature);
                if (level == 4) grant.Add(ArcaneBoostFeature);
                if (level == 5) grant.Add(MartialArcanistFeature);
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
                Ref<BlueprintFeatureBaseReference>(spellbookSelection),
                Ref<BlueprintFeatureBaseReference>(AbjurantArmorFeature),
                Ref<BlueprintFeatureBaseReference>(ExtendedAbjurationFeature)
            });
            Set(Class, "m_Progression", Ref<BlueprintProgressionReference>(progression));

            var assets = f.Assets.Values.ToArray();
            f.Enable();
            var existing = assets.Select(bp => cache.Load(bp.AssetGuid)).ToArray();
            for (int i = 0; i < assets.Length; i++)
                if (existing[i] != null && existing[i].GetType() != assets[i].GetType())
                    throw new InvalidOperationException("Abjurant Champion GUID belongs to unexpected content: " + assets[i].AssetGuid);
            if (existing.Any(bp => bp != null) && existing.Any(bp => bp == null))
                throw new InvalidOperationException("Abjurant Champion registration is only partially present.");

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

            ReconcilePsychicSpellbooks(cache);
        }

        private static BlueprintFeatureSelection BuildSpellbookSelection(
            PsychicAssets f,
            BlueprintCharacterClass wizard,
            BlueprintSpellbook wizardBook,
            BlueprintCharacterClass cleric,
            BlueprintSpellbook clericBook)
        {
            var wizardReq = new PrerequisiteClassSpellLevel
            {
                name = "AbjurantChampionWizardSpellLevel1",
                Group = Prerequisite.GroupType.All,
                RequiredSpellLevel = 1
            };
            Set(wizardReq, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(wizard));

            var wizardTemplate = f.Add(new BlueprintFeatureReplaceSpellbook
            {
                Ranks = 1,
                IsClassFeature = true,
                Groups = new[] { FeatureGroup.ReplaceSpellbook },
                ComponentsArray = new BlueprintComponent[] { wizardReq }
            }, T("WizardSpellbookTemplate"),
                "施法职业：" + (wizard.Name ?? "法师"),
                "以该职业的法术书作为本进阶职业的施法基础。");
            Set(wizardTemplate, "m_Spellbook", Ref<BlueprintSpellbookReference>(wizardBook));
            if (wizard.m_Icon != null) Set(wizardTemplate, "m_Icon", wizard.m_Icon);

            var clericReq = new PrerequisiteClassSpellLevel
            {
                name = "AbjurantChampionClericSpellLevel1",
                Group = Prerequisite.GroupType.All,
                RequiredSpellLevel = 1
            };
            Set(clericReq, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(cleric));

            var clericTemplate = f.Add(new BlueprintFeatureReplaceSpellbook
            {
                Ranks = 1,
                IsClassFeature = true,
                Groups = new[] { FeatureGroup.ReplaceSpellbook },
                ComponentsArray = new BlueprintComponent[] { clericReq }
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
            Set(selection, "m_DisplayName", Text(T("SpellbookSelection"), "name", "选择施法职业"));
            Set(selection, "m_Description", Text(T("SpellbookSelection"), "description",
                "选择进阶本职业前已有的奥术、神术或异能施法职业。1–5级每级否决之刃都会使该职业的{g|Encyclopedia:Caster_Level}施法者等级{/g}、每日法术位与可知法术如同提升1级该职业一般增长。"));
            var templateRefs = new[]
            {
                Ref<BlueprintFeatureReference>(wizardTemplate),
                Ref<BlueprintFeatureReference>(clericTemplate)
            };
            Set(selection, "m_AllFeatures", templateRefs);
            Set(selection, "m_Features", templateRefs);
            return selection;
        }

        private static bool IsPsychicBook(BlueprintSpellbook book)
            => book != null && !book.IsMythic && !book.IsAlchemist && book.SpellsPerDay != null &&
               book.CharacterClass != null && (!book.CharacterClass.PrestigeClass || book == SublimeChord.Spellbook) &&
               (PsychicCasting.IsPsychic(book) || book.AssetGuid == BlueprintGuid.Parse(MediumIntegration.BookId));

        internal static void ReconcilePsychicSpellbooks(BlueprintsCache cache)
        {
            if (cache == null || SpellbookSelection == null) return;
            try
            {
                var f = new PsychicAssets(cache);
                var snapshot = SublimeChord.Snapshot(cache);
                var psychicBooks = snapshot.OfType<BlueprintSpellbook>().Where(IsPsychicBook)
                    .OrderBy(b => b.AssetGuid.ToString(), StringComparer.Ordinal).ToArray();
                if (psychicBooks.Length == 0) return;

                var currentAll = (BlueprintFeatureReference[])Get(SpellbookSelection, "m_AllFeatures") ?? Array.Empty<BlueprintFeatureReference>();
                var existingIds = new HashSet<BlueprintGuid>(currentAll.Where(r => r != null).Select(r => r.Guid));
                var added = new List<BlueprintFeatureBase>();

                foreach (var book in psychicBooks)
                {
                    if (InjectedPsychicBooks.Contains(book.AssetGuid)) continue;
                    var variant = BuildPsychicVariant(cache, f, book);
                    if (variant != null)
                    {
                        InjectedPsychicBooks.Add(book.AssetGuid);
                        if (!existingIds.Contains(variant.AssetGuid))
                            added.Add(variant);
                    }
                }

                if (added.Count > 0)
                {
                    var refs = added.Select(Ref<BlueprintFeatureReference>).ToArray();
                    Set(SpellbookSelection, "m_AllFeatures", currentAll.Concat(refs).ToArray());
                    var currentOwn = (BlueprintFeatureReference[])Get(SpellbookSelection, "m_Features") ?? Array.Empty<BlueprintFeatureReference>();
                    Set(SpellbookSelection, "m_Features", currentOwn.Concat(refs).ToArray());
                }
                PendingPsychicSync = false;
            }
            catch (Exception e)
            {
                ModEntry.LogSpellDiagnostic("Abjurant Champion psychic spellbook sync skipped: " + e.Message);
            }
        }

        private static BlueprintFeature BuildPsychicVariant(BlueprintsCache cache, PsychicAssets f, BlueprintSpellbook book)
        {
            var token = T("PsychicBook/" + book.AssetGuid);
            if (f.Assets.TryGetValue(token, out var staged)) return (BlueprintFeature)staged;
            if (cache.Load(Id(token)) is BlueprintFeature existing) return existing;

            var cls = book.CharacterClass;
            string label = cls.Name ?? book.name;
            if (cls.Spellbook != book && !string.IsNullOrEmpty(book.Name))
                label = label + "（" + book.Name + "）";

            var variant = f.Add(new BlueprintFeatureReplaceSpellbook
            {
                Ranks = 1,
                IsClassFeature = true,
                Groups = new[] { FeatureGroup.ReplaceSpellbook },
                ComponentsArray = new BlueprintComponent[]
                {
                    new SpellbookOwnedPrerequisite
                    {
                        name = "SpellbookOwned",
                        Book = Ref<BlueprintSpellbookReference>(book),
                        MinSpellLevel = 1
                    }
                }
            }, token, "施法职业：" + label,
                "以该职业的法术书作为本进阶职业的施法基础；不改变该职业本身的法术位或可知法术。");
            Set(variant, "m_Spellbook", Ref<BlueprintSpellbookReference>(book));
            if (cls.m_Icon != null) Set(variant, "m_Icon", cls.m_Icon);
            variant.OnEnable();
            cache.AddCachedBlueprint(variant.AssetGuid, variant);
            return variant;
        }

        private static BlueprintFeature BuildArcaneBoost(PsychicAssets f, UnityEngine.Sprite fallbackIcon)
        {
            var statBonus = new ContextValue { ValueType = ContextValueType.Shared, ValueShared = AbilitySharedValue.StatBonus };
            var damageBonus = new ContextValue { ValueType = ContextValueType.Shared, ValueShared = AbilitySharedValue.DamageBonus };

            var components = new List<BlueprintComponent>
            {
                new AddContextStatBonus { name = "ArcaneBoostAttack", Stat = StatType.AdditionalAttackBonus, Descriptor = ModifierDescriptor.Insight, Multiplier = 1, Value = statBonus },
                new AddContextStatBonus { name = "ArcaneBoostDamage", Stat = StatType.AdditionalDamage, Descriptor = ModifierDescriptor.UntypedStackable, Multiplier = 2, Value = statBonus },
                new AddContextStatBonus { name = "ArcaneBoostAC", Stat = StatType.AC, Descriptor = ModifierDescriptor.Deflection, Multiplier = 1, Value = statBonus },
                new AddContextStatBonus { name = "ArcaneBoostFort", Stat = StatType.SaveFortitude, Descriptor = ModifierDescriptor.Resistance, Multiplier = 1, Value = statBonus },
                new AddContextStatBonus { name = "ArcaneBoostRef", Stat = StatType.SaveReflex, Descriptor = ModifierDescriptor.Resistance, Multiplier = 1, Value = statBonus },
                new AddContextStatBonus { name = "ArcaneBoostWill", Stat = StatType.SaveWill, Descriptor = ModifierDescriptor.Resistance, Multiplier = 1, Value = statBonus }
            };
            foreach (var energy in new[] { DamageEnergyType.Acid, DamageEnergyType.Cold, DamageEnergyType.Electricity, DamageEnergyType.Fire, DamageEnergyType.Sonic })
            {
                components.Add(new AddDamageResistanceEnergy
                {
                    name = "ArcaneBoostResist" + energy,
                    Type = energy,
                    Value = damageBonus
                });
            }

            var buff = f.Buff(T("ArcaneBoostBuff"), "奥法爆发", ArcaneBoostDescription, components.ToArray());
            buff.Stacking = StackingType.Replace;
            if (fallbackIcon != null) Set(buff, "m_Icon", fallbackIcon);
            BoostBuff = buff;

            var ability = f.Ability(T("ArcaneBoostAbility"), "奥法爆发", ArcaneBoostDescription,
                AbilityType.Supernatural, UnitCommand.CommandType.Swift, AbilityRange.Personal,
                Run(new ContextActionAbjurantArcaneBoost
                {
                    name = "ContextActionAbjurantArcaneBoost",
                    Buff = Ref<BlueprintBuffReference>(buff)
                }));
            ability.Hidden = true;
            ability.NotOffensive = true;
            ability.SpellResistance = false;
            ability.ActionBarAutoFillIgnored = true;
            ability.AvailableMetamagic = 0;
            ability.LocalizedDuration = Text(T("ArcaneBoostAbility"), "duration", "2轮");
            if (fallbackIcon != null) Set(ability, "m_Icon", fallbackIcon);
            BoostAbility = ability;

            var feature = f.Feature(T("ArcaneBoost"), "奥法爆发", ArcaneBoostDescription);
            feature.IsClassFeature = true;
            if (fallbackIcon != null) Set(feature, "m_Icon", fallbackIcon);
            return feature;
        }

        internal static int ChampionLevel(UnitDescriptor unit)
        {
            if (unit == null || Class == null) return 0;
            return unit.Progression.GetClassLevel(Class);
        }

        internal static Spellbook ResolveChosenSpellbook(UnitDescriptor unit)
        {
            if (unit == null || Class == null) return null;
            BlueprintSpellbook chosenBp = unit.Progression.GetClassData(Class)?.Spellbook;
            if (chosenBp == null && SpellbookSelection != null &&
                unit.Progression.Selections.TryGetValue(SpellbookSelection, out var selData))
            {
                foreach (var list in selData.SelectionsByLevel.Values)
                {
                    if (list == null) continue;
                    foreach (var feat in list)
                    {
                        if (feat is BlueprintFeatureReplaceSpellbook replace && replace.Spellbook != null)
                        {
                            chosenBp = replace.Spellbook;
                            break;
                        }
                    }
                    if (chosenBp != null) break;
                }
            }
            return chosenBp == null ? null : unit.GetSpellbook(chosenBp);
        }

        internal static void ClearBoostBuffs(UnitEntityData caster)
        {
            if (caster?.Buffs == null || BoostBuff == null) return;
            foreach (var buff in caster.Buffs.Enumerable.ToArray())
            {
                if (buff != null && buff.Blueprint == BoostBuff)
                    buff.Remove();
            }
        }

        private static bool IsAbjurationSpellFact(EntityFact fact, out UnitEntityData caster)
        {
            caster = fact?.MaybeContext?.MaybeCaster;
            var ctx = fact?.MaybeContext;
            if (caster == null || ctx == null) return false;
            var ability = ctx.SourceAbilityContext?.Ability?.Blueprint ?? ctx.SourceAbility;
            if (ability == null || ability.Type != AbilityType.Spell) return false;
            return ctx.SpellSchool == SpellSchool.Abjuration || ability.School == SpellSchool.Abjuration;
        }

        internal static bool EligibleForSwiftAbjuration(AbilityData ability)
        {
            if (ability == null || ability.SourceItem != null) return false;
            var bp = ability.Blueprint;
            if (bp == null || bp.Type != AbilityType.Spell || bp.School != SpellSchool.Abjuration) return false;
            var caster = ability.Caster;
            if (caster == null || SwiftAbjurationFeature == null) return false;
            if (!caster.HasFact(SwiftAbjurationFeature)) return false;
            int level = ChampionLevel(caster);
            if (level < 2) return false;
            int maxCircle = (level + 1) / 2;
            return ability.SpellLevel >= 0 && ability.SpellLevel <= maxCircle;
        }

        // ---------- Harmony hooks ----------

        // 1. Abjurant Armor: +Abjurant Champion level to Armor or Shield AC bonuses from abjuration spells cast by the champion.
        [HarmonyPatch(typeof(ModifiableValue), nameof(ModifiableValue.AddModifier), new[] { typeof(ModifiableValue.Modifier) })]
        private static class AbjurantArmorStatPatch
        {
            private static void Prefix(ModifiableValue __instance, ModifiableValue.Modifier mod)
            {
                if (InModifierHook || __instance == null || mod == null || mod.ModValue <= 0) return;
                if (__instance.Type != StatType.AC) return;
                if (mod.ModDescriptor != ModifierDescriptor.Armor && mod.ModDescriptor != ModifierDescriptor.Shield) return;
                if (AbjurantArmorFeature == null) return;
                if (!IsAbjurationSpellFact(mod.Source, out var caster)) return;
                if (!caster.Descriptor.HasFact(AbjurantArmorFeature)) return;
                int bonus = ChampionLevel(caster.Descriptor);
                if (bonus <= 0) return;

                InModifierHook = true;
                try { mod.ModValue += bonus; }
                finally { InModifierHook = false; }
            }
        }

        [HarmonyPatch(typeof(RulebookEvent), "AddModifier", new[] { typeof(int), typeof(EntityFact), typeof(ModifierDescriptor) })]
        private static class AbjurantArmorRulePatch
        {
            private static void Prefix(RulebookEvent __instance, ref int bonus, EntityFact source, ModifierDescriptor descriptor)
            {
                if (!(__instance is RuleCalculateAC) || bonus <= 0 || source == null) return;
                if (descriptor != ModifierDescriptor.Armor && descriptor != ModifierDescriptor.Shield) return;
                if (AbjurantArmorFeature == null) return;
                if (!IsAbjurationSpellFact(source, out var caster)) return;
                if (!caster.Descriptor.HasFact(AbjurantArmorFeature)) return;
                int extra = ChampionLevel(caster.Descriptor);
                if (extra > 0) bonus += extra;
            }
        }

        // 2. Swift Abjuration: cast qualifying Abjuration spells as Swift action without increasing spell level.
        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.ActionType), MethodType.Getter)]
        private static class SwiftAbjurationActionPatch
        {
            [HarmonyPostfix]
            private static void Postfix(AbilityData __instance, ref UnitCommand.CommandType __result)
            {
                if (__result != UnitCommand.CommandType.Standard && __result != UnitCommand.CommandType.Move) return;
                if (EligibleForSwiftAbjuration(__instance))
                    __result = UnitCommand.CommandType.Swift;
            }
        }

        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.RequireFullRoundAction), MethodType.Getter)]
        private static class SwiftAbjurationFullRoundPatch
        {
            [HarmonyPostfix]
            private static void Postfix(AbilityData __instance, ref bool __result)
            {
                if (!__result) return;
                if (__instance?.Blueprint?.IsFullRoundAction == true) return;
                if (EligibleForSwiftAbjuration(__instance))
                    __result = false;
            }
        }

        // 3. Arcane Boost: add sacrifice sub-option to eligible non-mythic, non-alchemist spells in the action/spell bar.
        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.GetConversions))]
        private static class ArcaneBoostConversionsPatch
        {
            private static void Postfix(AbilityData __instance, ref IEnumerable<AbilityData> __result)
            {
                if (__instance == null || __instance.SourceItem != null) return;
                if (__instance.Blueprint == null || __instance.Blueprint.Type != AbilityType.Spell) return;
                var caster = __instance.Caster;
                if (caster?.Unit == null || ArcaneBoostFeature == null || BoostAbility == null) return;
                if (!caster.HasFact(ArcaneBoostFeature)) return;

                var sb = __instance.Spellbook;
                if (sb == null || sb.Blueprint.IsMythic || sb.Blueprint.IsAlchemist) return;
                if (__instance.SpellLevel < 1) return;
                if (!sb.CanSpend(__instance)) return;

                var list = __result?.ToList() ?? new List<AbilityData>();
                list.Add(new AbilityData(__instance, BoostAbility));
                __result = list;
            }
        }

        [HarmonyPatch(typeof(BlueprintsCache), nameof(BlueprintsCache.AddCachedBlueprint))]
        private static class PsychicPublishedPatch
        {
            private static void Postfix(SimpleBlueprint __1)
            {
                if (__1 is BlueprintSpellbook b && IsPsychicBook(b))
                    PendingPsychicSync = true;
            }
        }

        [HarmonyPatch(typeof(BlueprintFeatureSelection), "get_AllFeatures")]
        private static class SelectionOpenedPatch
        {
            private static void Prefix(BlueprintFeatureSelection __instance)
            {
                if (!PendingPsychicSync || CachedCache == null || __instance == null) return;
                if (__instance == SpellbookSelection)
                    ReconcilePsychicSpellbooks(CachedCache);
            }
        }
    }

    [TypeId("c8a1f2034d9a4c1b8e21a00100000001")]
    public sealed class AbjurantChampionSpellPrerequisite : Prerequisite
    {
        protected override bool CheckInternal(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            if (unit == null) return false;
            foreach (var sb in unit.Spellbooks)
            {
                if (sb?.Blueprint == null || sb.Blueprint.IsMythic || sb.Blueprint.IsAlchemist)
                    continue;
                if (sb.MaxSpellLevel < 1) continue;

                foreach (var known in sb.GetAllKnownSpells())
                {
                    if (known?.Blueprint != null && known.Blueprint.School == SpellSchool.Abjuration && known.SpellLevel >= 1)
                        return true;
                }
                for (int level = 1; level <= sb.MaxSpellLevel; level++)
                {
                    if (sb.GetKnownSpells(level).Any(s => s?.Blueprint?.School == SpellSchool.Abjuration))
                        return true;
                    if (sb.GetMemorizedSpells(level).Any(s => s?.SpellShell?.Blueprint?.School == SpellSchool.Abjuration))
                        return true;
                }
            }
            return false;
        }

        protected override string GetUITextInternal(UnitDescriptor unit)
            => "能够施展 1 级法术（且至少知晓或准备一个 1 环及以上防护系法术）";
    }

    [TypeId("c8a1f2034d9a4c1b8e21a00100000002")]
    public sealed class AbjurantChampionMartialWeaponPrerequisite : Prerequisite
    {
        protected override bool CheckInternal(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            if (unit?.Proficiencies == null) return false;
            foreach (WeaponCategory cat in Enum.GetValues(typeof(WeaponCategory)))
            {
                if (cat.HasSubCategory(WeaponSubCategory.Martial) && unit.Proficiencies.WeaponProficiencies.Contains(cat))
                    return true;
            }
            return false;
        }

        protected override string GetUITextInternal(UnitDescriptor unit)
            => "擅长至少一种军用武器";
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("c8a1f2034d9a4c1b8e21a00100000003")]
    public sealed class AbjurantChampionExtendedComponent : UnitFactComponentDelegate,
        IInitiatorRulebookHandler<RuleCalculateAbilityParams>, IInitiatorRulebookSubscriber
    {
        public void OnEventAboutToTrigger(RuleCalculateAbilityParams evt)
        {
            if (evt == null || evt.AbilityData == null || evt.AbilityData.SourceItem != null) return;
            var bp = evt.Blueprint as BlueprintAbility;
            if (bp == null || bp.Type != AbilityType.Spell || bp.School != SpellSchool.Abjuration) return;
            if (evt.AbilityData.MetamagicData != null && evt.AbilityData.MetamagicData.Has(Metamagic.Extend)) return;
            evt.AddMetamagic(Metamagic.Extend);
        }

        public void OnEventDidTrigger(RuleCalculateAbilityParams evt) { }
    }

    [TypeId("c8a1f2034d9a4c1b8e21a00100000004")]
    public sealed class ContextActionAbjurantArcaneBoost : ContextAction
    {
        public BlueprintBuffReference Buff;

        public override string GetCaption() => "奥法爆发";

        public override void RunAction()
        {
            var caster = Context?.MaybeCaster;
            var source = Context?.SourceAbilityContext?.Ability?.ConvertedFrom;
            if (caster == null || source?.Spellbook == null) return;
            int level = source.SpellLevel;
            if (level < 1) return;

            AbjurantChampion.ClearBoostBuffs(caster);
            var buffBp = Buff?.Get();
            if (buffBp == null) return;

            Context[AbilitySharedValue.StatBonus] = level;
            Context[AbilitySharedValue.DamageBonus] = level * 5;
            var applied = caster.Buffs.AddBuff(buffBp, Context, TimeSpan.FromSeconds(12));
            if (applied != null) applied.IsNotDispelable = true;
        }
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("c8a1f2034d9a4c1b8e21a00100000005")]
    public sealed class AbjurantChampionMartialArcanistComponent : UnitFactComponentDelegate,
        IOwnerGainLevelHandler, ILevelUpCompleteUIHandler, IUnitBuffHandler,
        IInitiatorRulebookHandler<RuleCalculateAbilityParams>, IInitiatorRulebookSubscriber
    {
        public void OnEventAboutToTrigger(RuleCalculateAbilityParams evt)
        {
            if (Owner == null || evt?.Spellbook == null || evt.AbilityData?.SourceItem != null) return;
            var bp = evt.Spellbook.Blueprint;
            if (bp == null || bp.IsMythic || bp.IsAlchemist) return;

            int bab = Owner.Stats.BaseAttackBonus.ModifiedValue;
            int cl = evt.ReplaceCasterLevel ?? evt.Spellbook.EffectiveCasterLevel;
            if (bab > cl)
                evt.AddBonusCasterLevel(bab - cl, ModifierDescriptor.UntypedStackable);
        }

        public void OnEventDidTrigger(RuleCalculateAbilityParams evt) { }

        protected override void OnTurnOn() => SyncBab();
        protected override void OnPostLoad() => SyncBab();
        protected override void OnApplyPostLoadFixes() => SyncBab();
        protected override void OnTurnOff() => Owner?.Stats?.BaseAttackBonus?.RemoveModifiersFrom(Runtime);

        public void HandleUnitGainLevel() => SyncBab();

        public void HandleLevelUpComplete(UnitEntityData unit, bool isChargen)
        {
            if (unit?.Descriptor == Owner) SyncBab();
        }

        public void HandleBuffDidAdded(Buff buff)
        {
            if (buff?.Owner == Owner) SyncBab();
        }

        public void HandleBuffDidRemoved(Buff buff)
        {
            if (buff?.Owner == Owner) SyncBab();
        }

        private void SyncBab()
        {
            var stat = Owner?.Stats?.BaseAttackBonus;
            if (stat == null || !Fact.IsActive || !Fact.IsTurnedOn || Fact.IsDisposed) return;

            stat.RemoveModifiersFrom(Runtime);
            var sb = AbjurantChampion.ResolveChosenSpellbook(Owner);
            if (sb == null) return;

            int targetCl = sb.BaseLevel;
            int delta = Math.Max(0, targetCl - stat.ModifiedValue);
            if (delta > 0)
                stat.AddModifier(delta, Runtime, ModifierDescriptor.UntypedStackable);
        }
    }
}
