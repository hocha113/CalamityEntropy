using CalamityEntropy.Content.Items.Books;
using CalamityEntropy.Content.Items.Donator;
using CalamityEntropy.Content.Items.Donator.Ratziel;
using CalamityEntropy.Content.Items.Weapons;
using CalamityEntropy.Content.Items.Weapons.DustCarverBow;
using CalamityEntropy.Content.Items.Weapons.GrassSword;
using CalamityEntropy.Core.CalamityRef;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Core.Compat.CWRInflation
{
    internal enum CWRStage : byte
    {
        None = 0,
        S1_EarlyHM = 1,
        S2_Mech = 2,
        S3_Plantera = 3,
        S4_Golem = 4,
        S5_PreML = 5,
        S6_VoidDestroyer = 6,
        S7_SunMoon = 7,
        S8_Nihility = 8,
        S9_VoidSlimePre = 9,
        S10_CruiserPre = 10,
        S11_CruiserPost = 11,
        S12_Endgame = 12,
    }

    internal enum GrowthWeaponKind : byte
    {
        None = 0,
        Bramblecleave = 1,
        TlipocasScythe = 2,
        DustCarver = 3,
        Fooveria = 4,
        HorizonssKey = 5,
        Ratziel = 6,
    }

    internal enum DamageBucket : byte
    {
        Generic = 0,
        Melee = 1,
        Ranged = 2,
        Magic = 3,
        Summon = 4,
    }

    internal readonly record struct DualStage(CWRStage OwnStage, CWRStage CalStage)
    {
        public DualStage(CWRStage both) : this(both, both) { }
        public CWRStage Resolve() => CERef.Has ? CalStage : OwnStage;
    }

    internal readonly record struct ArmorPieceRule(
        int DefBonus,
        float DamageBonus,
        float CritBonus,
        DamageBucket Bucket = DamageBucket.Generic);

    internal readonly record struct ArmorSetRule(
        float DRBonus,
        int LifeBonus,
        float ExtraDamage = 0f,
        float ExtraCrit = 0f,
        int ExtraMinions = 0);

    internal readonly record struct AccessoryRule(
        int DefBonusOwn,
        int DefBonusCal,
        float DamageBonus,
        float CritBonus = 0f,
        int LifeBonus = 0,
        int ArmorPenBonus = 0,
        DamageBucket Bucket = DamageBucket.Generic)
    {
        public int ResolveDefBonus() => CERef.Has ? DefBonusCal : DefBonusOwn;
    }

    internal readonly record struct BossRule(
        float HpBaseMult,
        float ContactDmgMult,
        int DefenseBonus,
        bool OverridesScaling = false,
        bool ContactOverwrittenInAI = false,
        bool SkipsGameModeNPC = false);

    internal readonly record struct HostileProjRule(
        float Mult,
        bool ScalesWithProjModeMult);

    /// <summary>
    /// 100% 广度盘点数据表：涵盖全仓 194 件静态肉后/月后武器、6 件动态成长武器、9 套护甲（36 单件 + 套装奖励）、
    /// 38 件战斗饰品 + 2 件成长饰品、10 种弹药、42 种友方固定伤衍生弹幕、全 Boss/体节/召怪/休眠 Boss 与 58 类敌对弹幕规则。
    /// 运行时通过 item.type / npc.type / proj.type 懒缓存为 O(1) 整数查表，无每帧字符串匹配与反射开销。
    /// </summary>
    internal static class CWRInflationTable
    {
        // ============================================================
        // 1. 12 阶核心武器倍率 S_wpn(stage)（锚定 CE 武器整体略弱于同档 CWR：0.80×–0.94×）
        // ============================================================
        public static float WeaponMult(CWRStage stage) => stage switch {
            CWRStage.S1_EarlyHM => 1.15f,
            CWRStage.S2_Mech => 1.75f,
            CWRStage.S3_Plantera => 1.85f,
            CWRStage.S4_Golem => 1.75f,
            CWRStage.S5_PreML => 1.40f,
            CWRStage.S6_VoidDestroyer => 3.30f,
            CWRStage.S7_SunMoon => 3.75f,
            CWRStage.S8_Nihility => 3.45f,
            CWRStage.S9_VoidSlimePre => 3.60f,
            CWRStage.S10_CruiserPre => 3.85f,
            CWRStage.S11_CruiserPost => 2.00f,
            CWRStage.S12_Endgame => 1.15f,
            _ => 1.00f,
        };

        /// <summary>
        /// 职业跨模组适配系数：
        /// - 远程(0.72×)：抵消 CWR 远程饰品(MyriadCase/ClairvoyantEye)与弹药的高乘区，防止 CE 弓枪混穿反超 CWR 1.7×–4.3×；
        /// - 近战(0.90×) / 法师(0.92×)：保持在同档 CWR 武器正下方（0.82×–0.94×）；
        /// - 熵之书(1.45×)：补回空书/4书签基线差距；
        /// - 召唤(S6–S8 1.05× / S10–S12 1.18×)：防止整体下调后召唤坠落至 0.5× 以下。
        /// </summary>
        public static float ClassWeaponFactor(Item item, CWRStage stage) {
            if (stage < CWRStage.S6_VoidDestroyer) {
                return 1f;
            }
            if (item.ModItem is EntropyBook) {
                return 1.45f;
            }
            DamageClass dc = item.DamageType;
            if (dc == DamageClass.Ranged || dc.CountsAsClass(DamageClass.Ranged)) {
                return 0.72f;
            }
            if (dc == DamageClass.Summon || dc == DamageClass.SummonMeleeSpeed || dc.CountsAsClass(DamageClass.Summon)) {
                return stage >= CWRStage.S10_CruiserPre ? 1.18f : 1.05f;
            }
            if (dc == DamageClass.Melee || dc == DamageClass.MeleeNoSpeed || dc.CountsAsClass(DamageClass.Melee)) {
                return 0.90f;
            }
            if (dc == DamageClass.Magic || dc.CountsAsClass(DamageClass.Magic)) {
                return 0.92f;
            }
            return 0.92f;
        }

        // 少数高频多段武器在 CWR 远程/近战乘区下易触发异常叠加，做单品压峰保持略弱于同档 CWR
        private static readonly Dictionary<string, float> WeaponOutlierCaps = new(StringComparer.Ordinal) {
            ["Oblivion"] = 0.40f,
            ["EventideSniper"] = 0.65f,
            ["SpacetimeRift"] = 0.75f,
            ["Neltharion"] = 0.68f,
            ["Erebodrepanon"] = 0.78f,
            ["VoidMK2"] = 0.88f,
            ["VoidElectricField"] = 0.76f,
            ["Moonrise"] = 0.82f,
            ["SolarStorm"] = 0.80f,
            ["Gungnir"] = 0.82f,
            ["Requiem"] = 0.90f,
            ["Zyphros"] = 0.90f,
            ["VoidAnnihilate"] = 0.88f,
        };

        // ============================================================
        // 2. 194 件静态肉后/月后武器（双配方按 CERef.Has 自动选真实档位；FetalDream 百分比伤豁免）
        // ============================================================
        private static readonly Dictionary<string, DualStage> WeaponStages = new(StringComparer.Ordinal) {
            ["AbyssFractal"] = new(CWRStage.S4_Golem),
            ["AbyssalDragon"] = new(CWRStage.S11_CruiserPost),
            ["AbyssalPiercer"] = new(CWRStage.S1_EarlyHM),
            ["AetherRay"] = new(CWRStage.S10_CruiserPre),
            ["Amnesty"] = new(CWRStage.S9_VoidSlimePre),
            ["AncientPaladinWhip"] = new(CWRStage.S7_SunMoon),
            ["AncientSharkbiteStaff"] = new(CWRStage.S4_Golem),
            ["AntiVoid"] = new(CWRStage.S8_Nihility),
            ["Apeirokyklos"] = new(CWRStage.S12_Endgame),
            ["ArbitratorII"] = new(CWRStage.S5_PreML),
            ["AshTranscript"] = new(CWRStage.S8_Nihility),
            ["AzafureAntiaircraftGun"] = new(CWRStage.S5_PreML),
            ["AzafureEKatana"] = new(CWRStage.S1_EarlyHM),
            ["AzafureElectrocauteryWand"] = new(CWRStage.S2_Mech),
            ["AzafureFurnace"] = new(CWRStage.S3_Plantera),
            ["AzafureImperialGuardMachineGun"] = new(CWRStage.S1_EarlyHM),
            ["AzafureLightMachineGun"] = new(CWRStage.S2_Mech),
            ["AzafurePeaceKey"] = new(CWRStage.S6_VoidDestroyer, CWRStage.S5_PreML),
            ["AzafurePioneerCannon"] = new(CWRStage.S8_Nihility),
            ["AzafureProtectiveCannon"] = new(CWRStage.S3_Plantera, CWRStage.S2_Mech),
            ["AzafureStandardShotgun"] = new(CWRStage.S3_Plantera),
            ["AzafureSupportRemote"] = new(CWRStage.S1_EarlyHM),
            ["AzafureSurgeRod"] = new(CWRStage.S1_EarlyHM),
            ["AzafureSwirlblade"] = new(CWRStage.S2_Mech),
            ["AzafureTacticalRadio"] = new(CWRStage.S2_Mech),
            ["AzafureWarSatelliteAuthorizationKey"] = new(CWRStage.S5_PreML),
            ["BaXingChong"] = new(CWRStage.S12_Endgame),
            ["BlazingSwirlblade"] = new(CWRStage.S8_Nihility),
            ["BloodforgedEmber"] = new(CWRStage.S12_Endgame),
            ["BottledFissure"] = new(CWRStage.S11_CruiserPost),
            ["BottledStarlightCocoon"] = new(CWRStage.S3_Plantera),
            ["BrilliantFractal"] = new(CWRStage.S2_Mech),
            ["BuriedSun"] = new(CWRStage.S5_PreML),
            ["BurntLostClassics"] = new(CWRStage.S3_Plantera),
            ["CelestialSlimeStaff"] = new(CWRStage.S10_CruiserPre),
            ["ChurchDefender"] = new(CWRStage.S7_SunMoon),
            ["Constellation"] = new(CWRStage.S7_SunMoon),
            ["ControlTerminal"] = new(CWRStage.S11_CruiserPost, CWRStage.S12_Endgame),
            ["CosmicBlessing"] = new(CWRStage.S9_VoidSlimePre),
            ["Crave"] = new(CWRStage.S2_Mech),
            ["CrossBorderPursuit"] = new(CWRStage.S11_CruiserPost),
            ["Crystedge"] = new(CWRStage.S1_EarlyHM),
            ["DarkBlade"] = new(CWRStage.S1_EarlyHM),
            ["DarkScripture"] = new(CWRStage.S2_Mech),
            ["Dawnlight"] = new(CWRStage.S7_SunMoon),
            ["Daylight"] = new(CWRStage.S1_EarlyHM),
            ["DedicatedOracle"] = new(CWRStage.S5_PreML),
            ["DefiledExcalibur"] = new(CWRStage.S6_VoidDestroyer),
            ["Depletion"] = new(CWRStage.S7_SunMoon),
            ["DimNova"] = new(CWRStage.S10_CruiserPre),
            ["DivineRadience"] = new(CWRStage.S1_EarlyHM),
            ["ElegyOfSouls"] = new(CWRStage.S7_SunMoon),
            ["ElementalFractal"] = new(CWRStage.S6_VoidDestroyer),
            ["EmbraceWhip"] = new(CWRStage.S7_SunMoon),
            ["EndlessAbyss"] = new(CWRStage.S11_CruiserPost),
            ["EnslavedStar"] = new(CWRStage.S5_PreML),
            ["Erebodrepanon"] = new(CWRStage.S12_Endgame),
            ["Euangelion"] = new(CWRStage.S6_VoidDestroyer, CWRStage.S7_SunMoon),
            ["EventHorizon"] = new(CWRStage.S10_CruiserPre),
            ["EventideSniper"] = new(CWRStage.S8_Nihility),
            ["ExergySwirlblade"] = new(CWRStage.S6_VoidDestroyer, CWRStage.S5_PreML),
            ["EyeOfOtherside"] = new(CWRStage.S8_Nihility),
            ["Filthless"] = new(CWRStage.S8_Nihility),
            ["FinalFractal"] = new(CWRStage.S12_Endgame),
            ["FishherdUrn"] = new(CWRStage.S7_SunMoon),
            ["FoamPounder"] = new(CWRStage.S7_SunMoon),
            ["ForeseeWhip"] = new(CWRStage.S5_PreML),
            ["FrailMissile"] = new(CWRStage.S1_EarlyHM),
            ["FrostboundCage"] = new(CWRStage.S1_EarlyHM),
            ["GelstarBlade"] = new(CWRStage.S10_CruiserPre),
            ["GhostdomWhisper"] = new(CWRStage.S11_CruiserPost),
            ["GlacierSwirlblade"] = new(CWRStage.S2_Mech),
            ["GoldbowSilvershot"] = new(CWRStage.S7_SunMoon),
            ["Gungnir"] = new(CWRStage.S10_CruiserPre, CWRStage.S9_VoidSlimePre),
            ["HadopelagicEchoII"] = new(CWRStage.S12_Endgame),
            ["HowlingCannon"] = new(CWRStage.S9_VoidSlimePre),
            ["Knightmare"] = new(CWRStage.S11_CruiserPost),
            ["LashingBramblerod"] = new(CWRStage.S3_Plantera),
            ["LightDarkDragonDagger"] = new(CWRStage.S4_Golem),
            ["LightWisper"] = new(CWRStage.S11_CruiserPost),
            ["Luminar"] = new(CWRStage.S3_Plantera),
            ["LunarPlank"] = new(CWRStage.S3_Plantera),
            ["Malign"] = new(CWRStage.S4_Golem),
            ["ManmadeCalamity"] = new(CWRStage.S8_Nihility),
            ["MassPoint"] = new(CWRStage.S10_CruiserPre),
            ["MatterDissociationSpear"] = new(CWRStage.S6_VoidDestroyer),
            ["MechanicalChainsaw"] = new(CWRStage.S1_EarlyHM),
            ["MechanicalTransmitter"] = new(CWRStage.S2_Mech),
            ["Mercy"] = new(CWRStage.S12_Endgame),
            ["MiracleWreckage"] = new(CWRStage.S12_Endgame),
            ["MoonlightCore"] = new(CWRStage.S6_VoidDestroyer),
            ["Moonrise"] = new(CWRStage.S7_SunMoon),
            ["MutantBulb"] = new(CWRStage.S3_Plantera),
            ["NebulaVortexStaff"] = new(CWRStage.S7_SunMoon),
            ["NecromancerPrimer"] = new(CWRStage.S7_SunMoon),
            ["Neltharion"] = new(CWRStage.S11_CruiserPost, CWRStage.S12_Endgame),
            ["Nemesis"] = new(CWRStage.S12_Endgame),
            ["NetherRift"] = new(CWRStage.S11_CruiserPost),
            ["NightEpic"] = new(CWRStage.S5_PreML),
            ["NightProjection"] = new(CWRStage.S5_PreML),
            ["NightSpiritStaff"] = new(CWRStage.S8_Nihility),
            ["NihilityBacteriophageWand"] = new(CWRStage.S8_Nihility),
            ["NoontideRapier"] = new(CWRStage.S7_SunMoon),
            ["Nyxolithraken"] = new(CWRStage.S12_Endgame),
            ["Oblivion"] = new(CWRStage.S8_Nihility),
            ["OblivionThresher"] = new(CWRStage.S11_CruiserPost),
            ["OldHeroBlade"] = new(CWRStage.S11_CruiserPost),
            ["OrbitBow"] = new(CWRStage.S10_CruiserPre),
            ["OverloadLunar"] = new(CWRStage.S6_VoidDestroyer),
            ["Pardon"] = new(CWRStage.S5_PreML),
            ["PhantomPlanetKillerEngine"] = new(CWRStage.S11_CruiserPost),
            ["PhoenixBreath"] = new(CWRStage.S10_CruiserPre),
            ["Pioneer"] = new(CWRStage.S9_VoidSlimePre, CWRStage.S10_CruiserPre),
            ["PlunderBlaze"] = new(CWRStage.S6_VoidDestroyer),
            ["PowerOfTyrant"] = new(CWRStage.S11_CruiserPost),
            ["PrayerlightLance"] = new(CWRStage.S7_SunMoon),
            ["PressureEsoterica"] = new(CWRStage.S4_Golem),
            ["PrisonOfPermafrost"] = new(CWRStage.S7_SunMoon, CWRStage.S10_CruiserPre),
            ["Prominence"] = new(CWRStage.S6_VoidDestroyer),
            ["ProphecyFlyingKnife"] = new(CWRStage.S5_PreML),
            ["ProphecyMasterpiece"] = new(CWRStage.S5_PreML),
            ["PulsarStaff"] = new(CWRStage.S10_CruiserPre),
            ["RailPulseBow"] = new(CWRStage.S1_EarlyHM),
            ["Redemption"] = new(CWRStage.S11_CruiserPost, CWRStage.S10_CruiserPre),
            ["RedemptionBible"] = new(CWRStage.S2_Mech),
            ["Requiem"] = new(CWRStage.S10_CruiserPre),
            ["Revelation"] = new(CWRStage.S5_PreML),
            ["RuneMachineGun"] = new(CWRStage.S5_PreML),
            ["RuneSong"] = new(CWRStage.S5_PreML),
            ["RunicSwirlblade"] = new(CWRStage.S4_Golem),
            ["SacredStone"] = new(CWRStage.S7_SunMoon),
            ["SandseaConqueror"] = new(CWRStage.S4_Golem),
            ["SandstormBow"] = new(CWRStage.S4_Golem),
            ["SatelliteStaff"] = new(CWRStage.S10_CruiserPre),
            ["SawofMacrocosm"] = new(CWRStage.S9_VoidSlimePre),
            ["ScorchingShoot"] = new(CWRStage.S10_CruiserPre),
            ["SelenbiteVolume"] = new(CWRStage.S8_Nihility),
            ["ShadewindLance"] = new(CWRStage.S11_CruiserPost),
            ["ShadowOfVoid"] = new(CWRStage.S12_Endgame),
            ["SharkSquadStaff"] = new(CWRStage.S4_Golem),
            ["Silence"] = new(CWRStage.S11_CruiserPost),
            ["Silentpeak"] = new(CWRStage.S12_Endgame),
            ["SingularityRod"] = new(CWRStage.S10_CruiserPre),
            ["SolarStorm"] = new(CWRStage.S7_SunMoon, CWRStage.S10_CruiserPre),
            ["SorrowMirror"] = new(CWRStage.S7_SunMoon),
            ["SpacetimeRift"] = new(CWRStage.S10_CruiserPre),
            ["SpearOfRadiance"] = new(CWRStage.S3_Plantera),
            ["SpiritBanner"] = new(CWRStage.S5_PreML),
            ["SpiritFractal"] = new(CWRStage.S8_Nihility),
            ["StarBlessing"] = new(CWRStage.S10_CruiserPre),
            ["StarBreaker"] = new(CWRStage.S12_Endgame),
            ["StarDance"] = new(CWRStage.S10_CruiserPre),
            ["StarSootInjector"] = new(CWRStage.S3_Plantera),
            ["StarlessNight"] = new(CWRStage.S8_Nihility),
            ["StarlitFractal"] = new(CWRStage.S5_PreML),
            ["StarlitPiercer"] = new(CWRStage.S3_Plantera),
            ["StarmoonShark"] = new(CWRStage.S7_SunMoon),
            ["Starpiercer"] = new(CWRStage.S10_CruiserPre),
            ["StarryNight"] = new(CWRStage.S7_SunMoon),
            ["StellarFury"] = new(CWRStage.S10_CruiserPre),
            ["Struggle"] = new(CWRStage.S3_Plantera),
            ["SunAloft"] = new(CWRStage.S7_SunMoon),
            ["SweetRainStaff"] = new(CWRStage.S4_Golem),
            ["TabooVolume"] = new(CWRStage.S12_Endgame),
            ["TheBeginingAndTheEnd"] = new(CWRStage.S12_Endgame),
            ["TheDeadCut"] = new(CWRStage.S6_VoidDestroyer, CWRStage.S8_Nihility),
            ["TheFilthyContractWithMammon"] = new(CWRStage.S11_CruiserPost),
            ["TrueMoonlightSword"] = new(CWRStage.S3_Plantera),
            ["TwinDragonsPearl"] = new(CWRStage.S7_SunMoon),
            ["Typhoon"] = new(CWRStage.S7_SunMoon),
            ["UrnOfSouls"] = new(CWRStage.S5_PreML),
            ["Vitalfeather"] = new(CWRStage.S7_SunMoon),
            ["VoidAnnihilate"] = new(CWRStage.S11_CruiserPost),
            ["VoidBlade"] = new(CWRStage.S1_EarlyHM),
            ["VoidDevastator"] = new(CWRStage.S11_CruiserPost),
            ["VoidDroneRemote"] = new(CWRStage.S6_VoidDestroyer),
            ["VoidEcho"] = new(CWRStage.S11_CruiserPost),
            ["VoidElectricField"] = new(CWRStage.S6_VoidDestroyer),
            ["VoidFractal"] = new(CWRStage.S11_CruiserPost),
            ["VoidMK2"] = new(CWRStage.S6_VoidDestroyer),
            ["VoidMonument"] = new(CWRStage.None, CWRStage.S4_Golem),
            ["VoidOde"] = new(CWRStage.S11_CruiserPost),
            ["VoidPathology"] = new(CWRStage.S8_Nihility),
            ["VoidRelics"] = new(CWRStage.S11_CruiserPost),
            ["Voidseeker"] = new(CWRStage.S8_Nihility),
            ["Voidshade"] = new(CWRStage.S1_EarlyHM),
            ["WhipOfService"] = new(CWRStage.S1_EarlyHM),
            ["WindOfUndertaker"] = new(CWRStage.S11_CruiserPost),
            ["WingsOfHush"] = new(CWRStage.S11_CruiserPost),
            ["Xytheron"] = new(CWRStage.S12_Endgame),
            ["YoungMaster"] = new(CWRStage.S2_Mech),
            ["Ystralyn"] = new(CWRStage.S12_Endgame),
            ["Zeal"] = new(CWRStage.S6_VoidDestroyer),
            ["Zyphros"] = new(CWRStage.S12_Endgame),
        };

        // ============================================================
        // 3. 6 件动态成长武器（实时按当前成长等级映射阶段倍率，避免覆写 Item.damage 冲突）
        // ============================================================
        private static readonly Dictionary<string, GrowthWeaponKind> GrowthWeapons = new(StringComparer.Ordinal) {
            ["Bramblecleave"] = GrowthWeaponKind.Bramblecleave,
            ["TlipocasScythe"] = GrowthWeaponKind.TlipocasScythe,
            ["DustCarver"] = GrowthWeaponKind.DustCarver,
            ["Fooveria"] = GrowthWeaponKind.Fooveria,
            ["HorizonssKey"] = GrowthWeaponKind.HorizonssKey,
            ["Ratziel"] = GrowthWeaponKind.Ratziel,
        };

        public static float GetGrowthWeaponMult(GrowthWeaponKind kind) {
            switch (kind) {
                case GrowthWeaponKind.Bramblecleave: {
                    if (!CERef.Has) {
                        // 独立版固定 dmg=340（约 T8 档）
                        return WeaponMult(CWRStage.S8_Nihility);
                    }
                    int lv = Bramblecleave.GetLevel();
                    return WeaponMult(lv switch {
                        <= 4 => CWRStage.None,
                        5 => CWRStage.S1_EarlyHM,
                        6 => CWRStage.S2_Mech,
                        7 => CWRStage.S3_Plantera,
                        8 => CWRStage.S4_Golem,
                        9 => CWRStage.S6_VoidDestroyer,
                        10 => CWRStage.S7_SunMoon,
                        11 => CWRStage.S8_Nihility,
                        12 => CWRStage.S10_CruiserPre,
                        13 or 14 => CWRStage.S11_CruiserPost,
                        _ => CWRStage.S12_Endgame,
                    });
                }
                case GrowthWeaponKind.TlipocasScythe: {
                    if (!CERef.Has) {
                        // 独立版以褪色符石合成，固定终局 T11b
                        return WeaponMult(CWRStage.S12_Endgame);
                    }
                    int lv = TlipocasScythe.GetLevel();
                    return WeaponMult(lv switch {
                        <= 3 => CWRStage.None,
                        4 => CWRStage.S1_EarlyHM,
                        5 => CWRStage.S2_Mech,
                        6 => CWRStage.S4_Golem,
                        7 or 8 => CWRStage.S5_PreML,
                        9 => CWRStage.S6_VoidDestroyer,
                        10 => CWRStage.S7_SunMoon,
                        11 => CWRStage.S8_Nihility,
                        12 => CWRStage.S10_CruiserPre,
                        13 or 14 => CWRStage.S11_CruiserPost,
                        _ => CWRStage.S12_Endgame,
                    });
                }
                case GrowthWeaponKind.DustCarver: {
                    if (!CERef.Has) {
                        // 独立版以褪色符石合成，固定 SoloLevel=15（T11b）
                        return WeaponMult(CWRStage.S12_Endgame);
                    }
                    int lv = DustCarver.GetLevel();
                    return WeaponMult(lv switch {
                        <= 3 => CWRStage.None,
                        4 => CWRStage.S1_EarlyHM,
                        5 => CWRStage.S2_Mech,
                        6 => CWRStage.S3_Plantera,
                        7 => CWRStage.S4_Golem,
                        8 => CWRStage.S5_PreML,
                        9 => CWRStage.S6_VoidDestroyer,
                        10 => CWRStage.S7_SunMoon,
                        11 => CWRStage.S8_Nihility,
                        12 => CWRStage.S10_CruiserPre,
                        13 or 14 => CWRStage.S11_CruiserPost,
                        _ => CWRStage.S12_Endgame,
                    });
                }
                case GrowthWeaponKind.Fooveria: {
                    int lv = Fooveria.GetLevel();
                    if (!CERef.Has) {
                        return WeaponMult(lv switch {
                            <= 3 => CWRStage.None,
                            4 => CWRStage.S1_EarlyHM,
                            5 => CWRStage.S3_Plantera,
                            6 => CWRStage.S4_Golem,
                            7 => CWRStage.S6_VoidDestroyer,
                            8 => CWRStage.S8_Nihility,
                            _ => CWRStage.S12_Endgame,
                        });
                    }
                    return WeaponMult(lv switch {
                        <= 4 => CWRStage.None,
                        5 => CWRStage.S1_EarlyHM,
                        6 => CWRStage.S2_Mech,
                        7 => CWRStage.S3_Plantera,
                        8 => CWRStage.S4_Golem,
                        9 => CWRStage.S6_VoidDestroyer,
                        10 => CWRStage.S7_SunMoon,
                        11 => CWRStage.S8_Nihility,
                        12 => CWRStage.S10_CruiserPre,
                        13 or 14 => CWRStage.S11_CruiserPost,
                        _ => CWRStage.S12_Endgame,
                    });
                }
                case GrowthWeaponKind.HorizonssKey: {
                    int lv = HorizonssKey.getLevel();
                    CWRStage stage = lv switch {
                        <= 5 => CWRStage.None,
                        6 or 7 => CWRStage.S1_EarlyHM,
                        8 => CWRStage.S2_Mech,
                        9 => CWRStage.S3_Plantera,
                        10 => CWRStage.S4_Golem,
                        11 => CWRStage.S5_PreML,
                        12 => CWRStage.S6_VoidDestroyer,
                        13 => CWRStage.S7_SunMoon,
                        14 or 15 => CWRStage.S8_Nihility,
                        16 => CWRStage.S10_CruiserPre,
                        17 or 18 => CWRStage.S11_CruiserPost,
                        _ => CWRStage.S12_Endgame,
                    };
                    float mult = WeaponMult(stage);
                    // HorizonssKey 源码在 CERef.Has 时已自带 CalDamageMult = 2f，防双乘
                    if (CERef.Has && mult > 1f) {
                        mult = Math.Max(1f, mult / 1.8f);
                    }
                    return mult;
                }
                case GrowthWeaponKind.Ratziel: {
                    int lv = Ratziel.Level();
                    return WeaponMult(lv switch {
                        <= 3 => CWRStage.None,
                        4 => CWRStage.S1_EarlyHM,
                        5 => CWRStage.S2_Mech,
                        6 => CWRStage.S3_Plantera,
                        7 => CWRStage.S6_VoidDestroyer,
                        8 => CWRStage.S8_Nihility,
                        9 => CWRStage.S10_CruiserPre,
                        _ => CWRStage.S11_CruiserPost,
                    });
                }
                default:
                    return 1f;
            }
        }

        // ============================================================
        // 4. 10 种肉后/月后弹药
        // ============================================================
        private static readonly Dictionary<string, CWRStage> AmmoStages = new(StringComparer.Ordinal) {
            ["CondensedBullet"] = CWRStage.S1_EarlyHM,
            ["AzafureMissile"] = CWRStage.S1_EarlyHM,
            ["HallowedMissile"] = CWRStage.S2_Mech,
            ["ClusterMissile"] = CWRStage.S5_PreML,
            ["MoonstarArrow"] = CWRStage.S7_SunMoon,
            ["MoonstarBullet"] = CWRStage.S7_SunMoon,
            ["SunflareBullet"] = CWRStage.S7_SunMoon,
            ["AnnihilateArrow"] = CWRStage.S11_CruiserPost,
            ["NegentropyBullet"] = CWRStage.S11_CruiserPost,
            ["GodSlayerRocket"] = CWRStage.S11_CruiserPost,
        };

        // ============================================================
        // 5. 全部 9 套肉后/月后护甲（36 单件防/增伤/暴击 + 套装 DR/血量）
        // ============================================================
        private static readonly Dictionary<string, ArmorPieceRule> ArmorPieces = new(StringComparer.Ordinal) {
            // S3: AzafureSteamKnight (37 -> 47 def, +6% dmg)
            ["AzafureSteamKnightHelmet"] = new(3, 0.02f, 0f),
            ["AzafureSteamKnightArmor"] = new(4, 0.02f, 0f),
            ["AzafureSteamKnightLeggings"] = new(3, 0.02f, 0f),

            // S6: AcropolisHeavy (64 -> 80 def, +10% dmg)
            ["AcropolisHeavyHelmet"] = new(5, 0.04f, 0f),
            ["AcropolisHeavyArmor"] = new(6, 0.03f, 0f),
            ["AcropolisHeavyLegArmor"] = new(5, 0.03f, 0f),

            // S7: Sunblaze (106/78 -> 136/104 def, +20% dmg, +6% crit; 对齐 CWR 虚空之眼/天穹前期防线)
            ["SunblazeWarHelm"] = new(12, 0.08f, 2f, DamageBucket.Melee),
            ["SunblazeHood"] = new(6, 0.08f, 0f, DamageBucket.Summon),
            ["SunblazeBreastplate"] = new(10, 0.06f, 2f),
            ["SunblazeLeggings"] = new(8, 0.06f, 2f),

            // S7: Starmoon (92/86 -> 122/114 def, +20% dmg, +6% crit)
            ["StarmoonLightHelm"] = new(12, 0.08f, 2f, DamageBucket.Ranged),
            ["StarmoonWizardHat"] = new(10, 0.08f, 2f, DamageBucket.Magic),
            ["StarmoonBreastplate"] = new(10, 0.06f, 2f),
            ["StarmoonLeggings"] = new(8, 0.06f, 2f),

            // S8: Chaotic (对齐 CWR SkyBastion ~180 总防, +16% dmg, +2% crit)
            ["ChaoticHelmet"] = new(12, 0.06f, 2f),
            ["ChaoticBodyArmor"] = new(14, 0.05f, 0f),
            ["ChaoticLeggings"] = new(12, 0.05f, 0f),

            // S8: VoidEater (带护盾, +18% dmg, +2% crit)
            ["VoidEaterHelmet"] = new(10, 0.06f, 2f),
            ["VoidEaterBodyArmor"] = new(12, 0.06f, 0f),
            ["VoidEaterLeggings"] = new(10, 0.06f, 0f),

            // S10: Interstellar (对齐 CWR Skywatch 243 总防与 700 HP, 避免高暴击叠加碾压混穿)
            ["InterstellarWarriorHelm"] = new(10, 0.04f, 0f, DamageBucket.Melee),
            ["InterstellarAnnihilatorHelmet"] = new(6, 0.04f, 0f, DamageBucket.Ranged),
            ["InterstellarBardHat"] = new(4, 0.04f, 0f, DamageBucket.Magic),
            ["InterstellarSeerMask"] = new(2, 0.04f, 0f, DamageBucket.Summon),
            ["InterstellarVoyagerBreastplate"] = new(10, 0.04f, 0f),
            ["InterstellarVoyagerLeggings"] = new(6, 0.04f, 0f),

            // S11: VoidFaquir (对齐 CWR Zhulong 317 总防, +16% dmg, +0% crit)
            ["VoidFaquirDevourerHelm"] = new(36, 0.06f, 0f, DamageBucket.Melee),
            ["VoidFaquirShadowHelm"] = new(30, 0.06f, 0f, DamageBucket.Ranged),
            ["VoidFaquirCosmosHood"] = new(26, 0.06f, 0f, DamageBucket.Magic),
            ["VoidFaquirEvokerHelm"] = new(22, 0.06f, 0f, DamageBucket.Summon),
            ["VoidFaquirLurkerMask"] = new(24, 0.06f, 0f, DamageBucket.Generic),
            ["VoidFaquirBodyArmor"] = new(34, 0.05f, 0f),
            ["VoidFaquirCuises"] = new(28, 0.05f, 0f),

            // S12: Marivinium (总防 700 齐平 Kunpeng 703；增伤收至 +88%，补 4 召唤栏使其成为真正的终局全职通用甲)
            ["MariviniumHelmet"] = new(150, 0.30f, 3f),
            ["MariviniumBodyArmor"] = new(180, 0.30f, 3f),
            ["MariviniumLeggings"] = new(150, 0.28f, 2f),
        };

        private static readonly Dictionary<string, ArmorSetRule> ArmorSets = new(StringComparer.Ordinal) {
            // 套装增益只锁在整套 CE 护甲上：让纯 CE 穿戴输出齐平 CWR（~0.80–0.92×），同时绝不泄漏到跨模组贪心混搭！
            ["CWR_AcropolisHeavy"] = new(0.04f, 0, 0.06f, 0f),
            ["CWR_Sunblaze"] = new(0.08f, 0, 0.12f, 4f),
            ["CWR_Starmoon"] = new(0.08f, 0, 0.18f, 6f),
            ["CWR_Chaotic"] = new(0.10f, 0, 0.14f, 4f),
            ["CWR_VoidEater"] = new(0.08f, 0, 0.14f, 4f),
            ["CWR_Interstellar"] = new(0.12f, 0, 0.22f, 6f),
            ["CWR_VoidFaquir"] = new(0.16f, 40, 0.24f, 6f, 2),
            ["CWR_Marivinium"] = new(0.24f, 80, 0.36f, 10f, 5),
        };

        public static string MatchArmorSetKey(string head, string body, string legs) {
            if (head == "AcropolisHeavyHelmet" && body == "AcropolisHeavyArmor" && legs == "AcropolisHeavyLegArmor")
                return "CWR_AcropolisHeavy";
            if ((head == "SunblazeWarHelm" || head == "SunblazeHood") && body == "SunblazeBreastplate" && legs == "SunblazeLeggings")
                return "CWR_Sunblaze";
            if ((head == "StarmoonLightHelm" || head == "StarmoonWizardHat") && body == "StarmoonBreastplate" && legs == "StarmoonLeggings")
                return "CWR_Starmoon";
            if (head == "ChaoticHelmet" && body == "ChaoticBodyArmor" && legs == "ChaoticLeggings")
                return "CWR_Chaotic";
            if (head == "VoidEaterHelmet" && body == "VoidEaterBodyArmor" && legs == "VoidEaterLeggings")
                return "CWR_VoidEater";
            if ((head == "InterstellarWarriorHelm" || head == "InterstellarAnnihilatorHelmet"
                || head == "InterstellarBardHat" || head == "InterstellarSeerMask")
                && body == "InterstellarVoyagerBreastplate" && legs == "InterstellarVoyagerLeggings")
                return "CWR_Interstellar";
            if ((head == "VoidFaquirDevourerHelm" || head == "VoidFaquirShadowHelm"
                || head == "VoidFaquirCosmosHood" || head == "VoidFaquirEvokerHelm"
                || head == "VoidFaquirLurkerMask")
                && body == "VoidFaquirBodyArmor" && legs == "VoidFaquirCuises")
                return "CWR_VoidFaquir";
            if (head == "MariviniumHelmet" && body == "MariviniumBodyArmor" && legs == "MariviniumLeggings")
                return "CWR_Marivinium";
            return "";
        }

        // ============================================================
        // 6. 肉后/月后战斗饰品（补防/增伤/暴击/生命/穿甲；防 OdinsRefuge / CelestialChronometer 双补）
        // ============================================================
        private static readonly Dictionary<string, AccessoryRule> Accessories = new(StringComparer.Ordinal) {
            // S2-S5 HM
            ["LurkersCharm"] = new(2, 2, 0.04f),
            ["ThiefsPocketwatchOfEclipse"] = new(2, 2, 0.05f),
            ["DesertGladiatorNecklace"] = new(0, 0, 0.05f, 0f, 0, 10),
            ["WorshipRelic"] = new(0, 0, 0.05f, 3f),
            ["ForeseeOrb"] = new(0, 0, 0.06f),
            ["PlagueInternalCombustionEngine"] = new(4, 4, 0.05f),
            ["AzafureDriverCore"] = new(6, 6, 0.04f),
            ["SacrificalMask"] = new(0, 0, 0.05f),

            // S6-S7 Post-ML / Aftermath（近战/通用轻补防贪心混搭爆炸；远程/法师/召唤专精饰品适度补强以对齐 CWR 万象盒/法召乘区）
            ["Godhead"] = new(0, 0, 0.04f, 0f, 0, 15),
            ["DaybreakAegis"] = new(12, 12, 0.03f, 0f, 0, 0, DamageBucket.Melee),
            ["HarmonyPact"] = new(0, 0, 0.10f, 4f, 0, 0, DamageBucket.Magic),
            ["HolyBracelet"] = new(0, 0, 0.10f, 0f, 0, 0, DamageBucket.Summon),
            ["OmniEmblem"] = new(0, 0, 0.04f),
            ["StarspiritQuiver"] = new(0, 0, 0.10f, 4f, 0, 0, DamageBucket.Ranged),
            ["CelestialRing"] = new(8, 8, 0.04f, 0f),

            // S8 Nihility
            ["VoidCore"] = new(8, 8, 0.03f),
            ["NihilityShell"] = new(0, 0, 0.02f, 0f),

            // S10 VoidSlime / Aftermath upgrades（近战轻补防与 CWR 阎王账混穿破 1.35×；远/法/召专精饰品补回与 CWR 专精饰品落差）
            ["MarksmansHeart"] = new(0, 0, 0.12f, 6f, 0, 0, DamageBucket.Ranged),
            ["NightKnightSash"] = new(4, 4, 0.14f, 0f, 0, 0, DamageBucket.Summon),
            ["NullBloom"] = new(0, 0, 0.12f, 4f, 0, 0, DamageBucket.Magic),
            ["VoidflameGauntlet"] = new(4, 4, 0.02f, 0f, 0, 0, DamageBucket.Melee),

            // S11 Cruiser / Decks
            ["HolyMoonlight"] = new(0, 0, 0.10f, 4f, 0, 0, DamageBucket.Magic),
            ["TalismanOfTheAzureAbyss"] = new(4, 4, 0.02f),
            ["MawOfTheVoid"] = new(0, 0, 0.03f),
            ["HeartOfStorm"] = new(0, 0, 0.03f),
            ["TheRevelation"] = new(0, 0, 0.02f),
            // OdinsRefuge: 独立 18 防 -> 32 (+14)，灾厄已自带 24 防 -> 34 (+10)
            ["OdinsRefuge"] = new(14, 10, 0.02f, 0f, 20),
            ["OracleDeck"] = new(4, 4, 0.02f, 0f),
            ["TaintedDeck"] = new(0, 0, 0.03f),
            ["SoulDeck"] = new(4, 4, 0.02f, 0f),

            // S12 Endgame (FadingRunestone)
            ["WyrmToothNecklace"] = new(0, 0, 0.06f, 0f, 0, 40),
            // CelestialChronometer: 独立 8 防 -> 44 (+36)，灾厄已自带 28 防 -> 48 (+20)
            ["CelestialChronometer"] = new(36, 20, 0.04f, 0f, 40),
        };

        // ============================================================
        // 7. 友方固定伤害衍生弹幕（10 护甲被动 + 18 饰品/坐骑触发 + 14 固定伤书签）
        // ============================================================
        private static readonly Dictionary<string, CWRStage> FriendlyProcStages = new(StringComparer.Ordinal) {
            // Armor passives
            ["AcropolisBullet"] = CWRStage.S6_VoidDestroyer,
            ["AcropolisHarpoon"] = CWRStage.S6_VoidDestroyer,
            ["AcropolisSlash"] = CWRStage.S6_VoidDestroyer,
            ["Sunbird"] = CWRStage.S7_SunMoon,
            ["StarCrossBurst"] = CWRStage.S7_SunMoon,
            ["ChaoticCellMinion"] = CWRStage.S8_Nihility,
            ["VENihilityLaser"] = CWRStage.S8_Nihility,
            ["InterstellarBigDipper"] = CWRStage.S10_CruiserPre,
            ["InterstellarCosmicDart"] = CWRStage.S10_CruiserPre,
            ["InterstellarFlashStepTrail"] = CWRStage.S10_CruiserPre,
            ["InterstellarStarPowerPulse"] = CWRStage.S10_CruiserPre,
            ["MiniVoidDevourer"] = CWRStage.S11_CruiserPost,

            // Accessory & Mount flat procs
            ["BoobyMine"] = CWRStage.S2_Mech,
            ["BlackFire"] = CWRStage.S5_PreML,
            ["PlagueEnergy"] = CWRStage.S5_PreML,
            ["SacrificalDagger"] = CWRStage.S5_PreML,
            ["SolarArrow"] = CWRStage.S5_PreML,
            ["GodheadAura"] = CWRStage.S6_VoidDestroyer,
            ["DaybreakAegisBlast"] = CWRStage.S7_SunMoon,
            ["HarmonyPactStar"] = CWRStage.S7_SunMoon,
            ["VoidCoreSlash"] = CWRStage.S8_Nihility,
            ["AzureVortex"] = CWRStage.S11_CruiserPost,
            ["BloodRing"] = CWRStage.S11_CruiserPost,
            ["HeartOfStormThunderBolt"] = CWRStage.S11_CruiserPost,
            ["HolyBeamRevelation"] = CWRStage.S11_CruiserPost,
            ["MoonlightShieldBreak"] = CWRStage.S11_CruiserPost,
            ["PenMinion"] = CWRStage.S11_CruiserPost,

            // Fixed-damage Bookmarks & Bookmark minions
            ["BMSwordProjectile"] = CWRStage.S1_EarlyHM,
            ["BMHammerProjectile"] = CWRStage.S1_EarlyHM,
            ["FairyBMMinion"] = CWRStage.S1_EarlyHM,
            ["LacewingBMMinion"] = CWRStage.S4_Golem,
            ["TerraBoulder"] = CWRStage.S4_Golem,
            ["AstralBullet"] = CWRStage.S5_PreML,
            ["PiscesWhirlwind"] = CWRStage.S5_PreML,
            ["PillarShardProj"] = CWRStage.S6_VoidDestroyer,
            ["ProfanedFireball"] = CWRStage.S7_SunMoon,
            ["NovaSlimerProj"] = CWRStage.S9_VoidSlimePre,
            ["GodSlayer"] = CWRStage.S11_CruiserPost,
            ["VoidBurst"] = CWRStage.S11_CruiserPost,
            ["DecayPactMaelstrom"] = CWRStage.S12_Endgame,
            ["WarPactApollo"] = CWRStage.S12_Endgame,
            ["WarPactArtemis"] = CWRStage.S12_Endgame,
            ["ArMinionLaser"] = CWRStage.S12_Endgame,
            ["ExoShot1"] = CWRStage.S12_Endgame,
            ["MiniWyrm"] = CWRStage.S12_Endgame,
            ["GRainbowRocket"] = CWRStage.S12_Endgame,
            ["GoozmaStarShot"] = CWRStage.S12_Endgame,
            ["Snowgrave"] = CWRStage.S5_PreML,
        };

        // 成长召唤武器（Ratziel / HorizonssKey）的仆从弹幕名，在 ModifyHitNPC 动态应用成长倍率
        private static readonly Dictionary<string, GrowthWeaponKind> GrowthMinionProjs = new(StringComparer.Ordinal) {
            ["RatzielSentry"] = GrowthWeaponKind.Ratziel,
            ["SamsaraCasketProj"] = GrowthWeaponKind.HorizonssKey,
            ["SamsaraSword"] = GrowthWeaponKind.HorizonssKey,
            ["AsleepPhantom"] = GrowthWeaponKind.HorizonssKey,
            ["CyanFeather"] = GrowthWeaponKind.HorizonssKey,
            ["FireDragonsRoar"] = GrowthWeaponKind.HorizonssKey,
            ["FlowerSkeleton0"] = GrowthWeaponKind.HorizonssKey,
            ["LunarExplode0"] = GrowthWeaponKind.HorizonssKey,
            ["ZeratosBullet0"] = GrowthWeaponKind.HorizonssKey,
            ["ZeratosFireball0"] = GrowthWeaponKind.HorizonssKey,
        };

        // ============================================================
        // 8. 全 Boss / 体节 / 召怪 / 休眠 Boss 表（肉前 Acropolis/Apsychos 不入表）
        // ============================================================
        private static readonly Dictionary<string, BossRule> BossRules = new(StringComparer.Ordinal) {
            // HM Bosses
            ["Luminaris"] = new(1.28f, 1.00f, 4),
            ["SandseaDragonHead"] = new(1.28f, 1.05f, 6),
            ["SandseaDragonBody"] = new(1.28f, 1.05f, 6),
            ["SandseaDragonTail"] = new(1.28f, 1.05f, 6),
            ["TheProphet"] = new(1.00f, 1.05f, 8),

            // Post-ML Bosses & Adds
            ["VoidDestroyer"] = new(1.00f, 1.00f, 5),
            ["VoidVanguardCultist"] = new(1.20f, 1.05f, 6),

            // SunGoddess: 必死接触与弹幕严禁放大，只缩血量与防御！
            ["SunGoddess"] = new(1.33f, 1.00f, 5),
            ["StarmoonSage"] = new(1.37f, 1.15f, 20),

            ["NihilityActeriophage"] = new(1.80f, 1.20f, 15),
            ["ChaoticCell"] = new(1.80f, 1.20f, 15),
            ["ChaoticCellSmall"] = new(1.80f, 1.15f, 10),

            // VoidSlime & VSlimeConstellation: 覆写 ApplyDifficultyAndPlayerScaling，且 VoidSlime 每帧覆写接触伤
            ["VoidSlime"] = new(2.00f, 1.20f, 10, OverridesScaling: true, ContactOverwrittenInAI: true),
            ["VSlimeConstellation"] = new(2.00f, 1.00f, 0, OverridesScaling: true),
            ["CometSlime"] = new(2.00f, 1.20f, 10),

            // Cruiser: 锚定略弱于烛龙（1.20x 基础 × 1.5x 残酷 -> 6.048M 血量；基础接触伤已达 204，0.88x×1.5x=1.32x 使单次峰值压在烛龙 756 之下）
            ["CruiserHead"] = new(1.20f, 0.88f, 10),
            ["CruiserBody"] = new(1.20f, 0.88f, 10),
            ["CruiserTail"] = new(1.20f, 0.88f, 10),

            // Dormant / Hidden Bosses (T11b 兜底，SpiritRing 基础伤同样 200，控制接触与弹幕不越过烛龙)
            ["SpiritFountain"] = new(1.25f, 0.90f, 15),
            ["SpiritRing"] = new(1.25f, 0.90f, 15),
            ["VoidPope"] = new(1.25f, 1.15f, 15),
            ["VoidPopeHand"] = new(1.25f, 1.15f, 15, SkipsGameModeNPC: true),
            ["VoidCultistAssassin"] = new(1.50f, 1.15f, 10),
        };

        // ============================================================
        // 9. 敌对弹幕规则：区分 Architecture A（已继承 NPC.damage×StatMult）与 Architecture B（硬编码）
        //    SunGoddess* 硬性豁免（不入表且在 CWRProjInflation 显式短路）
        // ============================================================
        private static readonly Dictionary<string, HostileProjRule> HostileProjRules = new(StringComparer.Ordinal) {
            // Architecture A: 弹幕伤害由 NPC.damage / Divisor 推导，仅补目标倍率与接触倍率之差
            // Luminaris (target ~1.30x, contact 1.00x -> extra 1.25x)
            ["LuminarisAstralShoot"] = new(1.25f, false),
            ["LuminarisSpikeBlue"] = new(1.25f, false),
            ["LuminarisSpikeRed"] = new(1.25f, false),
            ["LuminarisTriangleShootBlue"] = new(1.25f, false),
            ["LuminarisTriangleShootRed"] = new(1.25f, false),
            ["LuminarisVortex"] = new(1.25f, false),

            // Prophet (target ~1.45x, contact 1.05x -> extra 1.30x)
            ["FableEye"] = new(1.30f, false),
            ["ProphetLightning"] = new(1.30f, false),
            ["ProphetRune"] = new(1.30f, false),
            ["ProphetRuneAlt"] = new(1.30f, false),
            ["ProphetVoidSpike"] = new(1.30f, false),
            ["RuneCrystalTop"] = new(1.30f, false),
            ["RuneSword"] = new(1.30f, false),
            ["RuneBulletHostile"] = new(1.30f, false),

            // NihilityTwin (微收弹幕增量，对齐同档 SkyBastion ~500 单击线)
            ["CellBullet"] = new(1.10f, false),
            ["CellSpike"] = new(1.10f, false),
            ["NihilityEnergyBall"] = new(1.10f, false),
            ["NihilityFire"] = new(1.10f, false),

            // Cruiser (弹幕按 npc.damage/6.9 自动继承 0.88×GameModeStatMult=1.32x，不再叠额外 1.25x，确保单击峰值略低于烛龙)
            ["CruiserBlackhole"] = new(1.00f, false),
            ["CruiserBlackholeBullet"] = new(1.00f, false),
            ["CruiserEnergyBall"] = new(1.00f, false),
            ["CruiserLaser2"] = new(1.00f, false),
            ["CruiserLaserMouth"] = new(1.00f, false),
            ["CruiserSlash"] = new(1.00f, false),
            ["VoidBomb"] = new(1.00f, false),
            ["VoidExplode"] = new(1.00f, false),
            ["VoidResidue"] = new(1.00f, false),
            ["VoidSpike"] = new(1.00f, false),
            ["VoidStar"] = new(1.00f, false),

            // Dormant SpiritFountain / VoidPope
            ["SpiritBullet"] = new(1.00f, false),
            ["SpiritLaser"] = new(1.00f, false),
            ["SpiritWave"] = new(1.00f, false),
            ["SRDamageRect"] = new(1.00f, false),
            ["VPRot"] = new(1.30f, false),
            ["VPVoidLightBall"] = new(1.30f, false),

            // Architecture B: 硬编码 ProjDamage(base) 弹幕（不经 NPC.damage），需完整乘 base × ProjModeMult
            // StarmoonSage (SunGoddess* 豁免；原 1.70× 在 20.0 档打出 635–748 越过巡游者，收至 1.15× 落回 ~420 区间)
            ["SageCrossBlast"] = new(1.15f, true),
            ["SageLightning"] = new(1.15f, true),
            ["SageMeteor"] = new(1.15f, true),
            ["SageShadow"] = new(1.15f, true),

            // CometSlimeSword (硬编码 SwordBase)
            ["CometSlimeSword"] = new(1.60f, true),
        };

        // ============================================================
        // 10. 运行时 O(1) 类型 ID 懒缓存（在 OnModUnload 清空）
        // ============================================================
        private static readonly Dictionary<int, float> WeaponMultByType = new();
        private static readonly Dictionary<int, GrowthWeaponKind> GrowthByType = new();
        private static readonly Dictionary<int, float> AmmoMultByType = new();
        private static readonly Dictionary<int, ArmorPieceRule?> ArmorPieceByType = new();
        private static readonly Dictionary<int, AccessoryRule?> AccessoryByType = new();
        private static readonly Dictionary<int, float> FriendlyProcMultByType = new();
        private static readonly Dictionary<int, GrowthWeaponKind> GrowthMinionByType = new();
        private static readonly Dictionary<int, BossRule?> BossRuleByType = new();
        private static readonly Dictionary<int, HostileProjRule?> HostileProjRuleByType = new();

        public static void ClearCaches() {
            WeaponMultByType.Clear();
            GrowthByType.Clear();
            AmmoMultByType.Clear();
            ArmorPieceByType.Clear();
            AccessoryByType.Clear();
            FriendlyProcMultByType.Clear();
            GrowthMinionByType.Clear();
            BossRuleByType.Clear();
            HostileProjRuleByType.Clear();
        }

        private static bool IsCEItem(Item item) => item?.ModItem != null && item.ModItem.Mod == CalamityEntropy.Instance;
        private static bool IsCENPC(NPC npc) => npc?.ModNPC != null && npc.ModNPC.Mod == CalamityEntropy.Instance;
        private static bool IsCEProj(Projectile proj) => proj?.ModProjectile != null && proj.ModProjectile.Mod == CalamityEntropy.Instance;

        public static float GetStaticWeaponMult(Item item) {
            if (!IsCEItem(item)) return 1f;
            if (WeaponMultByType.TryGetValue(item.type, out float cached)) return cached;
            float mult = 1f;
            if (WeaponStages.TryGetValue(item.ModItem.Name, out DualStage ds)) {
                CWRStage stage = ds.Resolve();
                mult = WeaponMult(stage) * ClassWeaponFactor(item, stage);
                if (WeaponOutlierCaps.TryGetValue(item.ModItem.Name, out float cap)) {
                    mult *= cap;
                }
                if (stage >= CWRStage.S6_VoidDestroyer && mult < 0.65f) {
                    mult = 0.65f;
                }
            }
            WeaponMultByType[item.type] = mult;
            return mult;
        }

        public static GrowthWeaponKind GetGrowthKind(Item item) {
            if (!IsCEItem(item)) return GrowthWeaponKind.None;
            if (GrowthByType.TryGetValue(item.type, out GrowthWeaponKind cached)) return cached;
            GrowthWeaponKind kind = GrowthWeapons.TryGetValue(item.ModItem.Name, out var k) ? k : GrowthWeaponKind.None;
            GrowthByType[item.type] = kind;
            return kind;
        }

        public static float GetAmmoMult(Item item) {
            if (!IsCEItem(item)) return 1f;
            if (AmmoMultByType.TryGetValue(item.type, out float cached)) return cached;
            float mult = 1f;
            if (AmmoStages.TryGetValue(item.ModItem.Name, out CWRStage st)) {
                float w = WeaponMult(st);
                // 弹药采用 55% 折中涨幅，防多发弓/连发枪在 CWR 远程饰品下双乘爆炸
                mult = w > 1f ? 1f + (w - 1f) * 0.55f : 1f;
            }
            AmmoMultByType[item.type] = mult;
            return mult;
        }

        public static bool TryGetArmorPiece(Item item, out ArmorPieceRule rule) {
            rule = default;
            if (!IsCEItem(item)) return false;
            if (ArmorPieceByType.TryGetValue(item.type, out ArmorPieceRule? cached)) {
                if (cached.HasValue) { rule = cached.Value; return true; }
                return false;
            }
            if (ArmorPieces.TryGetValue(item.ModItem.Name, out ArmorPieceRule found)) {
                ArmorPieceByType[item.type] = found;
                rule = found;
                return true;
            }
            ArmorPieceByType[item.type] = null;
            return false;
        }

        public static bool TryGetArmorSet(string setKey, out ArmorSetRule rule)
            => ArmorSets.TryGetValue(setKey, out rule);

        public static bool TryGetAccessory(Item item, out AccessoryRule rule) {
            rule = default;
            if (!IsCEItem(item)) return false;
            if (AccessoryByType.TryGetValue(item.type, out AccessoryRule? cached)) {
                if (cached.HasValue) { rule = cached.Value; return true; }
                return false;
            }
            if (Accessories.TryGetValue(item.ModItem.Name, out AccessoryRule found)) {
                AccessoryByType[item.type] = found;
                rule = found;
                return true;
            }
            AccessoryByType[item.type] = null;
            return false;
        }

        public static float GetFriendlyProcMult(Projectile proj) {
            if (!IsCEProj(proj)) return 1f;
            if (FriendlyProcMultByType.TryGetValue(proj.type, out float cached)) return cached;
            float mult = FriendlyProcStages.TryGetValue(proj.ModProjectile.Name, out CWRStage st) ? WeaponMult(st) : 1f;
            FriendlyProcMultByType[proj.type] = mult;
            return mult;
        }

        public static GrowthWeaponKind GetGrowthMinionKind(Projectile proj) {
            if (!IsCEProj(proj)) return GrowthWeaponKind.None;
            if (GrowthMinionByType.TryGetValue(proj.type, out GrowthWeaponKind cached)) return cached;
            GrowthWeaponKind kind = GrowthMinionProjs.TryGetValue(proj.ModProjectile.Name, out var k)
                ? k
                : (proj.ModProjectile is Content.Projectiles.SamsaraCasket.SamsaraSword
                    ? GrowthWeaponKind.HorizonssKey
                    : GrowthWeaponKind.None);
            GrowthMinionByType[proj.type] = kind;
            return kind;
        }

        public static bool TryGetBossRule(NPC npc, out BossRule rule) {
            rule = default;
            if (!IsCENPC(npc)) return false;
            if (BossRuleByType.TryGetValue(npc.type, out BossRule? cached)) {
                if (cached.HasValue) { rule = cached.Value; return true; }
                return false;
            }
            if (BossRules.TryGetValue(npc.ModNPC.Name, out BossRule found)) {
                BossRuleByType[npc.type] = found;
                rule = found;
                return true;
            }
            BossRuleByType[npc.type] = null;
            return false;
        }

        public static bool TryGetHostileProjRule(Projectile proj, out HostileProjRule rule) {
            rule = default;
            if (!IsCEProj(proj)) return false;
            if (HostileProjRuleByType.TryGetValue(proj.type, out HostileProjRule? cached)) {
                if (cached.HasValue) { rule = cached.Value; return true; }
                return false;
            }
            ModProjectile mp = proj.ModProjectile;
            // 太阳女神秒杀弹幕硬性豁免
            if (mp.Name.StartsWith("SunGoddess", StringComparison.Ordinal)) {
                HostileProjRuleByType[proj.type] = null;
                return false;
            }
            if (HostileProjRules.TryGetValue(mp.Name, out HostileProjRule found)) {
                HostileProjRuleByType[proj.type] = found;
                rule = found;
                return true;
            }
            // Architecture B 继承族直接按基类识别，确保全部子弹幕零遗漏
            if (mp is Content.Projectiles.SandseaDragon.SandseaHostileProjectile) {
                found = new(1.38f, true);
                HostileProjRuleByType[proj.type] = found;
                rule = found;
                return true;
            }
            if (mp is Content.Projectiles.VoidDestroyer.VDHostileProjectile) {
                found = new(1.25f, true);
                HostileProjRuleByType[proj.type] = found;
                rule = found;
                return true;
            }
            if (mp is Content.Projectiles.VoidSlime.VSlimeHostileProjectile) {
                found = new(1.60f, true);
                HostileProjRuleByType[proj.type] = found;
                rule = found;
                return true;
            }
            HostileProjRuleByType[proj.type] = null;
            return false;
        }
    }
}
