using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.NPCs.SandseaDragon;
using CalamityEntropy.Content.NPCs.SandseaDragon.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidDestroyer;
using CalamityEntropy.Content.Particles.CalamityPorts;
using CalamityEntropy.Core.Graphics;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.Projectiles.SandseaDragon
{
    /// <summary>
    /// 沙漠幽魂诅咒中心的紫色带电能量球:40 帧凝聚,随后 4 秒里每一发诅咒射出时鼓一下,再胀 36 帧爆开,爆炸半径 210
    /// 球体走 VDPlasmaOrb(暗紫深底、紫色流丝、淡紫白热芯),外面一圈真 alpha 的暗影光晕压暗周围,球面窜出紫色电触须,紫焰粒子螺旋着被吸进去
    /// 球体本身有接触伤害,爆炸与接触同档;诅咒由状态按同一时钟射出
    /// ai[0] 本体下标;localAI[0] 存活帧,localAI[2] 失去本体后的消散帧
    /// </summary>
    public class SandseaCurseCore : SandseaHostileProjectile
    {
        public override string Texture => CEUtils.WhiteTexPath;

        /// <summary>着色器里球壳的归一半径,方块半边长 = 球半径 / 它</summary>
        private const float ShellRadius = 0.6f;
        private const int Tentacles = 7;
        /// <summary>触须末端离球心的距离,按球半径计</summary>
        private const float TentacleReachMin = 1.45f;
        private const float TentacleReachMax = 2.3f;
        /// <summary>每一发诅咒射出时球体鼓起的幅度与回落帧数</summary>
        private const float ShotPulse = 0.08f;
        private const int ShotPulseFrames = 6;
        /// <summary>暗影光晕的半径,按球半径计</summary>
        private const float ShadowReach = 2.4f;
        /// <summary>失去本体后多少帧散尽</summary>
        private const int FizzleFrames = 20;
        /// <summary>球内深底与芯色:芯压成暗紫,球体读作暗影旋涡而不是白光球(沙盒 Sandsea_orb_curse 比过)</summary>
        private static readonly Color Deep = new Color(10, 1, 18);
        private static readonly Color CoreTint = new Color(130, 70, 180);

        private float Age => Projectile.localAI[0];
        private ref float Fizzle => ref Projectile.localAI[2];
        private static int ExplodeAge => SandseaDirector.CoreExplodeAge;
        private bool Exploded => Age >= ExplodeAge;
        private float Swell => SandseaDirector.Progress((int)Age, SandseaDirector.CoreGrow + SandseaDirector.CoreFireFrames, SandseaDirector.CoreSwell);

        private readonly List<Vector2>[] tentacles = new List<Vector2>[Tentacles];
        private readonly float[] tentacleAngle = new float[Tentacles];
        private readonly float[] tentacleDrift = new float[Tentacles];
        private float seed;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = (int)(SandseaDirector.CoreBlastRadius * 2f) + 200;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 64;
            Projectile.height = 64;
        }

        public override bool ShouldUpdatePosition() => false;

        /// <summary>当前的球半径:凝聚时由小到大,发射期间每发鼓一下,胀爆前膨胀到 1.7 倍并抖动</summary>
        private float Radius {
            get {
                if (Exploded) {
                    return 0f;
                }
                float r = SandseaDirector.CoreRadius * GodDraw.EaseOut(Age / SandseaDirector.CoreGrow);
                if (Age >= SandseaDirector.CoreGrow) {
                    int sinceShot = (int)(Age - SandseaDirector.CoreGrow) % SandseaDirector.CoreFireInterval;
                    float firing = Age < SandseaDirector.CoreGrow + SandseaDirector.CoreFireFrames ? 1f : 0f;
                    r *= 1f + ShotPulse * firing * Math.Max(0f, 1f - sinceShot / (float)ShotPulseFrames);
                }
                float swell = Swell;
                r *= MathHelper.Lerp(1f, SandseaDirector.CoreSwellScale, GodDraw.EaseIn(swell)) * (1f + 0.05f * swell * MathF.Sin(Age * 1.3f));
                float fizzle = 1f - Fizzle / FizzleFrames;
                return r * fizzle;
            }
        }

        public override void AI() {
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = ExplodeAge + SandseaDirector.CoreFade + 4;
                seed = Main.rand.NextFloat(10f);
                for (int i = 0; i < Tentacles; i++) {
                    tentacles[i] = new List<Vector2>();
                    tentacleAngle[i] = i * MathHelper.TwoPi / Tentacles + Main.rand.NextFloat(-0.3f, 0.3f);
                    tentacleDrift[i] = Main.rand.NextFloat(-0.05f, 0.05f);
                }
                SandseaVfx.Sound(SoundID.Item117 with { Volume = 0.8f, Pitch = -0.6f, MaxInstances = 2 }, Projectile.Center);
            }
            Projectile.localAI[0]++;
            Projectile.velocity = Vector2.Zero;

            SandseaDragonHead head = OwnerHead(Projectile.ai[0]);
            if ((head == null || head.Context.Dying) && !Exploded) {
                Fizzle++;
                if (Fizzle >= FizzleFrames) {
                    Projectile.Kill();
                }
                return;
            }

            if (Age == ExplodeAge) {
                Explode();
            }
            if (Main.dedServ || Exploded) {
                return;
            }
            float radius = Radius;
            float swell = Swell;
            Lighting.AddLight(Projectile.Center, new Vector3(0.6f, 0.25f, 1f) * (radius / SandseaDirector.CoreRadius));
            SandseaScreenFx.ReportLens(Projectile.Center, 0.03f + 0.05f * swell, radius * 3f);
            UpdateTentacles(radius);
            //紫焰螺旋着被吸进球里,胀爆前改成往外迸
            if (Main.rand.NextFloat() < 0.6f) {
                float a = Main.rand.NextFloat(MathHelper.TwoPi);
                float dist = radius * Main.rand.NextFloat(1.8f, 3.2f);
                Vector2 pos = Projectile.Center + a.ToRotationVector2() * dist;
                Vector2 inward = (Projectile.Center - pos).SafeNormalize(Vector2.Zero);
                Vector2 v = swell > 0.3f ? -inward * Main.rand.NextFloat(3f, 8f) : (inward * 4f + inward.RotatedBy(MathHelper.PiOver2) * 3f);
                Dust d = Dust.NewDustPerfect(pos, DustID.PurpleTorch, v, 80, default, Main.rand.NextFloat(1.2f, 1.9f));
                d.noGravity = true;
            }
            if (swell > 0f && Main.rand.NextFloat() < swell) {
                SandseaVfx.Sparks(Projectile.Center + Main.rand.NextVector2CircularEdge(radius, radius), SandseaVfx.Curse, 1, 9f, 18);
            }
            if (swell > 0f && (int)Age % 9 == 0) {
                SandseaVfx.Sound(SoundID.DD2_LightningAuraZap with { Volume = 0.4f + 0.5f * swell, Pitch = 0.4f * swell, MaxInstances = 3 }, Projectile.Center);
            }
        }

        /// <summary>触须每 3 帧重抖一次,末端角度缓慢游走,胀爆前伸得更长</summary>
        private void UpdateTentacles(float radius) {
            for (int i = 0; i < Tentacles; i++) {
                tentacleAngle[i] += tentacleDrift[i];
                if (Main.rand.NextBool(40)) {
                    tentacleDrift[i] = Main.rand.NextFloat(-0.05f, 0.05f);
                }
            }
            if ((int)Age % 3 != 0) {
                return;
            }
            float reach = MathHelper.Lerp(TentacleReachMin, TentacleReachMax, 0.4f + 0.6f * Swell);
            for (int i = 0; i < Tentacles; i++) {
                Vector2 dir = tentacleAngle[i].ToRotationVector2();
                Vector2 from = Projectile.Center + dir * radius * 0.92f;
                Vector2 to = Projectile.Center + (tentacleAngle[i] + Main.rand.NextFloat(-0.4f, 0.4f)).ToRotationVector2() * radius * Main.rand.NextFloat(TentacleReachMin, reach);
                SandseaVfx.BuildArc(tentacles[i], from, to, 6, radius * 0.22f, Main.rand);
            }
        }

        /// <summary>胀爆:向外喷涌的紫色流焰壳、碎焰、电火花、重震屏;10 发诅咒由状态放</summary>
        private void Explode() {
            if (Main.dedServ) {
                return;
            }
            float radius = SandseaDirector.CoreBlastRadius;
            PRTLoader.NewParticle<PRT_VDVoidBlast>(Projectile.Center, Vector2.Zero, Color.White, radius)
                .Configure(SandseaDirector.CoreFade + 10, 0.7f, SandseaVfx.CurseHot, SandseaVfx.Curse, SandseaVfx.CurseDeep);
            PRTLoader.NewParticle<PRT_VDVoidBlast>(Projectile.Center, Vector2.Zero, Color.White, radius * 0.55f)
                .Configure(16, 0.2f, Color.White, SandseaVfx.CurseHot, SandseaVfx.Curse);
            for (int i = 0; i < 30; i++) {
                Vector2 v = Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(6f, 18f);
                PRTLoader.NewParticle<PRT_SparkCal>(Projectile.Center, v, Color.Lerp(SandseaVfx.Curse, Color.White, Main.rand.NextFloat(0.5f)), Main.rand.NextFloat(0.7f, 1.2f))
                    .Configure(false, Main.rand.Next(22, 40));
            }
            for (int i = 0; i < 40; i++) {
                Dust d = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(radius * 0.4f, radius * 0.4f), DustID.PurpleTorch,
                    Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(6f, 14f), 60, default, Main.rand.NextFloat(1.6f, 2.6f));
                d.noGravity = true;
            }
            SandseaVfx.Cue("explosionbig", Projectile.Center, 0.9f, 0.9f, 2);
            SandseaVfx.Sound(SoundID.Item94 with { Volume = 0.9f, Pitch = -0.3f, MaxInstances = 2 }, Projectile.Center);
            SandseaVfx.Shake(Projectile.Center, 10f);
        }

        public override bool? CanDamage() {
            if (Fizzle > 0f) {
                return false;
            }
            bool body = Age >= SandseaDirector.CoreGrow && !Exploded;
            bool blast = Exploded && Age < ExplodeAge + SandseaDirector.CoreBlastFrames;
            return body || blast ? null : false;
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            float radius = Exploded ? SandseaDirector.CoreBlastRadius : Radius * 0.85f;
            return CircleHits(Projectile.Center, radius, targetHitbox);
        }

        public override bool PreDraw(ref Color lightColor) {
            float radius = Radius;
            if (Exploded || radius < 1f) {
                return false;
            }
            float swell = Swell;
            Vector2 center = Projectile.Center + Main.rand.NextVector2Circular(3f, 3f) * swell;
            float charge = MathHelper.Clamp(0.2f + 0.6f * swell + 0.1f * MathF.Sin(Age * 0.4f), 0f, 0.85f);

            //暗影光晕:真 alpha,压暗能量球周围,亮背景上也立得住
            Texture2D glow = CEUtils.getExtraTex("Glow");
            Main.EntitySpriteDraw(glow, center - Main.screenPosition, null, Deep * 0.7f, 0f, glow.Size() / 2f, radius * ShadowReach * 2f / glow.Width, SpriteEffects.None, 0);

            DrawBody(center, radius, charge);

            GodDraw.BeginAdditive();
            float flicker = 0.85f + 0.15f * MathF.Sin(Age * 0.9f);
            float width = MathHelper.Clamp(radius * 0.06f, 2f, 5f);
            for (int i = 0; i < Tentacles; i++) {
                if (tentacles[i] == null || tentacles[i].Count < 2) {
                    continue;
                }
                SandseaVfx.DrawArc(tentacles[i], SandseaVfx.Curse, SandseaVfx.CurseHot, width, (0.6f + 0.4f * swell) * flicker, 0.2f);
            }
            GodDraw.Centered(glow, center, GodDraw.Add(SandseaVfx.Curse, 0.35f + 0.4f * swell), 0f, radius * 3f / glow.Width);
            GodDraw.End();
            return false;
        }

        /// <summary>球体:VDPlasmaOrb;缺失时退回真 alpha 暗底加加法的核</summary>
        private void DrawBody(Vector2 center, float radius, float charge) {
            Effect fx = CEEffectAssets.VDPlasmaOrb?.Value;
            Texture2D glow = CEUtils.getExtraTex("Glow");
            if (fx == null) {
                Main.EntitySpriteDraw(glow, center - Main.screenPosition, null, Deep, 0f, glow.Size() / 2f, radius * 2.4f / glow.Width, SpriteEffects.None, 0);
                Color core = SandseaVfx.CurseHot;
                core.A = 0;
                Main.EntitySpriteDraw(glow, center - Main.screenPosition, null, core, 0f, glow.Size() / 2f, radius * 1.1f / glow.Width, SpriteEffects.None, 0);
                return;
            }
            Main.spriteBatch.EnterShaderRegion(BlendState.AlphaBlend, fx);
            GraphicsDevice gd = Main.instance.GraphicsDevice;
            gd.Textures[1] = CEUtils.getExtraTex("SwirlNoise");
            gd.SamplerStates[1] = SamplerState.LinearWrap;
            gd.Textures[2] = CEUtils.getExtraTex("GradientNoise");
            gd.SamplerStates[2] = SamplerState.LinearWrap;
            fx.Parameters["uTime"]?.SetValue(Main.GlobalTimeWrappedHourly);
            fx.Parameters["uCharge"]?.SetValue(charge);
            fx.Parameters["uOpacity"]?.SetValue(1f);
            fx.Parameters["uRadius"]?.SetValue(ShellRadius);
            fx.Parameters["uSeed"]?.SetValue(seed);
            fx.Parameters["uColorMain"]?.SetValue(SandseaVfx.Curse.ToVector3());
            fx.Parameters["uColorCore"]?.SetValue(CoreTint.ToVector3());
            fx.Parameters["uColorDeep"]?.SetValue(Deep.ToVector3());
            fx.CurrentTechnique.Passes[0].Apply();
            Texture2D white = CEExtraAssets.white ?? CEUtils.getExtraTex("white");
            float half = radius / ShellRadius;
            Main.spriteBatch.Draw(white, center - Main.screenPosition, null, Color.White, 0f, white.Size() / 2f, half * 2f / white.Width, SpriteEffects.None, 0f);
            Main.spriteBatch.ExitShaderRegion();
            gd.Textures[1] = null;
            gd.Textures[2] = null;
        }
    }
}
