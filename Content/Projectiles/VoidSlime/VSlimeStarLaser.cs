using Terraria;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>保留类型占位(供StarpiercerGraviton排除表引用,生成即销毁)</summary>
    public class VSlimeStarLaser : VSlimeHostileProjectile
    {
        public override string Texture => CEUtils.WhiteTexPath;

        public override void AI() => Projectile.Kill();

        public override bool PreDraw(ref Color lightColor) => false;
    }
}
