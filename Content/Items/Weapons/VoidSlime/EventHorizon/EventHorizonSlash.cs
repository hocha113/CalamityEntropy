using CalamityEntropy.Content.Items.Weapons.Aftermath;
using Terraria.ID;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.EventHorizon
{
    /// <summary>破碎星河的挥剑刀光:原版断钢剑 982 的贴图、判定与缩放曲线,整体换成金色;命中是金色的断钢剑十字闪光</summary>
    public class EventHorizonSlash : AftermathVanillaSlash
    {
        protected override int VanillaType => ProjectileID.Excalibur;
        protected override float SizeMult => 1.1f;
        protected override float ScaleGrowth => 0.6f;
        protected override Color BodyColor => new(150, 90, 20);
        protected override Color MistColor => new(255, 190, 80);
        protected override Color EdgeColor => new(255, 224, 130);
        protected override Color ShineColor => new(255, 250, 220, 0);
        protected override Color SparkleTint => new(255, 200, 90);
        protected override Color SparkColor => new(255, 232, 160);
        protected override int DustType => DustID.GoldFlame;
    }
}
