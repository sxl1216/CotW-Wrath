// Spheres of Power (魔域体系) core rules, Spell Pool, Casting Traditions, Spheres Spellbook, and runtime hooks.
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
using Kingmaker.Blueprints.Items.Armors;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Controllers.Rest;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.UI.Common;
using Kingmaker.Utility;
using Newtonsoft.Json;
using UnityEngine;
using static CallOfTheWild.Wrath.Prototype.PsychicAssets;

namespace CallOfTheWild.Wrath.Prototype
{
    public enum SphereTier
    {
        Low = 1,
        Mid = 2,
        High = 3
    }

    internal static class SphereIds
    {
        internal const string Destruction = "Destruction";
        internal const string Enhancement = "Enhancement";
        internal const string General = "General";

        internal static readonly string[] AllSpheres = { Destruction, Enhancement, General };

        internal static string DisplayName(string sphereId)
        {
            switch (sphereId)
            {
                case Destruction: return "破坏魔域";
                case Enhancement: return "附魔魔域";
                case General: return "通用能力与专长";
                default: return sphereId ?? "未知魔域";
            }
        }
    }

    internal sealed class SphereTalentEntry
    {
        internal readonly string Token;
        internal readonly string SphereId;
        internal readonly string Name;
        internal readonly string Description;
        internal readonly Func<BlueprintFeature> GetFeature;
        internal readonly Func<UnitDescriptor, bool> MeetsPrereq;

        internal SphereTalentEntry(
            string token,
            string sphereId,
            string name,
            string description,
            Func<BlueprintFeature> getFeature,
            Func<UnitDescriptor, bool> meetsPrereq)
        {
            Token = token;
            SphereId = sphereId;
            Name = name;
            Description = description;
            GetFeature = getFeature;
            MeetsPrereq = meetsPrereq;
        }
    }

    internal static class SphereTalentRegistry
    {
        private static readonly List<SphereTalentEntry> Entries = new List<SphereTalentEntry>();

        internal static void Register(SphereTalentEntry entry)
        {
            if (entry == null || string.IsNullOrEmpty(entry.Token)) return;
            if (!Entries.Any(e => e.Token == entry.Token))
                Entries.Add(entry);
        }

        internal static IReadOnlyList<SphereTalentEntry> AllTalents() => Entries;

        internal static BlueprintFeature FindByToken(string token)
        {
            if (string.IsNullOrEmpty(token)) return null;
            return Entries.FirstOrDefault(e => e.Token == token)?.GetFeature?.Invoke();
        }
    }

    internal sealed class WorkbenchTemplateOption
    {
        internal readonly string Key;
        internal readonly string Label;
        internal readonly string Description;

        internal WorkbenchTemplateOption(string key, string label, string description)
        {
            Key = key;
            Label = label;
            Description = description;
        }
    }

    internal sealed class WorkbenchOptionItem
    {
        internal readonly string Id;
        internal readonly string Label;
        internal readonly string Description;
        internal readonly int ExtraSpCost;

        internal WorkbenchOptionItem(string id, string label, string description, int extraSpCost = 0)
        {
            Id = id;
            Label = label;
            Description = description;
            ExtraSpCost = extraSpCost;
        }
    }

    internal sealed class WorkbenchChoiceGroup
    {
        internal readonly string GroupId;
        internal readonly string Title;
        internal readonly bool IsNullable;
        internal readonly string NullLabel;
        internal readonly IReadOnlyList<WorkbenchOptionItem> Items;

        internal WorkbenchChoiceGroup(
            string groupId,
            string title,
            bool isNullable,
            string nullLabel,
            IReadOnlyList<WorkbenchOptionItem> items)
        {
            GroupId = groupId;
            Title = title;
            IsNullable = isNullable;
            NullLabel = nullLabel;
            Items = items;
        }
    }

    internal interface ISphereWorkbenchProvider
    {
        string SphereId { get; }
        string DisplayName { get; }
        bool IsUnlocked(UnitDescriptor unit);
        SphereAbilityRecipe CreateDefaultRecipe();
        void NormalizeRecipe(UnitDescriptor unit, SphereAbilityRecipe recipe);
        IReadOnlyList<WorkbenchTemplateOption> GetTemplates(UnitDescriptor unit);
        IReadOnlyList<WorkbenchChoiceGroup> GetChoiceGroups(UnitDescriptor unit, SphereAbilityRecipe recipe);
        IReadOnlyList<WorkbenchOptionItem> GetToggleOptions(UnitDescriptor unit, SphereAbilityRecipe recipe);
        int CalculateCost(UnitDescriptor unit, SphereAbilityRecipe recipe);
        bool IsFullRound(UnitDescriptor unit, SphereAbilityRecipe recipe);
        string DescribeRecipe(UnitDescriptor unit, SphereAbilityRecipe recipe);
        Sprite GetIcon(SphereAbilityRecipe recipe);
        int GetCustomSlotCount(string templateKey);
        BlueprintAbility GetCustomSlotBlueprint(string templateKey, int slotIndex);
        void ExecuteRecipe(SphereAbilityRecipe recipe, MechanicsContext context, TargetWrapper target);
    }

    internal static class SphereWorkbenchRegistry
    {
        private static readonly List<ISphereWorkbenchProvider> Providers = new List<ISphereWorkbenchProvider>();

        internal static void RegisterProvider(ISphereWorkbenchProvider provider)
        {
            if (provider == null || string.IsNullOrEmpty(provider.SphereId)) return;
            int idx = Providers.FindIndex(p => p.SphereId == provider.SphereId);
            if (idx >= 0) Providers[idx] = provider;
            else Providers.Add(provider);
        }

        internal static ISphereWorkbenchProvider GetProvider(string sphereId)
        {
            if (string.IsNullOrEmpty(sphereId)) return null;
            return Providers.FirstOrDefault(p => p.SphereId == sphereId);
        }

        internal static IReadOnlyList<ISphereWorkbenchProvider> AllProviders() => Providers;

        internal static IReadOnlyList<ISphereWorkbenchProvider> GetUnlockedProviders(UnitDescriptor unit)
        {
            return Providers.Where(p => unit != null && p.IsUnlocked(unit)).ToList();
        }
    }

    [Serializable]
    public sealed class SphereAbilityRecipe
    {
        [JsonProperty] public string SphereId = SphereIds.Destruction;
        [JsonProperty] public string TemplateKey = "Ray";
        [JsonProperty] public int BorderIndex = 0;
        [JsonProperty] public int BorderColorIndex = 0;
        [JsonProperty] public Dictionary<string, string> Selections = new Dictionary<string, string>();
        [JsonProperty] public HashSet<string> Flags = new HashSet<string>();

        public string GetSelection(string key, string defaultValue = "")
        {
            if (Selections == null || string.IsNullOrEmpty(key)) return defaultValue;
            return Selections.TryGetValue(key, out var val) && val != null ? val : defaultValue;
        }

        public void SetSelection(string key, string value)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (Selections == null) Selections = new Dictionary<string, string>();
            Selections[key] = value ?? "";
        }

        public bool HasFlag(string flag)
        {
            return Flags != null && !string.IsNullOrEmpty(flag) && Flags.Contains(flag);
        }

        public void SetFlag(string flag, bool enabled)
        {
            if (string.IsNullOrEmpty(flag)) return;
            if (Flags == null) Flags = new HashSet<string>();
            if (enabled) Flags.Add(flag);
            else Flags.Remove(flag);
        }

        public SphereAbilityRecipe Clone()
        {
            return new SphereAbilityRecipe
            {
                SphereId = SphereId,
                TemplateKey = TemplateKey,
                BorderIndex = BorderIndex,
                BorderColorIndex = BorderColorIndex,
                Selections = Selections != null
                    ? new Dictionary<string, string>(Selections)
                    : new Dictionary<string, string>(),
                Flags = Flags != null
                    ? new HashSet<string>(Flags)
                    : new HashSet<string>()
            };
        }
    }

    [Serializable]
    public sealed class DestructionBlastPreset
    {
        [JsonProperty] public string Name = "破坏轰击";
        [JsonProperty] public string ShapeId = "Ray";          // Ray, Touch, SculptCone, SculptLine, ExplosiveOrb
        [JsonProperty] public string BlastType1 = "Bludgeoning"; // Bludgeoning, Acid, Cold, Electricity, Fire, Force
        [JsonProperty] public string BlastType2 = "";            // Second type when Admixture is used
        [JsonProperty] public bool EnhanceDamage = false;        // +1 SP -> 1d6/CL (min 2d6)
        [JsonProperty] public bool GatherEnergy = false;         // Casting time +1 step -> -1 SP
        [JsonProperty] public int ExtendedRangeSteps = 0;        // 0, 1, 2
        [JsonProperty] public bool ExpandOrb = false;            // ExplosiveOrb +1 SP -> 10ft + 5ft/CL

        public DestructionBlastPreset Clone()
        {
            return new DestructionBlastPreset
            {
                Name = Name,
                ShapeId = ShapeId,
                BlastType1 = BlastType1,
                BlastType2 = BlastType2,
                EnhanceDamage = EnhanceDamage,
                GatherEnergy = GatherEnergy,
                ExtendedRangeSteps = ExtendedRangeSteps,
                ExpandOrb = ExpandOrb
            };
        }
    }

    [Serializable]
    public sealed class RegisteredSphereSpell
    {
        [JsonProperty] public string BlueprintGuid = "";
        [JsonProperty] public string SphereId = SphereIds.Destruction;
        [JsonProperty] public string TemplateKey = "";
        [JsonProperty] public string ShapeId = "Ray";
        [JsonProperty] public int SlotIndex = 0;
        [JsonProperty] public int Circle = 1; // 0..10
        [JsonProperty] public string CustomName = "破坏轰击";
        [JsonProperty] public DestructionBlastPreset Preset = new DestructionBlastPreset();
        [JsonProperty] public SphereAbilityRecipe Recipe;

        public SphereAbilityRecipe GetEffectiveRecipe()
        {
            if (Recipe != null) return Recipe;
            var p = Preset ?? new DestructionBlastPreset();
            string shape = !string.IsNullOrEmpty(TemplateKey) ? TemplateKey : (!string.IsNullOrEmpty(ShapeId) ? ShapeId : p.ShapeId);
            var r = new SphereAbilityRecipe
            {
                SphereId = string.IsNullOrEmpty(SphereId) ? SphereIds.Destruction : SphereId,
                TemplateKey = string.IsNullOrEmpty(shape) ? "Ray" : shape
            };
            r.SetSelection("BlastType1", string.IsNullOrEmpty(p.BlastType1) ? "Bludgeoning" : p.BlastType1);
            r.SetSelection("BlastType2", p.BlastType2 ?? "");
            r.SetFlag("EnhanceDamage", p.EnhanceDamage);
            r.SetFlag("GatherEnergy", p.GatherEnergy);
            r.SetFlag("ExpandOrb", p.ExpandOrb);
            return r;
        }

        public RegisteredSphereSpell Clone()
        {
            return new RegisteredSphereSpell
            {
                BlueprintGuid = BlueprintGuid,
                SphereId = SphereId,
                TemplateKey = TemplateKey,
                ShapeId = ShapeId,
                SlotIndex = SlotIndex,
                Circle = Circle,
                CustomName = CustomName,
                Preset = Preset != null ? Preset.Clone() : new DestructionBlastPreset(),
                Recipe = Recipe != null ? Recipe.Clone() : null
            };
        }
    }

    public enum SphereCastingType
    {
        Arcane = 0,
        Divine = 1,
        Psychic = 2
    }

    [TypeId("b7a1c0014d9a4c1b8e21a00100000001")]
    public sealed class UnitPartSpheres : UnitPart, IUnitPartSurviveRespec
    {
        // Tradition & Boons/Drawbacks
        [JsonProperty] public bool TraditionLocked = false;
        [JsonProperty] public StatType CastingAbility = StatType.Intelligence;
        [JsonProperty] public bool IsArcane = true;
        [JsonProperty] public SphereCastingType? CastingType = null;
        [JsonProperty] public bool VerbalCasting = true;
        [JsonProperty] public int SomaticRank = 2;          // 0, 1, 2
        [JsonProperty] public bool PreparedCaster = true;
        [JsonProperty] public bool EmotionalCasting = false;
        [JsonProperty] public bool BoonEmpowered = false;
        [JsonProperty] public bool BoonDeathful = false;

        // Prepared SP allocations (active until next rest vs pending for next rest)
        [JsonProperty] public Dictionary<string, int> PreparedAllocations = new Dictionary<string, int>();
        [JsonProperty] public Dictionary<string, int> PendingPreparedAllocations = null;
        [JsonProperty] public Dictionary<string, int> PreparedSpent = new Dictionary<string, int>();

        // Talents learned via Workbench
        [JsonProperty] public List<string> LearnedTalents = new List<string>();

        // Registered custom spells in SpheresSpellbook
        [JsonProperty] public List<RegisteredSphereSpell> RegisteredSpells = new List<RegisteredSphereSpell>();

        // Active workbench draft preset & generic draft recipes
        [JsonProperty] public List<DestructionBlastPreset> BlastPresets = new List<DestructionBlastPreset>();
        [JsonProperty] public int ActivePresetIndex = 0;
        [JsonProperty] public Dictionary<string, SphereAbilityRecipe> DraftRecipes = new Dictionary<string, SphereAbilityRecipe>();

        public bool ShouldSurviveRespec => true;

        public void CopyAfterRespec(UnitEntityData toUnit)
        {
            if (toUnit == null) return;
            var restored = toUnit.Ensure<UnitPartSpheres>();
            // On respec, unlock tradition & clear learned talents/registered spells so player can re-build cleanly
            restored.TraditionLocked = false;
            restored.CastingAbility = CastingAbility;
            restored.IsArcane = IsArcane;
            restored.CastingType = CastingType;
            restored.VerbalCasting = VerbalCasting;
            restored.SomaticRank = SomaticRank;
            restored.PreparedCaster = PreparedCaster;
            restored.EmotionalCasting = EmotionalCasting;
            restored.BoonEmpowered = BoonEmpowered;
            restored.BoonDeathful = BoonDeathful;
            restored.PreparedAllocations = new Dictionary<string, int>();
            restored.PendingPreparedAllocations = new Dictionary<string, int>();
            restored.PreparedSpent = new Dictionary<string, int>();
            restored.LearnedTalents = new List<string>();
            restored.RegisteredSpells = new List<RegisteredSphereSpell>();
            restored.BlastPresets = BlastPresets != null
                ? BlastPresets.Select(p => p.Clone()).ToList()
                : new List<DestructionBlastPreset>();
            restored.ActivePresetIndex = ActivePresetIndex;
            restored.DraftRecipes = new Dictionary<string, SphereAbilityRecipe>();
        }

        internal SphereAbilityRecipe GetDraftRecipe(UnitDescriptor unit, ISphereWorkbenchProvider provider)
        {
            if (provider == null) return new SphereAbilityRecipe();
            if (DraftRecipes == null) DraftRecipes = new Dictionary<string, SphereAbilityRecipe>();
            if (!DraftRecipes.TryGetValue(provider.SphereId, out var recipe) || recipe == null)
            {
                recipe = provider.CreateDefaultRecipe();
                DraftRecipes[provider.SphereId] = recipe;
            }
            provider.NormalizeRecipe(unit, recipe);
            return recipe;
        }

        public SphereCastingType GetCastingType()
        {
            if (CastingType.HasValue) return CastingType.Value;
            return IsArcane ? SphereCastingType.Arcane : SphereCastingType.Divine;
        }

        public void SetCastingType(SphereCastingType type)
        {
            CastingType = type;
            IsArcane = (type == SphereCastingType.Arcane);
        }

        public bool IsPreparedCaster => PreparedCaster;

        public int GetDrawbackCount()
        {
            int count = 0;
            if (VerbalCasting) count += 1;
            count += Math.Max(0, Math.Min(2, SomaticRank));
            if (PreparedCaster) count += 1;
            if (EmotionalCasting) count += 1;
            return count;
        }

        public int GetBoonCount()
        {
            int count = 0;
            if (BoonEmpowered) count += 1;
            if (BoonDeathful) count += 1;
            return count;
        }

        public int GetUnspentDrawbackCount()
        {
            return Math.Max(0, GetDrawbackCount() - GetBoonCount() * 2);
        }

        public void ApplyWizardStandardPreset()
        {
            CastingAbility = StatType.Intelligence;
            SetCastingType(SphereCastingType.Arcane);
            VerbalCasting = true;
            SomaticRank = 2;
            PreparedCaster = true;
            EmotionalCasting = false;
            BoonEmpowered = false;
            BoonDeathful = false;
        }

        public DestructionBlastPreset GetActivePreset()
        {
            EnsurePresets();
            if (ActivePresetIndex < 0 || ActivePresetIndex >= BlastPresets.Count)
                ActivePresetIndex = 0;
            return BlastPresets[ActivePresetIndex];
        }

        public void EnsurePresets()
        {
            if (BlastPresets == null) BlastPresets = new List<DestructionBlastPreset>();
            if (BlastPresets.Count == 0)
            {
                BlastPresets.Add(new DestructionBlastPreset
                {
                    Name = "基础射线轰击",
                    ShapeId = "Ray",
                    BlastType1 = "Bludgeoning"
                });
            }
            if (RegisteredSpells == null) RegisteredSpells = new List<RegisteredSphereSpell>();
            if (LearnedTalents == null) LearnedTalents = new List<string>();
        }

        public RegisteredSphereSpell FindRegisteredSpell(BlueprintGuid guid)
        {
            if (RegisteredSpells == null) return null;
            string s = guid.ToString();
            return RegisteredSpells.FirstOrDefault(x => string.Equals(x.BlueprintGuid, s, StringComparison.OrdinalIgnoreCase));
        }

        public int GetAllocated(string sphereId)
        {
            if (PreparedAllocations == null || string.IsNullOrEmpty(sphereId)) return 0;
            return PreparedAllocations.TryGetValue(sphereId, out int v) ? Math.Max(0, v) : 0;
        }

        public int GetSpent(string sphereId)
        {
            if (PreparedSpent == null || string.IsNullOrEmpty(sphereId)) return 0;
            return PreparedSpent.TryGetValue(sphereId, out int v) ? Math.Max(0, v) : 0;
        }

        public int GetTotalAllocated()
        {
            if (PreparedAllocations == null) return 0;
            int sum = 0;
            foreach (var kv in PreparedAllocations) sum += Math.Max(0, kv.Value);
            return sum;
        }

        public int GetRemainingPrepared(string sphereId)
        {
            return Math.Max(0, GetAllocated(sphereId) - GetSpent(sphereId));
        }

        public bool SetAllocation(string sphereId, int amount, int maxPool)
        {
            if (string.IsNullOrEmpty(sphereId)) return false;
            if (PreparedAllocations == null) PreparedAllocations = new Dictionary<string, int>();
            int currentOther = GetTotalAllocated() - GetAllocated(sphereId);
            int clamped = Math.Max(0, Math.Min(amount, Math.Max(0, maxPool - currentOther)));
            PreparedAllocations[sphereId] = clamped;
            return true;
        }

        public void EnsurePendingAllocations()
        {
            if (PendingPreparedAllocations != null) return;
            PendingPreparedAllocations = new Dictionary<string, int>();
            if (PreparedAllocations != null)
            {
                foreach (var kv in PreparedAllocations)
                    PendingPreparedAllocations[kv.Key] = Math.Max(0, kv.Value);
            }
        }

        public int GetPendingAllocated(string sphereId)
        {
            EnsurePendingAllocations();
            if (string.IsNullOrEmpty(sphereId)) return 0;
            return PendingPreparedAllocations.TryGetValue(sphereId, out int v) ? Math.Max(0, v) : 0;
        }

        public int GetTotalPendingAllocated()
        {
            EnsurePendingAllocations();
            int sum = 0;
            foreach (var kv in PendingPreparedAllocations) sum += Math.Max(0, kv.Value);
            return sum;
        }

        public bool SetPendingAllocation(string sphereId, int amount, int maxPool)
        {
            if (string.IsNullOrEmpty(sphereId)) return false;
            EnsurePendingAllocations();
            int currentOther = GetTotalPendingAllocated() - GetPendingAllocated(sphereId);
            int clamped = Math.Max(0, Math.Min(amount, Math.Max(0, maxPool - currentOther)));
            PendingPreparedAllocations[sphereId] = clamped;
            return true;
        }

        public bool HasPendingAllocationChanges()
        {
            EnsurePendingAllocations();
            foreach (var sid in SphereIds.AllSpheres)
            {
                if (GetAllocated(sid) != GetPendingAllocated(sid))
                    return true;
            }
            return false;
        }

        public void RecordPreparedSpend(string sphereId, int amount)
        {
            if (amount <= 0 || string.IsNullOrEmpty(sphereId)) return;
            if (PreparedSpent == null) PreparedSpent = new Dictionary<string, int>();
            PreparedSpent[sphereId] = GetSpent(sphereId) + amount;
        }

        public void ResetOnRest(int maxPool)
        {
            if (PreparedSpent == null) PreparedSpent = new Dictionary<string, int>();
            PreparedSpent.Clear();
            if (PreparedAllocations == null) PreparedAllocations = new Dictionary<string, int>();
            if (PendingPreparedAllocations != null)
            {
                PreparedAllocations.Clear();
                foreach (var kv in PendingPreparedAllocations)
                    PreparedAllocations[kv.Key] = Math.Max(0, kv.Value);
            }
            int total = GetTotalAllocated();
            if (total > maxPool)
            {
                int excess = total - maxPool;
                foreach (var key in PreparedAllocations.Keys.ToArray())
                {
                    if (excess <= 0) break;
                    int cur = PreparedAllocations[key];
                    int take = Math.Min(cur, excess);
                    PreparedAllocations[key] = cur - take;
                    excess -= take;
                }
            }
            else if (total == 0 && maxPool > 0 && Owner != null && SpheresCore.HasDestructionSphere(Owner))
            {
                PreparedAllocations[SphereIds.Destruction] = maxPool;
            }
            PendingPreparedAllocations = new Dictionary<string, int>(PreparedAllocations);
        }
    }

    [AllowedOn(typeof(BlueprintAbility), false)]
    [TypeId("b7a1c0014d9a4c1b8e21a00100000002")]
    public sealed class SphereAbilityComponent : BlueprintComponent
    {
        public string SphereId = SphereIds.Destruction;
        public bool IsDestructiveBlast = false;
        public bool IsCustomRegisteredSlot = false;
        public string SlotShapeId = "Ray";
        public int SlotIndex = -1;
    }

    [AllowedOn(typeof(BlueprintFeature), false)]
    [TypeId("b7a1c0014d9a4c1b8e21a00100000003")]
    public sealed class SphereFirstLevelGrantComponent : UnitFactComponentDelegate, IOwnerGainLevelHandler
    {
        protected override void OnActivate() => Sync();
        protected override void OnPostLoad() => Sync();
        public void HandleUnitGainLevel() => Sync();

        private void Sync()
        {
            if (Owner == null) return;
            var part = Owner.Ensure<UnitPartSpheres>();
            part.EnsurePresets();

            SpheresRules.EnsureSpheresSpellbook(Owner.Descriptor);

            // Re-sync learned talents from UnitPartSpheres
            if (part.LearnedTalents != null)
            {
                foreach (var token in part.LearnedTalents)
                {
                    var feat = SphereTalentRegistry.FindByToken(token) ?? SphereDestruction.FindTalentByToken(token);
                    if (feat != null && !Owner.HasFact(feat))
                        Owner.AddFact(feat);
                }
            }

            int maxPool = SpheresRules.GetSpellPoolMax(Owner.Descriptor);
            if (part.TraditionLocked && part.GetTotalAllocated() == 0 && maxPool > 0)
            {
                part.SetAllocation(SphereIds.Destruction, maxPool, maxPool);
                part.EnsurePendingAllocations();
                if (part.GetTotalPendingAllocated() == 0)
                    part.SetPendingAllocation(SphereIds.Destruction, maxPool, maxPool);
            }
        }
    }

    internal static class SpheresRules
    {
        private static readonly Dictionary<BlueprintGuid, SphereTier> ClassTiers = new Dictionary<BlueprintGuid, SphereTier>();

        internal static void RegisterClass(BlueprintCharacterClass cls, SphereTier tier)
        {
            if (cls != null) ClassTiers[cls.AssetGuid] = tier;
        }

        internal static void EnsureSpheresSpellbook(UnitDescriptor unit)
        {
            if (unit == null || SpheresCore.SpheresSpellbook == null) return;
            if (!IsSpherecaster(unit)) return;

            var sb = unit.DemandSpellbook(SpheresCore.SpheresSpellbook);
            if (sb == null) return;

            // Ensure base level >= 1 so save/load & Spellbook UI never treat it as empty/uninitialized
            if (sb.RawBaseLevel < 1)
                sb.AddBaseLevel();

            if (SpheresCore.HasDestructionSphere(unit) && SphereDestruction.BlastParent != null && !sb.IsKnown(SphereDestruction.BlastParent))
                sb.AddKnown(0, SphereDestruction.BlastParent, false);

            if (SpheresCore.HasEnhancementSphere(unit) && SphereEnhancement.EnhanceParent != null && !sb.IsKnown(SphereEnhancement.EnhanceParent))
                sb.AddKnown(0, SphereEnhancement.EnhanceParent, false);

            var part = unit.Unit?.Get<UnitPartSpheres>();
            if (part?.RegisteredSpells != null)
            {
                foreach (var reg in part.RegisteredSpells)
                {
                    if (reg == null) continue;
                    var recipe = reg.GetEffectiveRecipe();
                    var provider = SphereWorkbenchRegistry.GetProvider(recipe.SphereId);
                    var bp = provider?.GetCustomSlotBlueprint(recipe.TemplateKey, reg.SlotIndex)
                             ?? SphereDestruction.GetCustomSlotBlueprint(reg.ShapeId, reg.SlotIndex);
                    if (bp != null && !sb.IsKnown(bp))
                        sb.AddKnown(Math.Max(0, Math.Min(10, reg.Circle)), bp, false);
                }
            }
        }

        internal static bool IsSpherecaster(UnitDescriptor unit)
            => GetTotalSphereClassLevel(unit) > 0;

        internal static int GetTotalSphereClassLevel(UnitDescriptor unit)
        {
            if (unit?.Progression == null) return 0;
            int total = 0;
            foreach (var cd in unit.Progression.Classes)
            {
                if (cd?.CharacterClass == null) continue;
                if (ClassTiers.ContainsKey(cd.CharacterClass.AssetGuid))
                    total += cd.Level;
            }
            return total;
        }

        internal static int GetMSB(UnitDescriptor unit) => GetTotalSphereClassLevel(unit);

        internal static int GetMSD(UnitDescriptor unit) => 11 + GetMSB(unit);

        internal static int GetTotalTalentPoints(UnitDescriptor unit)
        {
            if (unit?.Progression == null || !IsSpherecaster(unit)) return 0;
            int total = 2; // First spherecasting class level grants 2 bonus magic talents
            if (Incanter.Class != null)
            {
                int incLv = unit.Progression.GetClassLevel(Incanter.Class);
                if (incLv > 0)
                    total += incLv + (incLv + 1) / 2; // 1 per level + 1 at odd levels
            }
            if (SpheresCore.ExtraMagicTalentFeat != null)
            {
                var extra = unit.Progression.Features.GetFact(SpheresCore.ExtraMagicTalentFeat);
                if (extra != null) total += extra.GetRank();
            }
            return total;
        }

        internal static int GetSpentTalentPoints(UnitDescriptor unit)
        {
            var part = unit?.Unit?.Get<UnitPartSpheres>();
            return part?.LearnedTalents?.Count ?? 0;
        }

        internal static int GetRemainingTalentPoints(UnitDescriptor unit)
            => Math.Max(0, GetTotalTalentPoints(unit) - GetSpentTalentPoints(unit));

        internal static bool LearnTalent(UnitEntityData unit, string token, BlueprintFeature feat)
        {
            if (unit?.Descriptor == null || feat == null) return false;
            if (GetRemainingTalentPoints(unit.Descriptor) <= 0) return false;
            var part = unit.Ensure<UnitPartSpheres>();
            part.EnsurePresets();
            if (part.LearnedTalents.Contains(token) && feat.Ranks <= 1) return false;
            int currentCount = part.LearnedTalents.Count(t => t == token);
            if (currentCount >= feat.Ranks) return false;
            part.LearnedTalents.Add(token);
            unit.AddFact(feat);
            return true;
        }

        internal static int GetBaseCasterLevel(UnitDescriptor unit)
        {
            if (unit?.Progression == null) return 0;
            int quarters = 0;
            int totalLevels = 0;
            foreach (var cd in unit.Progression.Classes)
            {
                if (cd?.CharacterClass == null) continue;
                if (!ClassTiers.TryGetValue(cd.CharacterClass.AssetGuid, out var tier)) continue;
                totalLevels += cd.Level;
                switch (tier)
                {
                    case SphereTier.High: quarters += cd.Level * 4; break;
                    case SphereTier.Mid: quarters += cd.Level * 3; break;
                    case SphereTier.Low: quarters += cd.Level * 2; break;
                }
            }
            if (totalLevels <= 0) return 0;
            int cl = Math.Max(1, quarters / 4);

            // Tradition Boons: Empowered Abilities & Deathful Magic (performance bonus -> take highest)
            var part = unit.Unit?.Get<UnitPartSpheres>();
            if (part != null)
            {
                int boonBonus = 0;
                if (part.BoonEmpowered)
                {
                    int curSp = GetCurrentSpellPoints(unit);
                    int maxSp = GetSpellPoolMax(unit);
                    if (curSp <= 0) boonBonus = Math.Max(boonBonus, 2);
                    else if (curSp <= maxSp / 2) boonBonus = Math.Max(boonBonus, 1);
                }
                if (part.BoonDeathful && unit.Unit?.Stats?.HitPoints != null)
                {
                    int maxHp = Math.Max(1, unit.Unit.Stats.HitPoints.ModifiedValue);
                    int curHp = Math.Max(0, unit.Unit.HPLeft);
                    if (curHp <= maxHp / 4) boonBonus = Math.Max(boonBonus, 2);
                    else if (curHp <= maxHp / 2) boonBonus = Math.Max(boonBonus, 1);
                }
                cl += boonBonus;
            }
            return cl;
        }

        internal static int GetSphereCasterLevel(UnitDescriptor unit, string sphereId)
        {
            if (unit == null || !IsSpherecaster(unit)) return 0;
            int cl = GetBaseCasterLevel(unit);
            if (sphereId == SphereIds.Destruction && SpheresCore.DestructionFocusFeature != null && unit.HasFact(SpheresCore.DestructionFocusFeature))
                cl += 1;
            if (sphereId == SphereIds.Destruction && Incanter.DestructionSpecFeature != null && unit.HasFact(Incanter.DestructionSpecFeature))
                cl += 1;
            return Math.Max(1, cl);
        }

        internal static StatType GetCastingAbility(UnitDescriptor unit)
        {
            var part = unit?.Unit?.Get<UnitPartSpheres>();
            return part != null ? part.CastingAbility : StatType.Intelligence;
        }

        internal static int GetCastingModifier(UnitDescriptor unit)
        {
            if (unit?.Stats == null) return 0;
            var stat = GetCastingAbility(unit);
            return (unit.Stats.GetStat(stat) as ModifiableValueAttributeStat)?.Bonus ?? 0;
        }

        internal static int GetSphereDC(UnitDescriptor unit, string sphereId)
        {
            return 10 + GetSphereCasterLevel(unit, sphereId) / 2 + GetCastingModifier(unit);
        }

        internal static int GetUnspentDrawbackPoolBonus(int unspentDrawbacks, int totalSphereLevels)
        {
            if (unspentDrawbacks <= 0 || totalSphereLevels <= 0) return 0;
            switch (unspentDrawbacks)
            {
                case 1: return 1 + totalSphereLevels / 6;
                case 2: return 1 + totalSphereLevels / 3;
                case 3: return (totalSphereLevels + 1) / 2;
                case 4: return 1 + (totalSphereLevels * 2) / 3;
                default: return totalSphereLevels; // 5+ drawbacks: +1 per spherecaster level
            }
        }

        internal static int GetPreviewSpellPoolMax(UnitDescriptor unit)
        {
            if (unit == null) return 0;
            int totalLevels = GetTotalSphereClassLevel(unit);
            if (totalLevels <= 0) return 0;
            int cam = GetCastingModifier(unit);
            var part = unit.Unit?.Get<UnitPartSpheres>();
            int unspentDrawbacks = part != null ? part.GetUnspentDrawbackCount() : 4; // Default Wizard preset has 4 unspent drawbacks
            int traditionBonus = GetUnspentDrawbackPoolBonus(unspentDrawbacks, totalLevels);
            return Math.Max(1, totalLevels + cam + traditionBonus);
        }

        internal static int GetSpellPoolMax(UnitDescriptor unit)
        {
            if (unit == null) return 0;
            var part = unit.Unit?.Get<UnitPartSpheres>();
            if (part == null || !part.TraditionLocked) return 0;
            return GetPreviewSpellPoolMax(unit);
        }

        internal static int GetCurrentSpellPoints(UnitDescriptor unit)
        {
            if (unit?.Resources == null || SpheresCore.SpellPoolResource == null) return 0;
            var part = unit.Unit?.Get<UnitPartSpheres>();
            if (part == null || !part.TraditionLocked) return 0;
            return unit.Resources.GetResourceAmount(SpheresCore.SpellPoolResource);
        }

        internal static bool HasEnoughSP(UnitDescriptor unit, string sphereId, int cost)
        {
            if (cost <= 0) return true;
            if (unit == null || SpheresCore.SpellPoolResource == null) return false;
            if (unit.Resources.GetResourceAmount(SpheresCore.SpellPoolResource) < cost) return false;
            var part = unit.Unit?.Get<UnitPartSpheres>();
            if (part != null && part.IsPreparedCaster)
            {
                if (part.GetRemainingPrepared(sphereId) < cost) return false;
            }
            return true;
        }

        internal static bool SpendSP(UnitDescriptor unit, string sphereId, int cost)
        {
            if (cost <= 0) return true;
            if (!HasEnoughSP(unit, sphereId, cost)) return false;
            unit.Resources.Spend(SpheresCore.SpellPoolResource, cost);
            var part = unit.Unit?.Get<UnitPartSpheres>();
            if (part != null && part.IsPreparedCaster)
                part.RecordPreparedSpend(sphereId, cost);
            return true;
        }

        internal static bool IsSphereAbility(BlueprintAbility bp)
            => bp?.GetComponent<SphereAbilityComponent>() != null;

        internal static int GetSingleMetamagicCost(UnitDescriptor unit, Metamagic metamagic)
        {
            if (metamagic == Metamagic.Heighten || metamagic == 0) return 0;
            int cost = metamagic.DefaultCost();
            var features = unit?.Unit?.State?.Features;
            if (features != null &&
                ((metamagic == Metamagic.Empower && (bool)features.FavoriteMetamagicEmpower) ||
                 (metamagic == Metamagic.Maximize && (bool)features.FavoriteMetamagicMaximize) ||
                 (metamagic == Metamagic.Quicken && (bool)features.FavoriteMetamagicQuicken) ||
                 (metamagic == Metamagic.Reach && (bool)features.FavoriteMetamagicReach) ||
                 (metamagic == Metamagic.Extend && (bool)features.FavoriteMetamagicExtend) ||
                 (metamagic == Metamagic.Selective && (bool)features.FavoriteMetamagicSelective) ||
                 (metamagic == Metamagic.Bolstered && (bool)features.FavoriteMetamagicBolstered) ||
                 (metamagic == Metamagic.Persistent && (bool)features.FavoriteMetamagicPersistent) ||
                 (metamagic == Metamagic.Piercing && (bool)features.FavoriteMetamagicPiercing) ||
                 (metamagic == Metamagic.Intensified && (bool)features.FavoriteMetamagicIntensified)))
            {
                cost--;
            }
            if (metamagic != Metamagic.CompletelyNormal)
                cost = Math.Max(0, cost);
            return cost;
        }

        internal static int GetMetamagicCount(AbilityData ability)
        {
            if (ability?.MetamagicData == null || !ability.MetamagicData.NotEmpty) return 0;
            uint mask = (uint)(ability.MetamagicData.MetamagicMask & ~Metamagic.Heighten);
            int count = 0;
            while (mask != 0)
            {
                count += (int)(mask & 1u);
                mask >>= 1;
            }
            return count;
        }

        [ThreadStatic]
        internal static bool s_CalculatingMetamagicSpCost;

        [ThreadStatic]
        internal static int? s_TooltipOverrideCL;

        [ThreadStatic]
        internal static int? s_TooltipOverrideDC;

        [ThreadStatic]
        internal static bool s_InTooltipParams;

        internal static int GetMetamagicExtraSpCost(AbilityData ability)
        {
            if (ability?.MetamagicData == null || !ability.MetamagicData.NotEmpty) return 0;
            uint mask = (uint)(ability.MetamagicData.MetamagicMask & ~Metamagic.Heighten);
            if (mask == 0) return 0;

            var sb = ability.Spellbook ?? ability.Caster?.GetSpellbook(SpheresCore.SpheresSpellbook);
            if (sb != null && ability.Blueprint != null)
            {
                var applied = new List<Metamagic>();
                for (int bit = 0; bit < 31; bit++)
                {
                    uint flag = 1u << bit;
                    if ((mask & flag) != 0)
                        applied.Add((Metamagic)flag);
                }
                if (applied.Count > 0)
                {
                    bool prev = s_CalculatingMetamagicSpCost;
                    s_CalculatingMetamagicSpCost = true;
                    try
                    {
                        var rule = Kingmaker.RuleSystem.Rulebook.Trigger(
                            new RuleApplyMetamagic(sb, ability.Blueprint, applied, 0, 0));
                        return Math.Max(0, rule.Result.SpellLevelCost);
                    }
                    finally
                    {
                        s_CalculatingMetamagicSpCost = prev;
                    }
                }
            }

            int total = 0;
            for (int bit = 0; bit < 31; bit++)
            {
                uint flag = 1u << bit;
                if ((mask & flag) != 0)
                    total += GetSingleMetamagicCost(ability.Caster, (Metamagic)flag);
            }
            return Math.Max(0, total);
        }

        // Action step scale: 0 = Free, 1 = Swift, 2 = Move, 3 = Standard, 4 = Full-Round
        internal static int GetBaseActionStep(AbilityData ability)
        {
            if (ability?.Blueprint == null) return 3;
            var bp = ability.Blueprint;
            var comp = bp.GetComponent<SphereAbilityComponent>();
            if (comp != null && comp.IsDestructiveBlast)
            {
                bool isAura = bp == SphereDestruction.BlastEnergyAura || (comp.IsCustomRegisteredSlot && comp.SlotShapeId == "EnergyAura");
                var unit = ability.Caster;
                if (unit?.Unit != null && SphereDestruction.GatherEnergyTalent != null && unit.HasFact(SphereDestruction.GatherEnergyTalent))
                {
                    var preset = SphereDestruction.ResolvePreset(unit, bp);
                    if (preset?.GatherEnergy == true)
                        return isAura ? 3 : 4;
                }
                if (isAura) return 2;
            }

            if (bp.IsFullRoundAction) return 4;
            switch (bp.ActionType)
            {
                case UnitCommand.CommandType.Free: return 0;
                case UnitCommand.CommandType.Swift: return 1;
                case UnitCommand.CommandType.Move: return 2;
                default: return 3;
            }
        }

        internal static int GetEffectiveActionStep(AbilityData ability)
        {
            int baseStep = GetBaseActionStep(ability);
            int count = GetMetamagicCount(ability);
            if (count <= 0) return Math.Max(1, baseStep);

            bool hasQuicken = ability.HasMetamagic(Metamagic.Quicken);
            int delta = hasQuicken ? (count - 1 - 2) : count;
            return Math.Max(1, Math.Min(4, baseStep + delta));
        }

        internal static string DescribeActionStep(int step)
        {
            switch (step)
            {
                case 0: return "自由动作";
                case 1: return "迅捷动作";
                case 2: return "移动动作";
                case 3: return "标准动作";
                default: return "整轮动作";
            }
        }

        internal static bool RegisterCustomSpellToBook(UnitEntityData unit, int circle, string customName, ISphereWorkbenchProvider provider, SphereAbilityRecipe draft)
        {
            if (unit?.Descriptor == null || provider == null || draft == null || SpheresCore.SpheresSpellbook == null) return false;
            circle = Math.Max(0, Math.Min(10, circle));
            var part = unit.Ensure<UnitPartSpheres>();
            part.EnsurePresets();

            var normalized = draft.Clone();
            provider.NormalizeRecipe(unit.Descriptor, normalized);
            string templateKey = string.IsNullOrEmpty(normalized.TemplateKey) ? "Ray" : normalized.TemplateKey;
            int maxSlots = provider.GetCustomSlotCount(templateKey);
            int freeSlot = -1;
            for (int i = 0; i < maxSlots; i++)
            {
                if (!part.RegisteredSpells.Any(r =>
                {
                    var er = r.GetEffectiveRecipe();
                    return er.SphereId == provider.SphereId && er.TemplateKey == templateKey && r.SlotIndex == i;
                }))
                {
                    freeSlot = i;
                    break;
                }
            }
            if (freeSlot < 0) return false;

            var bp = provider.GetCustomSlotBlueprint(templateKey, freeSlot);
            if (bp == null) return false;

            unit.Descriptor.DemandSpellbook(SpheresCore.SpheresSpellbook);
            var sb = unit.Descriptor.GetSpellbook(SpheresCore.SpheresSpellbook);
            if (sb == null) return false;

            var entry = new RegisteredSphereSpell
            {
                BlueprintGuid = bp.AssetGuid.ToString(),
                SphereId = provider.SphereId,
                TemplateKey = templateKey,
                ShapeId = templateKey,
                SlotIndex = freeSlot,
                Circle = circle,
                CustomName = string.IsNullOrWhiteSpace(customName) ? provider.DisplayName : customName.Trim(),
                Recipe = normalized
            };
            part.RegisteredSpells.Add(entry);
            sb.RemoveSpell(bp);
            sb.AddKnown(circle, bp, true);
            EventBus.RaiseEvent<ISpellBookCustomSpell>(h => h.AddSpellHandler(new AbilityData(bp, sb, circle)));
            return true;
        }

        internal static bool RegisterCustomSpellToBook(UnitEntityData unit, int circle, string customName, DestructionBlastPreset draft)
        {
            if (draft == null) return false;
            var provider = SphereWorkbenchRegistry.GetProvider(SphereIds.Destruction);
            if (provider == null) return false;
            var r = new SphereAbilityRecipe
            {
                SphereId = SphereIds.Destruction,
                TemplateKey = string.IsNullOrEmpty(draft.ShapeId) ? "Ray" : draft.ShapeId
            };
            r.SetSelection("BlastType1", draft.BlastType1);
            r.SetSelection("BlastType2", draft.BlastType2);
            r.SetFlag("EnhanceDamage", draft.EnhanceDamage);
            r.SetFlag("GatherEnergy", draft.GatherEnergy);
            r.SetFlag("ExpandOrb", draft.ExpandOrb);
            return RegisterCustomSpellToBook(unit, circle, customName, provider, r);
        }

        internal static bool UpdateCustomSpellInBook(
            UnitEntityData unit,
            RegisteredSphereSpell existing,
            int circle,
            string customName,
            ISphereWorkbenchProvider provider,
            SphereAbilityRecipe draft)
        {
            if (existing == null)
                return RegisterCustomSpellToBook(unit, circle, customName, provider, draft);
            if (unit?.Descriptor == null || provider == null || draft == null || SpheresCore.SpheresSpellbook == null) return false;

            circle = Math.Max(0, Math.Min(10, circle));
            var normalized = draft.Clone();
            provider.NormalizeRecipe(unit.Descriptor, normalized);
            string newTemplateKey = string.IsNullOrEmpty(normalized.TemplateKey) ? "Ray" : normalized.TemplateKey;
            var oldRecipe = existing.GetEffectiveRecipe();

            if (oldRecipe.SphereId == provider.SphereId && oldRecipe.TemplateKey == newTemplateKey)
            {
                var bp = provider.GetCustomSlotBlueprint(newTemplateKey, existing.SlotIndex);
                if (bp == null) return false;
                unit.Descriptor.DemandSpellbook(SpheresCore.SpheresSpellbook);
                var sb = unit.Descriptor.GetSpellbook(SpheresCore.SpheresSpellbook);
                if (sb == null) return false;

                int oldCircle = existing.Circle;
                existing.Circle = circle;
                existing.CustomName = string.IsNullOrWhiteSpace(customName) ? provider.DisplayName : customName.Trim();
                existing.Recipe = normalized;
                existing.TemplateKey = newTemplateKey;
                existing.ShapeId = newTemplateKey;

                if (oldCircle != circle || !sb.IsKnown(bp))
                {
                    sb.RemoveSpell(bp);
                    sb.AddKnown(circle, bp, true);
                    EventBus.RaiseEvent<ISpellBookCustomSpell>(h => h.RemoveSpellHandler(new AbilityData(bp, sb, oldCircle)));
                    EventBus.RaiseEvent<ISpellBookCustomSpell>(h => h.AddSpellHandler(new AbilityData(bp, sb, circle)));
                }
                return true;
            }

            // Template changed: allocate new slot first, then remove old slot
            var snapshot = existing.Clone();
            UnregisterCustomSpellFromBook(unit, existing);
            if (!RegisterCustomSpellToBook(unit, circle, customName, provider, normalized))
            {
                // Rollback if no free slot for the new template
                RegisterCustomSpellToBook(unit, snapshot.Circle, snapshot.CustomName, provider, snapshot.GetEffectiveRecipe());
                return false;
            }
            return true;
        }

        internal static void UnregisterCustomSpellFromBook(UnitEntityData unit, RegisteredSphereSpell entry)
        {
            if (unit?.Descriptor == null || entry == null || SpheresCore.SpheresSpellbook == null) return;
            var part = unit.Get<UnitPartSpheres>();
            if (part == null) return;
            part.RegisteredSpells.Remove(entry);
            var recipe = entry.GetEffectiveRecipe();
            var provider = SphereWorkbenchRegistry.GetProvider(recipe.SphereId);
            var bp = provider?.GetCustomSlotBlueprint(recipe.TemplateKey, entry.SlotIndex)
                     ?? SphereDestruction.GetCustomSlotBlueprint(entry.ShapeId, entry.SlotIndex);
            var sb = unit.Descriptor.GetSpellbook(SpheresCore.SpheresSpellbook);
            if (bp != null && sb != null)
            {
                sb.RemoveSpell(bp);
                EventBus.RaiseEvent<ISpellBookCustomSpell>(h => h.RemoveSpellHandler(new AbilityData(bp, sb, entry.Circle)));
            }
        }
    }

    internal static class SpheresCore
    {
        internal const string ModuleName = "Spheres of Power: Core & Wizard Tradition";

        private const string SpellPoolDesc =
            "魔力池（Spell Pool）：魔力池上限等于「域法职业总等级 + 施法主属性调整值 + 通用缺陷奖励魔力点」（至少为 1），每日休息 8 小时恢复。\n" +
            "可在法术书界面点击「魔域工作台 (P)」或直接按 P 打开魔域管理面板，配置魔道源流、分配准备魔力点，并将自定义的魔域能力登录至法术书（0~10 环）。";

        private const string BonusTalentsDesc =
            "所有角色首次获得具备魔域施法能力的职业等级时，额外获得 2 点魔域天赋与 1 个魔道源流（可在魔域工作台 P 中自由定制优势与缺陷）。";

        internal static BlueprintAbilityResource SpellPoolResource { get; private set; }
        internal static BlueprintFeature CasterFoundationFeature { get; private set; }
        internal static BlueprintFeature ExtraMagicTalentFeat { get; private set; }
        internal static BlueprintFeatureSelection MagicTalentSelection { get; private set; }
        internal static BlueprintFeatureSelection ExtraMagicTalentSelection { get; private set; }
        internal static BlueprintFeature DestructionFocusFeature { get; private set; }
        internal static BlueprintSpellbook SpheresSpellbook { get; private set; }

        private static readonly BlueprintGuid[] SilenceBuffIds =
        {
            BlueprintGuid.Parse("e4b8a158e8aabfe41b5e0bd334d8c386"), // ThrowingAxeOfSilenceBuff
            Id("SilenceBuff"),
            BlueprintGuid.Parse("73e09d4c3e3a4d918988a0aae069f372")  // SlaughteringSilenceBuff
        };

        internal static bool HasDestructionSphere(UnitDescriptor unit)
            => unit != null && SphereDestruction.BaseFeature != null && unit.HasFact(SphereDestruction.BaseFeature);

        internal static bool HasEnhancementSphere(UnitDescriptor unit)
            => unit != null && SphereEnhancement.BaseFeature != null && unit.HasFact(SphereEnhancement.BaseFeature);

        internal static void Register(BlueprintsCache cache)
        {
            if (cache.Load(Id("SpheresSpellPoolResource")) is BlueprintAbilityResource existingRes)
            {
                SpellPoolResource = existingRes;
                CasterFoundationFeature = cache.Load(Id("SpheresCasterFoundation")) as BlueprintFeature;
                ExtraMagicTalentFeat = cache.Load(Id("SpheresExtraMagicTalentFeat")) as BlueprintFeature;
                MagicTalentSelection = cache.Load(Id("SpheresMagicTalentSelection")) as BlueprintFeatureSelection;
                ExtraMagicTalentSelection = cache.Load(Id("SpheresExtraMagicTalentSelection")) as BlueprintFeatureSelection;
                DestructionFocusFeature = cache.Load(Id("SpheresFocusDestructionFeat")) as BlueprintFeature;
                SpheresSpellbook = cache.Load(Id("SpheresSpellbook")) as BlueprintSpellbook;
                return;
            }

            var f = new PsychicAssets(cache);
            var iconDonor = cache.Load(BlueprintGuid.Parse("06964d468fde1dc4aa71a92ea04d930d")) as BlueprintUnitFact; // CombatCasting
            var wizardBook = cache.Load(BlueprintGuid.Parse("5a38c9ac8607890409fcb8f6342da6f4")) as BlueprintSpellbook;

            SpellPoolResource = f.Add(new BlueprintAbilityResource(), "SpheresSpellPoolResource", "魔力池", SpellPoolDesc);
            var maxAmt = Get(SpellPoolResource, "m_MaxAmount");
            Set(maxAmt, "BaseValue", 1);
            Set(maxAmt, "m_Class", Array.Empty<BlueprintCharacterClassReference>());
            Set(maxAmt, "m_ClassDiv", Array.Empty<BlueprintCharacterClassReference>());
            Set(maxAmt, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());
            Set(maxAmt, "m_ArchetypesDiv", Array.Empty<BlueprintArchetypeReference>());
            Set(SpellPoolResource, "m_MaxAmount", maxAmt);
            Set(SpellPoolResource, "m_Min", 0);
            SpellPoolResource.LocalizedName = Text("SpheresSpellPoolResource", "name", "魔力池");
            SpellPoolResource.LocalizedDescription = Text("SpheresSpellPoolResource", "description", SpellPoolDesc);
            if (iconDonor?.Icon != null) Set(SpellPoolResource, "m_Icon", iconDonor.Icon);

            // Dedicated Spheres Spellbook (0-10 circles open, spontaneous, no native slot consumption)
            var perDayEntries = Enumerable.Range(0, 21).Select(_ => new SpellsLevelEntry
            {
                Count = new[] { 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9 }
            }).ToArray();
            var perDayTable = f.Add(new BlueprintSpellsTable { Levels = perDayEntries }, "SpheresSpellbookPerDay", "", "");
            var emptyList = f.Add(new BlueprintSpellList { SpellsByLevel = Enumerable.Range(0, 11).Select(l => new SpellLevelList(l)).ToArray() },
                "SpheresSpellbookEmptyList", "", "");
            // BlueprintSpellList.MaxLevel throws InvalidOperationException ("Sequence contains no elements")
            // when HasSpells is true (SpellsByLevel.Length > 0) while all SpellsFiltered lists are empty.
            Set(emptyList, "m_MaxLevel", 10);

            SpheresSpellbook = f.Add(new BlueprintSpellbook
            {
                Name = Text("SpheresSpellbook", "name", "魔域法术书"),
                Spontaneous = true,
                IsArcane = false,
                AllSpellsKnown = false,
                CanCopyScrolls = false,
                CastingAttribute = StatType.Intelligence,
                CantripsType = CantripsType.Cantrips
            }, "SpheresSpellbook", "魔域法术书", "");
            Set(SpheresSpellbook, "m_SpellsPerDay", Ref<BlueprintSpellsTableReference>(perDayTable));
            Set(SpheresSpellbook, "m_SpellList", Ref<BlueprintSpellListReference>(emptyList));

            var grantRes = new AddAbilityResources { name = "SpheresGrantPool", RestoreAmount = true, RestoreOnLevelUp = false };
            Set(grantRes, "m_Resource", Ref<BlueprintAbilityResourceReference>(SpellPoolResource));

            // No icon on passive foundation feature
            CasterFoundationFeature = f.Feature("SpheresCasterFoundation", "魔域施法基础",
                BonusTalentsDesc + "\n\n" + SpellPoolDesc,
                grantRes,
                new SphereFirstLevelGrantComponent { name = "SpheresFirstLevelGrant" });
            CasterFoundationFeature.IsClassFeature = true;
            CasterFoundationFeature.ReapplyOnLevelUp = true;

            // Legacy ExtraMagicTalentFeat (kept for save compatibility)
            ExtraMagicTalentFeat = f.Feature("SpheresExtraMagicTalentFeat", "额外魔域天赋（工作台点数）",
                "你获得 1 点额外魔域天赋点数，可在魔域工作台（P）中使用。此专长可多次选取。",
                new PrerequisiteIncanterOrSpherecaster { name = "ReqSpherecasterForExtraTalent", Group = Prerequisite.GroupType.All });
            ExtraMagicTalentFeat.Ranks = 10;
            ExtraMagicTalentFeat.IsClassFeature = false;
            ExtraMagicTalentFeat.HideInCharacterSheetAndLevelUp = true;

            // Level-up Magic Talent Selection (used by spherecaster class progression)
            MagicTalentSelection = f.Add(new BlueprintFeatureSelection
            {
                Ranks = 35,
                Obligatory = false,
                IsClassFeature = true,
                IgnorePrerequisites = false
            }, "SpheresMagicTalentSelection", "魔域天赋",
                "选择一项新的魔域基础能力或你满足先决条件的魔域天赋。");

            // General Feat: Extra Magic Talent (selection in level-up & feat list)
            ExtraMagicTalentSelection = f.Add(new BlueprintFeatureSelection
            {
                Ranks = 10,
                Obligatory = false,
                IsClassFeature = false,
                IgnorePrerequisites = false,
                Groups = new[] { FeatureGroup.Feat },
                ComponentsArray = new BlueprintComponent[]
                {
                    new PrerequisiteIncanterOrSpherecaster { name = "ReqSpherecasterForExtraTalentSel", Group = Prerequisite.GroupType.All }
                }
            }, "SpheresExtraMagicTalentSelection", "额外魔域天赋",
                "你获得 1 项额外的魔域天赋或新的魔域基础能力（须满足该天赋的先决条件）。此专长可多次选取。");

            foreach (var bp in f.Assets.Values)
                PsychicRepairComponents.UniqueNames(bp);
            f.Enable();
            foreach (var bp in f.Assets.Values)
                if (cache.Load(bp.AssetGuid) == null)
                    cache.AddCachedBlueprint(bp.AssetGuid, bp);

            // Add ExtraMagicTalentSelection to BasicFeatsSelection
            if (cache.Load(BlueprintGuid.Parse(BlueprintRegistration.BasicFeatsId)) is BlueprintFeatureSelection basicFeats)
            {
                var featRef = Ref<BlueprintFeatureReference>(ExtraMagicTalentSelection);
                var all = (BlueprintFeatureReference[])Get(basicFeats, "m_AllFeatures") ?? Array.Empty<BlueprintFeatureReference>();
                if (!all.Any(r => r != null && r.Guid == featRef.Guid))
                    Set(basicFeats, "m_AllFeatures", all.Concat(new[] { featRef }).ToArray());
                var own = (BlueprintFeatureReference[])Get(basicFeats, "m_Features") ?? Array.Empty<BlueprintFeatureReference>();
                if (!own.Any(r => r != null && r.Guid == featRef.Guid))
                    Set(basicFeats, "m_Features", own.Concat(new[] { featRef }).ToArray());
            }
        }

        internal static void SyncTalentSelections()
        {
            var refs = SphereTalentRegistry.AllTalents()
                .Select(t => t.GetFeature?.Invoke())
                .Where(bp => bp != null)
                .GroupBy(bp => bp.AssetGuid)
                .Select(g => Ref<BlueprintFeatureReference>(g.First()))
                .ToArray();

            if (MagicTalentSelection != null)
            {
                Set(MagicTalentSelection, "m_AllFeatures", refs);
                Set(MagicTalentSelection, "m_Features", refs);
            }
            if (ExtraMagicTalentSelection != null)
            {
                Set(ExtraMagicTalentSelection, "m_AllFeatures", refs);
                Set(ExtraMagicTalentSelection, "m_Features", refs);
            }
            if (Incanter.DestructionSpecBonusTalentSelection != null)
            {
                Set(Incanter.DestructionSpecBonusTalentSelection, "m_AllFeatures", refs);
                Set(Incanter.DestructionSpecBonusTalentSelection, "m_Features", refs);
            }
        }

        // ---------- Harmony hooks ----------

        [HarmonyPatch(typeof(BlueprintAbilityResource), nameof(BlueprintAbilityResource.GetMaxAmount))]
        private static class SpellPoolMaxPatch
        {
            private static bool Prefix(BlueprintAbilityResource __instance, UnitDescriptor __0, ref int __result)
            {
                if (SpellPoolResource == null || __instance != SpellPoolResource) return true;
                __result = SpheresRules.GetSpellPoolMax(__0);
                return false;
            }
        }

        [HarmonyPatch(typeof(RestController), nameof(RestController.ApplyRest), new[] { typeof(UnitDescriptor) })]
        private static class SpheresRestPatch
        {
            private static void Postfix(UnitDescriptor __0)
            {
                if (__0?.Unit == null || !SpheresRules.IsSpherecaster(__0)) return;
                var part = __0.Unit.Ensure<UnitPartSpheres>();
                part.ResetOnRest(SpheresRules.GetSpellPoolMax(__0));
            }
        }

        // Keep SpheresSpellbook unlocked up to 10th circle and never block by native spell slots/stats
        [HarmonyPatch(typeof(Spellbook), "GetMaxSpellLevel")]
        private static class SpheresSpellbookMaxLevelPatch
        {
            private static bool Prefix(Spellbook __instance, ref int __result)
            {
                if (SpheresSpellbook == null || __instance?.Blueprint != SpheresSpellbook) return true;
                __result = 10;
                return false;
            }
        }

        [HarmonyPatch(typeof(Spellbook), "SpendInternal")]
        private static class SpheresSpellbookNoSlotSpendPatch
        {
            private static bool Prefix(Spellbook __instance, ref bool __result)
            {
                if (SpheresSpellbook == null || __instance?.Blueprint != SpheresSpellbook) return true;
                __result = true;
                return false;
            }
        }

        [HarmonyPatch(typeof(Spellbook), nameof(Spellbook.GetAvailableForCastSpellCount))]
        private static class SpheresSpellbookAvailableCountPatch
        {
            private static bool Prefix(Spellbook __instance, ref int __result)
            {
                if (SpheresSpellbook == null || __instance?.Blueprint != SpheresSpellbook) return true;
                __result = -1;
                return false;
            }
        }

        [HarmonyPatch(typeof(Spellbook), nameof(Spellbook.GetSpellsPerDay))]
        private static class SpheresSpellbookSpellsPerDayPatch
        {
            private static bool Prefix(Spellbook __instance, ref int __result)
            {
                if (SpheresSpellbook == null || __instance?.Blueprint != SpheresSpellbook) return true;
                __result = 9;
                return false;
            }
        }

        [HarmonyPatch(typeof(Spellbook), nameof(Spellbook.GetSpontaneousSlots))]
        private static class SpheresSpellbookSpontaneousSlotsPatch
        {
            private static bool Prefix(Spellbook __instance, ref int __result)
            {
                if (SpheresSpellbook == null || __instance?.Blueprint != SpheresSpellbook) return true;
                __result = 9;
                return false;
            }
        }

        [HarmonyPatch(typeof(Spellbook), nameof(Spellbook.HasEnoughCastingStat))]
        private static class SpheresSpellbookCastingStatPatch
        {
            private static bool Prefix(Spellbook __instance, ref bool __result)
            {
                if (SpheresSpellbook == null || __instance?.Blueprint != SpheresSpellbook) return true;
                __result = true;
                return false;
            }
        }

        [HarmonyPatch(typeof(Spellbook), nameof(Spellbook.HasEnoughCasterLevel))]
        private static class SpheresSpellbookCasterLevelPatch
        {
            private static bool Prefix(Spellbook __instance, ref bool __result)
            {
                if (SpheresSpellbook == null || __instance?.Blueprint != SpheresSpellbook) return true;
                __result = true;
                return false;
            }
        }

        [HarmonyPatch(typeof(RuleCollectMetamagic), nameof(RuleCollectMetamagic.AddMetamagic))]
        private static class SpheresCollectMetamagicPatch
        {
            private static void Postfix(RuleCollectMetamagic __instance, Feature metamagicFeature)
            {
                if (__instance?.Spell == null || metamagicFeature == null) return;
                bool isSpheres = (SpheresSpellbook != null && __instance.Spellbook?.Blueprint == SpheresSpellbook)
                    || SpheresRules.IsSphereAbility(__instance.Spell);
                if (!isSpheres) return;

                var comp = metamagicFeature.GetComponent<AddMetamagicFeat>();
                if (comp == null) return;

                if (comp.Metamagic == Metamagic.Heighten)
                {
                    __instance.SpellMetamagics.Remove(metamagicFeature);
                    return;
                }

                if (!__instance.SpellMetamagics.Contains(metamagicFeature))
                    __instance.SpellMetamagics.Add(metamagicFeature);
            }
        }

        [HarmonyPatch(typeof(RuleApplyMetamagic), nameof(RuleApplyMetamagic.OnTrigger))]
        private static class SpheresApplyMetamagicPatch
        {
            [HarmonyPriority(Priority.Last)]
            private static void Postfix(RuleApplyMetamagic __instance)
            {
                if (__instance == null || SpheresRules.s_CalculatingMetamagicSpCost) return;
                bool isSpheres = (SpheresSpellbook != null && __instance.Spellbook?.Blueprint == SpheresSpellbook)
                    || SpheresRules.IsSphereAbility(__instance.Spell);
                if (!isSpheres) return;

                __instance.Result.SpellLevelCost = 0;
                __instance.Result.HeightenLevel = 0;
            }
        }

        [HarmonyPatch(typeof(AbilityData), "GetDefaultActionType")]
        private static class SpheresAbilityActionTypePatch
        {
            private static void Postfix(AbilityData __instance, ref UnitCommand.CommandType __result)
            {
                if (!SpheresRules.IsSphereAbility(__instance?.Blueprint)) return;
                int step = SpheresRules.GetEffectiveActionStep(__instance);
                switch (step)
                {
                    case 0:
                        __result = UnitCommand.CommandType.Free;
                        break;
                    case 1:
                        __result = UnitCommand.CommandType.Swift;
                        break;
                    case 2:
                        __result = UnitCommand.CommandType.Move;
                        break;
                    default:
                        __result = UnitCommand.CommandType.Standard;
                        break;
                }
            }
        }

        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.RequireFullRoundAction), MethodType.Getter)]
        private static class SpheresAbilityFullRoundPatch
        {
            private static void Postfix(AbilityData __instance, ref bool __result)
            {
                if (!SpheresRules.IsSphereAbility(__instance?.Blueprint)) return;
                int step = SpheresRules.GetEffectiveActionStep(__instance);
                __result = step >= 4;
            }
        }

        // Dynamic Name / Description / Icon for custom registered spellbook slots
        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.Name), MethodType.Getter)]
        private static class CustomSphereSpellNamePatch
        {
            private static void Postfix(AbilityData __instance, ref string __result)
            {
                var comp = __instance?.Blueprint?.GetComponent<SphereAbilityComponent>();
                if (comp == null || !comp.IsCustomRegisteredSlot || __instance.Caster?.Unit == null) return;
                var reg = __instance.Caster.Unit.Get<UnitPartSpheres>()?.FindRegisteredSpell(__instance.Blueprint.AssetGuid);
                if (reg != null && !string.IsNullOrWhiteSpace(reg.CustomName))
                    __result = reg.CustomName;
            }
        }

        [HarmonyPatch(typeof(UnitDescriptor), nameof(UnitDescriptor.ApplyPostLoadFixes))]
        private static class SpheresSpellbookPostLoadPatch
        {
            private static void Postfix(UnitDescriptor __instance)
            {
                if (__instance == null) return;
                SpheresRules.EnsureSpheresSpellbook(__instance);
            }
        }

        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.Description), MethodType.Getter)]
        private static class CustomSphereSpellDescPatch
        {
            private static void Postfix(AbilityData __instance, ref string __result)
            {
                var comp = __instance?.Blueprint?.GetComponent<SphereAbilityComponent>();
                if (comp == null || __instance.Caster?.Unit == null) return;

                int? prevCl = SpheresRules.s_TooltipOverrideCL;
                int? prevDc = SpheresRules.s_TooltipOverrideDC;
                if (!SpheresRules.s_InTooltipParams)
                {
                    SpheresRules.s_InTooltipParams = true;
                    try
                    {
                        var p = __instance.CalculateParams();
                        if (p != null)
                        {
                            SpheresRules.s_TooltipOverrideCL = p.CasterLevel;
                            SpheresRules.s_TooltipOverrideDC = p.DC;
                        }
                    }
                    catch { }
                    finally
                    {
                        SpheresRules.s_InTooltipParams = false;
                    }
                }

                try
                {
                    if (comp.IsCustomRegisteredSlot)
                    {
                        var reg = __instance.Caster.Unit.Get<UnitPartSpheres>()?.FindRegisteredSpell(__instance.Blueprint.AssetGuid);
                        if (reg != null)
                        {
                            var recipe = reg.GetEffectiveRecipe();
                            var provider = SphereWorkbenchRegistry.GetProvider(recipe.SphereId);
                            if (provider != null)
                                __result = provider.DescribeRecipe(__instance.Caster, recipe);
                            else if (reg.Preset != null)
                                __result = SphereDestruction.DescribePreset(__instance.Caster, reg.Preset, reg.ShapeId);
                        }
                    }

                    if (__instance.MetamagicData != null && __instance.MetamagicData.NotEmpty)
                    {
                        int extraSp = SpheresRules.GetMetamagicExtraSpCost(__instance);
                        string metaList = UIUtilityTexts.GetMetamagicList(__instance.MetamagicData.MetamagicMask);
                        __result = (__result ?? "") +
                            $"\n• 超魔：{metaList}\n• 超魔额外消耗：+{extraSp} SP";
                    }
                }
                finally
                {
                    SpheresRules.s_TooltipOverrideCL = prevCl;
                    SpheresRules.s_TooltipOverrideDC = prevDc;
                }
            }
        }

        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.ShortenedDescription), MethodType.Getter)]
        private static class CustomSphereSpellShortDescPatch
        {
            private static void Postfix(AbilityData __instance, ref string __result)
            {
                var comp = __instance?.Blueprint?.GetComponent<SphereAbilityComponent>();
                if (comp == null || __instance.Caster?.Unit == null) return;
                if (comp.IsCustomRegisteredSlot || (__instance.MetamagicData != null && __instance.MetamagicData.NotEmpty))
                    __result = __instance.Description;
            }
        }

        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.Icon), MethodType.Getter)]
        private static class CustomSphereSpellIconPatch
        {
            private static void Postfix(AbilityData __instance, ref Sprite __result)
            {
                var comp = __instance?.Blueprint?.GetComponent<SphereAbilityComponent>();
                if (comp == null || !comp.IsCustomRegisteredSlot || __instance.Caster?.Unit == null) return;
                var reg = __instance.Caster.Unit.Get<UnitPartSpheres>()?.FindRegisteredSpell(__instance.Blueprint.AssetGuid);
                if (reg != null)
                {
                    var recipe = reg.GetEffectiveRecipe();
                    var provider = SphereWorkbenchRegistry.GetProvider(recipe.SphereId);
                    var icon = provider?.GetIcon(recipe) ?? SphereDestruction.GetBlastIcon(reg.Preset?.BlastType1);
                    if (icon != null) __result = icon;
                }
            }
        }

        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.DecorationBorderNumber), MethodType.Getter)]
        private static class CustomSphereSpellBorderPatch
        {
            private static void Postfix(AbilityData __instance, ref int __result)
            {
                var comp = __instance?.Blueprint?.GetComponent<SphereAbilityComponent>();
                if (comp == null || !comp.IsCustomRegisteredSlot || __instance.Caster?.Unit == null) return;
                var reg = __instance.Caster.Unit.Get<UnitPartSpheres>()?.FindRegisteredSpell(__instance.Blueprint.AssetGuid);
                if (reg != null)
                {
                    var recipe = reg.GetEffectiveRecipe();
                    if (recipe.BorderIndex > 0)
                        __result = recipe.BorderIndex - 1;
                }
            }
        }

        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.DecorationColorNumber), MethodType.Getter)]
        private static class CustomSphereSpellColorPatch
        {
            private static void Postfix(AbilityData __instance, ref int __result)
            {
                var comp = __instance?.Blueprint?.GetComponent<SphereAbilityComponent>();
                if (comp == null || !comp.IsCustomRegisteredSlot || __instance.Caster?.Unit == null) return;
                var reg = __instance.Caster.Unit.Get<UnitPartSpheres>()?.FindRegisteredSpell(__instance.Blueprint.AssetGuid);
                if (reg != null)
                {
                    var recipe = reg.GetEffectiveRecipe();
                    if (recipe.BorderIndex > 0)
                        __result = Math.Max(0, recipe.BorderColorIndex);
                }
            }
        }

        [HarmonyPatch(typeof(RuleCalculateAbilityParams), nameof(RuleCalculateAbilityParams.OnTrigger))]
        private static class SphereAbilityParamsPatch
        {
            private static void Prefix(RuleCalculateAbilityParams __instance)
            {
                var comp = __instance.Spell?.GetComponent<SphereAbilityComponent>();
                if (comp == null || __instance.Initiator?.Descriptor == null) return;
                var unit = __instance.Initiator.Descriptor;
                int cl = SpheresRules.GetSphereCasterLevel(unit, comp.SphereId);
                int dc = SpheresRules.GetSphereDC(unit, comp.SphereId);
                __instance.ReplaceCasterLevel = cl;
                __instance.ReplaceSpellLevel = cl / 2;
                int cam = SpheresRules.GetCastingModifier(unit);
                int expectedBase = 10 + cl / 2 + cam;
                if (dc != expectedBase)
                    __instance.AddBonusDC(dc - expectedBase);

                int msb = SpheresRules.GetMSB(unit);
                if (msb != cl)
                    __instance.AddBonusConcentration(msb - cl);
            }
        }

        [HarmonyPatch(typeof(RuleSpellResistanceCheck), nameof(RuleSpellResistanceCheck.OnTrigger))]
        private static class SphereSpellResistancePatch
        {
            private static void Prefix(RuleSpellResistanceCheck __instance)
            {
                var ability = __instance.Context?.SourceAbility;
                var comp = ability?.GetComponent<SphereAbilityComponent>();
                if (comp == null || __instance.Initiator?.Descriptor == null) return;
                var unit = __instance.Initiator.Descriptor;
                int cl = SpheresRules.GetSphereCasterLevel(unit, comp.SphereId);
                int msb = SpheresRules.GetMSB(unit);
                if (msb != cl)
                    __instance.AddSpellPenetration(msb - cl, ModifierDescriptor.UntypedStackable);
            }
        }

        // Drawback: Verbal Casting (blocked by silence) & Emotional Casting (blocked by negative emotions unless Logical)
        [HarmonyPatch(typeof(AbilityData), "get_IsAvailableForCast")]
        private static class SphereDrawbackAvailabilityPatch
        {
            private static void Postfix(AbilityData __instance, ref bool __result)
            {
                if (!__result || __instance?.Blueprint == null || __instance.Caster?.Unit == null) return;
                if (__instance.Blueprint.GetComponent<SphereAbilityComponent>() == null) return;
                var unit = __instance.Caster.Unit;
                var part = unit.Get<UnitPartSpheres>();
                if (part == null || !part.TraditionLocked)
                {
                    __result = false;
                    return;
                }

                if (part.VerbalCasting)
                {
                    bool silenced = unit.Buffs.Enumerable.Any(b => b.IsTurnedOn && !b.IsSuppressed && SilenceBuffIds.Contains(b.Blueprint.AssetGuid));
                    if (silenced)
                    {
                        __result = false;
                        return;
                    }
                }

                if (part.EmotionalCasting && !__instance.HasMetamagic(PsychicCasting.Logical))
                {
                    if (unit.State.HasCondition(UnitCondition.Frightened))
                    {
                        __result = false;
                        return;
                    }
                    bool emotionBlocked = unit.Buffs.Enumerable.Any(b => !b.IsSuppressed && b.IsTurnedOn &&
                        (((b.Context?.SpellDescriptor ?? SpellDescriptor.None) |
                          (b.Blueprint.GetComponent<SpellDescriptorComponent>()?.Descriptor ?? SpellDescriptor.None)) & PsychicCasting.EmotionBlock) != 0);
                    if (emotionBlocked)
                    {
                        __result = false;
                        return;
                    }
                }
            }
        }

        // Drawback: Verbal Casting breaks stealth; Somatic Casting x1/x2 applies Arcane Spell Failure
        [HarmonyPatch(typeof(RuleCastSpell), nameof(RuleCastSpell.OnTrigger))]
        private static class SphereDrawbackCastPatch
        {
            private static void Prefix(RuleCastSpell __instance)
            {
                var comp = __instance.Spell?.Blueprint?.GetComponent<SphereAbilityComponent>();
                if (comp == null || __instance.Initiator?.Descriptor == null) return;
                var unit = __instance.Initiator;
                var part = unit.Get<UnitPartSpheres>();
                if (part == null) return;

                // Verbal Casting: breaks stealth
                if (part.VerbalCasting && unit.State.IsInStealth)
                {
                    unit.State.IsInStealth = false;
                    unit.Stealth.Clear();
                    if (unit.IsPlayerFaction)
                        unit.Stealth.WantEnterStealth = false;
                }

                // Somatic Casting:
                // 1 rank -> ASF when wearing Medium or Heavy armor
                // 2 ranks -> ASF when wearing any armor or shield
                if (part.SomaticRank > 0)
                {
                    int asf = 0;
                    var armor = unit.Body?.Armor?.MaybeArmor;
                    if (armor != null)
                    {
                        var group = armor.Blueprint.ProficiencyGroup;
                        if (part.SomaticRank >= 2 || group == ArmorProficiencyGroup.Medium || group == ArmorProficiencyGroup.Heavy)
                            asf += armor.Blueprint.ArcaneSpellFailureChance;
                    }
                    if (part.SomaticRank >= 2)
                    {
                        var shield = unit.Body?.SecondaryHand?.MaybeShield;
                        if (shield?.ArmorComponent?.Blueprint != null)
                            asf += shield.ArmorComponent.Blueprint.ArcaneSpellFailureChance;
                    }
                    if (asf > 0)
                    {
                        int roll = Kingmaker.RuleSystem.RulebookEvent.Dice.D100;
                        if (roll <= asf)
                            __instance.SpellFailureChance = 200;
                    }
                }
            }
        }
    }

    [TypeId("b7a1c0014d9a4c1b8e21a00100000004")]
    public sealed class PrerequisiteIncanterOrSpherecaster : Prerequisite
    {
        protected override bool CheckInternal(Kingmaker.UnitLogic.Class.LevelUp.FeatureSelectionState selectionState, UnitDescriptor unit, Kingmaker.UnitLogic.Class.LevelUp.LevelUpState state)
            => unit != null && SpheresRules.IsSpherecaster(unit);

        protected override string GetUITextInternal(UnitDescriptor unit)
            => "需要拥有至少 1 级魔域施法职业等级";
    }
}
