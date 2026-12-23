// War Weaver (织奥之梭) prestige class — original Wrath content.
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
using Kingmaker.Controllers;
using Kingmaker.Designers;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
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
    internal static class WarWeaver
    {
        internal const string ModuleName = "War Weaver";

        internal const string WizardClassId = "ba34257984f4c41408ce1dc2004e342e";
        internal const string WizardSpellbookId = "5a38c9ac8607890409fcb8f6342da6f4";
        internal const string RootId = "2d77316c72b9ed44f888ceefc2a131f6";
        internal const string ReachSpellFeatId = "46fad72f54a33dc4692d3b62eca7bb78";
        internal const string ArcaneTricksterProgId = "ae04b7cdeb88b024b9fd3882cc7d3d76";
        internal const string MysticTheurgeArcaneProgId = "cf6b6016a28a1bb42aef4576da77ebb4";
        internal const string MysticTheurgeWizardLevelUpId = "343c227b67085f541a58f74f9e2f30f4";
        internal const string EndureElementsId = "2d25460f-c3a9-4a1d-b0a3-8d95b2b9e2b1";
        internal const string ContingencyIconFeatureId = "c46512b796216b64899f26301241e4e6";

        private const string ClassDescription =
            "\"我一数完，你们就爬出壕沟向山上冲去。不要担心天上掠过的火箭——我会保护你们的。\"——Arvena，织奥之梭\n" +
            "通过将奥术能量编织进自己的织物里，织奥之梭成为了战场上有力的依靠。织奥之梭可以编织出奥法之锦，通过这块织物与伙伴们产生链接，并用自己的法术快速援助他们。";

        private const string ClassShortDescription =
            "将增益法术编织进奥法之锦，群体分享给友方并预先储存奥法之图的奥术进阶职业。";

        private const string TapestryDescription =
            "从1级起，织奥之梭获得持久开关「奥法之锦」。开启时，织奥之梭施展的非敌对、非范围且环级不超过织奥之梭职业等级的奥术法术，" +
            "其目标与范围会改为以自身为中心的友方范围法术（接触法术按10尺计算，近程30尺、中程40尺、远程50尺），同时影响范围内的自身与所有友方。\n" +
            "仅以自身为目标的法术无法通过奥法之锦分享；但若受「法术共享」等能力影响使其可对盟友施放，则可通过奥法之锦分享。";

        private const string QuiescentDescription =
            "从2级开始，织奥之梭可将符合奥法之锦条件的奥术法术（环级不超过织奥之梭等级）提前储存进奥法之锦中，2级起每升1级额外解锁1个奥法之图槽位（最多4个）。\n" +
            "点击槽位的「储存下一个法术」后正常施法即可消耗法术位并将法术存入；以一个{g|Encyclopedia:Move_Action}移动动作{/g}可释放单个槽位或「释放全部储存法术」，瞬间通过奥法之锦施放给范围内的盟友。";

        private const string EnlargedTapestryDescription =
            "5级起，通过奥法之锦（含奥法之图释放）施展法术时，施法距离提升一档：接触变为近程（30尺），近程变为中程（40尺），中程变为远程（50尺）；远程与固定距离法术不受影响。";

        internal static string T(string token) => "WarWeaver" + token;

        internal static BlueprintCharacterClass Class { get; private set; }
        internal static BlueprintBuff TapestryBuff { get; private set; }
        internal static BlueprintFeature EnlargedTapestryFeature { get; private set; }
        internal static readonly BlueprintBuff[] SlotBuffs = new BlueprintBuff[4];
        internal static readonly BlueprintBuff[] DisplayBuffs = new BlueprintBuff[4];

        [ThreadStatic] private static bool ProbingEligibility;

        private static TN Native<TN>(BlueprintsCache cache, string id) where TN : SimpleBlueprint
            => cache.Load(BlueprintGuid.Parse(id)) as TN
               ?? throw new InvalidOperationException("War Weaver native dependency missing: " + id);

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
                TapestryBuff = cache.Load(Id(T("TapestryBuff"))) as BlueprintBuff;
                EnlargedTapestryFeature = cache.Load(Id(T("EnlargedTapestry"))) as BlueprintFeature;
                for (int i = 0; i < 4; i++)
                {
                    SlotBuffs[i] = cache.Load(Id(T("Slot" + (i + 1) + "Buff"))) as BlueprintBuff;
                    DisplayBuffs[i] = cache.Load(Id(T("Slot" + (i + 1) + "DisplayBuff"))) as BlueprintBuff;
                }
                return;
            }

            var f = new PsychicAssets(cache);
            var wizard = Native<BlueprintCharacterClass>(cache, WizardClassId);
            var wizardBook = Native<BlueprintSpellbook>(cache, WizardSpellbookId);
            var root = Native<BlueprintRoot>(cache, RootId);
            var reachFeat = Native<BlueprintFeature>(cache, ReachSpellFeatId);
            var iconDonor = cache.Load(BlueprintGuid.Parse(ContingencyIconFeatureId)) as BlueprintUnitFact;

            if (root.Progression == null)
                throw new InvalidOperationException("War Weaver native root progression missing.");

            var needReach = new PrerequisiteFeature { name = "WarWeaverRequiresReachSpell", Group = Prerequisite.GroupType.All };
            Set(needReach, "m_Feature", Ref<BlueprintFeatureReference>(reachFeat));

            Class = f.Add(new BlueprintCharacterClass
            {
                LocalizedName = Text(T("Class"), "name", "织奥之梭"),
                LocalizedDescription = Text(T("Class"), "description", ClassDescription),
                LocalizedDescriptionShort = Text(T("Class"), "short", ClassShortDescription),
                SkillPoints = 2,
                PrestigeClass = true,
                HideInUI = false,
                ClassSkills = new[]
                {
                    StatType.SkillKnowledgeWorld,
                    StatType.SkillKnowledgeArcana,
                    StatType.SkillPerception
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
                    new PrerequisiteStatValue { Stat = StatType.SkillKnowledgeWorld, Value = 6 },
                    new PrerequisiteStatValue { Stat = StatType.SkillKnowledgeArcana, Value = 6 },
                    needReach,
                    new PrerequisiteCasterTypeSpellLevel { IsArcane = true, RequiredSpellLevel = 3 },
                    new SkipLevelsForSpellProgression { Levels = new[] { 1 } }
                }
            }, T("ClassAsset"), "", "");

            Set(Class, "HitDie", Get(wizard, "HitDie"));                        // d4
            Set(Class, "m_BaseAttackBonus", Get(wizard, "m_BaseAttackBonus"));   // BABLow (+0..+3)
            Set(Class, "m_FortitudeSave", Get(wizard, "m_FortitudeSave"));       // SavesLow (+0..+1)
            Set(Class, "m_ReflexSave", Get(wizard, "m_ReflexSave"));             // SavesLow (+0..+1)
            Set(Class, "m_WillSave", Get(wizard, "m_WillSave"));                 // SavesHigh (+2..+4)
            foreach (var field in new[] { "m_StartingItems", "m_EquipmentEntities", "m_Difficulty" })
                Set(Class, field, Get(wizard, field));
            Set(Class, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());

            var spellbookSelection = BuildSpellbookSelection(f, cache, wizard, wizardBook);

            var tapestryIcon = PsychicOriginalIcons.Load("EldritchTapestry");
            var quiescentIcon = PsychicOriginalIcons.Load("QuiescentWeaving");

            // 1st level: Eldritch Tapestry persistent toggle
            TapestryBuff = f.Buff(T("TapestryBuff"), "奥法之锦", TapestryDescription);
            if (tapestryIcon != null) Set(TapestryBuff, "m_Icon", tapestryIcon);
            else if (iconDonor?.Icon != null) Set(TapestryBuff, "m_Icon", iconDonor.Icon);
            if (reachFeat.Icon != null && TapestryBuff.Icon == null) Set(TapestryBuff, "m_Icon", reachFeat.Icon);

            var tapestryToggle = f.Add(new BlueprintActivatableAbility
            {
                ActivationType = AbilityActivationType.Immediately,
                DeactivateImmediately = true,
                DoNotTurnOffOnRest = true,
                Group = ActivatableAbilityGroup.None
            }, T("TapestryToggle"), "奥法之锦", TapestryDescription);
            Set(tapestryToggle, "m_Buff", Ref<BlueprintBuffReference>(TapestryBuff));
            Set(tapestryToggle, "m_ActivateWithUnitCommand", UnitCommand.CommandType.Free);
            if (TapestryBuff.Icon != null) Set(tapestryToggle, "m_Icon", TapestryBuff.Icon);

            var tapestryFeature = f.Feature(T("TapestryFeature"), "奥法之锦", TapestryDescription,
                Facts(tapestryToggle));
            tapestryFeature.IsClassFeature = true;
            if (TapestryBuff.Icon != null) Set(tapestryFeature, "m_Icon", TapestryBuff.Icon);

            // 2nd..5th levels: Quiescent Weaving slots 1..4 + parent menu + Release All
            var weavingSlots = BuildQuiescentWeaving(f, quiescentIcon ?? TapestryBuff.Icon, out var slotFeatures);

            // 5th level: Enlarged Tapestry
            EnlargedTapestryFeature = f.Feature(T("EnlargedTapestry"), "增远之锦", EnlargedTapestryDescription);
            EnlargedTapestryFeature.IsClassFeature = true;
            if (reachFeat.Icon != null) Set(EnlargedTapestryFeature, "m_Icon", reachFeat.Icon);

            var entries = Enumerable.Range(1, 5).Select(level =>
            {
                var grant = new List<BlueprintFeatureBase>();
                if (level == 1)
                {
                    grant.Add(spellbookSelection);
                    grant.Add(tapestryFeature);
                }
                if (level == 2)
                {
                    grant.Add(weavingSlots);
                    grant.Add(slotFeatures[0]);
                }
                if (level == 3) grant.Add(slotFeatures[1]);
                if (level == 4) grant.Add(slotFeatures[2]);
                if (level == 5)
                {
                    grant.Add(slotFeatures[3]);
                    grant.Add(EnlargedTapestryFeature);
                }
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
                Ref<BlueprintFeatureBaseReference>(tapestryFeature)
            });
            Set(Class, "m_Progression", Ref<BlueprintProgressionReference>(progression));

            var assets = f.Assets.Values.ToArray();
            f.Enable();
            var existing = assets.Select(bp => cache.Load(bp.AssetGuid)).ToArray();
            for (int i = 0; i < assets.Length; i++)
                if (existing[i] != null && existing[i].GetType() != assets[i].GetType())
                    throw new InvalidOperationException("War Weaver GUID belongs to unexpected content: " + assets[i].AssetGuid);
            if (existing.Any(bp => bp != null) && existing.Any(bp => bp == null))
                throw new InvalidOperationException("War Weaver registration is only partially present.");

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

        private static BlueprintFeatureSelection BuildSpellbookSelection(
            PsychicAssets f,
            BlueprintsCache cache,
            BlueprintCharacterClass wizard,
            BlueprintSpellbook wizardBook)
        {
            var req = new PrerequisiteClassSpellLevel
            {
                name = "WarWeaverWizardSpellLevel3",
                Group = Prerequisite.GroupType.All,
                RequiredSpellLevel = 3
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
                "选择进阶本职业前已有的奥术施法职业。除1级外，每级织奥之梭都会使该职业的{g|Encyclopedia:Caster_Level}施法者等级{/g}、每日法术位与可知法术如同提升1级该职业一般增长。"));
            var templateRefs = new[] { Ref<BlueprintFeatureReference>(wizardTemplate) };
            Set(selection, "m_AllFeatures", templateRefs);
            Set(selection, "m_Features", templateRefs);
            return selection;
        }

        private static BlueprintFeature BuildQuiescentWeaving(
            PsychicAssets f,
            UnityEngine.Sprite icon,
            out BlueprintFeature[] slotFeatures)
        {
            var variantAbilities = new List<BlueprintAbility>();
            var releaseAll = f.Ability(T("ReleaseAll"), "奥法之图：释放全部储存法术", QuiescentDescription,
                AbilityType.Supernatural, UnitCommand.CommandType.Move, AbilityRange.Personal,
                new WarWeaverReleaseAllReady { name = "WarWeaverReleaseAllReady" },
                Run(new WarWeaverReleaseAllAction { name = "WarWeaverReleaseAllAction" }));
            releaseAll.NotOffensive = true;
            releaseAll.SpellResistance = false;
            releaseAll.AvailableMetamagic = 0;
            if (icon != null) Set(releaseAll, "m_Icon", icon);
            variantAbilities.Add(releaseAll);

            slotFeatures = new BlueprintFeature[4];
            for (int i = 0; i < 4; i++)
            {
                int slotIndex = i + 1;
                var displayBuff = f.Buff(T("Slot" + slotIndex + "DisplayBuff"), "奥法之图槽位 " + slotIndex, QuiescentDescription);
                if (icon != null) Set(displayBuff, "m_Icon", icon);
                DisplayBuffs[i] = displayBuff;

                var buff = f.Buff(T("Slot" + slotIndex + "Buff"), "奥法之图槽位 " + slotIndex, QuiescentDescription,
                    new WarWeaverStoredSpell
                    {
                        name = "WarWeaverStoredSpell" + slotIndex,
                        SlotIndex = slotIndex,
                        DisplayBuff = Ref<BlueprintBuffReference>(displayBuff)
                    });
                SetEnum(buff, "m_Flags", "HiddenInUi");
                if (icon != null) Set(buff, "m_Icon", icon);
                SlotBuffs[i] = buff;

                var arm = f.Ability(T("Slot" + slotIndex + "Store"), "奥法之图槽位 " + slotIndex + "：储存下一个法术", QuiescentDescription,
                    AbilityType.Supernatural, UnitCommand.CommandType.Free, AbilityRange.Personal,
                    new WarWeaverSlotReady { name = "WarWeaverSlotStoreReady" + slotIndex, Host = Ref<BlueprintBuffReference>(buff), ReleaseMode = false },
                    Run(new WarWeaverSlotAction { name = "WarWeaverSlotStoreAction" + slotIndex, Host = Ref<BlueprintBuffReference>(buff), Arm = true }));
                arm.NotOffensive = true;
                arm.SpellResistance = false;
                arm.AvailableMetamagic = 0;
                if (icon != null) Set(arm, "m_Icon", icon);

                var release = f.Ability(T("Slot" + slotIndex + "Release"), "奥法之图槽位 " + slotIndex + "：释放储存法术", QuiescentDescription,
                    AbilityType.Supernatural, UnitCommand.CommandType.Move, AbilityRange.Personal,
                    new WarWeaverSlotReady { name = "WarWeaverSlotReleaseReady" + slotIndex, Host = Ref<BlueprintBuffReference>(buff), ReleaseMode = true },
                    Run(new WarWeaverSlotAction { name = "WarWeaverSlotReleaseAction" + slotIndex, Host = Ref<BlueprintBuffReference>(buff), Arm = false }));
                release.NotOffensive = true;
                release.SpellResistance = false;
                release.AvailableMetamagic = 0;
                if (icon != null) Set(release, "m_Icon", icon);

                variantAbilities.Add(arm);
                variantAbilities.Add(release);

                var applySlot = Apply(buff, 0, fromSpell: false);
                applySlot.Permanent = true;
                applySlot.IsNotDispelable = true;
                slotFeatures[i] = f.Feature(T("Slot" + slotIndex + "Feature"), "奥法之图（槽位 " + slotIndex + "）", QuiescentDescription,
                    new AddFactContextActions
                    {
                        name = "WarWeaverSlotGrant" + slotIndex,
                        Activated = Actions(applySlot),
                        Deactivated = Actions(),
                        NewRound = Actions()
                    });
                slotFeatures[i].IsClassFeature = true;
                if (icon != null) Set(slotFeatures[i], "m_Icon", icon);
            }

            var variantsComp = new AbilityVariants { name = "WarWeaverQuiescentVariants" };
            Set(variantsComp, "m_Variants", variantAbilities.Select(Ref<BlueprintAbilityReference>).ToArray());
            var parent = f.Ability(T("QuiescentMenu"), "奥法之图", QuiescentDescription,
                AbilityType.Supernatural, UnitCommand.CommandType.Move, AbilityRange.Personal, variantsComp);
            parent.NotOffensive = true;
            parent.SpellResistance = false;
            if (icon != null) Set(parent, "m_Icon", icon);
            foreach (var child in variantAbilities)
                Set(child, "m_Parent", Ref<BlueprintAbilityReference>(parent));

            var parentFeature = f.Feature(T("QuiescentWeaving"), "奥法之图", QuiescentDescription,
                Facts(parent));
            parentFeature.IsClassFeature = true;
            if (icon != null) Set(parentFeature, "m_Icon", icon);
            return parentFeature;
        }

        internal static int WeaverLevel(UnitDescriptor unit)
        {
            if (unit == null || Class == null) return 0;
            return unit.Progression.GetClassLevel(Class);
        }

        internal static bool TapestryActive(UnitDescriptor unit)
        {
            if (unit == null || TapestryBuff == null) return false;
            return unit.Buffs.Enumerable.Any(b => b.Blueprint == TapestryBuff && b.IsActive && b.IsTurnedOn && !b.IsSuppressed);
        }

        internal static bool HasArmedSlot(UnitDescriptor unit)
        {
            if (unit?.Buffs == null) return false;
            foreach (var buff in unit.Buffs.Enumerable)
            {
                if (buff?.GetComponent<WarWeaverStoredSpell>() == null || !buff.IsTurnedOn || buff.IsSuppressed) continue;
                var state = WarWeaverStoredSpell.State(buff);
                if (state.Armed && state.Spell == null) return true;
            }
            return false;
        }

        // Dynamic check: respects any external/mod capability (such as Share Spells)
        // that alters a Personal spell's TargetAnchor/Range to allow targeting allies.
        internal static bool EligibleForTapestry(AbilityData ability, bool ignoreToggle = false)
        {
            if (ProbingEligibility || ability == null) return false;
            var bp = ability.Blueprint;
            if (bp == null || bp.Type != AbilityType.Spell || bp.HasVariants) return false;
            var caster = ability.Caster;
            if (caster == null || ability.Spellbook == null) return false;
            if (!ability.Spellbook.Blueprint.IsArcane || ability.Spellbook.Blueprint.IsAlchemist) return false;
            if (ability.SourceItem != null) return false;

            int wwLevel = WeaverLevel(caster);
            if (wwLevel <= 0) return false;
            if (!ignoreToggle && !TapestryActive(caster)) return false;
            if (ability.SpellLevel < 0 || ability.SpellLevel > wwLevel) return false;

            // Exclude AoE / point-targeted / summoning / hostile-only spells
            if (bp.CanTargetPoint || bp.GetComponent<IAbilityAoERadiusProvider>() != null) return false;
            if (bp.GetComponents<AbilityEffectRunAction>().Any(c =>
                PsychicRemainingDisciplines01458.Graph(c.Actions).OfType<ContextActionSpawnMonster>().Any()))
                return false;

            // Allow spells that can target friends (or allies) and are not primarily hostile
            if (bp.CanTargetEnemies && bp.EffectOnEnemy == AbilityEffectOnUnit.Harmful && !bp.CanTargetFriends)
                return false;
            if (bp.CanTargetEnemies && !bp.CanTargetFriends && bp.EffectOnAlly != AbilityEffectOnUnit.Helpful)
                return false;

            // Dynamic check for self-only spells: evaluate native/other-mod TargetAnchor & Range
            // without WarWeaver's own TargetAnchor patch re-entering.
            ProbingEligibility = true;
            try
            {
                var anchor = ability.TargetAnchor;
                if (anchor == AbilityTargetAnchor.Owner)
                    return false;
                if (anchor == AbilityTargetAnchor.Point)
                    return false;
                if (!bp.CanTargetFriends && ability.Range == AbilityRange.Personal)
                    return false;
            }
            finally
            {
                ProbingEligibility = false;
            }

            return true;
        }

        internal static Feet TapestryRadius(AbilityData ability)
        {
            bool enlarged = EnlargedTapestryFeature != null && ability?.Caster != null && ability.Caster.HasFact(EnlargedTapestryFeature);
            var range = ability?.Blueprint?.Range ?? AbilityRange.Touch;
            if (ability != null && range == AbilityRange.Personal)
                range = AbilityRange.Touch; // Personal converted to touch by Share Spells etc.

            if (enlarged)
            {
                switch (range)
                {
                    case AbilityRange.Touch: return 30.Feet();  // Touch -> Close
                    case AbilityRange.Close: return 40.Feet();  // Close -> Medium
                    case AbilityRange.Medium: return 50.Feet(); // Medium -> Long
                }
            }

            switch (range)
            {
                case AbilityRange.Touch: return 10.Feet();
                case AbilityRange.Close: return 30.Feet();
                case AbilityRange.Medium: return 40.Feet();
                case AbilityRange.Long: return 50.Feet();
                case AbilityRange.Unlimited: return 50.Feet();
                case AbilityRange.Custom: return ability.Blueprint.CustomRange.Value > 0 ? ability.Blueprint.CustomRange : 10.Feet();
                default: return 10.Feet();
            }
        }

        internal static List<UnitEntityData> CollectAlliesInTapestry(UnitEntityData caster, AbilityData ability)
        {
            var result = new List<UnitEntityData>();
            if (caster == null || ability == null) return result;
            float meters = TapestryRadius(ability).Meters;
            result.Add(caster);
            foreach (var unit in Game.Instance.State.Units)
            {
                if (unit == null || unit == caster || unit.State.IsDead || unit.State.Features.IsUntargetable) continue;
                if (!caster.IsAlly(unit)) continue;
                if (unit.DistanceTo(caster) <= meters)
                    result.Add(unit);
            }
            return result;
        }

        // ---------- Harmony hooks for Eldritch Tapestry ----------

        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.TargetAnchor), MethodType.Getter)]
        private static class TapestryTargetAnchorPatch
        {
            [HarmonyPostfix, HarmonyPriority(Priority.Last)]
            private static void Postfix(AbilityData __instance, ref AbilityTargetAnchor __result)
            {
                if (ProbingEligibility) return;
                if (HasArmedSlot(__instance?.Caster)) return;
                if (EligibleForTapestry(__instance))
                    __result = AbilityTargetAnchor.Owner;
            }
        }

        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.CanTarget))]
        private static class TapestryCanTargetPatch
        {
            [HarmonyPrefix, HarmonyPriority(Priority.Last)]
            private static bool Prefix(AbilityData __instance, TargetWrapper __0, ref bool __result)
            {
                if (ProbingEligibility || HasArmedSlot(__instance?.Caster) || !EligibleForTapestry(__instance)) return true;
                __result = __0?.Unit == __instance.Caster?.Unit;
                return false;
            }
        }

        private static readonly ConditionalWeakTable<AbilityExecutionContext, object> TapestryContexts =
            new ConditionalWeakTable<AbilityExecutionContext, object>();
        private static readonly ConditionalWeakTable<AbilityExecutionContext, UnitEntityData> TapestryCurrentTarget =
            new ConditionalWeakTable<AbilityExecutionContext, UnitEntityData>();

        [HarmonyPatch(typeof(AbilityExecutionProcess), "ProcessRoutine")]
        private static class TapestryProcessPatch
        {
            private static bool Prefix(AbilityExecutionProcess __instance, ref IEnumerator<object> __result)
            {
                var ctx = __instance?.Context;
                if (ctx?.Ability == null || ctx.MaybeCaster == null) return true;
                if (ReleasedContexts.TryGetValue(ctx, out _)) return true;
                if (HasArmedSlot(ctx.Ability.Caster) && EligibleForTapestry(ctx.Ability, ignoreToggle: true)) return true;
                if (!EligibleForTapestry(ctx.Ability)) return true;

                __result = RunTapestryProcess(ctx);
                return false;
            }
        }

        private static IEnumerator<object> RunTapestryProcess(AbilityExecutionContext context)
        {
            EventBus.RaiseEvent<IAbilityExecutionProcessHandler>(h => h.HandleExecutionProcessStart(context));
            TapestryContexts.GetValue(context, _ => new object());

            var deliverBp = context.Ability.GetDeliverBlueprint();
            var applyEffect = deliverBp?.GetComponent<AbilityApplyEffect>() ?? context.AbilityBlueprint.GetComponent<AbilityApplyEffect>();
            if (applyEffect is AbilityEffectStickyTouch sticky && sticky.TouchDeliveryAbility != null)
                applyEffect = sticky.TouchDeliveryAbility.GetComponent<AbilityApplyEffect>();

            var allies = CollectAlliesInTapestry(context.MaybeCaster, context.Ability);
            if (applyEffect != null)
            {
                foreach (var ally in allies)
                {
                    if (ally == null || ally.State.IsDead) continue;
                    TapestryCurrentTarget.Remove(context);
                    TapestryCurrentTarget.Add(context, ally);
                    var target = new TargetWrapper(ally);
                    EventBus.RaiseEvent<IApplyAbilityEffectHandler>(h => h.OnTryToApplyAbilityEffect(context, target));
                    applyEffect.Apply(context, target);
                    EventBus.RaiseEvent<IApplyAbilityEffectHandler>(h => h.OnAbilityEffectAppliedToTarget(context, target));
                    Rulebook.Trigger(new RuleApplySpell(RuleApplySpell.PlaceType.After, context, context.Ability, target));
                }
                TapestryCurrentTarget.Remove(context);
            }

            EventBus.RaiseEvent<IAbilityExecutionProcessHandler>(h => h.HandleExecutionProcessEnd(context));
            yield break;
        }

        // Redirect ToCaster buffs (from Personal spells unlocked via Share Spells) to each ally
        [HarmonyPatch(typeof(ContextActionApplyBuff), nameof(ContextActionApplyBuff.GetBuffTarget))]
        private static class TapestryBuffTargetPatch
        {
            [HarmonyPostfix, HarmonyPriority(Priority.Last)]
            private static void Postfix(ContextActionApplyBuff __instance, MechanicsContext __0, ref UnitEntityData __result)
            {
                if (!__instance.ToCaster) return;
                if (__0 is AbilityExecutionContext root && TapestryCurrentTarget.TryGetValue(root, out var ally) && ally != null)
                    __result = ally;
            }
        }

        // ---------- Harmony hooks for Quiescent Weaving capture ----------

        private static readonly ConditionalWeakTable<AbilityExecutionContext, object> CapturedContexts =
            new ConditionalWeakTable<AbilityExecutionContext, object>();
        private static readonly ConditionalWeakTable<AbilityExecutionContext, object> ReleasedContexts =
            new ConditionalWeakTable<AbilityExecutionContext, object>();

        internal static void MarkReleased(AbilityExecutionContext context, UnitEntityData target = null)
        {
            if (context == null) return;
            ReleasedContexts.GetValue(context, _ => new object());
            if (target != null)
            {
                TapestryCurrentTarget.Remove(context);
                TapestryCurrentTarget.Add(context, target);
            }
        }

        [HarmonyPatch(typeof(AbilityExecutionProcess), "DoApplyEffect")]
        private static class CaptureDoApplyPatch
        {
            [HarmonyPriority(Priority.First)]
            private static bool Prefix(AbilityExecutionContext __0) => TryCapture(__0);
        }

        [HarmonyPatch(typeof(AbilityEffectRunAction), nameof(AbilityEffectRunAction.Apply))]
        private static class CaptureRunActionPatch
        {
            [HarmonyPriority(Priority.First)]
            private static bool Prefix(AbilityExecutionContext __0) => TryCapture(__0);
        }

        [HarmonyPatch(typeof(AbilityEffectStickyTouch), nameof(AbilityEffectStickyTouch.Apply))]
        private static class CaptureStickyTouchPatch
        {
            [HarmonyPriority(Priority.First)]
            private static bool Prefix(AbilityExecutionContext __0) => TryCapture(__0);
        }

        private static bool TryCapture(AbilityExecutionContext context)
        {
            if (context == null) return true;
            if (CapturedContexts.TryGetValue(context, out _)) return false;
            if (ReleasedContexts.TryGetValue(context, out _) || TapestryContexts.TryGetValue(context, out _)) return true;
            if (context.Ability?.Spellbook == null || context.MaybeCaster == null) return true;

            foreach (var buff in context.MaybeCaster.Buffs.Enumerable.ToArray())
            {
                var comp = buff.GetComponent<WarWeaverStoredSpell>();
                if (comp == null || !buff.IsTurnedOn || buff.IsSuppressed) continue;
                var state = WarWeaverStoredSpell.State(buff);
                if (!state.Armed || state.Spell != null) continue;
                if (!EligibleForTapestry(context.Ability, ignoreToggle: true)) continue;

                var rt = buff.Components.Single(x => x.SourceBlueprintComponent is WarWeaverStoredSpell);
                using (rt.RequestEventContext())
                    comp.Capture(context);
                CapturedContexts.Add(context, new object());
                return false;
            }
            return true;
        }

        [HarmonyPatch(typeof(AbilityData), "get_Spellbook")]
        private static class ButtonSpellbookPatch
        {
            private static bool Prefix(AbilityData __instance, ref Spellbook __result)
            {
                if (__instance?.Blueprint?.Type != AbilityType.Supernatural) return true;
                if (__instance.Blueprint.GetComponent<WarWeaverSlotReady>() == null &&
                    __instance.Blueprint.GetComponent<WarWeaverReleaseAllReady>() == null)
                    return true;
                __result = null;
                return false;
            }
        }
    }

    public sealed class WarWeaverStoredSpellData
    {
        [JsonProperty] public bool Armed;
        [JsonProperty] public AbilityData Spell;
        [JsonProperty] public AbilityParams Parameters;
    }

    public sealed class WarWeaverStoredBuffUIData : IUIDataProvider
    {
        private readonly string m_Name;
        private readonly string m_Description;
        private readonly UnityEngine.Sprite m_Icon;
        private readonly string m_Acronym;

        public WarWeaverStoredBuffUIData(int slotIndex, AbilityData spell, UnityEngine.Sprite fallbackIcon)
        {
            m_Name = $"奥法之图槽位 {slotIndex}：{spell.Name}";
            m_Description = spell.Description;
            m_Icon = spell.Icon ?? fallbackIcon;
            m_Acronym = spell.NameForAcronym;
        }

        public string Name => m_Name;
        public string Description => m_Description;
        public UnityEngine.Sprite Icon => m_Icon;
        public string NameForAcronym => m_Acronym;
    }

    [TypeId("d1c00000000000000000000000000027")]
    public sealed class WarWeaverStoredSpell : UnitBuffComponentDelegate<WarWeaverStoredSpellData>
    {
        public int SlotIndex;
        public BlueprintBuffReference DisplayBuff;

        internal static Buff Find(UnitEntityData owner, BlueprintBuff bp)
            => owner?.Buffs.Enumerable.FirstOrDefault(b => b.Blueprint == bp && b.IsTurnedOn && !b.IsSuppressed);

        internal static WarWeaverStoredSpellData State(Buff b)
            => b.Components.Single(c => c.SourceBlueprintComponent is WarWeaverStoredSpell).GetData<WarWeaverStoredSpellData>();

        internal void Arm()
        {
            if (Data.Spell != null) return;
            bool next = !Data.Armed;
            foreach (var b in Owner.Buffs.Enumerable.ToArray())
                if (b.GetComponent<WarWeaverStoredSpell>() != null)
                    State(b).Armed = false;
            Data.Armed = next;
        }

        internal void Capture(AbilityExecutionContext context)
        {
            Data.Spell = new AbilityData(context.Ability, context.Ability.Blueprint);
            Data.Parameters = context.Params.Clone();
            Data.Armed = false;
            SyncDisplayBuff();
        }

        internal void Release(UnitEntityData caster)
        {
            var stored = Data.Spell;
            var parameters = Data.Parameters;
            Data.Spell = null;
            Data.Parameters = null;
            Data.Armed = false;
            RemoveDisplayBuff();
            if (stored == null || parameters == null || caster == null) return;

            var deliverBp = stored.Blueprint.GetComponent<AbilityEffectStickyTouch>()?.TouchDeliveryAbility ?? stored.Blueprint;
            var spell = new AbilityData(deliverBp, stored.Caster)
            {
                MetamagicData = SnapshotMetamagic(stored, parameters),
                SaveSpellbookSlot = true,
                OverrideCasterLevel = parameters.CasterLevel,
                OverrideDC = parameters.DC,
                OverrideSpellLevel = parameters.SpellLevel
            };

            var allies = WarWeaver.CollectAlliesInTapestry(caster, stored);
            foreach (var ally in allies)
            {
                if (ally == null || ally.State.IsDead) continue;
                var cast = new RuleCastSpell(spell, new TargetWrapper(ally)) { IsCutscene = true };
                cast.Context.SetParams(parameters.Clone());
                cast.Context.IsForced = true;
                WarWeaver.MarkReleased(cast.Context, ally);
                Rulebook.Trigger(cast);
            }
        }

        private void SyncDisplayBuff()
        {
            var displayBp = DisplayBuff?.Get();
            if (displayBp == null || Owner == null) return;
            if (Data.Spell == null)
            {
                RemoveDisplayBuff();
                return;
            }
            var existing = Owner.Buffs.GetBuff(displayBp) ?? Owner.Buffs.AddBuff(displayBp, Owner, null);
            if (existing != null)
                existing.UIDataProviderOverride = new WarWeaverStoredBuffUIData(SlotIndex, Data.Spell, displayBp.Icon);
        }

        private void RemoveDisplayBuff()
        {
            var displayBp = DisplayBuff?.Get();
            if (displayBp == null || Owner == null) return;
            var existing = Owner.Buffs.GetBuff(displayBp);
            if (existing != null) existing.Remove();
        }

        protected override void OnActivate() => SyncDisplayBuff();
        protected override void OnPostLoad() => SyncDisplayBuff();

        private static MetamagicData SnapshotMetamagic(AbilityData stored, AbilityParams p)
        {
            var m = stored.MetamagicData?.Clone() ?? new MetamagicData();
            m.Add(p.Metamagic);
            return m;
        }

        protected override void OnDeactivate()
        {
            Data.Armed = false;
            Data.Spell = null;
            Data.Parameters = null;
            RemoveDisplayBuff();
        }
    }

    [TypeId("d1c00000000000000000000000000028")]
    public sealed class WarWeaverSlotReady : BlueprintComponent, IAbilityCasterRestriction
    {
        public BlueprintBuffReference Host;
        public bool ReleaseMode;

        public bool IsCasterRestrictionPassed(UnitEntityData caster)
        {
            var b = WarWeaverStoredSpell.Find(caster, Host?.Get());
            if (b == null) return false;
            var data = WarWeaverStoredSpell.State(b);
            return ReleaseMode ? data.Spell != null : data.Spell == null;
        }

        public string GetAbilityCasterRestrictionUIText()
            => ReleaseMode ? "该奥法之图槽位当前没有储存法术" : "该奥法之图槽位已储存法术";
    }

    [TypeId("d1c00000000000000000000000000029")]
    public sealed class WarWeaverSlotAction : ContextAction
    {
        public BlueprintBuffReference Host;
        public bool Arm;

        public override string GetCaption() => Arm ? "Arm Quiescent Weaving slot" : "Release Quiescent Weaving slot";

        public override void RunAction()
        {
            var caster = Context?.MaybeCaster;
            var b = WarWeaverStoredSpell.Find(caster, Host?.Get());
            if (b == null) return;
            var rt = b.Components.Single(c => c.SourceBlueprintComponent is WarWeaverStoredSpell);
            using (rt.RequestEventContext())
            {
                var comp = (WarWeaverStoredSpell)rt.SourceBlueprintComponent;
                if (Arm) comp.Arm();
                else comp.Release(caster);
            }
        }
    }

    [TypeId("d1c0000000000000000000000000002a")]
    public sealed class WarWeaverReleaseAllReady : BlueprintComponent, IAbilityCasterRestriction
    {
        public bool IsCasterRestrictionPassed(UnitEntityData caster)
        {
            if (caster == null) return false;
            foreach (var bp in WarWeaver.SlotBuffs)
            {
                if (bp == null) continue;
                var b = WarWeaverStoredSpell.Find(caster, bp);
                if (b != null && WarWeaverStoredSpell.State(b).Spell != null)
                    return true;
            }
            return false;
        }

        public string GetAbilityCasterRestrictionUIText()
            => "没有任何已储存的奥法之图法术";
    }

    [TypeId("d1c0000000000000000000000000002b")]
    public sealed class WarWeaverReleaseAllAction : ContextAction
    {
        public override string GetCaption() => "Release all Quiescent Weaving spells";

        public override void RunAction()
        {
            var caster = Context?.MaybeCaster;
            if (caster == null) return;
            foreach (var bp in WarWeaver.SlotBuffs)
            {
                if (bp == null) continue;
                var b = WarWeaverStoredSpell.Find(caster, bp);
                if (b == null || WarWeaverStoredSpell.State(b).Spell == null) continue;
                var rt = b.Components.Single(c => c.SourceBlueprintComponent is WarWeaverStoredSpell);
                using (rt.RequestEventContext())
                    ((WarWeaverStoredSpell)rt.SourceBlueprintComponent).Release(caster);
            }
        }
    }
}
