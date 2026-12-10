using CalamityEntropy.Content.Buffs;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.Aftermath.SunAloft
{
    /// <summary>
    /// 日上三竿的刀光:原版永夜刃 972 的巨型新月换成金色,暗褐阴影、橙金弧体、亮白金锋刃,剑尖四角星芒,沿弧撒金色火星
    /// 白天命中施加烈焰灼烧并炸一团日耀(50%);夜晚命中从目标上方高空斜落一发原版月耀(50%);子弹用玩家源生成,不回充蓄势
    /// </summary>
    public class SunAloftSlash : AftermathVanillaSlash
    {
        protected override int VanillaType => ProjectileID.NightsEdge;
        protected override float SizeMult => 1.35f;
        protected override float ScaleGrowth => 0.2f;
        protected override Color BodyColor => new(96, 54, 18);
        protected override Color MistColor => new(255, 160, 50);
        protected override Color EdgeColor => new(255, 214, 120);
        protected override Color ShineColor => new(255, 248, 220, 0);
        protected override Color SparkleTint => new(255, 200, 90);
        protected override Color SparkColor => new(255, 232, 150);
        protected override int DustType => DustID.GoldFlame;

        private bool firstHit = true;

        protected override void OnSlashHit(NPC target) {
            Player owner = Main.player[Projectile.owner];
            float mark = firstHit ? SunAloft.FirstBladeHit : SunAloft.BladeHit;
            firstHit = false;
            IEntitySource source = owner.GetSource_FromThis();
            Vector2 sweep = (Projectile.rotation + MathHelper.PiOver2 * Dir).ToRotationVector2();
            if (Main.dayTime) {
                target.AddBuff(ModContent.BuffType<FlareBurn>(), SunAloft.FlareBurnFrames);
                Projectile.NewProjectile(source, target.Center, sweep, ModContent.ProjectileType<SunAloftSolarBlast>(), (int)(Projectile.damage * SunAloft.BlastDamageMult), 0f,
                    Projectile.owner, mark, 0f);
                return;
            }
            Projectile.NewProjectile(source, target.Center, sweep, ModContent.ProjectileType<SunAloftSolarBlast>(), 0, 0f, Projectile.owner, mark, 1f);
            Vector2 from = target.Center + new Vector2(Main.rand.NextFloat(-SunAloft.LunarFlareSpread, SunAloft.LunarFlareSpread), -SunAloft.LunarFlareHeight);
            Vector2 vel = (target.Center - from).SafeNormalize(Vector2.UnitY) * SunAloft.LunarFlareSpeed;
            int index = Projectile.NewProjectile(source, from, vel, ProjectileID.LunarFlare, (int)(Projectile.damage * SunAloft.LunarFlareDamageMult), 0f, Projectile.owner,
                0f, target.Center.Y);
            if (index >= 0 && index < Main.maxProjectiles) {
                Main.projectile[index].DamageType = DamageClass.Melee;
            }
        }

        //命中特效统一改用晨曦同款 6 帧命中动画(由 OnSlashHit 生成并同步),不再叠断钢剑十字闪光
        protected override void HitFx(NPC target) {
        }
    }
}
