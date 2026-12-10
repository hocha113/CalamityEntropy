using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.NPCs.SandseaDragon.Core;
using CalamityEntropy.Core.Integrations.BossLog;
using InnoVault;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SandseaDragon
{
    /// <summary>
    /// 沙海冥龙图鉴舞台:沿用战斗端 5 节轨迹脊柱、下颌转轴与青蓝背鳍辉光;
    /// 沙下浅游掀浪 → 破沙腾跃 → 滞空张颌战吼(青蓝鳍焰 + 空气环 + 沙漠雷电)→ 潜回沙海
    /// </summary>
    internal sealed class SandseaDragonPortraitActor : CEBossPortraitActor
    {
        public static SandseaDragonPortraitActor Instance => instance ??= new SandseaDragonPortraitActor();
        private static SandseaDragonPortraitActor instance;

        private const string TexRoot = "CalamityEntropy/Content/NPCs/SandseaDragon/";

        [VaultLoaden(TexRoot + "SandseaDragonSkull")]
        internal static Asset<Texture2D> SkullTex = null;
        [VaultLoaden(TexRoot + "SandseaDragonBody1")]
        internal static Asset<Texture2D> Body1Tex = null;
        [VaultLoaden(TexRoot + "SandseaDragonBody2")]
        internal static Asset<Texture2D> Body2Tex = null;
        [VaultLoaden(TexRoot + "SandseaDragonBody3")]
        internal static Asset<Texture2D> Body3Tex = null;
        [VaultLoaden(TexRoot + "SandseaDragonTail")]
        internal static Asset<Texture2D> TailTex = null;

        [VaultLoaden(TexRoot + "SandseaDragonSkull_Glow")]
        internal static Asset<Texture2D> SkullGlowTex = null;
        [VaultLoaden(TexRoot + "SandseaDragonBody1_Glow")]
        internal static Asset<Texture2D> Body1GlowTex = null;
        [VaultLoaden(TexRoot + "SandseaDragonBody2_Glow")]
        internal static Asset<Texture2D> Body2GlowTex = null;
        [VaultLoaden(TexRoot + "SandseaDragonBody3_Glow")]
        internal static Asset<Texture2D> Body3GlowTex = null;
        [VaultLoaden(TexRoot + "SandseaDragonTail_Glow")]
        internal static Asset<Texture2D> TailGlowTex = null;

        [VaultLoaden(TexRoot + "SandseaDragonJaw")]
        internal static Asset<Texture2D> JawTex = null;

        private const float BodyScale = 0.62f;
        private const float SandBaseY = 116f;  //前景沙面基准 Y(场景 px)
        private const float CycleSeconds = 9.6f;
        private const float BreachDuration = 4.6f;  //腾跃弧段
        private const float TurnDuration = 1.2f;    //沙下掉头段

        private static float[] boneLengths;
        private static float totalLength;

        private readonly Vector2[] trail = new Vector2[SandseaDirector.TrailCapacity];
        private readonly Vector2[] joints = new Vector2[SandseaDirector.SegmentCount + 1];
        private readonly Vector2[] jointOffsets = new Vector2[SandseaDirector.SegmentCount + 1];
        private readonly float[] segmentAngles = new float[SandseaDirector.SegmentCount];
        private int trailCount;

        private readonly CEPortraitMotes motes = new();
        private Vector2 headPos;  //未缩放龙体坐标系,绘制时乘 BodyScale
        private Vector2 prevHeadPos;
        private int facingDir = 1;
        private float wavePhase;
        private float headTilt;
        private float jawOpen;
        private float finGlow;
        private float eyeFlash;
        private float curl;

        private float cycle;
        private float breachPhase;  //0..1,弧顶放慢滞空
        private float side = 1f;    //+1 左到右,-1 右到左
        private bool roarFired;
        private float roarWave;     //战吼冲击环进度 0..1
        private Vector2 roarOrigin;
        private float boltLife;
        private int boltSeed;
        private Vector2 boltOrigin;
        private bool headWasBuried;
        private bool tailWasBuried;
        private float windTimer;
        private float sparkTimer;

        public override Vector2 SceneHalfSize => new(300f, 250f);

        public override CEBossLogTheme Theme => SandseaDragonLogTheme.Instance;

        private SandseaDragonPortraitActor() { }

        private static void EnsureBones() {
            if (boneLengths != null) {
                return;
            }
            float[] lengths = new float[SandseaDirector.SegmentCount];
            float total = 0f;
            for (int k = 0; k < lengths.Length; k++) {
                lengths[k] = Vector2.Distance(SandseaDirector.JointFront[k], SandseaDirector.JointBack[k]);
                total += lengths[k];
            }
            totalLength = total;
            boneLengths = lengths;
        }

        private static float DuneY(float sceneX)
            => SandBaseY + MathF.Sin(sceneX * 0.011f + 0.6f) * 14f + MathF.Cos(sceneX * 0.023f - 0.5f) * 6f;

        private static bool IsBuried(Vector2 dragonPos) {
            Vector2 s = dragonPos * BodyScale;
            return s.Y > DuneY(s.X);
        }

        private Vector2 BreachArc(float u) {
            float x = side * MathHelper.Lerp(-385f, 385f, u);
            float y = 278f - MathF.Sin(u * MathHelper.Pi) * 448f;
            return new Vector2(x, y);
        }

        private Vector2 TurnPath(float u) {
            //在远侧沙下划圆弧折返
            float ang = MathHelper.Lerp(0f, MathHelper.Pi, u);
            float x = side * (385f + MathF.Sin(ang) * 95f);
            float y = MathHelper.Lerp(278f, 245f, u) + MathF.Sin(ang) * 115f;
            return new Vector2(x, y);
        }

        private Vector2 SkimPath(float u) {
            //浅游回程,背鳍贴着沙面上下翻涌,临近起点时下潜蓄势
            float x = side * MathHelper.Lerp(385f, -385f, u);
            float dip = u > 0.8f ? CEBossLogSkin.Ease((u - 0.8f) / 0.2f) * 85f : 0f;
            float y = 202f + MathF.Sin(u * MathHelper.TwoPi * 1.5f) * 52f + dip;
            return new Vector2(x, y);
        }

        protected override void Reset() {
            EnsureBones();
            motes.Clear();
            side = 1f;
            //首帧从破沙上升中段开演,翻到该页立刻见整条龙跃出沙面
            cycle = 0.72f;
            breachPhase = 0.16f;
            roarFired = false;
            roarWave = 0f;
            boltLife = 0f;
            wavePhase = 0f;
            headTilt = 0f;
            jawOpen = 0.12f;
            finGlow = 0.35f;
            eyeFlash = 0f;
            curl = 0f;
            windTimer = sparkTimer = 0f;

            headPos = BreachArc(breachPhase);
            prevHeadPos = BreachArc(breachPhase - 0.015f);
            Vector2 fwd = (headPos - prevHeadPos).SafeNormalize(Vector2.UnitX);
            facingDir = fwd.X >= 0f ? 1 : -1;
            ResetSpine(headPos, -fwd);
            SolveSpine(0f);
            headWasBuried = IsBuried(joints[0]);
            tailWasBuried = IsBuried(joints[SandseaDirector.SegmentCount]);
        }

        private void ResetSpine(Vector2 head, Vector2 behind) {
            behind = behind.SafeNormalize(Vector2.UnitY);
            trailCount = SandseaDirector.TrailCapacity;
            for (int i = 0; i < trailCount; i++) {
                trail[i] = head + behind * (SandseaDirector.TrailSpacing * (i + 1));
            }
        }

        protected override void Update(float dt) {
            EnsureBones();
            float frames = dt * 60f;
            prevHeadPos = headPos;

            float wantJaw = 0.08f + 0.05f * MathF.Sin(Time * 2.4f);
            float wantTilt = 0f;
            float wantGlow = 0.32f;
            float wantCurl = 0f;

            if (cycle < BreachDuration) {
                //滞空段放慢脚步以便张颌战吼
                bool hang = breachPhase > 0.36f && breachPhase < 0.62f;
                float pace = hang ? 0.42f : 1.18f;
                breachPhase = MathF.Min(1f, breachPhase + dt * pace / BreachDuration * 1.12f);
                cycle += dt;
                headPos = BreachArc(breachPhase);

                if (breachPhase > 0.3f && breachPhase < 0.68f) {
                    float roarK = MathF.Sin((breachPhase - 0.3f) / 0.38f * MathHelper.Pi);
                    wantJaw = 0.15f + 0.85f * roarK;
                    wantTilt = 0.24f * roarK;
                    wantGlow = 0.35f + 0.65f * roarK;
                    wantCurl = 0.32f * roarK;
                    if (!roarFired && breachPhase >= 0.43f) {
                        roarFired = true;
                        TriggerRoar();
                    }
                }
                if (breachPhase >= 1f) {
                    cycle = BreachDuration;
                }
            }
            else if (cycle < BreachDuration + TurnDuration) {
                float u = (cycle - BreachDuration) / TurnDuration;
                cycle += dt;
                headPos = TurnPath(u);
                wantGlow = 0.25f;
            }
            else {
                float skimLen = CycleSeconds - BreachDuration - TurnDuration;
                float u = MathHelper.Clamp((cycle - BreachDuration - TurnDuration) / skimLen, 0f, 1f);
                cycle += dt;
                headPos = SkimPath(u);
                wantGlow = 0.42f + 0.18f * MathF.Sin(Time * 4f);
                if (cycle >= CycleSeconds) {
                    cycle = 0f;
                    breachPhase = 0f;
                    side = -side;
                    roarFired = false;
                }
            }

            jawOpen += (wantJaw - jawOpen) * MathHelper.Clamp(0.16f * frames, 0f, 1f);
            headTilt += (wantTilt - headTilt) * MathHelper.Clamp(0.12f * frames, 0f, 1f);
            finGlow += (wantGlow - finGlow) * MathHelper.Clamp(0.1f * frames, 0f, 1f);
            curl += (wantCurl - curl) * MathHelper.Clamp(0.1f * frames, 0f, 1f);
            eyeFlash = MathF.Max(0f, eyeFlash - dt * 1.35f);
            if (roarWave > 0f) {
                roarWave += dt * 1.15f;
                if (roarWave >= 1f) {
                    roarWave = 0f;
                }
            }
            boltLife = MathF.Max(0f, boltLife - dt);

            SolveSpine(frames);

            //头尾破沙/入沙时喷沙浪
            bool headBuried = IsBuried(joints[0]);
            bool tailBuried = IsBuried(joints[SandseaDirector.SegmentCount]);
            if (headBuried != headWasBuried) {
                Vector2 s = joints[0] * BodyScale;
                SandSplash(new Vector2(s.X, DuneY(s.X)), 22, headBuried ? 0.85f : 1.2f);
            }
            if (tailBuried != tailWasBuried) {
                Vector2 s = joints[SandseaDirector.SegmentCount] * BodyScale;
                SandSplash(new Vector2(s.X, DuneY(s.X)), 12, 0.7f);
            }
            headWasBuried = headBuried;
            tailWasBuried = tailBuried;

            //浅游划沙浪
            if (headBuried && Main.rand.NextBool(2)) {
                Vector2 s = joints[0] * BodyScale;
                float dy = s.Y - DuneY(s.X);
                if (dy > 0f && dy < 72f) {
                    Vector2 surface = new(s.X, DuneY(s.X));
                    motes.Spawn(surface + new Vector2(Main.rand.NextFloat(-14f, 14f), 0f),
                        new Vector2(-facingDir * Main.rand.NextFloat(0.6f, 2f), -Main.rand.NextFloat(1.2f, 3.2f)),
                        new Vector2(Main.rand.NextFloat(2.5f, 4.5f), Main.rand.NextFloat(2f, 3.5f)),
                        Color.Lerp(SandseaVfx.Sand, SandseaVfx.SandLight, Main.rand.NextFloat()),
                        Main.rand.NextFloat(0.45f, 0.9f), gravity: 0.14f, drag: 0.98f);
                }
            }

            //背鳍火花(仅露在沙面上时冒出)
            sparkTimer += dt;
            if (sparkTimer > 0.1f && finGlow > 0.35f) {
                sparkTimer = 0f;
                int seg = Main.rand.Next(SandseaDirector.SegmentCount);
                if (!IsBuried(joints[seg])) {
                    Vector2 p = joints[seg] * BodyScale + Main.rand.NextVector2Circular(16f, 16f);
                    motes.Spawn(p, new Vector2(-1.1f + Main.rand.NextFloat(-0.6f, 0.6f), -Main.rand.NextFloat(0.3f, 1.2f)),
                        new Vector2(2.4f, 1.5f), Color.Lerp(SandseaVfx.FinGlow, Color.White, Main.rand.NextFloat(0.4f)),
                        Main.rand.NextFloat(0.45f, 0.9f), drag: 0.96f, additive: true);
                }
            }

            //沙漠斜吹细沙
            windTimer += dt;
            if (windTimer > 0.08f) {
                windTimer = 0f;
                Vector2 half = SceneHalfSize;
                motes.Spawn(new Vector2(half.X + 8f, Main.rand.NextFloat(-half.Y * 0.7f, SandBaseY + 24f)),
                    new Vector2(-Main.rand.NextFloat(3.2f, 6.2f), Main.rand.NextFloat(-0.2f, 0.5f)),
                    new Vector2(Main.rand.NextFloat(4f, 9f), 1.4f),
                    Color.Lerp(SandseaVfx.SandDark, SandseaVfx.SandLight, Main.rand.NextFloat()) * 0.65f,
                    Main.rand.NextFloat(1.8f, 3.2f), drag: 1f);
            }

            motes.Update(frames);
        }

        private void TriggerRoar() {
            roarWave = 0.01f;
            roarOrigin = SegmentPoint(0, new Vector2(46f, 114f)) * BodyScale;
            eyeFlash = 1f;
            boltLife = 0.45f;
            boltSeed = Main.rand.Next(100000);
            boltOrigin = new Vector2(Main.rand.NextFloat(-180f, 180f), -190f);

            for (int i = 0; i < 24; i++) {
                float ang = Main.rand.NextFloat(MathHelper.TwoPi);
                Vector2 vel = ang.ToRotationVector2() * Main.rand.NextFloat(2.2f, 5.8f);
                Color c = i % 3 == 0 ? SandseaVfx.ThunderGold : SandseaVfx.FinGlow;
                motes.Spawn(roarOrigin + Main.rand.NextVector2Circular(10f, 10f), vel,
                    new Vector2(Main.rand.NextFloat(2.5f, 4.5f), 1.6f), c,
                    Main.rand.NextFloat(0.45f, 0.85f), drag: 0.94f, rot: vel.ToRotation(), additive: true);
            }
        }

        private void SandSplash(Vector2 surfacePos, int count, float power) {
            for (int i = 0; i < count; i++) {
                Vector2 vel = new Vector2(Main.rand.NextFloat(-2.6f, 2.6f), -Main.rand.NextFloat(2.2f, 6.4f)) * power;
                Color c = Color.Lerp(SandseaVfx.SandDark, SandseaVfx.SandLight, Main.rand.NextFloat());
                motes.Spawn(surfacePos + new Vector2(Main.rand.NextFloat(-24f, 24f), Main.rand.NextFloat(-4f, 4f)),
                    vel, new Vector2(Main.rand.NextFloat(3f, 6f), Main.rand.NextFloat(2.5f, 5f)),
                    c, Main.rand.NextFloat(0.55f, 1.15f), gravity: 0.16f, drag: 0.98f,
                    rot: Main.rand.NextFloat(MathHelper.TwoPi), rotVel: Main.rand.NextFloat(-0.12f, 0.12f));
            }
        }

        private void SolveSpine(float frames) {
            for (int guard = 0; guard < 64; guard++) {
                Vector2 diff = headPos - trail[0];
                float dist = diff.Length();
                if (dist < SandseaDirector.TrailSpacing) {
                    break;
                }
                Vector2 pt = trail[0] + diff / dist * SandseaDirector.TrailSpacing;
                Array.Copy(trail, 0, trail, 1, Math.Min(trailCount, SandseaDirector.TrailCapacity - 1));
                trail[0] = pt;
                if (trailCount < SandseaDirector.TrailCapacity) {
                    trailCount++;
                }
            }

            joints[0] = headPos;
            Vector2 previous = headPos;
            Vector2 a = headPos;
            int index = 0;
            for (int k = 0; k < SandseaDirector.SegmentCount; k++) {
                float len = boneLengths[k];
                Vector2 joint = previous;
                for (int guard = 0; guard < 256; guard++) {
                    Vector2 b = TrailPoint(index);
                    if (Vector2.DistanceSquared(b, previous) >= len * len) {
                        joint = CircleCross(a, b, previous, len);
                        a = joint;
                        break;
                    }
                    a = b;
                    index++;
                }
                joints[k + 1] = joint;
                previous = joint;
            }

            float speed = frames > 0.001f ? Vector2.Distance(headPos, prevHeadPos) / frames : 0f;
            wavePhase += (SandseaDirector.WaveSpeedBase + speed * SandseaDirector.WaveSpeedPerVelocity) * frames;
            if (wavePhase > MathHelper.TwoPi) {
                wavePhase -= MathHelper.TwoPi;
            }
            float s = 0f;
            for (int k = 1; k <= SandseaDirector.SegmentCount; k++) {
                s += boneLengths[k - 1];
                float u = s / totalLength;
                Vector2 tangent = (joints[k - 1] - joints[k]).SafeNormalize(Vector2.UnitX);
                Vector2 normal = new(-tangent.Y, tangent.X);
                Vector2 dorsal = facingDir < 0 ? normal : -normal;
                float wave = SandseaDirector.WaveAmpTail * MathF.Pow(u, 1.3f) * MathF.Sin(wavePhase - MathHelper.TwoPi * s / SandseaDirector.WaveLength) * 0.85f;
                jointOffsets[k] = normal * wave + dorsal * (SandseaDirector.CurlTailOffset * u * u * curl);
            }
            for (int k = 1; k <= SandseaDirector.SegmentCount; k++) {
                joints[k] += jointOffsets[k];
            }

            for (int k = 0; k < SandseaDirector.SegmentCount; k++) {
                Vector2 forward = joints[k] - joints[k + 1];
                if (forward.LengthSquared() > 0.01f) {
                    segmentAngles[k] = forward.ToRotation();
                }
                else if (k > 0) {
                    segmentAngles[k] = segmentAngles[k - 1];
                }
            }

            float cos = MathF.Cos(segmentAngles[0]);
            if (cos > SandseaDirector.FlipDeadZone) {
                facingDir = 1;
            }
            else if (cos < -SandseaDirector.FlipDeadZone) {
                facingDir = -1;
            }
        }

        private Vector2 TrailPoint(int index) {
            if (index < trailCount) {
                return trail[index];
            }
            Vector2 last = trail[trailCount - 1];
            Vector2 dir = trailCount >= 2 ? (last - trail[trailCount - 2]).SafeNormalize(Vector2.UnitY) : Vector2.UnitY;
            return last + dir * (SandseaDirector.TrailSpacing * (index - trailCount + 1));
        }

        private static Vector2 CircleCross(Vector2 a, Vector2 b, Vector2 center, float radius) {
            Vector2 d = b - a;
            float dd = d.LengthSquared();
            if (dd < 0.0001f) {
                return b;
            }
            Vector2 f = a - center;
            float fd = Vector2.Dot(f, d);
            float disc = fd * fd - dd * (f.LengthSquared() - radius * radius);
            if (disc < 0f) {
                return b;
            }
            float t = MathHelper.Clamp((-fd + MathF.Sqrt(disc)) / dd, 0f, 1f);
            return a + d * t;
        }

        private float HeadTiltSigned => headTilt * (facingDir > 0 ? -1f : 1f);
        private Vector2 HeadAnchor => joints[1] + (joints[0] - joints[1]).RotatedBy(HeadTiltSigned);

        private float SegmentDrawRotation(int seg, out bool flip) {
            flip = facingDir > 0;
            Vector2 axis = SandseaDirector.JointFront[seg] - SandseaDirector.JointBack[seg];
            if (flip) {
                axis.X = -axis.X;
            }
            float rotation = segmentAngles[seg] - axis.ToRotation();
            return seg == 0 ? rotation + HeadTiltSigned : rotation;
        }

        private Vector2 SegmentPoint(int seg, Vector2 spritePoint) {
            Vector2 local = spritePoint - SandseaDirector.JointFront[seg];
            float rotation = SegmentDrawRotation(seg, out bool flip);
            if (flip) {
                local.X = -local.X;
            }
            return (seg == 0 ? HeadAnchor : joints[seg]) + local.RotatedBy(rotation);
        }

        private static Texture2D PieceTex(int seg) => seg switch {
            0 => SkullTex?.Value,
            1 => Body1Tex?.Value,
            2 => Body2Tex?.Value,
            3 => Body3Tex?.Value,
            _ => TailTex?.Value,
        };

        private static Texture2D GlowTex(int seg) => seg switch {
            0 => SkullGlowTex?.Value,
            1 => Body1GlowTex?.Value,
            2 => Body2GlowTex?.Value,
            3 => Body3GlowTex?.Value,
            _ => TailGlowTex?.Value,
        };

        //绘制

        public override void Draw(SpriteBatch sb, in CEPortraitFrame frame) {
            DrawSky(sb, in frame);
            DrawDragon(sb, in frame);
            DrawForegroundDunes(sb, in frame);
            if (!frame.Masked) {
                DrawRoarWave(sb);
            }
            motes.Draw(sb, in frame);
        }

        private void DrawSky(SpriteBatch sb, in CEPortraitFrame frame) {
            Vector2 half = frame.SceneHalf;
            float thunder = boltLife / 0.45f;
            Color top = Color.Lerp(SandseaDragonLogTheme.SkyStormTop, SandseaDragonLogTheme.SkyThunderTop, thunder * 0.7f);
            CEPortraitDraw.VerticalGradient(sb, -half.X, half.X, -half.Y, SandBaseY + 30f,
                frame.Dim(top), frame.Dim(SandseaDragonLogTheme.SkyStormBottom), 22);

            if (!frame.Masked) {
                //沙尘暴地平微光与暴风雷云背光
                CEPortraitDraw.Glow(sb, new Vector2(-half.X * 0.35f, SandBaseY - 30f), new Vector2(half.X * 2.4f, 260f), SandseaVfx.Sand * 0.25f);
                CEPortraitDraw.Glow(sb, new Vector2(half.X * 0.4f, -half.Y * 0.55f), new Vector2(half.X * 1.4f, 240f), SandseaVfx.StormBlue * (0.2f + 0.3f * thunder));

                //沙暴柔光尘霭横移(避开 Smoke 贴图圆边)
                for (int i = 0; i < 6; i++) {
                    float ph = i * 2.1f;
                    float x = half.X + 200f - (Time * (28f + i * 8f) + ph * 140f) % (half.X * 2f + 400f);
                    float y = -half.Y * 0.35f + i * 34f + MathF.Sin(Time * 0.6f + ph) * 12f;
                    CEPortraitDraw.Glow(sb, new Vector2(x, y), new Vector2(360f + i * 40f, 68f + i * 8f), SandseaVfx.Sand * 0.14f);
                }

                //战吼雷暴电弧
                if (boltLife > 0f) {
                    float intensity = thunder * thunder;
                    CEPortraitDraw.Fill(sb, -half, half * 2f, SandseaVfx.StormBlue with { A = 0 } * (0.14f * intensity));
                    DrawLightning(sb, boltSeed, boltOrigin, intensity);
                }
            }

            //远景沙丘剪影
            Color far = frame.Dim(SandseaDragonLogTheme.DuneFar);
            Color mid = frame.Dim(SandseaDragonLogTheme.DuneMid);
            for (float x = -half.X; x < half.X; x += 8f) {
                float yFar = SandBaseY - 42f + MathF.Sin(x * 0.008f - 1.1f) * 20f + MathF.Cos(x * 0.017f) * 8f;
                CEPortraitDraw.Fill(sb, new Vector2(x, yFar), new Vector2(9f, SandBaseY + 30f - yFar), far);
                float yMid = SandBaseY - 18f + MathF.Sin(x * 0.013f + 2.2f) * 15f;
                CEPortraitDraw.Fill(sb, new Vector2(x, yMid), new Vector2(9f, SandBaseY + 30f - yMid), mid);
            }
        }

        private static void DrawLightning(SpriteBatch sb, int seed, Vector2 origin, float intensity) {
            Vector2 p = origin;
            float ang = MathHelper.PiOver2 + (CEPortraitDraw.Hash01(seed, 1.3f) - 0.5f) * 0.45f;
            Color halo = SandseaVfx.StormBlue with { A = 0 } * (0.7f * intensity);
            Color core = SandseaVfx.ThunderGold with { A = 0 } * intensity;
            Color hot = Color.White with { A = 0 } * (0.85f * intensity);
            for (int i = 0; i < 10; i++) {
                ang += (CEPortraitDraw.Hash01(seed * 73 + i, 2.9f) - 0.5f) * 0.85f;
                ang = MathHelper.Clamp(ang, 0.75f, 2.35f);
                Vector2 next = p + ang.ToRotationVector2() * (24f + CEPortraitDraw.Hash01(seed * 31 + i, 5.1f) * 20f);
                float fade = 1f - i / 11f;
                CEPortraitDraw.Line(sb, p, next, 11f * fade + 2f, halo * fade);
                CEPortraitDraw.Line(sb, p, next, 3.8f * fade + 0.8f, core * fade);
                CEPortraitDraw.Line(sb, p, next, 1.4f * fade + 0.4f, hot * fade);
                if (i == 3 || i == 6) {
                    float branchAng = ang + (i == 3 ? 0.55f : -0.58f);
                    Vector2 bp = p;
                    for (int b = 0; b < 3; b++) {
                        Vector2 bNext = bp + branchAng.ToRotationVector2() * (18f - b * 3f);
                        float bf = fade * (1f - b * 0.3f);
                        CEPortraitDraw.Line(sb, bp, bNext, 5f * bf, halo * bf);
                        CEPortraitDraw.Line(sb, bp, bNext, 1.6f * bf, core * bf);
                        branchAng += (CEPortraitDraw.Hash01(seed + i * 17 + b, 4.4f) - 0.5f) * 0.5f;
                        bp = bNext;
                    }
                }
                p = next;
            }
        }

        private void DrawDragon(SpriteBatch sb, in CEPortraitFrame frame) {
            Texture2D jaw = JawTex?.Value;
            Color skin = frame.Tint(Color.White);

            for (int seg = SandseaDirector.SegmentCount - 1; seg >= 0; seg--) {
                Texture2D tex = PieceTex(seg);
                if (tex == null) {
                    continue;
                }
                float rotation = SegmentDrawRotation(seg, out bool flip);
                Vector2 front = SandseaDirector.JointFront[seg];
                Vector2 origin = flip ? new Vector2(tex.Width - front.X, front.Y) : front;
                SpriteEffects fx = flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
                Vector2 pos = (seg == 0 ? HeadAnchor : joints[seg]) * BodyScale;

                if (seg == 0 && jaw != null) {
                    Vector2 hinge = SandseaDirector.JawHinge;
                    Vector2 jawOrigin = flip ? new Vector2(jaw.Width - hinge.X, hinge.Y) : hinge;
                    float jawRot = rotation + jawOpen * SandseaDirector.JawMaxOpen * (flip ? 1f : -1f);
                    Vector2 jawPos = SegmentPoint(0, hinge) * BodyScale;
                    sb.Draw(jaw, jawPos, null, skin, jawRot, jawOrigin, BodyScale, fx, 0f);
                }

                sb.Draw(tex, pos, null, skin, rotation, origin, BodyScale, fx, 0f);

                if (!frame.Masked && finGlow > 0.02f) {
                    Texture2D glow = GlowTex(seg);
                    if (glow != null) {
                        float pulse = 0.85f + 0.15f * MathF.Sin(Time * 4.5f + seg * 0.9f);
                        Color g = SandseaVfx.FinGlow with { A = 0 } * (finGlow * pulse);
                        sb.Draw(glow, pos, null, g, rotation, origin, BodyScale, fx, 0f);
                    }
                }
            }

            //眼部青蓝闪光
            if (!frame.Masked && !IsBuried(joints[0])) {
                float eye = MathF.Max(eyeFlash, finGlow * 0.4f);
                if (eye > 0.02f) {
                    Vector2 eyePos = SegmentPoint(0, SandseaDirector.EyeInSprite) * BodyScale;
                    CEPortraitDraw.Glow(sb, eyePos, 32f + 46f * eyeFlash, SandseaVfx.FinGlow * (0.75f * eye));
                    if (eyeFlash > 0.05f) {
                        CEPortraitDraw.Star(sb, eyePos, 18f * eyeFlash, Color.White with { A = 0 } * eyeFlash, 2f);
                    }
                }
            }
        }

        /// <summary>前景沙丘压在龙身之后画,埋入沙面的体节自然被沙层遮住</summary>
        private void DrawForegroundDunes(SpriteBatch sb, in CEPortraitFrame frame) {
            Vector2 half = frame.SceneHalf;
            Color top = frame.Dim(SandseaDragonLogTheme.DuneTop);
            Color deep = frame.Dim(SandseaDragonLogTheme.DuneDeep);
            Color crest = frame.Dim(SandseaDragonLogTheme.DuneCrest);

            const float Step = 6f;
            const int Bands = 14;
            for (float x = -half.X; x < half.X; x += Step) {
                float y0 = DuneY(x);
                float h = half.Y - y0 + 4f;
                if (h <= 0f) {
                    continue;
                }
                float bandH = h / Bands;
                for (int b = 0; b < Bands; b++) {
                    float t = b / (float)(Bands - 1);
                    Color c = Color.Lerp(top, deep, t * (0.7f + 0.3f * t));
                    CEPortraitDraw.Fill(sb, new Vector2(x, y0 + b * bandH), new Vector2(Step + 1f, bandH + 1.2f), c);
                }
                CEPortraitDraw.Fill(sb, new Vector2(x, y0 - 1.2f), new Vector2(Step + 1f, 2.2f), crest * 0.78f);
            }

            if (frame.Masked) {
                return;
            }
            //前景沙面细纹与沙砾
            for (int i = 0; i < 28; i++) {
                float hx = CEPortraitDraw.Hash01(i, 6.2f);
                float hy = CEPortraitDraw.Hash01(i, 2.4f);
                float x = -half.X + hx * half.X * 2f;
                float y = DuneY(x) + 10f + hy * (half.Y - SandBaseY - 16f);
                CEPortraitDraw.Fill(sb, new Vector2(x, y), new Vector2(4f + hy * 6f, 1.5f), SandseaDragonLogTheme.DuneDeep * 0.75f);
            }
        }

        private void DrawRoarWave(SpriteBatch sb) {
            if (roarWave <= 0.001f) {
                return;
            }
            float fade = 1f - roarWave;
            float r1 = 22f + 220f * CEBossLogSkin.Ease(roarWave);
            float r2 = 14f + 165f * CEBossLogSkin.Ease(MathHelper.Clamp(roarWave * 1.15f - 0.1f, 0f, 1f));
            CEPortraitDraw.Ellipse(sb, roarOrigin, new Vector2(r1, r1), 0f,
                SandseaVfx.FinGlow with { A = 0 } * (0.55f * fade), 4.5f * fade + 1f, 48, Time * 4f, Color.White with { A = 0 } * (0.6f * fade));
            CEPortraitDraw.Ellipse(sb, roarOrigin, new Vector2(r2, r2), 0f,
                SandseaVfx.SandLight with { A = 0 } * (0.4f * fade), 2.5f * fade + 0.8f, 40);
        }
    }
}
