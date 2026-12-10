using System.ComponentModel;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace CalamityEntropy.Common
{
    public class Config : ModConfig
    {
        public static Config Instance => ModContent.GetInstance<Config>();
        public override ConfigScope Mode => ConfigScope.ClientSide;
        [Header("Misc")]
        [SliderColor(224, 165, 56, 128)]
        [Range(0f, 1920f)]
        [DefaultValue(900f)]
        [Increment(1f)]
        public float VoidChargeBarX { get; set; }

        [SliderColor(224, 165, 56, 128)]
        [Range(0f, 1080f)]
        [DefaultValue(100f)]
        [Increment(1f)]
        public float VoidChargeBarY { get; set; }

        [DefaultValue(true)]
        public bool ItemAdditionalInfo { get; set; }

        /// <summary>聊天文字特效开关,由 TextEffectHandler 读取</summary>
        [DefaultValue(true)]
        public bool TextEffects { get; set; }

        /// <summary>稀有度名称特效开关,关闭后退回原版描边字(CERarityNameEffects 读取)</summary>
        [DefaultValue(true)]
        public bool RarityNameEffects { get; set; }

        /// <summary>BossChecklist 图鉴外观接管开关,关闭后仅保留左页动态头像(CEBossLogHook 读取)</summary>
        [DefaultValue(true)]
        public bool BossLogTakeover { get; set; }

        [DefaultValue(true)]
        public bool ScreenWarpEffects { get; set; }

        [DefaultValue(true)]
        public bool ChainsawShakeScreen { get; set; }

        /// <summary>屏幕震动强度倍率,由 ScreenShaker 读取</summary>
        [SliderColor(224, 165, 56, 128)]
        [Range(0f, 2f)]
        [DefaultValue(1f)]
        [Increment(0.05f)]
        public float ScreenShakePower { get; set; }

        [DefaultValue(1f)]
        [Range(0f, 2f)]
        [Increment(0.05f)]
        public float EntropyMeleeWeaponSoundVolume { get; set; }

        [Header("Compatibility")]
        [DefaultValue(true)]
        public bool TileEffect { get; set; }
        [DefaultValue(true)]
        public bool EnablePixelEffect { get; set; }

        [DefaultValue(true)]
        public bool EnableLoopingSound { get; set; }
    }
}
