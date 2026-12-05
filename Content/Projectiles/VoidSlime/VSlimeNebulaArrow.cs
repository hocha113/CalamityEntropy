using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using VSlimeVfx = CalamityEntropy.Content.NPCs.VoidSlime.VSlimeVfx;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>
    /// 紫色星云箭矢:细长的紫色箭头拖一条星云尾,出手后加速到上限;伤害 144 / 288 / 432
    /// ai[0] 预警帧数,大于 0 时先原地亮一条彩色预警线,到点再沿线射出(二阶段辉星坠落里从屏幕外打来的那种)
    /// 预警期间速度只记方向,不移动;由 VSlimeRenderer 合批画
    /// </summary>
    public class VSlimeNebulaArrow : VSlimeBatchedProjectile
    {
        private const int TrailLength = 9;
        private const float WarnLength = 2600f;
        private static readonly Color HeadColor = new(232, 150, 255);
        private static readonly Color TailColor = new(96, 28, 176);

        public override string Texture => CEUtils.WhiteTexPath;

        private int Warn => (int)Projectile.ai[0];
        private float Age => Projectile.localAI[0];
        private bool Flying => Age >= Warn;
        private Vector2 Dir => Projectile.velocity.SafeNormalize(Vector2.UnitX);
        private float Appear => GodDraw.Span(Age - Warn, 0f, 4f) * GodDraw.Span(Projectile.timeLeft, 0f, 10f);
        internal override float CullMargin => Flying ? 400f : WarnLength;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 20;
            Projectile.height = 20;
        }

        public override bool ShouldUpdatePosition() => Flying;

        public override void AI() {
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = Warn + VSlimeDirector.ArrowLife;
            }
            Projectile.localAI[0]++;
            Projectile.rotation = Projectile.velocity.ToRotation();
            if (!Flying) {
                return;
            }
            if (Age == Warn && !Main.dedServ) {
                SoundEngine.PlaySound(SoundID.Item117 with { Volume = 0.45f, Pitch = 0.3f, MaxInstances = 8 }, Projectile.Center);
            }
            float speed = Projectile.velocity.Length();
            if (speed < VSlimeDirector.ArrowMaxSpeed) {
                Projectile.velocity *= Math.Min(1.035f, VSlimeDirector.ArrowMaxSpeed / Math.Max(speed, 0.01f));
            }
            if (!Main.dedServ && Main.rand.NextBool(3)) {
                Dust d = Dust.NewDustPerfect(Projectile.Center - Dir * Main.rand.NextFloat(10f, 40f), DustID.PurpleTorch, -Dir * 1.5f, 100, default, 1.1f);
                d.noGravity = true;
            }
            Lighting.AddLight(Projectile.Center, 0.5f, 0.25f, 0.8f);
        }

        /// <summary>判定是箭身那一段胶囊,箭头在前</summary>
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            if (!Flying) {
                return false;
            }
            float point = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center - Dir * 22f, Projectile.Center + Dir * 10f, 16f, ref point);
        }

        internal override bool GetLine(out VSlimeLine line) {
            line = default;
            if (Flying || Warn <= 0) {
                return false;
            }
            float p = Age / Warn;
            float flicker = p > 0.7f ? 0.65f + 0.35f * MathF.Sin(Age * 1.8f) : 1f;
            line = new VSlimeLine {
                Start = Projectile.Center,
                End = Projectile.Center + Dir * WarnLength,
                HalfWidth = 4f + 3f * p,
                Intensity = GodDraw.Span(Age, 0f, 5f) * (0.6f + 0.4f * p) * flicker,
                Hue = Projectile.identity * 0.37f,
            };
            return true;
        }

        internal override void AddTrail() {
            if (!Flying || VSlimeTrail.Gather(Projectile, TrailLength + 1) < 2) {
                return;
            }
            VSlimeTrail.AddLerp(11f, HeadColor, TailColor, 0.9f * Appear);
        }

        /// <summary>纺锤光拉成箭身,外层紫、内层白;身后两团星云絮随时间抖动</summary>
        internal override void DrawLight(SpriteBatch sb) {
            if (!Flying) {
                return;
            }
            float a = Appear;
            Texture2D spindle = GodDraw.Spindle;
            Texture2D glow = GodDraw.Glow;
            Vector2 pos = Projectile.Center - Main.screenPosition;
            float rot = Projectile.rotation + MathHelper.PiOver2;
            float time = Age * 0.2f;
            for (int k = 1; k <= 2; k++) {
                Vector2 puff = pos - Dir * (16f * k) + Dir.RotatedBy(MathHelper.PiOver2) * (5f * MathF.Sin(time + k * 2.1f));
                sb.Draw(glow, puff, null, GodDraw.Add(VSlimeVfx.VoidBright, 0.35f * a / k), 0f, glow.Size() / 2f, 0.16f + 0.05f * k, SpriteEffects.None, 0f);
            }
            sb.Draw(spindle, pos, null, GodDraw.Add(HeadColor, 0.95f * a), rot, spindle.Size() / 2f, new Vector2(0.75f, 1.35f), SpriteEffects.None, 0f);
            sb.Draw(spindle, pos, null, GodDraw.Add(Color.White, a), rot, spindle.Size() / 2f, new Vector2(0.35f, 0.9f), SpriteEffects.None, 0f);
        }
    }
}
