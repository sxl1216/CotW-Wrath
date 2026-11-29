// COTW-0085 Phantom runtime bridge. Contract C-0085-20261115-r1.
// Private serializable master state, identity-checked lifecycle actions,
// native rest/respec integration and bounded private handlers for the
// emotion mechanics that have no native Wrath component. No game or UMM is
// launched here; scene-dependent paths are player-TEST boundaries.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.GameModes;
using Kingmaker.Enums.Damage;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Alignments;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Abilities.Components.TargetCheckers;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Class.LevelUp.Actions;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.UnitLogic.Mechanics.Conditions;
using Kingmaker.UnitLogic.Mechanics.Properties;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.ActivatableAbilities.Restrictions;
using Kingmaker.UnitLogic.Abilities.Components.AreaEffects;
using Kingmaker.Controllers.Rest;
using Kingmaker.Controllers.Rest.State;
using Kingmaker.Controllers.Units;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json;
using Pathfinding;
using static CallOfTheWild.Wrath.Prototype.PsychicAssets;

namespace CallOfTheWild.Wrath.Prototype
{
    // ---- Serialized master state (source of truth for Confined intent) ----
    [TypeId("b7e10085a10045008500850085008521")]
    public sealed class UnitPartPhantom0085 : UnitPart
    {
        [JsonProperty] internal bool Confined;
        [JsonProperty] internal bool IncorporealForm;
        [JsonProperty] internal string Emotion;
        [JsonProperty] internal string PetId;
        [JsonProperty] internal bool PendingManifest;
        [JsonProperty] internal readonly List<EntityFactRef<Feature>> OwnedFocus = new List<EntityFactRef<Feature>>();
        // Old local TEST saves tracked only the blueprint GUID.
        [JsonProperty] internal readonly List<string> GrantedFocus = new List<string>();
        private string lastBindingConflict;
        private string lastRecalledPet;
        private UnityEngine.Vector3 lastRecallAnchor;
        private UnityEngine.Vector3 lastRecallLanding;

        internal bool AtLastRecallLanding(string pet, UnityEngine.Vector3 anchor, UnityEngine.Vector3 position)
            => lastRecalledPet != null && lastRecalledPet == pet &&
                Phantom0085Link.SamePosition(lastRecallAnchor, anchor) &&
                Phantom0085Link.SamePosition(lastRecallLanding, position);

        internal void RememberRecall(string pet, UnityEngine.Vector3 anchor, UnityEngine.Vector3 position)
        {
            lastRecalledPet = pet;
            lastRecallAnchor = anchor;
            lastRecallLanding = position;
        }

        internal void ClearRecall() => lastRecalledPet = null;

        internal UnitEntityData BoundPet(UnitEntityData master)
        {
            if (master == null || master.IsPet || !master.PreviewOf.IsEmpty || string.IsNullOrEmpty(Emotion)) return null;
            var cls = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(Spiritualist0085Ids.Id(Spiritualist0085.RootToken));
            if (cls == null || master.Progression.GetClassLevel(cls) < 1) return null;
            var emotionFact = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Spiritualist0085Ids.Id(Emotion + "Emotion"));
            var fact = emotionFact == null ? null : master.GetFact(emotionFact);
            if (fact == null || !fact.IsTurnedOn) return null;
            var grant = fact.GetComponentWithRuntime<AddPet>();
            var authorized = grant.Runtime == null ? null : grant.GetData<AddPetData>()?.SpawnedPetRef.Value;
            var expected = grant.Component?.Pet;
            if (expected == null) return null;
            var list = master.Get<UnitPartPetMaster>();
            if (list == null) return null;
            UnitEntityData found = null;
            foreach (var reference in list.Pets)
            {
                var petPart = reference.EntityPart;
                if (petPart == null || petPart.Type != Spiritualist0085Ids.PhantomPetType) continue;
                var pet = reference.Entity;
                if (pet == null) return null;
                if (found != null || pet.Blueprint != expected || Phantom0085Marker.EmotionOf(pet) != Emotion ||
                    (authorized != null && pet != authorized) || petPart.Master != master)
                {
                    LogBindingConflict(master, pet, expected);
                    return null;
                }
                if (authorized == null) return null;
                found = pet;
            }
            if (found != null) PetId = found.UniqueId;
            if (found != null) lastBindingConflict = null;
            return found;
        }

        private void LogBindingConflict(UnitEntityData master, UnitEntityData pet, BlueprintUnit expected)
        {
            var identity = Emotion + "/" + pet.UniqueId;
            if (identity == lastBindingConflict) return;
            lastBindingConflict = identity;
            ModEntry.LogSpellDiagnostic($"0085 phantom binding conflict for owner {master.UniqueId}: " +
                $"slot {pet.UniqueId} ({pet.Blueprint?.AssetGuid}) does not match the active {Emotion} source ({expected.AssetGuid}).");
        }
    }

    // ---- Unit marker: only marked units of the reserved type are ours ----
    [TypeId("b7e10085a10045008500850085008501")]
    public sealed class Phantom0085Marker : BlueprintComponent
    {
        public string Emotion;
        internal static bool IsPhantom(UnitEntityData unit)
            => unit?.Blueprint?.GetComponent<Phantom0085Marker>() != null;
        internal static string EmotionOf(UnitEntityData unit)
            => unit?.Blueprint?.GetComponent<Phantom0085Marker>()?.Emotion;
    }

    // ---- Emotion link: owns the master state and the lifecycle events ----
    [TypeId("b7e10085a10045008500850085008502")]
    public sealed class Phantom0085Link : UnitFactComponentDelegate, IAreaHandler, IAreaLoadingStagesHandler,
        IUnitRestHandler, IUnitHandler, IUnitLifeStateChanged, IPetHandler, IGlobalSubscriber
    {
        public string Emotion;

        protected override void OnTurnOn()
        {
            var master = Owner;
            if (master == null || master.IsPet || !master.PreviewOf.IsEmpty) return;
            var part = master.Ensure<UnitPartPhantom0085>();
            part.Emotion = Emotion;
            Reproject(master, part);
            Phantom0085ConsciousnessGrant.RefreshAll(master);
        }

        protected override void OnDeactivate()
        {
            var master = Owner;
            if (IsReapplying) return;
            var part = master?.Get<UnitPartPhantom0085>();
            if (part == null || part.Emotion != Emotion) return;
            var pet = part.BoundPet(master);
            if (pet != null) Phantom0085AuraHygiene.PurgeFromCaster(pet);
            ClearCombatLink(master);
            part.Confined = false;
            part.PendingManifest = false;
            part.PetId = null;
            part.Emotion = null;
            part.ClearRecall();
            Phantom0085ConsciousnessGrant.RefreshAll(master);
        }

        public void OnAreaBeginUnloading() => Owner?.Get<UnitPartPhantom0085>()?.ClearRecall();
        public void OnAreaDidLoad() { }
        public void OnAreaScenesLoaded() { }
        public void OnAreaLoadingComplete()
        {
            var master = Owner;
            var part = master?.Get<UnitPartPhantom0085>();
            if (part?.Emotion == Emotion) Reproject(master, part);
        }

        public void HandleUnitRest(UnitEntityData unit)
        {
            if (unit != Owner) return;
            var part = unit.Get<UnitPartPhantom0085>();
            if (part == null || part.Emotion != Emotion) return;
            // Completed rest releases living confinement (original RemoveOnRest).
            var pet = part.BoundPet(unit);
            ClearBonded(unit);
            if (Alive(pet) && part.Confined)
            {
                part.PendingManifest = true;
            }
            Reproject(unit, part);
            Phantom0085ConsciousnessGrant.RefreshAll(unit);
        }

        public void HandleUnitSpawned(UnitEntityData unit) { }
        public void HandleAddPet(UnitEntityData master, UnitEntityData pet)
        {
            if (master == Owner && Phantom0085Marker.EmotionOf(pet) == Emotion)
            {
                var part = master.Get<UnitPartPhantom0085>();
                if (part?.Emotion == Emotion) Reproject(master, part);
            }
        }
        public void HandleRemovePet(UnitEntityData master, UnitEntityData pet)
        {
            if (master == Owner) ForgetPet(pet);
        }

        public void HandleUnitDestroyed(UnitEntityData unit)
            => ForgetPet(unit);

        private void ForgetPet(UnitEntityData pet)
        {
            var master = Owner;
            var part = master?.Get<UnitPartPhantom0085>();
            if (part?.Emotion != Emotion || !MatchesTrackedPet(part, pet)) return;
            Phantom0085AuraHygiene.PurgeFromCaster(pet);
            part.PetId = null;
            part.Confined = false;
            part.PendingManifest = false;
            part.ClearRecall();
            ClearCombatLink(master);
            Phantom0085ConsciousnessGrant.RefreshAll(master);
        }

        private static bool MatchesTrackedPet(UnitPartPhantom0085 part, UnitEntityData pet)
            => part?.PetId != null && pet != null && pet.UniqueId == part.PetId &&
                Phantom0085Marker.EmotionOf(pet) == part.Emotion;

        public void HandleUnitDeath(UnitEntityData unit)
        {
            var master = Owner;
            var part = master?.Get<UnitPartPhantom0085>();
            if (part?.Emotion != Emotion) return;
            if (MatchesTrackedPet(part, unit))
            {
                Phantom0085AuraHygiene.PurgeFromCaster(unit);
                part.Confined = false;
                part.PendingManifest = false;
            }
            else if (!ReferenceEquals(master, unit))
            {
                return;
            }
            ClearCombatLink(master);
            Phantom0085ConsciousnessGrant.RefreshAll(master);
        }

        public void HandleUnitLifeStateChanged(UnitEntityData unit, UnitLifeState prevLifeState)
        {
            var master = Owner;
            if (prevLifeState != UnitLifeState.Dead || master == null || !Alive(unit) || unit.Master != master) return;
            var part = master.Get<UnitPartPhantom0085>();
            if (part?.Emotion == Emotion && part.BoundPet(master) == unit)
                RestoreAfterRecovery(master, unit, part);
        }

        internal static void RestoreAfterRecovery(UnitEntityData master, UnitEntityData pet, UnitPartPhantom0085 part)
        {
            part.Confined = false;
            part.PendingManifest = !SameLocalArea(master, pet) || !master.IsPlayerFaction;
            if (!part.PendingManifest && pet.Get<UnitPartPet>() is UnitPartPet petPart &&
                (petPart.ShouldBeHidden || !pet.IsInGame))
            {
                petPart.SetHidden(false);
                part.PendingManifest = !pet.IsInGame;
            }
            SyncConfinedBuff(master, pet, confined: false);
            Phantom0085FormInitializer.Sync(master);
            Phantom0085ConsciousnessGrant.RefreshAll(master);
        }

        internal static bool CanPlace(UnitEntityData master)
            => Alive(master) && master.IsInGame && master.HoldingState != null &&
               Game.Instance?.CurrentlyLoadedArea != null && !Game.Instance.IsModeActive(GameModeType.GlobalMap);

        internal static bool SameLocalArea(UnitEntityData master, UnitEntityData pet)
            => pet != null && CanPlace(master) && pet.HoldingState == master.HoldingState;

        internal static UnitEntityData ManifestedPet(UnitEntityData master)
        {
            var part = master?.Get<UnitPartPhantom0085>();
            if (part == null || part.Confined) return null;
            var pet = part.BoundPet(master);
            return Alive(pet) && pet.IsInGame && !pet.Get<UnitPartPet>().ShouldBeHidden &&
                SameLocalArea(master, pet) ? pet : null;
        }

        internal static bool TryMoveNearMaster(UnitEntityData master, UnitEntityData pet, bool requireMovement = true)
        {
            var path = AstarPath.active;
            if (!SameLocalArea(master, pet) || !path) return false;
            FreePlaceSelector.PlaceSpawnPlaces(1, 0.5f, master.Position);
            var destination = FreePlaceSelector.GetRelaxedPosition(0, projectOnGround: true);
            var anchor = path.GetNearest(master.Position);
            var nearest = path.GetNearest(destination);
            if (anchor.node?.Walkable != true || nearest.node?.Walkable != true || anchor.node.Area != nearest.node.Area ||
                (nearest.position - destination).sqrMagnitude > 0.25f ||
                (master.Position - destination).sqrMagnitude > 10.Feet().Meters * 10.Feet().Meters)
                return false;
            var before = pet.Position;
            if (SamePosition(before, destination)) return !requireMovement;
            pet.Position = destination;
            return !requireMovement || !SamePosition(before, pet.Position);
        }

        internal static bool SamePosition(UnityEngine.Vector3 from, UnityEngine.Vector3 to)
            => (from - to).sqrMagnitude <= 0.01f;

        internal static void MoveBehindMaster(UnitEntityData master, UnitEntityData pet)
        {
            if (master == null || pet == null || !SameLocalArea(master, pet)) return;
            var dest = master.Position - master.OrientationDirection * 1.2f;
            if ((pet.Position - dest).sqrMagnitude > 0.04f)
                pet.Position = dest;
        }

        internal static void SyncConfinedBuff(UnitEntityData master, UnitEntityData pet, bool confined)
        {
            if (pet == null) return;
            var bp = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(Spiritualist0085Ids.Id("PhantomConfinedBuff"));
            if (bp == null) return;
            var existing = pet.Buffs.GetBuff(bp);
            if (confined)
            {
                if (existing == null)
                    pet.Buffs.AddBuff(bp, master ?? pet, (TimeSpan?)null, AbilityParams.Empty)?.MakePermanent();
            }
            else
            {
                existing?.Remove();
            }
        }

        internal static void SyncFormBuff(UnitEntityData master, UnitEntityData pet, bool incorporeal)
        {
            if (pet == null) return;
            var incorpBp = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(Spiritualist0085Ids.Id("PhantomIncorporealFormEffect"));
            var ectoBp = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(Spiritualist0085Ids.Id("PhantomFormDisplayEctoplasmicBuff"));
            if (incorporeal)
            {
                if (ectoBp != null) pet.Buffs.GetBuff(ectoBp)?.Remove();
                if (incorpBp != null && pet.Buffs.GetBuff(incorpBp) == null)
                    pet.Buffs.AddBuff(incorpBp, master ?? pet, (TimeSpan?)null, AbilityParams.Empty)?.MakePermanent();
            }
            else
            {
                if (incorpBp != null) pet.Buffs.GetBuff(incorpBp)?.Remove();
                if (ectoBp != null && pet.Buffs.GetBuff(ectoBp) == null)
                    pet.Buffs.AddBuff(ectoBp, master ?? pet, (TimeSpan?)null, AbilityParams.Empty)?.MakePermanent();
            }
        }

        internal static void Reproject(UnitEntityData master, UnitPartPhantom0085 part)
        {
            var pet = part.BoundPet(master);
            if (pet == null) return;
            var petPart = pet.Get<UnitPartPet>();
            if (petPart == null) return;
            Phantom0085PetGrant.RefreshAll(master, pet);
            Phantom0085AlignmentSync.Sync(master, pet);
            if (Alive(pet))
            {
                // Keep the phantom in-game even while confined (Time-Stop host state),
                // migrating any legacy save where SetHidden(true) hid the unit.
                if (petPart.ShouldBeHidden || !pet.IsInGame)
                    petPart.SetHidden(false);
                if (part.PendingManifest)
                    ManifestNow(master, pet, part);
                else if (part.Confined)
                {
                    SyncConfinedBuff(master, pet, confined: true);
                    MoveBehindMaster(master, pet);
                }
                else
                {
                    SyncConfinedBuff(master, pet, confined: false);
                }
                Phantom0085FormInitializer.Sync(master);
            }
            Phantom0085BondedAuto.Sync(master);
            Phantom0085ConsciousnessGrant.RefreshAll(master);
        }

        internal static bool ManifestNow(UnitEntityData master, UnitEntityData pet, UnitPartPhantom0085 part)
        {
            var petPart = pet.Get<UnitPartPet>();
            if (petPart == null || !master.IsPlayerFaction)
                return false;
            if (petPart.ShouldBeHidden || !pet.IsInGame)
                petPart.SetHidden(false);
            if (!pet.IsInGame) return false;
            TryMoveNearMaster(master, pet, requireMovement: false);
            part.Confined = false;
            part.PendingManifest = false;
            SyncConfinedBuff(master, pet, confined: false);
            Phantom0085FormInitializer.Sync(master);
            Phantom0085BondedAuto.Sync(master);
            if (master.IsInCombat && !pet.IsInCombat && Alive(pet))
                pet.JoinCombat(true);
            return true;
        }

        internal static Buff BondedEffect(UnitEntityData master)
            => master?.Buffs.Enumerable.FirstOrDefault(b =>
                b.Blueprint.AssetGuid == Spiritualist0085Ids.Id("BondedManifestationEffect"));

        internal static UnitEntityData ConfinedPet(UnitEntityData master)
        {
            var part = master?.Get<UnitPartPhantom0085>();
            if (part?.Confined != true || !Alive(master)) return null;
            var pet = part.BoundPet(master);
            return Alive(pet) ? pet : null;
        }

        internal static void ClearBonded(UnitEntityData master)
        {
            foreach (var token in new[] { "BondedManifestationEffect", "BondedEctoplasmicSubBuff", "BondedIncorporealSubBuff" })
            {
                var bp = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(Spiritualist0085Ids.Id(token));
                if (bp != null) master?.Buffs.GetBuff(bp)?.Remove();
            }
        }

        private static void ClearCombatLink(UnitEntityData master)
        {
            ClearBonded(master);
            foreach (bool spiritualBond in new[] { false, true })
            {
                var ability = ResourcesLibrary.TryGetBlueprint<BlueprintActivatableAbility>(Phantom0085DamageTransfer.OtherToggle(spiritualBond));
                var fact = ability == null ? null : master?.ActivatableAbilities.GetFact(ability);
                if (fact != null && (fact.IsOn || fact.IsStarted))
                {
                    fact.IsOn = false;
                    fact.Stop(forceRemovedBuff: true);
                }
            }
        }

        internal static bool Alive(UnitEntityData pet)
            => pet != null && !pet.Descriptor.State.IsDead && !pet.Descriptor.State.IsFinallyDead;
    }

    // ---- Alignment sync: phantom mirrors the master ----
    [TypeId("b7e10085a10045008500850085008503")]
    public sealed class Phantom0085AlignmentSync : UnitFactComponentDelegate, IAlignmentChangeHandler
    {
        protected override void OnActivate() => Sync();
        private void Sync()
        {
            var master = Owner;
            var part = master?.Get<UnitPartPhantom0085>();
            Sync(master, part?.BoundPet(master));
        }

        internal static void Sync(UnitEntityData master, UnitEntityData pet)
        {
            if (pet != null && pet.Descriptor.Alignment.ValueRaw != master.Descriptor.Alignment.ValueRaw)
                pet.Descriptor.Alignment.Set(master.Descriptor.Alignment.ValueRaw);
        }
        public void HandleAlignmentChange(UnitEntityData unit, Alignment newAlignment, Alignment prevAlignment)
        {
            if (unit == Owner) Sync();
        }
    }

    // ---- Slam dice replacement (native rulebook, bounded to natural slams) ----
    [TypeId("b7e10085a10045008500850085008504")]
    public sealed class Phantom0085SlamDice : UnitFactComponentDelegate, IInitiatorRulebookHandler<RuleCalculateWeaponStats>, IInitiatorRulebookSubscriber
    {
        public bool Large;
        public BlueprintCharacterClassReference PhantomClass;
        private static readonly DiceFormula[] Standard = { new DiceFormula(1, DiceType.D6), new DiceFormula(1, DiceType.D8), new DiceFormula(1, DiceType.D10), new DiceFormula(2, DiceType.D6), new DiceFormula(2, DiceType.D8) };
        private static readonly DiceFormula[] Anger = { new DiceFormula(1, DiceType.D8), new DiceFormula(2, DiceType.D6), new DiceFormula(2, DiceType.D8), new DiceFormula(3, DiceType.D6), new DiceFormula(3, DiceType.D8) };
        internal static DiceFormula Dice(bool large, int rank)
            => (large ? Anger : Standard)[Math.Max(0, Math.Min(rank, Standard.Length - 1))];
        internal static int RankFromLevel(int level) => level <= 0 ? 0 : Math.Max(0, Math.Min(4, (level - 1) / 3));

        public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt)
        {
            var cat = evt.Weapon?.Blueprint?.Category;
            if (cat != WeaponCategory.Slam && cat != WeaponCategory.OtherNaturalWeapons) return;
            var pCls = PhantomClass?.Get() ?? ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(Spiritualist0085Ids.Id("PhantomClass"));
            int level = pCls != null && Owner != null ? Owner.Progression.GetClassLevel(pCls) : (Owner?.Progression.CharacterLevel ?? 1);
            int rank = Math.Max(Context?[AbilityRankType.Default] ?? 0, RankFromLevel(level));
            evt.WeaponDamageDice.Modify(Dice(Large, rank), Fact);
        }
        public void OnEventDidTrigger(RuleCalculateWeaponStats evt) { }
    }

    // ---- Emotion skill ranks equal to phantom class level ----
    [TypeId("b7e10085a10045008500850085008505")]
    public sealed class Phantom0085SkillRanks : UnitFactComponentDelegate, IOwnerGainLevelHandler
    {
        public StatType[] Skills;
        protected override void OnTurnOn() => HandleUnitGainLevel();

        public void HandleUnitGainLevel()
        {
            var unit = Owner;
            if (!Phantom0085Marker.IsPhantom(unit) || Skills == null) return;
            var phantomClass = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(Spiritualist0085Ids.Id("PhantomClass"));
            if (phantomClass == null) return;
            int level = unit.Progression.GetClassLevel(phantomClass);
            foreach (var skill in Skills)
            {
                var value = unit.Stats.GetStat<ModifiableValueSkill>(skill);
                if (value != null && value.BaseValue < level) value.BaseValue = level;
            }
        }
    }

    // ---- Animal companion class exclusion for phantom preview clones ----
    [TypeId("b7e10085a10045008500850085008528")]
    public sealed class Phantom0085NotPhantomPrerequisite : Kingmaker.Blueprints.Classes.Prerequisites.Prerequisite
    {
        protected override bool CheckInternal(
            Kingmaker.UnitLogic.Class.LevelUp.FeatureSelectionState selectionState,
            UnitDescriptor unit,
            Kingmaker.UnitLogic.Class.LevelUp.LevelUpState state)
            => !Phantom0085Marker.IsPhantom(unit?.Unit);

        protected override string GetUITextInternal(UnitDescriptor unit)
            => "Not available to a phantom.";
    }

    // ---- Aura of Fury: reliable +2 to melee attack rolls ----
    [TypeId("b7e10085a10045008500850085008529")]
    public sealed class Phantom0085FuryAttackBonus : UnitBuffComponentDelegate,
        IInitiatorRulebookHandler<RuleCalculateAttackBonusWithoutTarget>, IInitiatorRulebookSubscriber
    {
        public int Bonus;
        public void OnEventAboutToTrigger(RuleCalculateAttackBonusWithoutTarget evt)
        {
            if (Buff.IsTurnedOn && !Buff.IsSuppressed && evt.Initiator == Owner &&
                evt.Weapon?.Blueprint?.IsMelee == true)
                evt.AddModifier(Bonus, Fact, ModifierDescriptor.UntypedStackable);
        }
        public void OnEventDidTrigger(RuleCalculateAttackBonusWithoutTarget evt) { }
    }

    // ---- Power from Despair: +2 attack/damage vs feared targets ----
    [TypeId("b7e10085a10045008500850085008506")]
    public sealed class Phantom0085PowerFromDespair : UnitFactComponentDelegate,
        IInitiatorRulebookHandler<RuleCalculateAttackBonus>, IInitiatorRulebookHandler<RuleCalculateDamage>, IInitiatorRulebookSubscriber
    {
        private sealed class AppliedMark { }
        private static readonly ConditionalWeakTable<RuleCalculateDamage, AppliedMark> Applied =
            new ConditionalWeakTable<RuleCalculateDamage, AppliedMark>();
        private static readonly BlueprintGuid[] Checked =
        {
            BlueprintGuid.Parse(Spiritualist0085Ids.ShakenBuffId),
            BlueprintGuid.Parse(Spiritualist0085Ids.FrightenedBuffId),
            BlueprintGuid.Parse(Spiritualist0085Ids.CrushingDespairBuffId),
            Spiritualist0085Ids.Id("DespairAuraOfDespairEffect"),
            Spiritualist0085Ids.Id("InternalizedDespairAuraOfDespairEffect")
        };
        private static bool HasFear(UnitEntityData target)
        {
            if (target == null) return false;
            var state = target.Descriptor?.State;
            if (state != null && (state.HasCondition(UnitCondition.Shaken) ||
                                  state.HasCondition(UnitCondition.Frightened) ||
                                  state.HasCondition(UnitCondition.Cowering)))
                return true;
            foreach (var buff in target.Buffs.Enumerable)
            {
                if (!buff.IsTurnedOn || buff.IsSuppressed) continue;
                if (Checked.Contains(buff.Blueprint.AssetGuid)) return true;
                var desc = buff.Context?.SpellDescriptor ?? SpellDescriptor.None;
                if ((desc & (SpellDescriptor.Fear | SpellDescriptor.Shaken | SpellDescriptor.Frightened)) != 0)
                    return true;
                var bpDesc = buff.Blueprint.GetComponent<SpellDescriptorComponent>()?.Descriptor ?? SpellDescriptor.None;
                if ((bpDesc & (SpellDescriptor.Fear | SpellDescriptor.Shaken | SpellDescriptor.Frightened)) != 0)
                    return true;
                if (buff.Blueprint.name != null && buff.Blueprint.name.IndexOf("Despair", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }
        public void OnEventAboutToTrigger(RuleCalculateAttackBonus evt)
        {
            if (HasFear(evt.Target)) evt.AddModifier(2, Fact, ModifierDescriptor.UntypedStackable);
        }
        public void OnEventDidTrigger(RuleCalculateAttackBonus evt) { }
        public void OnEventAboutToTrigger(RuleCalculateDamage evt)
        {
            if (evt == null || evt.Initiator != Owner || !HasFear(evt.Target)) return;
            var first = evt.DamageBundle.First;
            if (first == null || Applied.TryGetValue(evt, out _)) return;
            first.AddModifier(2, Fact);
            Applied.Add(evt, new AppliedMark());
        }
        public void OnEventDidTrigger(RuleCalculateDamage evt) { }
    }

    // ---- Zeal: +2 attack/damage vs opposing-alignment targets ----
    [TypeId("b7e10085a10045008500850085008536")]
    public sealed class Phantom0085ZealousJudgment : UnitFactComponentDelegate,
        IInitiatorRulebookHandler<RuleCalculateAttackBonus>, IInitiatorRulebookHandler<RuleCalculateDamage>, IInitiatorRulebookSubscriber
    {
        private sealed class AppliedMark { }
        private static readonly ConditionalWeakTable<RuleCalculateDamage, AppliedMark> Applied =
            new ConditionalWeakTable<RuleCalculateDamage, AppliedMark>();

        private static bool IsOpposingAlignment(UnitEntityData self, UnitEntityData target)
        {
            if (self == null || target == null) return false;
            var a = self.Descriptor.Alignment.ValueRaw;
            var b = target.Descriptor.Alignment.ValueRaw;
            return (a.HasComponent(AlignmentComponent.Good) && b.HasComponent(AlignmentComponent.Evil)) ||
                   (a.HasComponent(AlignmentComponent.Evil) && b.HasComponent(AlignmentComponent.Good)) ||
                   (a.HasComponent(AlignmentComponent.Lawful) && b.HasComponent(AlignmentComponent.Chaotic)) ||
                   (a.HasComponent(AlignmentComponent.Chaotic) && b.HasComponent(AlignmentComponent.Lawful));
        }

        public void OnEventAboutToTrigger(RuleCalculateAttackBonus evt)
        {
            if (IsOpposingAlignment(Owner, evt.Target))
                evt.AddModifier(2, Fact, ModifierDescriptor.UntypedStackable);
        }
        public void OnEventDidTrigger(RuleCalculateAttackBonus evt) { }
        public void OnEventAboutToTrigger(RuleCalculateDamage evt)
        {
            if (evt == null || evt.Initiator != Owner || !IsOpposingAlignment(Owner, evt.Target)) return;
            var first = evt.DamageBundle.First;
            if (first == null || Applied.TryGetValue(evt, out _)) return;
            first.AddModifier(2, Fact);
            Applied.Add(evt, new AppliedMark());
        }
        public void OnEventDidTrigger(RuleCalculateDamage evt) { }
    }

    // ---- Zeal: base critical range increase (applied before Improved Critical doubling) & 11th-level x3 multiplier ----
    [TypeId("b7e10085a10045008500850085008537")]
    public sealed class Phantom0085ZealCritBoost : UnitFactComponentDelegate,
        IInitiatorRulebookHandler<RuleCalculateWeaponStats>, IInitiatorRulebookSubscriber
    {
        public int EdgeBonus;
        public int MultMinLevel;
        public BlueprintCharacterClassReference CasterClass;
        public bool AllowAnyMelee;

        private bool MatchesWeapon(RuleCalculateWeaponStats evt)
        {
            var bp = evt?.Weapon?.Blueprint;
            if (bp == null) return false;
            if (AllowAnyMelee) return bp.IsMelee;
            return bp.Category == WeaponCategory.Slam || bp.Category == WeaponCategory.OtherNaturalWeapons;
        }

        public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt)
        {
            if (evt == null || evt.Initiator != Owner || MultMinLevel <= 0 || !MatchesWeapon(evt)) return;
            var cls = CasterClass?.Get();
            int level = cls != null ? Owner.Progression.GetClassLevel(cls) : (Owner?.Progression.CharacterLevel ?? 0);
            if (level >= MultMinLevel)
                evt.AdditionalCriticalMultiplier.Add(new Modifier(1, Fact));
        }

        public void OnEventDidTrigger(RuleCalculateWeaponStats evt)
        {
            if (evt == null || evt.Initiator != Owner || EdgeBonus <= 0 || !MatchesWeapon(evt)) return;
            evt.CriticalEdgeBonus += EdgeBonus * (evt.DoubleCriticalEdge ? 2 : 1);
        }
    }

    // ---- Zeal: Perfect Guardian (Fast Healing 5 + extra +1 base crit range when master HP < 25%) ----
    [TypeId("b7e10085a10045008500850085008538")]
    public sealed class Phantom0085PerfectGuardian : UnitFactComponentDelegate,
        ITickEachRound, IGlobalRulebookHandler<RuleDealDamage>, IGlobalRulebookHandler<RuleHealDamage>, IGlobalSubscriber
    {
        public BlueprintBuffReference GuardianBuff;
        public bool ForMaster;

        protected override void OnTurnOn() => Sync();
        protected override void OnTurnOff() => RemoveBuff();
        protected override void OnDeactivate() => RemoveBuff();
        public void OnNewRound() => Sync();

        public void OnEventAboutToTrigger(RuleDealDamage evt) { }
        public void OnEventDidTrigger(RuleDealDamage evt) => CheckTarget(evt?.Target);
        public void OnEventAboutToTrigger(RuleHealDamage evt) { }
        public void OnEventDidTrigger(RuleHealDamage evt) => CheckTarget(evt?.Target);

        private UnitEntityData WatchedUnit()
            => ForMaster ? Owner : Owner?.Get<UnitPartPet>()?.Master;

        private void CheckTarget(UnitEntityData target)
        {
            if (target != null && ReferenceEquals(target, WatchedUnit()))
                Sync();
        }

        private void RemoveBuff()
        {
            var bp = GuardianBuff?.Get();
            if (bp != null && Owner != null)
                Owner.Buffs.GetBuff(bp)?.Remove();
        }

        private void Sync()
        {
            var bp = GuardianBuff?.Get();
            if (bp == null || Owner == null) return;
            var watched = WatchedUnit();
            var hp = watched?.Stats?.HitPoints;
            bool lowHp = watched != null && Phantom0085Link.Alive(watched) && hp != null &&
                         hp.ModifiedValue > 0 && (long)watched.HPLeft * 4 < hp.ModifiedValue;
            var existing = Owner.Buffs.GetBuff(bp);
            if (lowHp)
            {
                if (existing == null)
                    Owner.Buffs.AddBuff(bp, Owner, (TimeSpan?)null, AbilityParams.Empty)?.MakePermanent();
            }
            else
            {
                existing?.Remove();
            }
        }
    }

    // ---- Hateful Aura: retaliation damage on attackers of pet or master ----
    [TypeId("b7e10085a10045008500850085008507")]
    public sealed class Phantom0085HatefulAura : UnitBuffComponentDelegate,
        IInitiatorRulebookHandler<RuleDealDamage>, IInitiatorRulebookSubscriber
    {
        public void OnEventAboutToTrigger(RuleDealDamage evt) { }
        public void OnEventDidTrigger(RuleDealDamage evt)
        {
            if (evt.IsFake || evt.Result <= 0 || evt.Initiator != Owner || !Buff.IsTurnedOn || Buff.IsSuppressed ||
                evt.Reason.Context?.AssociatedBlueprint?.GetComponent<Phantom0085HatefulAura>() != null) return;
            var caster = Buff.Context.MaybeCaster;
            if (caster == null || !Owner.IsEnemy(caster) || Owner.DistanceTo(caster) > 20.Feet().Meters) return;
            var petMaster = caster.Get<UnitPartPet>()?.Master;
            if (petMaster != null)
            {
                if (!ReferenceEquals(Phantom0085Link.ManifestedPet(petMaster), caster)) return;
                if (evt.Target != caster && evt.Target != petMaster) return;
            }
            else
            {
                if (!Phantom0085Link.Alive(caster) || evt.Target != caster) return;
            }
            int bonus = Math.Max(0, caster.Stats.Charisma.Bonus);
            if (bonus > 0)
                Buff.Context.TriggerRule(new RuleDealDamage(caster, Owner, new DirectDamage(DiceFormula.Zero, bonus)) { Reason = Buff.Context });
        }
    }

    [TypeId("b7e10085a10045008500850085008523")]
    public sealed class Phantom0085HatredSneakAttack : UnitFactComponentDelegate,
        IInitiatorRulebookHandler<RuleAttackWithWeapon>, IInitiatorRulebookSubscriber
    {
        public BlueprintBuffReference Hated;
        public BlueprintCharacterClassReference CasterClass;
        public string ActualizedToken;

        public void OnEventAboutToTrigger(RuleAttackWithWeapon evt)
        {
            if (evt.Target == null || Owner == null) return;
            var cls = CasterClass?.Get();
            int level = cls != null ? Owner.Progression.GetClassLevel(cls) : 0;
            var actualized = !string.IsNullOrEmpty(ActualizedToken)
                ? ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Spiritualist0085Ids.Id(ActualizedToken))
                : null;
            int dice = (actualized != null && Owner.HasFact(actualized)) || level >= 20 ? 5 : 3;
            dice = Math.Max(dice, Context?[AbilityRankType.Default] ?? 0);
            evt.AddTemporaryModifier(Owner.Stats.SneakAttack.AddModifier(dice, Runtime, ModifierDescriptor.Feat));
        }
        public void OnEventDidTrigger(RuleAttackWithWeapon evt) { }
    }

    [TypeId("b7e10085a10045008500850085008534")]
    public sealed class Phantom0085HatedTargetCasterCheck : BlueprintComponent, IAbilityCasterRestriction
    {
        public BlueprintFeatureReference SharedHatred;

        public bool IsCasterRestrictionPassed(UnitEntityData caster)
        {
            if (caster == null) return false;
            if (!Phantom0085Marker.IsPhantom(caster)) return true;
            var master = caster.Get<UnitPartPet>()?.Master;
            var part = master?.Get<UnitPartPhantom0085>();
            if (part?.IncorporealForm != true) return true;
            return SharedHatred?.Get() is BlueprintFeature sh && caster.HasFact(sh);
        }

        public string GetAbilityCasterRestrictionUIText()
            => "需要处于灵质态显形或拥有传递忌恨能力。";
    }

    [TypeId("b7e10085a10045008500850085008535")]
    public sealed class Phantom0085HatedTargetPenalty : UnitFactComponentDelegate,
        IInitiatorRulebookHandler<RuleCalculateAttackBonus>, IInitiatorRulebookSubscriber
    {
        public BlueprintBuffReference Hated;
        public BlueprintCharacterClassReference PhantomClass;

        public void OnEventAboutToTrigger(RuleCalculateAttackBonus evt)
        {
            if (Owner == null || evt.Target == null) return;
            var pCls = PhantomClass?.Get();
            int level = pCls != null ? Owner.Progression.GetClassLevel(pCls) : 0;
            if (level >= 7) return;
            var hatedBp = Hated?.Get();
            if (hatedBp == null) return;
            bool targetIsHated = evt.Target.Buffs.Enumerable.Any(b =>
                b.Blueprint == hatedBp && b.IsTurnedOn && !b.IsSuppressed && ReferenceEquals(b.Context?.MaybeCaster, Owner));
            if (targetIsHated) return;
            bool hasOtherHated = Game.Instance?.State?.Units?.Any(u =>
                u != null && u != evt.Target && Phantom0085Link.Alive(u) &&
                u.Buffs.Enumerable.Any(b => b.Blueprint == hatedBp && b.IsTurnedOn && !b.IsSuppressed && ReferenceEquals(b.Context?.MaybeCaster, Owner))) == true;
            if (hasOtherHated)
                evt.AddModifier(-2, Fact, ModifierDescriptor.UntypedStackable);
        }

        public void OnEventDidTrigger(RuleCalculateAttackBonus evt) { }
    }

    [TypeId("b7e10085a10045008500850085008524")]
    public sealed class Phantom0085FearDifficulty : PropertyValueGetter
    {
        protected override int GetBaseValue(UnitEntityData unit)
        {
            if (unit == null) return 0;
            int statBonus = Phantom0085Marker.IsPhantom(unit)
                ? unit.Stats.Charisma.Bonus
                : unit.Stats.Wisdom.Bonus;
            return 10 + unit.Progression.CharacterLevel / 2 + statBonus;
        }
    }

    // ---- Zeal's Resolve: reroll failed attack/save, spend resource ----
    [TypeId("b7e10085a10045008500850085008508")]
    public sealed class Phantom0085Reroll : UnitBuffComponentDelegate, IInitiatorRulebookHandler<RuleRollD20>, IInitiatorRulebookSubscriber
    {
        public RuleType Rule;
        public BlueprintAbilityResourceReference Resource;
        public void OnEventAboutToTrigger(RuleRollD20 evt) { }
        public void OnEventDidTrigger(RuleRollD20 evt)
        {
            if (!Buff.IsTurnedOn || Buff.IsSuppressed || evt.IsFake || evt.Initiator != Owner ||
                !(evt.RollHistory?.Count > 0)) return;
            var previous = Rulebook.CurrentContext?.PreviousEvent;
            if (Rule == RuleType.AttackRoll)
            {
                if (!(previous is RuleAttackRoll attack) || attack.AutoHit || attack.AutoMiss || attack.D20 != null) return;
            }
            else if (!(previous is RuleSavingThrow)) return;
            var resource = Resource?.Get();
            if (resource == null || Owner.Resources.GetResourceAmount(resource) <= 0 ||
                !SpeakerFailedReroll0046.Failed(evt, previous, Rule)) return;
            Owner.Resources.Spend(resource, 1);
            UseReplacement(evt, RulebookEvent.Dice.D(evt.DiceFormula));
        }

        internal static void UseReplacement(RuleRollD20 evt, int roll)
        {
            evt.Override(roll == 1 && evt.ReplaceOneWithMax ? evt.DiceFormula.MaxValue(0) : roll);
            evt.RollHistory.Add(roll);
        }
    }

    // ---- Etheric Healing target restriction: self or master ----
    [TypeId("b7e10085a1004500850085008500850a")]
    public sealed class Phantom0085TargetSelfOrMaster : BlueprintComponent, IAbilityTargetRestriction
    {
        public bool IsTargetRestrictionPassed(UnitEntityData caster, TargetWrapper target)
            => target?.Unit != null && (target.Unit == caster || target.Unit == caster?.Get<UnitPartPet>()?.Master);
        public string GetAbilityTargetRestrictionUIText(UnitEntityData caster, TargetWrapper target)
            => "目标必须是魅影自身或其主人（唤魂师）。";
    }

    // ---- Aid another action type (Wrath native command, bounded patch) ----
    [TypeId("b7e10085a1004500850085008500850b")]
    public sealed class Phantom0085AidAnotherActionType : UnitFactComponentDelegate
    {
        public UnitCommand.CommandType ActionType;
    }

    // ---- Benevolent: aid another grants +2 more (bounded patch) ----
    [TypeId("b7e10085a1004500850085008500850d")]
    public sealed class Phantom0085Benevolent : UnitFactComponentDelegate<AddFactsData>
    {
        protected override void OnActivate() => Reconcile();
        protected override void OnApplyPostLoadFixes()
        {
            if (Fact.Active) Reconcile();
        }

        protected override void OnDeactivate()
        {
            if (IsReapplying) return;
            foreach (var fact in Data.AppliedFacts) Owner.RemoveFact(fact);
            Data.AppliedFacts.Clear();
        }

        private void Reconcile()
        {
            var ability = Phantom0085Patches.ProviderAidAnother(Owner);
            foreach (var old in Data.AppliedFacts.ToArray())
            {
                if (old != null && old.IsAttached && !old.IsDisposed && old.Blueprint == ability) continue;
                if (old != null && old.IsAttached && !old.IsDisposed) Owner.RemoveFact(old);
                Data.AppliedFacts.Remove(old);
            }
            if (ability != null && !Owner.HasFact(ability) && Owner.AddFact(ability, Context) is UnitFact granted)
                Data.AppliedFacts.Add(granted);
        }
    }

    internal static class Phantom0085AidHelper
    {
        internal static int BonusFor(UnitEntityData caster)
        {
            int bonus = 2;
            if (caster == null) return bonus;
            var helpful = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Spiritualist0085Ids.Id("HelpfulAidFeat"));
            if (helpful != null && caster.HasFact(helpful)) bonus += 2;
            if (Phantom0085Patches.ActiveFeature(caster, "KindnessExpandedAid") != null ||
                Phantom0085Patches.ActiveFeature(caster, "InternalizedKindnessExpandedAid") != null)
                bonus += 2;
            return bonus;
        }
    }

    // ---- Kindness 8th / 20th: Merciful Aura (+50% healing, maximized at 20th, 50% damage redirection) ----
    [TypeId("b7e10085a10045008500850085008543")]
    public sealed class Phantom0085MercifulAuraHealing : UnitFactComponentDelegate,
        ITargetRulebookHandler<RuleHealDamage>, ITargetRulebookSubscriber,
        ITargetRulebookHandler<RuleDealDamage>
    {
        private static readonly RulebookEvent.CustomDataKey RedirectedKey =
            new RulebookEvent.CustomDataKey("CotW.Spiritualist0085.KindnessMercifulAuraRedirected");

        private static bool HasSelflessSanctuary(UnitEntityData protector)
            => protector != null && (Phantom0085Patches.ActiveFeature(protector, "KindnessSelflessSanctuary") != null ||
                                     Phantom0085Patches.ActiveFeature(protector, "InternalizedKindnessSelflessSanctuary") != null);

        public void OnEventAboutToTrigger(RuleHealDamage evt)
        {
            if (evt == null || evt.IsFake || evt.Interrupted || evt.Target != Owner) return;
            evt.AddModifierBonus(0.5f, Fact);
            if (HasSelflessSanctuary(Context?.MaybeCaster))
                evt.CalculationType.Set(DamageCalculationType.Maximized, Fact);
        }

        public void OnEventDidTrigger(RuleHealDamage evt) { }

        public void OnEventAboutToTrigger(RuleDealDamage evt)
        {
            if (evt == null || evt.Target != Owner || evt.IsFake || evt.RedirectionTarget.Value != null) return;
            if (evt.TryGetCustomData<bool>(RedirectedKey, out var already) && already) return;
            var protector = Context?.MaybeCaster;
            if (!Phantom0085Link.Alive(protector) || protector == Owner || Owner.IsEnemy(protector)) return;
            if (!HasSelflessSanctuary(protector)) return;

            evt.SetCustomData(RedirectedKey, true);
            evt.RedirectionTarget = protector;
            evt.RedirectedPercent = 50;
        }

        public void OnEventDidTrigger(RuleDealDamage evt) { }
    }

    // ---- Shared/Fused Consciousness: emotion skill bonus + save buff ----
    [TypeId("b7e10085a1004500850085008500850e")]
    public sealed class Phantom0085ConsciousnessGrant : UnitFactComponentDelegate, IOwnerGainLevelHandler
    {
        public BlueprintProgressionReference Emotion;
        public BlueprintFeatureReference Focus;
        public BlueprintBuffReference SkillBuff;
        public BlueprintFeatureReference Fused;
        public BlueprintBuffReference SaveBuff;
        public bool Permanent;

        protected override void OnTurnOn() => RefreshAll(Owner);
        protected override void OnDeactivate() => RefreshAll(Owner);
        public void HandleUnitGainLevel() => RefreshAll(Owner, forceReapply: true);

        private bool Eligible(UnitEntityData master, UnitPartPhantom0085 part)
        {
            var emotion = Emotion?.Get();
            if (emotion == null || part.Emotion == null || emotion.AssetGuid != Spiritualist0085Ids.Id(part.Emotion + "Emotion") ||
                !master.HasFact(emotion)) return false;
            if (Permanent) return true;
            var fused = Fused?.Get();
            var pet = part.BoundPet(master);
            return part.Confined && Phantom0085Link.Alive(pet) &&
                (fused == null || !master.HasFact(fused));
        }

        // One coordinator reconciles every grant on the master so shared and
        // fused never double-grant or strip each other's bonuses.
        internal static void RefreshAll(UnitEntityData master, bool forceReapply = false)
        {
            if (master == null || !master.PreviewOf.IsEmpty) return;
            var part = master.Get<UnitPartPhantom0085>();
            if (part == null) return;
            var grants = new List<Phantom0085ConsciousnessGrant>();
            foreach (var fact in master.Facts.List)
            {
                if (!fact.IsTurnedOn) continue;
                foreach (var component in fact.Components)
                    if (component.SourceBlueprintComponent is Phantom0085ConsciousnessGrant grant)
                        grants.Add(grant);
            }
            var desiredSkillBuffs = new HashSet<BlueprintGuid>();
            bool sharedActive = false, fusedActive = false;
            foreach (var grant in grants)
            {
                if (!grant.Eligible(master, part)) continue;
                var skillBuff = grant.SkillBuff?.Get();
                if (skillBuff != null) desiredSkillBuffs.Add(skillBuff.AssetGuid);
                if (grant.Permanent) fusedActive = true; else sharedActive = true;
            }
            // Clean up any legacy Skill Focus facts from pre-Legendary saves.
            var characterClass = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(Spiritualist0085Ids.Id(Spiritualist0085.RootToken));
            if (characterClass == null) return;
            foreach (var key in part.GrantedFocus)
            {
                var focus = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(BlueprintGuid.Parse(key));
                var fact = focus == null ? null : master.Progression.Features.GetFact(focus);
                if (fact?.SourceClass == characterClass) part.OwnedFocus.Add(fact);
            }
            part.GrantedFocus.Clear();
            foreach (var reference in part.OwnedFocus.ToArray())
            {
                var fact = reference.Fact;
                if (fact != null && fact.SourceClass == characterClass &&
                    ReferenceEquals(fact, master.Progression.Features.GetFact(fact.Blueprint)))
                    master.RemoveFact(fact);
                part.OwnedFocus.Remove(reference);
            }
            // Reconcile per-emotion skill bonus buffs.
            foreach (var grant in grants)
            {
                var skillBuff = grant.SkillBuff?.Get();
                if (skillBuff == null) continue;
                bool active = desiredSkillBuffs.Contains(skillBuff.AssetGuid);
                var existing = master.Buffs.GetBuff(skillBuff);
                if (forceReapply && existing != null) { existing.Remove(); existing = null; }
                if (active && existing == null) master.Buffs.AddBuff(skillBuff, master, (TimeSpan?)null, AbilityParams.Empty)?.MakePermanent();
                if (!active) existing?.Remove();
            }
            // Reconcile the mode save buffs.
            ReconcileSave(master, "SharedConsciousnessSave", sharedActive && !fusedActive, forceReapply);
            ReconcileSave(master, "FusedConsciousnessSave", fusedActive, forceReapply);

            // Bonus feats from emotional focus are always shared to the spiritualist.
            ReconcileSharedBuff(master, "AngerSharedPowerAttackBuff", part.Emotion == "Anger", Spiritualist0085Ids.PowerAttackId);
            ReconcileSharedBuff(master, "DespairSharedIntimidatingProwessBuff", part.Emotion == "Despair", Spiritualist0085Ids.IntimidatingProwessId);
            ReconcileSharedBuff(master, "HatredSharedWeaponFinesseBuff", part.Emotion == "Hatred", Spiritualist0085Ids.WeaponFinesseId);
            ReconcileSharedBuff(master, "FearSharedStealthyBuff", part.Emotion == "Fear", Spiritualist0085Ids.StealthyId);
            ReconcileSharedBuff(master, "ZealSharedDiehardBuff", part.Emotion == "Zeal", Spiritualist0085Ids.DiehardId);
            ReconcileSharedBuff(master, "KindnessSharedHelpfulAidBuff", part.Emotion == "Kindness", Spiritualist0085Ids.Id("HelpfulAidFeat").ToString());

            // Hatred Power from Hate: Dex to melee damage while confined in master's consciousness.
            var pet = part.BoundPet(master);
            bool petAlive = Phantom0085Link.Alive(pet);
            bool wantPowerFromHate = part.Confined && part.Emotion == "Hatred" && petAlive;
            ReconcileSharedBuff(master, "HatredSharedPowerFromHateBuff", wantPowerFromHate, null);

            // Fear Horror Ghost: +1/2 Spiritualist level (min 1) on Intimidate while confined in master's consciousness.
            bool wantHorrorGhost = part.Confined && part.Emotion == "Fear" && petAlive;
            ReconcileSharedBuff(master, "FearSharedHorrorGhostBuff", wantHorrorGhost, null, forceReapply);

            // Fear Shelter Allies: fear immunity to master while phantom is alive (not banished).
            var shelterFeat = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Spiritualist0085Ids.Id("FearShelterAllies"));
            bool wantShelter = part.Emotion == "Fear" && petAlive && shelterFeat != null && pet.HasFact(shelterFeat);
            ReconcileSharedBuff(master, "FearSharedShelterAlliesBuff", wantShelter, null);
        }

        private static void ReconcileSharedBuff(UnitEntityData master, string buffToken, bool want, string nativeFeatId, bool forceReapply = false)
        {
            var buff = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(Spiritualist0085Ids.Id(buffToken));
            if (buff == null) return;
            var existing = master.Buffs.GetBuff(buff);
            if (!want)
            {
                existing?.Remove();
                return;
            }
            if (!string.IsNullOrEmpty(nativeFeatId))
            {
                var nativeFeat = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(BlueprintGuid.Parse(nativeFeatId));
                if (nativeFeat != null && master.HasFact(nativeFeat) && existing == null) return;
            }
            if (forceReapply && existing != null) { existing.Remove(); existing = null; }
            if (existing == null)
                master.Buffs.AddBuff(buff, master, (TimeSpan?)null, AbilityParams.Empty)?.MakePermanent();
        }

        private static void ReconcileSave(UnitEntityData master, string token, bool active, bool forceReapply)
        {
            var blueprint = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(Spiritualist0085Ids.Id(token));
            if (blueprint == null) return;
            var existing = master.Buffs.GetBuff(blueprint);
            if (forceReapply && existing != null) { existing.Remove(); existing = null; }
            if (active && existing == null) master.Buffs.AddBuff(blueprint, master, (TimeSpan?)null, AbilityParams.Empty)?.MakePermanent();
            if (!active) existing?.Remove();
        }
    }

    // ---- Etheric Tether / Spiritual Bond damage transfer ----
    [TypeId("b7e10085a1004500850085008500850f")]
    public sealed class Phantom0085DamageTransfer : UnitFactComponentDelegate
    {
        public bool SpiritualBond;

        protected override void OnActivate()
        {
            var other = ResourcesLibrary.TryGetBlueprint<BlueprintActivatableAbility>(OtherToggle(SpiritualBond));
            if (other != null) Owner.ActivatableAbilities.GetFact(other)?.TurnOff();
        }

        internal static BlueprintGuid OtherToggle(bool spiritualBond)
            => Spiritualist0085Ids.Id(spiritualBond ? "EthericTether" : "SpiritualBond");

        internal static bool ExpectedVictim(bool spiritualBond, UnitEntityData victim, UnitEntityData master, UnitEntityData pet)
            => !ReferenceEquals(victim, null) && ReferenceEquals(victim, spiritualBond ? master : pet);

        internal static UnitEntityData ResolveRecipient(RuleDealDamage deal, int hpDamage, out int amount)
        {
            amount = 0;
            if (deal == null || deal.IsFake || deal.RedirectionTarget.Value != null || deal.RedirectedPercent != 0 || deal.RedirectedDamage != 0)
                return null;
            var victim = deal.Target;
            var recipient = Counterpart(victim, out bool spiritualBond);
            if (recipient == null) return null;
            var pet = spiritualBond ? recipient : victim;
            var master = spiritualBond ? victim : recipient;
            amount = TransferAmount(spiritualBond, hpDamage, pet.HPLeft, master.HPLeft, pet.Stats.Constitution.ModifiedValue);
            return amount > 0 ? recipient : null;
        }

        internal static UnitEntityData Counterpart(UnitEntityData victim, out bool spiritualBond)
        {
            var victimPart = victim?.Get<UnitPartPet>();
            bool bondMode = victimPart?.Type != Spiritualist0085Ids.PhantomPetType;
            spiritualBond = bondMode;
            if (victim == null) return null;
            var master = bondMode ? victim : victimPart.Master;
            var pet = Phantom0085Link.ManifestedPet(master);
            if (pet == null || !ExpectedVictim(bondMode, victim, master, pet)) return null;
            if (!master.Buffs.Enumerable.Any(b => b.IsTurnedOn && !b.IsSuppressed &&
                b.Blueprint.GetComponent<Phantom0085DamageTransfer>()?.SpiritualBond == bondMode))
                return null;
            return bondMode ? pet : master;
        }

        // Pure contract arithmetic (C13/C14), offline-testable. HP semantics:
        // current HP may be negative; the death floor is 1-CON.
        internal static int TransferAmount(bool spiritualBond, int result, int petHp, int masterHp, int con)
        {
            if (result <= 0) return 0;
            int floor = 1 - con;
            if (spiritualBond)
            {
                if (petHp < 1) return 0;
                int excess = 1 - (masterHp - result);
                if (excess <= 0) return 0;
                int capacity = petHp - floor;
                return Math.Min(result, Math.Min(excess, Math.Max(0, capacity)));
            }
            int overflow = floor - (petHp - result);
            if (overflow <= 0) return 0;
            return Math.Min(result, Math.Min(overflow, Math.Max(0, masterHp - 1)));
        }
    }

    [TypeId("b7e10085a10045008500850085008522")]
    public sealed class Phantom0085DamageLinkRestriction : ActivatableAbilityRestriction
    {
        protected override bool IsAvailable() => Phantom0085Link.ManifestedPet(Owner) != null;
    }

    [TypeId("b7e10085a1004500850085008500851e")]
    public sealed class Phantom0085MasterClassLevel : PropertyValueGetter
    {
        public BlueprintCharacterClassReference CharacterClass;

        protected override int GetBaseValue(UnitEntityData unit)
        {
            var characterClass = CharacterClass?.Get();
            if (unit == null || characterClass == null) return 0;
            int direct = unit.Progression.GetClassLevel(characterClass);
            if (direct > 0) return direct;
            var master = unit.Master;
            return master != null ? master.Progression.GetClassLevel(characterClass) : 0;
        }
    }

    [TypeId("b7e10085a10045008500850085008511")]
    public sealed class Phantom0085BondedAuto : UnitFactComponentDelegate, IOwnerGainLevelHandler
    {
        protected override void OnActivate() => Sync(Owner);
        protected override void OnTurnOn() => Sync(Owner);
        protected override void OnDeactivate()
        {
            if (!IsReapplying) Phantom0085Link.ClearBonded(Owner);
        }
        protected override void OnTurnOff()
        {
            if (!IsReapplying) Phantom0085Link.ClearBonded(Owner);
        }
        public void HandleUnitGainLevel() => Sync(Owner);

        internal static void Sync(UnitEntityData master)
        {
            if (master == null || !master.PreviewOf.IsEmpty) return;
            var featureBp = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Spiritualist0085Ids.Id("BondedManifestationFeature"));
            var mainBp = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(Spiritualist0085Ids.Id("BondedManifestationEffect"));
            if (mainBp == null) return;
            bool shouldHave = featureBp != null && master.HasFact(featureBp) && Phantom0085Link.ConfinedPet(master) != null;
            if (shouldHave)
            {
                if (master.Buffs.GetBuff(mainBp) == null)
                    master.Buffs.AddBuff(mainBp, master, (TimeSpan?)null, AbilityParams.Empty)?.MakePermanent();
                Phantom0085BondedController.Sync(master);
            }
            else
            {
                Phantom0085Link.ClearBonded(master);
            }
        }
    }

    // ---- Master-side Phantom Form switch (single button + form buff on phantom + Bonded sync) ----
    [TypeId("b7e10085a1004500850085008500852f")]
    public sealed class Phantom0085FormInitializer : UnitFactComponentDelegate
    {
        protected override void OnActivate() => Sync(Owner);
        protected override void OnTurnOn() => Sync(Owner);

        internal static void Sync(UnitEntityData master)
        {
            if (master == null || !master.PreviewOf.IsEmpty) return;
            var part = master.Ensure<UnitPartPhantom0085>();
            var ectoBuff = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(Spiritualist0085Ids.Id("PhantomFormDisplayEctoplasmicBuff"));
            var incorpBuff = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(Spiritualist0085Ids.Id("PhantomFormDisplayIncorporealBuff"));
            if (ectoBuff != null) master.Buffs.GetBuff(ectoBuff)?.Remove();
            if (incorpBuff != null) master.Buffs.GetBuff(incorpBuff)?.Remove();
            var pet = part.BoundPet(master);
            if (pet != null)
                Phantom0085Link.SyncFormBuff(master, pet, part.IncorporealForm);
            Phantom0085BondedController.Sync(master);
        }
    }

    [TypeId("b7e10085a10045008500850085008531")]
    public sealed class Phantom0085SwitchForm : ContextAction
    {
        public override string GetCaption() => "Switch Phantom Form";
        public override void RunAction()
        {
            var master = Context?.MaybeCaster;
            if (master == null || !master.PreviewOf.IsEmpty) return;
            var part = master.Ensure<UnitPartPhantom0085>();
            part.IncorporealForm = !part.IncorporealForm;
            Phantom0085FormInitializer.Sync(master);
        }
    }

    [TypeId("b7e10085a1004500850085008500852e")]
    public sealed class Phantom0085BondedController : UnitBuffComponentDelegate, IOwnerGainLevelHandler
    {
        public BlueprintBuffReference EctoSubBuff;
        public BlueprintBuffReference IncorpSubBuff;
        public BlueprintFeatureReference DualBond;

        protected override void OnActivate() => Sync(Owner, Buff);
        protected override void OnTurnOn() => Sync(Owner, Buff);
        protected override void OnTurnOff() => Clear(Owner);
        protected override void OnRemoved() => Clear(Owner);
        public void HandleUnitGainLevel() => Sync(Owner, Buff);

        internal static void Sync(UnitEntityData master, Buff selfBuff = null)
        {
            if (master == null || !master.PreviewOf.IsEmpty) return;
            var mainBp = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(Spiritualist0085Ids.Id("BondedManifestationEffect"));
            var ectoBp = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(Spiritualist0085Ids.Id("BondedEctoplasmicSubBuff"));
            var incorpBp = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(Spiritualist0085Ids.Id("BondedIncorporealSubBuff"));
            var dualBp = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Spiritualist0085Ids.Id("DualBond"));
            if (mainBp == null || ectoBp == null || incorpBp == null) return;

            var main = selfBuff ?? master.Buffs.GetBuff(mainBp);
            if (main == null || !main.IsActive || main.IsSuppressed)
            {
                master.Buffs.GetBuff(ectoBp)?.Remove();
                master.Buffs.GetBuff(incorpBp)?.Remove();
                return;
            }

            var part = master.Get<UnitPartPhantom0085>();
            bool isIncorporeal = part?.IncorporealForm == true;
            bool dual = dualBp != null && master.HasFact(dualBp);
            bool wantEcto = dual || !isIncorporeal;
            bool wantIncorp = dual || isIncorporeal;

            if (wantEcto)
            {
                if (master.Buffs.GetBuff(ectoBp) == null)
                    master.Buffs.AddBuff(ectoBp, master, (TimeSpan?)null, AbilityParams.Empty)?.MakePermanent();
            }
            else
            {
                master.Buffs.GetBuff(ectoBp)?.Remove();
            }

            if (wantIncorp)
            {
                if (master.Buffs.GetBuff(incorpBp) == null)
                    master.Buffs.AddBuff(incorpBp, master, (TimeSpan?)null, AbilityParams.Empty)?.MakePermanent();
            }
            else
            {
                master.Buffs.GetBuff(incorpBp)?.Remove();
            }
        }

        private static void Clear(UnitEntityData master)
        {
            if (master == null) return;
            var ectoBp = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(Spiritualist0085Ids.Id("BondedEctoplasmicSubBuff"));
            var incorpBp = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(Spiritualist0085Ids.Id("BondedIncorporealSubBuff"));
            if (ectoBp != null) master.Buffs.GetBuff(ectoBp)?.Remove();
            if (incorpBp != null) master.Buffs.GetBuff(incorpBp)?.Remove();
        }
    }

    // ---- Spiritual Interference / Greater (Metaphysical Arts) ----
    [TypeId("b7e10085a10045008500850085008525")]
    public sealed class Phantom0085InferenceCondition : ContextCondition
    {
        public bool Greater;
        public bool ForMaster;

        protected override string GetConditionCaption() => "Eligible for Spiritual Interference";
        protected override bool CheckCondition()
            => Phantom0085InferenceBonus.Eligible(Context?.MaybeCaster, Target?.Unit, Greater, ForMaster, out _);
    }

    [TypeId("b7e10085a1004500850085008500851c")]
    public sealed class Phantom0085InferenceBonus : UnitBuffComponentDelegate,
        ITargetRulebookHandler<RuleCalculateAC>, IInitiatorRulebookHandler<RuleSavingThrow>, IUnitSubscriber
    {
        public bool Greater;
        public bool ForMaster;
        public int Bonus;
        public bool ActiveSelfBuff;

        internal static bool Eligible(UnitEntityData phantom, UnitEntityData unit, bool greater, bool forMaster, out bool incorporealForm)
        {
            incorporealForm = false;
            if (!Phantom0085Link.Alive(phantom) || unit == null || unit == phantom || !phantom.IsInGame ||
                phantom.HoldingState == null || phantom.HoldingState != unit.HoldingState ||
                phantom.State.HasCondition(UnitCondition.Unconscious))
                return false;
            var master = phantom.Get<UnitPartPet>()?.Master;
            var part = master?.Get<UnitPartPhantom0085>();
            if (part == null || part.Confined || part.BoundPet(master) != phantom) return false;
            incorporealForm = part.IncorporealForm;
            if (!incorporealForm)
            {
                if (phantom.State.HasCondition(UnitCondition.Helpless) ||
                    phantom.Get<UnitPartGrappleInitiator>() != null || phantom.Get<UnitPartGrappleTarget>() != null)
                    return false;
            }
            float baseRange;
            if (incorporealForm)
            {
                baseRange = 30.Feet().Meters;
            }
            else
            {
                var hand = phantom.GetThreatHandMelee();
                float? threatRange = hand == null ? null : phantom.GetThreatRange(hand);
                baseRange = threatRange ?? phantom.Descriptor.GetWeaponRange().Meters;
            }
            float maxDistance = baseRange + (phantom.View?.Corpulence ?? 0.5f) + (unit.View?.Corpulence ?? 0.5f);
            if (phantom.DistanceTo(unit) > maxDistance) return false;
            if (!greater) return unit == master;
            var upgraded = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Spiritualist0085Ids.Id("GreaterSpiritualInference"));
            if (upgraded == null || !master.HasFact(upgraded)) return false;
            return forMaster ? unit == master : unit != master && unit.IsAlly(phantom);
        }

        private bool GrantsBonus(out bool incorporealForm)
        {
            incorporealForm = false;
            if (ActiveSelfBuff)
            {
                var master = Owner;
                var part = master?.Get<UnitPartPhantom0085>();
                var pet = part?.BoundPet(master);
                return pet != null && Eligible(pet, master, greater: false, forMaster: true, out incorporealForm);
            }
            if (string.IsNullOrEmpty(Buff.SourceAreaEffectId)) return false;
            return Eligible(Buff.Context?.MaybeCaster, Owner, Greater, ForMaster, out incorporealForm);
        }

        public void OnEventAboutToTrigger(RuleCalculateAC evt)
        {
            if (GrantsBonus(out bool incorporeal) && !incorporeal)
                evt.AddModifier(Bonus, Fact, ModifierDescriptor.Shield);
        }
        public void OnEventAboutToTrigger(RuleSavingThrow evt)
        {
            if (!GrantsBonus(out bool incorporeal)) return;
            if (incorporeal)
            {
                var desc = evt.Reason.Context?.SpellDescriptor ?? Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.None;
                if ((desc & Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.MindAffecting) == 0) return;
            }
            evt.AddModifier(Bonus, Fact, ModifierDescriptor.Circumstance);
        }
        public void OnEventDidTrigger(RuleCalculateAC evt) { }
        public void OnEventDidTrigger(RuleSavingThrow evt) { }
    }

    // ---- Phantom 10th-level Aligned Attacks ----
    [TypeId("b7e10085a10045008500850085008532")]
    public sealed class Phantom0085AlignedAttacks : UnitFactComponentDelegate,
        IInitiatorRulebookHandler<RulePrepareDamage>, IInitiatorRulebookSubscriber
    {
        public void OnEventAboutToTrigger(RulePrepareDamage evt)
        {
            if (evt.DamageBundle.Weapon == null || Owner == null) return;
            var d = evt.DamageBundle.WeaponDamage;
            if (d == null) return;
            var a = Owner.Descriptor.Alignment.ValueRaw;
            if (a.HasComponent(AlignmentComponent.Good)) d.AddAlignment(DamageAlignment.Good);
            if (a.HasComponent(AlignmentComponent.Evil)) d.AddAlignment(DamageAlignment.Evil);
            if (a.HasComponent(AlignmentComponent.Lawful)) d.AddAlignment(DamageAlignment.Lawful);
            if (a.HasComponent(AlignmentComponent.Chaotic)) d.AddAlignment(DamageAlignment.Chaotic);
        }
        public void OnEventDidTrigger(RulePrepareDamage evt) { }
    }

    // ---- Spirit Spell (merged Metaphysical Art): grants 1/7/9/16 SLAs by emotion & class level ----
    [TypeId("b7e10085a10045008500850085008533")]
    public sealed class Phantom0085SpiritSpellGrant : UnitFactComponentDelegate<AddFactsData>, IOwnerGainLevelHandler
    {
        public BlueprintCharacterClassReference CharacterClass;

        protected override void OnTurnOn() => Refresh();
        protected override void OnActivate() => Refresh();
        protected override void OnApplyPostLoadFixes() { if (Fact.Active) Refresh(); }
        public void HandleUnitGainLevel() => Refresh();

        protected override void OnDeactivate()
        {
            if (IsReapplying || Owner == null) return;
            foreach (var f in Data.AppliedFacts) Owner.RemoveFact(f);
            Data.AppliedFacts.Clear();
        }

        private void Refresh()
        {
            if (Owner == null || !Owner.PreviewOf.IsEmpty) return;
            var part = Owner.Get<UnitPartPhantom0085>();
            var cls = CharacterClass?.Get();
            if (part == null || string.IsNullOrEmpty(part.Emotion) || cls == null) return;
            int level = Owner.Progression.GetClassLevel(cls);
            var thresholds = new[] { 1, 7, 9, 16 };
            var desired = new List<BlueprintAbility>();
            for (int i = 0; i < 4; i++)
            {
                if (level < thresholds[i]) continue;
                var sla = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(Spiritualist0085Ids.Id(part.Emotion + "SpiritSpell" + i));
                if (sla != null) desired.Add(sla);
            }
            var desiredIds = new HashSet<BlueprintGuid>(desired.Select(a => a.AssetGuid));
            foreach (var old in Data.AppliedFacts.ToArray())
            {
                if (old == null || !old.IsAttached || old.IsDisposed || !desiredIds.Contains(old.Blueprint.AssetGuid))
                {
                    if (old != null && old.IsAttached && !old.IsDisposed) Owner.RemoveFact(old);
                    Data.AppliedFacts.Remove(old);
                }
            }
            foreach (var sla in desired)
            {
                if (!Owner.HasFact(sla) && Owner.AddFact(sla, Context) is UnitFact granted)
                    Data.AppliedFacts.Add(granted);
            }
        }
    }

    // ---- Aura buff hygiene: drop stale / duplicate area buffs ----
    // Native AbilityAreaEffectBuff removes a buff only when the exact area entity
    // that applied it is still alive (it matches on SourceAreaEffectId).  When a
    // phantom is confined/manifested, rests or levels up, the host area entity is
    // destroyed and recreated with a new UniqueId, so the old copy is orphaned:
    // it never leaves and a fresh copy stacks on top of it.  Once per round keep
    // only the newest instance of each tagged aura buff and discard every copy
    // whose SourceAreaEffectId no longer belongs to a live area effect.
    [TypeId("b7e10085a10045008500850085008527")]
    public sealed class Phantom0085AuraHygiene : UnitBuffComponentDelegate, ITickEachRound, IAreaEffectHandler
    {
        // True for buffs applied by an AbilityAreaEffectBuff (SourceAreaEffectId
        // is set); false for the toggle-based Bonded Manifestation shield.
        public bool AreaBacked;

        public void OnNewRound() => Clean();
        public void HandleAreaEffectDestroyed(AreaEffectEntityData area) => Clean();
        public void HandleAreaEffectSpawned(AreaEffectEntityData area) { }

        protected override void OnTurnOn() => Clean();

        private AreaEffectEntityData LiveArea(Buff buff)
        {
            if (string.IsNullOrEmpty(buff.SourceAreaEffectId)) return null;
            var areas = Game.Instance?.State?.AreaEffects;
            return areas?.FirstOrDefault(a => a.UniqueId == buff.SourceAreaEffectId && !a.Destroyed && !a.IsEnded && a.IsInGame);
        }

        internal static void PurgeForArea(AreaEffectEntityData area)
        {
            if (area == null || string.IsNullOrEmpty(area.UniqueId)) return;
            var hasHygiene = area.Blueprint?.GetComponents<AbilityAreaEffectBuff>()
                .Any(c => c.Buff?.GetComponent<Phantom0085AuraHygiene>() is Phantom0085AuraHygiene h && h.AreaBacked) == true;
            if (!hasHygiene) return;
            var units = Game.Instance?.State?.Units;
            if (units == null) return;
            foreach (var unit in units)
            {
                if (unit?.Buffs == null) continue;
                foreach (var buff in unit.Buffs.Enumerable.Where(b => b != null && b.SourceAreaEffectId == area.UniqueId &&
                    b.Blueprint?.GetComponent<Phantom0085AuraHygiene>()?.AreaBacked == true).ToArray())
                    buff.Remove();
            }
        }

        internal static void PurgeFromCaster(UnitEntityData caster)
        {
            if (caster == null) return;
            var units = Game.Instance?.State?.Units;
            if (units == null) return;
            foreach (var unit in units)
            {
                if (unit?.Buffs == null) continue;
                foreach (var buff in unit.Buffs.Enumerable.Where(b => b != null && b.Context?.MaybeCaster == caster &&
                    b.Blueprint?.GetComponent<Phantom0085AuraHygiene>()?.AreaBacked == true).ToArray())
                    buff.Remove();
            }
        }

        private bool HasLiveArea(Buff buff) => LiveArea(buff) != null;

        private bool IsStillInside(Buff buff)
        {
            var caster = buff.Context?.MaybeCaster;
            if (caster != null && (!Phantom0085Link.Alive(caster) || !caster.IsInGame)) return false;
            var area = LiveArea(buff);
            return area != null && area.InGameUnitsInside != null && area.InGameUnitsInside.Contains(Owner);
        }

        private void Clean()
        {
            var owner = Owner;
            var self = Buff;
            if (owner == null || self?.Blueprint == null) return;
            // An orphaned area buff has a source id but its area is gone: drop it
            // even when it is the only copy, otherwise it lingers until a spell
            // strip or a reload.
            if (AreaBacked && !string.IsNullOrEmpty(self.SourceAreaEffectId) && !IsStillInside(self))
            {
                // Native OnUnitExit can be skipped while an area host is being
                // recreated or units are transferred between holding states. A
                // live area alone is insufficient: the buff owner must still be
                // present in that exact area's current inside-unit collection.
                self.Remove();
                return;
            }
            var blueprint = self.Blueprint;
            var copies = owner.Buffs.Enumerable
                .Where(b => b != null && b.Blueprint == blueprint)
                .OrderByDescending(b => b.AttachTime)
                .ToList();
            if (copies.Count <= 1) return;
            // Keep the newest copy whose source area is still live; for the
            // toggle buff (no area) that falls back to the newest instance.
            var keep = copies.FirstOrDefault(HasLiveArea) ?? copies[0];
            foreach (var buff in copies)
                if (!ReferenceEquals(buff, keep)) buff.Remove();
        }
    }

    // ---- Phantom Recall: move only the bound manifested phantom ----
    [TypeId("b7e10085a10045008500850085008526")]
    public sealed class Phantom0085RecallCost : AbilityResourceLogic, IAbilityCasterRestriction
    {
        public bool IsCasterRestrictionPassed(UnitEntityData caster) => Phantom0085Link.ManifestedPet(caster) != null;
        public string GetAbilityCasterRestrictionUIText() => "Requires a living, manifested phantom in this area.";

        // Keep native count and availability, but commit the cost at the successful landing.
        public override void Spend(AbilityData ability) { }
        internal void SpendForMovement(AbilityData ability) => base.Spend(ability);
    }

    [TypeId("b7e10085a10045008500850085008513")]
    public sealed class Phantom0085Recall : ContextAction
    {
        public override string GetCaption() => "Phantom Recall";
        public override void RunAction()
        {
            var ability = Context?.SourceAbilityContext?.Ability;
            var master = ability?.Caster?.Unit;
            var pet = Phantom0085Link.ManifestedPet(master);
            if (pet == null || ability.AbilityResourceLogic is not Phantom0085RecallCost cost ||
                !cost.IsAbilityRestrictionPassed(ability)) return;
            var part = master.Get<UnitPartPhantom0085>();
            if (part.AtLastRecallLanding(pet.UniqueId, master.Position, pet.Position) ||
                !Phantom0085Link.TryMoveNearMaster(master, pet)) return;
            part.RememberRecall(pet.UniqueId, master.Position, pet.Position);
            cost.SpendForMovement(ability);
        }
    }

    // Native AddPet owns the entity. These grants record only their own facts
    // so even a reserved-type collision cannot modify another mod's companion.
    public abstract class Phantom0085PetGrant : UnitFactComponentDelegate<Phantom0085PetGrant.State>, IPetHandler
    {
        public sealed class State
        {
            [JsonProperty] public string PetId;
            [JsonProperty] public List<EntityFactRef<Feature>> Features = new List<EntityFactRef<Feature>>();
        }

        protected override void OnTurnOn() => RefreshForOwner();
        protected override void OnDeactivate()
        {
            if (!IsReapplying) Clear();
        }

        protected override void OnApplyPostLoadFixes()
        {
            if (Fact.IsTurnedOn) RefreshForOwner();
        }

        public void HandleAddPet(UnitEntityData master, UnitEntityData pet)
        {
            if (master == Owner) RefreshForOwner();
        }

        public void HandleRemovePet(UnitEntityData master, UnitEntityData pet)
        {
            if (master == Owner && pet?.UniqueId == Data.PetId) Clear();
        }

        private void Clear()
        {
            foreach (var reference in Data.Features)
                if (reference.Fact is Feature fact && fact.Manager != null) fact.Owner.RemoveFact(fact);
            Data.Features.Clear();
            Data.PetId = null;
        }

        protected abstract IEnumerable<BlueprintFeature> FeaturesToGrant();

        private void RefreshForOwner()
        {
            var master = Owner;
            Refresh(master?.Get<UnitPartPhantom0085>()?.BoundPet(master));
        }

        private void Refresh(UnitEntityData pet)
        {
            if (pet == null) return;
            if (Data.PetId != pet.UniqueId)
            {
                Clear();
                Data.PetId = pet.UniqueId;
            }
            foreach (var feature in FeaturesToGrant())
            {
                if (feature != null && !pet.HasFact(feature))
                {
                    var added = pet.Progression.Features.AddFeature(feature);
                    if (added != null) Data.Features.Add(added);
                }
            }
        }

        internal static void RefreshAll(UnitEntityData master, UnitEntityData pet)
        {
            foreach (var runtime in master.Facts.List.Where(f => f.IsTurnedOn).SelectMany(f => f.Components).ToArray())
            {
                if (!(runtime.SourceBlueprintComponent is Phantom0085PetGrant grant) || !(runtime is ISubscriptionProxy subscriber))
                    continue;
                using (subscriber.RequestEventContext()) grant.Refresh(pet);
            }
        }
    }

    [TypeId("b7e10085a1004500850085008500851d")]
    public sealed class Phantom0085BoundGrant : Phantom0085PetGrant
    {
        public BlueprintFeatureReference Feature;
        protected override IEnumerable<BlueprintFeature> FeaturesToGrant() { yield return Feature?.Get(); }
    }

    [TypeId("b7e10085a10045008500850085008514")]
    public sealed class Phantom0085PotentGrant : Phantom0085PetGrant
    {
        public BlueprintProgressionReference Emotion;
        protected override IEnumerable<BlueprintFeature> FeaturesToGrant()
            => (Emotion?.Get()?.LevelEntries ?? Array.Empty<LevelEntry>())
                .SelectMany(entry => entry.Features).OfType<BlueprintFeature>()
                .Select(feature => feature.GetComponent<Phantom0085BoundGrant>()?.Feature?.Get()).Where(feature => feature != null);
    }

    // ---- Bonded Manifestation tendrils (executed by the confined phantom) ----
    [TypeId("b7e10085a1004500850085008500851a")]
    public sealed class Phantom0085TendrilAttack : ContextAction
    {
        public int SwingCount = 1;
        public BlueprintItemWeaponReference Slam;
        public override string GetCaption() => "灵质触须攻击";
        public override void RunAction()
        {
            var caster = Context?.MaybeCaster;
            var target = Target?.Unit;
            var pet = Phantom0085Link.ConfinedPet(caster);
            if (pet == null ||
                caster?.Buffs.Enumerable.FirstOrDefault(b => b.Blueprint.AssetGuid == Spiritualist0085Ids.Id("BondedEctoplasmicSubBuff")) is not Buff bonded ||
                !bonded.IsTurnedOn || bonded.IsSuppressed ||
                target == null || target.State.IsDead || !target.IsEnemy(caster)) return;
            var slamBlueprint = Slam?.Get();
            var petWeapon = pet.GetThreatHandMelee()?.Weapon ?? (slamBlueprint != null ? new Kingmaker.Items.ItemEntityWeapon(slamBlueprint) : null);
            if (petWeapon == null) return;

            var savedPos = pet.Position;
            pet.Position = caster.Position;
            try
            {
                int swings = Math.Max(1, SwingCount);
                for (int i = 0; i < swings; i++)
                {
                    if (target.State.IsDead) break;
                    Rulebook.Trigger(new RuleAttackWithWeapon(pet, target, petWeapon, 0)
                    {
                        Reason = new RuleReason(Context),
                        IsFirstAttack = i == 0
                    });
                }
            }
            finally
            {
                pet.Position = savedPos;
            }
        }
    }

    // ---- Bonded shield applies to incorporeal touch attacks (original convention) ----
    [TypeId("b7e10085a1004500850085008500851b")]
    public sealed class Phantom0085ShieldToIncorporealTouch : UnitFactComponentDelegate, ITargetRulebookHandler<RuleCalculateAC>, ITargetRulebookSubscriber
    {
        private static readonly BlueprintGuid Incorporeal = BlueprintGuid.Parse("c4a7f98d743bc784c9d4cf2105852c39");
        public void OnEventAboutToTrigger(RuleCalculateAC evt)
        {
            if (!evt.AttackType.IsTouch()) return;
            if (evt.Initiator == null || !evt.Initiator.HasFact(ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Incorporeal))) return;
            int shield = Context?[AbilityRankType.Default] ?? 0;
            if (shield > 0) evt.AddModifier(shield, Fact, ModifierDescriptor.UntypedStackable);
        }
        public void OnEventDidTrigger(RuleCalculateAC evt) { }
    }

    // ---- Incorporeal Bonded Manifestation: Ghost Touch at 8, Incorporeal+Fly at 18 ----
    [TypeId("b7e10085a1004500850085008500852b")]
    public sealed class Phantom0085BondedGhostTouch : UnitBuffComponentDelegate,
        IInitiatorRulebookHandler<RulePrepareDamage>, IInitiatorRulebookSubscriber
    {
        public BlueprintCharacterClassReference CharacterClass;

        public void OnEventAboutToTrigger(RulePrepareDamage evt)
        {
            var cls = CharacterClass?.Get();
            if (cls == null || Owner == null || Owner.Progression.GetClassLevel(cls) < 8) return;
            var weapon = evt.DamageBundle.Weapon;
            if (weapon == null || weapon.Blueprint.Type.IsRanged) return;
            if (evt.DamageBundle.WeaponDamage is PhysicalDamage physical)
                physical.Reality |= DamageRealityType.Ghost;
        }

        public void OnEventDidTrigger(RulePrepareDamage evt) { }
    }

    [TypeId("b7e10085a1004500850085008500852c")]
    public sealed class Phantom0085BondedIncorporeal18 : UnitBuffComponentDelegate<Phantom0085BondedIncorporeal18.State>,
        IOwnerGainLevelHandler
    {
        public BlueprintCharacterClassReference CharacterClass;
        private static readonly BlueprintGuid Incorporeal = BlueprintGuid.Parse("c4a7f98d743bc784c9d4cf2105852c39");

        public sealed class State
        {
            [JsonProperty] public EntityFactRef<UnitFact> IncorporealFact;
            [JsonProperty] public bool FlyingRetained;
        }

        protected override void OnTurnOn() => Sync();
        protected override void OnTurnOff() => Clear();
        public void HandleUnitGainLevel() => Sync();

        private void Sync()
        {
            var cls = CharacterClass?.Get();
            if (cls == null || Owner == null || Owner.Progression.GetClassLevel(cls) < 18) return;
            if (Data.IncorporealFact.Fact == null)
            {
                var bp = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Incorporeal);
                if (bp != null && !Owner.HasFact(bp) && Owner.AddFact(bp, Context) is UnitFact fact)
                    Data.IncorporealFact = fact;
            }
            if (!Data.FlyingRetained)
            {
                Owner.State.Features.Flying.Retain();
                Data.FlyingRetained = true;
            }
        }

        private void Clear()
        {
            if (Data.IncorporealFact.Fact is UnitFact fact && fact.Manager != null)
                Owner?.RemoveFact(fact);
            Data.IncorporealFact = default;
            if (Data.FlyingRetained)
            {
                Owner?.State.Features.Flying.Release();
                Data.FlyingRetained = false;
            }
        }
    }

    // ---- Phantom Incorporeal Form: Dodge AC (Cha + 2 base), Deflection AC (growth), Incorporeal, Flight at 9, Ghost-only Attack Damage ----
    [TypeId("b7e10085a1004500850085008500852d")]
    public sealed class Phantom0085IncorporealForm : UnitBuffComponentDelegate<Phantom0085IncorporealForm.State>,
        IInitiatorRulebookHandler<RuleCalculateDamage>, IInitiatorRulebookSubscriber,
        ITargetRulebookHandler<RuleCalculateAC>, ITargetRulebookSubscriber,
        IUnitReapplyFeaturesOnLevelUpHandler, IOwnerGainLevelHandler
    {
        private static readonly BlueprintGuid Incorporeal = BlueprintGuid.Parse("c4a7f98d743bc784c9d4cf2105852c39");
        public BlueprintFeatureReference NaturalArmorFeature;
        public BlueprintCharacterClassReference PhantomClass;
        public BlueprintBuffReference FlightBuff;

        public sealed class State
        {
            [JsonProperty] public EntityFactRef<UnitFact> IncorporealFact;
            [JsonProperty] public bool FlyingRetained;
            [JsonProperty] public int AppliedGrowthArmor;
            [JsonProperty] public int AppliedDodgeBonus;
        }

        protected override void OnTurnOn() => Sync();
        protected override void OnTurnOff() => Clear();
        public void HandleUnitGainLevel() => Sync();
        public void HandleUnitReapplyFeaturesOnLevelUp() => Sync();
        public void OnEventAboutToTrigger(RuleCalculateAC evt) => SyncAC();
        public void OnEventDidTrigger(RuleCalculateAC evt) { }

        private void SyncAC()
        {
            if (Owner == null) return;
            var naBp = NaturalArmorFeature?.Get();
            int naRanks = naBp != null ? Owner.Progression.Features.GetRank(naBp) : 0;
            int growthArmor = 2 * naRanks;
            int chaDodge = Math.Max(0, Owner.Stats.Charisma.Bonus);
            int dodgeBonus = 2 + chaDodge;
            if (Data.AppliedGrowthArmor == growthArmor && Data.AppliedDodgeBonus == dodgeBonus &&
                Owner.Stats.AC.Modifiers.Any(m => m.Source == Fact && m.SourceComponent == Runtime.SourceBlueprintComponentName))
                return;

            Owner.Stats.AC.RemoveModifiersFrom(Runtime);
            int removedNaturalArmor = 2 + growthArmor;
            Owner.Stats.AC.AddModifierUnique(-removedNaturalArmor, Runtime, ModifierDescriptor.UntypedStackable);
            if (growthArmor > 0)
                Owner.Stats.AC.AddModifierUnique(growthArmor, Runtime, ModifierDescriptor.Deflection);
            if (dodgeBonus > 0)
                Owner.Stats.AC.AddModifierUnique(dodgeBonus, Runtime, ModifierDescriptor.Dodge);
            Data.AppliedGrowthArmor = growthArmor;
            Data.AppliedDodgeBonus = dodgeBonus;
        }

        private void Sync()
        {
            if (Owner == null) return;
            if (Data.IncorporealFact.Fact == null)
            {
                var bp = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Incorporeal);
                if (bp != null && !Owner.HasFact(bp) && Owner.AddFact(bp, Context) is UnitFact fact)
                    Data.IncorporealFact = fact;
            }
            SyncAC();
            // Clean up any legacy direct speed/flag state from pre-buff saves.
            Owner.Stats.Speed.RemoveModifiersFrom(Runtime);
            if (Data.FlyingRetained)
            {
                Owner.State.Features.Flying.Release();
                Data.FlyingRetained = false;
            }
            var pCls = PhantomClass?.Get();
            int level = pCls != null ? Owner.Progression.GetClassLevel(pCls) : Owner.Progression.CharacterLevel;
            var fBuff = FlightBuff?.Get();
            if (fBuff != null)
            {
                var existing = Owner.Buffs.GetBuff(fBuff);
                if (level >= 9)
                {
                    if (existing == null)
                        Owner.Buffs.AddBuff(fBuff, Owner, (TimeSpan?)null, AbilityParams.Empty)?.MakePermanent();
                }
                else
                {
                    existing?.Remove();
                }
            }
        }

        private void Clear()
        {
            if (Owner == null) return;
            Owner.Stats.AC.RemoveModifiersFrom(Runtime);
            Data.AppliedGrowthArmor = 0;
            Data.AppliedDodgeBonus = 0;
            Owner.Stats.Speed.RemoveModifiersFrom(Runtime);
            var fBuff = FlightBuff?.Get();
            if (fBuff != null)
                Owner.Buffs.GetBuff(fBuff)?.Remove();
            if (Data.IncorporealFact.Fact is UnitFact fact && fact.Manager != null)
                Owner.RemoveFact(fact);
            Data.IncorporealFact = default;
            if (Data.FlyingRetained)
            {
                Owner.State.Features.Flying.Release();
                Data.FlyingRetained = false;
            }
        }

        public void OnEventAboutToTrigger(RuleCalculateDamage evt)
        {
            if (evt.ParentRule?.AttackRoll == null) return;
            var target = evt.Target;
            var incorporeal = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Incorporeal);
            bool targetIncorporeal = target != null && incorporeal != null && target.HasFact(incorporeal);
            bool sharedHatredHit = false;
            if (!targetIncorporeal && target != null && Owner != null)
            {
                var shBp = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Spiritualist0085Ids.Id("HatredSharedHatred"));
                var hatedBp = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(Spiritualist0085Ids.Id("HatredHatedTargetEffect"));
                if (shBp != null && hatedBp != null && Owner.HasFact(shBp) &&
                    target.Buffs.Enumerable.Any(b => b.Blueprint == hatedBp && b.IsTurnedOn && !b.IsSuppressed && ReferenceEquals(b.Context?.MaybeCaster, Owner)))
                {
                    sharedHatredHit = true;
                }
            }
            foreach (var dmg in evt.DamageBundle)
            {
                if (targetIncorporeal)
                {
                    if (dmg is PhysicalDamage physical)
                        physical.Reality |= DamageRealityType.Ghost;
                }
                else if (!sharedHatredHit)
                {
                    dmg.AddDecline(new DamageDecline(DamageDeclineType.Total, Fact));
                }
            }
        }

        public void OnEventDidTrigger(RuleCalculateDamage evt) { }
    }

    // ---- Confined Time-Stop state + Confine / Manifest actions ----
    [TypeId("b7e10085a10045008500850085008530")]
    public sealed class Phantom0085ConfinedState : UnitBuffComponentDelegate,
        ITargetRulebookHandler<RuleCalculateDamage>, ITargetRulebookSubscriber,
        ITargetRulebookHandler<RuleCanApplyBuff>,
        ITickEachRound
    {
        protected override void OnTurnOn()
        {
            if (Owner == null) return;
            if (Owner.IsInCombat) Owner.LeaveCombat();
            Owner.Commands.InterruptAll(raiseEvent: false);
            HideView(Owner);
            SuppressAuras(Owner, suppress: true);
            var master = Owner.Get<UnitPartPet>()?.Master;
            if (master != null) Phantom0085Link.MoveBehindMaster(master, Owner);
        }

        protected override void OnTurnOff()
        {
            if (Owner == null) return;
            ShowView(Owner);
            SuppressAuras(Owner, suppress: false);
        }

        public void OnNewRound()
        {
            if (Owner == null) return;
            if (Owner.IsInCombat) Owner.LeaveCombat();
            HideView(Owner);
            var master = Owner.Get<UnitPartPet>()?.Master;
            if (master != null) Phantom0085Link.MoveBehindMaster(master, Owner);
        }

        public void OnEventAboutToTrigger(RuleCalculateDamage evt)
        {
            foreach (var dmg in evt.DamageBundle)
                dmg.AddDecline(new DamageDecline(DamageDeclineType.Total, Fact));
        }

        public void OnEventDidTrigger(RuleCalculateDamage evt) { }

        public void OnEventAboutToTrigger(RuleCanApplyBuff evt)
        {
            if (evt.Blueprint == null) return;
            var id = evt.Blueprint.AssetGuid;
            if (id == Spiritualist0085Ids.Id("PhantomConfinedBuff") ||
                id == Spiritualist0085Ids.Id("PhantomFormDisplayEctoplasmicBuff") ||
                id == Spiritualist0085Ids.Id("PhantomIncorporealFormEffect") ||
                id == Spiritualist0085Ids.Id("PhantomIncorporealFlightBuff") ||
                id == Spiritualist0085Ids.Id("BondedTendrils18Reroll"))
                return;
            evt.CanApply = false;
            evt.Immunity = true;
        }

        public void OnEventDidTrigger(RuleCanApplyBuff evt) { }

        internal static void HideView(UnitEntityData pet)
        {
            var view = pet?.View;
            if (view == null) return;
            if (view.IsVisible) view.SetVisible(false, force: true);
        }

        internal static void ShowView(UnitEntityData pet)
        {
            var view = pet?.View;
            if (view == null) return;
            if (!view.IsVisible) view.SetVisible(true, force: true);
        }

        private static void SuppressAuras(UnitEntityData pet, bool suppress)
        {
            if (pet == null) return;
            if (suppress) Phantom0085AuraHygiene.PurgeFromCaster(pet);
            foreach (var fact in pet.Facts.List)
            {
                foreach (var comp in fact.Components)
                {
                    if (comp.SourceBlueprintComponent is Kingmaker.Designers.Mechanics.Facts.AuraFeatureComponent auraComp &&
                        auraComp.Buff != null)
                    {
                        var existing = pet.Buffs.GetBuff(auraComp.Buff);
                        if (suppress)
                        {
                            existing?.Remove();
                        }
                        else if (existing == null && fact.IsTurnedOn)
                        {
                            pet.Buffs.AddBuff(auraComp.Buff, pet, (TimeSpan?)null, AbilityParams.Empty)?.MakePermanent();
                        }
                    }
                }
            }
        }
    }

    [TypeId("b7e10085a10045008500850085008515")]
    public sealed class Phantom0085Confine : ContextAction
    {
        public override string GetCaption() => "解消魅影";
        public override void RunAction()
        {
            var master = Context?.MaybeCaster;
            ConfineMaster(master);
        }

        internal static void ConfineMaster(UnitEntityData master)
        {
            var part = master?.Get<UnitPartPhantom0085>();
            var pet = part?.BoundPet(master);
            if (pet == null || part.Confined) return;
            if (!Phantom0085Link.Alive(pet) || pet.HPLeft < 1 || !pet.IsInGame ||
                !Phantom0085Link.SameLocalArea(master, pet)) return;
            var petPart = pet.Get<UnitPartPet>();
            if (petPart == null) return;
            if (petPart.ShouldBeHidden) petPart.SetHidden(false);
            part.Confined = true;
            part.PendingManifest = false;
            Phantom0085Link.SyncConfinedBuff(master, pet, confined: true);
            Phantom0085Link.MoveBehindMaster(master, pet);
            Phantom0085BondedAuto.Sync(master);
            Phantom0085ConsciousnessGrant.RefreshAll(master);
        }
    }

    [TypeId("b7e10085a10045008500850085008516")]
    public sealed class Phantom0085Manifest : ContextAction
    {
        public override string GetCaption() => "显形魅影";
        public override void RunAction()
        {
            var master = Context?.MaybeCaster;
            ManifestMaster(master);
        }

        internal static void ManifestMaster(UnitEntityData master)
        {
            var part = master?.Get<UnitPartPhantom0085>();
            var pet = part?.BoundPet(master);
            if (pet == null || !part.Confined || !Phantom0085Link.Alive(pet)) return;
            if (Phantom0085Link.BondedEffect(master) != null)
                Phantom0085Link.ClearBonded(master);
            if (Phantom0085Link.ManifestNow(master, pet, part))
                Phantom0085ConsciousnessGrant.RefreshAll(master);
        }
    }

    [TypeId("b7e10085a10045008500850085008544")]
    public sealed class Phantom0085ToggleManifestRestriction : BlueprintComponent, IAbilityCasterRestriction
    {
        public bool IsCasterRestrictionPassed(UnitEntityData caster)
        {
            var part = caster?.Get<UnitPartPhantom0085>();
            var pet = part?.BoundPet(caster);
            if (pet == null || !Phantom0085Link.Alive(pet) || !pet.IsInGame ||
                !Phantom0085Link.SameLocalArea(caster, pet)) return false;
            if (!part.Confined && pet.HPLeft < 1) return false;
            return true;
        }

        public string GetAbilityCasterRestrictionUIText()
            => "魅影必须存活且与唤魂师位于同一区域（解消魅影时魅影生命值须至少为1）。";
    }

    [TypeId("b7e10085a10045008500850085008545")]
    public sealed class Phantom0085ToggleManifest : ContextAction
    {
        public override string GetCaption() => "显形 / 解消魅影";
        public override void RunAction()
        {
            var master = Context?.MaybeCaster;
            var part = master?.Get<UnitPartPhantom0085>();
            if (part == null) return;
            if (part.Confined)
                Phantom0085Manifest.ManifestMaster(master);
            else
                Phantom0085Confine.ConfineMaster(master);
        }
    }

    [TypeId("b7e10085a10045008500850085008517")]
    public sealed class Phantom0085NoOp : BlueprintComponent { }

    // The emotion archetype has to be on the phantom's ClassData before the first
    // level is gained: otherwise the level-up screen adds a bare phantom class
    // and none of the emotion's features (including its skill ranks) are applied.
    // Seeding the archetype is not the same as granting a level: the player still
    // spends every level himself, starting from zero.
    [TypeId("b7e10085a10045008500850085008518")]
    public sealed class Phantom0085ArchetypeSeed : UnitFactComponentDelegate
    {
        public BlueprintCharacterClassReference CharacterClass;
        public BlueprintArchetypeReference Archetype;

        protected override void OnTurnOn()
        {
            var cls = CharacterClass?.Get();
            var archetype = Archetype?.Get();
            var progression = Owner?.Descriptor?.Progression;
            if (cls == null || archetype == null || progression == null) return;
            var data = progression.GetClassData(cls);
            if (data != null && data.Archetypes.Contains(archetype)) return;
            try
            {
                progression.AddArchetype(cls, archetype);
            }
            catch (Exception error)
            {
                ModEntry.LogSpellDiagnostic("0085 archetype seed failed for " + archetype.name + ": " + error.GetType().Name);
                if (data != null && !data.Archetypes.Contains(archetype))
                    data.Archetypes.Add(archetype);
            }
        }
    }

    // ---- Deliver Touch Spells: immediate phantom touch, no held charge ----
    [TypeId("b7e10085a1004500850085008500852a")]
    public sealed class Phantom0085DeliverTouchEnabled : UnitBuffComponentDelegate { }

    internal static class Phantom0085DeliverTouch
    {
        internal static bool Enabled(UnitEntityData unit)
            => unit?.Buffs?.Enumerable.Any(b => b.IsTurnedOn && !b.IsSuppressed &&
                b.Blueprint.GetComponent<Phantom0085DeliverTouchEnabled>() != null) == true;

        internal static bool SpiritualistSpell(AbilityData ability)
        {
            if (ability?.Blueprint?.Type != AbilityType.Spell || ability.SourceItem != null ||
                ability.Spellbook == null || ability.Caster?.Unit == null ||
                ability.Blueprint.GetComponent<AbilityEffectStickyTouch>() == null) return false;
            var cls = ability.Spellbook.Blueprint?.CharacterClass;
            return cls != null && cls.AssetGuid == Spiritualist0085Ids.Id(Spiritualist0085.RootToken);
        }

        internal static UnitEntityData Phantom(AbilityData ability)
        {
            var master = ability?.Caster?.Unit;
            if (master == null || !SpiritualistSpell(ability)) return null;
            var part = master.Get<UnitPartPhantom0085>();
            var phantom = part?.BoundPet(master);
            if (phantom == null || part.Confined || !phantom.IsInGame || phantom.State.IsDead ||
                phantom.State.HasCondition(UnitCondition.Helpless) ||
                phantom.State.HasCondition(UnitCondition.Unconscious)) return null;
            if (!Enabled(phantom) && !Enabled(master)) return null;
            var cls = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(Spiritualist0085Ids.Id(Spiritualist0085.RootToken));
            int level = cls == null ? 0 : master.Progression.GetClassLevel(cls);
            float limit = (level >= 12 ? 50 : 30).Feet().Meters;
            return master.DistanceTo(phantom) <= limit ? phantom : null;
        }

        internal static bool CanDeliver(AbilityData ability, TargetWrapper target)
        {
            var phantom = Phantom(ability);
            var unit = target?.Unit;
            if (phantom == null || unit == null || unit.State.IsDead) return false;
            // Wrath does not expose a reliable gameplay "can see the phantom"
            // rule, so Deliver Touch Spells intentionally has no visual-line or
            // line-of-sight requirement. Only distance and immediate melee reach
            // matter. Use the phantom's actual threat-hand weapon range instead
            // of UnitEntityData.GetWeaponRange, which is not available in this API.
            var weapon = phantom.GetThreatHandMelee()?.Weapon;
            float weaponRange = weapon?.AttackRange.Meters ?? 5.Feet().Meters;
            float reach = weaponRange + (unit.View?.Corpulence ?? 0.5f) +
                (phantom.View?.Corpulence ?? 0.5f);
            return phantom.DistanceTo(unit) <= reach;
        }

        internal static bool Apply(AbilityEffectStickyTouch sticky, AbilityExecutionContext context, TargetWrapper target)
        {
            var ability = context?.Ability;
            var phantom = Phantom(ability);
            var unit = target?.Unit;
            if (phantom == null || unit == null || !CanDeliver(ability, target)) return false;
            var delivery = sticky?.TouchDeliveryAbility;
            var touch = delivery?.GetComponent<AbilityDeliverTouch>();
            if (delivery == null || touch?.TouchWeapon == null) return false;

            RuleAttackRoll roll = null;
            if (phantom.IsEnemy(unit) || unit.Descriptor.State.HasCondition(UnitCondition.Confusion))
            {
                roll = context.TriggerRule(new RuleAttackRoll(
                    phantom, unit, touch.TouchWeapon.CreateEntity<ItemEntityWeapon>(), 0));
                roll.ConsumeMirrorImageIfNecessary();
                if (!roll.IsHit) return true;
            }

            // Build an execution context bound to the delivery blueprint so
            // ContextRankConfig / ContextCalculateSharedValue on the delivery
            // ability (e.g. CureLightWounds vs CureLightWoundsCast) evaluate
            // properly while preserving the Spiritualist's caster, spellbook,
            // caster level, DC, metamagic and spell penetration.
            var deliveryData = new AbilityData(ability, delivery);
            var deliveryContext = new AbilityExecutionContext(
                deliveryData, context.Params, target, context.RulebookContext, context.MaybeCaster)
            {
                AttackRoll = roll,
                ForceAlwaysHit = context.ForceAlwaysHit,
                ForceIgnoreSpellResist = context.ForceIgnoreSpellResist,
                DisableLog = context.DisableLog,
                CommandType = context.CommandType
            };
            deliveryContext.Recalculate();

            foreach (var effect in delivery.GetComponents<AbilityApplyEffect>())
                effect.Apply(deliveryContext, target);
            return true;
        }
    }

    // ---- Native damage, action, mount and rest integration ----
    internal static class Phantom0085Patches
    {
        [HarmonyPatch]
        internal static class AreaEffectEndedPurge
        {
            private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(AreaEffectEntityData), nameof(AreaEffectEntityData.ForceEnd));
                yield return AccessTools.Method(typeof(AreaEffectEntityData), nameof(AreaEffectEntityData.HandleEnd));
            }

            [HarmonyPostfix]
            private static void Postfix(AreaEffectEntityData __instance)
                => Phantom0085AuraHygiene.PurgeForArea(__instance);
        }

        [HarmonyPatch(typeof(AbilityEffectStickyTouch), nameof(AbilityEffectStickyTouch.Apply))]
        internal static class DeliverTouchApply
        {
            [HarmonyPrefix]
            private static bool Prefix(AbilityEffectStickyTouch __instance,
                AbilityExecutionContext context, TargetWrapper target)
                => !Phantom0085DeliverTouch.Apply(__instance, context, target);
        }

        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.GetApproachDistance))]
        internal static class DeliverTouchApproach
        {
            [HarmonyPostfix]
            private static void Postfix(AbilityData __instance, UnitEntityData target, ref float __result)
            {
                if (target == null || !Phantom0085DeliverTouch.CanDeliver(__instance, new TargetWrapper(target))) return;
                // The target is already within the manifested phantom's touch
                // reach. Do not force the Spiritualist to walk into melee too.
                __result = Math.Max(__result, __instance.Caster.Unit.DistanceTo(target) +
                    (__instance.Caster.Unit.View?.Corpulence ?? 0.5f) +
                    (target.View?.Corpulence ?? 0.5f));
            }
        }

        [HarmonyPatch(typeof(Kingmaker.UnitLogic.Commands.UnitUseAbility), nameof(Kingmaker.UnitLogic.Commands.UnitUseAbility.Init))]
        internal static class DeliverTouchRealTimeApproach
        {
            [HarmonyPostfix]
            private static void Postfix(Kingmaker.UnitLogic.Commands.UnitUseAbility __instance, UnitEntityData executor)
            {
                if (executor == null || !(__instance.Target?.Unit is UnitEntityData target) ||
                    !Phantom0085DeliverTouch.CanDeliver(__instance.Ability, new TargetWrapper(target))) return;
                __instance.ApproachRadius = Math.Max(__instance.ApproachRadius, executor.DistanceTo(target) +
                    (executor.View?.Corpulence ?? 0.5f) +
                    (target.View?.Corpulence ?? 0.5f));
            }
        }

        [HarmonyPatch(typeof(UnitPartTouch), nameof(UnitPartTouch.HandleObjectLeaveCombat))]
        internal static class HeldTouchCleanup
        {
            private static readonly HashSet<BlueprintGuid> EmotionalPowers = new HashSet<BlueprintGuid>(
                Spiritualist0085Ids.Emotions.SelectMany(row => Enumerable.Range(0, row.SlaGuids.Length)
                    .Select(slot => Spiritualist0085Ids.Id(row.Name + "SpiritSpell" + slot))));

            internal static bool IsEmotionalPower(BlueprintAbility ability)
                => ability != null && ability.Type == AbilityType.SpellLike &&
                    EmotionalPowers.Contains((ability.Parent ?? ability).AssetGuid);

            [HarmonyTranspiler]
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> source)
            {
                var instructions = source.ToList();
                var restore = AccessTools.Method(typeof(Spellbook), nameof(Spellbook.RestoreSpontaneousSlots), new[] { typeof(int), typeof(int) });
                var calls = instructions.Where(i => i.Calls(restore)).ToArray();
                if (calls.Length != 1)
                {
                    ModEntry.LogSpellDiagnostic("0085 held touch cleanup: native spontaneous slot recovery was not found.");
                    return instructions;
                }
                var call = calls[0];
                var argument = new CodeInstruction(OpCodes.Ldarg_0);
                argument.labels.AddRange(call.labels);
                call.labels.Clear();
                call.opcode = OpCodes.Call;
                call.operand = AccessTools.Method(typeof(HeldTouchCleanup), nameof(RestoreSlot));
                instructions.Insert(instructions.IndexOf(call), argument);
                return instructions;
            }

            private static void RestoreSlot(Spellbook book, int level, int amount, UnitPartTouch touch)
            {
                if (!IsEmotionalPower(touch.Ability?.StickyTouch?.Blueprint))
                    book.RestoreSpontaneousSlots(level, amount);
            }
        }

        internal static bool IsPrivatePetGrant(AddPet grant)
            => grant.Type == Spiritualist0085Ids.PhantomPetType && grant.Pet?.GetComponent<Phantom0085Marker>() != null;

        private static bool IsPrivatePhantom(UnitPartPet pet)
            => pet != null && pet.Type == Spiritualist0085Ids.PhantomPetType && Phantom0085Marker.IsPhantom(pet.Owner);

        [HarmonyPatch]
        internal static class ExistingPetReference
        {
            private static readonly System.Reflection.PropertyInfo Owner = AccessTools.Property(typeof(AddPet), "Owner");
            private static readonly System.Reflection.PropertyInfo Data = AccessTools.Property(typeof(AddPet), "Data");

            private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(AddPet), "TryUpdatePet");
                yield return AccessTools.Method(typeof(AddPet), "OnDeactivate");
            }

            internal static bool WaitingForRecordedPet(UnitReference reference, UnitEntityData unit)
                => !string.IsNullOrEmpty(reference.UniqueId) && ReferenceEquals(unit, null);

            internal static bool RetiredRecordedPet(UnitEntityData pet)
                => pet != null && pet.DestroyMark && pet.Master == null;

            [HarmonyTranspiler]
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> source, System.Reflection.MethodBase __originalMethod)
            {
                if (__originalMethod.Name != "TryUpdatePet") return source;
                var instructions = source.ToList();
                var setInGame = AccessTools.PropertySetter(typeof(EntityDataBase), nameof(EntityDataBase.IsInGame));
                var calls = instructions.Where(instruction => instruction.Calls(setInGame)).ToArray();
                if (calls.Length != 1)
                {
                    ModEntry.LogSpellDiagnostic("0085 reconnect: native pet visibility assignment was not found.");
                    return instructions;
                }
                calls[0].opcode = OpCodes.Call;
                calls[0].operand = AccessTools.Method(typeof(ExistingPetReference), nameof(TransferNativeVisibility));
                return instructions;
            }

            private static void TransferNativeVisibility(UnitEntityData pet, bool visible)
            {
                // SetMaster's add event can already have restored the native hidden flag.
                var part = pet.Get<UnitPartPet>();
                pet.IsInGame = visible && !(part?.ShouldBeHidden == true && IsPrivatePhantom(part));
            }

            [HarmonyPrefix]
            private static bool Prefix(AddPet __instance, System.Reflection.MethodBase __originalMethod)
            {
                if (!IsPrivatePetGrant(__instance)) return true;
                var owner = (UnitEntityData)Owner.GetValue(__instance);
                if (owner == null || owner.IsPet || !owner.PreviewOf.IsEmpty) return false;
                // Native AddPet registers its spawn callback while the owner has no holding state.
                if (__originalMethod.Name == "TryUpdatePet" && owner.HoldingState == null) return true;
                var reference = ((AddPetData)Data.GetValue(__instance)).SpawnedPetRef;
                var pet = reference.Value;
                if (WaitingForRecordedPet(reference, pet) || RetiredRecordedPet(pet)) return false;
                if (pet == null || pet.Blueprint == __instance.Pet && (pet.Master == null || pet.Master == owner))
                    return true;
                ModEntry.LogSpellDiagnostic($"0085 ignored foreign recorded pet {pet.UniqueId} for owner {owner.UniqueId}.");
                return false;
            }
        }

        // A zero-level phantom is a fully initialized pet, not a new player
        // character. LevelUpState normally converts every level 0 -> 1 LevelUp
        // request into CharGen mode, which asks for race, gender, portrait, voice,
        // alignment and name. Pets have none of those selectable datasets, so the
        // phase list renders as an empty screen. Keep this one private pet type in
        // ordinary LevelUp mode; class, feat and skill allocation then use the same
        // path as later phantom levels.
        [HarmonyPatch(typeof(Kingmaker.UnitLogic.Class.LevelUp.LevelUpState), MethodType.Constructor,
            typeof(UnitEntityData), typeof(Kingmaker.UnitLogic.Class.LevelUp.LevelUpState.CharBuildMode), typeof(bool))]
        internal static class PhantomFirstLevelMode
        {
            private static readonly System.Reflection.FieldInfo ModeField =
                AccessTools.Field(typeof(Kingmaker.UnitLogic.Class.LevelUp.LevelUpState), "Mode");

            [HarmonyPostfix]
            private static void Postfix(Kingmaker.UnitLogic.Class.LevelUp.LevelUpState __instance,
                UnitEntityData unit, Kingmaker.UnitLogic.Class.LevelUp.LevelUpState.CharBuildMode mode)
            {
                if (unit == null || unit.Progression.CharacterLevel != 0 ||
                    mode != Kingmaker.UnitLogic.Class.LevelUp.LevelUpState.CharBuildMode.LevelUp ||
                    !Phantom0085Marker.IsPhantom(unit)) return;

                ModeField?.SetValue(__instance,
                    Kingmaker.UnitLogic.Class.LevelUp.LevelUpState.CharBuildMode.LevelUp);
                __instance.CanSelectPortrait = false;
                __instance.CanSelectRace = false;
                __instance.CanSelectGender = false;
                __instance.CanSelectAlignment = false;
                __instance.CanSelectName = false;
                __instance.CanSelectVoice = false;
                ModEntry.LogSpellDiagnostic("0085 phantom first level kept in LevelUp mode.");
            }
        }

        // PrestigePlus FixNoToybox2 calls ProgressionVms.First() while disposing
        // ClassProgressionVM. A first-level phantom can legitimately create an
        // empty progression list, so that third-party prefix throws before the UI
        // finishes switching phases and leaves the level-up window blank. Insert a
        // temporary null sentinel before third-party prefixes run; FixNoToybox2
        // recognizes that sentinel and replaces the list with a fresh empty list.
        // Non-empty progression lists and normal characters are left untouched.
        [HarmonyPatch(typeof(Kingmaker.UI.MVVM._VM.ServiceWindows.CharacterInfo.Sections.Progression.Main.ClassProgressionVM),
            "DisposeImplementation")]
        [HarmonyPriority(Priority.First)]
        internal static class EmptyClassProgressionCompatibility
        {
            [HarmonyPrefix]
            private static void Prefix(
                Kingmaker.UI.MVVM._VM.ServiceWindows.CharacterInfo.Sections.Progression.Main.ClassProgressionVM __instance)
            {
                var progressions = __instance?.ProgressionVms;
                if (progressions != null && progressions.Count == 0)
                    progressions.Add(null);
            }
        }

        [HarmonyPatch(typeof(AddPet), "TryLevelUpPet")]
        internal static class PetLevelOverride
        {
            private static readonly System.Reflection.PropertyInfo Data = AccessTools.Property(typeof(AddPet), "Data");
            private static readonly System.Reflection.MethodInfo GetPetLevel = AccessTools.Method(typeof(AddPet), "GetPetLevel");

            // A phantom levels exactly like an animal companion: native AddPet banks
            // experience up to the pet level and leaves the class levels to the
            // level-up screen, so the player allocates the phantom's feat picks and
            // skill ranks himself. That native branch is gated on
            // Type == PetType.AnimalCompanion, which a private pet type can never
            // satisfy, so the same two steps are performed here for phantoms only.
            // AddClassLevels.LevelUp (the branch every other pet type takes) would
            // instead inject the levels silently and skip the player entirely.
            [HarmonyPrefix]
            private static bool Prefix(AddPet __instance)
            {
                if (!IsPrivatePetGrant(__instance)) return true;
                var data = (AddPetData)Data.GetValue(__instance);
                data.AutoLevelup = false;
                var pet = data.SpawnedPetRef.Value;
                if (pet == null) return false;
                // Without an AddClassLevels on the unit there is nothing the level-up
                // screen could add levels of, so banked experience would never be spent.
                if (pet.Blueprint == null || pet.Blueprint.GetComponent<AddClassLevels>() == null) return false;
                int target = PetLevel(__instance);
                int current = pet.Descriptor.Progression.CharacterLevel;
                if (target <= current) return false;
                int bonus = Kingmaker.Blueprints.Root.BlueprintRoot.Instance.Progression.XPTable.GetBonus(target);
                ModEntry.LogSpellDiagnostic("0085 phantom level-up queued " + current + " -> " + target + ".");
                pet.Descriptor.Progression.AdvanceExperienceTo(bonus, log: false, allowForPet: true);
                return false;
            }

            private static int PetLevel(AddPet instance)
            {
                if (GetPetLevel == null) return 0;
                try { return (int)GetPetLevel.Invoke(instance, null); }
                catch (Exception e)
                {
                    ModEntry.LogSpellDiagnostic("0085 phantom pet level failed: " + e.GetType().Name);
                    return 0;
                }
            }

            [HarmonyTranspiler]
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> source)
            {
                var instructions = source.ToList();
                var getter = AccessTools.PropertyGetter(typeof(AddClassLevelsToPets), nameof(AddClassLevelsToPets.LevelsProgression));
                var calls = instructions.Where(i => i.Calls(getter)).ToArray();
                if (calls.Length != 1)
                {
                    ModEntry.LogSpellDiagnostic("0085 pet level override: native owner progression lookup was not found.");
                    return instructions;
                }
                var call = calls[0];
                var argument = new CodeInstruction(OpCodes.Ldarg_0);
                argument.labels.AddRange(call.labels);
                call.labels.Clear();
                call.opcode = OpCodes.Call;
                call.operand = AccessTools.Method(typeof(PetLevelOverride), nameof(OwnerProgression));
                instructions.Insert(instructions.IndexOf(call), argument);
                return instructions;
            }

            internal static AddClassLevels OwnerProgression(AddClassLevelsToPets ownerOverride, AddPet grant)
                => IsPrivatePetGrant(grant) ? null : ownerOverride?.LevelsProgression;
        }

        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.ActionType), MethodType.Getter)]
        internal static class SwitchFormActionType
        {
            private static readonly BlueprintGuid SwitchId = Spiritualist0085Ids.Id("SwitchPhantomFormAbility");

            [HarmonyPostfix]
            private static void Postfix(AbilityData __instance, ref UnitCommand.CommandType __result)
            {
                if (__instance?.Blueprint?.AssetGuid != SwitchId) return;
                var caster = __instance.Caster?.Unit;
                if (caster == null) return;
                __result = Phantom0085Link.ConfinedPet(caster) != null
                    ? UnitCommand.CommandType.Swift
                    : UnitCommand.CommandType.Move;
            }
        }

        [HarmonyPatch(typeof(Kingmaker.Controllers.Combat.UnitCombatJoinController), nameof(Kingmaker.Controllers.Combat.UnitCombatJoinController.Tick))]
        internal static class ConfinedFollowSync
        {
            [HarmonyPostfix]
            private static void Postfix()
            {
                var party = Game.Instance?.Player?.Party;
                if (party == null) return;
                foreach (var master in party)
                {
                    var part = master?.Get<UnitPartPhantom0085>();
                    if (part == null || !part.Confined) continue;
                    var pet = part.BoundPet(master);
                    if (pet == null || !Phantom0085Link.Alive(pet)) continue;
                    if (pet.IsInCombat) pet.LeaveCombat();
                    Phantom0085ConfinedState.HideView(pet);
                    Phantom0085Link.MoveBehindMaster(master, pet);
                }
            }
        }

        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.ActionType), MethodType.Getter)]
        internal static class ManifestOrConfineActionType
        {
            private static readonly BlueprintGuid ToggleId = Spiritualist0085Ids.Id("ManifestOrConfinePhantom");

            [HarmonyPostfix]
            private static void Postfix(AbilityData __instance, ref UnitCommand.CommandType __result)
            {
                if (__instance?.Blueprint?.AssetGuid != ToggleId) return;
                __result = UnitCommand.CommandType.Standard;
            }
        }

        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.RequireFullRoundAction), MethodType.Getter)]
        internal static class ManifestOrConfineFullRound
        {
            private static readonly BlueprintGuid ToggleId = Spiritualist0085Ids.Id("ManifestOrConfinePhantom");

            [HarmonyPostfix]
            private static void Postfix(AbilityData __instance, ref bool __result)
            {
                if (__instance?.Blueprint?.AssetGuid != ToggleId) return;
                var caster = __instance.Caster?.Unit;
                __result = caster != null && Phantom0085Link.ConfinedPet(caster) != null;
            }
        }

        [HarmonyPatch(typeof(UnitCommand), "OnEnded")]
        internal static class Tendril18FullAttackPatch
        {
            [ThreadStatic] private static bool RunningTendril18;

            private static UnitEntityData FindNearestEnemyInReach(UnitEntityData pet, UnitEntityData master)
            {
                var units = Game.Instance?.State?.Units;
                if (units == null) return null;
                float weaponRange = pet.GetThreatHandMelee()?.Weapon?.AttackRange.Meters ?? 1.8f;
                float petCorpulence = pet.View?.Corpulence ?? 0.5f;
                UnitEntityData best = null;
                float bestDist = float.MaxValue;
                foreach (var u in units)
                {
                    if (u == null || !u.IsInGame || u.State.IsDead || !u.IsEnemy(master)) continue;
                    float maxDist = weaponRange + petCorpulence + (u.View?.Corpulence ?? 0.5f);
                    float dist = pet.DistanceTo(u);
                    if (dist <= maxDist && dist < bestDist)
                    {
                        best = u;
                        bestDist = dist;
                    }
                }
                return best;
            }

            [HarmonyPostfix]
            private static void Postfix(UnitCommand __instance)
            {
                if (RunningTendril18) return;
                if (__instance is not UnitAttack attack || !attack.IsAttackFull ||
                    attack.Result != UnitCommand.ResultType.Success)
                    return;
                var master = attack.Executor;
                if (master == null || !master.IsInCombat || master.State.IsDead) return;
                var tendril18Bp = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Spiritualist0085Ids.Id("BondedTendrils18"));
                if (tendril18Bp == null || !master.HasFact(tendril18Bp)) return;
                var ectoSub = master.Buffs.Enumerable.FirstOrDefault(b =>
                    b.Blueprint.AssetGuid == Spiritualist0085Ids.Id("BondedEctoplasmicSubBuff"));
                if (ectoSub == null || !ectoSub.IsTurnedOn || ectoSub.IsSuppressed) return;
                var pet = Phantom0085Link.ConfinedPet(master);
                if (pet == null) return;

                var savedPos = pet.Position;
                pet.Position = master.Position;
                var rerollBp = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(Spiritualist0085Ids.Id("BondedTendrils18Reroll"));
                Buff rerollFact = rerollBp != null ? pet.Buffs.AddBuff(rerollBp, master, (TimeSpan?)null, AbilityParams.Empty) : null;
                RunningTendril18 = true;
                try
                {
                    var currentTarget = attack.Target;
                    if (currentTarget == null || currentTarget.State.IsDead || !currentTarget.IsEnemy(master))
                        currentTarget = FindNearestEnemyInReach(pet, master);
                    if (currentTarget == null) return;

                    bool first = true;
                    foreach (var info in UnitAttack.EnumerateFullAttack(pet))
                    {
                        var weapon = info.Hand?.MaybeWeapon;
                        if (weapon == null) continue;
                        if (currentTarget == null || currentTarget.State.IsDead || !currentTarget.IsEnemy(master))
                            currentTarget = FindNearestEnemyInReach(pet, master);
                        if (currentTarget == null) break;

                        Rulebook.Trigger(new RuleAttackWithWeapon(pet, currentTarget, weapon, info.AttackBonusPenalty)
                        {
                            Reason = new RuleReason(ectoSub.Context ?? new MechanicsContext(master, master, tendril18Bp)),
                            IsFullAttack = true,
                            IsFirstAttack = first
                        });
                        first = false;
                    }
                }
                finally
                {
                    RunningTendril18 = false;
                    rerollFact?.Remove();
                    pet.Position = savedPos;
                }
            }
        }

        [HarmonyPatch(typeof(RuleDealDamage), nameof(RuleDealDamage.OnTrigger))]
        internal static class ExactDamageTransfer
        {
            private sealed class Payment
            {
                internal readonly int Amount;
                internal readonly UnitEntityData Recipient;
                internal bool Applied;

                internal Payment(int amount, UnitEntityData recipient)
                {
                    Amount = amount;
                    Recipient = recipient;
                }
            }

            private static readonly ConditionalWeakTable<RuleDealDamage, Payment> Exact = new ConditionalWeakTable<RuleDealDamage, Payment>();
            private static readonly ConditionalWeakTable<RuleDealDamage, Payment> Payments = new ConditionalWeakTable<RuleDealDamage, Payment>();
            private static readonly System.Reflection.MethodInfo SetResult = AccessTools.PropertySetter(typeof(RuleDealDamage), "Result");
            private static readonly System.Reflection.MethodInfo SetRedirected = AccessTools.PropertySetter(typeof(RuleDealDamage), "RedirectedDamage");

            [HarmonyTranspiler]
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> source)
            {
                var instructions = source.ToList();
                var directDamage = AccessTools.Method(typeof(Kingmaker.Designers.GameHelper), nameof(Kingmaker.Designers.GameHelper.DealDirectDamage),
                    new[] { typeof(UnitEntityData), typeof(UnitEntityData), typeof(int) });
                var directCalls = instructions.Where(i => i.Calls(directDamage)).ToArray();
                var handleDamage = AccessTools.Method(typeof(ModifiableValueTemporaryHitPoints), nameof(ModifiableValueTemporaryHitPoints.HandleDamage));
                var hpCalls = instructions.Where(i => i.Calls(handleDamage)).ToArray();
                var damageSetter = AccessTools.PropertySetter(typeof(UnitEntityData), nameof(UnitEntityData.Damage));
                var damageWrites = instructions.Where(i => i.Calls(damageSetter)).ToArray();
                if (directCalls.Length != 1 || hpCalls.Length != 1 || damageWrites.Length != 1 ||
                    SetResult == null || SetRedirected == null)
                {
                    ModEntry.LogSpellDiagnostic("0085 exact damage transfer disabled: native damage application boundary was not found.");
                    return instructions;
                }

                var call = directCalls[0];
                var rule = new CodeInstruction(OpCodes.Ldarg_0);
                rule.labels.AddRange(call.labels);
                call.labels.Clear();
                call.operand = AccessTools.Method(typeof(ExactDamageTransfer), nameof(Deliver));
                instructions.Insert(instructions.IndexOf(call), rule);
                var hpCall = hpCalls[0];
                var payment = new CodeInstruction(OpCodes.Ldarg_0);
                payment.labels.AddRange(hpCall.labels);
                hpCall.labels.Clear();
                hpCall.opcode = OpCodes.Call;
                hpCall.operand = AccessTools.Method(typeof(ExactDamageTransfer), nameof(ApplyToHitPoints));
                instructions.Insert(instructions.IndexOf(hpCall), payment);
                // Settle after the native HP write, before observers can change the recipient.
                instructions.InsertRange(instructions.IndexOf(damageWrites[0]) + 1, new[]
                {
                    new CodeInstruction(OpCodes.Ldarg_0),
                    new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(ExactDamageTransfer), nameof(Settle)))
                });
                return instructions;
            }

            private static bool CanReceivePayment(RuleDealDamage deal, UnitEntityData recipient)
                => !UnitCommand.CommandTargetUntargetable(deal.Initiator, recipient, deal) &&
                    !Kingmaker.Designers.GameHelper.IsAttackingGreenNPC(deal.Initiator, recipient);

            private static void Settle(RuleDealDamage original)
            {
                if (!Exact.TryGetValue(original, out var payment)) return;
                var recipient = payment.Recipient;
                try
                {
                    if (Phantom0085Link.Alive(recipient) &&
                        ReferenceEquals(Phantom0085DamageTransfer.Counterpart(original.Target, out _), recipient) &&
                        CanReceivePayment(original, recipient))
                    {
                        var derived = new RuleDealDamage(original.Initiator, recipient, new DirectDamage(DiceFormula.Zero, payment.Amount))
                        {
                            Reason = original.Reason
                        };
                        Payments.Add(derived, payment);
                        Game.Instance.Rulebook.TriggerEvent(derived);
                    }
                }
                finally
                {
                    if (!payment.Applied)
                    {
                        // The victim's temporary HP was already handled by the native write.
                        original.Target.Damage += payment.Amount;
                        SetResult.Invoke(original, new object[] { original.Result + payment.Amount });
                        SetRedirected.Invoke(original, new object[] { 0 });
                        original.RedirectionTarget = default;
                        Exact.Remove(original);
                    }
                }
            }

            private static void Deliver(UnitEntityData initiator, UnitEntityData recipient, int amount, RuleDealDamage original)
            {
                if (!Exact.Remove(original))
                    Kingmaker.Designers.GameHelper.DealDirectDamage(initiator, recipient, amount);
            }

            private static int ApplyToHitPoints(ModifiableValueTemporaryHitPoints temporaryHp, int result, RuleDealDamage deal)
            {
                if (Payments.TryGetValue(deal, out var payment))
                {
                    SetResult.Invoke(deal, new object[] { payment.Amount });
                    SetRedirected.Invoke(deal, new object[] { 0 });
                    payment.Applied = true;
                    return payment.Amount;
                }

                int hpDamage = temporaryHp.HandleDamage(result);
                var recipient = Phantom0085DamageTransfer.ResolveRecipient(deal, hpDamage, out int amount);
                if (recipient == null || !CanReceivePayment(deal, recipient)) return hpDamage;
                Exact.Add(deal, new Payment(amount, recipient));
                SetResult.Invoke(deal, new object[] { result - amount });
                SetRedirected.Invoke(deal, new object[] { amount });
                deal.RedirectionTarget = recipient;
                return hpDamage - amount;
            }
        }

        private static readonly BlueprintGuid ExpandedContentAid = BlueprintGuid.Parse("1eea0d80c6b7407aa8a902f6e750ea95");
        private static readonly BlueprintGuid ExpandedContentSwiftAid = BlueprintGuid.Parse("840e53983d9843489554f76cc764b776");
        private static readonly BlueprintGuid NativeSkillAbilities = BlueprintGuid.Parse("e4c33ff99d638744686112e2a5f49856");
        private static readonly BlueprintGuid HatedTargetAbility = Spiritualist0085Ids.Id("HatredHatedTargetAbility");
        private static readonly BlueprintGuid InternalizedHatedTargetAbility = Spiritualist0085Ids.Id("InternalizedHatredHatedTargetAbility");
        private static readonly BlueprintGuid PhantomClass = Spiritualist0085Ids.Id("PhantomClass");
        private static readonly HashSet<BlueprintGuid> ProviderAidBuffs = new HashSet<BlueprintGuid>
        {
            BlueprintGuid.Parse("31f151cd84d54ffcbf522cd7f4325bb6"), // AidAnotherDefenceBuff
            BlueprintGuid.Parse("bbbf1252b3644ed88703a93fdd5d3602"), // AidAnotherOffenceBuff
            BlueprintGuid.Parse("383e54f3fc234904bbaf8feae5bee2dc"), // SwiftAidAnotherDefenceBuff
            BlueprintGuid.Parse("604f41a042b745f7b26ac0da38e3ece3")  // SwiftAidAnotherOffenceBuff
        };
        private static readonly HashSet<BlueprintGuid> AllAidBuffs = new HashSet<BlueprintGuid>
        {
            BlueprintGuid.Parse("31f151cd84d54ffcbf522cd7f4325bb6"),
            BlueprintGuid.Parse("bbbf1252b3644ed88703a93fdd5d3602"),
            BlueprintGuid.Parse("383e54f3fc234904bbaf8feae5bee2dc"),
            BlueprintGuid.Parse("604f41a042b745f7b26ac0da38e3ece3"),
            BlueprintGuid.Parse("3dfd2e7f-c592-46d5-a33e-a7ff1c1d3782"), // PerfectAidAnotherDefenceBuff
            BlueprintGuid.Parse("a50c5d24-1100-48ac-9ef3-3ebeb6d00a58")  // PerfectAidAnotherOffenceBuff
        };
        private static readonly HashSet<BlueprintGuid> ProviderAidSubAbilities = new HashSet<BlueprintGuid>
        {
            BlueprintGuid.Parse("4c2985ad-5b00-4fed-b94b-3467b80b793a"), // AidAnotherDefenceAbility
            BlueprintGuid.Parse("0b051b7c-166c-4b90-93ed-dbc42af2bb45"), // AidAnotherOffenceAbility
            BlueprintGuid.Parse("c341e4ae-f26c-4189-af2a-1d72c994c1e3"), // SwiftAidAnotherDefenceAbility
            BlueprintGuid.Parse("eda56623-9a34-4d69-bc78-7a4fcaabc092")  // SwiftAidAnotherOffenceAbility
        };

        internal static BlueprintAbility ProviderAidAnother(UnitEntityData caster)
        {
            var aid = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(ExpandedContentAid);
            if (aid == null) return null;
            if (caster.HasFact(aid)) return aid;
            var skillAbilities = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(NativeSkillAbilities)?.GetComponent<AddFacts>();
            return skillAbilities != null && skillAbilities.Facts.Any(f => f?.AssetGuid == ExpandedContentAid) ? aid : null;
        }

        internal static Feature ActiveFeature(UnitEntityData unit, string token)
        {
            var blueprint = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Spiritualist0085Ids.Id(token));
            var fact = blueprint == null ? null : unit?.Progression.Features.GetFact(blueprint);
            return fact?.IsTurnedOn == true ? fact : null;
        }

        [HarmonyPatch(typeof(AbilityData), nameof(AbilityData.ActionType), MethodType.Getter)]
        internal static class AidAnotherAction
        {
            [HarmonyPostfix]
            private static void Postfix(AbilityData __instance, ref UnitCommand.CommandType __result)
            {
                var ability = __instance.Blueprint;
                var root = (ability.Parent ?? ability).AssetGuid;
                if (root == HatedTargetAbility)
                {
                    var unit = __instance.Caster?.Unit;
                    if (Phantom0085Marker.IsPhantom(unit))
                    {
                        var actualized = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Spiritualist0085Ids.Id("HatredActualizedHate"));
                        int level = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(PhantomClass) is BlueprintCharacterClass cls
                            ? unit.Progression.GetClassLevel(cls)
                            : 0;
                        if ((actualized != null && unit.HasFact(actualized)) || level >= 20)
                            __result = UnitCommand.CommandType.Free;
                        else if (level >= 7)
                            __result = UnitCommand.CommandType.Swift;
                    }
                    return;
                }
                if (root == InternalizedHatedTargetAbility)
                {
                    var unit = __instance.Caster?.Unit;
                    var actualized = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Spiritualist0085Ids.Id("InternalizedHatredActualizedHate"));
                    if (unit != null && actualized != null && unit.HasFact(actualized))
                        __result = UnitCommand.CommandType.Free;
                    return;
                }
                if (__result != UnitCommand.CommandType.Standard && __result != UnitCommand.CommandType.Move) return;
                if (root != ExpandedContentAid && root != ExpandedContentSwiftAid) return;
                var caster = __instance.Caster?.Unit;
                if (caster == null) return;
                var feature = ActiveFeature(caster, "KindnessExceptionalAid")
                    ?? ActiveFeature(caster, "InternalizedKindnessExceptionalAid")
                    ?? ActiveFeature(caster, "KindnessExpandedAid")
                    ?? ActiveFeature(caster, "InternalizedKindnessExpandedAid");
                var action = feature?.Blueprint.GetComponent<Phantom0085AidAnotherActionType>();
                if (action != null) __result = action.ActionType;
            }
        }

        [HarmonyPatch(typeof(ContextValue), nameof(ContextValue.Calculate), new[] { typeof(MechanicsContext) })]
        internal static class ProviderBenevolentBonus
        {
            [HarmonyPostfix]
            private static void Postfix(ContextValue __instance, MechanicsContext context, ref int __result)
            {
                if (__instance.ValueType != ContextValueType.Simple || (__result != -2 && __result != -1) ||
                    context?.AssociatedBlueprint == null || !ProviderAidBuffs.Contains(context.AssociatedBlueprint.AssetGuid))
                    return;
                var caster = context.MaybeCaster;
                if (caster == null) return;
                int extra = Phantom0085AidHelper.BonusFor(caster) - 2;
                if (extra > 0) __result -= extra;
            }
        }

        [HarmonyPatch(typeof(ContextActionRemoveSelf), nameof(ContextActionRemoveSelf.RunAction))]
        internal static class AidAnotherFullRoundPatch
        {
            [HarmonyPrefix]
            private static bool Prefix()
            {
                var buff = ContextData<Buff.Data>.Current?.Buff;
                if (buff?.Blueprint == null || !AllAidBuffs.Contains(buff.Blueprint.AssetGuid)) return true;
                var caster = buff.Context?.MaybeCaster;
                if (caster == null) return true;
                if (ActiveFeature(caster, "KindnessBenevolent") != null ||
                    ActiveFeature(caster, "InternalizedKindnessBenevolent") != null)
                    return false;
                return true;
            }
        }

        [HarmonyPatch(typeof(AbilityEffectRunAction), nameof(AbilityEffectRunAction.Apply))]
        internal static class ExceptionalAidReachPatch
        {
            [ThreadStatic] private static bool Reentering;

            [HarmonyPostfix]
            private static void Postfix(AbilityEffectRunAction __instance, AbilityExecutionContext context, TargetWrapper target)
            {
                if (Reentering || __instance == null || context == null) return;
                var bp = context.AbilityBlueprint;
                if (bp == null || !ProviderAidSubAbilities.Contains(bp.AssetGuid)) return;

                var caster = context.MaybeCaster;
                if (caster == null) return;
                if (ActiveFeature(caster, "KindnessExceptionalAid") == null &&
                    ActiveFeature(caster, "InternalizedKindnessExceptionalAid") == null)
                    return;

                var units = Game.Instance?.State?.Units;
                if (units == null) return;

                float weaponRange = caster.GetThreatHandMelee()?.Weapon?.AttackRange.Meters ?? 1.8f;
                float casterCorpulence = caster.View?.Corpulence ?? 0.5f;
                var primaryTarget = target?.Unit;

                Reentering = true;
                try
                {
                    foreach (var unit in units)
                    {
                        if (unit == null || unit == primaryTarget || unit == caster || !Phantom0085Link.Alive(unit)) continue;
                        if (!unit.IsEnemy(caster)) continue;
                        float reach = weaponRange + casterCorpulence + (unit.View?.Corpulence ?? 0.5f);
                        if (caster.DistanceTo(unit) > reach) continue;
                        using (context.GetDataScope(unit))
                            __instance.Actions.Run();
                    }
                }
                finally
                {
                    Reentering = false;
                }
            }
        }

        // Target validation and the actual rider both call this predicate.
        [HarmonyPatch(typeof(AbilityTargetIsSuitableMount), nameof(AbilityTargetIsSuitableMount.CanMount))]
        internal static class MountTargetExclusion
        {
            [HarmonyPrefix]
            private static bool Prefix(UnitEntityData pet, ref bool __result)
            {
                if (!IsPrivatePhantom(pet?.Get<UnitPartPet>())) return true;
                __result = false;
                return false;
            }
        }

        [HarmonyPatch(typeof(UnitPartPetMaster), "UpdateMountAbility")]
        internal static class MountSuppression
        {
            [HarmonyTranspiler]
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> source)
            {
                var instructions = source.ToList();
                var type = AccessTools.PropertyGetter(typeof(UnitPartPet), nameof(UnitPartPet.Type));
                var calls = instructions.Where(instruction => instruction.Calls(type)).ToArray();
                if (calls.Length != 2)
                {
                    ModEntry.LogSpellDiagnostic("0085 mount button: native pet eligibility checks were not found.");
                    return instructions;
                }
                var mountType = AccessTools.Method(typeof(MountSuppression), nameof(NativeMountType));
                foreach (var call in calls)
                {
                    call.opcode = OpCodes.Call;
                    call.operand = mountType;
                }
                return instructions;
            }

            // Feed the native exclusion only within the mount-button scan.
            internal static PetType NativeMountType(UnitPartPet pet)
                => IsPrivatePhantom(pet) ? PetType.Clone : pet.Type;
        }

        [HarmonyPatch(typeof(Kingmaker.Controllers.Rest.RestController), "ResurrectDeadUnits")]
        internal static class RestResurrectionQueue
        {
            [HarmonyTranspiler]
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> source)
            {
                var instructions = source.ToList();
                var getParty = AccessTools.Method(typeof(CampingState), nameof(CampingState.GetPartyUnitsForRest));
                var calls = instructions.Where(i => i.Calls(getParty)).ToArray();
                if (calls.Length != 2)
                {
                    ModEntry.LogSpellDiagnostic("0085 rest resurrection queue extension disabled: the two native rest queries were not found.");
                    return instructions;
                }
                // Only extend the resurrection loop. The second query handles Death's Door.
                calls[0].operand = AccessTools.Method(typeof(RestResurrectionQueue), nameof(GetResurrectionUnits));
                return instructions;
            }

            private static IEnumerable<UnitEntityData> GetResurrectionUnits(bool removePets, bool includeDeadAndParalyzed)
            {
                var nativeUnits = CampingState.GetPartyUnitsForRest(removePets, includeDeadAndParalyzed).ToList();
                var queued = new HashSet<UnitEntityData>(nativeUnits);
                foreach (var master in nativeUnits.ToArray())
                {
                    var part = master.Get<UnitPartPhantom0085>();
                    var pet = part?.BoundPet(master);
                    if (pet == null || !pet.Descriptor.State.IsFinallyDead) continue;
                    if (pet.State.Features.ResurrectOnRest && queued.Add(pet)) nativeUnits.Add(pet);
                }
                foreach (var unit in nativeUnits)
                {
                    var master = unit.Master;
                    var part = master?.Get<UnitPartPhantom0085>();
                    bool recovery = unit.Descriptor.State.IsFinallyDead && part?.BoundPet(master) == unit;
                    yield return unit;
                    // The native rest loop can set Conscious directly if its usual life-state
                    // event did not run. Only revisit visibility when recovery still needs it.
                    if (recovery && Phantom0085Link.Alive(unit) && !part.PendingManifest &&
                        (part.Confined || !unit.IsInGame || unit.Get<UnitPartPet>()?.ShouldBeHidden == true ||
                            !Phantom0085Link.SameLocalArea(master, unit)) && part.BoundPet(master) == unit)
                        Phantom0085Link.RestoreAfterRecovery(master, unit, part);
                }
            }
        }

        [HarmonyPatch]
        internal static class SpiritSpellTooltip
        {
            private static readonly BlueprintGuid SpiritSpellId = Spiritualist0085Ids.Id("SpiritSpell");

            private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(Kingmaker.UI.MVVM._VM.Tooltip.Templates.TooltipTemplateLevelUpFeature), "GetBody",
                    new[] { typeof(Owlcat.Runtime.UI.Tooltips.TooltipTemplateType) });
                yield return AccessTools.Method(typeof(Kingmaker.UI.MVVM._VM.Tooltip.Templates.TooltipTemplateUIFeature), "GetBody",
                    new[] { typeof(Owlcat.Runtime.UI.Tooltips.TooltipTemplateType) });
                yield return AccessTools.Method(typeof(Kingmaker.UI.MVVM._VM.Tooltip.Templates.TooltipTemplateFeature), "GetBody",
                    new[] { typeof(Owlcat.Runtime.UI.Tooltips.TooltipTemplateType) });
            }

            [HarmonyPostfix]
            private static void Postfix(object __instance, ref IEnumerable<Owlcat.Runtime.UI.Tooltips.ITooltipBrick> __result)
            {
                if (__instance == null || __result == null) return;
                BlueprintFeatureBase blueprint = null;
                UnitEntityData unit = null;
                Kingmaker.UnitLogic.Class.LevelUp.LevelUpState levelUpState = null;

                if (__instance is Kingmaker.UI.MVVM._VM.Tooltip.Templates.TooltipTemplateLevelUpFeature lvl)
                {
                    var info = AccessTools.Property(typeof(Kingmaker.UI.MVVM._VM.Tooltip.Templates.TooltipTemplateLevelUp), "FeatureInfo")
                        ?.GetValue(lvl) as Kingmaker.UI.MVVM._VM.Tooltip.Templates.FeatureInformation;
                    blueprint = info?.BlueprintFeature;
                    unit = info?.Unit;
                    levelUpState = info?.LevelUpState;
                }
                else if (__instance is Kingmaker.UI.MVVM._VM.Tooltip.Templates.TooltipTemplateUIFeature ui)
                {
                    var uiFeature = AccessTools.Field(typeof(Kingmaker.UI.MVVM._VM.Tooltip.Templates.TooltipTemplateUIFeature), "m_UIFeature")
                        ?.GetValue(ui) as Kingmaker.UI.ServiceWindow.CharacterScreen.UIFeature;
                    blueprint = uiFeature?.Feature;
                    unit = uiFeature?.Unit;
                }
                else if (__instance is Kingmaker.UI.MVVM._VM.Tooltip.Templates.TooltipTemplateFeature feat)
                {
                    blueprint = feat.BlueprintFeatureBase;
                    var feature = AccessTools.Field(typeof(Kingmaker.UI.MVVM._VM.Tooltip.Templates.TooltipTemplateFeature), "m_Feature")
                        ?.GetValue(feat) as Feature;
                    unit = feature?.Owner?.Unit;
                }

                if (blueprint == null || blueprint.AssetGuid != SpiritSpellId) return;

                string emotion = unit?.Get<UnitPartPhantom0085>()?.Emotion;
                if (string.IsNullOrEmpty(emotion) && unit != null)
                {
                    foreach (var row in Spiritualist0085Ids.Emotions)
                    {
                        var prog = ResourcesLibrary.TryGetBlueprint<BlueprintProgression>(Spiritualist0085Ids.Id(row.Name + "Emotion"));
                        if (prog != null && unit.HasFact(prog))
                        {
                            emotion = row.Name;
                            break;
                        }
                    }
                }
                if (string.IsNullOrEmpty(emotion) && levelUpState?.Selections != null)
                {
                    foreach (var sel in levelUpState.Selections)
                    {
                        var selectedBp = sel?.SelectedItem?.Feature;
                        if (selectedBp == null) continue;
                        var match = Spiritualist0085Ids.Emotions.FirstOrDefault(r =>
                            Spiritualist0085Ids.Id(r.Name + "Emotion") == selectedBp.AssetGuid);
                        if (match != null)
                        {
                            emotion = match.Name;
                            break;
                        }
                    }
                }

                var list = __result.ToList();
                if (string.IsNullOrEmpty(emotion))
                {
                    list.Add(new Kingmaker.UI.MVVM._VM.Tooltip.Bricks.TooltipBrickTitle("当前情感羁绊类法术能力",
                        Kingmaker.UI.MVVM._VM.Tooltip.Bricks.TooltipTitleType.H3));
                    list.Add(new Kingmaker.UI.MVVM._VM.Tooltip.Bricks.TooltipBrickText("尚未选择魅影情感羁绊，选择后将在此显示对应类法术能力。"));
                    __result = list;
                    return;
                }

                list.Add(new Kingmaker.UI.MVVM._VM.Tooltip.Bricks.TooltipBrickTitle($"当前情感羁绊（{emotion}）类法术能力",
                    Kingmaker.UI.MVVM._VM.Tooltip.Bricks.TooltipTitleType.H3));
                var levels = new[] { 1, 7, 9, 16 };
                for (int i = 0; i < 4; i++)
                {
                    var sla = ResourcesLibrary.TryGetBlueprint<BlueprintAbility>(Spiritualist0085Ids.Id(emotion + "SpiritSpell" + i));
                    if (sla == null) continue;
                    list.Add(new Kingmaker.UI.MVVM._VM.Tooltip.Bricks.TooltipBrickFeature(sla, $"{levels[i]}级"));
                }
                __result = list;
            }
        }

        [HarmonyPatch(typeof(ContextRankConfig), "GetBaseValue", new[] { typeof(MechanicsContext) })]
        internal static class PhantomBarbarianRankPatch
        {
            private static readonly BlueprintGuid BarbarianGuid = BlueprintGuid.Parse("f7d7eb166b3dd594fb330d085df41853");
            private static readonly AccessTools.FieldRef<ContextRankConfig, ContextRankBaseValueType> BaseValueTypeRef =
                AccessTools.FieldRefAccess<ContextRankConfig, ContextRankBaseValueType>("m_BaseValueType");
            private static readonly AccessTools.FieldRef<ContextRankConfig, BlueprintCharacterClassReference[]> ClassListRef =
                AccessTools.FieldRefAccess<ContextRankConfig, BlueprintCharacterClassReference[]>("m_Class");
            private static readonly AccessTools.FieldRef<ContextRankConfig, bool> ExceptClassesRef =
                AccessTools.FieldRefAccess<ContextRankConfig, bool>("m_ExceptClasses");

            [HarmonyPostfix]
            private static void Postfix(ContextRankConfig __instance, MechanicsContext context, ref int __result)
            {
                if (__instance == null || context == null) return;
                var valueType = BaseValueTypeRef(__instance);
                if (valueType != ContextRankBaseValueType.ClassLevel &&
                    valueType != ContextRankBaseValueType.SummClassLevelWithArchetype &&
                    valueType != ContextRankBaseValueType.MaxClassLevelWithArchetype &&
                    valueType != ContextRankBaseValueType.OwnerSummClassLevelWithArchetype)
                    return;
                if (ExceptClassesRef(__instance)) return;
                var classes = ClassListRef(__instance);
                if (classes == null || !classes.Any(r => r != null && r.Guid == BarbarianGuid)) return;

                var unit = valueType == ContextRankBaseValueType.OwnerSummClassLevelWithArchetype
                    ? context.MaybeOwner
                    : context.MaybeCaster;
                if (unit?.Progression == null) return;

                if (Phantom0085Marker.IsPhantom(unit))
                {
                    var pGuid = Spiritualist0085Ids.Id("PhantomClass");
                    if (classes.Any(r => r != null && r.Guid == pGuid)) return;
                    var pCls = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(pGuid);
                    if (pCls == null) return;
                    int pLevel = unit.Progression.GetClassLevel(pCls);
                    if (pLevel <= 0) return;
                    __result = valueType == ContextRankBaseValueType.MaxClassLevelWithArchetype
                        ? Math.Max(__result, pLevel)
                        : __result + pLevel;
                    return;
                }

                var internalRage = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Spiritualist0085Ids.Id("InternalizedAngerSpiritRage"));
                var internalFury = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Spiritualist0085Ids.Id("InternalizedAngerExpandedFury"));
                if ((internalRage != null && unit.HasFact(internalRage)) ||
                    (internalFury != null && unit.HasFact(internalFury)))
                {
                    var sGuid = Spiritualist0085Ids.Id(Spiritualist0085.RootToken);
                    if (classes.Any(r => r != null && r.Guid == sGuid)) return;
                    var sCls = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(sGuid);
                    if (sCls == null) return;
                    int sLevel = unit.Progression.GetClassLevel(sCls);
                    if (sLevel <= 0) return;
                    __result = valueType == ContextRankBaseValueType.MaxClassLevelWithArchetype
                        ? Math.Max(__result, sLevel)
                        : __result + sLevel;
                }
            }
        }

        [HarmonyPatch(typeof(SummClassLevelGetter), "GetBaseValue", new[] { typeof(UnitEntityData) })]
        internal static class PhantomBarbarianSummClassLevelPatch
        {
            private static readonly BlueprintGuid BarbarianGuid = BlueprintGuid.Parse("f7d7eb166b3dd594fb330d085df41853");

            [HarmonyPostfix]
            private static void Postfix(SummClassLevelGetter __instance, UnitEntityData unit, ref int __result)
            {
                if (__instance == null || unit?.Progression == null) return;
                if (!__instance.Class.Any(c => c != null && c.AssetGuid == BarbarianGuid)) return;

                if (Phantom0085Marker.IsPhantom(unit))
                {
                    var pGuid = Spiritualist0085Ids.Id("PhantomClass");
                    if (__instance.Class.Any(c => c != null && c.AssetGuid == pGuid)) return;
                    var pCls = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(pGuid);
                    if (pCls == null) return;
                    int pLevel = unit.Progression.GetClassLevel(pCls);
                    if (pLevel > 0) __result += pLevel;
                    return;
                }

                var internalRage = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Spiritualist0085Ids.Id("InternalizedAngerSpiritRage"));
                var internalFury = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Spiritualist0085Ids.Id("InternalizedAngerExpandedFury"));
                if ((internalRage != null && unit.HasFact(internalRage)) ||
                    (internalFury != null && unit.HasFact(internalFury)))
                {
                    var sGuid = Spiritualist0085Ids.Id(Spiritualist0085.RootToken);
                    if (__instance.Class.Any(c => c != null && c.AssetGuid == sGuid)) return;
                    var sCls = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(sGuid);
                    if (sCls == null) return;
                    int sLevel = unit.Progression.GetClassLevel(sCls);
                    if (sLevel > 0) __result += sLevel;
                }
            }
        }

        [HarmonyPatch(typeof(ClassLevelGetter), "GetBaseValue", new[] { typeof(UnitEntityData) })]
        internal static class PhantomBarbarianClassLevelPatch
        {
            private static readonly BlueprintGuid BarbarianGuid = BlueprintGuid.Parse("f7d7eb166b3dd594fb330d085df41853");

            [HarmonyPostfix]
            private static void Postfix(ClassLevelGetter __instance, UnitEntityData unit, ref int __result)
            {
                if (__instance == null || unit?.Progression == null) return;
                if (__instance.Class == null || __instance.Class.AssetGuid != BarbarianGuid || __instance.Archetype != null) return;

                if (Phantom0085Marker.IsPhantom(unit))
                {
                    var pCls = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(Spiritualist0085Ids.Id("PhantomClass"));
                    if (pCls != null) __result += unit.Progression.GetClassLevel(pCls);
                    return;
                }

                var internalRage = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Spiritualist0085Ids.Id("InternalizedAngerSpiritRage"));
                var internalFury = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Spiritualist0085Ids.Id("InternalizedAngerExpandedFury"));
                if ((internalRage != null && unit.HasFact(internalRage)) ||
                    (internalFury != null && unit.HasFact(internalFury)))
                {
                    var sCls = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(Spiritualist0085Ids.Id(Spiritualist0085.RootToken));
                    if (sCls != null) __result += unit.Progression.GetClassLevel(sCls);
                }
            }
        }

        [HarmonyPatch(typeof(IncorporealACBonus), "OnTurnOn")]
        internal static class PhantomIncorporealACBonusPatch
        {
            private static readonly Func<IncorporealACBonus, UnitEntityData> OwnerGetter =
                AccessTools.MethodDelegate<Func<IncorporealACBonus, UnitEntityData>>(
                    AccessTools.PropertyGetter(typeof(IncorporealACBonus), "Owner"));

            [HarmonyPrefix]
            private static bool Prefix(IncorporealACBonus __instance)
            {
                if (__instance == null) return true;
                var owner = OwnerGetter(__instance);
                return owner == null || !Phantom0085Marker.IsPhantom(owner);
            }
        }

        [HarmonyPatch(typeof(ContextConditionHasFact), "CheckCondition")]
        internal static class PhantomEnergyAffinityConditionPatch
        {
            private static readonly BlueprintGuid NegativeEnergyAffinityGuid = BlueprintGuid.Parse("d5ee498e19722854198439629c1841a5");
            private static readonly BlueprintGuid DeathDomainGreaterLivingGuid = BlueprintGuid.Parse("fd7c08ccd3c7773458eb9613db3e93ad");

            [HarmonyPostfix]
            private static void Postfix(ContextConditionHasFact __instance, ref bool __result)
            {
                var fact = __instance?.Fact;
                if (fact == null) return;
                if (fact.AssetGuid != NegativeEnergyAffinityGuid && fact.AssetGuid != DeathDomainGreaterLivingGuid) return;
                var target = ContextData<MechanicsContext.Data>.Current?.CurrentTarget?.Unit;
                if (!Phantom0085Marker.IsPhantom(target)) return;
                var master = target.Master;
                if (master != null)
                    __result = master.Descriptor.HasFact(fact);
            }
        }

        [HarmonyPatch(typeof(AbilityTargetHasFact), nameof(AbilityTargetHasFact.IsTargetRestrictionPassed))]
        internal static class PhantomEnergyAffinityTargetPatch
        {
            private static readonly BlueprintGuid NegativeEnergyAffinityGuid = BlueprintGuid.Parse("d5ee498e19722854198439629c1841a5");
            private static readonly BlueprintGuid DeathDomainGreaterLivingGuid = BlueprintGuid.Parse("fd7c08ccd3c7773458eb9613db3e93ad");

            [HarmonyPostfix]
            private static void Postfix(AbilityTargetHasFact __instance, TargetWrapper target, ref bool __result)
            {
                if (__instance == null || __instance.FromCaster) return;
                var unit = target?.Unit;
                if (!Phantom0085Marker.IsPhantom(unit)) return;
                var master = unit.Master;
                if (master == null) return;
                bool checksAffinity = __instance.CheckedFacts.Any(f => f != null &&
                    (f.AssetGuid == NegativeEnergyAffinityGuid || f.AssetGuid == DeathDomainGreaterLivingGuid));
                if (!checksAffinity) return;
                bool matched = __instance.CheckedFacts.Any(f => f != null &&
                    ((f.AssetGuid == NegativeEnergyAffinityGuid || f.AssetGuid == DeathDomainGreaterLivingGuid)
                        ? master.Descriptor.HasFact(f)
                        : unit.Descriptor.HasFact(f)));
                __result = matched != __instance.Inverted;
            }
        }

        [HarmonyPatch(typeof(BuffDescriptorImmunity), "IsImmune")]
        internal static class PhantomFearImmunityBuffPatch
        {
            private const SpellDescriptor FearDescriptors = SpellDescriptor.Fear | SpellDescriptor.Shaken | SpellDescriptor.Frightened;
            private static readonly Func<BuffDescriptorImmunity, UnitEntityData> OwnerGetter =
                AccessTools.MethodDelegate<Func<BuffDescriptorImmunity, UnitEntityData>>(
                    AccessTools.PropertyGetter(typeof(BuffDescriptorImmunity), "Owner"));

            [HarmonyPostfix]
            private static void Postfix(BuffDescriptorImmunity __instance, MechanicsContext context, ref bool __result)
            {
                if (!__result || __instance == null || context == null) return;
                var owner = OwnerGetter(__instance);
                var part = owner?.Get<UnitPartPhantom0085StripFearImmunity>();
                if (part == null || part.Count <= 0) return;
                var remaining = __instance.Descriptor.Value & ~FearDescriptors;
                if ((remaining & context.SpellDescriptor) == SpellDescriptor.None)
                    __result = false;
            }
        }

        [HarmonyPatch(typeof(UnitState), nameof(UnitState.HasConditionImmunity))]
        internal static class PhantomFearConditionImmunityPatch
        {
            [HarmonyPostfix]
            private static void Postfix(UnitState __instance, UnitCondition condition, ref bool __result)
            {
                if (!__result || !Phantom0085StripFearImmunity.IsFearCondition(condition)) return;
                var part = __instance?.Owner?.Unit?.Get<UnitPartPhantom0085StripFearImmunity>();
                if (part != null && part.Count > 0)
                    __result = false;
            }
        }

        [HarmonyPatch(typeof(UnitState), nameof(UnitState.HasCondition))]
        internal static class PhantomFearHasConditionPatch
        {
            private static readonly AccessTools.FieldRef<UnitState, sbyte[]> ConditionsRef =
                AccessTools.FieldRefAccess<UnitState, sbyte[]>("m_Conditions");

            [HarmonyPostfix]
            private static void Postfix(UnitState __instance, UnitCondition condition, ref bool __result)
            {
                if (__result || __instance == null || !Phantom0085StripFearImmunity.IsFearCondition(condition)) return;
                var part = __instance.Owner?.Unit?.Get<UnitPartPhantom0085StripFearImmunity>();
                if (part == null || part.Count <= 0) return;
                var arr = ConditionsRef(__instance);
                int idx = (int)condition;
                if (arr != null && idx >= 0 && idx < arr.Length && arr[idx] > 0)
                    __result = true;
            }
        }

        [HarmonyPatch(typeof(UnitState), "UpdateStatusEffect")]
        internal static class PhantomFearUpdateStatusEffectPatch
        {
            private static readonly AccessTools.FieldRef<UnitState, sbyte[]> ImmunityRef =
                AccessTools.FieldRefAccess<UnitState, sbyte[]>("m_ConditionsImmunity");

            [HarmonyPrefix]
            private static void Prefix(UnitState __instance, UnitCondition condition, ref sbyte __state)
            {
                if (__instance == null || !Phantom0085StripFearImmunity.IsFearCondition(condition)) return;
                var part = __instance.Owner?.Unit?.Get<UnitPartPhantom0085StripFearImmunity>();
                if (part == null || part.Count <= 0) return;
                var arr = ImmunityRef(__instance);
                int idx = (int)condition;
                if (arr != null && idx >= 0 && idx < arr.Length && arr[idx] > 0)
                {
                    __state = arr[idx];
                    arr[idx] = 0;
                }
            }

            [HarmonyPostfix]
            private static void Postfix(UnitState __instance, UnitCondition condition, sbyte __state)
            {
                if (__state <= 0 || __instance == null) return;
                var arr = ImmunityRef(__instance);
                int idx = (int)condition;
                if (arr != null && idx >= 0 && idx < arr.Length)
                    arr[idx] = __state;
            }
        }

        [HarmonyPatch(typeof(UnitPartBuffSuppress), nameof(UnitPartBuffSuppress.IsSuppressed))]
        internal static class PhantomFearBuffSuppressPatch
        {
            private const SpellDescriptor FearDescriptors = SpellDescriptor.Fear | SpellDescriptor.Shaken | SpellDescriptor.Frightened;

            [HarmonyPostfix]
            private static void Postfix(UnitPartBuffSuppress __instance, Buff buff, ref bool __result)
            {
                if (!__result || __instance == null || buff == null) return;
                var part = __instance.Owner?.Unit?.Get<UnitPartPhantom0085StripFearImmunity>();
                if (part == null || part.Count <= 0) return;
                var id = buff.Blueprint.AssetGuid.ToString();
                if (id == Spiritualist0085Ids.ShakenBuffId ||
                    id == Spiritualist0085Ids.FrightenedBuffId ||
                    (buff.Blueprint.SpellDescriptor & FearDescriptors) != SpellDescriptor.None ||
                    ((buff.Context?.SpellDescriptor ?? SpellDescriptor.None) & FearDescriptors) != SpellDescriptor.None)
                {
                    __result = false;
                }
            }
        }

        [HarmonyPatch(typeof(UnitEntityData), "CalculateSpeedModifier")]
        internal static class PhantomFrightenedSpeedPatch
        {
            [HarmonyPostfix]
            private static void Postfix(UnitEntityData __instance, ref float __result)
            {
                if (__instance == null || __result <= 0f) return;
                var part = __instance.Get<UnitPartPhantom0085FrightenedAmplify>();
                if (part != null && part.Count > 0 && __instance.Descriptor?.State?.HasCondition(UnitCondition.Frightened) == true)
                    __result *= 0.5f;
            }
        }
    }

    public sealed class UnitPartPhantom0085FrightenedAmplify : UnitPart
    {
        public int Count;
    }

    [TypeId("b7e10085a1004500850085008500853b")]
    public sealed class Phantom0085FrightenedAmplify : UnitFactComponentDelegate<Phantom0085FrightenedAmplify.State>,
        IUnitConditionsChanged, IGlobalSubscriber, IInitiatorRulebookHandler<RuleSkillCheck>, IInitiatorRulebookSubscriber
    {
        public sealed class State
        {
            [JsonProperty] public bool Applied;
        }

        protected override void OnTurnOn()
        {
            if (Owner != null)
                Owner.Ensure<UnitPartPhantom0085FrightenedAmplify>().Count++;
            Sync();
        }

        protected override void OnTurnOff()
        {
            if (Owner != null)
            {
                var part = Owner.Get<UnitPartPhantom0085FrightenedAmplify>();
                if (part != null && --part.Count <= 0)
                    Owner.Remove<UnitPartPhantom0085FrightenedAmplify>();
            }
            RemoveModifiers();
        }

        protected override void OnDeactivate() => RemoveModifiers();

        public void HandleUnitConditionsChanged(UnitEntityData unit, UnitCondition condition)
        {
            if (unit == Owner && condition == UnitCondition.Frightened)
                Sync();
        }

        public void OnEventAboutToTrigger(RuleSkillCheck evt)
        {
            if (evt == null || evt.Initiator != Owner || !Data.Applied) return;
            if (Owner.Descriptor?.Stats?.GetStat(evt.StatType) is ModifiableValueAttributeStat)
                evt.Bonus.AddModifier(-2, Runtime, ModifierDescriptor.Penalty);
        }

        public void OnEventDidTrigger(RuleSkillCheck evt) { }

        private void Sync()
        {
            if (Owner?.Descriptor?.State == null) return;
            bool want = Owner.Descriptor.State.HasCondition(UnitCondition.Frightened);
            if (want == Data.Applied) return;
            if (want)
            {
                var stats = Owner.Stats;
                if (stats == null) return;
                stats.AdditionalAttackBonus.AddModifierUnique(-2, Runtime, ModifierDescriptor.Penalty);
                stats.SaveFortitude.AddModifierUnique(-2, Runtime, ModifierDescriptor.Penalty);
                stats.SaveReflex.AddModifierUnique(-2, Runtime, ModifierDescriptor.Penalty);
                stats.SaveWill.AddModifierUnique(-2, Runtime, ModifierDescriptor.Penalty);
                foreach (var skill in StatTypeHelper.Skills)
                    stats.GetStat<ModifiableValue>(skill)?.AddModifierUnique(-2, Runtime, ModifierDescriptor.Penalty);
                Data.Applied = true;
            }
            else
            {
                RemoveModifiers();
            }
        }

        private void RemoveModifiers()
        {
            if (Owner?.Stats != null)
            {
                var stats = Owner.Stats;
                stats.AdditionalAttackBonus.RemoveModifiersFrom(Runtime);
                stats.SaveFortitude.RemoveModifiersFrom(Runtime);
                stats.SaveReflex.RemoveModifiersFrom(Runtime);
                stats.SaveWill.RemoveModifiersFrom(Runtime);
                foreach (var skill in StatTypeHelper.Skills)
                    stats.GetStat<ModifiableValue>(skill)?.RemoveModifiersFrom(Runtime);
            }
            Data.Applied = false;
        }
    }

    [TypeId("b7e10085a1004500850085008500853c")]
    public sealed class Phantom0085MortalTerrorCrit : UnitFactComponentDelegate,
        IInitiatorRulebookHandler<RuleCalculateWeaponStats>, IInitiatorRulebookSubscriber
    {
        private static bool TargetFrightened(RuleCalculateWeaponStats evt)
        {
            var target = evt?.AttackWithWeapon?.Target;
            return target != null && target.Descriptor?.State?.HasCondition(UnitCondition.Frightened) == true;
        }

        public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt)
        {
            if (evt == null || evt.Initiator != Owner || !TargetFrightened(evt)) return;
            evt.AdditionalCriticalMultiplier.Add(new Modifier(1, Fact));
        }

        public void OnEventDidTrigger(RuleCalculateWeaponStats evt)
        {
            if (evt == null || evt.Initiator != Owner || !TargetFrightened(evt)) return;
            evt.CriticalEdgeBonus += evt.DoubleCriticalEdge ? 2 : 1;
        }
    }

    public sealed class UnitPartPhantom0085StripFearImmunity : UnitPart
    {
        public int Count;
    }

    [TypeId("b7e10085a10045008500850085008539")]
    public sealed class Phantom0085StripFearImmunity : UnitFactComponentDelegate
    {
        private const SpellDescriptor FearDescriptors = SpellDescriptor.Fear | SpellDescriptor.Shaken | SpellDescriptor.Frightened;
        private static readonly Action<UnitState, UnitCondition, Buff> UpdateStatusEffectMethod =
            AccessTools.MethodDelegate<Action<UnitState, UnitCondition, Buff>>(
                AccessTools.Method(typeof(UnitState), "UpdateStatusEffect"));

        internal static bool IsFearCondition(UnitCondition condition)
            => condition == UnitCondition.Shaken || condition == UnitCondition.Frightened || condition == UnitCondition.Cowering;

        private static void RefreshFearStatusEffects(UnitEntityData unit)
        {
            var state = unit?.Descriptor?.State;
            if (state == null) return;
            UpdateStatusEffectMethod(state, UnitCondition.Shaken, null);
            UpdateStatusEffectMethod(state, UnitCondition.Frightened, null);
            UpdateStatusEffectMethod(state, UnitCondition.Cowering, null);
        }

        protected override void OnTurnOn()
        {
            if (Owner == null) return;
            Owner.Ensure<UnitPartPhantom0085StripFearImmunity>().Count++;
            Owner.Ensure<UnitPartSpellResistance>().IgnoreImmunity(FearDescriptors);
            Owner.Get<UnitPartBuffSuppress>()?.ApplyChanges();
            RefreshFearStatusEffects(Owner);
        }

        protected override void OnTurnOff()
        {
            if (Owner == null) return;
            var part = Owner.Get<UnitPartPhantom0085StripFearImmunity>();
            if (part != null && --part.Count <= 0)
                Owner.Remove<UnitPartPhantom0085StripFearImmunity>();
            Owner.Get<UnitPartSpellResistance>()?.RestoreImmunity(FearDescriptors);
            Owner.Get<UnitPartBuffSuppress>()?.ApplyChanges();
            RefreshFearStatusEffects(Owner);
        }
    }

    // ---- Phantom Undead-Like Nature: Charisma to Fortitude Save ----
    [TypeId("b7e10085a1004500850085008500853a")]
    public sealed class Phantom0085UndeadNature : UnitFactComponentDelegate<Phantom0085UndeadNature.State>,
        ITargetRulebookHandler<RuleSavingThrow>, ITargetRulebookSubscriber
    {
        public sealed class State
        {
            [JsonProperty] public int AppliedChaBonus;
        }

        protected override void OnTurnOn() => SyncFortitude();

        protected override void OnTurnOff()
        {
            Owner?.Stats?.SaveFortitude?.RemoveModifiersFrom(Runtime);
            Data.AppliedChaBonus = 0;
        }

        public void OnEventAboutToTrigger(RuleSavingThrow evt)
        {
            if (evt.Type == SavingThrowType.Fortitude)
                SyncFortitude();
        }

        public void OnEventDidTrigger(RuleSavingThrow evt) { }

        private void SyncFortitude()
        {
            if (Owner?.Stats?.SaveFortitude == null || Owner.Stats.Charisma == null) return;
            int chaBonus = Owner.Stats.Charisma.Bonus;
            if (Data.AppliedChaBonus == chaBonus &&
                Owner.Stats.SaveFortitude.Modifiers.Any(m => m.Source == Fact && m.SourceComponent == Runtime.SourceBlueprintComponentName))
                return;
            Owner.Stats.SaveFortitude.RemoveModifiersFrom(Runtime);
            if (chaBonus != 0)
                Owner.Stats.SaveFortitude.AddModifierUnique(chaBonus, Runtime, ModifierDescriptor.UntypedStackable);
            Data.AppliedChaBonus = chaBonus;
        }
    }

    // ---- Baneful Manifestation (Metaphysical Art): Bane during Incorporeal Bonded Manifestation ----
    [TypeId("b7e10085a1004500850085008500853d")]
    public sealed class Phantom0085BanefulManifestation : UnitFactComponentDelegate<Phantom0085BanefulManifestation.State>,
        IUnitBuffHandler, IUnitEquipmentHandler, IUnitActiveEquipmentSetHandler, IUnitSubscriber
    {
        public BlueprintItemEnchantmentReference Enchantment;

        public sealed class State
        {
            [JsonProperty] public List<ItemEnchantment> AppliedEnchantments = new List<ItemEnchantment>();
        }

        private static bool IsBondedIncorporealBuff(Buff buff)
            => buff?.Blueprint?.AssetGuid == Spiritualist0085Ids.Id("BondedIncorporealSubBuff");

        private bool IsActiveIncorporealBonded()
        {
            if (Owner == null) return false;
            var bp = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(Spiritualist0085Ids.Id("BondedIncorporealSubBuff"));
            var buff = bp != null ? Owner.Buffs.GetBuff(bp) : null;
            return buff != null && buff.IsTurnedOn && !buff.IsSuppressed;
        }

        private static bool IsEligibleWeapon(ItemEntityWeapon weapon)
            => weapon?.Blueprint != null && (weapon.Blueprint.IsMelee || weapon.Blueprint.IsUnarmed);

        private IEnumerable<ItemEntityWeapon> CollectEligibleWeapons()
        {
            var seen = new HashSet<ItemEntityWeapon>();
            var body = Owner?.Body;
            if (body == null) yield break;

            var primary = body.PrimaryHand?.MaybeWeapon;
            if (IsEligibleWeapon(primary) && seen.Add(primary)) yield return primary;

            var secondary = body.SecondaryHand?.MaybeWeapon;
            if (IsEligibleWeapon(secondary) && seen.Add(secondary)) yield return secondary;

            if (body.AdditionalLimbs != null)
            {
                foreach (var limb in body.AdditionalLimbs)
                {
                    var w = limb?.MaybeWeapon;
                    if (IsEligibleWeapon(w) && seen.Add(w)) yield return w;
                }
            }
        }

        protected override void OnTurnOn() => Sync();
        protected override void OnApplyPostLoadFixes() => Sync();
        protected override void OnTurnOff() => Clear();
        protected override void OnDeactivate()
        {
            if (!IsReapplying) Clear();
        }

        public void HandleBuffDidAdded(Buff buff)
        {
            if (buff?.Owner?.Unit == Owner && IsBondedIncorporealBuff(buff))
                Sync();
        }

        public void HandleBuffDidRemoved(Buff buff)
        {
            if (buff?.Owner?.Unit == Owner && IsBondedIncorporealBuff(buff))
                Sync();
        }

        public void HandleEquipmentSlotUpdated(ItemSlot slot, ItemEntity previousItem)
        {
            if (Owner != null && slot?.Owner == Owner.Descriptor)
                Sync();
        }

        public void HandleUnitChangeActiveEquipmentSet(UnitDescriptor unit)
        {
            if (Owner != null && unit == Owner.Descriptor)
                Sync();
        }

        private void Clear()
        {
            if (Data?.AppliedEnchantments == null) return;
            foreach (var e in Data.AppliedEnchantments.ToArray())
                e?.Owner?.RemoveEnchantment(e);
            Data.AppliedEnchantments.Clear();
        }

        private void Sync()
        {
            var enchBp = Enchantment?.Get();
            if (Owner == null || enchBp == null || !Fact.IsTurnedOn || !IsActiveIncorporealBonded())
            {
                Clear();
                return;
            }

            var targets = new HashSet<ItemEntityWeapon>(CollectEligibleWeapons());
            foreach (var e in Data.AppliedEnchantments.ToArray())
            {
                if (e == null || e.IsDisposed || !(e.Owner is ItemEntityWeapon ownerWeapon) || !targets.Contains(ownerWeapon))
                {
                    e?.Owner?.RemoveEnchantment(e);
                    Data.AppliedEnchantments.Remove(e);
                }
            }

            foreach (var weapon in targets)
            {
                if (weapon.Enchantments.Any(e => !e.IsDisposed && e.Blueprint == enchBp)) continue;
                var added = weapon.AddEnchantment(enchBp, Context);
                if (added != null)
                    Data.AppliedEnchantments.Add(added);
            }
        }
    }

    // ---- Grim Reaper (Metaphysical Art): +1 critical threat range after doubling for Sickle & Scythe ----
    [TypeId("b7e10085a1004500850085008500853e")]
    public sealed class Phantom0085GrimReaperCrit : UnitFactComponentDelegate,
        IInitiatorRulebookHandler<RuleCalculateWeaponStats>, IInitiatorRulebookSubscriber
    {
        public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt) { }

        public void OnEventDidTrigger(RuleCalculateWeaponStats evt)
        {
            if (evt == null || evt.Initiator != Owner) return;
            var cat = evt.Weapon?.Blueprint?.Category;
            if (cat != WeaponCategory.Sickle && cat != WeaponCategory.Scythe) return;
            evt.CriticalEdgeBonus += 1;
        }
    }

    // ---- Possess Object (Metaphysical Art) ----
    [TypeId("b7e10085a1004500850085008500853f")]
    public sealed class Phantom0085PossessObjectRestriction : ActivatableAbilityRestriction
    {
        protected override bool IsAvailable()
        {
            var part = Owner?.Get<UnitPartPhantom0085>();
            var pet = part?.BoundPet(Owner);
            return pet != null && Phantom0085Link.Alive(pet);
        }
    }

    [TypeId("b7e10085a10045008500850085008540")]
    public sealed class Phantom0085PossessStyleBuff : UnitBuffComponentDelegate
    {
        public BlueprintBuffReference[] Siblings;

        protected override void OnTurnOn()
        {
            if (Owner == null) return;
            if (Siblings != null)
            {
                foreach (var s in Siblings)
                {
                    var bp = s?.Get();
                    if (bp != null && bp != Buff.Blueprint)
                        Owner.Buffs.GetBuff(bp)?.Remove();
                }
            }
            Phantom0085PossessObject.RefreshActive(Owner);
        }

        protected override void OnTurnOff()
        {
            if (Owner != null)
                Phantom0085PossessObject.RefreshActive(Owner);
        }
    }

    [TypeId("b7e10085a10045008500850085008541")]
    public sealed class Phantom0085PossessObject : UnitBuffComponentDelegate<Phantom0085PossessObject.State>,
        IInitiatorRulebookHandler<RuleCalculateWeaponStats>, IInitiatorRulebookSubscriber,
        IUnitActiveEquipmentSetHandler, IUnitEquipmentHandler, IOwnerGainLevelHandler, IUnitSubscriber
    {
        public BlueprintCharacterClassReference CharacterClass;
        public BlueprintItemWeaponReference ImprovisedClub;
        public BlueprintItemEnchantmentReference Anchor;
        public BlueprintItemEnchantmentReference[] Enhancements;
        public BlueprintItemEnchantmentReference GhostTouch;
        public BlueprintItemEnchantmentReference[] StyleEnchantments;
        public BlueprintBuffReference[] StyleBuffs;

        public sealed class State
        {
            [JsonProperty] public ItemEntityWeapon SpawnedClub;
            [JsonProperty] public ItemSlot LockedSlot;
            [JsonProperty] public List<ItemEnchantment> AppliedEnchantments = new List<ItemEnchantment>();
            [JsonProperty] public int AppliedEnhancementTier;
            [JsonProperty] public int AppliedStyleIndex = -1;
            [JsonProperty] public bool AppliedLevel13;
        }

        private int GetSpiritualistLevel()
        {
            var cls = CharacterClass?.Get();
            if (cls == null || Owner == null) return 0;
            return Owner.Progression.GetClassLevel(cls);
        }

        private static int EnhancementTier(int level) => level >= 18 ? 4 : level >= 13 ? 3 : level >= 8 ? 2 : 1;
        private static int SizeStep(int level) => level >= 18 ? 2 : level >= 8 ? 1 : 0;

        private ItemEntityWeapon BoundWeapon()
        {
            if (Data.SpawnedClub != null) return Data.SpawnedClub;
            var anchorBp = Anchor?.Get();
            if (anchorBp == null) return null;
            return Data.AppliedEnchantments.FirstOrDefault(e => e != null && e.Blueprint == anchorBp)?.Owner as ItemEntityWeapon;
        }

        private int SelectedStyleIndex()
        {
            if (Owner == null || StyleBuffs == null) return 1;
            for (int i = 0; i < StyleBuffs.Length; i++)
            {
                var bp = StyleBuffs[i]?.Get();
                if (bp != null && Owner.Buffs.GetBuff(bp) != null)
                    return i;
            }
            return 1; // Default Keen
        }

        protected override void OnTurnOn()
        {
            if (Owner == null) return;
            var existing = BoundWeapon();
            if (existing == null)
            {
                var primarySlot = Owner.Body?.PrimaryHand;
                if (primarySlot == null) { Buff.Remove(); return; }
                var held = primarySlot.MaybeWeapon;
                bool isManufactured = held != null && !held.Blueprint.IsNatural && !held.Blueprint.IsUnarmed;
                if (isManufactured)
                {
                    var anchorBp = Anchor?.Get();
                    if (anchorBp != null)
                        Data.AppliedEnchantments.Add(held.AddEnchantment(anchorBp, Context));
                }
                else
                {
                    if (primarySlot.HasItem || primarySlot.Lock.Value || primarySlot.Disabled || ImprovisedClub?.Get() == null)
                    {
                        Buff.Remove();
                        return;
                    }
                    var club = ImprovisedClub.Get().CreateEntity<ItemEntityWeapon>();
                    club.MakeNotLootable();
                    club.Identify();
                    Data.SpawnedClub = club;
                    bool inserted;
                    using (ContextData<ItemEntity.CanBeEquippedForce>.Request())
                        inserted = primarySlot.CanInsertItem(club) && primarySlot.InsertItem(club);
                    if (!inserted)
                    {
                        Cleanup();
                        Buff.Remove();
                        return;
                    }
                    primarySlot.Lock.Retain();
                    Data.LockedSlot = primarySlot;
                }
            }
            SyncEnchantments();
        }

        protected override void OnTurnOff() => Cleanup();
        protected override void OnRemoved() => Cleanup();

        private void Cleanup()
        {
            foreach (var e in Data.AppliedEnchantments.ToArray())
                e?.Owner?.RemoveEnchantment(e);
            Data.AppliedEnchantments.Clear();
            Data.AppliedEnhancementTier = 0;
            Data.AppliedStyleIndex = -1;
            Data.AppliedLevel13 = false;

            var locked = Data.LockedSlot;
            Data.LockedSlot = null;
            locked?.Lock.Release();

            var club = Data.SpawnedClub;
            Data.SpawnedClub = null;
            if (club != null)
            {
                var slot = club.HoldingSlot;
                if (slot != null && ReferenceEquals(slot.MaybeItem, club))
                    using (ContextData<ItemSlot.IgnoreLock>.Request())
                        slot.RemoveItem();
                club.Collection?.Remove(club);
            }
        }

        private void SyncEnchantments()
        {
            var weapon = BoundWeapon();
            if (weapon == null || Owner == null) return;
            var currentPrimary = Owner.Body?.PrimaryHand?.MaybeWeapon;
            if (weapon != currentPrimary)
            {
                Buff.Remove();
                return;
            }

            int level = GetSpiritualistLevel();
            int tier = EnhancementTier(level);
            bool at13 = level >= 13;
            int styleIdx = at13 ? SelectedStyleIndex() : -1;

            if (Data.AppliedEnhancementTier == tier && Data.AppliedLevel13 == at13 && Data.AppliedStyleIndex == styleIdx)
                return;

            var anchorBp = Anchor?.Get();
            foreach (var e in Data.AppliedEnchantments.ToArray())
            {
                if (e == null || e.Blueprint == anchorBp) continue;
                e.Owner?.RemoveEnchantment(e);
                Data.AppliedEnchantments.Remove(e);
            }

            if (Enhancements != null && tier >= 1 && tier <= Enhancements.Length)
            {
                var enhBp = Enhancements[tier - 1]?.Get();
                if (enhBp != null && !weapon.Enchantments.Any(e => e.Blueprint == enhBp))
                    Data.AppliedEnchantments.Add(weapon.AddEnchantment(enhBp, Context));
            }
            Data.AppliedEnhancementTier = tier;

            if (at13)
            {
                var ghostBp = GhostTouch?.Get();
                if (ghostBp != null && !weapon.Enchantments.Any(e => e.Blueprint == ghostBp))
                    Data.AppliedEnchantments.Add(weapon.AddEnchantment(ghostBp, Context));

                if (StyleEnchantments != null && styleIdx >= 0 && styleIdx < StyleEnchantments.Length)
                {
                    var styleBp = StyleEnchantments[styleIdx]?.Get();
                    if (styleBp != null && !weapon.Enchantments.Any(e => e.Blueprint == styleBp))
                        Data.AppliedEnchantments.Add(weapon.AddEnchantment(styleBp, Context));
                }
            }
            Data.AppliedLevel13 = at13;
            Data.AppliedStyleIndex = styleIdx;
        }

        internal static void RefreshActive(UnitEntityData owner)
        {
            var bp = ResourcesLibrary.TryGetBlueprint<BlueprintBuff>(Spiritualist0085Ids.Id("PossessObjectBuff"));
            var buff = bp != null ? owner?.Buffs.GetBuff(bp) : null;
            if (buff == null || !buff.IsTurnedOn) return;
            foreach (var comp in buff.Components)
            {
                if (comp.SourceBlueprintComponent is Phantom0085PossessObject possess && comp is ISubscriptionProxy subscriber)
                {
                    using (subscriber.RequestEventContext())
                        possess.SyncEnchantments();
                    break;
                }
            }
        }

        public void HandleEquipmentSlotUpdated(ItemSlot slot, ItemEntity previousItem)
        {
            if (Owner != null && slot == Owner.Body?.PrimaryHand)
                SyncEnchantments();
        }

        public void HandleUnitChangeActiveEquipmentSet(UnitDescriptor unit)
        {
            if (Owner != null && unit == Owner.Descriptor)
                SyncEnchantments();
        }

        public void HandleUnitGainLevel() => SyncEnchantments();

        public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt)
        {
            if (evt == null || evt.Initiator != Owner) return;
            var weapon = BoundWeapon();
            if (weapon == null || evt.Weapon != weapon) return;
            int step = SizeStep(GetSpiritualistLevel());
            if (step > 0)
                evt.IncreaseWeaponSize(step);
        }

        public void OnEventDidTrigger(RuleCalculateWeaponStats evt) { }
    }

    // ---- Phantom Feat (Metaphysical Art) level-up bridge ----
    internal static class Phantom0085FeatBridge
    {
        [HarmonyPatch(typeof(ApplyClassMechanics), "ApplyProgressions")]
        internal static class GrantPhantomBonusFeatsOnLevelUp
        {
            [HarmonyPostfix]
            private static void Postfix(LevelUpState state, UnitDescriptor unit)
            {
                if (state == null || unit?.Unit == null) return;
                if (!Phantom0085Marker.IsPhantom(unit.Unit)) return;

                var master = unit.Unit.Master;
                if (master == null) return;

                var masterFeat = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(Spiritualist0085Ids.Id("PhantomFeat"));
                var petSel = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(Spiritualist0085Ids.Id("PhantomBonusFeatSelection"));
                var phantomClass = ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(Spiritualist0085Ids.Id("PhantomClass"));
                if (masterFeat == null || petSel == null || phantomClass == null) return;
                if (state.SelectedClass != phantomClass) return;

                Spiritualist0085.SyncPhantomFeatPool(ResourcesLibrary.BlueprintsCache);

                int masterRank = master.Progression.Features.GetRank(masterFeat);
                if (masterRank <= 0) return;

                int alreadyPicked = unit.Progression.Selections.TryGetValue(petSel, out var selData)
                    ? selData.SelectionsByLevel.Values.Sum(list => list?.Count ?? 0)
                    : 0;
                int pendingInState = state.Selections.Count(s => s.Selection == petSel);
                int toAdd = masterRank - alreadyPicked - pendingInState;
                if (toAdd <= 0) return;

                FeatureSource source = phantomClass;
                for (int i = 0; i < toAdd; i++)
                    state.AddSelection(null, source, petSel, state.NextClassLevel);
            }
        }

        // Phantoms carry their Slam natural weapon in Body.EmptyHandWeapon rather than
        // PrimaryHand.MaybeItem / AdditionalLimbs, so native ContextConditionIsWeaponEquipped
        // inside PrerequisiteConditionForWeaponCategory (Improved Critical / Weapon Focus)
        // evaluates false for WeaponCategory.Slam unless patched here.
        [HarmonyPatch(typeof(PrerequisiteConditionForWeaponCategory), nameof(PrerequisiteConditionForWeaponCategory.CanBeSelected))]
        internal static class PhantomSlamParamPrerequisitePatch
        {
            [HarmonyPostfix]
            private static void Postfix(
                PrerequisiteConditionForWeaponCategory __instance,
                BlueprintParametrizedFeature parametrizedFeature,
                UnitDescriptor unit,
                FeatureParam param,
                ref bool __result)
            {
                if (__result || unit?.Unit == null || param == null) return;
                if (param.WeaponCategory != WeaponCategory.Slam) return;
                if (!Phantom0085Marker.IsPhantom(unit.Unit)) return;
                if (unit.Body?.EmptyHandWeapon?.Blueprint?.Category == WeaponCategory.Slam ||
                    unit.Blueprint?.Body?.EmptyHandWeapon?.Category == WeaponCategory.Slam)
                {
                    __result = true;
                }
            }
        }
    }
}
