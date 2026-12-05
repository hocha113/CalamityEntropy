using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.NPCs.SandseaDragon;
using CalamityEntropy.Content.NPCs.SandseaDragon.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Core.Graphics;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Projectiles.SandseaDragon
{
    /// <summary>
    /// 蓝色大电球:先在龙嘴前 1.5 秒内由小涨到半径 7 格,随后追玩家 9 秒,初速 2、40 帧加到 4.8,每帧至多转 0.02 弧度,最后 30 帧缩小消失
    /// 球体走 VDPlasmaOrb(深蓝底、电蓝流丝、白热芯),球面窜出电丝、偶尔向外跳弧,周围十几粒发光砂粒在倾斜的轨道上绕转,屏幕在球周围被拉扯
    /// 命中带电 2 秒;追逐期间权威端每 40 帧对一次账
    /// ai[0] 本体下标,ai[1] 追的玩家;localAI[0] 存活帧
    /// </summary>
    public class SandseaStormOrb : SandseaHostileProjectile
    {
        public override string Texture => CEUtils.WhiteTexPath;
        public override int DebuffType => BuffID.Electrified;
        public override int DebuffTime => SandseaDirector.OrbElectrifiedFrames;

        /// <summary>着色器里球壳的归一半径,方块半边长 = 球半径 / 它</summary>
        private const float ShellRadius = 0.6f;
        /// <summary>球心在嘴前的距离:嘴尖外再让出这一比例的半径</summary>
        private const float MouthGap = 0.85f;
        private const float SnoutReach = 90f;
        private const int Filaments = 8;
        private const int Grains = 16;
        /// <summary>砂粒轨道半径的范围,按球半径计</summary>
        private const float GrainOrbitMin = 1.15f;
        private const float GrainOrbitMax = 1.75f;
        /// <summary>球体判定比可见球小一圈</summary>
        private const float HitShrink = 0.9f;
        /// <summary>缩到这么小以后不再有判定</summary>
        private const float HarmlessRadius = 30f;
        /// <summary>追逐时低沉的嗡鸣间隔</summary>
        private const int HumInterval = 40;
        private static readonly Color Deep = new Color(6, 14, 40);
        private static readonly Color Core = new Color(222, 244, 255);
        private static readonly Color Grain = new Color(255, 222, 150);

        private float Age => Projectile.localAI[0];
        private static int ReleaseAge => SandseaDirector.OrbCharge;
        private static int ShrinkAge => SandseaDirector.OrbCharge + SandseaDirector.OrbChase;
        private bool Released => Age >= ReleaseAge;

        private readonly List<Vector2>[] filaments = new List<Vector2>[Filaments];
        private readonly float[] filamentAngle = new float[Filaments];
        private readonly List<Vector2> leap = new();
        private float leapLife;
        private readonly float[] grainPhase = new float[Grains];
        private readonly float[] grainTilt = new float[Grains];
        private readonly float[] grainOrbit = new float[Grains];
        private float seed;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = (int)(SandseaDirector.OrbRadius * 4f);
        }

        public override void SetExtraDefaults() {
            Projectile.width = 40;
            Projectile.height = 40;
        }

        public override bool ShouldUpdatePosition() => Released;

        private float Radius {
            get {
                float r = SandseaDirector.OrbRadius;
                if (!Released) {
                    return r * GodDraw.EaseOut(Age / ReleaseAge);
                }
                if (Age >= ShrinkAge) {
                    return r * (1f - SandseaDirector.Progress((int)Age, ShrinkAge, SandseaDirector.OrbShrink));
                }
                return r * (1f + 0.03f * MathF.Sin(Age * 0.21f));
            }
        }

        public override void AI() {
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = SandseaDirector.OrbLife + 2;
                seed = Main.rand.NextFloat(10f);
                for (int i = 0; i < Filaments; i++) {
                    filaments[i] = new List<Vector2>();
                    filamentAngle[i] = i * MathHelper.TwoPi / Filaments + Main.rand.NextFloat(-0.3f, 0.3f);
                }
                for (int i = 0; i < Grains; i++) {
                    grainPhase[i] = Main.rand.NextFloat(MathHelper.TwoPi);
                    grainTilt[i] = Main.rand.NextFloat(-1.2f, 1.2f);
                    grainOrbit[i] = Main.rand.NextFloat(GrainOrbitMin, GrainOrbitMax);
                }
            }
            Projectile.localAI[0]++;

            if (!Released) {
                SandseaDragonHead head = OwnerHead(Projectile.ai[0]);
                if (head == null || head.Context.Dying) {
                    Projectile.Kill();
                    return;
                }
                Vector2 facing = head.SegmentAngles[0].ToRotationVector2();
                Projectile.Center = head.SnoutWorld(SnoutReach) + facing * (Radius * MouthGap);
                Projectile.velocity = Vector2.Zero;
            }
            else if (Age == ReleaseAge) {
                Player target = Target();
                Vector2 dir = target != null ? (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitX) : Vector2.UnitX;
                Projectile.velocity = dir * SandseaDirector.OrbSpeedStart;
            }
            else if (Age < ShrinkAge) {
                Chase();
            }
            else {
                Projectile.velocity *= 0.95f;
            }

            if (Main.dedServ) {
                return;
            }
            float radius = Radius;
            Lighting.AddLight(Projectile.Center, new Vector3(0.35f, 0.7f, 1.3f) * (radius / SandseaDirector.OrbRadius));
            SandseaScreenFx.ReportLens(Projectile.Center, 0.07f * (radius / SandseaDirector.OrbRadius), radius * 2.4f);
            UpdateArcs();
            if (Released && (int)Age % HumInterval == 0 && Age < ShrinkAge) {
                SandseaVfx.Sound(SoundID.DD2_LightningAuraZap with { Volume = 0.55f, Pitch = -0.5f, MaxInstances = 2 }, Projectile.Center);
            }
            if (Main.rand.NextBool(3)) {
                Vector2 at = Projectile.Center + Main.rand.NextVector2CircularEdge(radius, radius) * Main.rand.NextFloat(1f, 1.3f);
                Dust d = Dust.NewDustPerfect(at, DustID.Electric, Main.rand.NextVector2Circular(2f, 2f), 0, default, Main.rand.NextFloat(0.6f, 1f));
                d.noGravity = true;
            }
        }

        private Player Target() {
            int index = (int)Projectile.ai[1];
            if (index >= 0 && index < Main.maxPlayers && Main.player[index].active && !Main.player[index].dead) {
                return Main.player[index];
            }
            Player best = null;
            float bestDist = float.MaxValue;
            foreach (Player player in Main.ActivePlayers) {
                float dist = player.DistanceSQ(Projectile.Center);
                if (!player.dead && dist < bestDist) {
                    bestDist = dist;
                    best = player;
                }
            }
            return best;
        }

        /// <summary>转向很差的追踪:速度 40 帧内从 2 加到 4.8,航向每帧至多转 OrbTurnRate</summary>
        private void Chase() {
            float speed = MathHelper.Lerp(SandseaDirector.OrbSpeedStart, SandseaDirector.OrbSpeed,
                SandseaDirector.Progress((int)Age - ReleaseAge, 0, SandseaDirector.OrbAccelFrames));
            float heading = Projectile.velocity.LengthSquared() > 0.01f ? Projectile.velocity.ToRotation() : 0f;
            Player target = Target();
            if (target != null) {
                heading = heading.AngleTowards((target.Center - Projectile.Center).ToRotation(), SandseaDirector.OrbTurnRate);
            }
            Projectile.velocity = heading.ToRotationVector2() * speed;
            if (Main.netMode == NetmodeID.Server && ((int)Age - ReleaseAge) % SandseaDirector.OrbSyncInterval == 0) {
                Projectile.netUpdate = true;
            }
        }

        /// <summary>电丝每 3 帧重抖,端点角度缓慢游走;偶尔向外跳一道弧</summary>
        private void UpdateArcs() {
            for (int i = 0; i < Filaments; i++) {
                filamentAngle[i] += 0.03f * (i % 2 == 0 ? 1f : -1f);
            }
            for (int i = 0; i < Grains; i++) {
                grainPhase[i] += 0.045f + 0.02f * (i % 3);
            }
            leapLife -= 1f;
            if ((int)Age % 3 == 0) {
                for (int i = 0; i < Filaments; i++) {
                    Vector2 end = filamentAngle[i].ToRotationVector2() * Main.rand.NextFloat(0.88f, 1f);
                    SandseaVfx.BuildArc(filaments[i], Main.rand.NextVector2Circular(0.15f, 0.15f), end, 5, 0.2f, Main.rand);
                }
            }
            if (leapLife <= 0f && Main.rand.NextFloat() < 0.08f) {
                float a = Main.rand.NextFloat(MathHelper.TwoPi);
                Vector2 from = a.ToRotationVector2();
                Vector2 to = (a + Main.rand.NextFloat(-0.7f, 0.7f)).ToRotationVector2() * Main.rand.NextFloat(1.4f, 2.1f);
                SandseaVfx.BuildArc(leap, from, to, 5, 0.28f, Main.rand);
                leapLife = 5f;
                if (Main.rand.NextBool(2)) {
                    SandseaVfx.Sound(SoundID.DD2_LightningBugZap with { Volume = 0.5f, MaxInstances = 3 }, Projectile.Center);
                }
            }
        }

        public override bool? CanDamage() => Age >= SandseaDirector.OrbHarmlessFrames && Radius > HarmlessRadius ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => CircleHits(Projectile.Center, Radius * HitShrink, targetHitbox);

        public override bool PreDraw(ref Color lightColor) {
            float radius = Radius;
            if (radius < 1f) {
                return false;
            }
            Vector2 center = Projectile.Center;
            //满蓄力 1.0 时白热芯会吃掉大半个球面(沙盒 Sandsea_orb_storm),追逐期压在 0.8 上下
            float charge = Released ? 0.72f + 0.08f * MathF.Sin(Age * 0.3f) : GodDraw.EaseOut(Age / ReleaseAge) * 0.75f;

            //背面的砂粒先画,球体压在上面,正面的砂粒最后画
            GodDraw.BeginAdditive();
            DrawGrains(center, radius, false);
            GodDraw.End();

            DrawBody(center, radius, charge);

            GodDraw.BeginAdditive();
            float w = MathHelper.Clamp(radius * 0.035f, 1.5f, 4f);
            List<Vector2> scratch = new List<Vector2>(8);
            for (int i = 0; i < Filaments; i++) {
                if (filaments[i] == null || filaments[i].Count < 2) {
                    continue;
                }
                scratch.Clear();
                foreach (Vector2 p in filaments[i]) {
                    scratch.Add(center + p * radius);
                }
                SandseaVfx.DrawArc(scratch, SandseaVfx.StormBlue, Core, w, 0.75f, 0.4f);
            }
            if (leapLife > 0f && leap.Count > 1) {
                scratch.Clear();
                foreach (Vector2 p in leap) {
                    scratch.Add(center + p * radius);
                }
                SandseaVfx.DrawArc(scratch, SandseaVfx.StormBlue, Core, w * 1.2f, leapLife / 5f, 0.3f);
            }
            DrawGrains(center, radius, true);
            Texture2D glow = GodDraw.Glow;
            GodDraw.Centered(glow, center, GodDraw.Add(SandseaVfx.StormBlue, 0.4f), 0f, radius * 3.2f / glow.Width);
            GodDraw.End();
            return false;
        }

        /// <summary>砂粒在倾斜的圆轨道上绕球转,纵深决定大小与亮度;front 为真只画转到前面的</summary>
        private void DrawGrains(Vector2 center, float radius, bool front) {
            Texture2D glow = GodDraw.Glow;
            for (int i = 0; i < Grains; i++) {
                float phase = grainPhase[i];
                float depth = MathF.Sin(phase);
                if ((depth >= 0f) != front) {
                    continue;
                }
                Vector2 flat = new Vector2(MathF.Cos(phase), depth * 0.35f) * (radius * grainOrbit[i]);
                Vector2 pos = center + flat.RotatedBy(grainTilt[i]);
                float near = 0.6f + 0.4f * (depth * 0.5f + 0.5f);
                GodDraw.Centered(glow, pos, GodDraw.Add(Grain, 0.9f * near), 0f, 0.05f * near);
                GodDraw.Centered(glow, pos, GodDraw.Add(Color.White, 0.6f * near), 0f, 0.02f * near);
            }
        }

        /// <summary>球体:VDPlasmaOrb;缺失时退回真 alpha 暗底加加法的核</summary>
        private void DrawBody(Vector2 center, float radius, float charge) {
            Effect fx = CEEffectAssets.VDPlasmaOrb?.Value;
            Texture2D glow = GodDraw.Glow;
            if (fx == null) {
                Main.EntitySpriteDraw(glow, center - Main.screenPosition, null, Deep, 0f, glow.Size() / 2f, radius * 2.4f / glow.Width, SpriteEffects.None, 0);
                Color core = Core;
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
            fx.Parameters["uColorMain"]?.SetValue(SandseaVfx.StormBlue.ToVector3());
            fx.Parameters["uColorCore"]?.SetValue(Core.ToVector3());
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
