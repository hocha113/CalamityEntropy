using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Core.Integrations.BossLog;
using InnoVault;
using InnoVault.Rigs2D.Runtime;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage
{
    /// <summary>
    /// 星月贤者图鉴舞台:复用 StarmoonSage.rig.json 骨架、SageEclipse 月全食着色器与姿态快照残影;
    /// 星穹巡游(新月轮 + 尾带)→ 星遁瞬移(定点星环 + 展翼爆闪)→ 满月星印冲刺(残影 + 蓝银星辉)
    /// </summary>
    internal sealed class StarmoonSagePortraitActor : CEBossPortraitActor
    {
        public static StarmoonSagePortraitActor Instance => instance ??= new StarmoonSagePortraitActor();
        private static StarmoonSagePortraitActor instance;

        [VaultLoaden("CalamityEntropy/Content/NPCs/SunMoonGods/Sage/Fx/SageFogNoise")]
        internal static Asset<Texture2D> FogNoise = null;

        private static Asset<Effect> eclipseFx;
        private static BlendState pureAdditive;

        private const float RigScale = 0.66f;
        private const float CrestBaseRadius = 128f;
        private const float CycleLength = 12.4f;
        private const float BlinkPrepAt = 4.2f;
        private const float BlinkJumpAt = 5.05f;
        private const float BlinkEndAt = 6.2f;
        private const float VolleyEndAt = 10.0f;
        private const int GhostLifeTicks = 14;

        private Rig2DInstance rig;
        private readonly int[] wingBones = new int[4];
        private int ringBone = -1;
        private readonly Rig2DPoseTrail poseTrail = new(5, 1) { MinInterval = 2 };

        private readonly CEPortraitMotes motes = new();
        private Vector2 pos;
        private Vector2 prevPos;
        private float heading;
        private float pathTime;
        private float wingPhase;
        private float wingSpread;
        private float alpha;
        private float bodyGlow;
        private float crestGlow;
        private float crestPulse;
        private float crestFull;   //0 新月..1 满月整环
        private float castGlow;
        private float eclipseFlash;
        private float mistBlend;
        private float ghostClock;

        private float cycle;
        private bool blinkExecuted;
        private bool volleyBurstDone;
        private float blinkMarker;
        private Vector2 blinkDest;
        private float dustTimer;
        private float wingSparkTimer;

        public override Vector2 SceneHalfSize => new(300f, 250f);

        public override CEBossLogTheme Theme => StarmoonSageLogTheme.Instance;

        private static BlendState PureAdditive => pureAdditive ??= new BlendState {
            ColorSourceBlend = Blend.One,
            ColorDestinationBlend = Blend.One,
            AlphaSourceBlend = Blend.One,
            AlphaDestinationBlend = Blend.One,
        };

        private static Effect EclipseEffect => Main.dedServ ? null
            : (eclipseFx ??= ModContent.Request<Effect>("CalamityEntropy/Assets/Effects/SageEclipse", AssetRequestMode.ImmediateLoad)).Value;

        private static Color Overlay(Color color, float intensity) {
            intensity = MathHelper.Clamp(intensity, 0f, 1f);
            return new Color((int)(color.R * intensity), (int)(color.G * intensity), (int)(color.B * intensity), 0);
        }

        private StarmoonSagePortraitActor() { }

        private void EnsureRig() {
            if (rig != null || CERigAssets.StarmoonSage == null || !CERigAssets.StarmoonSage.IsValid) {
                return;
            }
            rig = CERigAssets.StarmoonSage.CreateInstance(2610);
            rig.DebugVisible = false;
            rig.Scale = RigScale;
            string[] names = ["wingLowL", "wingLowR", "wingUpL", "wingUpR"];
            for (int i = 0; i < names.Length; i++) {
                wingBones[i] = rig.Bone(names[i]);
            }
            ringBone = rig.Bone("tail6");
        }

        private static Vector2 Path(float t) => new(MathF.Sin(t * 0.52f) * 165f, MathF.Sin(t * 1.04f) * 66f + 12f);

        protected override void Reset() {
            EnsureRig();
            motes.Clear();
            poseTrail.Clear();
            pathTime = 0.5f;
            pos = Path(pathTime);
            prevPos = pos;
            heading = (Path(pathTime + 0.03f) - pos).ToRotation();
            wingPhase = 0f;
            wingSpread = 0.1f;
            alpha = 1f;
            bodyGlow = 0f;
            crestGlow = 0.5f;
            crestPulse = 0f;
            crestFull = 0f;
            castGlow = 0f;
            eclipseFlash = 0f;
            mistBlend = 0f;
            ghostClock = 0f;
            cycle = 0f;
            blinkExecuted = volleyBurstDone = false;
            blinkMarker = 0f;
            dustTimer = wingSparkTimer = 0f;
            if (rig != null) {
                rig.SetRoot(pos, heading);
                ApplyWings();
                rig.Snap();
            }
        }

        protected override void Update(float dt) {
            float frames = dt * 60f;
            prevPos = pos;
            cycle += dt;
            if (cycle >= CycleLength) {
                cycle -= CycleLength;
                blinkExecuted = false;
                volleyBurstDone = false;
            }

            float wantSpread = 0.1f;
            float wantAlpha = 1f;
            float wantBodyGlow = 0f;
            float wantCrest = 0.5f;
            float wantFull = 0f;
            float wantCast = 0f;
            float wantMist = 0f;
            float captureRate = 0f;

            if (cycle < BlinkPrepAt) {
                //新月巡游
                pathTime += dt;
                Vector2 want = Path(pathTime);
                pos += (want - pos) * MathHelper.Clamp(0.08f * frames, 0f, 1f);
                blinkMarker = MathF.Max(0f, blinkMarker - dt * 3f);
            }
            else if (cycle < BlinkJumpAt) {
                //星遁起手:收翼蓄光并显露落点星环
                float k = (cycle - BlinkPrepAt) / (BlinkJumpAt - BlinkPrepAt);
                if (cycle - dt < BlinkPrepAt) {
                    float targetX = pos.X >= 0f ? -155f : 155f;
                    blinkDest = new Vector2(targetX, Main.rand.NextFloat(-58f, 46f));
                }
                blinkMarker = CEBossLogSkin.Ease(k);
                wantSpread = -0.85f * k;
                wantBodyGlow = 0.75f * k;
                wantAlpha = k > 0.65f ? 1f - CEBossLogSkin.Ease((k - 0.65f) / 0.35f) : 1f;
                wantCrest = 0.5f + 0.45f * k;
                if (Main.rand.NextBool(2)) {
                    Vector2 from = pos + Main.rand.NextVector2CircularEdge(96f, 96f);
                    motes.Spawn(from, (pos - from) * 0.07f, new Vector2(2f, 2f), SageVfx.StarBlue, 0.35f, drag: 0.96f, additive: true);
                }
            }
            else if (cycle < BlinkEndAt) {
                if (!blinkExecuted) {
                    ExecuteBlink();
                }
                //瞬移现身并朝场心滑出
                float k = (cycle - BlinkJumpAt) / (BlinkEndAt - BlinkJumpAt);
                pos += heading.ToRotationVector2() * MathHelper.Lerp(6.2f, 1.8f, k) * frames;
                wantAlpha = CEBossLogSkin.Ease(MathHelper.Clamp(k / 0.32f, 0f, 1f));
                wantSpread = MathHelper.Lerp(1f, 0.35f, k);
                wantBodyGlow = (1f - k) * 0.8f;
                wantCrest = 0.85f;
                wantFull = CEBossLogSkin.Ease(k);
                blinkMarker = MathF.Max(0f, 1f - k * 2.2f);
                captureRate = k > 0.15f ? 0.75f : 0f;
            }
            else if (cycle < VolleyEndAt) {
                //满月星印连射与星穹掠影
                float k = (cycle - BlinkEndAt) / (VolleyEndAt - BlinkEndAt);
                float dashBoost = k > 0.52f && k < 0.78f ? 2.5f * MathF.Sin((k - 0.52f) / 0.26f * MathHelper.Pi) : 0f;
                pathTime += dt * (0.75f + dashBoost);
                Vector2 want = Path(pathTime);
                pos += (want - pos) * MathHelper.Clamp((0.06f + 0.08f * dashBoost) * frames, 0f, 1f);
                wantFull = 1f;
                wantCrest = 0.85f;
                wantMist = k > 0.5f ? CEBossLogSkin.Ease((k - 0.5f) / 0.5f) * 0.5f : 0f;
                if (k < 0.5f) {
                    float castK = MathF.Sin(k / 0.5f * MathHelper.Pi);
                    wantCast = castK;
                    wantSpread = 0.45f * castK;
                    if (!volleyBurstDone && k > 0.22f) {
                        volleyBurstDone = true;
                        VolleyBurst();
                    }
                }
                else {
                    wantSpread = dashBoost > 0.2f ? -0.55f : 0.25f;
                    wantBodyGlow = 0.32f * MathF.Min(1f, dashBoost);
                    captureRate = MathHelper.Clamp(dashBoost * 0.5f, 0f, 1f);
                }
            }
            else {
                //月雾淡散回巡游
                float k = (cycle - VolleyEndAt) / (CycleLength - VolleyEndAt);
                pathTime += dt;
                Vector2 want = Path(pathTime);
                pos += (want - pos) * MathHelper.Clamp(0.06f * frames, 0f, 1f);
                wantFull = 1f - CEBossLogSkin.Ease(k);
                wantMist = (1f - k) * 0.45f;
            }

            Vector2 vel = pos - prevPos;
            if ((cycle >= BlinkEndAt || cycle < BlinkPrepAt) && vel.LengthSquared() > 0.0005f) {
                heading = heading.AngleLerp(vel.ToRotation(), MathHelper.Clamp(0.12f * frames, 0f, 1f));
            }

            alpha = MathHelper.Lerp(alpha, wantAlpha, MathHelper.Clamp(0.22f * frames, 0f, 1f));
            wingSpread = MathHelper.Lerp(wingSpread, wantSpread, MathHelper.Clamp(0.14f * frames, 0f, 1f));
            bodyGlow = MathHelper.Lerp(bodyGlow, wantBodyGlow, MathHelper.Clamp(0.16f * frames, 0f, 1f));
            crestGlow = MathHelper.Lerp(crestGlow, wantCrest, MathHelper.Clamp(0.12f * frames, 0f, 1f));
            crestFull = MathHelper.Lerp(crestFull, wantFull, MathHelper.Clamp(0.1f * frames, 0f, 1f));
            castGlow = MathHelper.Lerp(castGlow, wantCast, MathHelper.Clamp(0.18f * frames, 0f, 1f));
            mistBlend = MathHelper.Lerp(mistBlend, wantMist, MathHelper.Clamp(0.06f * frames, 0f, 1f));
            crestPulse = MathF.Max(0f, crestPulse - dt * 1.4f);
            eclipseFlash = MathF.Max(0f, eclipseFlash - dt * 1.5f);

            float speed = frames > 0.001f ? vel.Length() / frames : 0f;
            wingPhase += (0.09f + speed * 0.012f) * frames;

            if (rig != null) {
                rig.SetRoot(pos, heading);
                ApplyWings();
                rig.Step(frames);
                ghostClock += frames;
                if (rig.Built) {
                    Rig2DPoseTrail.Snapshot snap = poseTrail.Capture(rig, captureRate);
                    if (snap != null && snap.Extra.Length > 0) {
                        snap.Extra[0] = ghostClock;
                    }
                }
            }

            //翼梢星屑
            wingSparkTimer += dt;
            if (wingSparkTimer > 0.14f && alpha > 0.4f) {
                wingSparkTimer = 0f;
                Vector2 sideVec = (heading + MathHelper.PiOver2).ToRotationVector2();
                float sign = Main.rand.NextBool() ? 1f : -1f;
                Vector2 tip = pos + sideVec * sign * 82f * RigScale - heading.ToRotationVector2() * 18f * RigScale;
                motes.Spawn(tip + Main.rand.NextVector2Circular(8f, 8f), sideVec * sign * Main.rand.NextFloat(0.25f, 0.8f) - vel * 0.15f,
                    new Vector2(2f, 2f), Color.Lerp(SageVfx.StarBlue, SageVfx.StarViolet, Main.rand.NextFloat()),
                    Main.rand.NextFloat(0.55f, 1.15f), drag: 0.96f, additive: true);
            }
            //夜空微尘
            dustTimer += dt;
            if (dustTimer > 0.18f) {
                dustTimer = 0f;
                Vector2 half = SceneHalfSize;
                motes.Spawn(new Vector2(Main.rand.NextFloat(-half.X, half.X), half.Y + 6f),
                    new Vector2(Main.rand.NextFloat(-0.2f, 0.2f), -Main.rand.NextFloat(0.35f, 0.8f)),
                    new Vector2(Main.rand.NextFloat(1.3f, 2.4f), Main.rand.NextFloat(1.3f, 2.4f)),
                    Color.Lerp(SageVfx.StarBlue, SageVfx.StarWhite, Main.rand.NextFloat(0.6f)) * 0.8f,
                    Main.rand.NextFloat(3.2f, 5.5f), drag: 1f, additive: true);
            }
            motes.Update(frames);
        }

        private void ApplyWings() {
            float flap = MathF.Sin(wingPhase);
            float lag = MathF.Sin(wingPhase - 0.9f);
            float up = (wingSpread >= 0f ? -0.28f * wingSpread : -0.6f * wingSpread) + 0.1f * flap;
            float low = (wingSpread >= 0f ? -0.2f * wingSpread : -0.45f * wingSpread) + 0.14f * lag;
            rig.SetBoneLocalRotation(wingBones[0], -low);
            rig.SetBoneLocalRotation(wingBones[1], low);
            rig.SetBoneLocalRotation(wingBones[2], -up);
            rig.SetBoneLocalRotation(wingBones[3], up);
        }

        private void ExecuteBlink() {
            blinkExecuted = true;
            StarBurst(pos, 14);
            pos = blinkDest;
            prevPos = pos;
            heading = (-pos).SafeNormalize(Vector2.UnitX).ToRotation();
            alpha = 0.08f;
            crestPulse = 0.95f;
            eclipseFlash = 0.85f;
            if (rig != null) {
                rig.SetRoot(pos, heading);
                rig.Snap();
            }
            poseTrail.Clear();
            StarBurst(pos, 22);
        }

        private void StarBurst(Vector2 at, int count) {
            for (int i = 0; i < count; i++) {
                float ang = MathHelper.TwoPi * i / count + Main.rand.NextFloat(-0.1f, 0.1f);
                Vector2 dir = ang.ToRotationVector2();
                Color c = i % 3 == 0 ? SageVfx.StarWhite : i % 2 == 0 ? SageVfx.StarBlue : SageVfx.StarViolet;
                motes.Spawn(at + dir * 10f, dir * Main.rand.NextFloat(1.8f, 4.8f),
                    new Vector2(3.6f, 1.5f), c, Main.rand.NextFloat(0.45f, 0.95f), drag: 0.94f, rot: ang, additive: true);
            }
        }

        private void VolleyBurst() {
            Vector2 muzzle = pos + heading.ToRotationVector2() * (SageDirector.MuzzleDistance * RigScale);
            crestPulse = 0.65f;
            for (int i = -3; i <= 3; i++) {
                float ang = heading + i * 0.22f;
                Vector2 dir = ang.ToRotationVector2();
                Color c = i % 2 == 0 ? SageVfx.RuneCore : SageVfx.RuneLight;
                motes.Spawn(muzzle, dir * Main.rand.NextFloat(4.2f, 6.2f),
                    new Vector2(6f, 2f), c, Main.rand.NextFloat(0.55f, 0.95f), drag: 0.97f, rot: ang, additive: true);
            }
        }

        //绘制

        public override void Draw(SpriteBatch sb, in CEPortraitFrame frame) {
            DrawSky(sb, in frame);

            if (!frame.Masked && blinkMarker > 0.02f) {
                DrawBlinkMarker(sb, blinkDest, blinkMarker);
            }

            if (!frame.Masked && alpha > 0.02f) {
                DrawCrest(sb, pos, crestGlow * alpha, crestPulse * alpha);
            }

            if (rig != null && rig.Built && alpha > 0.02f) {
                Color ambient = frame.Masked ? Color.Black : Color.White * alpha;
                Rig2DDrawContext ctx = Rig2DDrawContext.Stage(frame.WorldMatrix, ambient, frame.Scissor);
                if (!frame.Masked) {
                    DrawGhosts(sb, in ctx);
                }
                Rig2DRenderer.DrawAll(sb, rig, in ctx);
                if (!frame.Masked && bodyGlow > 0.01f) {
                    Rig2DDrawContext glowCtx = ctx.Flat(Overlay(SageVfx.StarBlue, bodyGlow * alpha)).WithRibbonBlend(PureAdditive);
                    Rig2DRenderer.DrawAll(sb, rig, in glowCtx);
                }
                if (!frame.Masked && ringBone >= 0) {
                    CEPortraitDraw.Glow(sb, rig.Bones[ringBone].Pos, 78f * RigScale, SageVfx.StarBlue * (0.42f * crestGlow * alpha));
                }
            }

            if (!frame.Masked && castGlow > 0.02f && alpha > 0.05f) {
                Vector2 muzzle = pos + heading.ToRotationVector2() * (SageDirector.MuzzleDistance * RigScale);
                DrawSigil(sb, muzzle, castGlow * alpha);
            }

            if (!frame.Masked && mistBlend > 0.02f) {
                Vector2 half = frame.SceneHalf;
                for (int i = 0; i < 4; i++) {
                    float ph = i * 2.3f;
                    float x = (Time * (14f + i * 4f) + ph * 140f) % (half.X * 2f + 380f) - half.X - 190f;
                    float y = half.Y * 0.62f + MathF.Sin(Time * 0.5f + ph) * 18f;
                    CEPortraitDraw.Glow(sb, new Vector2(x, y), new Vector2(360f + i * 40f, 96f + i * 12f), StarmoonSageLogTheme.MistTint * (0.14f * mistBlend));
                }
            }

            motes.Draw(sb, in frame);
        }

        private void DrawGhosts(SpriteBatch sb, in Rig2DDrawContext stage) {
            for (int age = poseTrail.Slots - 1; age >= 0; age--) {
                Rig2DPoseTrail.Snapshot snap = poseTrail.Get(age);
                if (snap == null || snap.Extra.Length == 0) {
                    continue;
                }
                float fade = 1f - (ghostClock - snap.Extra[0]) / GhostLifeTicks;
                if (fade <= 0.02f) {
                    continue;
                }
                Rig2DDrawContext ghost = stage.Flat(Overlay(SageVfx.StarBlue, 0.52f * fade * alpha)).WithRibbonBlend(PureAdditive);
                Rig2DRenderer.DrawAll(sb, rig, snap.Bones, in ghost);
            }
        }

        private void DrawSky(SpriteBatch sb, in CEPortraitFrame frame) {
            Vector2 half = frame.SceneHalf;
            Color horizon = Color.Lerp(SageVfx.SkyHorizon, SageVfx.SkyHorizonLate, crestFull * 0.8f);
            CEPortraitDraw.VerticalGradient(sb, -half.X, half.X, -half.Y, half.Y,
                frame.Dim(SageVfx.SkyTop), frame.Dim(horizon), 24);

            Vector2 moon = new(half.X * 0.5f, -half.Y * 0.56f);
            float moonRadius = 46f * (1f + 0.05f * eclipseFlash);

            if (frame.Masked) {
                //剪影模式只留暗月盘
                Color disc = frame.Dim(new Color(42, 22, 24));
                for (float y = -moonRadius; y <= moonRadius; y += 2.2f) {
                    float k = y / moonRadius;
                    float hw = moonRadius * MathF.Sqrt(MathF.Max(0f, 1f - k * k));
                    if (hw >= 0.5f) {
                        CEPortraitDraw.Fill(sb, new Vector2(moon.X - hw, moon.Y + y), new Vector2(hw * 2f, 2.4f), disc);
                    }
                }
                return;
            }

            //星云背光与繁星
            CEPortraitDraw.Glow(sb, new Vector2(-half.X * 0.45f, -half.Y * 0.25f), new Vector2(half.X * 1.5f, half.Y * 1.15f), SageVfx.StarBlue * 0.24f);
            CEPortraitDraw.Glow(sb, new Vector2(half.X * 0.25f, half.Y * 0.55f), new Vector2(half.X * 1.3f, half.Y * 0.9f), SageVfx.StarViolet * 0.2f);
            for (int i = 0; i < 66; i++) {
                float hx = CEPortraitDraw.Hash01(i, 4.7f);
                float hy = CEPortraitDraw.Hash01(i, 8.3f);
                Vector2 p = new(-half.X + hx * half.X * 2f, -half.Y + hy * half.Y * 1.85f);
                if (Vector2.Distance(p, moon) < moonRadius * 1.12f) {
                    continue;
                }
                float tw = 0.5f + 0.5f * MathF.Sin(Time * (0.9f + hx * 1.5f) + i * 2.1f);
                float a = 0.24f + 0.56f * tw;
                Color c = Color.Lerp(SageVfx.StarBlue, SageVfx.StarWhite, hy) with { A = 0 };
                if (i % 7 == 0) {
                    CEPortraitDraw.Star(sb, p, 2.4f + 1.6f * tw, c * (a * 0.85f));
                }
                else {
                    float s = 0.9f + hy * 0.9f;
                    CEPortraitDraw.Fill(sb, p, new Vector2(s, s), c * a);
                }
            }

            //月全食(复用 SageEclipse.fxc 着色器,缺失则回退手绘蚀盘)
            CEPortraitDraw.Glow(sb, moon, moonRadius * 6.8f, StarmoonSageLogTheme.EclipseGlow * (0.28f + 0.22f * eclipseFlash));
            Effect fx = EclipseEffect;
            Texture2D noise = FogNoise?.Value;
            if (fx != null && noise != null) {
                float zoom = frame.Canvas.Width / (frame.SceneHalf.X * 2f);
                float pixels = moonRadius * zoom * Main.UIScale;
                float spin = Time * 0.014f;
                fx.Parameters["uSpin"]?.SetValue(new Vector4(MathF.Cos(spin), MathF.Sin(spin), Frac(Time * 0.0035f), Frac(Time * 0.0021f)));
                fx.Parameters["uLook"]?.SetValue(new Vector4(MathF.Max(1f, pixels / 1.5f), 0.95f + 0.35f * crestFull, eclipseFlash, 1f + 0.2f * eclipseFlash));

                GraphicsDevice gd = sb.GraphicsDevice;
                sb.End();
                gd.Textures[1] = noise;
                gd.SamplerStates[1] = SamplerState.LinearWrap;
                CEBossPortraitStage.BeginShader(sb, in frame, fx);
                fx.CurrentTechnique.Passes[0].Apply();
                sb.Draw(CEUtils.pixelTex, moon, null, Color.White, 0f, new Vector2(0.5f), moonRadius * 5f, SpriteEffects.None, 0f);
                sb.End();
                gd.Textures[1] = null;
                CEBossPortraitStage.BeginAlpha(sb, in frame);
            }
            else {
                CEPortraitDraw.Ellipse(sb, moon, new Vector2(moonRadius, moonRadius), 0f, StarmoonSageLogTheme.EclipseRim with { A = 0 } * 0.8f, 3f, 40);
            }
        }

        private static float Frac(float v) => v - MathF.Floor(v);

        /// <summary>月轮:一阶段开口新月、二阶段合拢为满月整环</summary>
        private void DrawCrest(SpriteBatch sb, Vector2 center, float glow, float pulse) {
            float arc = MathHelper.Lerp(MathHelper.Pi * 0.85f, MathHelper.TwoPi, crestFull);
            bool full = crestFull > 0.96f;
            float radius = CrestBaseRadius * RigScale * (1f + 0.1f * crestFull + 0.08f * pulse);
            float start = heading + MathHelper.Pi - arc * 0.5f;
            const int Segs = 40;

            CEPortraitDraw.Glow(sb, center, radius * 2.5f, SageVfx.StarBlue * (0.24f * glow));
            Vector2 prev = center + start.ToRotationVector2() * radius;
            for (int i = 1; i <= Segs; i++) {
                float t = i / (float)Segs;
                Vector2 next = center + (start + arc * t).ToRotationVector2() * radius;
                float taper = full ? 1f : MathF.Sin(t * MathHelper.Pi);
                CEPortraitDraw.Line(sb, prev, next, (10f * taper + 1.5f) * RigScale, SageVfx.StarBlue with { A = 0 } * (0.4f * glow));
                CEPortraitDraw.Line(sb, prev, next, (3.4f * taper + 0.6f) * RigScale, SageVfx.MoonSilver with { A = 0 } * (0.35f + 0.55f * glow));
                prev = next;
            }
            if (!full) {
                float tw = 0.7f + 0.3f * MathF.Sin(Time * 5f);
                Vector2 tipA = center + start.ToRotationVector2() * radius;
                Vector2 tipB = center + (start + arc).ToRotationVector2() * radius;
                CEPortraitDraw.Star(sb, tipA, 7f * tw, SageVfx.StarWhite with { A = 0 } * glow, 1.5f);
                CEPortraitDraw.Star(sb, tipB, 7f * tw, SageVfx.StarWhite with { A = 0 } * glow, 1.5f);
            }
            if (pulse > 0.01f) {
                Texture2D star = CEExtraAssets.StarTexture;
                if (star != null) {
                    sb.Draw(star, center, null, SageVfx.StarBlue with { A = 0 } * pulse, 0f, star.Size() * 0.5f, (0.35f + 0.55f * pulse) * RigScale, SpriteEffects.None, 0f);
                }
            }
        }

        private void DrawBlinkMarker(SpriteBatch sb, Vector2 at, float k) {
            float r = (54f - 20f * k) * RigScale;
            CEPortraitDraw.Glow(sb, at, 92f * RigScale * k, SageVfx.StarViolet * (0.35f * k));
            CEPortraitDraw.Ellipse(sb, at, new Vector2(r, r), 0f, SageVfx.StarBlue with { A = 0 } * (0.75f * k), 2f, 32, Time * 4f, SageVfx.StarWhite with { A = 0 } * k);
            CEPortraitDraw.Star(sb, at, 12f * k, SageVfx.StarWhite with { A = 0 } * k, 1.5f);
        }

        private void DrawSigil(SpriteBatch sb, Vector2 at, float strength) {
            CEPortraitDraw.Glow(sb, at, 62f * RigScale, SageVfx.StarBlue * (0.6f * strength));
            Texture2D ring = CEExtraAssets.BloomRing;
            if (ring != null) {
                float r = (16f + 3f * MathF.Sin(Time * 6f)) * RigScale;
                sb.Draw(ring, at, null, SageVfx.MoonSilver with { A = 0 } * (0.8f * strength), 0f, ring.Size() * 0.5f,
                    r * 2f / (ring.Width * GodDraw.BloomRingVisible), SpriteEffects.None, 0f);
            }
            Texture2D star = CEExtraAssets.StarTexture;
            if (star != null) {
                sb.Draw(star, at, null, SageVfx.StarWhite with { A = 0 } * strength, Time * 2f, star.Size() * 0.5f, 0.16f * RigScale * strength, SpriteEffects.None, 0f);
                sb.Draw(star, at, null, SageVfx.StarViolet with { A = 0 } * (0.78f * strength), -Time * 1.4f + 0.6f, star.Size() * 0.5f, 0.12f * RigScale * strength, SpriteEffects.None, 0f);
            }
        }
    }
}
