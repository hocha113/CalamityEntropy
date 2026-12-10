using System.ComponentModel;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace CalamityEntropy.Common
{
    public class ServerConfig : ModConfig
    {
        public static ServerConfig Instance => ModContent.GetInstance<ServerConfig>();
        public override ConfigScope Mode => ConfigScope.ServerSide;
        [Header("Misc")]

        [DefaultValue(false)]
        public bool BramblecleaveAlwaysUnlockAllSkill { get; set; }

        [DefaultValue(true)]
        public bool ExtraItemsInStarterBag { get; set; }

        [DefaultValue(false)]
        public bool LoreSpecialEffect { get; set; }

        [Range(0f, 100f)]
        [DefaultValue(0f)]
        [Increment(0.5f)]
        public float LeastDamageSufferedBasedOnMaxHealth { get; set; }

        [DefaultValue(true)]
        [ReloadRequired]
        public bool EnableArmorPrefix { get; set; }

        /// <summary>基础机动性:+25% 移动速度,无冲刺饰品时附赠短距冲刺,BaseMobilityPlayer 读取</summary>
        [DefaultValue(false)]
        public bool BaseMobilityBoost { get; set; }
    }
}
