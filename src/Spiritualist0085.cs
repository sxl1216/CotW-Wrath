// COTW-0085 Spiritualist base class. Contract C-0085-20261115-r1.
// Wisdom spontaneous psychic casting (circles 0-6), one phantom per master
// through the native AddPet chain, six original emotional focuses and the
// full master progression. Private identities only; native shared roots are
// read, never overwritten. Variant archetypes (COTW-0086..0091) stay out.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.JsonSystem;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Localization;
using Kingmaker.RuleSystem;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.Utility;
using static CallOfTheWild.Wrath.Prototype.PsychicAssets;

namespace CallOfTheWild.Wrath.Prototype
{
    internal static class Spiritualist0085Ids
    {
        internal const string Salt = "CotW.Wrath.Spiritualist0085.v1/";
        internal const string AssetPrefix = "CotWWrathSpiritualist0085";

        internal static BlueprintGuid Id(string token)
        {
            using (var md5 = System.Security.Cryptography.MD5.Create())
                return BlueprintGuid.Parse(string.Concat(md5.ComputeHash(
                    System.Text.Encoding.UTF8.GetBytes(Salt + token)).Select(b => b.ToString("x2"))));
        }

        // Native donors audited in A-spiritualist-assets.json (Wrath 2.7.0x).
        internal const string InquisitorClassId = "f1a70d9e1b0b41e49874e1fa9052a1ce";
        internal const string InquisitorBookId = "57fab75111f377248810ece84193a5a5";
        internal const string FighterClassId = "48ac8db94d5de7645906c7d0ad3bcfbd";
        internal const string DruidClassId = "610d836f3a3a9ed42a4349b62f002e96";
        internal const string AnimalClassId = "4cd1757a0eea7694ba5c933729a53920";
        internal const string SavesHighId = "ff4662bde9e75f145853417313842751";
        internal const string SavesLowId = "dc0c7c1aba755c54f96c089cdf7d14a3";
        internal const string SpectreUnitId = "2f91d7337b60e3b4b9b137198a8c8745";
        internal const string SmilodonUnitId = "8a6986e17799d7d4b90f0c158b31c5b9";
        internal const string GhostFxId = "20f79fea035330b479fc899fa201d232";
        internal const string NaturalArmor2Id = "45a52ce762f637f4c80cc741c91f58b7";
        internal const string SlamWeaponId = "767e6932882a99c4b8ca95c88d823137";
        internal const string SlamTypeId = "f18cbcb39a1b35643a8d129b1ec4e716";
        internal const string CharacterBrainId = "cf986dd7ba9d4ec46ad8a3a0406d02ae";
        internal const string NeutralsFactionId = "d8de50cc80eb4dc409a983991e0b77ad";
        internal const string RayCalculateId = "d3e6275cfa6e7a04b9213b7b292a011c";
        internal const string TouchCalculateId = "62ef1cdb90f1d654d996556669caf7fa";
        internal const string DevotionId = "226f939b7dfd47b4697ec52f79799012";
        internal const string NaturalArmorGrowthId = "0d20d88abb7c33a47902bd99019f2ed1";
        internal const string SkillFocusSelectionId = "c9629ef9eebb88b479b2fbc5e836656a";
        internal const string PowerAttackId = "9972f33f977fc724c838e59641b2fca5";
        internal const string IntimidatingProwessId = "d76497bfc48516e45a0831628f767a0f";
        internal const string WeaponFinesseId = "90e54424d682d104ab36436bd527af09";
        internal const string StealthyId = "c7e1d5ef809325943af97f093e149c4f";
        internal const string DiehardId = "86669ce8759f9d7478565db69b8c19ad";
        internal const string SneakAttackId = "9b9eac6709e1c084cb18c3a366e0ec87";
        internal const string ImprovedUnarmedId = "7812ad3672a4b9a4fb894ea402095167";
        internal const string DetectMagicId = "ee0b69e90bac14446a4cf9a050f87f2e";
        internal const string WeirdSpellId = "870af83be6572594d84d276d7fc583e0";
        internal const string FrightfulAspectSpellId = "e788b02f8d21014488067bdd3ba7b325";
        internal const string SorcererProficienciesId = "25c97697236ccf2479d0c6a4185eae7f";
        internal const string LightArmorProficiencyId = "6d3728d4e9c9898458fe5e9532951132";
        internal const string ScytheProficiencyId = "96c174b0ebca7b246b82d4bc4aac4574";
        internal const string KukriProficiencyId = "a7e822a8507e44b0a981ca55586dfad9";
        internal const string ShakenBuffId = "25ec6cb6ab1845c48a95f9c20b034220";
        internal const string FrightenedBuffId = "f08a7239aa961f34c8301518e71d4cdf";
        internal const string CrushingDespairBuffId = "36897b36a4bd63146b1d8509a17fc5ad";
        internal const string RemoveFearBuffId = "c5c86809a1c834e42a2eb33133e90a28";
        internal const string EnlargePersonBuffId = "4f139d125bb602f48bfaec3d3e1937cb";
        internal const string RageBuffId = "a1ffec0ce7c167a40aaea13dc49b757b";
        internal const string LuckDomainBuffId = "3bc40c9cbf9a0db4b8b43d8eedf2e6ec";
        internal const string WailOfBansheeId = "b24583190f36a8442b212e45226c54fc";
        internal const string CrushingDespairSpellId = "4baf4109145de4345861fe0f2209d903";
        internal const string HasteSpellId = "486eaff58293f6441a5c2759c4872f98";
        internal const string LayOnHandsSelfId = "8d6073201e5395d458b8251386d72df1";
        internal const string LayOnHandsOthersId = "caae1dc6fcf7b37408686971ee27db13";
        internal const string MercySelectionId = "02b187038a8dce545bb34bbfb346428d";
        internal const string DimensionDoorId = "5bdc37e4acfa209408334326076a43bc";
        internal const string OutsiderTypeId = "9054d3988d491d944ac144e27b6bc318";
        internal const string UndeadTypeId = "734a29b693e9ec346ba2951b27987e33";
        internal const string MartialWeaponProficiencyId = "203992ef5b35c864390b4e4a1e200629";
        internal const string ExoticWeaponProficiencySelectionId = "9a01b6815d6c3684cb25f30b8bf20932";
        internal const string StandardClubId = "07863393521453a4da9e98626531eb5f";
        internal const string GhostTouchEnchantmentId = "47857e1a5a3ec1a46adf6491b1423b4f";
        internal const string ViciousEnchantmentId = "a1455a289da208144981e4b1ef92cc56";
        internal const string KeenEnchantmentId = "102a9c8c9b7a75e4fb5844e79deaf4c0";
        internal const string CruelEnchantmentId = "629c383ffb407224398bb71d1bd95d14";
        internal const string HeartseekerEnchantmentId = "e252b26686ab66241afdf33f2adaead6";
        internal const string EnchantmentAnchorDonorId = "6cbb732b9d638724a960d784634dcdcf";
        internal const string MenacingEnchantmentDonorId = "66e9e299c9002ea4bb65b6f300e43770";
        internal const string AnimalGrowthBuffId = "3fca5d38053677044a7ffd9a872d3a0a";
        internal const string BaneUndeadId = "eebb4d3f20b8caa43af1fed8f2773328";
        internal const string BaneOutsiderChaoticId = "234177d5807909f44b8c91ed3c9bf7ac";
        internal const string BaneOutsiderEvilId = "20ba9055c6ae1e44ca270c03feacc53b";
        internal const string BaneOutsiderGoodId = "a876de94b916b7249a77d090cb9be4f3";
        internal const string BaneOutsiderLawfulId = "3a6f564c8ea2d1941a45b19fa16e59f5";
        internal const string BaneOutsiderNeutralId = "4e30e79c500e5af4b86a205cc20436f2";
        internal const string BasicFeatsId = "247a4068296e8be42890143f451b4b45";
        internal const string RootId = "2d77316c72b9ed44f888ceefc2a131f6";
        internal const string ShamanClassId = "145f1d3d360a7ad48bd95d392c81b38e";
        internal const string ShamanHexSelectionId = "4223fe18c75d4d14787af196a04e14e7";
        internal const string WitchFamiliarSelectionId = "29a333b7ccad3214ea3a51943fa0d8e9";
        internal const string WarpriestClassId = "30b5e47d47a0e37438cc5a80c96cfb99";
        internal const string BlessingSelectionId = "6d9dcc2a59210a14891aeedb09d406aa";
        internal const string BlessingResourceId = "d128a6332e4ea7c4a9862b9fdb358cca";
        internal const string AtheismFeatureId = "92c0d2da0a836ce418a267093c09ca54";

        // Reserved by the frozen contract; native enum is 0..4 and the project's
        // Making Friends eidolon uses 604767. This value enters saves.
        internal const PetType PhantomPetType = (PetType)850085;

        internal sealed class EmotionRow
        {
            internal string Name;
            internal StatType[] Skills;
            internal bool Fort, Ref, Will;
            internal int Str, Dex;
            internal bool LargeSlam;          // Anger replaces the slam dice and STR/CHA growth
            internal string BaseTrait;        // level-1 archetype grant token
            internal string[] Features;       // phantom feature tokens at 1/7/12/17
            internal string[] SlaGuids;       // master SLA roots at 5/7/9/16 (native or provider)
            internal string[] SlaProviders;   // non-null entries resolve through the shared catalog
            internal string[] BonusSpellGuids;     // emotion bonus spells at 2/5/8/11/14/17 (circles 1-6)
            internal string[] BonusSpellProviders; // non-null entries resolve through CotW or shared catalog
            internal string Description;
        }

        // A-spiritualist-map.md six emotions; Whimsy stays unwired as original.
        internal static readonly EmotionRow[] Emotions =
        {
            new EmotionRow { Name = "Anger", Skills = new[] { StatType.SkillPersuasion, StatType.SkillLoreNature },
                Fort = true, Ref = false, Will = true, Str = 14, Dex = 12, LargeSlam = true, BaseTrait = "PowerAttack",
                Features = new[] { "PowerfulStrikes", "AuraOfFury", "FerociousMien", "FuriousWail" },
                SlaGuids = new[] { "c60969e7f264e6d4b84a1499fdcf9039", "97b991256e43bb140b263c326f690ce2", "e80a4d6c0efa5774cbd515e3e37095b0", "f09453607e683784c8fca646eec49162" },
                SlaProviders = new string[] { null, null, null, null },
                BonusSpellGuids = new[] { null, "97b991256e43bb140b263c326f690ce2", null, "4a648b57935a59547b7a2ee86fb4f26a", "a34921035f2a6714e9be5ca76c5e34b5", "27203d62eb3d4184c9aced94f22e1806" },
                BonusSpellProviders = new[] { "CotW:BurstOfAdrenaline", null, "CotW:HowlingAgony", null, null, null },
                Description = "此魅影是狂怒不止的灵魂，永远在爆发的边缘酝酿着炽烈怒火。技能：沟通、学识（自然）。高豁免：强韧、意志。奖励专长：猛力攻击（随时共享给唤魂师）。蛮力：力量+2、敏捷-2，随等级提升获得力量加值而非敏捷加值。" },
            new EmotionRow { Name = "Despair", Skills = new[] { StatType.SkillPersuasion, StatType.SkillStealth },
                Fort = true, Ref = false, Will = true, Str = 12, Dex = 14, LargeSlam = false, BaseTrait = "IntimidatingProwess",
                Features = new[] { "PowerFromDespair", "MiserableStrike", "AuraOfDespair", "DespairingShout", "InescapableDespair", "DeathlyTorment" },
                SlaGuids = new[] { "ca577309cedc4f1daf6fe5795fb2619b", "8e4e94698fa142a98cfc44ad05ff8c91", "f492622e473d34747806bdb39356eb89", "4baf4109145de4345861fe0f2209d903" },
                SlaProviders = new string[] { null, "StrickenHeart", null, null },
                BonusSpellGuids = new[] { "ad10bfec6d7ae8b47870e3a545cc8900", "b7731c2b4fa1c9844a092329177be4c3", "8eead52509987034ea9025d60cc05985", "4baf4109145de4345861fe0f2209d903", null, "3167d30dd3c622c46b0c0cb242061642" },
                BonusSpellProviders = new[] { null, null, null, null, "CotW:Suffocation", null },
                Description = "此魅影是灾厄的先兆与希望的背叛者。技能：沟通、隐匿。高豁免：强韧、意志。奖励专长：威逼（随时共享给唤魂师）。" },
            new EmotionRow { Name = "Hatred", Skills = new[] { StatType.SkillMobility, StatType.SkillPerception },
                Fort = true, Ref = true, Will = false, Str = 12, Dex = 14, LargeSlam = false, BaseTrait = "WeaponFinesse",
                Features = new[] { "PowerFromHate", "HatedTarget", "HatefulAura", "SneakAttack", "SharedHatred", "ActualizedHate" },
                SlaGuids = new[] { "fbdd8c455ac4cde4a9a3e18c84af9485", "e023af1af9c147549a8e7bd246967861", "989ab5c44240907489aba0a8568d0603", "f34fb78eaaec141469079af124bcfa0f" },
                SlaProviders = new string[] { null, "InflictPainAbility", null, null },
                BonusSpellGuids = new[] { "fbdd8c455ac4cde4a9a3e18c84af9485", null, "989ab5c44240907489aba0a8568d0603", null, null, "474ed0aa656cc38499cc9a073d113716" },
                BonusSpellProviders = new[] { null, "InflictPainAbility", null, "CotW:DebilitatingPortent", "InflictPainMassAbility", null },
                Description = "此魅影对所有其鄙视之物怀有沸腾的轻蔑与彻底的厌恶。技能：灵巧、察觉。高豁免：强韧、反射。奖励专长：武器娴熟（随时共享给唤魂师）。" },
            new EmotionRow { Name = "Fear", Skills = new[] { StatType.SkillPersuasion, StatType.SkillStealth },
                Fort = false, Ref = true, Will = true, Str = 12, Dex = 14, LargeSlam = false, BaseTrait = "Stealthy",
                Features = new[] { "HorrorGhost", "HorrifyingStrike", "IncreaseFear", "FrightfulAttack", "ShelterAllies", "MortalTerror" },
                SlaGuids = new[] { "8bc64d869456b004b9db255cdd1ea734", "d81f20775f4ef87375ec494a98955282", "8a28a811ca5d20d49a863e832c31cce1", "6717dbaef00c0eb4897a1c908a75dfe5" },
                SlaProviders = new string[] { null, "CotW:SavageMaw", null, null },
                BonusSpellGuids = new[] { "bd81a3931aa285a4f9844585b5d97e51", "08cb5f4c3b2695e44971bf5c45205df0", "d2aeac47450c76347aebbc02e4f463e0", "6717dbaef00c0eb4897a1c908a75dfe5", "eabf94e4edc6e714cabd96aa69f8b207", "e788b02f8d21014488067bdd3ba7b325" },
                BonusSpellProviders = new string[] { null, null, null, null, null, null },
                Description = "此魅影栖息于一切令理性溃散的原始恐惧之中。技能：沟通、隐匿。高豁免：反射、意志。奖励专长：藏踪匿迹（随时共享给唤魂师）。" },
            new EmotionRow { Name = "Zeal", Skills = new[] { StatType.SkillMobility, StatType.SkillLoreNature },
                Fort = true, Ref = true, Will = false, Str = 12, Dex = 14, LargeSlam = false, BaseTrait = "Diehard",
                Features = new[] { "ZealousJudgment", "RuthlessCombatant", "DeterminationAura", "Haste", "ZealsResolve", "PerfectGuardian" },
                SlaGuids = new[] { "90e59f4a4ada87243b7b3535a06d0638", "f9ce1e9088de0d502a98bcce636b0615", "9d5d2d3ffdd73c648af3eb3e585b1113", "0087fc2d64b6095478bc7b8d7d512caf" },
                SlaProviders = new string[] { null, "CotW:ForceSword", null, null },
                BonusSpellGuids = new[] { "ef768022b0785eb43a18969903c537c4", "7a5b5bf845779a941a67251539545762", "5ab0d42fb68c9e34abae4921822b9d63", "0087fc2d64b6095478bc7b8d7d512caf", "7792da00c85b9e042a0fdfc2b66ec9a8", "e15e5e7045fda2244b98c8f010adfe31" },
                BonusSpellProviders = new string[] { null, null, null, null, null, null },
                Description = "此魅影怀着坚定的意志与狂热的信念而战。技能：灵巧、学识（自然）。高豁免：强韧、反射。奖励专长：顽强（随时共享给唤魂师）。" },
            new EmotionRow { Name = "Kindness", Skills = new[] { StatType.SkillPersuasion, StatType.SkillLoreReligion },
                Fort = true, Ref = false, Will = true, Str = 12, Dex = 14, LargeSlam = false, BaseTrait = "HelpfulAid",
                Features = new[] { "Benevolent", "EthericHealing", "MercifulAura", "ExpandedAid", "ExceptionalAid", "SelflessSanctuary" },
                SlaGuids = new[] { "90e59f4a4ada87243b7b3535a06d0638", "03a9630394d10164a9410882d31572f0", "5ab0d42fb68c9e34abae4921822b9d63", "a5e23522eda32dc45801e32c05dc9f96" },
                SlaProviders = new string[] { null, null, null, null },
                BonusSpellGuids = new[] { "5590652e1c2225c4ca30c4a699ab3649", "c36c1d11771b0584f8e100b92ee5475b", "a5e23522eda32dc45801e32c05dc9f96", "41c9016596fe1de4faf67425ed691203", "d5847cad0b0e54c4d82d6c59a3cda6b0", "5da172c4c89f9eb4cbb614f3a67357d3" },
                BonusSpellProviders = new string[] { null, null, null, null, null, null },
                Description = "此魅影以守护与治愈为天职。技能：沟通、学识（宗教）。高豁免：强韧、意志。奖励专长：协力援护（随时共享给唤魂师）。" },
        };

        internal sealed class SpellRow
        {
            internal int Circle;
            internal string Guid;          // native Wrath root
            internal string CotwToken;     // this repository's published root
            internal string Provider;      // shared catalog provider entry name
            internal string Label;
            internal SpellRow(int circle, string label, string guid = null, string cotwToken = null, string provider = null)
            { Circle = circle; Label = label; Guid = guid; CotwToken = cotwToken; Provider = provider; }
        }

        // 137 source rows, circles 0-6 = 6/17/24/28/22/24/16. Source circles are
        // preserved. DLC spell roots retain their own availability conditions.
        internal static readonly SpellRow[] SpellList =
        {
            new SpellRow(0, "Daze", "55f14bc84d7c85446b07a1b5dd6b2b4c"),
            new SpellRow(0, "Guidance", "c3a8f31778c3980498d8f00c980be5f5"),
            new SpellRow(0, "Light", "95f206566c5261c42aa5b3e7e0d1e36c"),
            new SpellRow(0, "Resistance", "7bc8e27cba24f0e43ae64ed201ad5785"),
            new SpellRow(0, "Touch of Fatigue", "5bf3315ce1ed4d94e8805706820ef64d"),
            new SpellRow(0, "Virtue", "d3a852385ba4cd740992d1970170301a"),
            new SpellRow(1, "Burst of Adrenaline", cotwToken: "BurstOfAdrenaline"),
            new SpellRow(1, "Burst of Insight", cotwToken: "BurstOfInsight"),
            new SpellRow(1, "Cause Fear", "bd81a3931aa285a4f9844585b5d97e51"),
            new SpellRow(1, "Chill Touch", provider: "ChillTouch"),
            new SpellRow(1, "Cure Light Wounds", "5590652e1c2225c4ca30c4a699ab3649"),
            new SpellRow(1, "Doom", "fbdd8c455ac4cde4a9a3e18c84af9485"),
            new SpellRow(1, "Expeditious Retreat", "4f8181e7a7f1d904fbaea64220e83379"),
            new SpellRow(1, "Inflict Light Wounds", "e5af3674bb241f14b9a9f6b0c7dc3d27"),
            new SpellRow(1, "Mage Armor", "9e1ad5d6f87d19e4d8883d63a6e35568"),
            new SpellRow(1, "Magic Fang", "403cf599412299a4f9d5d925c7b9fb33"),
            new SpellRow(1, "Obscuring Mist", cotwToken: "ObscuringMist"),
            new SpellRow(1, "Protection from Alignment", "433b1faf4d02cc34abb0ade5ceda47c4"),
            new SpellRow(1, "Remove Fear", "55a037e514c0ee14a8e3ed14b47061de"),
            new SpellRow(1, "Sanctuary", cotwToken: "Sanctuary"),
            new SpellRow(1, "Shield", "ef768022b0785eb43a18969903c537c4"),
            new SpellRow(1, "Summon Monster I", "8fd74eddd9b6c224693d9ab241f25e84"),
            new SpellRow(1, "Touch of Gracelessness", "ad10bfec6d7ae8b47870e3a545cc8900"),
            new SpellRow(2, "Aid", "03a9630394d10164a9410882d31572f0"),
            new SpellRow(2, "Animate Dead, Lesser", "57fcf8016cf04da4a8b33d2add14de7e"),
            new SpellRow(2, "Blade Tutor", cotwToken: "BladeTutor"),
            new SpellRow(2, "Blur", "14ec7a4e52e90fa47a4c8d63c69fd5c1"),
            new SpellRow(2, "Boneshaker", "b7731c2b4fa1c9844a092329177be4c3"),
            new SpellRow(2, "Cure Moderate Wounds", "6b90c773a6543dc49b2505858ce33db5"),
            new SpellRow(2, "Eagle's Splendor", "446f7bf201dc1934f96ac0a26e324803"),
            new SpellRow(2, "Effortless Armor", "e1291272c8f48c14ab212a599ad17aac"),
            new SpellRow(2, "False Life", "7a5b5bf845779a941a67251539545762"),
            new SpellRow(2, "Force Sword", cotwToken: "ForceSword"),
            new SpellRow(2, "Ghoul Touch", "a2b05555c704458aaadc34be52a63633"),
            new SpellRow(2, "Inflict Moderate Wounds", "65f0b63c45ea82a4f8b8325768a3832d"),
            new SpellRow(2, "Inflict Pain", provider: "InflictPainAbility"),
            new SpellRow(2, "Invisibility", "89940cde01689fb46946b2f8cd7b66b7"),
            new SpellRow(2, "Protection from Arrows", "c28de1f98a3f432448e52e5d47c73208"),
            new SpellRow(2, "Restoration, Lesser", "e84fc922ccf952943b5240293669b171"),
            new SpellRow(2, "Resist Energy", "21ffef7791ce73f468b6fca4d9371e8b"),
            new SpellRow(2, "Scare", "08cb5f4c3b2695e44971bf5c45205df0"),
            new SpellRow(2, "See Invisibility", "30e5dc243f937fc4b95d2f8f4e1b7ff3"),
            new SpellRow(2, "Shadow Claws", provider: "ShadowClawsAbility"),
            new SpellRow(2, "Spiritual Weapon", cotwToken: "SpiritualWeapon"),
            new SpellRow(2, "Stricken Heart", provider: "StrickenHeart"),
            new SpellRow(2, "Summon Small Elemental", "970c6db48ff0c6f43afc9dbb48780d03"),
            new SpellRow(2, "Summon Monster II", "1724061e89c667045a6891179ee2e8e7"),
            new SpellRow(3, "Animate Dead", "4b76d32feb089ad4499c3a1ce8e1ac27"),
            new SpellRow(3, "Bestow Curse", "989ab5c44240907489aba0a8568d0603"),
            new SpellRow(3, "Blindness", "46fd02ad56c35224c9c91c88cd457791"),
            new SpellRow(3, "Cloak of Winds", provider: "CloakOfWindsAbility"),
            new SpellRow(3, "Condensed Ether", cotwToken: "CondensedEther"),
            new SpellRow(3, "Cure Serious Wounds", "3361c5df793b4c8448756146a88026ad"),
            new SpellRow(3, "Dispel Magic", "92681f181b507b34ea87018e8f7a528a"),
            new SpellRow(3, "Displacement", "903092f6488f9ce45a80943923576ab3"),
            new SpellRow(3, "Fly", provider: "FlySpell"),
            new SpellRow(3, "Haste", "486eaff58293f6441a5c2759c4872f98"),
            new SpellRow(3, "Heroism", "5ab0d42fb68c9e34abae4921822b9d63"),
            new SpellRow(3, "Howling Agony", cotwToken: "HowlingAgony"),
            new SpellRow(3, "Inflict Serious Wounds", "bd5da98859cf2b3418f6d68ea66cabbe"),
            new SpellRow(3, "Invisibility Purge", provider: "InvisibilityPurge"),
            new SpellRow(3, "Magic Fang, Greater", "f1100650705a69c4384d3edd88ba0f52"),
            new SpellRow(3, "Pain Strike", cotwToken: "PainStrike"),
            new SpellRow(3, "Protection from Energy", "d2f116cfe05fcdd4a94e80143b67046f"),
            new SpellRow(3, "Remove Blindness", "c927a8b0cd3f5174f8c0b67cdbfde539"),
            new SpellRow(3, "Remove Disease", "4093d5a0eb5cae94e909eb1e0e1a6b36"),
            new SpellRow(3, "Ray of Exhaustion", "8eead52509987034ea9025d60cc05985"),
            new SpellRow(3, "Rigor Mortis", provider: "RigorMortisAbility"),
            new SpellRow(3, "Sands of Time", provider: "SandsOfTimeCast"),
            new SpellRow(3, "Slow", "f492622e473d34747806bdb39356eb89"),
            new SpellRow(3, "Spirit Bound Blade", cotwToken: "SpiritBoundBlade"),
            new SpellRow(3, "Twilight Knife", cotwToken: "TwilightKnife"),
            new SpellRow(3, "Undead Anatomy I", cotwToken: "UndeadAnatomy1"),
            new SpellRow(3, "Vampiric Touch", "8a28a811ca5d20d49a863e832c31cce1"),
            new SpellRow(3, "Summon Monster III", "5d61dde0020bbf54ba1521f7ca0229dc"),
            new SpellRow(4, "Aura of Doom", cotwToken: "AuraOfDoom"),
            new SpellRow(4, "Confusion", "cf6c901fb7acc904e85c63b342e9c949"),
            new SpellRow(4, "Crushing Despair", "4baf4109145de4345861fe0f2209d903"),
            new SpellRow(4, "Cure Critical Wounds", "41c9016596fe1de4faf67425ed691203"),
            new SpellRow(4, "Death Ward", "e9cc9378fd6841f48ad59384e79e9953"),
            new SpellRow(4, "Debilitating Portent", cotwToken: "DebilitatingPortent"),
            new SpellRow(4, "Dimension Door", "4a648b57935a59547b7a2ee86fb4f26a"),
            new SpellRow(4, "Enervation", "f34fb78eaaec141469079af124bcfa0f"),
            new SpellRow(4, "False Life, Greater", "dc6af3b4fd149f841912d8a3ce0983de"),
            new SpellRow(4, "Fear", "d2aeac47450c76347aebbc02e4f463e0"),
            new SpellRow(4, "Freedom of Movement", "0087fc2d64b6095478bc7b8d7d512caf"),
            new SpellRow(4, "Inflict Critical Wounds", "651110ed4f117a948b41c05c5c7624c0"),
            new SpellRow(4, "Invisibility, Greater", "ecaa0def35b38f949bd1976a6c9539e0"),
            new SpellRow(4, "Neutralize Poison", "e7240516af4241b42b2cd819929ea9da"),
            new SpellRow(4, "Phantasmal Killer", "6717dbaef00c0eb4897a1c908a75dfe5"),
            new SpellRow(4, "Remove Curse", "b48674cef2bff5e478a007cf57d8345b"),
            new SpellRow(4, "Restoration", "f2115ac1148256b4ba20788f7e966830"),
            new SpellRow(4, "Shadow Conjuration", "caac251ca7601324bbe000372a0a1005"),
            new SpellRow(4, "Solid Fog", cotwToken: "SolidFog"),
            new SpellRow(4, "Spiritual Ally", cotwToken: "SpiritualAlly"),
            new SpellRow(4, "Summon Medium Elemental", "e42b1dbff4262c6469a9ff0a6ce730e3"),
            new SpellRow(4, "Summon Monster IV", "7ed74a3ec8c458d4fb50b192fd7be6ef"),
            new SpellRow(5, "Break Enchantment", "7792da00c85b9e042a0fdfc2b66ec9a8"),
            new SpellRow(5, "Breath of Life", "d5847cad0b0e54c4d82d6c59a3cda6b0"),
            new SpellRow(5, "Cloudkill", "548d339ba87ee56459c98e80167bdf10"),
            new SpellRow(5, "Curse, Major", cotwToken: "CurseMajor"),
            new SpellRow(5, "Dismissal", "95f7cdcec94e293489a85afdf5af1fd7"),
            new SpellRow(5, "Dominate Person", "d7cbd2004ce66a042aeab2e95a3c5c61"),
            new SpellRow(5, "Feeblemind", "444eed6e26f773a40ab6e4d160c67faa"),
            new SpellRow(5, "Fickle Winds", cotwToken: "FickleWinds"),
            new SpellRow(5, "Inflict Pain, Mass", provider: "InflictPainMassAbility"),
            new SpellRow(5, "Mind Fog", "eabf94e4edc6e714cabd96aa69f8b207"),
            new SpellRow(5, "Overland Flight", cotwToken: "OverlandFlight"),
            new SpellRow(5, "Pain Strike, Mass", cotwToken: "PainStrikeMass"),
            new SpellRow(5, "Phantasmal Web", "12fb4a4c22549c74d949e2916a2f0b6a"),
            new SpellRow(5, "Phantom Limbs", provider: "NewSpell.UsePhantomLimb"),
            new SpellRow(5, "Raise Dead", "a0fc99f0933d01643b2b8fe570caa4c5"),
            new SpellRow(5, "Shadow Evocation", "237427308e48c3341b3d532b9d3a001f"),
            new SpellRow(5, "Slay Living", "4fbd47525382517419c66fb548fe9a67"),
            new SpellRow(5, "Spell Resistance", "0a5ddfbcfb3989543ac7c936fc256889"),
            new SpellRow(5, "Suffocation", cotwToken: "Suffocation"),
            new SpellRow(5, "Summon Large Elemental", "89404dd71edc1aa42962824b44156fe5"),
            new SpellRow(5, "Summon Monster V", "630c8b85d9f07a64f917d79cb5905741"),
            new SpellRow(5, "Undead Anatomy II", cotwToken: "UndeadAnatomy2"),
            new SpellRow(5, "Vampiric Shadow Shield", "a34921035f2a6714e9be5ca76c5e34b5"),
            new SpellRow(5, "Waves of Fatigue", "8878d0c46dfbd564e9d5756349d5e439"),
            new SpellRow(6, "Banishment", "d361391f645db984bbf58907711a146a"),
            new SpellRow(6, "Banshee Blast", "d42c6d3f29e07b6409d670792d72bc82"),
            new SpellRow(6, "Circle of Death", "a89dcbbab8f40e44e920cc60636097cf"),
            new SpellRow(6, "Create Undead", "76a11b460be25e44ca85904d6806e5a3"),
            new SpellRow(6, "Dispel Magic, Greater", "f0f761b808dc4b149b08eaf44b99f633"),
            new SpellRow(6, "Disintegrate", "4aa7942c3e62a164387a73184bca3fc1"),
            new SpellRow(6, "Eyebite", "3167d30dd3c622c46b0c0cb242061642"),
            new SpellRow(6, "Harm", "cc09224ecc9af79449816c45bc5be218"),
            new SpellRow(6, "Heal", "5da172c4c89f9eb4cbb614f3a67357d3"),
            new SpellRow(6, "Heroism, Greater", "e15e5e7045fda2244b98c8f010adfe31"),
            new SpellRow(6, "Summon Huge Elemental", "766ec978fa993034f86a372c8eb1fc10"),
            new SpellRow(6, "Summon Monster VI", "e740afbab0147944dab35d83faa0ae1c"),
            new SpellRow(6, "Transformation", "27203d62eb3d4184c9aced94f22e1806"),
            new SpellRow(6, "True Seeing", "4cf3d0fae3239ec478f51e86f49161cb"),
            new SpellRow(6, "Umbral Strike", "474ed0aa656cc38499cc9a073d113716"),
            new SpellRow(6, "Undead Anatomy III", cotwToken: "UndeadAnatomy3"),
        };
    }

    internal static class Spiritualist0085
    {
        internal const string ModuleName = "COTW-0085 Spiritualist";
        internal const string RootToken = "Spiritualist0085Class";
        internal static string LastSummary = "Not registered";
        internal static string[] LastMissing = Array.Empty<string>();
        internal static string[] LastUnavailable = Array.Empty<string>();
        // Set by Build so Register can publish it into ProgressionRoot.PetClasses.
        internal static BlueprintCharacterClass PhantomClass;

        private sealed class State
        {
            internal BlueprintGuid Root;
            internal BlueprintScriptableObject[] Assets;
            internal string[] Definitions;
            internal BlueprintCharacterClass Class;
        }

        private static readonly ConditionalWeakTable<BlueprintsCache, State> Published =
            new ConditionalWeakTable<BlueprintsCache, State>();

        internal static BlueprintGuid Id(string token) => Spiritualist0085Ids.Id(token);

        private static LocalizedString Text(string token, string suffix, string value) =>
            PsychicAssets.Text("Spiritualist0085" + token, suffix, value);

        private static void Log(string line)
        {
            try { ModEntry.TraceNatureTarget(line); } catch { }
            Console.WriteLine(line);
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

        private static ContextRankConfig Rank(BlueprintCharacterClass cls, string progression, params int[] thresholds)
            => ArchetypeBatch01445.Rank(cls, progression, thresholds);

        private static BlueprintAbilityResource Resource(Phantom0085.FactoryShim f, string token, BlueprintCharacterClass cls,
            int baseValue, int startLevel, int step, StatType? bonusStat = null, bool fixedValue = false)
        {
            var r = f.Add(new BlueprintAbilityResource(), token, "", "");
            var amount = Get(r, "m_MaxAmount");
            Set(amount, "BaseValue", baseValue);
            Set(amount, "m_Class", Array.Empty<BlueprintCharacterClassReference>());
            Set(amount, "m_ClassDiv", Array.Empty<BlueprintCharacterClassReference>());
            Set(amount, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());
            Set(amount, "m_ArchetypesDiv", Array.Empty<BlueprintArchetypeReference>());
            if (fixedValue)
            {
                Set(amount, "IncreasedByLevelStartPlusDivStep", false);
            }
            else
            {
                Set(amount, "IncreasedByLevelStartPlusDivStep", true);
                Set(amount, "StartingLevel", startLevel);
                Set(amount, "StartingIncrease", 1);
                Set(amount, "LevelStep", step);
                Set(amount, "PerStepIncrease", 1);
                Set(amount, "m_ClassDiv", new[] { Ref<BlueprintCharacterClassReference>(cls) });
            }
            if (bonusStat.HasValue)
            {
                Set(amount, "IncreasedByStat", true);
                Set(amount, "ResourceBonusStat", bonusStat.Value);
            }
            Set(r, "m_MaxAmount", amount);
            if (AccessTools.Field(r.GetType(), "m_Min") != null) Set(r, "m_Min", 0);
            return r;
        }

        private static AddFacts Facts(params BlueprintUnitFact[] facts)
        {
            var result = new AddFacts { name = "Spiritualist0085GrantedFacts" };
            Set(result, "m_Facts", facts.Select(Ref<BlueprintUnitFactReference>).ToArray());
            return result;
        }

        // Resolve one catalog row. Native roots load from the cache; repository
        // roots resolve through the Psychic identity salt; provider roots use
        // the audited shared catalog. Unavailable rows are reported, never faked.
        private static BlueprintAbility ResolveSpell(BlueprintsCache cache, Spiritualist0085Ids.SpellRow row, List<string> unavailable)
        {
            if (row.Guid != null)
            {
                var native = cache.Load(BlueprintGuid.Parse(row.Guid)) as BlueprintAbility;
                if (native == null) unavailable.Add(row.Label + " (native " + row.Guid + ")");
                return native;
            }
            if (row.CotwToken != null)
            {
                var own = cache.Load(PsychicAssets.Id(row.CotwToken)) as BlueprintAbility;
                if (own == null) unavailable.Add(row.Label + " (CotW " + row.CotwToken + ")");
                return own;
            }
            if (row.Provider != null)
            {
                var link = PsychicSharedSpellCatalog.Entries.FirstOrDefault(e => e.Name == row.Provider);
                if (link == null) { unavailable.Add(row.Label + " (provider entry " + row.Provider + " not audited)"); return null; }
                if (!PsychicSpellIntegration.Available(cache, link, out var ability))
                { unavailable.Add(row.Label + " (provider " + link.Provider + " not installed)"); return null; }
                return ability;
            }
            unavailable.Add(row.Label + " (no confirmed equivalent root)");
            return null;
        }

        private static BlueprintAbility ResolveSla(BlueprintsCache cache, string guid, string provider, List<string> unavailable, string emotion)
        {
            if (provider == null)
            {
                var native = cache.Load(BlueprintGuid.Parse(guid)) as BlueprintAbility;
                if (native == null) unavailable.Add(emotion + " SLA native " + guid);
                return native;
            }
            if (provider.StartsWith("CotW:", StringComparison.Ordinal))
            {
                var own = cache.Load(PsychicAssets.Id(provider.Substring(5))) as BlueprintAbility;
                if (own == null) unavailable.Add(emotion + " SLA CotW " + provider);
                return own;
            }
            var link = PsychicSharedSpellCatalog.Entries.FirstOrDefault(e => e.Name == provider);
            if (link == null || !PsychicSpellIntegration.Available(cache, link, out var ability))
            { unavailable.Add(emotion + " SLA provider " + provider); return null; }
            return ability;
        }

        internal static void SyncPhantomFeatPool(BlueprintsCache cache)
        {
            if (cache == null) return;
            var petSel = cache.Load(Spiritualist0085Ids.Id("PhantomBonusFeatSelection")) as BlueprintFeatureSelection;
            var basic = cache.Load(BlueprintGuid.Parse(Spiritualist0085Ids.BasicFeatsId)) as BlueprintFeatureSelection;
            if (petSel == null || basic == null) return;

            var current = (BlueprintFeatureReference[])Get(petSel, "m_AllFeatures") ?? Array.Empty<BlueprintFeatureReference>();
            var native = (BlueprintFeatureReference[])Get(basic, "m_AllFeatures") ?? Array.Empty<BlueprintFeatureReference>();
            if (native.Length == 0) return;

            var known = new HashSet<BlueprintGuid>(current.Where(r => r != null).Select(r => r.Guid));
            var added = native.Where(r => r != null && known.Add(r.Guid)).ToArray();
            if (added.Length == 0) return;

            var merged = current.Concat(added).ToArray();
            Set(petSel, "m_AllFeatures", merged);
            Set(petSel, "m_Features", merged);

            if (Published.TryGetValue(cache, out var state))
            {
                for (int i = 0; i < state.Assets.Length; i++)
                {
                    if (ReferenceEquals(state.Assets[i], petSel))
                    {
                        state.Definitions[i] = Fingerprint(petSel);
                        break;
                    }
                }
            }
        }

        internal static bool Register(BlueprintsCache cache)
        {
            if (Published.TryGetValue(cache, out var state))
            {
                SyncPhantomFeatPool(cache);
                if (!ReferenceEquals(cache.Load(state.Root), state.Assets[0]))
                    throw new InvalidOperationException("0085 published class identity changed.");
                for (int i = 0; i < state.Assets.Length; i++)
                    if (!ReferenceEquals(cache.Load(state.Assets[i].AssetGuid), state.Assets[i]) ||
                        Fingerprint(state.Assets[i]) != state.Definitions[i])
                        throw new InvalidOperationException("0085 published private blueprint changed: " + state.Assets[i].name);
                return true;
            }

            var missing = new List<string>();
            foreach (var guid in RequiredNative())
                if (cache.Load(BlueprintGuid.Parse(guid)) == null) missing.Add(guid);
            var inquisitor = cache.Load(BlueprintGuid.Parse(Spiritualist0085Ids.InquisitorClassId)) as BlueprintCharacterClass;
            var inquisitorBook = cache.Load(BlueprintGuid.Parse(Spiritualist0085Ids.InquisitorBookId)) as BlueprintSpellbook;
            if (inquisitor == null || inquisitorBook == null) missing.Add("Inquisitor class/book");
            if (missing.Count > 0)
            {
                LastMissing = missing.ToArray();
                LastSummary = "reject: missing native donors " + string.Join(", ", missing);
                Log(LastSummary);
                return false;
            }

            // Atomic SLA gate: every emotional power root must resolve before
            // any private blueprint is staged. Optional spell-list roots are
            // reported and skipped instead (the catalog stays complete).
            var missingSla = new List<string>();
            foreach (var row in Spiritualist0085Ids.Emotions)
                for (int i = 0; i < 4; i++)
                    ResolveSla(cache, row.SlaGuids[i], row.SlaProviders[i], missingSla, row.Name);
            if (missingSla.Count > 0)
            {
                LastMissing = missingSla.ToArray();
                LastSummary = "reject: missing emotional power roots " + string.Join("; ", missingSla);
                Log(LastSummary);
                return false;
            }

            // COTW-0085: the shared presentation table resolves guid icons
            // through this cache while the phantom graph is built.
            CotWPresentation0099.Cache = cache;
            var f = new Phantom0085.FactoryShim(cache);
            var unavailable = new List<string>();
            BlueprintCharacterClass root = null;
            Kingmaker.Blueprints.Root.ProgressionRoot rootProgression = null;
            BlueprintCharacterClassReference[] previousClasses = null;
            BlueprintCharacterClassReference[] publishedClasses = null;
            BlueprintCharacterClassReference[] previousPets = null;
            BlueprintCharacterClassReference[] publishedPets = null;
            BlueprintFeatureSelection basicFeats = null;
            BlueprintFeatureReference[] previousBasicAll = null;
            BlueprintFeatureReference[] previousBasicOwn = null;
            var inserted = new List<BlueprintScriptableObject>();
            try
            {
                root = Build(f, cache, inquisitor, inquisitorBook, unavailable);
                var assets = new[] { (BlueprintScriptableObject)root }.Concat(
                    f.Assets.Values.Where(a => !ReferenceEquals(a, root))).ToArray();
                foreach (var a in assets)
                    if (cache.Load(a.AssetGuid) != null)
                        throw new InvalidOperationException("0085 private GUID occupied: " + a.name);

                var bpRoot = cache.Load(BlueprintGuid.Parse(Spiritualist0085Ids.RootId)) as Kingmaker.Blueprints.Root.BlueprintRoot;
                var progression = bpRoot.Progression;
                rootProgression = progression;
                previousClasses = (BlueprintCharacterClassReference[])Get(progression, "m_CharacterClasses");
                var previous = previousClasses ?? Array.Empty<BlueprintCharacterClassReference>();
                if (previous.Any(r => r?.Guid == root.AssetGuid))
                    throw new InvalidOperationException("0085 class already listed in root progression.");

                foreach (var a in assets) Prepare(a);
                f.Enable();
                foreach (var a in assets)
                {
                    inserted.Add(a);
                    cache.AddCachedBlueprint(a.AssetGuid, a);
                }
                foreach (var a in assets)
                    if (!ReferenceEquals(cache.Load(a.AssetGuid), a))
                        throw new InvalidOperationException("0085 private blueprint not published: " + a.name);

                basicFeats = cache.Load(BlueprintGuid.Parse(Spiritualist0085Ids.BasicFeatsId)) as BlueprintFeatureSelection;
                var helpfulAid = cache.Load(Spiritualist0085Ids.Id("HelpfulAidFeat")) as BlueprintFeature;
                if (basicFeats != null && helpfulAid != null)
                {
                    previousBasicAll = (BlueprintFeatureReference[])Get(basicFeats, "m_AllFeatures");
                    previousBasicOwn = (BlueprintFeatureReference[])Get(basicFeats, "m_Features");
                    if (!(previousBasicAll ?? Array.Empty<BlueprintFeatureReference>()).Any(r => r?.Guid == helpfulAid.AssetGuid))
                        Set(basicFeats, "m_AllFeatures", (previousBasicAll ?? Array.Empty<BlueprintFeatureReference>()).Concat(new[] { Ref<BlueprintFeatureReference>(helpfulAid) }).ToArray());
                    if (!(previousBasicOwn ?? Array.Empty<BlueprintFeatureReference>()).Any(r => r?.Guid == helpfulAid.AssetGuid))
                        Set(basicFeats, "m_Features", (previousBasicOwn ?? Array.Empty<BlueprintFeatureReference>()).Concat(new[] { Ref<BlueprintFeatureReference>(helpfulAid) }).ToArray());
                    SyncPhantomFeatPool(cache);
                }

                publishedClasses = previous.Concat(new[] { Ref<BlueprintCharacterClassReference>(root) }).ToArray();
                Set(progression, "m_CharacterClasses", publishedClasses);

                // CharGenClassPhaseVM builds a pet's level-up class list from
                // ProgressionRoot.AvailablePetClasses, so the phantom class has to be
                // listed there or the phantom can only be levelled as an animal
                // companion. m_CharacterClasses is deliberately left alone: the
                // phantom class must never be offered to the main character.
                previousPets = (BlueprintCharacterClassReference[])Get(progression, "m_PetClasses");
                var phantom = PhantomClass;
                if (phantom != null && !(previousPets ?? Array.Empty<BlueprintCharacterClassReference>())
                        .Any(r => r?.Guid == phantom.AssetGuid))
                {
                    publishedPets = (previousPets ?? Array.Empty<BlueprintCharacterClassReference>())
                        .Concat(new[] { Ref<BlueprintCharacterClassReference>(phantom) }).ToArray();
                    Set(progression, "m_PetClasses", publishedPets);
                }

                Published.Add(cache, new State
                {
                    Root = root.AssetGuid,
                    Assets = assets,
                    Definitions = assets.Select(Fingerprint).ToArray(),
                    Class = root
                });
                LastMissing = Array.Empty<string>();
                LastUnavailable = unavailable.ToArray();
                LastSummary = "published " + root.AssetGuid + "; unavailable roots: " +
                    (unavailable.Count == 0 ? "none" : string.Join("; ", unavailable));
                Log("0085 " + LastSummary);
                return true;
            }
            catch (Exception error)
            {
                if (basicFeats != null)
                {
                    if (previousBasicAll != null) Set(basicFeats, "m_AllFeatures", previousBasicAll);
                    if (previousBasicOwn != null) Set(basicFeats, "m_Features", previousBasicOwn);
                }
                if (publishedClasses != null && ReferenceEquals(Get(rootProgression, "m_CharacterClasses"), publishedClasses))
                    Set(rootProgression, "m_CharacterClasses", previousClasses);
                if (publishedPets != null && ReferenceEquals(Get(rootProgression, "m_PetClasses"), publishedPets))
                    Set(rootProgression, "m_PetClasses", previousPets);
                for (int i = inserted.Count - 1; i >= 0; i--)
                    if (ReferenceEquals(cache.Load(inserted[i].AssetGuid), inserted[i]))
                        cache.RemoveCachedBlueprint(inserted[i].AssetGuid);
                Published.Remove(cache);
                LastSummary = "reject: 0085 " + error.GetType().Name + ": " + error.Message;
                Log(LastSummary + "\n" + error.StackTrace);
                return false;
            }
        }

        private static IEnumerable<string> RequiredNative()
        {
            yield return Spiritualist0085Ids.InquisitorClassId;
            yield return Spiritualist0085Ids.InquisitorBookId;
            yield return Spiritualist0085Ids.FighterClassId;
            yield return Spiritualist0085Ids.DruidClassId;
            yield return Spiritualist0085Ids.AnimalClassId;
            yield return Spiritualist0085Ids.SavesHighId;
            yield return Spiritualist0085Ids.SavesLowId;
            yield return Spiritualist0085Ids.SpectreUnitId;
            yield return Spiritualist0085Ids.SmilodonUnitId;
            yield return Spiritualist0085Ids.GhostFxId;
            yield return Spiritualist0085Ids.NaturalArmor2Id;
            yield return Spiritualist0085Ids.SlamWeaponId;
            yield return Spiritualist0085Ids.SlamTypeId;
            yield return Spiritualist0085Ids.CharacterBrainId;
            yield return Spiritualist0085Ids.NeutralsFactionId;
            yield return Spiritualist0085Ids.RayCalculateId;
            yield return Spiritualist0085Ids.TouchCalculateId;
            yield return Spiritualist0085Ids.DevotionId;
            yield return "a634f97d23662b347872ffcf580495b3";
            yield return "c4a7f98d743bc784c9d4cf2105852c39";
            yield return Spiritualist0085Ids.NaturalArmorGrowthId;
            yield return Spiritualist0085Ids.SkillFocusSelectionId;
            yield return Spiritualist0085Ids.PowerAttackId;
            yield return Spiritualist0085Ids.IntimidatingProwessId;
            yield return Spiritualist0085Ids.WeaponFinesseId;
            yield return Spiritualist0085Ids.StealthyId;
            yield return Spiritualist0085Ids.DiehardId;
            yield return Spiritualist0085Ids.SneakAttackId;
            yield return Spiritualist0085Ids.DetectMagicId;
            yield return Spiritualist0085Ids.WeirdSpellId;
            yield return Spiritualist0085Ids.SorcererProficienciesId;
            yield return "e70ecf1ed95ca2f40b754f1adb22bbdd";
            yield return Spiritualist0085Ids.LightArmorProficiencyId;
            yield return Spiritualist0085Ids.ScytheProficiencyId;
            yield return Spiritualist0085Ids.KukriProficiencyId;
            yield return Spiritualist0085Ids.ShakenBuffId;
            yield return Spiritualist0085Ids.FrightenedBuffId;
            yield return Spiritualist0085Ids.CrushingDespairBuffId;
            yield return Spiritualist0085Ids.RemoveFearBuffId;
            yield return Spiritualist0085Ids.EnlargePersonBuffId;
            yield return Spiritualist0085Ids.RageBuffId;
            yield return Spiritualist0085Ids.LuckDomainBuffId;
            yield return Spiritualist0085Ids.WailOfBansheeId;
            yield return Spiritualist0085Ids.CrushingDespairSpellId;
            yield return Spiritualist0085Ids.HasteSpellId;
            yield return Spiritualist0085Ids.LayOnHandsSelfId;
            yield return Spiritualist0085Ids.LayOnHandsOthersId;
            yield return Spiritualist0085Ids.MercySelectionId;
            yield return Spiritualist0085Ids.DimensionDoorId;
            yield return Spiritualist0085Ids.OutsiderTypeId;
            yield return Spiritualist0085Ids.UndeadTypeId;
            yield return Spiritualist0085Ids.MartialWeaponProficiencyId;
            yield return Spiritualist0085Ids.ExoticWeaponProficiencySelectionId;
            yield return Spiritualist0085Ids.StandardClubId;
            yield return Spiritualist0085Ids.GhostTouchEnchantmentId;
            yield return Spiritualist0085Ids.ViciousEnchantmentId;
            yield return Spiritualist0085Ids.KeenEnchantmentId;
            yield return Spiritualist0085Ids.CruelEnchantmentId;
            yield return Spiritualist0085Ids.HeartseekerEnchantmentId;
            yield return Spiritualist0085Ids.EnchantmentAnchorDonorId;
            yield return Spiritualist0085Ids.MenacingEnchantmentDonorId;
            yield return Spiritualist0085Ids.AnimalGrowthBuffId;
            yield return Spiritualist0085Ids.BaneUndeadId;
            yield return Spiritualist0085Ids.BaneOutsiderChaoticId;
            yield return Spiritualist0085Ids.BaneOutsiderEvilId;
            yield return Spiritualist0085Ids.BaneOutsiderGoodId;
            yield return Spiritualist0085Ids.BaneOutsiderLawfulId;
            yield return Spiritualist0085Ids.BaneOutsiderNeutralId;
            yield return Spiritualist0085Ids.BasicFeatsId;
            yield return Spiritualist0085Ids.RootId;
            yield return Spiritualist0085Ids.ShamanClassId;
            yield return Spiritualist0085Ids.ShamanHexSelectionId;
            yield return Spiritualist0085Ids.WitchFamiliarSelectionId;
            yield return Spiritualist0085Ids.WarpriestClassId;
            yield return Spiritualist0085Ids.BlessingSelectionId;
            yield return Spiritualist0085Ids.BlessingResourceId;
            yield return Spiritualist0085Ids.AtheismFeatureId;
            yield return "279447a6bf2d3544d93a0a39c3b8e91d";
            yield return "9be3aa47a13d5654cbcb8dbd40c325f2";
            yield return "89940cde01689fb46946b2f8cd7b66b7";
            yield return "e788b02f8d21014488067bdd3ba7b325";
            yield return "c36c1d11771b0584f8e100b92ee5475b";
            yield return "a5e23522eda32dc45801e32c05dc9f96";
            yield return "70cffb448c132fa409e49156d013b175";
            yield return "da8ce41ac3cd74742b80984ccc3c9613"; // StandartRageBuff
            yield return "df6a2cce8e3a9bd4592fb1968b83f730"; // RageToggleAbility
            yield return "28710502f46848d48b3f0d6132817c4e"; // RagePowerSelection
            yield return "f7d7eb166b3dd594fb330d085df41853"; // BarbarianClass
            yield return "ce49c579fe0bcc647a32c96929fae982"; // GreaterRageFeature
        }

        // Structural fingerprint for idempotency. The shared batch definition
        // covers the common fact shapes; class/book/unit/resource assets fall
        // back to a type-and-component shape keyed by identity.
        private static string Fingerprint(BlueprintScriptableObject bp)
        {
            try { return ArchetypeBatch01445.Definition(bp); }
            catch (InvalidOperationException)
            {
                var components = string.Join(";", (bp.ComponentsArray ?? Array.Empty<BlueprintComponent>())
                    .Select(c => c.GetType().FullName + ":" + c.name));
                return bp.GetType().FullName + "|" + bp.AssetGuid + "|" + bp.name + "|" + components;
            }
        }

        private static void Prepare(BlueprintScriptableObject bp)
        {
            var elements = SpellBatch01447.Elements(bp.ComponentsArray, new HashSet<object>(PsychicAssets.IdentityComparer)).ToList();
            if (AccessTools.Field(bp.GetType(), "m_AllElements") != null) Set(bp, "m_AllElements", elements);
            if (bp is BlueprintAbility ability) SpellBatch01447.ResetAbilityCaches(ability);
            PsychicRepairComponents.UniqueNames(bp);
        }

        private static BlueprintCharacterClass Build(Phantom0085.FactoryShim f, BlueprintsCache cache,
            BlueprintCharacterClass inquisitor, BlueprintSpellbook inquisitorBook, List<string> unavailable)
        {
            var fighter = f.Native<BlueprintCharacterClass>(Spiritualist0085Ids.FighterClassId);
            var druid = f.Native<BlueprintCharacterClass>(Spiritualist0085Ids.DruidClassId);
            var animal = f.Native<BlueprintCharacterClass>(Spiritualist0085Ids.AnimalClassId);
            var savesLow = f.Native<BlueprintStatProgression>(Spiritualist0085Ids.SavesLowId);

            // ---- Master class (Inquisitor data only; no deity dependency) ----
            // BlueprintCharacterClass shows LocalizedName/LocalizedDescription in the
            // class-selection UI (FactoryShim.Add only sets the base m_DisplayName),
            // so all three must be set explicitly or the class name/description read null.
            const string ClassDescription = "成为唤魂师并非一种召唤，而是一种异象。唤魂师是一位强大魅影的主人，她可以显形魅影为自己效命，驾驭生死、思绪与梦魇、阴影与启示之力。";
            var character = f.Add(new BlueprintCharacterClass
            {
                LocalizedName = Text("Class", "name", "唤魂师"),
                LocalizedDescription = Text("Class", "description", ClassDescription),
                LocalizedDescriptionShort = Text("Class", "short", "能够显形出强大魅影伙伴的异能施法者。"),
                SkillPoints = inquisitor.SkillPoints - 1,
                IsArcaneCaster = false, IsDivineCaster = false, PrestigeClass = false, HideInUI = false,
                ClassSkills = new[] { StatType.SkillPersuasion, StatType.SkillKnowledgeArcana, StatType.SkillKnowledgeWorld,
                    StatType.SkillLoreNature, StatType.SkillLoreReligion, StatType.SkillPerception, StatType.SkillUseMagicDevice },
                RecommendedAttributes = new[] { StatType.Wisdom },
                NotRecommendedAttributes = Array.Empty<StatType>(),
                PrimaryColor = inquisitor.PrimaryColor, SecondaryColor = inquisitor.SecondaryColor,
                StartingGold = inquisitor.StartingGold,
                MaleEquipmentEntities = inquisitor.MaleEquipmentEntities,
                FemaleEquipmentEntities = inquisitor.FemaleEquipmentEntities,
                ComponentsArray = new BlueprintComponent[] { new PrerequisiteIsPet { name = "Spiritualist0085NotPet", Not = true } }
            }, RootToken, "唤魂师", ClassDescription);
            foreach (var field in new[] { "HitDie", "m_BaseAttackBonus", "m_FortitudeSave", "m_ReflexSave", "m_WillSave", "m_StartingItems", "m_EquipmentEntities", "m_Difficulty" })
                Set(character, field, Get(inquisitor, field));
            Set(character, "HitDie", DiceType.D8);
            Set(character, "m_Archetypes", Array.Empty<BlueprintArchetypeReference>());
            Set(character, "m_Icon", inquisitor.Icon);

            // ---- Private spellbook: Wisdom spontaneous, Inquisitor tables ----
            var resolved = new List<BlueprintAbility>[7];
            for (int circle = 0; circle <= 6; circle++)
            {
                resolved[circle] = new List<BlueprintAbility>();
                foreach (var row in Spiritualist0085Ids.SpellList.Where(r => r.Circle == circle))
                {
                    var spell = ResolveSpell(cache, row, unavailable);
                    if (spell != null && spell.Type == AbilityType.Spell) resolved[circle].Add(spell);
                }
            }
            var list = f.Add(new BlueprintSpellList
            {
                SpellsByLevel = SpellListCompatibility.Build(Enumerable.Range(0, 10).Select(level =>
                {
                    var entry = new SpellLevelList(level);
                    Set(entry, "m_Spells", (level <= 6 ? resolved[level] : new List<BlueprintAbility>())
                        .Select(Ref<BlueprintAbilityReference>).ToList());
                    return entry;
                }).ToArray())
            }, "SpellList", "唤魂师法术列表", "");
            var book = f.Add(new BlueprintSpellbook
            {
                Name = Text("Spellbook", "name", "唤魂师"),
                CastingAttribute = StatType.Wisdom, Spontaneous = true,
                SpellsPerLevel = 0, AllSpellsKnown = false, CanCopyScrolls = false,
                CantripsType = CantripsType.Cantrips, IsArcane = false, CasterLevelModifier = 0,
                ComponentsArray = new BlueprintComponent[] { new PsychicSpellbookMarker { name = "Spiritualist0085PsychicMarker", MaximumSpellLevel = 6 } }
            }, "Spellbook", "唤魂师法术书", "");
            foreach (var field in new[] { "m_SpellsKnown", "m_SpellsPerDay" }) Set(book, field, Get(inquisitorBook, field));
            Set(book, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(character));
            Set(book, "m_SpellList", Ref<BlueprintSpellListReference>(list));
            Set(character, "m_Spellbook", Ref<BlueprintSpellbookReference>(book));

            // ---- Phantom class and shared progression ----
            // The identity fact is built first: both the class gate and the animal
            // companion exclusion reference it.
            var phantomIdentity = Phantom0085.BuildIdentity(f);
            var phantomClass = Phantom0085.BuildPhantomClass(f, fighter, animal, druid, savesLow, phantomIdentity);
            var phantomProgression = Phantom0085.BuildPhantomProgression(f, phantomClass);
            Set(phantomClass, "m_Progression", Ref<BlueprintProgressionReference>(phantomProgression));
            PhantomClass = phantomClass;
            // The phantom levels up through its own class, so the native animal
            // companion class has to leave its class list (see Register: the class
            // list for a pet is ProgressionRoot.AvailablePetClasses).
            Phantom0085.ExcludeAnimalCompanionClass(animal, phantomIdentity);

            // ---- Metaphysical Pool (shared by Channel Spirit, Metaphysical Arts, Spirit Spell) ----
            var metaphysicalPool = Phantom0085.BuildMetaphysicalPool(f, character, out var poolResource);

            // ---- Emotion catalog: six progressions, each one native AddPet ----
            var emotionProgressions = new List<BlueprintProgression>();
            foreach (var row in Spiritualist0085Ids.Emotions)
            {
                var progression = BuildEmotion(f, cache, character, phantomClass, row, poolResource, unavailable, phantomIdentity);
                emotionProgressions.Add(progression);
            }

            var selection = f.Add(new BlueprintFeatureSelection { Ranks = 1, Groups = new[] { FeatureGroup.AnimalCompanion } },
                "EmotionalFocus", "魅影",
                "唤魂师在游戏开始时便获得一个名为“魅影”的强大灵体伙伴的协助。魅影与唤魂师建立联系，唤魂师既可将其收纳在自己的意识之中，也可将其显形为灵质实体。魅影的情感羁绊决定了它的本职技能、高豁免以及特殊能力。");
            Set(selection, "m_Features", emotionProgressions.Select(Ref<BlueprintFeatureReference>).ToArray());
            Set(selection, "m_AllFeatures", emotionProgressions.Select(Ref<BlueprintFeatureReference>).ToArray());

            // ---- Master abilities ----
            var abilities = BuildMasterAbilities(f, cache, character, phantomClass, selection, emotionProgressions, metaphysicalPool, poolResource, unavailable);

            // ---- Proficiencies, knacks, spellcasting marker ----
            var proficiencies = BuildProficiencies(f);
            var knacks = f.Feature("Knacks", "灵媒戏法",
                "唤魂师学会数个戏法，即0环异能法术。这些法术如同其他法术一样施放，但施放后不会消耗法术位，可以无限次使用。");
            var spellcasting = f.Feature("Spellcasting", "异能施法",
                "唤魂师从唤魂师法术列表中施放异能法术。她无需提前准备即可施放任何已知法术。要学习或施放法术，唤魂师必须拥有至少等于“10+法术环阶”的感知属性。对抗唤魂师法术的豁免DC等于“10+法术环阶+唤魂师的感知调整值”。",
                Facts(knacks));

            var detectMagic = f.Native<BlueprintFeature>(Spiritualist0085Ids.DetectMagicId);
            var ray = f.Native<BlueprintFeature>(Spiritualist0085Ids.RayCalculateId);
            var touch = f.Native<BlueprintFeature>(Spiritualist0085Ids.TouchCalculateId);

            var progression20 = f.Progression("Progression", "唤魂师", "唤魂师职业进阶。",
                new[]
                {
                    Entry(1, proficiencies, spellcasting, detectMagic, knacks, selection, abilities.PhantomForm, abilities.MetaphysicalPool, abilities.ChannelSpirit, abilities.EthericTether, abilities.SharedConsciousness, abilities.MastersAlignment, ray, touch),
                    Entry(2),
                    Entry(3, abilities.BondedManifestation, abilities.DeliverTouchSpells, abilities.MetaphysicalArts),
                    Entry(4),
                    Entry(5),
                    Entry(6, abilities.PhantomRecall, abilities.MetaphysicalArts),
                    Entry(7),
                    Entry(8),
                    Entry(9, abilities.MetaphysicalArts),
                    Entry(10, abilities.FusedConsciousness),
                    Entry(11),
                    Entry(12, abilities.MetaphysicalArts),
                    Entry(13),
                    Entry(14, abilities.SpiritualBond),
                    Entry(15, abilities.MetaphysicalArts),
                    Entry(16),
                    Entry(17),
                    Entry(18, abilities.MetaphysicalArts),
                    Entry(19),
                    Entry(20, abilities.SupremeMetaphysicalArt)
                },
                new[]
                {
                    Group(abilities.PhantomForm, abilities.MetaphysicalPool, abilities.ChannelSpirit, abilities.EthericTether, abilities.PhantomRecall, abilities.SpiritualBond, abilities.SupremeMetaphysicalArt),
                    Group(abilities.SharedConsciousness, abilities.BondedManifestation, abilities.FusedConsciousness),
                    Group(abilities.MetaphysicalArts)
                });
            Set(progression20, "m_Classes", new[] { new BlueprintProgression.ClassWithLevel { m_Class = Ref<BlueprintCharacterClassReference>(character) } });
            Set(progression20, "m_Icon", character.Icon);
            Set(progression20, "m_UIDeterminatorsGroup", new BlueprintFeatureBaseReference[]
            {
                Ref<BlueprintFeatureBaseReference>(proficiencies), Ref<BlueprintFeatureBaseReference>(spellcasting),
                Ref<BlueprintFeatureBaseReference>(detectMagic), Ref<BlueprintFeatureBaseReference>(knacks),
                Ref<BlueprintFeatureBaseReference>(selection)
            });
            Set(character, "m_Progression", Ref<BlueprintProgressionReference>(progression20));
            return character;
        }

        private static BlueprintFeature BuildProficiencies(Phantom0085.FactoryShim f)
        {
            var simple = f.Native<BlueprintFeature>("e70ecf1ed95ca2f40b754f1adb22bbdd");
            var light = f.Native<BlueprintFeature>(Spiritualist0085Ids.LightArmorProficiencyId);
            var scythe = f.Native<BlueprintFeature>(Spiritualist0085Ids.ScytheProficiencyId);
            var kukri = f.Native<BlueprintFeature>(Spiritualist0085Ids.KukriProficiencyId);
            return f.Feature("Proficiencies", "唤魂师擅长",
                "唤魂师擅长所有简单武器、反曲刀（库克里弯刀）与镰刀，并擅长轻型护甲。",
                Facts(simple, light, scythe, kukri));
        }

        private sealed class MasterAbilities
        {
            internal BlueprintFeature EthericTether, SpiritualBond, SharedConsciousness, FusedConsciousness,
                BondedManifestation, DualBond, PhantomRecall, MastersAlignment, MetaphysicalPool, ChannelSpirit,
                PhantomForm, DeliverTouchSpells;
            internal BlueprintFeatureSelection MetaphysicalArts, SupremeMetaphysicalArt;
        }

        private static MasterAbilities BuildMasterAbilities(Phantom0085.FactoryShim f, BlueprintsCache cache,
            BlueprintCharacterClass character, BlueprintCharacterClass phantomClass,
            BlueprintFeatureSelection selection, List<BlueprintProgression> emotions,
            BlueprintFeature metaphysicalPool, BlueprintAbilityResource poolResource, List<string> unavailable)
        {
            var result = new MasterAbilities();

            // Masters alignment: phantom mirrors the master's alignment sync.
            result.MastersAlignment = f.Feature("MastersAlignment", "", "",
                new Phantom0085AlignmentSync { name = "Spiritualist0085AlignmentSync" });
            result.MastersAlignment.HideInUI = true;
            result.MastersAlignment.HideInCharacterSheetAndLevelUp = true;

            // Confined Time-Stop buff, single Phantom Form switch & Deliver Touch Spells toggle on master bar.
            Phantom0085.BuildConfinedBuff(f);
            result.PhantomForm = Phantom0085.BuildPhantomForm(f, phantomClass, f.Find<BlueprintFeature>("PhantomNaturalArmor"));
            result.DeliverTouchSpells = Phantom0085.BuildDeliverTouchSpells(f);

            // Metaphysical Pool & Channel Spirit.
            result.MetaphysicalPool = metaphysicalPool;
            result.ChannelSpirit = Phantom0085.BuildChannelSpirit(f, character, poolResource);

            // Shared Consciousness: confined-only emotion skill bonus (1/2 level, min 1) + mind-affecting saves (+2/+4).
            result.SharedConsciousness = f.Feature("SharedConsciousness", "共享意识",
                "1级时，当魅影居于唤魂师意识内时（但不在完全显形或被放逐到灵界位面时），它赋予唤魂师两项技能（由魅影的情感羁绊决定）的加值，数额等于其等级的一半（最低1）。它还赋予对抗所有影响心灵效果的豁免+2加值；该加值在12级时提升为+4。");
            CotWPresentation0099.ApplyIconSpec(result.SharedConsciousness, "guid:b48674cef2bff5e478a007cf57d8345b");
            // Fused Consciousness: persistent grant from level 10.
            result.FusedConsciousness = f.Feature("FusedConsciousness", "意识融合",
                "10级时，即使魅影完全显形，唤魂师依然获得由魅影的情感羁绊提供的技能加值与对抗影响心灵效果的豁免加值。");
            CotWPresentation0099.ApplyIconSpec(result.FusedConsciousness, "guid:b48674cef2bff5e478a007cf57d8345b");
            Phantom0085.BuildConsciousnessGrants(f, character, phantomClass, selection, emotions, result.SharedConsciousness, result.FusedConsciousness);

            // Etheric Tether / Spiritual Bond: mutually exclusive free toggles.
            result.EthericTether = Phantom0085.BuildTetherToggle(f, character, "EthericTether", "灵能羁绊",
                "每当完全显形的魅影受到足以将其放逐回灵界位面的伤害时，作为对该伤害的反应，唤魂师可以不消耗动作牺牲任意数量的生命值。每以此法牺牲1点生命值，便能抵消魅影所受的1点伤害，从而避免魅影被放逐回灵界位面。",
                spiritualBond: false);
            result.SpiritualBond = Phantom0085.BuildTetherToggle(f, character, "SpiritualBond", "灵魂联结",
                "14级时，唤魂师的生命力与魅影的灵体本质紧密相连。只要魅影还有至少1点生命值，当唤魂师受到足以使其生命值降至0点以下的伤害时，超出的伤害会转而由魅影承受。该转移持续至魅影承受所有伤害，或魅影的生命值降至等于其体质值的负数为止。此能力仅对造成生命值伤害的效果生效。",
                spiritualBond: true);

            // Bonded Manifestation / Dual Bond.
            result.BondedManifestation = Phantom0085.BuildBondedManifestation(f, character, phantomClass, selection, out var dualBond);
            result.DualBond = dualBond;

            // Metaphysical Arts (3/6/9/12/15/18): Spiritual Interference, Greater Spiritual Interference, Spirit Spell, Dual Bond,
            // Baneful Manifestation, Grim Reaper, Phantom Feat, Possess Object, Size Increase, Weapon of Afterlife,
            // Shaman Hex, Familiar, Divine Blessing, Improved Divine Blessing.
            var spiritualInterference = Phantom0085.BuildSpiritualInterference(f, character, poolResource);
            var greaterSpiritualInterference = Phantom0085.BuildGreaterSpiritualInterference(f, character, spiritualInterference);
            var spiritSpell = Phantom0085.BuildSpiritSpell(f, character);
            var banefulManifestation = Phantom0085.BuildBanefulManifestation(f);
            var grimReaper = Phantom0085.BuildGrimReaper(f);
            var phantomFeat = Phantom0085.BuildPhantomFeat(f);
            var possessObject = Phantom0085.BuildPossessObject(f, character);
            var sizeIncrease = Phantom0085.BuildSizeIncrease(f, character);
            var weaponOfAfterlife = Phantom0085.BuildWeaponOfAfterlife(f);
            var shamanHex = Phantom0085.BuildShamanHex(f, character);
            var familiar = Phantom0085.BuildMetaphysicalFamiliar(f);
            var divineBlessing = Phantom0085.BuildDivineBlessing(f, character, poolResource, out var improvedDivineBlessing);
            result.MetaphysicalArts = Phantom0085.BuildMetaphysicalArts(
                f,
                spiritualInterference,
                greaterSpiritualInterference,
                spiritSpell,
                dualBond,
                banefulManifestation,
                grimReaper,
                phantomFeat,
                possessObject,
                sizeIncrease,
                weaponOfAfterlife,
                shamanHex,
                familiar,
                divineBlessing,
                improvedDivineBlessing);

            // Phantom Recall.
            result.PhantomRecall = Phantom0085.BuildRecall(f, character);

            // Supreme Metaphysical Art (20): Potent Phantom or Internalized Emotion.
            result.SupremeMetaphysicalArt = Phantom0085.BuildSupremeMetaphysicalArt(f, character, phantomClass, emotions);

            // 显形 / 解消魅影（合并为单个状态切换按钮）。
            var manifestOrConfine = Phantom0085.BuildManifestOrConfine(f, character);
            var selectionAdd = selection.GetComponent<AddFacts>() ?? new AddFacts { name = "Spiritualist0085SelectionFacts" };
            if (selection.GetComponent<AddFacts>() == null)
                selection.ComponentsArray = selection.ComponentsArray.Concat(new BlueprintComponent[] { selectionAdd }).ToArray();
            Set(selectionAdd, "m_Facts", new[] { Ref<BlueprintUnitFactReference>(manifestOrConfine) });
            return result;
        }

        private static BlueprintProgression BuildEmotion(Phantom0085.FactoryShim f, BlueprintsCache cache,
            BlueprintCharacterClass character, BlueprintCharacterClass phantomClass,
            Spiritualist0085Ids.EmotionRow row, BlueprintAbilityResource poolResource, List<string> unavailable, BlueprintFeature identity)
        {
            var unit = Phantom0085.BuildUnit(f, cache, phantomClass, row);
            var archetype = Phantom0085.BuildArchetype(f, phantomClass, row);
            Phantom0085.AttachArchetype(f, unit, archetype, row, identity);

            // Spirit Spell (Metaphysical Art) SLAs at 1/7/9/16 costing 2 points from Metaphysical Pool.
            for (int i = 0; i < 4; i++)
            {
                var root = ResolveSla(cache, row.SlaGuids[i], row.SlaProviders[i], unavailable, row.Name);
                Phantom0085.ConvertToSpellLike(f, root, row.Name + "SpiritSpell" + i, character, StatType.Wisdom, poolResource, resourceCost: 2);
            }

            // Bonus Spells from emotional focus at 2/5/8/11/14/17 (circles 1-6).
            var bonusSpellLevels = new[] { 2, 5, 8, 11, 14, 17 };
            var bonusFeatures = new BlueprintFeature[6];
            for (int i = 0; i < 6; i++)
            {
                var spell = ResolveSla(cache, row.BonusSpellGuids[i], row.BonusSpellProviders[i], unavailable, row.Name + "Bonus" + (i + 1));
                if (spell == null) continue;
                var addKnown = new AddKnownSpell { name = "Spiritualist0085BonusSpell" + row.Name + (i + 1), SpellLevel = i + 1 };
                Set(addKnown, "m_CharacterClass", Ref<BlueprintCharacterClassReference>(character));
                Set(addKnown, "m_Spell", Ref<BlueprintAbilityReference>(spell));
                var spellName = spell.Name ?? spell.name;
                var bonusFeature = f.Feature(row.Name + "BonusSpell" + (i + 1), "专攻法术：" + spellName,
                    "在" + bonusSpellLevels[i] + "级时，唤魂师从她的魅影的情感羁绊中自动学会此额外法术（" + (i + 1) + "环）。",
                    addKnown);
                bonusFeature.ReapplyOnLevelUp = true;
                Set(bonusFeature, "m_DisplayName", Get(spell, "m_DisplayName"));
                Set(bonusFeature, "m_Icon", Get(spell, "m_Icon"));
                bonusFeatures[i] = bonusFeature;
            }

            // The private grant follows the companion owned by native AddPet.
            var petFeatures = Phantom0085.BuildEmotionFeatures(f, cache, character, phantomClass, row);
            var grants = petFeatures.Select(p => Phantom0085.GrantToPet(f, row.Name + "Grant" + p.name, p)).ToArray();

            List<LevelEntry> entriesList;
            if (row.Name == "Anger")
            {
                // Legendary Spiritualist Anger: 1 (StrengthFocus + SpiritRage), 4 (PowerfulStrike), 8 (AuraOfFury),
                // 12 (FerociousMien), 16 (ExpandedFury + 4 RagePowers), 20 (FuriousWail).
                var ragePowerSel = Phantom0085.BuildAngerRagePowerSelection(f, character, phantomClass, forMaster: false);
                entriesList = new List<LevelEntry>
                {
                    Entry(1, grants[0], grants[1]),
                    Entry(4, grants[2]),
                    Entry(8, grants[3]),
                    Entry(12, grants[4]),
                    Entry(16, grants[5], ragePowerSel, ragePowerSel, ragePowerSel, ragePowerSel),
                    Entry(20, grants[6])
                };
            }
            else if (row.Name == "Despair" || row.Name == "Hatred" || row.Name == "Zeal" || row.Name == "Fear")
            {
                // Legendary Spiritualist Despair / Hatred / Zeal / Fear: 1/4/8/12/16/20 cadence.
                entriesList = new List<LevelEntry>
                {
                    Entry(1, grants[0]),
                    Entry(4, grants[1]),
                    Entry(8, grants[2]),
                    Entry(12, grants[3]),
                    Entry(16, grants[4]),
                    Entry(20, grants[5])
                };
            }
            else if (row.Name == "Kindness")
            {
                // Legendary Spiritualist Kindness: 1/4/8/12(+4 mercies)/16/20 cadence.
                var mercy = Phantom0085.BuildKindnessMercySelection(f);
                entriesList = new List<LevelEntry>
                {
                    Entry(1, grants[0]),
                    Entry(4, grants[1]),
                    Entry(8, grants[2]),
                    Entry(12, grants[3], mercy, mercy, mercy, mercy),
                    Entry(16, grants[4]),
                    Entry(20, grants[5])
                };
            }
            else
            {
                entriesList = new List<LevelEntry>
                {
                    Entry(1, grants[0]),
                    Entry(7, grants[1]),
                    Entry(12, grants[2]),
                    Entry(17, grants[3])
                };
            }
            for (int i = 0; i < 6; i++)
            {
                if (bonusFeatures[i] == null) continue;
                var existing = entriesList.FirstOrDefault(e => e.Level == bonusSpellLevels[i]);
                if (existing != null)
                {
                    var list = ((List<BlueprintFeatureBaseReference>)Get(existing, "m_Features")).ToList();
                    list.Add(Ref<BlueprintFeatureBaseReference>(bonusFeatures[i]));
                    Set(existing, "m_Features", list);
                }
                else
                {
                    entriesList.Add(Entry(bonusSpellLevels[i], bonusFeatures[i]));
                }
            }
            entriesList = entriesList.OrderBy(e => e.Level).ToList();
            var groups = new List<UIGroup> { Group(grants) };
            var bonusGroup = bonusFeatures.Where(x => x != null).ToArray();
            if (bonusGroup.Length > 0) groups.Add(Group(bonusGroup));

            var progression = f.Progression(row.Name + "Emotion", "情感羁绊：" + Phantom0085.EmotionCn(row.Name), row.Description,
                entriesList.ToArray(),
                groups.ToArray());
            Set(progression, "m_Classes", new[] { new BlueprintProgression.ClassWithLevel { m_Class = Ref<BlueprintCharacterClassReference>(character) } });
            progression.IsClassFeature = true;
            progression.ReapplyOnLevelUp = true;
            CotWPresentation0099.ApplyIconSpec(progression, Phantom0085.EmotionIcon[row.Name]);

            // One native AddPet per emotion; context level branch reads the
            // committed Spiritualist level, destroy on remove. Auto-levelup stays
            // off on purpose: PhantomRuntime0085.PetLevelOverride banks experience
            // for the phantom so the level-up screen lets the player spend its
            // feat picks and skill ranks, exactly like an animal companion.
            var addPet = new AddPet { name = "Spiritualist0085AddPet" + row.Name, Type = Spiritualist0085Ids.PhantomPetType };
            Set(addPet, "m_Pet", Ref<BlueprintUnitReference>(unit));
            Set(addPet, "m_UseContextValueLevel", true);
            Set(addPet, "m_LevelContextValue", new ContextValue { ValueType = ContextValueType.Rank, ValueRank = AbilityRankType.Default });
            Set(addPet, "m_ForceAutoLevelup", false);
            Set(addPet, "m_DestroyPetOnDeactivate", true);
            Set(addPet, "m_LevelRank", null);
            Set(addPet, "m_UpgradeFeature", null);
            addPet.UpgradeLevel = 0;
            var link = new Phantom0085Link { name = "Spiritualist0085Link" + row.Name, Emotion = row.Name };
            var levelRank = new ContextRankConfig { name = "Spiritualist0085PetLevel" + row.Name };
            SetEnum(levelRank, "m_BaseValueType", "ClassLevel");
            SetEnum(levelRank, "m_Progression", "AsIs");
            Set(levelRank, "m_Class", new[] { Ref<BlueprintCharacterClassReference>(character) });
            progression.ComponentsArray = progression.ComponentsArray.Concat(new BlueprintComponent[]
            {
                addPet, link, levelRank
            }).ToArray();
            return progression;
        }
    }
}
