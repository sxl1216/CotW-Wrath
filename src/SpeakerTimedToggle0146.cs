// "Paid time" switches for the Time revelations.
//
// A plain activatable binds its m_Buff to the switch: turning the switch off
// deletes the buff instantly. Time Flicker and Time Sight are paid by the
// minute, so switching off must only stop *further* purchases — the minute
// already bought has to run to its own end.
//
// Same shape as Mutation Mind's Physical Mutation (PhysicalMutationToggle01458),
// generalized: the toggle's m_Buff is a hidden controller that buys one minute
// of the real effect at a time, and the effect renews itself while the
// controller is still switched on.
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.ActivatableAbilities.Restrictions;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Newtonsoft.Json;

namespace CallOfTheWild.Wrath.Prototype
{
    internal static class SpeakerTimed0146
    {
        // Effect buffs that take part in paid-time renewal. Filled while the
        // revelation graph is built so the per-tick patch can reject every other
        // buff with one hash lookup instead of walking components.
        internal static readonly HashSet<BlueprintGuid> Effects = new HashSet<BlueprintGuid>();

        internal static Buff Effect(UnitEntityData owner, BlueprintBuff blueprint)
        {
            if (owner == null || blueprint == null) return null;
            return owner.Buffs.Enumerable.FirstOrDefault(b =>
                b.Blueprint == blueprint && b.IsActive && b.IsTurnedOn && !b.IsSuppressed);
        }

        internal static void Stop(UnitEntityData owner, BlueprintGuid toggle)
        {
            if (owner == null) return;
            var ability = owner.Facts.List.OfType<ActivatableAbility>()
                .FirstOrDefault(a => a.Blueprint.AssetGuid == toggle);
            ability?.TurnOffImmediately();
        }

        // Resolves the renewal component on an effect buff and opens its event
        // context, which is what Attach/Detach/Renew need to touch Data.
        internal static SpeakerTimedDuration0146 Duration(Buff effect, out IDisposable scope)
        {
            scope = null;
            if (effect == null) return null;
            var runtime = effect.Components.FirstOrDefault(c => c.SourceBlueprintComponent is SpeakerTimedDuration0146);
            if (runtime == null) return null;
            scope = runtime.RequestEventContext();
            return (SpeakerTimedDuration0146)runtime.SourceBlueprintComponent;
        }
    }

    public sealed class SpeakerTimedToggleState0146
    {
        [JsonProperty] public EntityFactRef<Buff> Effect;
    }

    // Lives on the hidden controller buff that is the toggle's m_Buff.
    [TypeId("0046a1b2c3d4e5f60000000000000009")]
    public sealed class SpeakerTimedToggle0146 : UnitBuffComponentDelegate<SpeakerTimedToggleState0146>, IUnitBuffHandler
    {
        public BlueprintAbilityResourceReference Resource;
        public BlueprintBuffReference EffectBuff;
        public BlueprintActivatableAbilityReference Toggle;
        public int Minutes = 1;

        protected override void OnTurnOn()
        {
            var blueprint = EffectBuff?.Get();
            if (blueprint == null) return;
            var now = Game.Instance.TimeController.GameTime;
            var effect = SpeakerTimed0146.Effect(Owner, blueprint);
            // A paid minute that already ran out is dropped before buying a new one.
            if (effect != null && effect.EndTime <= now && !TimeStopTimers01438.IsPaused(effect))
            {
                effect.Remove();
                effect = null;
            }
            if (effect == null)
            {
                var resource = Resource?.Get();
                if (resource != null)
                {
                    if (!Owner.Resources.HasEnoughResource(resource, 1)) { StopSelf(); return; }
                    Owner.Resources.Spend(resource, 1);
                }
                effect = Owner.Descriptor.AddBuff(blueprint, Context, TimeSpan.FromMinutes(Minutes));
                if (effect == null)
                {
                    if (resource != null) Owner.Resources.Restore(resource, 1);
                    StopSelf();
                    return;
                }
                effect.IsNotDispelable = true;
            }
            Data.Effect = effect;
            var duration = SpeakerTimed0146.Duration(effect, out var scope);
            using (scope) duration?.Attach(Buff);
        }

        protected override void OnTurnOff() => Detach();

        // Switching off removes the controller buff, so the detach has to happen
        // on removal as well; the already bought effect keeps its remaining time.
        protected override void OnRemoved() => Detach();

        private void Detach()
        {
            var effect = Data.Effect.Fact;
            Data.Effect = default;
            var duration = SpeakerTimed0146.Duration(effect, out var scope);
            using (scope) duration?.Detach(Buff);
        }

        public void HandleBuffDidAdded(Buff buff) { }

        public void HandleBuffDidRemoved(Buff buff)
        {
            // The effect ended on its own (or was removed) while the switch was
            // still on: the switch has nothing left to maintain.
            if (buff != null && Data.Effect.FactId == buff.UniqueId)
            {
                Data.Effect = default;
                StopSelf();
            }
        }

        private void StopSelf()
        {
            var toggle = Toggle?.Get();
            SpeakerTimed0146.Stop(Owner, toggle == null ? default(BlueprintGuid) : toggle.AssetGuid);
        }
    }

    public sealed class SpeakerTimedDurationState0146
    {
        [JsonProperty] public EntityFactRef<Buff> Controller;
    }

    // Lives on the real effect buff and buys the next minute while the switch is on.
    [TypeId("0046a1b2c3d4e5f6000000000000000a")]
    public sealed class SpeakerTimedDuration0146 : UnitBuffComponentDelegate<SpeakerTimedDurationState0146>
    {
        public BlueprintAbilityResourceReference Resource;
        public BlueprintActivatableAbilityReference Toggle;

        internal void Attach(Buff controller) => Data.Controller = controller;

        internal void Detach(Buff controller)
        {
            if (Data.Controller.Fact == controller) Data.Controller = default;
        }

        internal void Renew(TimeSpan now)
        {
            var controller = Data.Controller.Fact;
            // The controller buff may linger for a moment after the switch is
            // flipped off, so its own switched-on state is the deciding factor.
            if (controller == null || !controller.IsAttached || !controller.IsActive ||
                !controller.IsTurnedOn || controller.IsSuppressed) return;
            if (Buff.EndTime > now || TimeStopTimers01438.IsPaused(Buff)) return;
            var resource = Resource?.Get();
            if (resource == null) return;
            int available = Owner.Resources.GetResourceAmount(resource);
            if (available > 0)
            {
                long due = (now.Ticks - Buff.EndTime.Ticks) / TimeSpan.TicksPerMinute + 1;
                int paid = (int)Math.Min((long)available, due);
                Owner.Resources.Spend(resource, paid);
                Buff.EndTime += TimeSpan.FromTicks(TimeSpan.TicksPerMinute * paid);
            }
            if (Buff.EndTime <= now)
            {
                var toggle = Toggle?.Get();
                SpeakerTimed0146.Stop(Owner, toggle == null ? default(BlueprintGuid) : toggle.AssetGuid);
            }
            Owner.Buffs.UpdateNextEvent();
        }
    }

    // Paid time may be reopened at zero: availability is "a minute is still
    // running" or "one more minute can be bought".
    [TypeId("0046a1b2c3d4e5f6000000000000000b")]
    public sealed class SpeakerTimedRestriction0146 : ActivatableAbilityRestriction
    {
        public BlueprintAbilityResourceReference Resource;
        public BlueprintBuffReference EffectBuff;

        protected override bool IsAvailable()
        {
            var owner = Fact?.Owner;
            if (owner == null) return false;
            var effect = SpeakerTimed0146.Effect(owner, EffectBuff?.Get());
            if (effect != null && effect.TimeLeft > TimeSpan.Zero) return true;
            var resource = Resource?.Get();
            return resource != null && owner.Resources.HasEnoughResource(resource, 1);
        }
    }

    [HarmonyPatch(typeof(BuffCollection), nameof(BuffCollection.TickBuff))]
    internal static class SpeakerTimedRenew0146Patch
    {
        // Native scheduled buff processing, immediately before native expiry.
        // No frame loop, no unit scan, no remove/reapply on renewal.
        private static void Prefix(Buff __0, TimeSpan __1)
        {
            if (__0 == null || !SpeakerTimed0146.Effects.Contains(__0.Blueprint.AssetGuid)) return;
            if (TimeStopTimers01438.IsPaused(__0)) return;
            var runtime = __0.Components.FirstOrDefault(c => c.SourceBlueprintComponent is SpeakerTimedDuration0146);
            if (runtime == null) return;
            using (runtime.RequestEventContext())
                ((SpeakerTimedDuration0146)runtime.SourceBlueprintComponent).Renew(__1);
        }
    }
}
