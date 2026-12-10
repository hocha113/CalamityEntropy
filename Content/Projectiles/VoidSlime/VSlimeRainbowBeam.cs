using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using VSlimeVfx = CalamityEntropy.Content.NPCs.VoidSlime.VSlimeVfx;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>
    /// 彩虹激光2.0射线(164/328/492,VSlimeRenderer合批):先亮预警线再转彩虹射线
    /// ai[0]朝向,velocity不移动(X=预警+1000*熄灭帧,Y=持续帧,随生成同步)
    /// </summary>
    public class VSlimeRainbowBeam : VSlimeBatchedProjectile
    {
        private const float WarnHalfWidth = 4f;

        public override string Texture => CEUtils.WhiteTexPath;

        private int Warn => (int)Projectile.velocity.X % 1000;
        private int Fade => Math.Max(1, (int)Projectile.velocity.X / 1000);
        private int Active => (int)Projectile.velocity.Y;
        private float Age => Projectile.localAI[0];
        private bool Live => Age >= Warn && Age < Warn + Active;
        internal override float CullMargin => 6000f;

        /// <summary>编码velocity(预警/持续/熄灭帧数)</summary>
        public static Vector2 Timing(int warn, int active, int fade) => new Vector2(warn + 1000 * fade, active);

        public override void SetExtraDefaults() {
            Projectile.width = 16;
            Projectile.height = 16;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = Warn + Active + Fade;
                Projectile.rotation = Projectile.ai[0];
            }
            Projectile.localAI[0]++;
            if (Age == Warn && !Main.dedServ) {
                VSlimeVfx.Cue("void_laser", Projectile.Center, 1.15f, 0.55f, 3);
                SoundEngine.PlaySound(SoundID.Item72 with { Volume = 0.5f, Pitch = 0.4f, MaxInstances = 4 }, Projectile.Center);
            }
            if (Live && !Main.dedServ) {
                (Vector2 a, Vector2 b) = Ends();
                DelegateMethods.v3_1 = new Vector3(0.6f, 0.5f, 0.9f);
                Utils.PlotTileLine(a, b, 26f, DelegateMethods.CastLightOpen);
            }
        }

        private (Vector2, Vector2) Ends() {
            Vector2 dir = Projectile.rotation.ToRotationVector2();
            return (Projectile.Center - dir * VSlimeDirector.Laser2Length, Projectile.Center + dir * VSlimeDirector.Laser2Length);
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            if (!Live || Age < Warn + 3) {
                return false;
            }
            (Vector2 a, Vector2 b) = Ends();
            float point = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), a, b, VSlimeDirector.Laser2HitHalfWidth * 2f, ref point);
        }

        internal override bool GetLine(out VSlimeLine line) {
            (Vector2 a, Vector2 b) = Ends();
            if (Age < Warn) {
                float p = Age / Math.Max(1, Warn);
                float flicker = p > 0.75f ? 0.7f + 0.3f * MathF.Sin(Age * 1.7f) : 1f;
                line = new VSlimeLine {
                    Start = a,
                    End = b,
                    HalfWidth = WarnHalfWidth + 3f * p,
                    Intensity = GodDraw.Span(Age, 0f, 6f) * (0.55f + 0.45f * p) * flicker,
                    Hue = Projectile.ai[0] * 0.16f,
                };
                return true;
            }
            //6帧起满,熄灭段收细
            float ignite = GodDraw.Span(Age, Warn, Warn + 6) * GodDraw.Span(Projectile.timeLeft, 0f, Fade);
            line = new VSlimeLine {
                Start = a,
                End = b,
                HalfWidth = VSlimeDirector.Laser2DrawHalfWidth * (0.55f + 0.45f * ignite),
                Intensity = ignite,
                Hue = Projectile.ai[0] * 0.16f,
                Wobble = 1f,
                Beam = true,
            };
            return ignite > 0.01f;
        }
    }
}
