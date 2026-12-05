using CalamityEntropy.Content.Projectiles;
using System;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Donator
{
    /// <summary>
    /// 冈格尼尔投矛首次命中后劈下的天雷,伤害由投矛按 <see cref="DamageMult"/> 写入,暴击率与伤害类型在生成后照抄投矛
    /// 落地后再连到附近两个敌人,接替旧版链式闪电的多目标
    /// </summary>
    public class GungnirThunderBolt : SkyThunderBolt
    {
        public const float DamageMult = 1.25f;
        public const float SkyHeight = 900f;            //起点最高离落点,像素
        public const int ArmorPen = 128;                //旧版链式闪电同值
        public static readonly Color Deep = new(64, 120, 255);
        public static readonly Color Bright = new(158, 220, 255);

        public override int MaxBranches => 4;
        public override float BranchProbability => 0.15f;
        public override float BranchLengthRatio => 0.6f;
        public override float BaseSpeed => 18f;
        public override int LingerTime => 28;
        public override int FadeTime => 18;
        public override float BaseWidth => 52f;
        public override float MinBranchWidthRatio => 0.45f;
        public override float MaxBranchWidthRatio => 0.75f;
        public override int SplashArcs => 5;
        public override int ChainTargets => 2;
        public override float ChainRadius => 280f;
        public override float LandingShake => 3f;

        public override void SetBoltDefaults() {
            Projectile.DamageType = DamageClass.Melee;
            Projectile.ArmorPenetration = ArmorPen;
        }

        public override Color BoltColor(float factor) {
            float pulse = 0.88f + 0.12f * MathF.Sin(Main.GlobalTimeWrappedHourly * 18f + Projectile.identity);
            return Color.Lerp(Deep, Bright, 0.35f + 0.65f * factor) * pulse;
        }

        protected override void OnLand(Vector2 landPos) {
            CEUtils.PlaySound("ThunderStrike", Main.rand.NextFloat(0.8f, 1.2f), landPos, 6, 0.4f);
        }
    }
}
