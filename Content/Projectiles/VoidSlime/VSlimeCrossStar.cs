using Terraria;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>
    /// 旧版超星系轰炸的十字星,11.30 重做后不再生成
    /// 类型保留给星穿者引力弹丸的排除表(StarpiercerGraviton 按类型列举),生成即自毁
    /// </summary>
    public class VSlimeCrossStar : VSlimeHostileProjectile
    {
        public override string Texture => CEUtils.WhiteTexPath;

        public override void AI() => Projectile.Kill();

        public override bool PreDraw(ref Color lightColor) => false;
    }
}
