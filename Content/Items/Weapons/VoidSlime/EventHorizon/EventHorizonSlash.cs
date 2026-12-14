using CalamityEntropy.Content.Items.Weapons.Aftermath;
using Terraria.ID;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.EventHorizon
{
    /// <summary>破碎星河的挥剑刀光:原版断钢剑982的贴图、判定与缩放曲线,整体换成紫色;命中是紫色的断钢剑十字闪光</summary>
    public class EventHorizonSlash : AftermathVanillaSlash
    {
        protected override int VanillaType => ProjectileID.Excalibur;
        protected override float SizeMult => 1.1f;
        protected override float ScaleGrowth => 0.6f;
        protected override Color BodyColor => new(90, 32, 155);
        protected override Color MistColor => new(185, 105, 255);
        protected override Color EdgeColor => new(226, 168, 255);
        protected override Color ShineColor => new(245, 225, 255, 0);
        protected override Color SparkleTint => new(195, 115, 255);
        protected override Color SparkColor => new(230, 175, 255);
        protected override int DustType => DustID.PurpleTorch;
    }
}
