using Terraria;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>
    /// 旧末世星形态的淡蓝激光,11.30 重做后不再生成
    /// 类型保留给星穿者引力弹丸的排除表(StarpiercerGraviton 按类型列举),生成即自毁
    /// </summary>
    public class VSlimeStarLaser : VSlimeHostileProjectile
    {
        public override string Texture => CEUtils.WhiteTexPath;

        public override void AI() => Projectile.Kill();

        public override bool PreDraw(ref Color lightColor) => false;
    }
}
