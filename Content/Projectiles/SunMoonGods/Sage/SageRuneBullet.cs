using CalamityEntropy.Content.NPCs.SunMoonGods.Sage;
using Terraria;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Sage
{
    /// <summary>先知冲刺侧弹的深蓝版:加速、拖尾与灵魂紊乱继承先知,只把拖尾与光晕的主色从紫换成深蓝</summary>
    public class SageRuneBullet : RuneBulletHostile, ISageProjectile
    {
        public override string Texture => "CalamityEntropy/Content/Projectiles/RuneBulletHostile";

        public override void SetDefaults() {
            base.SetDefaults();
            color = SageVfx.RuneBlue;
        }
    }
}
