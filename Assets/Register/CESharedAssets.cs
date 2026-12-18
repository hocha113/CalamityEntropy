using InnoVault;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;

namespace CalamityEntropy.Assets.Register
{
    //VaultLoaden 在 PostSetupContent 加载并在卸载时置 null,dedServ 恒为 null(仅支持普通 static 字段)

    /// <summary>高频静态贴图缓存,动态拼接路径走 CEUtils.getExtraTex</summary>
    [VaultLoaden("CalamityEntropy/Assets/Extra/")]
    public static class CEExtraAssets
    {
        //拖尾与斩痕
        public static Texture2D Streak1;
        public static Texture2D Streak2;
        public static Texture2D Streak2Trans;
        public static Texture2D StreakGoop;
        public static Texture2D StreakSolid;
        public static Texture2D StreakFaded;
        public static Texture2D SplitTrail;
        public static Texture2D MotionTrail2;
        public static Texture2D MotionTrail5;
        public static Texture2D MegaStreakBacking2;
        public static Texture2D MegaStreakBacking2b;
        public static Texture2D MegaStreakBacking2c;
        public static Texture2D MegaStreakInner;
        public static Texture2D VoltTrailThicc;
        public static Texture2D CircularSmear;
        public static Texture2D CircularSmearSmokey;
        public static Texture2D SemiCircularSmear;
        public static Texture2D SlashSmear;
        public static Texture2D wohslash;
        public static Texture2D SylvestaffStreak;
        public static Texture2D SwordSlashTexture;
        public static Texture2D EternityStreak;
        public static Texture2D BasicTrail;
        public static Texture2D rvslash;

        //圆形、光晕与星形
        public static Texture2D a_circle;
        public static Texture2D Circle;
        public static Texture2D AbyssalCircle2;
        public static Texture2D AbyssalCircle3;
        public static Texture2D AbyssalCircle4;
        public static Texture2D BasicCircle;
        public static Texture2D HollowCircleSoftEdge;
        public static Texture2D Glow;
        public static Texture2D Glow2;
        public static Texture2D GlowCone;
        public static Texture2D SpearArrowGlow2;
        public static Texture2D BloomRing;
        public static Texture2D lightball;
        public static Texture2D StarTexture;
        public static Texture2D StarTexture_White;
        public static Texture2D StarChromatic;
        public static Texture2D SoftRoundExplosion;
        public static Texture2D ShatteredExplosion;
        public static Texture2D StarlessNightGlow;
        public static Texture2D Enchanted;

        //射线与几何形
        public static Texture2D Ray;
        public static Texture2D DeathRay;
        public static Texture2D DeathRay2;
        public static Texture2D Diamond;
        public static Texture2D Triangle;
        public static Texture2D B1;
        public static Texture2D T1;
        public static Texture2D T2;
        public static Texture2D FLEND;
        public static Texture2D vlbw;
        public static Texture2D vlend;
        public static Texture2D LTLine;
        public static Texture2D impact;

        //巡游者激光条带
        public static Texture2D clback;
        public static Texture2D cllight;
        public static Texture2D clinghth;
        public static Texture2D cllight2;

        //噪声与杂项
        public static Texture2D VoronoiShapes;
        public static Texture2D PatchyTallNoise;
        public static Texture2D white;
        public static Texture2D Empty;
        public static Texture2D Extra_201;
        public static Texture2D Noise_10;
        public static Texture2D Perlin;
        public static Texture2D TurbulentNoise;
        public static Texture2D Smoke;
        public static Texture2D VoidBack;

        //Ports 子目录
        [VaultLoaden("CalamityEntropy/Assets/Extra/Ports/AtlasMunitionsDropPodGlow")]
        public static Texture2D AtlasMunitionsDropPodGlow;
        [VaultLoaden("CalamityEntropy/Assets/Extra/Ports/SmallGreyscaleCircle")]
        public static Texture2D SmallGreyscaleCircle;

        //Asset 句柄供杂项着色器接口复用(与同名 Texture2D 共享底层显存)
        [VaultLoaden("CalamityEntropy/Assets/Extra/Streak1")]
        public static Asset<Texture2D> Streak1Asset;
        [VaultLoaden("CalamityEntropy/Assets/Extra/Streak2")]
        public static Asset<Texture2D> Streak2Asset;
        [VaultLoaden("CalamityEntropy/Assets/Extra/StreakGoop")]
        public static Asset<Texture2D> StreakGoopAsset;
        [VaultLoaden("CalamityEntropy/Assets/Extra/StreakSolid")]
        public static Asset<Texture2D> StreakSolidAsset;
        [VaultLoaden("CalamityEntropy/Assets/Extra/StreakFaded")]
        public static Asset<Texture2D> StreakFadedAsset;
        [VaultLoaden("CalamityEntropy/Assets/Extra/SylvestaffStreak")]
        public static Asset<Texture2D> SylvestaffStreakAsset;
        [VaultLoaden("CalamityEntropy/Assets/Extra/Enchanted")]
        public static Asset<Texture2D> EnchantedAsset;
    }

    /// <summary>
    /// pass 名非「文件名+Pass」时须显式指定,同时会注册 Filters.Scene["CalamityEntropy:文件名"]
    /// </summary>
    [VaultLoaden("CalamityEntropy/Assets/Effects/")]
    public static class CEEffectAssets
    {
        //物品幻彩描边
        [VaultLoaden("CalamityEntropy/Assets/Effects/Wisp", AssetMode.EffectValue, "EnchantedPass")]
        public static Effect Wisp;

        //白化与透明变换(EnchantedPass)
        [VaultLoaden("CalamityEntropy/Assets/Effects/WhiteTrans", AssetMode.EffectValue, "EnchantedPass")]
        public static Effect WhiteTrans;
        [VaultLoaden("CalamityEntropy/Assets/Effects/Trans", AssetMode.EffectValue, "EnchantedPass")]
        public static Effect Trans;
        [VaultLoaden("CalamityEntropy/Assets/Effects/SlashTrans", AssetMode.EffectValue, "EnchantedPass")]
        public static Effect SlashTrans;
        [VaultLoaden("CalamityEntropy/Assets/Effects/SlashTrans2", AssetMode.EffectValue, "EnchantedPass")]
        public static Effect SlashTrans2;
        [VaultLoaden("CalamityEntropy/Assets/Effects/Fire", AssetMode.EffectValue, "EnchantedPass")]
        public static Effect Fire;
        [VaultLoaden("CalamityEntropy/Assets/Effects/Transform3", AssetMode.EffectValue, "EnchantedPass")]
        public static Effect Transform3;

        //刀光拖尾(EffectPass)
        [VaultLoaden("CalamityEntropy/Assets/Effects/SwordTrail", AssetMode.EffectValue, "EffectPass")]
        public static Effect SwordTrail;
        [VaultLoaden("CalamityEntropy/Assets/Effects/SwordTrail2", AssetMode.EffectValue, "EffectPass")]
        public static Effect SwordTrail2;
        [VaultLoaden("CalamityEntropy/Assets/Effects/SwordTrail3", AssetMode.EffectValue, "EffectPass")]
        public static Effect SwordTrail3;
        [VaultLoaden("CalamityEntropy/Assets/Effects/SwordTrail4", AssetMode.EffectValue, "EffectPass")]
        public static Effect SwordTrail4;
        [VaultLoaden("CalamityEntropy/Assets/Effects/SwordTrail5", AssetMode.EffectValue, "EffectPass")]
        public static Effect SwordTrail5;
        [VaultLoaden("CalamityEntropy/Assets/Effects/RedAdd", AssetMode.EffectValue, "EffectPass")]
        public static Effect RedAdd;

        //漩涡与红移(Pass1)
        [VaultLoaden("CalamityEntropy/Assets/Effects/Vortex", AssetMode.EffectValue, "Pass1")]
        public static Effect Vortex;
        [VaultLoaden("CalamityEntropy/Assets/Effects/RedTrans", AssetMode.EffectValue, "Pass1")]
        public static Effect RedTrans;
        [VaultLoaden("CalamityEntropy/Assets/Effects/ColorLerp2", AssetMode.EffectValue, "Pass1")]
        public static Effect ColorLerp2;

        //先知激光
        [VaultLoaden("CalamityEntropy/Assets/Effects/fableeyelaser", AssetMode.EffectValue, "fableeyelaser")]
        public static Effect fableeyelaser;

        //.fxc 着色器(tML FxcReader 自动加载)
        //巡游者天幕滤镜,由 EntropySkies 注册到 ScreenShaderData
        [VaultLoaden("CalamityEntropy/Assets/Effects/CruiserSkyFilter", AssetMode.Effects, "CruiserSkyPass")]
        public static Asset<Effect> CruiserSkyFilter;
        //全息扫描线染色
        [VaultLoaden("CalamityEntropy/Assets/Effects/VDHologram", AssetMode.Effects, "HologramPass")]
        public static Asset<Effect> VDHologram;
        //驱逐舰虚空激光(噪声 s1)
        [VaultLoaden("CalamityEntropy/Assets/Effects/VDVoidBeam", AssetMode.Effects, "BeamPass")]
        public static Asset<Effect> VDVoidBeam;
        //驱逐舰透视锥形射线(噪声 s1,见 VDBeamDraw)
        [VaultLoaden("CalamityEntropy/Assets/Effects/VDBeamTapered", AssetMode.Effects, "TaperedPass")]
        public static Asset<Effect> VDBeamTapered;
        //驱逐舰屏幕后处理(场景键 CalamityEntropy:VoidDestroyer)
        [VaultLoaden("CalamityEntropy/Assets/Effects/VDScreenFx", AssetMode.Effects, "ScreenFxPass")]
        public static Asset<Effect> VDScreenFx;
        //奇点吸积盘(噪声 s1)
        [VaultLoaden("CalamityEntropy/Assets/Effects/VDSingularity", AssetMode.Effects, "SingularityPass")]
        public static Asset<Effect> VDSingularity;
        //轨道封锁天幕(s1 TurbulentNoise,s2 Perlin)
        [VaultLoaden("CalamityEntropy/Assets/Effects/VDSky", AssetMode.Effects, "SkyPass")]
        public static Asset<Effect> VDSky;
        //驱逐舰内缘描边(噪声 s1)
        [VaultLoaden("CalamityEntropy/Assets/Effects/VDRimLight", AssetMode.Effects, "RimPass")]
        public static Asset<Effect> VDRimLight;
        //驱逐舰外扩描边剪影(噪声 s1,参数与 VDRimLight 同名)
        [VaultLoaden("CalamityEntropy/Assets/Effects/VDRimHalo", AssetMode.Effects, "HaloPass")]
        public static Asset<Effect> VDRimHalo;
        //远景纵深雾(噪声 s1,预乘 AlphaBlend,见 VDDepthDraw)
        [VaultLoaden("CalamityEntropy/Assets/Effects/VDDepthFog", AssetMode.Effects, "DepthFogPass")]
        public static Asset<Effect> VDDepthFog;
        //虚空爆炸(s1 GradientNoise,s2 SwirlNoise,见 PRT_VDVoidBlast)
        [VaultLoaden("CalamityEntropy/Assets/Effects/VDVoidBlast", AssetMode.Effects, "BlastPass")]
        public static Asset<Effect> VDVoidBlast;
        //等离子球(s1 SwirlNoise,s2 GradientNoise,见 PlasmaBall)
        [VaultLoaden("CalamityEntropy/Assets/Effects/VDPlasmaOrb", AssetMode.Effects, "OrbPass")]
        public static Asset<Effect> VDPlasmaOrb;
        //寰宇折跃分裂中心波动黑洞(s1 TurbulentNoise,见 CosmicWarpCenterHole)
        [VaultLoaden("CalamityEntropy/Assets/Effects/CosmicWarpHorizon", AssetMode.Effects, "HorizonPass")]
        public static Asset<Effect> CosmicWarpHorizon;
    }
}
