using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using CalamityEntropy.Core.Integrations.BossLog;
using InnoVault;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess
{
    /// <summary>
    /// 太阳女神图鉴舞台:复用战斗端双翼/本体/7 帧手臂几何、日轮光芒、掌心光印与三维环绕残影;
    /// 巡游施法(双掌印与金焰)→ 蓄势三维残影与炽翼横掠 → 三阶段升华(高举双臂、12 芒日轮、金光遮蔽与冲击波)
    /// </summary>
    internal sealed class SunGoddessPortraitActor : CEBossPortraitActor
    {
        public static SunGoddessPortraitActor Instance => instance ??= new SunGoddessPortraitActor();
        private static SunGoddessPortraitActor instance;

        private const string TexRoot = "CalamityEntropy/Content/NPCs/SunMoonGods/Goddess/";

        [VaultLoaden(TexRoot + "SunGoddess")]
        internal static Asset<Texture2D> BodyTex = null;
        [VaultLoaden(TexRoot + "SunGoddessWing")]
        internal static Asset<Texture2D> WingTex = null;
        [VaultLoaden(TexRoot + "SunGoddessArm")]
        internal static Asset<Texture2D> ArmTex = null;

        private const float BodyScale = 0.84f;
        private const float HaloBaseRadius = 84f;
        private const float CycleLength = 12.2f;
        private const float CastEnd = 3.8f;
        private const float SpinEnd = 5.1f;
        private const float DashEnd = 6.3f;
        private const float AscendEnd = 10.3f;
        private const int TrailLength = 10;

        private readonly CEPortraitMotes motes = new();
        private readonly Vector2[] oldPos = new Vector2[TrailLength];
        private readonly float[] oldRot = new float[TrailLength];

        private Vector2 pos;
        private Vector2 prevPos;
        private float rot;
        private float wingPhase;
        private float wingPose;
        private float haloGlow;
        private float haloPulse;
        private float bodyGlow;
        private float shroud;
        private float castLeft;
        private float castRight;
        private int armLeft;
        private int armRight;
        private float dashSpin;
        private float spinClock;
        private float dashAfterimage;
        private float shockwave;
        private float ascendBlend;
        private float cycle;
        private float dashDir = 1f;
        private bool castBurstDone;
        private bool shockBurstDone;
        private float emberTimer;

        public override Vector2 SceneHalfSize => new(300f, 250f);

        public override CEBossLogTheme Theme => SunGoddessLogTheme.Instance;

        private SunGoddessPortraitActor() { }

        protected override void Reset() {
            motes.Clear();
            cycle = 0f;
            dashDir = 1f;
            pos = new Vector2(0f, 16f);
            prevPos = pos;
            rot = 0f;
            wingPhase = 0f;
            wingPose = 0f;
            haloGlow = 0.45f;
            haloPulse = 0f;
            bodyGlow = 0f;
            shroud = 0f;
            castLeft = castRight = 0f;
            armLeft = armRight = 0;
            dashSpin = spinClock = dashAfterimage = shockwave = ascendBlend = 0f;
            castBurstDone = shockBurstDone = false;
            emberTimer = 0f;
            for (int i = 0; i < TrailLength; i++) {
                oldPos[i] = pos;
                oldRot[i] = 0f;
            }
        }

        protected override void Update(float dt) {
            float frames = dt * 60f;
            prevPos = pos;
            cycle += dt;
            if (cycle >= CycleLength) {
                cycle -= CycleLength;
                dashDir = -dashDir;
                castBurstDone = false;
                shockBurstDone = false;
            }

            float wantWing = 0f;
            float wantHalo = 0.45f;
            float wantBodyGlow = 0f;
            float wantShroud = 0f;
            float wantCastL = 0f;
            float wantCastR = 0f;
            int wantArmL = 0;
            int wantArmR = 0;
            float wantSpin = 0f;
            float wantAscend = 0f;

            if (cycle < CastEnd) {
                //巡游与双掌施法
                Vector2 target = new(MathF.Sin(Time * 0.65f) * 86f, 18f + MathF.Sin(Time * 1.3f) * 20f);
                pos += (target - pos) * MathHelper.Clamp(0.06f * frames, 0f, 1f);
                if (cycle > 1.1f && cycle < 3.1f) {
                    float k = MathF.Sin((cycle - 1.1f) / 2f * MathHelper.Pi);
                    wantArmL = wantArmR = 3;
                    wantCastL = wantCastR = k;
                    wantHalo = 0.45f + 0.42f * k;
                    wantWing = -0.52f * k;
                    if (!castBurstDone && cycle > 2.05f) {
                        castBurstDone = true;
                        haloPulse = 0.85f;
                        CastBurst();
                    }
                }
            }
            else if (cycle < SpinEnd) {
                //冲刺蓄势:收翼、叠手、三维金影环绕
                float k = (cycle - CastEnd) / (SpinEnd - CastEnd);
                Vector2 prep = new(-dashDir * 135f, 10f + MathF.Sin(Time * 4f) * 6f);
                pos += (prep - pos) * MathHelper.Clamp(0.11f * frames, 0f, 1f);
                wantWing = 0.68f * CEBossLogSkin.Ease(k);
                wantArmL = wantArmR = 1;
                wantHalo = 0.55f + 0.45f * k;
                wantSpin = CEBossLogSkin.Ease(k);
                spinClock += frames;
                if (Main.rand.NextBool(2)) {
                    Vector2 from = pos + Main.rand.NextVector2CircularEdge(115f, 115f);
                    motes.Spawn(from, (pos - from) * 0.065f, new Vector2(2.2f, 2.2f), SunVfx.Gold, 0.35f, drag: 0.96f, additive: true);
                }
            }
            else if (cycle < DashEnd) {
                //炽翼横掠
                float k = (cycle - SpinEnd) / (DashEnd - SpinEnd);
                float ease = CEBossLogSkin.Ease(k);
                Vector2 start = new(-dashDir * 135f, 10f);
                Vector2 end = new(dashDir * 135f, -6f);
                pos = Vector2.Lerp(start, end, ease) + new Vector2(0f, -MathF.Sin(k * MathHelper.Pi) * 24f);
                wantWing = 0.45f;
                wantHalo = 1f;
                wantBodyGlow = 0.45f * MathF.Sin(k * MathHelper.Pi);
                wantArmL = dashDir >= 0f ? 5 : 6;
                wantArmR = dashDir >= 0f ? 6 : 5;
                wantSpin = 1f - k;
                spinClock += frames;
                dashAfterimage = MathF.Max(dashAfterimage, MathF.Sin(k * MathHelper.Pi));
                if (Main.rand.NextBool(2)) {
                    motes.Spawn(pos + Main.rand.NextVector2Circular(36f, 44f),
                        new Vector2(-dashDir * Main.rand.NextFloat(1.5f, 3.8f), Main.rand.NextFloat(-0.8f, 0.8f)),
                        new Vector2(3.5f, 1.8f), Color.Lerp(SunVfx.Ember, SunVfx.Core, Main.rand.NextFloat()),
                        Main.rand.NextFloat(0.35f, 0.7f), drag: 0.94f, additive: true);
                }
            }
            else if (cycle < AscendEnd) {
                //三阶段升华:回中上浮、高举双臂、日轮绽放、金光遮蔽与金色冲击波
                float k = (cycle - DashEnd) / (AscendEnd - DashEnd);
                Vector2 hover = new(0f, -12f + MathF.Sin(Time * 2.2f) * 8f);
                pos += (hover - pos) * MathHelper.Clamp(0.08f * frames, 0f, 1f);
                float env = k < 0.25f ? CEBossLogSkin.Ease(k / 0.25f) : k > 0.8f ? 1f - CEBossLogSkin.Ease((k - 0.8f) / 0.2f) : 1f;
                wantWing = -0.95f * env;
                wantHalo = 0.6f + 0.4f * env;
                wantBodyGlow = 0.65f * env;
                wantShroud = 0.68f * env;
                wantAscend = env;
                wantArmL = wantArmR = env > 0.35f ? 4 : 0;
                wantCastL = wantCastR = env;
                if (!shockBurstDone && k > 0.26f) {
                    shockBurstDone = true;
                    shockwave = 0.01f;
                    haloPulse = 1f;
                    AscendBurst();
                }
            }
            else {
                //收势归静
                Vector2 target = new(MathF.Sin(Time * 0.65f) * 56f, 16f + MathF.Sin(Time * 1.3f) * 14f);
                pos += (target - pos) * MathHelper.Clamp(0.05f * frames, 0f, 1f);
                spinClock = 0f;
            }

            Vector2 vel = pos - prevPos;
            float wantRot = MathHelper.Clamp(vel.X / MathF.Max(frames, 0.001f) * 0.025f, -0.22f, 0.22f);
            rot = MathHelper.Lerp(rot, wantRot, MathHelper.Clamp(0.14f * frames, 0f, 1f));
            wingPhase += (0.085f + MathF.Abs(wantWing) * 0.03f) * frames;
            wingPose = MathHelper.Lerp(wingPose, wantWing, MathHelper.Clamp(0.14f * frames, 0f, 1f));
            haloGlow = MathHelper.Lerp(haloGlow, wantHalo, MathHelper.Clamp(0.12f * frames, 0f, 1f));
            bodyGlow = MathHelper.Lerp(bodyGlow, wantBodyGlow, MathHelper.Clamp(0.14f * frames, 0f, 1f));
            shroud = MathHelper.Lerp(shroud, wantShroud, MathHelper.Clamp(0.1f * frames, 0f, 1f));
            castLeft = MathHelper.Lerp(castLeft, wantCastL, MathHelper.Clamp(0.18f * frames, 0f, 1f));
            castRight = MathHelper.Lerp(castRight, wantCastR, MathHelper.Clamp(0.18f * frames, 0f, 1f));
            dashSpin = MathHelper.Lerp(dashSpin, wantSpin, MathHelper.Clamp(0.16f * frames, 0f, 1f));
            ascendBlend = MathHelper.Lerp(ascendBlend, wantAscend, MathHelper.Clamp(0.08f * frames, 0f, 1f));
            armLeft = wantArmL;
            armRight = wantArmR;

            haloPulse = MathF.Max(0f, haloPulse - dt * 1.4f);
            dashAfterimage = MathF.Max(0f, dashAfterimage - dt * 1.8f);
            if (shockwave > 0f) {
                shockwave += dt * 1.05f;
                if (shockwave >= 1f) {
                    shockwave = 0f;
                }
            }

            for (int i = TrailLength - 1; i >= 1; i--) {
                oldPos[i] = oldPos[i - 1];
                oldRot[i] = oldRot[i - 1];
            }
            oldPos[0] = pos;
            oldRot[0] = rot;

            //自下缓升的日焰火星
            emberTimer += dt;
            if (emberTimer > 0.1f) {
                emberTimer = 0f;
                Vector2 half = SceneHalfSize;
                motes.Spawn(new Vector2(Main.rand.NextFloat(-half.X, half.X), half.Y + 8f),
                    new Vector2(Main.rand.NextFloat(-0.35f, 0.35f), -Main.rand.NextFloat(0.6f, 1.5f)),
                    new Vector2(Main.rand.NextFloat(1.6f, 3f), Main.rand.NextFloat(1.6f, 3f)),
                    Color.Lerp(SunVfx.Ember, SunVfx.Gold, Main.rand.NextFloat()),
                    Main.rand.NextFloat(2.8f, 5f), drag: 1f, additive: true);
            }
            motes.Update(frames);
        }

        private void CastBurst() {
            for (int side = -1; side <= 1; side += 2) {
                Vector2 hand = HandPos(pos, rot, side, armLeft);
                for (int i = 0; i < 10; i++) {
                    float ang = (side > 0 ? 0f : MathHelper.Pi) + Main.rand.NextFloat(-0.9f, 0.9f);
                    Vector2 vel = ang.ToRotationVector2() * Main.rand.NextFloat(1.8f, 4.2f);
                    motes.Spawn(hand, vel, new Vector2(3.5f, 1.6f), Color.Lerp(SunVfx.Gold, SunVfx.Core, Main.rand.NextFloat()),
                        Main.rand.NextFloat(0.45f, 0.9f), drag: 0.95f, rot: ang, additive: true);
                }
            }
        }

        private void AscendBurst() {
            for (int i = 0; i < 28; i++) {
                float ang = MathHelper.TwoPi * i / 28f + Main.rand.NextFloat(-0.06f, 0.06f);
                Vector2 dir = ang.ToRotationVector2();
                Color c = i % 3 == 0 ? SunVfx.Core : i % 2 == 0 ? SunVfx.Gold : SunVfx.Ember;
                motes.Spawn(pos + dir * 24f, dir * Main.rand.NextFloat(2.2f, 5.4f),
                    new Vector2(4.2f, 1.8f), c, Main.rand.NextFloat(0.55f, 1.05f), drag: 0.945f, rot: ang, additive: true);
            }
        }

        private static Vector2 HandPos(Vector2 center, float rotation, int side, int armFrame) {
            Vector2 off = armFrame == 4 ? SunDirector.HandRaisedOffset : SunDirector.HandCastOffset;
            return center + new Vector2(side * off.X, off.Y).RotatedBy(rotation) * BodyScale;
        }

        //绘制

        public override void Draw(SpriteBatch sb, in CEPortraitFrame frame) {
            DrawSky(sb, in frame);

            float swing = (wingPose > 0f ? wingPose * 0.75f : wingPose * 0.24f) + 0.05f * MathF.Sin(wingPhase);
            if (!frame.Masked) {
                if (shroud > 0.01f) {
                    DrawShroudBack(sb, pos, shroud);
                }
                if (shockwave > 0.001f) {
                    DrawShockwave(sb, pos, shockwave);
                }
                DrawHalo(sb, pos + SunGoddess.HaloOffset.RotatedBy(rot) * BodyScale, haloGlow, haloPulse);
                if (dashSpin > 0.01f) {
                    DrawSpinCopies(sb, pos, rot, swing);
                }
                if (dashAfterimage > 0.02f) {
                    for (int i = TrailLength - 1; i >= 1; i--) {
                        float fade = 1f - i / (float)TrailLength;
                        DrawFigure(sb, oldPos[i], oldRot[i], SunVfx.Ember with { A = 0 } * (0.45f * fade * dashAfterimage), swing, armLeft, armRight, BodyScale);
                    }
                }
                //翼后火光垫底
                DrawWings(sb, pos, rot, SunVfx.Ember with { A = 0 } * (0.24f + 0.42f * haloGlow), swing, BodyScale * 1.05f);
            }

            Color skin = frame.Masked ? Color.Black : Color.White * (1f - 0.35f * shroud);
            DrawFigure(sb, pos, rot, skin, swing, armLeft, armRight, BodyScale);

            if (!frame.Masked) {
                if (bodyGlow > 0.01f) {
                    DrawFigure(sb, pos, rot, SunVfx.Gold with { A = 0 } * (0.65f * bodyGlow), swing, armLeft, armRight, BodyScale);
                    CEPortraitDraw.Glow(sb, pos, 210f * BodyScale, SunVfx.Ember * (0.42f * bodyGlow));
                }
                if (castLeft > 0.02f) {
                    DrawSigil(sb, HandPos(pos, rot, -1, armLeft), castLeft, Time);
                }
                if (castRight > 0.02f) {
                    DrawSigil(sb, HandPos(pos, rot, 1, armRight), castRight, Time + 1.7f);
                }
                if (shroud > 0.01f) {
                    float breathe = 1f + 0.06f * MathF.Sin(Time * 3.1f);
                    CEPortraitDraw.Glow(sb, pos, 165f * BodyScale * breathe, SunVfx.Core * (0.42f * shroud));
                }
            }
            motes.Draw(sb, in frame);
        }

        private void DrawSky(SpriteBatch sb, in CEPortraitFrame frame) {
            Vector2 half = frame.SceneHalf;
            Color horizon = Color.Lerp(SunVfx.SkyHorizon, SunVfx.SkyHorizonLate, ascendBlend);
            CEPortraitDraw.VerticalGradient(sb, -half.X, half.X, -half.Y, half.Y,
                frame.Dim(SunVfx.SkyTop), frame.Dim(horizon), 24);
            if (frame.Masked) {
                return;
            }

            //地平余晖
            CEPortraitDraw.Glow(sb, new Vector2(0f, half.Y * 0.95f), new Vector2(half.X * 2.8f, half.Y * 1.25f), SunVfx.Ember * (0.34f + 0.16f * ascendBlend));

            //天顶烈日(复用 Corona / BrightFlash / BloomRing 黑底加色)
            Vector2 sun = new(0f, -half.Y * 0.56f);
            float r = 46f * (1f + 0.25f * ascendBlend + 0.08f * haloPulse);
            Color hot = Color.Lerp(SunVfx.Gold, SunVfx.Ember, 0.4f * ascendBlend);
            CEPortraitDraw.Glow(sb, sun, r * 9.5f, SunVfx.Ember * 0.34f);

            Texture2D corona = GodDraw.Corona;
            if (corona != null) {
                sb.Draw(corona, sun, null, SunVfx.Ember with { A = 0 } * 0.48f, Time * 0.08f, corona.Size() * 0.5f, r * 4.8f / corona.Width, SpriteEffects.None, 0f);
                sb.Draw(corona, sun, null, hot with { A = 0 } * 0.38f, -Time * 0.06f, corona.Size() * 0.5f, r * 3.8f / corona.Width, SpriteEffects.None, 0f);
            }
            Texture2D flash = GodDraw.Flash;
            if (flash != null) {
                sb.Draw(flash, sun, null, SunVfx.Gold with { A = 0 } * (0.24f + 0.38f * haloPulse), Time * 0.04f, flash.Size() * 0.5f, r * 6f / flash.Width, SpriteEffects.None, 0f);
            }
            CEPortraitDraw.Glow(sb, sun, r * 2.5f, SunVfx.Core * 0.72f);
            Texture2D ring = CEExtraAssets.BloomRing;
            if (ring != null) {
                sb.Draw(ring, sun, null, SunVfx.Gold with { A = 0 } * 0.42f, 0f, ring.Size() * 0.5f, r * 2.6f / (ring.Width * GodDraw.BloomRingVisible), SpriteEffects.None, 0f);
            }

            //柔和晨曦锥光(GlowCone 尖端在左,旋转指向下方扇开)
            Texture2D cone = CEExtraAssets.GlowCone;
            if (cone != null) {
                for (int i = 0; i < 6; i++) {
                    float ang = MathHelper.ToRadians(62f + i * 11f + MathF.Sin(Time * 0.4f + i) * 2.2f);
                    float a = (0.07f + 0.055f * ascendBlend) * (0.7f + 0.3f * MathF.Sin(Time * 1.1f + i * 1.7f));
                    Vector2 sc = new(1.1f + i % 2 * 0.25f, 0.14f + i % 3 * 0.04f);
                    sb.Draw(cone, sun, null, SunVfx.Gold with { A = 0 } * a, ang, new Vector2(0f, cone.Height * 0.5f), sc, SpriteEffects.None, 0f);
                }
            }
        }

        private void DrawHalo(SpriteBatch sb, Vector2 haloCenter, float glow, float pulse) {
            float size = (1f + 0.16f * ascendBlend + 0.1f * pulse) * BodyScale;
            float radius = HaloBaseRadius * size;

            CEPortraitDraw.Glow(sb, haloCenter, radius * 4.4f, SunVfx.Ember * (0.36f * glow));
            Texture2D corona = GodDraw.Corona;
            if (corona != null) {
                sb.Draw(corona, haloCenter, null, SunVfx.Ember with { A = 0 } * (0.5f * glow), Time * 0.3f, corona.Size() * 0.5f, 0.58f * size, SpriteEffects.None, 0f);
                sb.Draw(corona, haloCenter, null, SunVfx.Gold with { A = 0 } * (0.36f * glow), -Time * 0.2f, corona.Size() * 0.5f, 0.46f * size, SpriteEffects.None, 0f);
            }
            Texture2D ring = CEExtraAssets.BloomRing;
            if (ring != null) {
                float ringS = radius * 2f / (ring.Width * GodDraw.BloomRingVisible);
                sb.Draw(ring, haloCenter, null, SunVfx.Gold with { A = 0 } * (0.35f + 0.6f * glow), 0f, ring.Size() * 0.5f, ringS, SpriteEffects.None, 0f);
                sb.Draw(ring, haloCenter, null, SunVfx.Ember with { A = 0 } * (0.45f * glow), 0f, ring.Size() * 0.5f, ringS * 1.22f, SpriteEffects.None, 0f);
            }

            int spokes = ascendBlend > 0.35f ? 12 : 8;
            float from = radius + 6f * BodyScale;
            for (int i = 0; i < spokes; i++) {
                bool major = i % 2 == 0;
                Vector2 dir = (Time * 0.22f + MathHelper.TwoPi * i / spokes).ToRotationVector2();
                float len = (major ? 56f : 32f) * size * (0.55f + 0.45f * glow) * (1f + 0.45f * pulse);
                CEPortraitDraw.Line(sb, haloCenter + dir * from, haloCenter + dir * (from + len),
                    major ? 4.2f : 2.6f, SunVfx.Gold with { A = 0 } * (0.28f + 0.6f * glow));
                CEPortraitDraw.Line(sb, haloCenter + dir * from, haloCenter + dir * (from + len * 0.72f),
                    major ? 1.8f : 1.1f, SunVfx.Core with { A = 0 } * (0.35f + 0.55f * glow));
            }
            if (pulse > 0.01f) {
                Texture2D flash = GodDraw.Flash;
                if (flash != null) {
                    sb.Draw(flash, haloCenter, null, SunVfx.Core with { A = 0 } * (0.85f * pulse), Time, flash.Size() * 0.5f, (0.45f + 0.6f * pulse) * size, SpriteEffects.None, 0f);
                }
            }
        }

        private void DrawShroudBack(SpriteBatch sb, Vector2 center, float veil) {
            CEPortraitDraw.Glow(sb, center, 340f * BodyScale, SunVfx.Ember * (0.38f * veil));
            CEPortraitDraw.Glow(sb, center, 210f * BodyScale, SunVfx.Gold * (0.34f * veil));
            CEPortraitDraw.Ellipse(sb, center, new Vector2(150f + 8f * MathF.Sin(Time * 2.2f), 150f + 8f * MathF.Sin(Time * 2.2f)) * BodyScale,
                0f, SunVfx.Gold with { A = 0 } * (0.42f * veil), 3f, 56, Time * 1.4f, SunVfx.Core with { A = 0 } * (0.7f * veil));
            for (int i = 0; i < 10; i++) {
                float ang = Time * 0.16f + MathHelper.TwoPi * i / 10f;
                float len = (175f + 42f * MathF.Sin(Time * 2.3f + i * 1.7f)) * BodyScale;
                Vector2 dir = ang.ToRotationVector2();
                CEPortraitDraw.Line(sb, center + dir * (48f * BodyScale), center + dir * len,
                    i % 2 == 0 ? 6f : 3.5f, SunVfx.Gold with { A = 0 } * (0.28f * veil));
            }
        }

        private void DrawSpinCopies(SpriteBatch sb, Vector2 center, float rotation, float swing) {
            float clockTurn = spinClock / 180f * MathHelper.TwoPi;
            for (int i = -2; i <= 2; i++) {
                if (i == 0) {
                    continue;
                }
                Matrix m = Matrix.CreateRotationX((Time - 0.3f + i * 0.14f) * 0.65f * MathHelper.TwoPi)
                    * Matrix.CreateRotationY((Time - 0.8f + i * 0.34f) * 0.65f * MathHelper.TwoPi)
                    * Matrix.CreateRotationZ((Time + i * 0.5f) * 0.12f * MathHelper.TwoPi);
                Vector3 v = Vector3.Transform(Vector3.Forward, m);
                float radius = (74f + Utils.GetLerpValue(-1f, 1f, v.Z, true) * 44f) * BodyScale;
                Vector2 offset = (new Vector2(v.X, v.Y) * radius * dashSpin).RotatedBy(clockTurn);
                Color c = Color.Lerp(SunVfx.Gold, SunVfx.Ember, (i + 3f) / 6f) with { A = 0 } * (0.55f * dashSpin);
                DrawFigure(sb, center + offset, rotation, c, swing, armLeft, armRight, BodyScale * 0.92f);
            }
        }

        private static void DrawShockwave(SpriteBatch sb, Vector2 center, float p) {
            float r = (36f + 260f * GodDraw.EaseOut(p)) * BodyScale;
            float fade = 1f - p;
            CEPortraitDraw.Ellipse(sb, center, new Vector2(r, r), 0f, SunVfx.Gold with { A = 0 } * (0.85f * fade), 9f * fade + 1.5f, 56);
            CEPortraitDraw.Ellipse(sb, center, new Vector2(r, r), 0f, SunVfx.Core with { A = 0 } * fade, 3f * fade + 0.8f, 56);
        }

        private static void DrawSigil(SpriteBatch sb, Vector2 pos, float strength, float t) {
            CEPortraitDraw.Glow(sb, pos, 54f * BodyScale, SunVfx.Ember * (0.55f * strength));
            Texture2D ring = CEExtraAssets.BloomRing;
            if (ring != null) {
                float r = (12f + 2.5f * MathF.Sin(t * 6f)) * BodyScale;
                sb.Draw(ring, pos, null, SunVfx.Gold with { A = 0 } * (0.8f * strength), 0f, ring.Size() * 0.5f,
                    r * 2f / (ring.Width * GodDraw.BloomRingVisible), SpriteEffects.None, 0f);
            }
            Texture2D star = CEExtraAssets.StarTexture;
            if (star != null) {
                sb.Draw(star, pos, null, SunVfx.Core with { A = 0 } * strength, t * 1.9f, star.Size() * 0.5f, 0.14f * BodyScale * strength, SpriteEffects.None, 0f);
                sb.Draw(star, pos, null, SunVfx.Gold with { A = 0 } * (0.75f * strength), -t * 1.3f + 0.6f, star.Size() * 0.5f, 0.1f * BodyScale * strength, SpriteEffects.None, 0f);
            }
        }

        private static void DrawWings(SpriteBatch sb, Vector2 center, float rotation, Color color, float swing, float scale) {
            Texture2D wing = WingTex?.Value;
            if (wing == null) {
                return;
            }
            Vector2 root = SunDirector.WingOffset + SunDirector.WingPivot - wing.Size() * 0.5f;
            Vector2 rootRight = new(-root.X, root.Y);
            Vector2 originRight = new(wing.Width - SunDirector.WingPivot.X, SunDirector.WingPivot.Y);
            sb.Draw(wing, center + root.RotatedBy(rotation) * scale, null, color, rotation - swing, SunDirector.WingPivot, scale, SpriteEffects.None, 0f);
            sb.Draw(wing, center + rootRight.RotatedBy(rotation) * scale, null, color, rotation + swing, originRight, scale, SpriteEffects.FlipHorizontally, 0f);
        }

        private static void DrawFigure(SpriteBatch sb, Vector2 center, float rotation, Color color, float swing, int leftFrame, int rightFrame, float scale) {
            DrawWings(sb, center, rotation, color, swing, scale);
            Texture2D body = BodyTex?.Value;
            if (body != null) {
                sb.Draw(body, center, null, color, rotation, body.Size() * 0.5f, scale, SpriteEffects.None, 0f);
            }
            if (leftFrame == 5) {
                DrawArm(sb, center, rotation, color, rightFrame, true, scale);
                DrawArm(sb, center, rotation, color, leftFrame, false, scale);
            }
            else {
                DrawArm(sb, center, rotation, color, leftFrame, false, scale);
                DrawArm(sb, center, rotation, color, rightFrame, true, scale);
            }
        }

        private static void DrawArm(SpriteBatch sb, Vector2 center, float rotation, Color color, int frame, bool right, float scale) {
            Texture2D arm = ArmTex?.Value;
            if (arm == null) {
                return;
            }
            Rectangle source = arm.Frame(1, SunDirector.ArmFrames, 0, Math.Clamp(frame, 0, SunDirector.ArmFrames - 1));
            Vector2 offset = new(right ? -SunDirector.ArmOffset.X : SunDirector.ArmOffset.X, SunDirector.ArmOffset.Y);
            sb.Draw(arm, center + offset.RotatedBy(rotation) * scale, source, color, rotation, source.Size() * 0.5f, scale,
                right ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        }
    }
}
