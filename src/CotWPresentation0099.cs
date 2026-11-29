// COTW-0099/0085 presentation parity: verbatim Call of the Wild text, art and
// cast visuals for the Occultist and Spiritualist ports.
//
// Generated from the pinned CotW sources (Classes/Occultist.cs,
// Classes/Implements/*.cs, Classes/Spiritualist.cs, Classes/Phantoms/*.cs).
// Entries are keyed by our private token first, then by the display name, so
// powers whose token differs from CotW still find their original text.
//
// Icon specs are either `guid:<native blueprint>` (the Wrath blueprint that
// CotW used through Helpers.GetIcon, or the buff the ability was copied from)
// or `png:<name>` (CotW's own art, embedded as CotW.<name>.png and loaded by
// PsychicOriginalIcons). An empty spec means CotW itself inherited the icon.
//
// FX ids are prefab AssetIds taken verbatim from CotW and re-verified against
// the installed game's Bundles/locationlist.json.
using System;
using System.Linq;
using System.Collections.Generic;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Localization;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using static CallOfTheWild.Wrath.Prototype.PsychicAssets;

namespace CallOfTheWild.Wrath.Prototype
{
    internal static class CotWPresentation0099
    {
        internal sealed class Entry
        {
            internal string Name;
            internal string Description;
            internal string Icon;
        }

        // Set once during registration so guid icons can be resolved without
        // threading the cache through every builder.
        internal static BlueprintsCache Cache;

        private static readonly Entry[] Records =
        {
            new Entry { Name = "Radiance Effect", Icon = "guid:cc383a9eaae4d2b45a925d442b367b54", Description = "As a standard action, you can touch a weapon to cause it to glow with light by expending 1 point of mental focus. The weapon produces light like a torch. For the purpose of darkness spells and abilities, this effect counts as a light spell of level 0, plus 1 additional spell level for every 2 occultist levels you possess. This light lasts for 1 minute per occultist level you possess. In addition, whenever the weapon scores a critical hit against a foe, the wielder can choose to end the effect, causing the foe to be surrounded by the radiance for 1d4 rounds. While illuminated in this way, the target can’t benefit from concealment or invisibility, nor can it attempt Stealth checks to avoid being seen. All attack rolls made against an illuminated foe receive a +2 circumstance bonus." },
            new Entry { Name = "Aegis", Icon = "guid:9e1ad5d6f87d19e4d8883d63a6e35568", Description = "As a standard action, you can expend 1 point of mental focus and touch a suit of armor to grant it an enhancement bonus. The bonus is equal to 1 + 1 for every 6 occultist levels you possess (to a maximum bonus of +4 at 18th level). Enhancement bonuses gained via this ability stack with those of the armor or shield, to a maximum total enhancement bonus of +5. You can also imbue the armor or shield with any one armor or shield special ability that has an equivalent enhancement bonus less than or equal to your maximum bonus granted by this ability by reducing the granted enhancement bonus by the appropriate amount.\nAlternatively you can spend 1 extra point of mental focus to use this ability as swift action." },
            new Entry { Name = "Aura of Fury", Icon = "guid:97b991256e43bb140b263c326f690ce2", Description = "When the spiritualist reaches 7th level, as a swift action, the phantom can emit a 20-foot-radius aura of fury. Creatures within the aura gain a +2 bonus on melee attack rolls but take a –2 penalty to AC. Ending the aura is a free action." },
            new Entry { Name = "Strength Focus", Icon = "", Description = "The phantom gains a +2 bonus to Strength and a –2 penalty to Dexterity. Instead of the phantom gaining a bonus to Dexterity as the spiritualist gains levels, an anger-focused phantom gains a bonus to Strength instead." },
            new Entry { Name = "Ferocious Mien", Icon = "guid:4f139d125bb602f48bfaec3d3e1937cb", Description = "When the spiritualist reaches 12th level, three times per day as a swift action, a phantom in ectoplasmic form can grow more ferocious and frightening. It becomes one size category larger than its current size, as affected by an enlarge person spell, and grows fiercer in combat, as if affected by a rage spell. This effect lasts for 1 round per class level of the spiritualist." },
            new Entry { Name = "Powerful Strikes", Icon = "guid:7812ad3672a4b9a4fb894ea402095167", Description = "A phantom with this focus deals more damage with its slam attacks. It deals slam damage as a creature one size category larger than its current size.\nThe phantom also gains Power Attack as a bonus feat." },
            new Entry { Name = "Bedeveling Aura", Icon = "guid:b48674cef2bff5e478a007cf57d8345b", Description = "By expending one point of mental focus, you can emit a 30-foot aura that bedevils your enemies with phantasmal assailants. Enemies within this aura move at half speed, are unable to take attacks of opportunity, and are considered to be flanked. This is a mind-affecting effect. The aura lasts for a number of round equal to 1/2 your occultist level.\nYou must be at least 9th level to select this focus power." },
            new Entry { Name = "Binding Pattern", Icon = "guid:41e8a952da7a5c247b3ec1c2dbb73018", Description = "As a standard action, you can expend 1 point of mental focus to create a binding pattern of psychic energy that causes a living creature to become paralyzed. The target must be within 30 feet of you, and it can attempt a Will saving throw to negate the effect. If it fails the save, it is paralyzed for 1 round for every 2 occultist levels you possess. At the end of each of its turns, it can attempt another Will save to end the paralyzed effect and instead be staggered for the remaining duration. This is a mind-affecting compulsion effect. You must be at least 7th level to select this focus power." },
            new Entry { Name = "Tendrils Attack", Icon = "guid:4ac47ddb9fa1eaf43a1b6809980cfbd2", Description = "At 8th level, the spiritualist also sprouts a pair of ectoplasmic tendrils from her body. As a swift action, the spiritualist can use these tendrils to attack creatures within her melee reach (using the damage dice of her manifested phantom)." },
            new Entry { Name = "Bonded Manifestation", Icon = "guid:68a9e6d7256f1354289a39003a46d826", Description = "At 3rd level, as a swift action, a spiritualist can pull on the consciousness of her phantom and the substance of the Ethereal Plane to partially manifest aspects of both in her own body. When she does, she uses this bonded manifestation to enhance her own abilities while the phantom is still bound to her consciousness.\nFor the spiritualist to use this ability, the phantom must be confined in the spiritualist’s consciousness; it can’t be manifested in any other way.\nDuring a bonded manifestation, the phantom can’t be damaged, dismissed, or banished. A spiritualist can use bonded manifestation a number of rounds per day equal to 3 + her spiritualist level. The rounds need not be consecutive. She can dismiss the effects of a bonded manifestation as a free action, but even if she dismisses a bonded manifestation on the same round that she used it, it counts as 1 round of use.\nSpiritualist gains an ectoplasmic shield that protects her without restricting her movement or actions. She gains a +4 shield bonus to Armor Class; this bonus applies to incorporeal touch attacks.\nThe ectoplasmic shield has no armor check penalty or arcane spell failure chance. At 8th level, the spiritualist also sprouts a pair of ectoplasmic tendrils from her body. As a swift action, the spiritualist can use these tendrils to attack creatures within her melee reach (using the damage dice of her manifested phantom).\nAt 13th level, the bonus from ectoplasmic shield increases to +6. At 18th level, the spiritualist can take a full-round action to attack all creatures within her melee reach with her tendrils (using the damage dice of her manifested phantom). When she does, she rolls the attack roll twice and takes the better of the two results." },
            new Entry { Name = "Bonded Manifestation Attack II", Icon = "png:StormOfSouls", Description = "At 18th level, while using bonded manifestation, the spiritualist can take a full-round action to attack all creatures within her melee reach with her tendrils (using the damage dice of her manifested phantom). When she does, she rolls the attack roll twice, takes the better of the two results, and uses that as her attack roll result against all creatures within her melee reach." },
            new Entry { Name = "Bonded Manifestation Shield AC Bonus", Icon = "", Description = "Add 1/6 to the shield bonus granted by the 3rd-level bonded manifestation ability." },
            new Entry { Name = "Casting Focus", Icon = "guid:38155ca9e4055bb48a89240a2055dcc3", Description = "The implement empowers the bearer’s ties to the worlds beyond, allowing his spells to maintain their power for a longer period of time. The bearer can add the implement as an additional focus component to any conjuration spell he casts that has a duration measured in rounds per level. If he does so, he adds 1 to his caster level for every 2 points of mental focus stored in the implement (to a maximum bonus equal to your occultist level). This increase applies only when determining the duration of the spell. Apply this increase after other effects that adjust a spell’s duration, such as Extend Spell." },
            new Entry { Name = "Cloud Mind", Icon = "guid:9934fedff1b14994ea90205d189c8759", Description = "As a standard action, you can expend 1 point of mental focus to cloud the mind of one foe within 30 feet. That foe is dazed for 1 round if the number of Hit Dice it possesses is less than or equal to your occultist level. If it has more Hit Dice than your occultist level, it is staggered for 1 round instead. The foe can attempt a Will saving throw to negate the effect." },
            new Entry { Name = "", Icon = "png:StormOfSouls", Description = "At 16th level, whenever a panoply savant uses a focus power from one of his chosen panoply’s associated implements, he can expend 2 additional points of mental focus to also use a focus power from one of his chosen panoply’s other associated implements as part of the same action. The second focus power must take the same amount of time or less to activate than the first focus power, and the panoply savant must expend the normal mental focus cost to use the second focus power." },
            new Entry { Name = "Combined Powers", Icon = "png:StormOfSouls", Description = "At 16th level, whenever a panoply savant uses a focus power from one of his chosen panoply’s associated implements, he can expend 2 additional points of mental focus to also use a focus power from one of his chosen panoply’s other associated implements as part of the same action. The second focus power must take the same amount of time or less to activate than the first focus power, and the panoply savant must expend the normal mental focus cost to use the second focus power." },
            new Entry { Name = "Conductor", Icon = "", Description = "At 14th level, a planar harmonizer doesn’t gain an additional school of implements. Instead, at 14th level, the DCs of saving throws to resist her conjuration spells and conjuration focus powers increase by 2." },
            new Entry { Name = "Conductor", Icon = "", Description = "At 1st level, a planar harmonizer gains access to only the conjuration school of implements, gaining a common tuning fork as her implement." },
            new Entry { Name = "Conductor Mastery", Icon = "", Description = "Planar Harmonizer must select conjuration for her implement mastery." },
            new Entry { Name = "Counterstrike", Icon = "guid:36c8971e91f1745418cc3ffdfac17b74", Description = "As an immediate action when you are damaged by a melee attack, you can expend 1 point of mental focus to immediately make a single attack at your highest base attack bonus against the creature that hit you, provided that you threaten that creature. If the attack hits, you gain a bonus on the damage roll equal to 1/3 your occultist level (rounded down, minimum +1). This attack counts as an attack of opportunity." },
            new Entry { Name = "Danger Sight", Icon = "guid:6d338078b1a8cdc41bf3a39f65247161", Description = "As a swift action, you can protect yourself from harm by expending 1 point of mental focus.  Doing so grants you an insight bonus to your AC or on your saving throw equal to 1/2 your occultist level. This bonus applies only to the next attack against you or saving throw you attempt, and if not applied within one minute, the protection fades and you gain no benefit. You must be at least 3rd level to select this focus power." },
            new Entry { Name = "Danger Sight", Icon = "", Description = "As a swift action, you can protect yourself from harm by expending 1 point of mental focus.  Doing so grants you an insight bonus to your AC or on your saving throw equal to 1/2 your occultist level. This bonus applies only to the next attack against you or saving throw you attempt, and if not applied within one minute, the protection fades and you gain no benefit. You must be at least 3rd level to select this focus power." },
            new Entry { Name = "Aura of Despair", Icon = "guid:dd2918e4a77c50044acba1ac93494c36", Description = "When the spiritualist reaches 7th level, as a swift action, the phantom can emit a 20-foot aura of despair. Enemies within the aura take a –2 penalty on all saving throws. This is a fear effect. Deactivating the aura is a free action." },
            new Entry { Name = "Power from Despair", Icon = "", Description = "The phantom gains a +2 bonus on attack and damage rolls against creatures that are shaken, frightened, panicked, cowering, or subject to effects such as aura of despair or crushing despair." },
            new Entry { Name = "Inescapable Despair", Icon = "guid:e6f2fc5d73d88064583cb828801212f4", Description = "When the spiritualist reaches 17th level, if the phantom hits with its slam attack, the creature hit doesn’t get a save to resist the effects of miserable strike." },
            new Entry { Name = "Miserable Strikes", Icon = "guid:e6f2fc5d73d88064583cb828801212f4", Description = "If the phantom hits a creature with a slam attack, that creature must succeed at a Will Saving Throw (DC = 10 + 1/2 the phantom’s Hit Dice + the phantom’s Charisma modifier) or take a –2 penalty on attack and damage rolls for 1 round. This is a mind-affecting fear and emotion effect. Penalties from multiple hits don’t stack with themselves." },
            new Entry { Name = "Distortion", Icon = "guid:903092f6488f9ce45a80943923576ab3", Description = "The implement allows its bearer to distort his form and location, protecting him from harm. Any attack has a chance to miss the bearer equal to 1% per point of mental focus invested into the implement (up to 1% per occultist level).\nThis works independently of concealement effects. Creatures with see invisibility, true seeing, or similar abilities ignore the miss chance from this ability." },
            new Entry { Name = "Dual Bond", Icon = "guid:68a9e6d7256f1354289a39003a46d826", Description = "At 17th level, the spiritualist can use her bonded manifestation ability a number of rounds per day equal to 3 + twice her spiritualist level." },
            new Entry { Name = "Ectoplasmic Swarm", Icon = "png:EctoplasmicSwarm", Description = "At 12th level, as a standard action, a scourge with a phantom manifested in ectoplasmic form can command it to break apart in a gruesome display of gore and agony, transforming it into a swarm of Diminutive ectoplasmic organs and viscera. The phantom gains the swarm subtype, dealing its unmodified slam damage die as damage for its swarm attack. Its distraction DC is equal to 10 + 1/2 the phantom’s Hit Dice + its Constitution modifier. In this form, the phantom is too diffuse to use any of its abilities from emotional focus (even passive abilities)." },
            new Entry { Name = "", Icon = "png:EctoplasmicSwarm", Description = "At 12th level, as a standard action, a scourge with a phantom manifested in ectoplasmic form can command it to break apart in a gruesome display of gore and agony, transforming it into a swarm of Diminutive ectoplasmic organs and viscera. The phantom gains the swarm subtype, dealing its unmodified slam damage die as damage for its swarm attack. Its distraction DC is equal to 10 + 1/2 the phantom’s Hit Dice + its Constitution modifier. In this form, the phantom is too diffuse to use any of its abilities from emotional focus (even passive abilities)." },
            new Entry { Name = "Endure Torment", Icon = "", Description = "At 5th level, a scourge’s phantom gains a +4 bonus on saving throws against death effects and effects that could cause it to become staggered or stunned." },
            new Entry { Name = "", Icon = "png:StormOfSouls", Description = "As a standard action that provokes attacks of opportunity, you can expend 2 points of mental focus to unleash a blast of energy. This blast has a range of 60 feet, and deals 1d4 points of energy damage per occultist level. The blast deals damage to each creature in a 20-foot-radius burst, but each affected creature can attempt a Reflex save to halve the damage. When you unleash an energy blast, you must decide what type of damage it deals (acid, cold, electricity, or fire). You must be at least 5th level to select this focus power." },
            new Entry { Name = "", Icon = "png:StormOfSouls", Description = "As a standard action that provokes attacks of opportunity, you can expend 1 point of mental focus to unleash a ray of pure energy as a ranged touch attack. This ray has a range of 25 feet. The ray deals an amount of energy damage equal to 1d6 points + 1d6 points for every 2 occultist levels you possess beyond 1st (2d6 at 3rd level, 3d6 at 5th, and so on, to a maximum of 10d6 at 19th level). When you unleash an energy ray, you must decide what type of damage it deals (acid, cold, electricity, or fire)." },
            new Entry { Name = "Energy Shield", Icon = "guid:d2f116cfe05fcdd4a94e80143b67046f", Description = "As a swift action, you can expend 1 point of mental focus to surround yourself with a shield that protects you from energy damage. Whenever you take acid, cold, electricity, or fire damage, the shield absorbs the damage (as protection from energy). The energy shield can absorb up to 5 points of energy damage per occultist level you possess. This shield lasts for 1 minute or until its power is exhausted. Its effect doesn’t stack with itself, with protection from energy, or with resist energy.\nYou must be at least 3rd level to select this focus power." },
            new Entry { Name = "Etheric Tether", Icon = "guid:d5847cad0b0e54c4d82d6c59a3cda6b0", Description = "Whenever her manifested phantom takes enough damage to send it back to the Ethereal Plane, as a reaction to the damage, the spiritualist can sacrifice any number of her hit points without using an action. Each hit point sacrificed in this way prevents 1 point of damage dealt to the phantom. This can prevent the phantom from being sent back to the Ethereal Plane." },
            new Entry { Name = "", Icon = "guid:b48674cef2bff5e478a007cf57d8345b", Description = "At 1st level, while a phantom is confined in a spiritualist’s consciousness (but not while it’s fully manifested or banished to the Ethereal Plane), it grants the spiritualist the Skill Focus feat in two skills determined by the phantom’s emotional focus, unless the spiritualist already has Skill Focus in those skills. It also grants a +4 bonus on saving throws against all mind - affecting effects; at 12th level, this bonus increases to + 8." },
            new Entry { Name = "Shared Consciousness", Icon = "guid:b48674cef2bff5e478a007cf57d8345b", Description = "At 1st level, while a phantom is confined in a spiritualist’s consciousness (but not while it’s fully manifested or banished to the Ethereal Plane), it grants the spiritualist the Skill Focus feat in two skills determined by the phantom’s emotional focus, unless the spiritualist already has Skill Focus in those skills. It also grants a +4 bonus on saving throws against all mind - affecting effects; at 12th level, this bonus increases to + 8." },
            new Entry { Name = "", Icon = "png:StormOfSouls", Description = "The Phantom can choose 1 additional skill as its class skill." },
            new Entry { Name = "Frightful Attack", Icon = "guid:f08a7239aa961f34c8301518e71d4cdf", Description = "When the spiritualist reaches 12th level, if the phantom hits with a slam attack, it can frighten those it hits instead of causing them to be shaken (the phantom chooses when it makes the attack). This is a mind-affecting fear effect." },
            new Entry { Name = "Horrifying Strike", Icon = "guid:25ec6cb6ab1845c48a95f9c20b034220", Description = "If the phantom hits a creature with a slam attack, that creature must succeed at a Will saving throw (DC = 10 + 1/2 the phantom’s Hit Dice + the phantom’s Charisma modifier) or be shaken for 1d4 rounds. Multiple attacks against the same creature do not cause the creature to become frightened. This is a mind-affecting fear effect." },
            new Entry { Name = "Flesh Mend", Icon = "guid:caae1dc6fcf7b37408686971ee27db13", Description = "As a standard action, you can expend 1 point of mental focus to heal a living creature with a touch. The creature is healed an amount of damage equal to 1d8 + your occultist level. For every 4 occultist levels you possess beyond 3rd, the creature is healed an additional 1d8 points of damage, to a maximum of 5d8+19 at 19th level. This has no effect on undead creatures. You must be at least 3rd level to select this focus power." },
            new Entry { Name = "Flesh Rot", Icon = "", Description = "As a standard action, you can make a melee touch attack and expend 1 point of mental focus to cause the flesh of a living creature to rot and wither. If the attack hits, the target takes 1d8 points of damage + 1 point per occultist level you possess. For every 4 occultist levels you possess beyond 3rd, the target takes an additional 1d8 points of damage (to a maximum of 5d8 at 19th level). If you miss with the melee touch attack, this power is wasted with no effect. You must be at least 3rd level to select this focus power." },
            new Entry { Name = "Fused Consciousness", Icon = "guid:b48674cef2bff5e478a007cf57d8345b", Description = "At 10th level, a spiritualist always gains the benefits of Shared Consciousness, even when her phantom is manifested." },
            new Entry { Name = "Globe of Negation", Icon = "png:Metamixing", Description = "As a standard action, you can expend 3 points of mental focus to create a mobile globe of negation. This globe surrounds yourself and cancels any spell effect that is cast into or through its area. This functions as globe of invulnerability, but it affects spells of any level. The globe can negate a total number of spell levels equal to your occultist level, after which the globe collapses.\nYou must be at least 11th level to select this focus power." },
            new Entry { Name = "Glorious Presence", Icon = "guid:90e59f4a4ada87243b7b3535a06d0638", Description = "The implement invokes the presence of those who have worn it in the past. The implement’s wearer gains a +1 competence bonus on all Charisma-based skill checks and ability checks for every 2 points of mental focus invested in the implement, to a maximum bonus of 1 + 1 for every 4 occultist levels you possess." },
            new Entry { Name = "Greater Rapture", Icon = "guid:df6a2cce8e3a9bd4592fb1968b83f730", Description = "At 12th level, an exciter increases the morale bonus his rapture grants to each applicable ability score by 2 and the morale bonus he gains on Will saves by 1.\nIn addition, upon entering a rapture, he can apply the effects of a single spiritualist spell he knows to himself. The spell must have a range of touch or personal, and it must be a 1st- or 2nd-level spell. For every 3 spiritualist levels he has beyond 12th, the maximum spell level of this spell increases by 1." },
            new Entry { Name = "Guardian Aura", Icon = "guid:183d5bb91dea3a1489a6db6c9cb64445", Description = "As a full-round action, you can expend 3 points of mental focus to emit a 20-foot-radius aura of protection that lasts for 1 minute. You and your allies within the aura gain a sacred bonus to AC equal to 1/4 of your occultist level (minimum +1). Your speed is reduced by half while this power is active." },
            new Entry { Name = "Death Curse II", Icon = "guid:989ab5c44240907489aba0a8568d0603", Description = "At 13th level, the spiritualist gains major curse as an additional 5th-level spell known." },
            new Entry { Name = "Death Curse", Icon = "guid:989ab5c44240907489aba0a8568d0603", Description = "At 7th level, the spiritualist gains bestow curse as an extra 3rd-level spell known." },
            new Entry { Name = "Fused Consciousness", Icon = "guid:b48674cef2bff5e478a007cf57d8345b", Description = "When the spiritualist reaches 10th level, the hag can also grant Spell Focus (necromancy) and Skill Focus (persuasion) while manifested, and when the spiritualist reaches 12th level, she can also grant Greater Spell Focus (necromancy)." },
            new Entry { Name = "Hag Phantom", Icon = "png:HowlingAgony", Description = "A hag phantom forms from the soul of a deceased hag. She always has an evil alignment, rather than matching the spiritualist’s alignment, and must select one of the following emotional focuses: anger, hatred, or zeal. The hag phantom starts with a +2 bonus to Strength and Intelligence and has her own agenda—usually contrary to the spiritualist’s—though she recognizes that the spiritualist can unmanifest her, and therefore she typically hides suspicious actions from her spiritualist." },
            new Entry { Name = "Shared Consciousness", Icon = "guid:b48674cef2bff5e478a007cf57d8345b", Description = "When in the spiritualist’s consciousness, the hag phantom can grant the hag-haunted Spell Focus (necromancy) and Skill Focus (persuasion), but she often revokes them if the spiritualist banishes her there as a punishment, and she might use them as leverage to get what she wants." },
            new Entry { Name = "Hag Spellcasting", Icon = "guid:55edf82380a1c8540af6c6037d34f322", Description = "A hag-haunted spiritualist’s spells come from her connection to her hag phantom. Her spells are considered arcane rather than psychic, and they use verbal and somatic components instead of thought and emotion components. She still selects her spells known from the spiritualist class list.\nA hag-haunted can cast spiritualist spells while wearing light armor without incurring the normal arcane spell failure chance. Like any other arcane spellcaster, a hag-haunted wearing medium or heavy armor incurs a chance of arcane spell failure." },
            new Entry { Name = "Hated Target", Icon = "png:HowlingAgony", Description = "The phantom can take a move action to designate one creature within its line of sight as a hated target. The phantom gains a +2 bonus on attack rolls against its hated target, and a bonus on damage rolls equal to 1/2 the phantom’s Hit Dice (minimum 1). The phantom can maintain these bonuses against only one target at a time, and these bonuses remain in effect until either the hated opponent is dead or it has been out of the phantom’s line of sight for at least 1 minute. When the spiritualist reaches 7th level, the phantom can use this ability as a swift action." },
            new Entry { Name = "Hateful Aura", Icon = "guid:b48674cef2bff5e478a007cf57d8345b", Description = "When the spiritualist reaches 7th level, as a swift action, the phantom can emit a 20-foot-radius aura that inflicts pain upon the minds of those who dare damage it or its master. Enemies within the aura that deal damage to the spiritualist or the phantom take an amount of damage equal to the phantom’s Charisma bonus. This is a mind-affecting pain effect." },
            new Entry { Name = "Shared Hatred", Icon = "guid:08cb5f4c3b2695e44971bf5c45205df0", Description = "When the spiritualist reaches 17th level, the phantom can grant its hatred to others. When the phantom designates a hated enemy, its allies also gain a +2 bonus on attack rolls and a +4 bonus on damage rolls against that enemy. " },
            new Entry { Name = "Sneak Attack", Icon = "guid:9b9eac6709e1c084cb18c3a366e0ec87", Description = "When the spiritualist reaches 12th level, the phantom gains sneak attack +3d6, but only against its hated enemy. At 18th level, the sneak attack damage increases to +5d6." },
            new Entry { Name = "", Icon = "guid:ef16771cb05d1344989519e87f25b3c5", Description = "At 6th level, a battle host can draw power from one of his bonded items to imbue himself with superhuman strength, agility, or resilience. As a swift action, a battle host can grant himself a +4 insight bonus to Strength, Dexterity, or Constitution for 1 minute. The battle host can use this ability once per day at 6th level, plus one additional time per day for every 4 occultist levels he possesses beyond 6th. If he activates heroic splendor again before the duration expires, the new use of heroic splendor replaces the old use." },
            new Entry { Name = "In Accordance with the Prophecy", Icon = "guid:6d338078b1a8cdc41bf3a39f65247161", Description = "When you cast a spell, you can expend 1 point of mental focus and publicly declare that your next spell is guided by prophecy. When you do, the spell you cast has a 20% chance of fizzling (1–20 on a d%). If the spell does not fail, treat the spell as if it had been modified by the Empower Spell feat, even if you do not have that feat. At 12th level, the chance that the spell fizzles is reduced to 15% (1–15 on a d%). At 16th level, the chance is reduced to 10% (1–10 on a d%).\nYou must be at least 9th level to select this focus power." },
            new Entry { Name = "In Accordance with the Prophecy", Icon = "guid:ef16771cb05d1344989519e87f25b3c5", Description = "When you cast a spell, you can expend 1 point of mental focus and publicly declare that your next spell is guided by prophecy. When you do, the spell you cast has a 20% chance of fizzling (1–20 on a d%). If the spell does not fail, treat the spell as if it had been modified by the Empower Spell feat, even if you do not have that feat. At 12th level, the chance that the spell fizzles is reduced to 15% (1–15 on a d%). At 16th level, the chance is reduced to 10% (1–10 on a d%).\nYou must be at least 9th level to select this focus power." },
            new Entry { Name = "Inspired Assault", Icon = "guid:5ab0d42fb68c9e34abae4921822b9d63", Description = "As a standard action, you can inspire a living creature with a touch by expending 1 point of mental focus. The creature receives a morale bonus on attack rolls, damage rolls and savingthrows equal to 1 + 1 for every 6 occultist levels you possess(to a maximum bonus of + 4 at 18th level). This bonus lasts for 1 minute per occultist level." },
            new Entry { Name = "Intense Focus", Icon = "guid:104a9f275539abf44b594e9e36f71694", Description = "The implement channels and enhances the effects of damaging evocations. A spellcaster who bears the implement can add the implement as an additional focus component for any of his damaging evocation spells or focus powers. If he does so, the spell or focus power deals 1 additional point of damage of the same type to each creature for every 2 points of mental focus invested in the implement, to a maximum of 1 + 1 for every 2 occultist levels you possess." },
            new Entry { Name = "", Icon = "png:StormOfSouls", Description = "Invest mental focus into specified implement." },
            new Entry { Name = "Benevolent", Icon = "guid:55a037e514c0ee14a8e3ed14b47061de", Description = "When the phantom uses the aid another action, the bonus granted by a successful check increases by 2." },
            new Entry { Name = "Etheric Healing", Icon = "guid:caae1dc6fcf7b37408686971ee27db13", Description = "When the spiritualist reaches 7th level, the phantom gains the lay on hands ability with an effective paladin level equal to its Hit Dice. The phantom can use this ability on the spiritualist as a swift action." },
            new Entry { Name = "Exceptional Aid", Icon = "guid:76f8f23f6502def4dbefedffdc4d4c43", Description = "When the spiritualist reaches 17th level, the phantom can use the aid another action as a swift action. Additionally, when designating an ally for an opening strike, that ally gains a bonus equal to the phantom’s Charisma modifier on damage rolls for the attack granted to him." },
            new Entry { Name = "Expanded Aid", Icon = "guid:03a9630394d10164a9410882d31572f0", Description = "When the spiritualist reaches 12th level, the phantom can use the aid another action as a move action. Additionally, the phantom selects four mercies available to a 12th-level paladin that it adds to its lay on hands ability." },
            new Entry { Name = "Opening Strike", Icon = "guid:9d5d2d3ffdd73c648af3eb3e585b1113", Description = "As a standard action, the phantom can make a melee attack against a foe. If this attack hits, the spiritualist designates one ally threatening that enemy. This ally can make a single attack at his full base attack bonus against that enemy as a swift action." },
            new Entry { Name = "Opening Strike Target", Icon = "guid:9d5d2d3ffdd73c648af3eb3e585b1113", Description = "As a standard action, the phantom can make a melee attack against a foe. If this attack hits, the spiritualist designates one ally threatening that enemy. This ally can make a single attack at his full base attack bonus against that enemy as a swift action." },
            new Entry { Name = "Legacy Weapon +2", Icon = "guid:7ff088ab58c69854b82ea95c2b0e35b4", Description = "As a standard action, you can expend 1 point of mental focus and touch a weapon to grant it an enhancement bonus. The bonus is equal to 1 + 1 for every 6 occultist levels you possess (to a maximum of +4 at 18th level). Enhancement bonuses gained by this ability stack with those of the weapon, to a maximum of +5.\nYou can also imbue the weapon with any one weapon special ability with an equivalent enhancement bonus less than or equal to your maximum bonus by reducing the granted enhancement bonus by the appropriate amount. The item must have an enhancement bonus of at least +1 (from the item itself or from legacy weapon) to gain a weapon special ability. In either case, these bonuses last for 1 minute.\nYou can expend 1 extra point of mental focus to use this ability as swift action." },
            new Entry { Name = "Legacy Weapon +3", Icon = "guid:7ff088ab58c69854b82ea95c2b0e35b4", Description = "As a standard action, you can expend 1 point of mental focus and touch a weapon to grant it an enhancement bonus. The bonus is equal to 1 + 1 for every 6 occultist levels you possess (to a maximum of +4 at 18th level). Enhancement bonuses gained by this ability stack with those of the weapon, to a maximum of +5.\nYou can also imbue the weapon with any one weapon special ability with an equivalent enhancement bonus less than or equal to your maximum bonus by reducing the granted enhancement bonus by the appropriate amount. The item must have an enhancement bonus of at least +1 (from the item itself or from legacy weapon) to gain a weapon special ability. In either case, these bonuses last for 1 minute.\nYou can expend 1 extra point of mental focus to use this ability as swift action." },
            new Entry { Name = "Legacy Weapon +4", Icon = "guid:7ff088ab58c69854b82ea95c2b0e35b4", Description = "As a standard action, you can expend 1 point of mental focus and touch a weapon to grant it an enhancement bonus. The bonus is equal to 1 + 1 for every 6 occultist levels you possess (to a maximum of +4 at 18th level). Enhancement bonuses gained by this ability stack with those of the weapon, to a maximum of +5.\nYou can also imbue the weapon with any one weapon special ability with an equivalent enhancement bonus less than or equal to your maximum bonus by reducing the granted enhancement bonus by the appropriate amount. The item must have an enhancement bonus of at least +1 (from the item itself or from legacy weapon) to gain a weapon special ability. In either case, these bonuses last for 1 minute.\nYou can expend 1 extra point of mental focus to use this ability as swift action." },
            new Entry { Name = "Legacy Weapon +5", Icon = "guid:7ff088ab58c69854b82ea95c2b0e35b4", Description = "As a standard action, you can expend 1 point of mental focus and touch a weapon to grant it an enhancement bonus. The bonus is equal to 1 + 1 for every 6 occultist levels you possess (to a maximum of +4 at 18th level). Enhancement bonuses gained by this ability stack with those of the weapon, to a maximum of +5.\nYou can also imbue the weapon with any one weapon special ability with an equivalent enhancement bonus less than or equal to your maximum bonus by reducing the granted enhancement bonus by the appropriate amount. The item must have an enhancement bonus of at least +1 (from the item itself or from legacy weapon) to gain a weapon special ability. In either case, these bonuses last for 1 minute.\nYou can expend 1 extra point of mental focus to use this ability as swift action." },
            new Entry { Name = "Legacy Weapon", Icon = "guid:7ff088ab58c69854b82ea95c2b0e35b4", Description = "As a standard action, you can expend 1 point of mental focus and touch a weapon to grant it an enhancement bonus. The bonus is equal to 1 + 1 for every 6 occultist levels you possess (to a maximum of +4 at 18th level). Enhancement bonuses gained by this ability stack with those of the weapon, to a maximum of +5.\nYou can also imbue the weapon with any one weapon special ability with an equivalent enhancement bonus less than or equal to your maximum bonus by reducing the granted enhancement bonus by the appropriate amount. The item must have an enhancement bonus of at least +1 (from the item itself or from legacy weapon) to gain a weapon special ability. In either case, these bonuses last for 1 minute.\nYou can expend 1 extra point of mental focus to use this ability as swift action." },
            new Entry { Name = "Life Drain", Icon = "guid:f34fb78eaaec141469079af124bcfa0f", Description = "At 8th level, a necroccultist can expend 1 point of mental focus from a necromancy implement to unleash a life-draining ray as a ranged touch attack that causes the target to accrue 1d4 negative levels. The ray has a medium range. The negative levels last a number of minutes equal to the necroccultist’s occultist level.\nFor each negative level this attack gives a target, the necroccultist regains a number of hit points equal to his occultist level. The necroccultist can use this ability once per day at 8th level, plus one additional time per day for every 3 occultist levels thereafter." },
            new Entry { Name = "Radiance", Icon = "guid:571baa4cf65bbcb4996fe429ca77d1a5", Description = "As a standard action, you can touch a weapon to cause it to glow with light by expending 1 point of mental focus. The weapon produces light like a torch. For the purpose of darkness spells and abilities, this effect counts as a light spell of level 0, plus 1 additional spell level for every 2 occultist levels you possess. This light lasts for 1 minute per occultist level you possess. In addition, whenever the weapon scores a critical hit against a foe, the wielder can choose to end the effect, causing the foe to be surrounded by the radiance for 1d4 rounds. While illuminated in this way, the target can’t benefit from concealment or invisibility, nor can it attempt Stealth checks to avoid being seen. All attack rolls made against an illuminated foe receive a +2 circumstance bonus." },
            new Entry { Name = "Lock Invested Mental Focus", Icon = "", Description = "Lock invested mental focus until you rest." },
            new Entry { Name = "Mental Focus Invested", Icon = "", Description = "You have invested mental focus into your implements." },
            new Entry { Name = "Scholarly Knowledge", Icon = "guid:55edf82380a1c8540af6c6037d34f322", Description = "The panoply grants a +1 bonus on all Knowledge checks for every 4 points of total mental focus invested in all of the associated implements, to a maximum bonus equal to half the occultist’s level." },
            new Entry { Name = "Magic Item Skill", Icon = "guid:f43ffc8e3f8ad8a43be2d44ad6e27914", Description = "At 2nd level, an occultist’s knowledge of magic items grants him a bonus when attempting to use them. He gains a bonus on all Use Magic Device checks equal to 1/2 his occultist level." },
            new Entry { Name = "Manifest Phantom", Icon = "guid:4aa7942c3e62a164387a73184bca3fc1", Description = "Fully manifest your phantom." },
            new Entry { Name = "Mental Focus", Icon = "", Description = "An occultist can invest a portion of his mental focus into his chosen implements for the day, allowing him to utilize a variety of abilities depending on the implements and the amount of mental focus invested in them.\nAn occultist has a number of points of mental focus equal to his occultist level + his Intelligence modifier; these points refresh each day. He can divide this mental focus between his implements in any way he desires.\nOnce mental focus is invested inside an implement, the implement gains the resonant power of its implement school, and the occultist can expend the mental focus stored in the implement to activate the associated focus powers he knows. If a resonant power grants a bonus that varies based on the amount of mental focus invested in the implement, the bonus is determined when the focus is invested, and is not reduced or altered by expending the mental focus invested in the item.\nThe occultist refreshes his mental focus once each day after receiving at least 8 hours of sleep.\nThe occultist can choose to save generic mental focus inside his own body instead of investing all of it, but expending this focus comes at a higher cost.\nOccultist can expend an amount of generic focus to restore equal amount of an appropriate implement focus that he has already spent." },
            new Entry { Name = "Metamagic Master", Icon = "png:ArcaneExploit", Description = "As a free action while casting a spell, you can expend 1 or more points of mental focus to apply a metamagic feat you know to that spell without increasing the spell’s casting time or the spell level of the spell slot it occupies. The number of points of mental focus you must expend to use this power is equal to the increase in spell levels the metamagic feat would normally require (minimum 1)." },
            new Entry { Name = "Mind Barrier", Icon = "guid:ef768022b0785eb43a18969903c537c4", Description = "As a swift action, you can expend 1 point of mental focus to create a shield of mental energy around you that protects you from harm. The shield prevents a total of 2 points of damage per occultist level you possess.\nIt lasts until the start of your next turn or until exhausted.\n" },
            new Entry { Name = "Mind Fear", Icon = "guid:bd81a3931aa285a4f9844585b5d97e51", Description = "As a standard action, you can expend 1 point of mental focus to cause a living creature to succumb to fear.\nThe target must be within 30 feet of you, and it can attempt a Will saving throw to negate the effect. If the target fails the save and has a number of Hit Dice less than or equal to yours, it is frightened for 1d4 rounds. If the target fails the saving throw and has a number of Hit Dice greater than yours, it is instead shaken for 1d4 rounds. This is a mind-affecting fear effect." },
            new Entry { Name = "Inspire", Icon = "guid:5250fe10c377fdb49be449dfe050ba70", Description = "The phantom can fill its allies with its triumphant spirit as a standard action, granting them a +1 morale bonus on saving throws against charm and fear effects and a +1 competence bonus on attack and weapon damage rolls for a number of rounds per day equal to 2 + its Charisma modifier. These rounds need not be consecutive. At 12th level, these bonuses increase by 1 and ability can be activated as a move action." },
            new Entry { Name = "Trickster Sneak Attack", Icon = "guid:9b9eac6709e1c084cb18c3a366e0ec87", Description = "The phantom gains the sneak attack rogue class feature as a rogue of a level equal to the phantom’s Hit Dice. It can use the sneak attack ability a number of rounds equal to its Dexterity modifier (minimum 1). These rounds do not need to be consecutive." },
            new Entry { Name = "Necromantic Bond", Icon = "", Description = "At 14th level, the DCs of saving throws to resist a necroccultist’s necromancy spells and necromancy focus powers increase by 2." },
            new Entry { Name = "Necromantic Bond", Icon = "", Description = "At 1st level, a necroccultist gains access to only the necromancy school of implements." },
            new Entry { Name = "Necromantic Bond Mastery", Icon = "", Description = "Necrocultist must select necromancy for his implement mastery." },
            new Entry { Name = "Necromantic Focus", Icon = "png:ControlUndead", Description = "The implement grants its possessor greater power over the undead. Whoever possesses the implement can control an additional 2 Hit Dice of undead for every point of mental focus invested in the item (to a maximum number of Hit Dice equal to 4 × your occultist level).\nUndead creatures take a –1 penalty on saving throws against spells cast by the bearer of this implement for every 4 points of mental focus invested in this implement." },
            new Entry { Name = "Bloody Skeleton", Icon = "", Description = "Bloody Skeletons have fast healing equal to 1/2 their HD and receive +4 bonus to their Charisma." },
            new Entry { Name = "Occultist Spellcasting", Icon = "", Description = "An occultist casts psychic spells drawn from the occultist spell list, limited by the implement groups he knows.\nHe can cast any spell he knows without preparing it ahead of time. Every occultist spell has an implement component. To learn or cast a spell, an occultist must have an Intelligence score equal to at least 10 + the spell level. The Difficulty Class for a saving throw against an occultist’s spell equals 10 + the spell level + the occultist’s Intelligence modifier.\nAn occultist can cast only a certain number of spells of each spell level per day. In addition, he gains bonus spells per day if he has a high Intelligence score.\nThe occultist’s selection of spells is limited. For each implement school he learns to use, he can add one spell of each level he can cast to his list of spells known, chosen from that school’s spell list. If he selects the same implement school multiple times, he adds one spell of each level from that school’s list for each time he has selected that school.\nAn occultist need not prepare his spells in advance. He can cast any spell he knows at any time, assuming he has not yet used up his allotment of spells per day for the spell’s level." },
            new Entry { Name = "Divine Spellcasting", Icon = "guid:90e59f4a4ada87243b7b3535a06d0638", Description = "An onmyoji’s spellcasting ability comes from divine rather than psychic power. As a divine caster, the onmyoji’s spells use verbal components instead of thought components, and somatic components instead of emotional components, and she uses an ofuda as a divine focus. Ofudas are scrolls with holy writings written on parchment, cloth, or wood (having the same cost as a wooden holy symbol) or metal (having the same cost as a silver holy symbol)." },
            new Entry { Name = "Overwhelming Excitement", Icon = "guid:1bc83efec9f8c4b42a46162d72cbf494", Description = "At 10th level, an exciter can share the effects of his rapture with willing allies within 10 feet. He must expend 1 additional round of his rapture each round. The exciter’s allies share all effects of the rapture except the rage powers; each ally must end its turn within 10 feet of the exciter, or the effects of the rapture end for that ally and it becomes fatigued." },
            new Entry { Name = "Pain Wave", Icon = "guid:4e42460798665fd4cb9173ffa7ada323", Description = "As a standard action, you can expend 1 point of mental focus to unleash a wave of pain. This wave hits all creatures other than you in a 20-foot-radius burst centered on a point that you designate within medium range. All living creatures in this area are wracked with pain, gaining the sickened condition for 1 round per occultist level you possess. Affected creatures can attempt a Will save to reduce the duration to just 1 round. This is a mind-affecting pain effect. You must be at least 7th level to select this focus power." },
            new Entry { Name = "", Icon = "png:AuraOfAmbition", Description = "At 8th level, a panoply savant can empower his abilities by harnessing the harmonic resonance between his chosen panoply’s associated implements. Whenever he casts a spell or uses a focus power with one of his chosen panoply’s associated implements, he treats it as though his caster level were 2 higher than it actually is, but only if on his previous turn, he cast a spell with or used a focus power from a different one of his chosen panoply’s associated implements." },
            new Entry { Name = "Panoptic Harmony", Icon = "png:AuraOfAmbition", Description = "At 8th level, a panoply savant can empower his abilities by harnessing the harmonic resonance between his chosen panoply’s associated implements. Whenever he casts a spell or uses a focus power with one of his chosen panoply’s associated implements, he treats it as though his caster level were 2 higher than it actually is, but only if on his previous turn, he cast a spell with or used a focus power from a different one of his chosen panoply’s associated implements." },
            new Entry { Name = "Perfect Passion", Icon = "guid:ce7dad2b25acf85429b6c9550787b2d9", Description = "At 4th level, an exciter can cast psychic spells even while in his rapture. He can cast these spells defensively and attempt concentration checks for these spells without impairment, despite being in a rapture." },
            new Entry { Name = "Trickster's Skill", Icon = "guid:d99bab42783d29f48870274fb1e85bc4", Description = "The panoply grants a +1 bonus on Stealth and Trickery checks for every 3 points of total mental focus invested in all of the associated implements, to a maximum bonus equal to half the occultist’s level." },
            new Entry { Name = "Damage Reduction III", Icon = "guid:9e1ad5d6f87d19e4d8883d63a6e35568", Description = "At 15th level, the pantom's damage reduction becomes DR 15/-." },
            new Entry { Name = "Damage Reduction I", Icon = "guid:9e1ad5d6f87d19e4d8883d63a6e35568", Description = "A phantom has DR 5/slashing." },
            new Entry { Name = "Damage Reduction II", Icon = "guid:9e1ad5d6f87d19e4d8883d63a6e35568", Description = "At 4th level, the phantom gains DR 5/magic. At 8th level, the damage resistance increases to 10/magic. At 12th level, it increases to 15/magic." },
            new Entry { Name = "Magic Attacks", Icon = "", Description = "Starting from 3rd level, the phantom treats its slam attacks as if they were magic for the purposes of overcoming damage reduction." },
            new Entry { Name = "Slam Damage", Icon = "guid:247a4068296e8be42890143f451b4b45", Description = "Phantoms have two slam natural weapon attacks.\nThe damage dealt by medium phantom with her slam attack is 1d6 at levels 1-3, 1d8 at levels 4-6, 1d10 at levels 7-9, 2d6 at levels 10-12 and finally 2d8 at level 15." },
            new Entry { Name = "Anger Phantom Slam Damage", Icon = "guid:247a4068296e8be42890143f451b4b45", Description = "Phantoms have two slam natural weapon attacks.\nThe damage dealt by medium anger phantom with her slam attack is 1d8 at levels 1-3, 2d6 at levels 4-6, 2d8 at levels 7 - 9, 3d6 at levels 10-12 and finally 3d8 at level 15." },
            new Entry { Name = "Phantom Confined", Icon = "guid:4aa7942c3e62a164387a73184bca3fc1", Description = "Your phantom is confined in your conciousness." },
            new Entry { Name = "", Icon = "png:WeaponMagic", Description = "As a standard action, you can expend 1 point of mental focus and touch a weapon, causing it to gain the properties of a special material. You can cause the weapon to be treated as cold iron or silver for the purposes of overcoming damage reduction for 1 minute per occultist level you possess.\nAt 8th level, you can affect all weapons in 15-foot burst centered on you (still expending only 1 point of mental focus). At 11th level, you can cause any weapon affected by this ability to act as if it were adamantine instead." },
            new Entry { Name = "", Icon = "png:StormOfSouls", Description = "The implement enhances its bearer’s body. When you invest mental focus in the implement, select a physical ability score. The implement grants a +2 temporary enhancement bonus to that physical ability score for every 3 points of mental focus invested in the implement (to a maximum of +2 at 1st level, plus an additional 2 for every 6 occultist levels you possess)." },
            new Entry { Name = "Planar Scholar", Icon = "guid:c541f80af8d0af4498e1abb6025780c7", Description = "At 2nd level, a planar harmonizer deepens her knowledge about other worlds. She gains a bonus on Lore (Religion) checks equal to half her occultist level." },
            new Entry { Name = "Quickness", Icon = "guid:03464790f40c3c24aa684b57155f3280", Description = "As a standard action, you can expend 1 point of mental focus to grant supernatural quickness and reflexes to yourself or a willing living creature you touch.\nThis functions as haste, but the bonus to attack rolls, AC and on Reflex saving throws increases by 1 for every 6 occultist levels. This effect lasts for 1 round per occultist level you possess. You must be at least 5th level to select this focus power." },
            new Entry { Name = "Radiance", Icon = "guid:95f206566c5261c42aa5b3e7e0d1e36c", Description = "As a standard action, you can touch a weapon to cause it to glow with light by expending 1 point of mental focus. The weapon produces light like a torch. For the purpose of darkness spells and abilities, this effect counts as a light spell of level 0, plus 1 additional spell level for every 2 occultist levels you possess. This light lasts for 1 minute per occultist level you possess. In addition, whenever the weapon scores a critical hit against a foe, the wielder can choose to end the effect, causing the foe to be surrounded by the radiance for 1d4 rounds. While illuminated in this way, the target can’t benefit from concealment or invisibility, nor can it attempt Stealth checks to avoid being seen. All attack rolls made against an illuminated foe receive a +2 circumstance bonus." },
            new Entry { Name = "Radiance Effect", Icon = "guid:cc383a9eaae4d2b45a925d442b367b54", Description = "As a standard action, you can touch a weapon to cause it to glow with light by expending 1 point of mental focus. The weapon produces light like a torch. For the purpose of darkness spells and abilities, this effect counts as a light spell of level 0, plus 1 additional spell level for every 2 occultist levels you possess. This light lasts for 1 minute per occultist level you possess. In addition, whenever the weapon scores a critical hit against a foe, the wielder can choose to end the effect, causing the foe to be surrounded by the radiance for 1d4 rounds. While illuminated in this way, the target can’t benefit from concealment or invisibility, nor can it attempt Stealth checks to avoid being seen. All attack rolls made against an illuminated foe receive a +2 circumstance bonus." },
            new Entry { Name = "Rapture Casting", Icon = "guid:92681f181b507b34ea87018e8f7a528a", Description = "Uupon entering a rapture, exiter can apply the effects of a single spiritualist spell he knows to himself. The spell must have a range of touch or personal, and it must be a 1st- or 2nd-level spell. For every 3 spiritualist levels he has beyond 12th, the maximum spell level of this spell increases by 1." },
            new Entry { Name = "Reliquarian Spellcasting", Icon = "guid:a5e23522eda32dc45801e32c05dc9f96", Description = "A reliquarian’s spells are considered divine spells, not psychic spells. The reliquarian’s spells use verbal components instead of thought components, and somatic components instead of emotional components, and she uses a sacred implement as a divine focus." },
            new Entry { Name = "Repower Construct", Icon = "guid:be68c660b41bc9247bcab727b10d2cd1", Description = "At 8th level, an occultist can use his mental focus to restore and gain control of a construct. As a swift action, he can expend one point of generic mental focus to animate a broken construct within 30 feet. The construct follows all of the occultist’s orders until the end of the occultists’s next turn or until reduced to 0 or fewer hit points. Afterwards, the construct is completely destroyed and cannot be repowered again, even by another occultist collector. At 12th level, the construct is instead completely destroyed after a number of rounds equal to occultist level. At 16th level, the construct is instead completely destroyed after a number of minutes equal to occultist level." },
            new Entry { Name = "Reset Invested Mental Focus", Icon = "", Description = "Reset mental focus you invested into your implements and redistribute it anew." },
            new Entry { Name = "Restorating Touch", Icon = "guid:f2115ac1148256b4ba20788f7e966830", Description = "As a standard action, you can expend 2 points of mental focus to cure a living creature you touch of temporary ability damage. You cure 1 point of temporary ability damage to a single ability score for every 3 occultist levels you have. At 10th level, you can expend an additional point of mental focus to instead restore the same amount of permanent ability drain." },
            new Entry { Name = "Font of Healing", Icon = "guid:41c9016596fe1de4faf67425ed691203", Description = "The panoply grants you mastery over healing magic. When you cast a cure spell (a spell with the “cure” in its name), you restore 1 additional hit point for every 2 points of total mental focus invested in all of the associated implements, to a maximum bonus equal to half the occultist’s level. This doesn’t apply to damage dealt to undead with the spell." },
            new Entry { Name = "Shadow Beasts", Icon = "png:StormOfSouls", Description = "As a standard action, you can call forth one or more beasts made of shadow by expending 1 point of mental focus. This functions as shadow conjuration, but it can be used to duplicate only the effects of summon monster spells. Creatures created with this spell deal 60% of the normal damage to those that disbelieve the illusion, and their nondamaging effects have only a 60% chance of affecting disbelieving targets. This can be used to duplicate any summon monster spell up to summon monster V. For every 2 additional levels you possess beyond 9th, the maximum spell level you can duplicate with this ability increases by 1 (to a maximum of summon monster IX at 17th level). " },
            new Entry { Name = "Silksworn Arcana", Icon = "guid:487af80cdfbaad74b8c2fd644c538233", Description = "At 16th level, when a silksworn casts a spell, the spell’s saving throw DC increases by 2." },
            new Entry { Name = "Silksworn Eloquence", Icon = "guid:1621be43793c5bb43be55493e9c45924", Description = "At 8th level, a silksworn gains a +1 bonus on Bluff and Diplomacy checks for each of his implement schools of magic." },
            new Entry { Name = "Silksworn Spellcasting", Icon = "guid:55edf82380a1c8540af6c6037d34f322", Description = "A silksworn’s spells are considered arcane spells, not psychic spells, and his spells use verbal and somatic components instead of thought and emotion components.\nAt 8th, 12th, and 16th levels, the silksworn increases the number of spells of each level he can cast each day by one. This does not allow the silksworn to cast spells of a level he does not yet have access to." },
            new Entry { Name = "Necromantic Focus", Icon = "png:SoulboundPuppet", Description = "The implement grants its possessor greater power over the undead. Whoever possesses the implement can control an additional 2 Hit Dice of undead for every point of mental focus invested in the item (to a maximum number of Hit Dice equal to 4 × your occultist level).\nUndead creatures take a –1 penalty on saving throws against spells cast by the bearer of this implement for every 4 points of mental focus invested in this implement." },
            new Entry { Name = "Spell Power", Icon = "", Description = "As a free action while casting a spell, you can expend 2 points of mental focus to increase that spell’s caster level by 2. At 12th and 18th levels, whenever you use this ability, you can spend an additional point of mental focus in order to increase the spell’s caster level by an additional 1." },
            new Entry { Name = "Spell Scourge Concentration Penalty", Icon = "png:FleshwormInfestation", Description = "At 4th level, when a scourge’s phantom damages a creature, it causes severe pain, requiring that creature to succeed at a concentration check (DC = 15 + spell level) to use spells, spell-like abilities, and other abilities that require concentration for 1 round.\nThe phantom gains a +2 bonus on attack and damage rolls when making attacks of opportunity. Any creature threatened by the scourge’s phantom takes a –5 penalty on concentration checks." },
            new Entry { Name = "Spell Scourge", Icon = "png:FleshwormInfestation", Description = "At 4th level, when a scourge’s phantom damages a creature, it causes severe pain, requiring that creature to succeed at a concentration check (DC = 15 + spell level) to use spells, spell-like abilities, and other abilities that require concentration for 1 round.\nThe phantom gains a +2 bonus on attack and damage rolls when making attacks of opportunity. Any creature threatened by the scourge’s phantom takes a –5 penalty on concentration checks." },
            new Entry { Name = "Spirit Shroud", Icon = "guid:0fdb3cca6744fd94b9436459e6d9b947", Description = "As a standard action, you can expend 1 point of mental focus to surround yourself with a shroud of spirit energy. You gain a number of temporary hit points equal to 1d6 + your occultist level. This shroud lasts for 1 minute per occultist level or until the temporary hit points are expended, Whichever comes first. These temporary hit points stack with those from other sources, but not with those gained through multiple uses of this ability. As long as the shroud remains, you also gain a resistance bonus on all saving throws against death effects, fear effects, and any spells or effects that bestow negative levels or deal negative energy damage (if the spells or effects allow a save). This bonus is equal to 1 + 1 for every 4 occultist levels you possess. You must be at least 3rd level to select this focus power." },
            new Entry { Name = "Confine Phantom", Icon = "guid:4aa7942c3e62a164387a73184bca3fc1", Description = "Confine your phantom in your consciousness." },
            new Entry { Name = "Spiritual Bond", Icon = "guid:7792da00c85b9e042a0fdfc2b66ec9a8", Description = "At 14th level, a spiritualist’s life force becomes intrinsically linked with the phantom’s spiritual essence. As long as the phantom has 1 or more hit points, when the spiritualist takes damage that would reduce her to fewer than 0 hit points, those points of damage are transferred to the phantom instead. This transfer stops after the phantom takes all the points of damage or the phantom is reduced to a negative amount of hit points equal to its Constitution score. In the latter case, points of damage dealt in excess of this limit are dealt to the spiritualist. This ability affects only effects that deal hit point damage." },
            new Entry { Name = "Spiritual Inference Shield AC Bonus", Icon = "guid:ef768022b0785eb43a18969903c537c4", Description = "Add 1/6 to the shield bonus granted to the spiritualist while under the effects of either spiritual interference or greater spiritual interference." },
            new Entry { Name = "Emotional Spellcasting", Icon = "", Description = "A fractured mind’s ability to cast spells is tied to the force of her own spirit rather than her connection to the spirit world. As a result, she uses her Charisma score rather than her Wisdom score to determine the highest spell level she can cast, the saving throw DCs of spells and spell-like abilities she casts, and her bonus spells per day." },
            new Entry { Name = "Psychic Magic", Icon = "", Description = "A spiritualist casts psychic spells drawn from the spiritualist spell list. She can cast any spell she knows without preparing it ahead of time, assuming she has not yet used up her allotment of spells per day for the spell’s level. To learn or cast a spell, a spiritualist must have a Wisdom score equal to at least 10 + the spell level. The Difficulty Class for a saving throw against a spiritualist’s spell equals 10 + the spell level + the spiritualist’s Wisdom modifier.\nA spiritualist can cast only a certain number of spells of each spell level per day." },
            new Entry { Name = "Sudden Insight", Icon = "guid:6d338078b1a8cdc41bf3a39f65247161", Description = "As a swift action, you can expend 1 point of mental focus to gain an insight into your immediate future.\nYou gain an insight bonus on that roll equal to 1/2 your occultist level (minimum + 1) on your next ability check, attack roll, or skill check. If it’s not used by the end of your turn, the insight fades and you gain no benefit." },
            new Entry { Name = "Sudden Insight", Icon = "guid:ec931b882e806ce42906597e5585c13f", Description = "As a swift action, you can expend 1 point of mental focus to gain an insight into your immediate future.\nYou gain an insight bonus on that roll equal to 1/2 your occultist level (minimum + 1) on your next ability check, attack roll, or skill check. If it’s not used by the end of your turn, the insight fades and you gain no benefit." },
            new Entry { Name = "Terror", Icon = "guid:d2aeac47450c76347aebbc02e4f463e0", Description = "As a standard action, by spending one point of mental focus, you can make a melee touch attack that causes a creature to be assailed by nightmares only it can see. The creature provokes an attack of opportunity from all your allies. Creatures with more Hit Dice than your occultist level are unaffected. This is a mind-affecting fear effect." },
            new Entry { Name = "Third Eye", Icon = "guid:b3da3fbee6a751d4197e446c7e852bcb", Description = "The implement allows its bearer to notice that which can’t easily be seen. The implement grants a +1 insight bonus on Perception checks per 2 points of mental focus stored in it, to a maximum bonus equal to the occultist’s level. If the occultist is 7th level or higher and stores at least 9 points of mental focus in it, the implement also grants the effects of see invisibility. If the occultist is 13th level or higher and stores at least 12 points of mental focus in it, the implement also grants blindsense 60 feet. If the occultist is 19th level or higher and stores at least 15 points of mental focus in it, the implement also grants blindsight 30 feet." },
            new Entry { Name = "Martial Skill", Icon = "guid:9d5d2d3ffdd73c648af3eb3e585b1113", Description = "When wielding the weapon used as the panoply’s associated implement, you treat your base attack bonus as though it were 1 point higher for every 4 points of total mental focus invested in all of the associated implements, to a maximum base attack bonus equal to your occultist level. This increase can grant you additional attacks when using the full attack action (for example, a 11th-level occultist with 11 points of mental focus invested among the associated implements would be treated as having a base attack bonus of +11, with iterative attacks at a base attack bonus of +6 and +1)." },
            new Entry { Name = "", Icon = "png:StormOfSouls", Description = "By expending 1 point of mental focus as a standard action, you can create a wall of pure energy with a length of up to 5 feet per occultist level you possess. This wall is 10 feet high and 1 foot thick. It doesn’t block passage, line of sight, or line of effect, but does deal damage to anyone passing through it. The wall deals 2d6 points of energy damage + 1 point of energy damage per occultist level you possess. You must select acid, cold, electricity, or fire when you create the wall to determine the type of damage it deals. The wall lasts for 1 round per occultist level you possess. You must be at least 9th level to select this focus power." },
            new Entry { Name = "Warding Talisman", Icon = "guid:0a5ddfbcfb3989543ac7c936fc256889", Description = "The implement wards against adverse effects. Whoever wears the implement gains a +1 resistance bonus on saving throws for every 2 points of mental focus invested in the implement, to a maximum bonus of 1 + 1 for every 4 occultist levels you possess." },
            new Entry { Name = "Tracking", Icon = "guid:6507d2da389ed55448e0e1e5b871c013", Description = "The phantom adds half its number of Hit Dice (minimum 1) to Lore (Nature) checks." },
            new Entry { Name = "Determination Aura", Icon = "guid:87ab2fed7feaaff47b62a3320a57ad8d", Description = "When the spiritualist reaches 7th level, as a swift action, the phantom can emit a 20-foot radius aura that grants its zeal to nearby allies. Allies within the aura gain a +2 competence bonus on attack rolls and saving throws." },
            new Entry { Name = "Ruthless Combatant", Icon = "guid:7812ad3672a4b9a4fb894ea402095167", Description = "The phantom threatens a critical hit with its slam attacks on a roll of 19–20. When the spiritualist reaches 11th level, the phantom’s critical modifier with slam attacks increases to ×3. This doesn’t stack with Improved Critical or similar effects." },
            new Entry { Name = "Armor Bonus", Icon = "", Description = "Phantom receives bonuses to their natural armor. A phantom cannot wear armor of any kind, as the armor interferes with the spiritualist’s connection to the phantom." },
            new Entry { Name = "Battle Host Proficiencies", Icon = "", Description = "A battle host is proficient with all simple and martial weapons and with all types of armor (heavy, light, and medium) and shields (including tower shields). This replaces the occultist’s weapon and armor proficiency." },
            new Entry { Name = "Bonus Feats", Icon = "", Description = "At 4th, 8th, 12th, and 16th levels, a battle host gains a bonus feat in addition to those gained from normal advancement. These bonus feats must be selected from those listed as combat feats. The battle host must meet the prerequisites of these bonus feats." },
            new Entry { Name = "Color Beam", Icon = "", Description = "As a standard action, you can expend 1 point of mental focus to unleash a beam of cascading colors at any one target within 30 feet. Doing so requires a ranged touch attack. If the beam hits, the target is blinded for 1 round if it has a number of Hit Dice equal to or lower than your occultist level. A foe with a number of Hit Dice greater than your occultist level is instead dazzled for 1 round.\nThis is a mind-affecting illusion effect." },
            new Entry { Name = "Despairing Shout", Icon = "guid:4baf4109145de4345861fe0f2209d903", Description = "When the spiritualist reaches 12th level, three times per day as a standard action, the phantom can emit a shout that acts as crushing despair. The phantom uses its Hit Dice as its caster level for the effect, and the DC of the effect equals 10 + 1/2 the phantom’s Hit Dice + the phantom’s Charisma modifier. The phantom can use this ability in either ectoplasmic or incorporeal form." },
            new Entry { Name = "Divine Focus", Icon = "", Description = "A reliquarian uses her Wisdom modifier, rather than her Intelligence modifier, to determine the amount of mental focus available to her each day." },
            new Entry { Name = "Extra Implement", Icon = "", Description = "At 1st level, the silksworn gains access to three implement schools instead of two. At 2nd level and every 4 occultist levels thereafter, the silksworn gains access to an additional implement school, to a maximum of eight schools at 18th level." },
            new Entry { Name = "Haste", Icon = "guid:486eaff58293f6441a5c2759c4872f98", Description = "When the spiritualist reaches 12th level, three times per day as a standard action, the phantom can use haste as spell-like ability using his Hit Dice as caster level." },
            new Entry { Name = "Light Matrix: Release", Icon = "", Description = "As a standard action, you can expend 1 point of mental focus to create a glowing orb of swirling lights that obeys your commands. This orb illuminates the area like the light spell. The orb can be commanded to hover over your shoulder, moving with you. As a move action, you can direct the light matrix to make a ranged touch attack against one foe within close range. If the attack hits, the target must succeed at a Fortitude save or be blinded for 1d4 rounds by a flash of light. If the attack hits, regardless of whether the target succeeds at the save, the light matrix immediately ends. The light matrix otherwise has a duration of 1 hour per occultist level you possess. You can’t have more than one light matrix in existence at one time. If you use this power again, any previous light matrices immediately end.\nYou must be at least 5th level to select this focus power." },
            new Entry { Name = "Masterful Faith", Icon = "", Description = "At 17th level, a priest of the fallen chooses one of cleric domains and receives its full benefits, treating her spiritualist level as her cleric level. She adds the domain spells to her spells known." },
            new Entry { Name = "Mind Eye", Icon = "", Description = "As a standard action, you can expend 1 point of mental focus to create a mind eye—a magical sensor through which you can see and hear. The mind eye is invisible and its size is Fine, giving it an AC of 18. The eye moves with a fly speed of 30 feet." },
            new Entry { Name = "Mind Over Gravity", Icon = "", Description = "As a standard action, you can expend 1 point of mental focus to give yourself an ability to fly and increase your speed by 10 feet. This effect lasts for 1 minute per occultist level you possess. You must be at least 7th level to select this focus power." },
            new Entry { Name = "Obey", Icon = "", Description = "As a standard action, you can issue a command to one living creature by expending 1 point of mental focus.\nThis functions as command. The target must be within 30 feet and capable of understanding your order. The target can attempt a Will save to negate this effect. If the creature is the same creature type as you, it takes a –2 penalty on this saving throw." },
            new Entry { Name = "Occultist Proficiencies", Icon = "", Description = "An occultist is proficient with all simple and martial weapons, light armor, medium armor, and shields (except tower shields)." },
            new Entry { Name = "Phantom Call", Icon = "guid:a0fc99f0933d01643b2b8fe570caa4c5", Description = "At 6th level, once per day, a priest of the fallen can summon a fully manifested hero-god phantom back from the Ethereal Plane as a standard action." },
            new Entry { Name = "Phantom Prowess", Icon = "", Description = "Phantom receives +1 bonus to their Dexterity and Charisma." },
            new Entry { Name = "Phantom Recall", Icon = "guid:a5ec7892fb1c2f74598b3a82f3fd679f", Description = "At 6th level, as a swift action, a spiritualist can call her manifested phantom to her side. This functions as dimension door, using the spiritualist’s caster level. When this ability is used, the phantom appears adjacent to the spiritualist (or as close as possible if all adjacent spaces are occupied). The spiritualist can use this ability once per day at 6th level, plus one additional time per day for every four levels beyond 6th." },
            new Entry { Name = "Psychic Fog", Icon = "", Description = "As a standard action, you can expend 1 point of mental focus to create a cloud of fog. This fog lasts for 1 minute per occultist level you possess. It functions as fog cloud, except it can’t be dispersed by wind. At 7th level, you can expend 1 additional point of mental focus when creating this fog, causing it to become more tangible and function as solid fog." },
            new Entry { Name = "Puppet Master", Icon = "", Description = "By taking a standard action and expending 3 points of mental focus, you can dominate the mind of a creature. This functions as per dominate monster (using your occultist level as the caster level), except that the saving throw DC is equal to 10 + half your occultist level + your Intelligence modifier and the duration is equal to 1 round per 2 occultist levels. You must be at least 9th level to select this focus power." },
            new Entry { Name = "Purge Corruption", Icon = "", Description = "As a standard action, you can expend 1 point of mental focus to draw out the corruption from a creature.\nThis ability functions as either neutralize poison or remove disease, using your occultist level as the caster level. Each use of this ability can cure only one poison or one disease. You must be at least 5th level to select this focus power." },
            new Entry { Name = "Rapture (Strength and Constitution)", Icon = "", Description = "An exciter gains the ability to enter an ecstatic state in which he’s consumed and overwhelmed by his passions and driven into a fighting fury. This functions similarly to a barbarian’s rage, treating his spiritualist level as his barbarian level, though he doesn’t qualify for feats or other elements that require rage or bloodrage. When entering a rapture, the exciter loses all other benefits from having his phantom confined in his consciousness (such as the Skill Focus feats and bonus against mind-affecting effects). While in rapture Exciter receives +4 morale bonus to Strength, Constitution and +2 morale bonus on Will saves instead of usual barbarian rage bonuses, but he can choose to exchange the normal +4 morale bonus to his Strength and Constitution scores for a +4 morale bonus to his Dexterity and Charisma." },
            new Entry { Name = "Rapturous Rage", Icon = "", Description = "At 10th level and every 4 spiritualist levels thereafter, an exciter can select one rage power for which he qualifies, treating his spiritualist level as his barbarian level for all purposes relating to that particular rage power (he still doesn’t qualify for the Extra Rage Power feat or any similar abilities)." },
            new Entry { Name = "Sacred Implements", Icon = "", Description = "A reliquarian gains one implement school at 1st level. Additionally, the reliquarian gains a relic of her god, typically a holy symbol of significant age, a fixture from a lost temple, or bone or hair from a prominent historical figure of the religion. This grants the reliquarian access to one of her deity’s domains.  She treats her occultist level as her cleric level for the purposes of access to domain powers and their strength.\nAdditionally, the reliquarian adds the domain’s spells to her occultist spell list and her spells known." },
            new Entry { Name = "Shelter Allies", Icon = "guid:c5c86809a1c834e42a2eb33133e90a28", Description = "When the spiritualist reaches 17th level, the phantom protects its allies from terror. Allies within the phantom’s increase fear aura are immune to fear as long as they are within the aura." },
            new Entry { Name = "Silksworn Proficiencies", Icon = "", Description = "A silksworn is proficient with only simple weapons and isn’t proficient with any armor or shields." },
            new Entry { Name = "Size Alteration", Icon = "", Description = "As a standard action, you can expend 1 point of mental focus and touch a creature to alter its size.\nYou can increase or decrease the creature’s size by one step, as enlarge person or reduce person but not limited by the creature’s type." },
            new Entry { Name = "Spell Power (+{2 + i})", Icon = "", Description = "As a free action while casting a spell, you can expend 2 points of mental focus to increase that spell’s caster level by 2. At 12th and 18th levels, whenever you use this ability, you can spend an additional point of mental focus in order to increase the spell’s caster level by an additional 1." },
            new Entry { Name = "Sudden Speed", Icon = "", Description = "As a swift action, you can expend 1 point of mental focus to grant yourself a burst of speed. This increases your land speed by 30 feet for 1 minute. This ability does not stack with itself." },
            new Entry { Name = "Trickster's Edge", Icon = "", Description = "The occultist can expend 2 points of mental focus as a swift action, allowing him to anticipate his opponent's defenses. Enemies are denied their Dexterity bonus against the occultist's attacks until the end of the occultist's next turn." },
            new Entry { Name = "Unraveling", Icon = "", Description = "As a standard action, you can expend 1 point of mental focus to unravel a magical effect. This functions as a targeted dispel magic spell, but you must be adjacent to the effect to unravel it." },
            new Entry { Name = "Unseen", Icon = "", Description = "As a standard action, you can expend 1 point of mental focus to become invisible, as greater invisibility. This effect lasts for 1 minute.\nYou can expend 2 points of mental focus instead of 1 to use this power on a willing adjacent creature instead of yourself.\nYou must be at least 7th level to select this focus power." },
            // Implement choices shown during character creation. The port's
            // Feature() builder passed an empty description and the token is a
            // dynamic slot-N key, so these were the only Occultist options with
            // no text at all. Match by the stable display name (NameIndex below);
            // flavor lines are the original CotW implement-school descriptions.
            new Entry { Name = "Abjuration Implement", Icon = "", Description = "Abjuration implements are objects associated with protection and wards.\nResonant Power: Each time the occultist invests mental focus into an Abjuration implement, the implement grants the following resonant power. The implement’s bearer gains the benefits of this power until the occultist refreshes his focus.\nWarding Talisman: The implement wards against adverse effects. Whoever wears the implement gains a +1 resistance bonus on saving throws for every 2 points of mental focus invested in the implement, to a maximum bonus of 1 + 1 for every 4 occultist levels you possess.\nBase Focus Power: All occultists who learn to use Abjuration implements gain the following focus power.\nMind Barrier: As a swift action, you can expend 1 point of mental focus to create a shield of mental energy around you that protects you from harm. The shield prevents a total of 2 points of damage per occultist level you possess.\nIt lasts until the start of your next turn or until exhausted.\n" },
            new Entry { Name = "Conjuration Implement", Icon = "", Description = "Implements used in conjuration allow the occultist to perform magic that transports or calls creatures.\nResonant Power: Each time the occultist invests mental focus into a Conjuration implement, the implement grants the following resonant power. The implement’s bearer gains the benefits of this power until the occultist refreshes his focus.\nCasting Focus: The implement empowers the bearer’s ties to the worlds beyond, allowing his spells to maintain their power for a longer period of time. The bearer can add the implement as an additional focus component to any conjuration spell he casts that has a duration measured in rounds per level. If he does so, he adds 1 to his caster level for every 2 points of mental focus stored in the implement (to a maximum bonus equal to your occultist level). This increase applies only when determining the duration of the spell. Apply this increase after other effects that adjust a spell’s duration, such as Extend Spell.\nBase Focus Power: All occultists who learn to use Conjuration implements gain the following focus power.\nServitor: As a standard action, you can expend 1 point of mental focus to summon a servitor.\nThis ability functions as summon monster I, but you can use it only to summon a single creature, and the effect lasts for 1 minute. At 4th level and every 3 levels thereafter, the level of the summon monster spell increases by 1, to a maximum of summon monster VII at 19th level." },
            new Entry { Name = "Divination Implement", Icon = "", Description = "Implements of the divination school grant powers related to foresight and remote viewing.\nResonant Power: Each time the occultist invests mental focus into a Divination implement, the implement grants the following resonant power. The implement’s bearer gains the benefits of this power until the occultist refreshes his focus.\nThird Eye: The implement allows its bearer to notice that which can’t easily be seen. The implement grants a +1 insight bonus on Perception checks per 2 points of mental focus stored in it, to a maximum bonus equal to the occultist’s level. If the occultist is 7th level or higher and stores at least 9 points of mental focus in it, the implement also grants the effects of see invisibility. If the occultist is 13th level or higher and stores at least 12 points of mental focus in it, the implement also grants blindsense 60 feet. If the occultist is 19th level or higher and stores at least 15 points of mental focus in it, the implement also grants blindsight 30 feet.\nBase Focus Power: All occultists who learn to use Divination implements gain the following focus power.\nSudden Insight: As a swift action, you can expend 1 point of mental focus to gain an insight into your immediate future.\nYou gain an insight bonus on that roll equal to 1/2 your occultist level (minimum + 1) on your next ability check, attack roll, or skill check. If it’s not used by the end of your turn, the insight fades and you gain no benefit." },
            new Entry { Name = "Enchantment Implement", Icon = "", Description = "Enchantment implements allow the occultist to befuddle the mind and charm his foes.\nResonant Power: Each time the occultist invests mental focus into an Enchantment implement, the implement grants the following resonant power. The implement’s bearer gains the benefits of this power until the occultist refreshes his focus.\nGlorious Presence: The implement invokes the presence of those who have worn it in the past. The implement’s wearer gains a +1 competence bonus on all Charisma-based skill checks and ability checks for every 2 points of mental focus invested in the implement, to a maximum bonus of 1 + 1 for every 4 occultist levels you possess.\nBase Focus Power: All occultists who learn to use Enchantment implements gain the following focus power.\nCloud Mind: As a standard action, you can expend 1 point of mental focus to cloud the mind of one foe within 30 feet. That foe is dazed for 1 round if the number of Hit Dice it possesses is less than or equal to your occultist level. If it has more Hit Dice than your occultist level, it is staggered for 1 round instead. The foe can attempt a Will saving throw to negate the effect." },
            new Entry { Name = "Evocation Implement", Icon = "", Description = "Implements focused on evocation grant the ability to create and direct energy to protect and to destroy.\nResonant Power: Each time the occultist invests mental focus into an Evocation implement, the implement grants the following resonant power. The implement’s bearer gains the benefits of this power until the occultist refreshes his focus.\nIntense Focus: The implement channels and enhances the effects of damaging evocations. A spellcaster who bears the implement can add the implement as an additional focus component for any of his damaging evocation spells or focus powers. If he does so, the spell or focus power deals 1 additional point of damage of the same type to each creature for every 2 points of mental focus invested in the implement, to a maximum of 1 + 1 for every 2 occultist levels you possess.\nBase Focus Power: All occultists who learn to use Evocation implements gain the following focus power.\nEnergy Ray: As a standard action that provokes attacks of opportunity, you can expend 1 point of mental focus to unleash a ray of pure energy as a ranged touch attack. This ray has a range of 25 feet. The ray deals an amount of energy damage equal to 1d6 points + 1d6 points for every 2 occultist levels you possess beyond 1st (2d6 at 3rd level, 3d6 at 5th, and so on, to a maximum of 10d6 at 19th level). When you unleash an energy ray, you must decide what type of damage it deals (acid, cold, electricity, or fire)." },
            new Entry { Name = "Illusion Implement", Icon = "", Description = "Illusion implements allow the occultist to distort the senses and cloak creatures from sight.\nResonant Power: Each time the occultist invests mental focus into an Illusion implement, the implement grants the following resonant power. The implement’s bearer gains the benefits of this power until the occultist refreshes his focus.\nDistortion: The implement allows its bearer to distort his form and location, protecting him from harm. Any attack has a chance to miss the bearer equal to 1% per point of mental focus invested into the implement (up to 1% per occultist level).\nThis works independently of concealement effects. Creatures with see invisibility, true seeing, or similar abilities ignore the miss chance from this ability.\nBase Focus Power: All occultists who learn to use Illusion implements gain the following focus power.\nColor Beam: As a standard action, you can expend 1 point of mental focus to unleash a beam of cascading colors at any one target within 30 feet. Doing so requires a ranged touch attack. If the beam hits, the target is blinded for 1 round if it has a number of Hit Dice equal to or lower than your occultist level. A foe with a number of Hit Dice greater than your occultist level is instead dazzled for 1 round.\nThis is a mind-affecting illusion effect." },
            new Entry { Name = "Necromancy Implement", Icon = "", Description = "Implements that draw power from necromancy can control undead and harm the living.\nResonant Power: Each time the occultist invests mental focus into a Necromancy implement, the implement grants the following resonant power. The implement’s bearer gains the benefits of this power until the occultist refreshes his focus.\nNecromantic Focus: The implement grants its possessor greater power over the undead. Whoever possesses the implement can control an additional 2 Hit Dice of undead for every point of mental focus invested in the item (to a maximum number of Hit Dice equal to 4 × your occultist level).\nUndead creatures take a –1 penalty on saving throws against spells cast by the bearer of this implement for every 4 points of mental focus invested in this implement.\nBase Focus Power: All occultists who learn to use Necromancy implements gain the following focus power.\nMind Fear: As a standard action, you can expend 1 point of mental focus to cause a living creature to succumb to fear.\nThe target must be within 30 feet of you, and it can attempt a Will saving throw to negate the effect. If the target fails the save and has a number of Hit Dice less than or equal to yours, it is frightened for 1d4 rounds. If the target fails the saving throw and has a number of Hit Dice greater than yours, it is instead shaken for 1d4 rounds. This is a mind-affecting fear effect." },
            new Entry { Name = "Transmutation Implement", Icon = "", Description = "Transmutation implements can alter the properties of both objects and creatures.\nResonant Power: Each time the occultist invests mental focus into a Transmutation implement, the implement grants the following resonant power. The implement’s bearer gains the benefits of this power until the occultist refreshes his focus.\nPhysical Enhancement: The implement enhances its bearer’s body. When you invest mental focus in the implement, select a physical ability score. The implement grants a +2 temporary enhancement bonus to that physical ability score for every 3 points of mental focus invested in the implement (to a maximum of +2 at 1st level, plus an additional 2 for every 6 occultist levels you possess).\nBase Focus Power: All occultists who learn to use Transmutation implements gain the following focus power.\nLegacy Weapon: As a standard action, you can expend 1 point of mental focus and touch a weapon to grant it an enhancement bonus. The bonus is equal to 1 + 1 for every 6 occultist levels you possess (to a maximum of +4 at 18th level). Enhancement bonuses gained by this ability stack with those of the weapon, to a maximum of +5.\nYou can also imbue the weapon with any one weapon special ability with an equivalent enhancement bonus less than or equal to your maximum bonus by reducing the granted enhancement bonus by the appropriate amount. The item must have an enhancement bonus of at least +1 (from the item itself or from legacy weapon) to gain a weapon special ability. In either case, these bonuses last for 1 minute.\nYou can expend 1 extra point of mental focus to use this ability as swift action." },
            new Entry { Name = "Abjuration Extra Spells", Icon = "", Description = "Abjuration implements are objects associated with protection and wards.\nThis selection adds extra abjuration spells to your spell list." },
            new Entry { Name = "Conjuration Extra Spells", Icon = "", Description = "Implements used in conjuration allow the occultist to perform magic that transports or calls creatures.\nThis selection adds extra conjuration spells to your spell list." },
            new Entry { Name = "Divination Extra Spells", Icon = "", Description = "Implements of the divination school grant powers related to foresight and remote viewing.\nThis selection adds extra divination spells to your spell list." },
            new Entry { Name = "Enchantment Extra Spells", Icon = "", Description = "Enchantment implements allow the occultist to befuddle the mind and charm his foes.\nThis selection adds extra enchantment spells to your spell list." },
            new Entry { Name = "Evocation Extra Spells", Icon = "", Description = "Implements focused on evocation grant the ability to create and direct energy to protect and to destroy.\nThis selection adds extra evocation spells to your spell list." },
            new Entry { Name = "Illusion Extra Spells", Icon = "", Description = "Illusion implements allow the occultist to distort the senses and cloak creatures from sight.\nThis selection adds extra illusion spells to your spell list." },
            new Entry { Name = "Necromancy Extra Spells", Icon = "", Description = "Implements that draw power from necromancy can control undead and harm the living.\nThis selection adds extra necromancy spells to your spell list." },
            new Entry { Name = "Transmutation Extra Spells", Icon = "", Description = "Transmutation implements can alter the properties of both objects and creatures.\nThis selection adds extra transmutation spells to your spell list." },
            new Entry { Name = "Trappings of the Warrior", Icon = "", Description = "This panoply is associated with brave and stalwart warriors, martial skill, and the defense of one’s allies.\nAssociated implement schools: Abjuration, Transmuation.\nResonant Power: Each time the occultist invests mental focus into all of the associated implements, the panoply grants the following resonant power. The panoply’s bearer gains the benefits of this power until the occultist refreshes his focus.\nMartial Skill: When wielding the weapon used as the panoply’s associated implement, you treat your base attack bonus as though it were 1 point higher for every 4 points of total mental focus invested in all of the associated implements, to a maximum base attack bonus equal to your occultist level. This increase can grant you additional attacks when using the full attack action (for example, a 11th-level occultist with 11 points of mental focus invested among the associated implements would be treated as having a base attack bonus of +11, with iterative attacks at a base attack bonus of +6 and +1).\nBase Focus Power: All occultists who learn to use this panoply gain the following focus power.\nCounterstrike: As an immediate action when you are damaged by a melee attack, you can expend 1 point of mental focus to immediately make a single attack at your highest base attack bonus against the creature that hit you, provided that you threaten that creature. If the attack hits, you gain a bonus on the damage roll equal to 1/3 your occultist level (rounded down, minimum +1). This attack counts as an attack of opportunity." },
            new Entry { Name = "Mage's Paraphernalia", Icon = "", Description = "This panoply is associated with the arcane arts and the masters of manipulating magic.\nAssociated implement schools: Divination, Evocation, Necromancy.\nResonant Power: Each time the occultist invests mental focus into all of the associated implements, the panoply grants the following resonant power. The panoply’s bearer gains the benefits of this power until the occultist refreshes his focus.\nScholarly Knowledge: The panoply grants a +1 bonus on all Knowledge checks for every 4 points of total mental focus invested in all of the associated implements, to a maximum bonus equal to half the occultist’s level.\nBase Focus Power: All occultists who learn to use this panoply gain the following focus power.\nSpell Power: As a free action while casting a spell, you can expend 2 points of mental focus to increase that spell’s caster level by 2. At 12th and 18th levels, whenever you use this ability, you can spend an additional point of mental focus in order to increase the spell’s caster level by an additional 1." },
            new Entry { Name = "Saint's Holy Regalia", Icon = "", Description = "This panoply is associated with devoted members of a good-aligned faith and the power of belief.\nAssociated implement schools: Abjuration, Conjuration.\nResonant Power: Each time the occultist invests mental focus into all of the associated implements, the panoply grants the following resonant power. The panoply’s bearer gains the benefits of this power until the occultist refreshes his focus.\nFont of Healing: The panoply grants you mastery over healing magic. When you cast a cure spell (a spell with the “cure” in its name), you restore 1 additional hit point for every 2 points of total mental focus invested in all of the associated implements, to a maximum bonus equal to half the occultist’s level. This doesn’t apply to damage dealt to undead with the spell.\nBase Focus Power: All occultists who learn to use this panoply gain the following focus power.\nRestorating Touch: As a standard action, you can expend 2 points of mental focus to cure a living creature you touch of temporary ability damage. You cure 1 point of temporary ability damage to a single ability score for every 3 occultist levels you have. At 10th level, you can expend an additional point of mental focus to instead restore the same amount of permanent ability drain." },
            new Entry { Name = "Performer's Accoutrements", Icon = "", Description = "This panoply is associated with those who deceive as well as those who entertain..\nAssociated implement schools: Illusion, Enchantment.\nResonant Power: Each time the occultist invests mental focus into all of the associated implements, the panoply grants the following resonant power. The panoply’s bearer gains the benefits of this power until the occultist refreshes his focus.\nTrickster's Skill: The panoply grants a +1 bonus on Stealth and Trickery checks for every 3 points of total mental focus invested in all of the associated implements, to a maximum bonus equal to half the occultist’s level.\nBase Focus Power: All occultists who learn to use this panoply gain the following focus power.\nTrickster's Edge: The occultist can expend 2 points of mental focus as a swift action, allowing him to anticipate his opponent's defenses. Enemies are denied their Dexterity bonus against the occultist's attacks until the end of the occultist's next turn." },
            // 2026-11-21: focus powers / class features whose port builder passed
            // an empty description. Text below is copied verbatim from the
            // Kingmaker CotW source (Classes/Implements/*.cs, Classes/Occultist.cs).
            new Entry { Name = "Diviner's Fortune", Icon = "", Description = "You can expend 1 point of mental focus and touch any creature as a standard action to give it an insight bonus on all of its attack rolls, skill checks, ability checks, and saving throws equal to 1/2 your occultist level (minimum + 1) for 1 round." },
            new Entry { Name = "Energy Blast", Icon = "", Description = "As a standard action that provokes attacks of opportunity, you can expend 2 points of mental focus to unleash a blast of energy. This blast has a range of 60 feet, and deals 1d4 points of energy damage per occultist level. The blast deals damage to each creature in a 20-foot-radius burst, but each affected creature can attempt a Reflex save to halve the damage. When you unleash an energy blast, you must decide what type of damage it deals (acid, cold, electricity, or fire). You must be at least 5th level to select this focus power." },
            new Entry { Name = "Light Matrix", Icon = "", Description = "As a standard action, you can expend 1 point of mental focus to create a glowing orb of swirling lights that obeys your commands. This orb illuminates the area like the light spell. The orb can be commanded to hover over your shoulder, moving with you. As a move action, you can direct the light matrix to make a ranged touch attack against one foe within close range. If the attack hits, the target must succeed at a Fortitude save or be blinded for 1d4 rounds by a flash of light. If the attack hits, regardless of whether the target succeeds at the save, the light matrix immediately ends. The light matrix otherwise has a duration of 1 hour per occultist level you possess. You can't have more than one light matrix in existence at one time. If you use this power again, any previous light matrices immediately end.\nYou must be at least 5th level to select this focus power." },
            new Entry { Name = "Necromantic Servant", Icon = "", Description = "As a standard action, you can expend 1 point of mental focus to raise a single dead creature as a skeleton to serve you for 10 minutes per occultist level you possess or until it is destroyed, whichever comes first. This servant has a number of HD equal to your occultist level. It also gains a bonus on damage rolls equal to 1/2 your occultist level. At 9th level, you can give the servant the bloody simple template. At 13th level, you can use this ability to animate all the dead bodies in a 10-foot burst. You can have a maximum number of servants in existence equal to 1/2 your occultist level. At 17th level, the servants gain all your teamwork feats.\nYou must be at least 3rd level to select this focus power." },
            new Entry { Name = "Side Step", Icon = "", Description = "You can create a temporary fissure in space by expending 1 point of mental focus. You can use this ability as a move action. The fissure begins in any square you designate and allows you to teleport to any other square you can see within 10 feet per occultist level.\nYou must be at least 7th level to select this focus power." },
            new Entry { Name = "Soulbound Puppet", Icon = "", Description = "As a full-round action, you can expend 1 point of mental focus to create a soulbound puppet from a bone, doll, or skull. If you use a bone or a skull, your power builds a Tiny or Small flesh puppet around it that vaguely resembles the original creature from which the bones were taken. If the implement is a doll, the doll comes to life. Treat this as a familiar, using your occultist level as your wizard level to determine its powers and abilities. You can have no more than one soulbound puppet active at any given time.\nThe soulbound puppet remains animated for 10 minutes per occultist level you possess." },
            new Entry { Name = "Wall of Power", Icon = "", Description = "By expending 1 point of mental focus as a standard action, you can create a wall of pure energy with a length of up to 5 feet per occultist level you possess. This wall is 10 feet high and 1 foot thick. It doesn't block passage, line of sight, or line of effect, but does deal damage to anyone passing through it. The wall deals 2d6 points of energy damage + 1 point of energy damage per occultist level you possess. You must select acid, cold, electricity, or fire when you create the wall to determine the type of damage it deals. The wall lasts for 1 round per occultist level you possess. You must be at least 9th level to select this focus power." },
            new Entry { Name = "Abjuration Implement Mastery", Icon = "", Description = "At 20th level, an occultist learns to master one of his implements. He selects one implement school. Whenever he uses a focus power from an implement of that school, the DC to resist any of the effects increases by 2 and he treats his occultist level as 4 higher when determining the effects and duration of that power. In addition, the occultist gains 4 extra points of mental focus, but these points must always be invested in implements of the mastered school. He can't save these points or expend them for any ability other than the focus powers of those implements." },
            new Entry { Name = "Conjuration Implement Mastery", Icon = "", Description = "At 20th level, an occultist learns to master one of his implements. He selects one implement school. Whenever he uses a focus power from an implement of that school, the DC to resist any of the effects increases by 2 and he treats his occultist level as 4 higher when determining the effects and duration of that power. In addition, the occultist gains 4 extra points of mental focus, but these points must always be invested in implements of the mastered school. He can't save these points or expend them for any ability other than the focus powers of those implements." },
            new Entry { Name = "Divination Implement Mastery", Icon = "", Description = "At 20th level, an occultist learns to master one of his implements. He selects one implement school. Whenever he uses a focus power from an implement of that school, the DC to resist any of the effects increases by 2 and he treats his occultist level as 4 higher when determining the effects and duration of that power. In addition, the occultist gains 4 extra points of mental focus, but these points must always be invested in implements of the mastered school. He can't save these points or expend them for any ability other than the focus powers of those implements." },
            new Entry { Name = "Enchantment Implement Mastery", Icon = "", Description = "At 20th level, an occultist learns to master one of his implements. He selects one implement school. Whenever he uses a focus power from an implement of that school, the DC to resist any of the effects increases by 2 and he treats his occultist level as 4 higher when determining the effects and duration of that power. In addition, the occultist gains 4 extra points of mental focus, but these points must always be invested in implements of the mastered school. He can't save these points or expend them for any ability other than the focus powers of those implements." },
            new Entry { Name = "Evocation Implement Mastery", Icon = "", Description = "At 20th level, an occultist learns to master one of his implements. He selects one implement school. Whenever he uses a focus power from an implement of that school, the DC to resist any of the effects increases by 2 and he treats his occultist level as 4 higher when determining the effects and duration of that power. In addition, the occultist gains 4 extra points of mental focus, but these points must always be invested in implements of the mastered school. He can't save these points or expend them for any ability other than the focus powers of those implements." },
            new Entry { Name = "Illusion Implement Mastery", Icon = "", Description = "At 20th level, an occultist learns to master one of his implements. He selects one implement school. Whenever he uses a focus power from an implement of that school, the DC to resist any of the effects increases by 2 and he treats his occultist level as 4 higher when determining the effects and duration of that power. In addition, the occultist gains 4 extra points of mental focus, but these points must always be invested in implements of the mastered school. He can't save these points or expend them for any ability other than the focus powers of those implements." },
            new Entry { Name = "Necromancy Implement Mastery", Icon = "", Description = "At 20th level, an occultist learns to master one of his implements. He selects one implement school. Whenever he uses a focus power from an implement of that school, the DC to resist any of the effects increases by 2 and he treats his occultist level as 4 higher when determining the effects and duration of that power. In addition, the occultist gains 4 extra points of mental focus, but these points must always be invested in implements of the mastered school. He can't save these points or expend them for any ability other than the focus powers of those implements." },
            new Entry { Name = "Transmutation Implement Mastery", Icon = "", Description = "At 20th level, an occultist learns to master one of his implements. He selects one implement school. Whenever he uses a focus power from an implement of that school, the DC to resist any of the effects increases by 2 and he treats his occultist level as 4 higher when determining the effects and duration of that power. In addition, the occultist gains 4 extra points of mental focus, but these points must always be invested in implements of the mastered school. He can't save these points or expend them for any ability other than the focus powers of those implements." },
            new Entry { Name = "Knacks", Icon = "guid:55f14bc84d7c85446b07a1b5dd6b2b4c", Description = "An occultist knows a number of knacks, or 0-level psychic spells. These spells are cast like any other spell, but they can be cast any number of times per day." },
            new Entry { Name = "Implement Spells", Icon = "", Description = "An occultist's spell list is drawn from the schools of the implements he has chosen. Each implement school adds spells of that school to the occultist's spells known as he advances, up to 6th level. Whenever he casts a spell, he must have the corresponding implement in his possession and present it toward the target or area of effect." },
            // COTW-0085 icons that CotW gave to a copied/converted blueprint but
            // that the port builds from scratch, so no record covered them.
            new Entry { Name = "Weapon Finesse", Icon = "guid:90e54424d682d104ab36436bd527af09", Description = "The phantom gains Weapon Finesse as a bonus feat." },
            new Entry { Name = "Stealthy", Icon = "guid:c7e1d5ef809325943af97f093e149c4f", Description = "The phantom gains Stealthy as a bonus feat." },
            new Entry { Name = "Zeal's Resolve", Icon = "guid:3bc40c9cbf9a0db4b8b43d8eedf2e6ec", Description = "When the spiritualist reaches 17th level, three times per day as a free action, when the phantom misses with an attack roll or fails a saving throw, it can reroll the failed attack or saving throw. It must take the new result, even if that result is worse." },
            new Entry { Name = "Zeal’s Resolve", Icon = "guid:3bc40c9cbf9a0db4b8b43d8eedf2e6ec", Description = "When the spiritualist reaches 17th level, three times per day as a free action, when the phantom misses with an attack roll or fails a saving throw, it can reroll the failed attack or saving throw. It must take the new result, even if that result is worse." },
            new Entry { Name = "Spiritual Inference", Icon = "guid:ef768022b0785eb43a18969903c537c4", Description = "At 4th level, whenever the spiritualist is within the reach of her manifested phantom, she gains a +2 shield bonus to AC and a +2 circumstance bonus on saving throws. She doesn't gain these bonuses when the phantom is grappled, helpless or unconscious." },
            new Entry { Name = "Greater Spiritual Inference", Icon = "guid:ef768022b0785eb43a18969903c537c4", Description = "At 12th level, whenever allies are within the phantom's reach, each ally gains a +2 shield bonus to AC and a +2 circumstance bonus on saving throws. For the spiritualist, these bonuses increase to +4. The phantom itself does not benefit." },
            new Entry { Name = "Spiritualist Proficiencies", Icon = "guid:25c97697236ccf2479d0c6a4185eae7f", Description = "A spiritualist is proficient with all simple weapons, kukris and scythes, as well as with light armor." },
            new Entry { Name = "Furious Wail", Icon = "guid:b24583190f36a8442b212e45226c54fc", Description = "Once per day, the phantom can emit a furious wail, as wail of the banshee, using its Hit Dice as caster level and Charisma for the save DC." },
            new Entry { Name = "Aid Another", Icon = "guid:55a037e514c0ee14a8e3ed14b47061de", Description = "Help an adjacent ally in melee. The ally gains +4 on the chosen roll, once, for up to 1 round." },
            new Entry { Name = "Spiritualist Knacks", Icon = "guid:55f14bc84d7c85446b07a1b5dd6b2b4c", Description = "A spiritualist learns a number of knacks, or 0-level psychic spells. These spells are cast like any other spell, but they are not expended when cast and may be used again." },
            new Entry { Name = "Potent Phantom", Icon = "guid:c60969e7f264e6d4b84a1499fdcf9039", Description = "At 20th level, the spiritualist's phantom gains a second emotional focus. This does not change the phantom's saving throws, but the phantom otherwise grants all the skills and powers of the focus." },
        };

        private static readonly Dictionary<string, int> TokenIndex = new Dictionary<string, int>
        {
            { "ActiveRadianceBuff", 0 },
            { "AegisAbility", 1 },
            { "AegisArmorEnhancementSwitchBuff", 1 },
            { "AngerPhantomAuraOfFuryEffectBuff", 2 },
            { "AngerPhantomBaseFeature", 3 },
            { "AngerPhantomFerociousMienAbility", 4 },
            { "AngerPhantomPowerfulStrikesExciterFeature", 5 },
            { "AngerPhantomPowerfulStrikesFeature", 5 },
            { "BedevelingAuraAbility", 6 },
            { "BedevelingAuraEffectBuff", 6 },
            { "BindingPatternAbility", 7 },
            { "BondedManifestation8Ability", 8 },
            { "BondedManifestationBuff", 9 },
            { "BondedManifestationCleaveAbility", 10 },
            { "BondedManifestationShiledAcFavoredClassBonusFeature", 11 },
            { "CastingFocusBuff", 12 },
            { "CloudMindAbility", 13 },
            { "CombinedPowersAbility", 14 },
            { "CombinedPowersBuff", 14 },
            { "CombinedPowersFeature", 15 },
            { "ConductorDCBonusFeature", 16 },
            { "ConductorFeature", 17 },
            { "ConductorMasteryFeature", 18 },
            { "CounterstrikeBuff", 19 },
            { "DangerSightAbility", 20 },
            { "DangerSightBuff", 21 },
            { "DespairPhantomAuraOfDespairEffectBuff", 22 },
            { "DespairPhantomBaseFeature", 23 },
            { "DespairPhantomInescapableDespairFeature", 24 },
            { "DespairPhantomMiserableStrikesBuff", 25 },
            { "DespairPhantomMiserableStrikesFeature", 25 },
            { "DespairPhantomMiserableStrikesSpiritualistFeature", 25 },
            { "DistortionBuff", 26 },
            { "DualBondSpiritualistFeature", 27 },
            { "EctoplasmicSwarmAbility", 28 },
            { "EctoplasmicSwarmBuff", 28 },
            { "EctoplasmicSwarmRemoveAbility", 29 },
            { "EndureTormentPhantomFeature", 30 },
            { "EnergyBlastAbility", 31 },
            { "EnergyRayAbility", 32 },
            { "EnergyShieldAbility", 33 },
            { "EnergyShieldBuff", 33 },
            { "EthericTetherBuff", 34 },
            { "Exciter", 35 },
            { "ExciterSharedConsciousnessFeature", 36 },
            { "ExtraPhantomSkillFeature", 37 },
            { "FearPhantomFrightfulAttackBuff", 38 },
            { "FearPhantomFrightfulAttackToggleAbility", 38 },
            { "FearPhantomHorrifyingStrikeExciterFeature", 39 },
            { "FearPhantomHorrifyingStrikeFeature", 39 },
            { "FleshMendAbility", 40 },
            { "FleshRotAbility", 41 },
            { "FusedConsciousnessFeature", 42 },
            { "GlobeOfNegationAbility", 43 },
            { "GlobeOfNegationBuff", 43 },
            { "GloriousPresenceBuff", 44 },
            { "GreaterRaptureFeature", 45 },
            { "GuardianAuraAbility", 46 },
            { "GuardianAuraBuff", 46 },
            { "HagDeathCurse16Feature", 47 },
            { "HagDeathCurse7Feature", 48 },
            { "HagFusedConsciousnessFeature", 49 },
            { "HagPhantomFeature", 50 },
            { "HagSharedConsciousnessBuff", 51 },
            { "HagSharedConsciousnessFeature", 51 },
            { "HagSpellcastingFeature", 52 },
            { "HatredPhantomHatedTargetAbility", 53 },
            { "HatredPhantomHatedTargetBuff", 53 },
            { "HatredPhantomHatefulAuraEffectBuff", 54 },
            { "HatredPhantomSharedHatredBuff", 55 },
            { "HatredPhantomSharedHatredFeature", 55 },
            { "HatredPhantomSneakAttackFeature", 56 },
            { "HeroicSplendorAbility", 57 },
            { "HeroicSplendorBuff", 57 },
            { "InAccordanceWithProphecyAbility", 58 },
            { "InAccordanceWithProphecyBuff", 59 },
            { "InspiredAssaultAbility", 60 },
            { "InspiredAssaultBuff", 60 },
            { "IntenseFocusBuff", 61 },
            { "InvestFocusAbility", 62 },
            { "KindnessPhantomBaseFeature", 63 },
            { "KindnessPhantomEthericHealingFeature", 64 },
            { "KindnessPhantomExceptionalAid", 65 },
            { "KindnessPhantomExceptionalAidBuff", 65 },
            { "KindnessPhantomExpandedAid", 66 },
            { "KindnessPhantomOpeningStrikeAbility", 67 },
            { "KindnessPhantomOpeningStrikeAllyAbility", 67 },
            { "KindnessPhantomOpeningStrikeAllyBuff", 67 },
            { "KindnessPhantomOpeningStrikeBuff", 68 },
            { "LegacyWeaponEnchancement2Feature", 69 },
            { "LegacyWeaponEnchancement3Feature", 70 },
            { "LegacyWeaponEnchancement4Feature", 71 },
            { "LegacyWeaponEnchancement5Feature", 72 },
            { "LegacyWeaponEnchancementFeature", 73 },
            { "LegacyWeaponEnchantmentAbility", 73 },
            { "LegacyWeaponSwitchBuff", 73 },
            { "LifeDrainAbility", 74 },
            { "LightMatrixAbility", 75 },
            { "LockFocusAbility", 76 },
            { "LockedFocusBuff", 77 },
            { "MagesParaphernaliaFocusBuff", 78 },
            { "MagicItemSkillFeature", 79 },
            { "ManifestSpiritAbility", 80 },
            { "MentalFocusResource", 81 },
            { "MetamagicMasterFeature", 82 },
            { "MindBarrierAbility", 83 },
            { "MindBarrierBuff", 83 },
            { "MindFearAbility", 84 },
            { "MythmakerMarshalEffectBuff", 85 },
            { "MythmakerTricksterSneakAttackBuff", 86 },
            { "NecromanticBondDCBonusFeature", 87 },
            { "NecromanticBondFeature", 88 },
            { "NecromanticBondMasteryFeature", 89 },
            { "NecromanticFocusBuff", 90 },
            { "NecromanticServantBloodyTemplateBuff", 91 },
            { "OccultistSpellCasting", 92 },
            { "OnmyojiSpellcastingFeature", 93 },
            { "OverwhelmingExcitementBuff", 94 },
            { "OverwhelmingExcitementStrConEffectBuff", 94 },
            { "PainWaveAbility", 95 },
            { "PanopticHarmonyBuff", 96 },
            { "PanopticHarmonyFeature", 97 },
            { "PanopticHarmonyPreBuff", 96 },
            { "PerfectPassionFeature", 98 },
            { "PerformersAccoutrementsFocusBuff", 99 },
            { "PhantomDR15Feature", 100 },
            { "PhantomDR5SlashingFeature", 101 },
            { "PhantomDRMagicFeature", 102 },
            { "PhantomMagicAttacksFeature", 103 },
            { "PhantomSlamDamage", 104 },
            { "PhantomSlamDamageLarge", 105 },
            { "PhantomUnsummonedBuff", 106 },
            { "PhilosophersTouchBuff", 107 },
            { "PhilosophersTouchSingleAbility", 107 },
            { "PhysicalEnhancementBuff", 108 },
            { "PlanarSchoolarFeature", 109 },
            { "QuicknessBuff", 110 },
            { "RadianceAbility", 111 },
            { "RadianceBuff", 111 },
            { "RadianceEffectBuff", 112 },
            { "RaptureCastingBuff", 113 },
            { "RaptureCastingToggleAbility", 113 },
            { "ReliquarianSpellcastingFeature", 114 },
            { "RepowerConstructAbility", 115 },
            { "ResetFocusAbility", 116 },
            { "RestoratingTouchAbility", 117 },
            { "SaintsHolyRegaliaFocusBuff", 118 },
            { "ShadowBeasts", 119 },
            { "SharedConsciousnessBuff", 36 },
            { "SharedConsciousnessFeature", 36 },
            { "SilkswornArcana", 120 },
            { "SilkswornEloquenceFeature", 121 },
            { "SilkswornSpellcastingFeature", 122 },
            { "SoulboundPuppetAbility", 123 },
            { "SpellPowerFeature", 124 },
            { "SpellScourgeAuraEffectBuff", 125 },
            { "SpellScourgePhantomAttackBuff", 126 },
            { "SpiritShroudAbility", 127 },
            { "SpiritUnsummonAbility", 128 },
            { "SpiritualBondBuff", 129 },
            { "SpiritualBondToggleAbility", 129 },
            { "SpiritualInferenceShiledAcFavoredClassBonusFeature", 130 },
            { "SpiritualistCharismaSpellcasting", 131 },
            { "SpiritualistEthericTetherAbility", 34 },
            { "SpiritualistEthericTetherFeature", 34 },
            { "SpiritualistSpellCasting", 132 },
            { "SuddenInsightAbility", 133 },
            { "SuddenInsightBuff", 134 },
            { "TerrorAbility", 135 },
            { "ThirdEyeBuff", 136 },
            { "TrappingOfTheWarriorFocusBuff", 137 },
            { "WallOfPowerAbility", 138 },
            { "WardingTalismanBuff", 139 },
            { "ZealPhantomBaseFeature", 140 },
            { "ZealPhantomDeterminationAuraEffectBuff", 141 },
            { "ZealPhantomExciterRuthlessCombatantFeature", 142 },
            { "ZealPhantomRuthlessCombatantFeature", 142 },
            // COTW-0085 tokens (the port deliberately renamed every blueprint).
            { "Knacks", 220 },
            { "Proficiencies", 217 },
            { "HatredPhantomBase", 211 },
            { "FearPhantomBase", 212 },
            { "ZealZealsResolve", 213 },
            { "SpiritualInference", 215 },
            { "SpiritualInferencePet", 215 },
            { "SpiritualInferenceGrant", 215 },
            { "GreaterSpiritualInference", 216 },
            { "GreaterSpiritualInferencePet", 216 },
            { "AngerFuriousWailFeature", 218 },
            { "PotentPhantom", 221 },
            { "KindnessAidAnother", 219 },
            { "KindnessAidAttack", 219 },
            { "KindnessAidDefense", 219 },
        };

        private static readonly Dictionary<string, int> NameIndex = new Dictionary<string, int>
        {
            { "Aegis", 1 },
            { "Anger Phantom Slam Damage", 105 },
            { "Armor Bonus", 143 },
            { "Aura of Despair", 22 },
            { "Aura of Fury", 2 },
            { "Battle Host Proficiencies", 144 },
            { "Bedeveling Aura", 6 },
            { "Benevolent", 63 },
            { "Binding Pattern", 7 },
            { "Bloody Skeleton", 91 },
            { "Bonded Manifestation", 9 },
            { "Bonded Manifestation Attack II", 10 },
            { "Bonded Manifestation Shield AC Bonus", 11 },
            { "Bonus Feats", 145 },
            { "Casting Focus", 12 },
            { "Cloud Mind", 13 },
            { "Color Beam", 146 },
            { "Combined Powers", 15 },
            { "Conductor", 17 },
            { "Conductor Mastery", 18 },
            { "Confine Phantom", 128 },
            { "Counterstrike", 19 },
            { "Damage Reduction I", 101 },
            { "Damage Reduction II", 102 },
            { "Damage Reduction III", 100 },
            { "Danger Sight", 20 },
            { "Death Curse", 48 },
            { "Death Curse II", 47 },
            { "Despairing Shout", 147 },
            { "Determination Aura", 141 },
            { "Distortion", 26 },
            { "Divine Focus", 148 },
            { "Divine Spellcasting", 93 },
            { "Dual Bond", 27 },
            { "Ectoplasmic Swarm", 28 },
            { "Emotional Spellcasting", 131 },
            { "Endure Torment", 30 },
            { "Energy Shield", 33 },
            { "Etheric Healing", 64 },
            { "Etheric Tether", 34 },
            { "Exceptional Aid", 65 },
            { "Expanded Aid", 66 },
            { "Extra Implement", 149 },
            { "Ferocious Mien", 4 },
            { "Flesh Mend", 40 },
            { "Flesh Rot", 41 },
            { "Font of Healing", 118 },
            { "Frightful Attack", 38 },
            { "Fused Consciousness", 49 },
            { "Globe of Negation", 43 },
            { "Glorious Presence", 44 },
            { "Greater Rapture", 45 },
            { "Guardian Aura", 46 },
            { "Hag Phantom", 50 },
            { "Hag Spellcasting", 52 },
            { "Haste", 150 },
            { "Hated Target", 53 },
            { "Hateful Aura", 54 },
            { "Horrifying Strike", 39 },
            { "In Accordance with the Prophecy", 59 },
            { "Inescapable Despair", 24 },
            { "Inspire", 85 },
            { "Inspired Assault", 60 },
            { "Intense Focus", 61 },
            { "Legacy Weapon", 73 },
            { "Legacy Weapon +2", 69 },
            { "Legacy Weapon +3", 70 },
            { "Legacy Weapon +4", 71 },
            { "Legacy Weapon +5", 72 },
            { "Life Drain", 74 },
            { "Light Matrix: Release", 151 },
            { "Lock Invested Mental Focus", 76 },
            { "Magic Attacks", 103 },
            { "Magic Item Skill", 79 },
            { "Manifest Phantom", 80 },
            { "Martial Skill", 137 },
            { "Masterful Faith", 152 },
            { "Mental Focus", 81 },
            { "Mental Focus Invested", 77 },
            { "Metamagic Master", 82 },
            { "Mind Barrier", 83 },
            { "Mind Eye", 153 },
            { "Mind Fear", 84 },
            { "Mind Over Gravity", 154 },
            { "Miserable Strikes", 25 },
            { "Necromantic Bond", 88 },
            { "Necromantic Bond Mastery", 89 },
            { "Necromantic Focus", 90 },
            { "Obey", 155 },
            { "Occultist Proficiencies", 156 },
            { "Occultist Spellcasting", 92 },
            { "Opening Strike", 67 },
            { "Opening Strike Target", 68 },
            { "Overwhelming Excitement", 94 },
            { "Pain Wave", 95 },
            { "Panoptic Harmony", 97 },
            { "Perfect Passion", 98 },
            { "Phantom Call", 157 },
            { "Phantom Confined", 106 },
            { "Phantom Prowess", 158 },
            { "Phantom Recall", 159 },
            { "Planar Scholar", 109 },
            { "Power from Despair", 23 },
            { "Powerful Strikes", 5 },
            { "Psychic Fog", 160 },
            { "Psychic Magic", 132 },
            { "Puppet Master", 161 },
            { "Purge Corruption", 162 },
            { "Quickness", 110 },
            { "Radiance", 111 },
            { "Radiance Effect", 112 },
            { "Rapture (Strength and Constitution)", 163 },
            { "Rapture Casting", 113 },
            { "Rapturous Rage", 164 },
            { "Reliquarian Spellcasting", 114 },
            { "Repower Construct", 115 },
            { "Reset Invested Mental Focus", 116 },
            { "Restorating Touch", 117 },
            { "Ruthless Combatant", 142 },
            { "Sacred Implements", 165 },
            { "Scholarly Knowledge", 78 },
            { "Shadow Beasts", 119 },
            { "Shared Consciousness", 51 },
            { "Shared Hatred", 55 },
            { "Shelter Allies", 166 },
            { "Silksworn Arcana", 120 },
            { "Silksworn Eloquence", 121 },
            { "Silksworn Proficiencies", 167 },
            { "Silksworn Spellcasting", 122 },
            { "Size Alteration", 168 },
            { "Slam Damage", 104 },
            { "Sneak Attack", 56 },
            { "Spell Power", 124 },
            { "Spell Power (+{2 + i})", 169 },
            { "Spell Scourge", 126 },
            { "Spell Scourge Concentration Penalty", 125 },
            { "Spirit Shroud", 127 },
            { "Spiritual Bond", 129 },
            { "Spiritual Inference Shield AC Bonus", 130 },
            { "Strength Focus", 3 },
            { "Sudden Insight", 133 },
            { "Sudden Speed", 170 },
            { "Tendrils Attack", 8 },
            { "Terror", 135 },
            { "Third Eye", 136 },
            { "Tracking", 140 },
            { "Trickster Sneak Attack", 86 },
            { "Trickster's Edge", 171 },
            { "Trickster's Skill", 99 },
            { "Unraveling", 172 },
            { "Unseen", 173 },
            { "Warding Talisman", 139 },
            // Implement-choice options (see the appended Records above). Matched
            // by display name because the builder token is a dynamic slot-N key.
            { "Abjuration Implement", 174 },
            { "Conjuration Implement", 175 },
            { "Divination Implement", 176 },
            { "Enchantment Implement", 177 },
            { "Evocation Implement", 178 },
            { "Illusion Implement", 179 },
            { "Necromancy Implement", 180 },
            { "Transmutation Implement", 181 },
            { "Abjuration Extra Spells", 182 },
            { "Conjuration Extra Spells", 183 },
            { "Divination Extra Spells", 184 },
            { "Enchantment Extra Spells", 185 },
            { "Evocation Extra Spells", 186 },
            { "Illusion Extra Spells", 187 },
            { "Necromancy Extra Spells", 188 },
            { "Transmutation Extra Spells", 189 },
            { "Trappings of the Warrior", 190 },
            { "Mage's Paraphernalia", 191 },
            { "Saint's Holy Regalia", 192 },
            { "Performer's Accoutrements", 193 },
            // Focus powers / class features with empty port descriptions (see Records 194-209).
            { "Diviner's Fortune", 194 },
            { "Energy Blast", 195 },
            { "Light Matrix", 196 },
            { "Necromantic Servant", 197 },
            { "Side Step", 198 },
            { "Soulbound Puppet", 199 },
            { "Wall of Power", 200 },
            { "Abjuration Implement Mastery", 201 },
            { "Conjuration Implement Mastery", 202 },
            { "Divination Implement Mastery", 203 },
            { "Enchantment Implement Mastery", 204 },
            { "Evocation Implement Mastery", 205 },
            { "Illusion Implement Mastery", 206 },
            { "Necromancy Implement Mastery", 207 },
            { "Transmutation Implement Mastery", 208 },
            { "Knacks", 209 },
            { "Implement Spells", 210 },
            // Player-facing pools/features that had no name mapping. Text is
            // reused from the CotW original entries above.
            { "Philosopher's Touch", 107 },
            { "PhilosophersTouchPower", 107 },
            { "Aegis Properties", 1 },
            { "Aegis Spell Storage", 1 },
            { "Spell Storing", 1 },
            { "Legacy Weapon Properties", 73 },
            { "Weapon Finesse", 211 },
            { "Stealthy", 212 },
            { "Zeal's Resolve", 213 },
            { "Zeal’s Resolve", 214 },
            { "Spiritual Inference", 215 },
            { "Greater Spiritual Inference", 216 },
            { "Spiritualist Proficiencies", 217 },
            { "Furious Wail", 218 },
            { "Aid Another", 219 },
            { "Potent Phantom", 221 },
        };

        private sealed class FxSpec
        {
            internal string Prefab;
            internal AbilitySpawnFxAnchor Anchor;
        }

        private static readonly Dictionary<string, FxSpec> Fx = new Dictionary<string, FxSpec>
        {
            { "CloudMindAbility", new FxSpec { Prefab = "28b3cd92c1fdc194d9ee1e378c23be6b", Anchor = AbilitySpawnFxAnchor.SelectedTarget } },
            { "DangerSightAbility", new FxSpec { Prefab = "c388856d0e8855f429a83ccba67944ba", Anchor = AbilitySpawnFxAnchor.SelectedTarget } },
            { "EnergyShieldAbility", new FxSpec { Prefab = "8475ed069cfb5ed4daedd2945d9d7555", Anchor = AbilitySpawnFxAnchor.SelectedTarget } },
            { "FleshMendAbility", new FxSpec { Prefab = "224fb8fd952ec4d45b6d3436a77663d9", Anchor = AbilitySpawnFxAnchor.SelectedTarget } },
            { "FleshRotAbility", new FxSpec { Prefab = "9a38d742801be084d89bd34318c600e8", Anchor = AbilitySpawnFxAnchor.SelectedTarget } },
            { "GlobeOfNegationAbility", new FxSpec { Prefab = "8475ed069cfb5ed4daedd2945d9d7555", Anchor = AbilitySpawnFxAnchor.SelectedTarget } },
            { "PainWaveAbility", new FxSpec { Prefab = "872f843a900d8f442896e5fdae6d44d1", Anchor = AbilitySpawnFxAnchor.ClickedTarget } },
            { "PhilosophersTouchAbility", new FxSpec { Prefab = "352469f228a3b1f4cb269c7ab0409b8e", Anchor = AbilitySpawnFxAnchor.SelectedTarget } },
            { "SpiritShroudAbility", new FxSpec { Prefab = "e93261ee4c3ea474e923f6a645a3384f", Anchor = AbilitySpawnFxAnchor.SelectedTarget } },
            { "TerrorAbility", new FxSpec { Prefab = "49a8069c238b1a8429f2123654d4f45b", Anchor = AbilitySpawnFxAnchor.SelectedTarget } },
        };

        // CotW's Common.createToggleAreaEffect puts the tone passed as
        // prefab_link_area on BlueprintAbilityAreaEffect.Fx, not on the toggle.
        private static readonly Dictionary<string, string> AreaFx = new Dictionary<string, string>
        {
            { "AngerAuraOfFuryArea", "b3acbaa70e97c3649992e8f1e4bfe8dd" },
            { "InternalizedAngerAuraOfFuryArea", "b3acbaa70e97c3649992e8f1e4bfe8dd" },
            { "DespairAuraOfDespairArea", "b3acbaa70e97c3649992e8f1e4bfe8dd" },
            { "InternalizedDespairAuraOfDespairArea", "b3acbaa70e97c3649992e8f1e4bfe8dd" },
            { "FearIncreaseFearArea", "8a80d991f3d68e84293e098a6faa7620" },
            { "InternalizedFearIncreaseFearArea", "8a80d991f3d68e84293e098a6faa7620" },
            { "HatredHatefulAuraArea", "8a80d991f3d68e84293e098a6faa7620" },
            { "InternalizedHatredHatefulAuraArea", "8a80d991f3d68e84293e098a6faa7620" },
            { "ZealDeterminationAuraArea", "63f322580ec0e7c4c96fc62ecabad40f" },
            { "InternalizedZealDeterminationAuraArea", "63f322580ec0e7c4c96fc62ecabad40f" },
            { "KindnessMercifulAuraArea", "63f322580ec0e7c4c96fc62ecabad40f" },
            { "InternalizedKindnessMercifulAuraArea", "63f322580ec0e7c4c96fc62ecabad40f" },
        };

        // CotW attached these as BlueprintBuff.FxOnStart, not as AbilitySpawnFx.
        private static readonly Dictionary<string, string> BuffFx = new Dictionary<string, string>
        {
            { "BondedManifestationEffect", "e9a8af06810719e4d9885c10c827b131" },
            { "BondedManifestationIncorporealEffect", "e9a8af06810719e4d9885c10c827b131" },
            { "HatredHatedTargetEffect", "8de64fbe047abc243a9b4715f643739f" },
        };

        // BlueprintAbilityAreaEffect is not a BlueprintUnitFact, so the normal
        // Apply() hook never sees it; FactoryShim.Add calls this separately.
        internal static void ApplyAreaFx(BlueprintScriptableObject bp, string token)
        {
            var area = bp as BlueprintAbilityAreaEffect;
            if (area == null) return;
            string areaFx;
            if (!AreaFx.TryGetValue(token, out areaFx) || !string.IsNullOrEmpty(area.Fx?.AssetId)) return;
            area.Fx = new PrefabLink { AssetId = areaFx };
        }

        internal static Entry Lookup(string token, string displayName)
        {
            int index;
            if (!string.IsNullOrEmpty(token) && TokenIndex.TryGetValue(token, out index)) return Records[index];
            if (!string.IsNullOrEmpty(displayName) && NameIndex.TryGetValue(displayName, out index)) return Records[index];
            return null;
        }

        // CotW text wins over the port's own summary, but an empty field never
        // erases a label the builder already supplied.
        internal static string NameOf(Entry entry, string fallback) =>
            entry != null && !string.IsNullOrEmpty(entry.Name) ? entry.Name : fallback;

        internal static string DescriptionOf(Entry entry, string fallback) =>
            entry != null && !string.IsNullOrEmpty(entry.Description) ? entry.Description : fallback;

        // CotW art wins over the placeholder icon the builder copied from a
        // donor spell; an entry without art leaves the blueprint untouched.
        internal static void ApplyIcon(BlueprintUnitFact fact, string token, string displayName)
            => ApplyIconSpec(fact, Lookup(token, displayName)?.Icon);

        // Used for assets whose donor is chosen by the builder (an emotion's
        // spell-like ability, a progression's emotion art) rather than by a
        // static record.
        internal static void ApplyIconSpec(BlueprintUnitFact fact, string spec)
        {
            if (fact == null || string.IsNullOrEmpty(spec)) return;
            try
            {
                if (spec.StartsWith("png:", StringComparison.Ordinal))
                {
                    Set(fact, "m_Icon", PsychicOriginalIcons.Load(spec.Substring(4)));
                    return;
                }
                if (spec.StartsWith("guid:", StringComparison.Ordinal) && Cache != null)
                {
                    var donor = Cache.Load(BlueprintGuid.Parse(spec.Substring(5))) as BlueprintUnitFact;
                    var sprite = donor == null ? null : Get(donor, "m_Icon");
                    if (sprite != null) Set(fact, "m_Icon", sprite);
                }
            }
            catch (Exception) { }
        }

        // CotW gives these powers an explicit cast visual; the port had none.
        internal static void ApplyFx(BlueprintAbility ability, string token)
        {
            if (ability == null || string.IsNullOrEmpty(token)) return;
            FxSpec spec;
            if (!Fx.TryGetValue(token, out spec)) return;
            foreach (var component in ability.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                if (component is AbilitySpawnFx) return;
            ability.ComponentsArray = (ability.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                .Concat(new BlueprintComponent[] {
                    new AbilitySpawnFx {
                        name = "CotW0099Visual" + token,
                        PrefabLink = new PrefabLink { AssetId = spec.Prefab },
                        Time = AbilitySpawnFxTime.OnApplyEffect,
                        Anchor = spec.Anchor,
                        PositionAnchor = AbilitySpawnFxAnchor.None,
                        OrientationAnchor = AbilitySpawnFxAnchor.None
                    }
                }).ToArray();
        }

        // Single entry point used by both the Occultist and Spiritualist
        // builders: rewrite the name/description through the caller's own
        // localization writer, then fill art and visuals.
        internal static void Apply(BlueprintScriptableObject blueprint, string token, string displayName, string description,
            Func<string, string, string, LocalizedString> text, Func<string, string, string, LocalizedString> fallbackText)
        {
            if (blueprint == null) return;
            var entry = Lookup(token, displayName);
            var fact = blueprint as BlueprintUnitFact;
            if (fact != null)
            {
                var shownName = NameOf(entry, displayName);
                var shownDescription = DescriptionOf(entry, description);
                var nameText = text != null ? text(blueprint.name, "name", shownName)
                                        : fallbackText(blueprint.name, "name", shownName);
                var descriptionText = text != null ? text(blueprint.name, "description", shownDescription)
                                               : fallbackText(blueprint.name, "description", shownDescription);
                Set(fact, "m_DisplayName", nameText);
                Set(fact, "m_Description", descriptionText);
                ApplyIcon(fact, token, displayName);
            }
            var ability = blueprint as BlueprintAbility;
            if (ability != null) ApplyFx(ability, token);
            var buff = blueprint as BlueprintBuff;
            if (buff != null)
            {
                string prefab;
                if (BuffFx.TryGetValue(token, out prefab) && string.IsNullOrEmpty(buff.FxOnStart?.AssetId))
                    buff.FxOnStart = new PrefabLink { AssetId = prefab };
            }
        }
    }
}
