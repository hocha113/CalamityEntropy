using CalamityEntropy.Content.Projectiles.Prophet;
using Terraria;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Sage
{
    /// <summary>先知环身符文的深蓝版:绕本体转 100 帧后锁向射出,行为继承先知,绘制由 SageKitRenderer 集中做</summary>
    public class SageRune : ProphetRune, ISageProjectile
    {
        public override string Texture => "CalamityEntropy/Content/Projectiles/Prophet/ProphetRune";

        public override bool PreDraw(ref Color lightColor) => false;
    }

    /// <summary>先知异形符文的深蓝版:贴身转 150 帧后螺旋外扩,行为继承先知,绘制由 SageKitRenderer 集中做</summary>
    public class SageRuneAlt : ProphetRuneAlt, ISageProjectile
    {
        public override string Texture => "CalamityEntropy/Content/Projectiles/Prophet/ProphetRuneAlt";

        public override bool PreDraw(ref Color lightColor) => false;
    }
}
