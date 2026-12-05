using CalamityEntropy.Content.Buffs;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Sage
{
    /// <summary>
    /// 尾杀的白色十字:喵喵炸弹未强化爆炸的白色版,判定同原武器,是以落点为中心的一横一竖两条矩形,各长 640、宽 26
    /// 先亮 30 帧十字闪光:四臂 8 帧内推到全长,判定宽度的淡带与细芯一起越来越亮,最后几帧急闪;随后炸开 4 帧判定,余光 16 帧
    /// localAI[0] 存活帧;伤害取接触的 75%,附带灵魂紊乱 6 秒;绘制由 SageKitRenderer 集中做
    /// </summary>
    public class SageCrossBlast : GodHostileProjectile, ISageProjectile
    {
        public override string Texture => "CalamityEntropy/Assets/Extra/Glow";
        public override GodKind Kind => GodKind.Moon;
        public override int DebuffType => ModContent.BuffType<SoulDisorder>();
        public override int DebuffTime => SageDirector.SoulDisorderFrames;

        /// <summary>四臂推到全长的帧数</summary>
        private const int ReachFrames = 8;
        private static int Life => SageDirector.CrossTelegraph + SageDirector.CrossBlastFrames + SageDirector.CrossFade;

        private float Age => Projectile.localAI[0];
        private bool Live => Age >= SageDirector.CrossTelegraph && Age < SageDirector.CrossTelegraph + SageDirector.CrossBlastFrames;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 900;
        }

        public override void SetExtraDefaults() {
            Projectile.width = SageDirector.CrossWidth;
            Projectile.height = SageDirector.CrossWidth;
        }

        public override void AI() {
            //timeLeft 不过线,首帧各端自己定
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = Life;
            }
            Projectile.localAI[0]++;
            Projectile.velocity = Vector2.Zero;
            if (Age == 1f && !Main.dedServ) {
                SoundEngine.PlaySound(SoundID.Item9 with { Volume = 0.35f, Pitch = 0.6f, MaxInstances = 6 }, Projectile.Center);
            }
            if (Age == SageDirector.CrossTelegraph) {
                Explode();
            }
            Lighting.AddLight(Projectile.Center, 0.5f, 0.55f, 0.7f);
        }

        /// <summary>照喵喵炸弹的爆炸:两声南瓜爆裂加两声 Item58,外加一声玻璃碎;沿 X、Y 各一对拉长的辉光火花,星屑沿两轴喷出</summary>
        private void Explode() {
            if (Main.dedServ) {
                return;
            }
            Vector2 c = Projectile.Center;
            CEUtils.PlaySound("PumpkinExplode" + Main.rand.Next(1, 3), Main.rand.NextFloat(1.65f, 1.85f), c, 6, 0.8f);
            SoundEngine.PlaySound(SoundID.Item58 with { Volume = 1.1f, Pitch = Main.rand.NextFloat(0.2f, 0.5f), MaxInstances = 6 }, c);
            SoundEngine.PlaySound(SoundID.Shatter with { Volume = 0.75f, Pitch = Main.rand.NextFloat(0.15f, 0.45f), MaxInstances = 6 }, c);

            foreach (Vector2 axis in new[] { Vector2.UnitX, Vector2.UnitY }) {
                PRTLoader.NewParticle<PRT_GlowSparkCal>(c, axis, SageVfx.RuneLight, 0.04f).Configure(false, 12, new Vector2(8f, 4f), true, false);
                PRTLoader.NewParticle<PRT_GlowSparkCal>(c, axis, Color.White, 0.03f).Configure(false, 12, new Vector2(8f, 4f), true, false);
            }
            for (int i = 0; i < 30; i++) {
                Dust d = Dust.NewDustPerfect(c, DustID.MagicMirror, Main.rand.NextVector2Circular(12f, 12f), 0, default, Main.rand.NextFloat(1.2f, 1.5f));
                d.noGravity = true;
                Vector2 along = (Main.rand.NextBool() ? Vector2.UnitX : Vector2.UnitY) * Main.rand.NextFloat(-50f, 50f);
                d = Dust.NewDustPerfect(c, DustID.WhiteTorch, along, 0, default, Main.rand.NextFloat(1.2f, 1.6f));
                d.noGravity = true;
            }
            SageVfx.Shake(c, 3f, 1600f);
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            if (!Live) {
                return false;
            }
            Rectangle h = Projectile.Center.getRectCentered(SageDirector.CrossArm * 2, SageDirector.CrossWidth);
            Rectangle v = Projectile.Center.getRectCentered(SageDirector.CrossWidth, SageDirector.CrossArm * 2);
            return targetHitbox.Intersects(h) || targetHitbox.Intersects(v);
        }

        public override bool PreDraw(ref Color lightColor) => false;

        /// <summary>闪光与爆炸都是光,批次须是 GodDraw.BeginAdditive</summary>
        internal void DrawLight() {
            Vector2 c = Projectile.Center;
            int telegraph = SageDirector.CrossTelegraph;
            if (Age < telegraph) {
                float p = Age / telegraph;
                float reach = SageDirector.CrossArm * GodDraw.EaseOut(Age / ReachFrames);
                float appear = GodDraw.Span(Age, 0f, 4f);
                float flicker = p > 0.72f ? 0.6f + 0.4f * MathF.Sin(Age * 2.2f) : 1f;
                float band = SageDirector.CrossWidth * 0.5f;
                foreach (Vector2 axis in new[] { Vector2.UnitX, Vector2.UnitY }) {
                    GodDraw.Line(c - axis * reach, c + axis * reach, band, GodDraw.Add(SageVfx.RuneLight, (0.05f + 0.1f * p) * appear), 0.08f);
                    GodDraw.Line(c - axis * reach, c + axis * reach, 1.1f + 1.8f * p, GodDraw.Add(Color.White, (0.3f + 0.6f * p) * flicker * appear), 0.06f);
                }
                GodDraw.Centered(GodDraw.ThinStar, c, GodDraw.Add(Color.White, (0.45f + 0.55f * p) * appear), 0f, 0.22f + 0.2f * p);
                return;
            }
            float after = GodDraw.Span(Age, telegraph, telegraph + SageDirector.CrossBlastFrames + SageDirector.CrossFade);
            float k = 1f - GodDraw.EaseOut(after);
            float arm = SageDirector.CrossArm;
            foreach (Vector2 axis in new[] { Vector2.UnitX, Vector2.UnitY }) {
                GodDraw.Line(c - axis * arm, c + axis * arm, SageDirector.CrossWidth * (0.7f + 0.6f * k), GodDraw.Add(SageVfx.RuneLight, 0.45f * k), 0.1f);
                GodDraw.Line(c - axis * arm, c + axis * arm, SageDirector.CrossWidth * 0.5f * (0.4f + 0.6f * k), GodDraw.Add(Color.White, 1.3f * k), 0.08f);
            }
            GodDraw.Centered(GodDraw.Flash, c, GodDraw.Add(Color.White, 0.9f * k), 0f, 0.45f * (0.6f + 0.4f * k));
        }
    }
}
