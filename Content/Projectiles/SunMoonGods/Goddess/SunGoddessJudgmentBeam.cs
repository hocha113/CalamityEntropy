using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess;
using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using CalamityEntropy.Content.Projectiles.VoidDestroyer;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess
{
    /// <summary>
    /// 烈日裁决的垂直巨光束:以本体为中心上下各伸 3000,可见宽 320、判定宽 220,持续 6 秒再用 0.5 秒收束
    /// 画在 NPC 之后:身后一圈太阳轮廓 → 符文环背面 → 暗鞘 → 三层梯形光束(橙焰、金身、白热芯)→ 两侧上卷的金焰 → 符文环正面
    /// ai[0] 本体下标;localAI[0] 存活帧
    /// </summary>
    public class SunGoddessJudgmentBeam : GodHostileProjectile
    {
        public override string Texture => "CalamityEntropy/Assets/Extra/Glow";
        public override GodKind Kind => GodKind.Sun;
        public override int DefaultTimeLeft => SunDirector.JudgmentBeamFrames + SunDirector.JudgmentEndFrames;

        /// <summary>四层倾斜符文环:相对本体的高度、横半径、倾角、字符转速</summary>
        private static readonly Vector4[] Rings = {
            new(-820f, 360f, 0.10f, 0.6f),
            new(-300f, 300f, -0.08f, -0.8f),
            new(260f, 340f, 0.06f, 0.7f),
            new(780f, 400f, -0.11f, -0.5f),
        };
        /// <summary>符文环纵横比,越小越像从侧上方看过去</summary>
        private const float RingFlatten = 0.2f;
        private const int RingSegments = 64;
        private const int GlyphsPerRing = 28;
        /// <summary>字符笔画,单位长度是半个字高:每个 Vector4 是一笔的起点与终点</summary>
        private static readonly Vector4[][] Glyphs = {
            new Vector4[] { new(0f, -1f, 0f, 1f), new(-0.7f, -0.5f, 0.7f, -0.5f) },
            new Vector4[] { new(-0.6f, -1f, 0.6f, 1f), new(0.6f, -1f, -0.6f, 1f) },
            new Vector4[] { new(-0.7f, -1f, -0.7f, 1f), new(-0.7f, 0f, 0.7f, 0f), new(0.7f, -1f, 0.7f, 1f) },
            new Vector4[] { new(0f, -1f, 0.7f, 0f), new(0.7f, 0f, 0f, 1f), new(0f, 1f, -0.7f, 0f), new(-0.7f, 0f, 0f, -1f) },
            new Vector4[] { new(-0.7f, -1f, 0.7f, -1f), new(0f, -1f, 0f, 1f), new(-0.5f, 1f, 0.5f, 1f) },
            new Vector4[] { new(-0.7f, 1f, 0f, -1f), new(0f, -1f, 0.7f, 1f), new(-0.4f, 0.2f, 0.4f, 0.2f) },
        };
        private const float GlyphHalfHeight = 11f;

        private float Age => Projectile.localAI[0];

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = (int)SunDirector.JudgmentBeamReach + 1000;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 40;
            Projectile.height = 40;
            Projectile.hide = true;
        }

        public override void AI() {
            NPC owner = OwnerNpc<SunGoddess>(Projectile.ai[0]);
            if (owner == null) {
                Projectile.Kill();
                return;
            }
            Projectile.localAI[0]++;
            Projectile.Center = owner.Center;
            Projectile.velocity = Vector2.Zero;
            float env = Envelope();
            if (Main.dedServ || env <= 0.01f) {
                return;
            }
            float top = Main.screenPosition.Y - 200f;
            float bottom = Main.screenPosition.Y + Main.screenHeight + 200f;
            for (float y = Math.Max(top, Projectile.Center.Y - SunDirector.JudgmentBeamReach); y < Math.Min(bottom, Projectile.Center.Y + SunDirector.JudgmentBeamReach); y += 80f) {
                Lighting.AddLight(new Vector2(Projectile.Center.X, y), 1.6f * env, 1.2f * env, 0.5f * env);
            }
            //两侧边缘往上飘的金屑
            for (int i = 0; i < 3; i++) {
                int side = Main.rand.NextBool() ? 1 : -1;
                Vector2 pos = new Vector2(Projectile.Center.X + side * SunDirector.JudgmentBeamWidth * Main.rand.NextFloat(0.35f, 0.55f) * env, Main.rand.NextFloat(top, bottom));
                Dust d = Dust.NewDustPerfect(pos, DustID.GoldFlame, new Vector2(side * Main.rand.NextFloat(0.5f, 2f), -Main.rand.NextFloat(4f, 10f)), 0, default, Main.rand.NextFloat(1f, 1.6f));
                d.noGravity = true;
            }
        }

        /// <summary>宽度包络:开头 12 帧长满,末 30 帧收束</summary>
        private float Envelope() {
            float grow = GodEase(Age / SunDirector.JudgmentGrowFrames);
            float end = MathHelper.Clamp(Projectile.timeLeft / (float)SunDirector.JudgmentEndFrames, 0f, 1f);
            return grow * end;
        }

        public override bool? CanDamage() => Age >= SunDirector.JudgmentGrowFrames && Projectile.timeLeft > SunDirector.JudgmentEndFrames ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            Vector2 reach = new Vector2(0f, SunDirector.JudgmentBeamReach);
            float point = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center - reach, Projectile.Center + reach,
                SunDirector.JudgmentHitWidth, ref point);
        }

        public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) {
            behindNPCs.Add(index);
        }

        public override bool PreDraw(ref Color lightColor) {
            float env = Envelope();
            if (env <= 0.01f) {
                return false;
            }
            Vector2 c = Projectile.Center;
            float time = Main.GlobalTimeWrappedHourly;
            float width = SunDirector.JudgmentBeamWidth;
            Vector2 top = c - new Vector2(0f, SunDirector.JudgmentBeamReach);
            Vector2 bottom = c + new Vector2(0f, SunDirector.JudgmentBeamReach);

            DrawSunOutline(c, env, time);
            DrawRings(c, env, time, false);

            //暗鞘垫底,光束在亮背景上才不会冲成一条白线
            if (VDBeamDraw.BeginTapered(new Color(70, 24, 6), new Color(110, 40, 10), 0.5f * env, 0f, BlendState.AlphaBlend)) {
                VDBeamDraw.TaperedQuad(top, bottom, width * 1.3f, width * 1.3f, env, 0f, 0f, 0.02f, 0.02f);
                VDBeamDraw.EndTapered();
            }
            DrawLayer(top, bottom, width, SunGoddessFx.Orange, SunGoddessFx.Gold, 0.9f * env, env, 1.3f);
            DrawLayer(top, bottom, width * 0.6f, SunGoddessFx.Gold, SunGoddessFx.WhiteHot, env, env, 4.1f);
            DrawLayer(top, bottom, width * 0.24f, SunGoddessFx.WhiteHot, SunGoddessFx.WhiteHot, env, env, 7.7f);

            DrawFlames(c, width, env, time);
            SunGoddessFx.Dot(SunGoddessFx.Soft, c, SunGoddessFx.Glow(SunGoddessFx.WhiteHot, 0.7f * env), 520f * env);
            DrawRings(c, env, time, true);
            return false;
        }

        private static void DrawLayer(Vector2 top, Vector2 bottom, float width, Color color, Color core, float opacity, float env, float seed) {
            if (VDBeamDraw.BeginTapered(color, core, opacity, seed)) {
                VDBeamDraw.TaperedQuad(top, bottom, width, width, env, 0f, 0f, 0.02f, 0.02f);
                VDBeamDraw.EndTapered();
            }
            else {
                VDBeamDraw.DrawTapered(top, bottom, width, width, color, core, env, opacity, seed, false, 0f, 0f, 0.02f, 0.02f);
            }
        }

        /// <summary>本体身后的太阳轮廓:两层光环、日冕、一圈两端收尖的长短光芒</summary>
        private static void DrawSunOutline(Vector2 c, float env, float time) {
            float radius = 260f * env;
            Texture2D ring = CEUtils.getExtraTex("BloomRing");
            Texture2D corona = CEUtils.getExtraTex("Corona");
            GodDraw.BeginAdditive();
            GodDraw.Centered(corona, c, GodDraw.Add(SunGoddessFx.Orange, 0.5f * env), time * 0.2f, radius * 3.4f / corona.Width);
            GodDraw.Centered(ring, c, GodDraw.Add(SunGoddessFx.Gold, 0.9f * env), 0f, radius * 2.6f / ring.Width);
            GodDraw.Centered(ring, c, GodDraw.Add(SunGoddessFx.Orange, 0.6f * env), 0f, radius * 3.1f / ring.Width);
            for (int i = 0; i < 24; i++) {
                bool major = i % 2 == 0;
                Vector2 dir = (time * 0.15f + MathHelper.TwoPi * i / 24f).ToRotationVector2();
                float length = (major ? 145f : 82f) * env;
                Vector2 a = c + dir * radius * 1.04f;
                Vector2 b = a + dir * length;
                GodDraw.Line(a, b, major ? 7.5f : 4.5f, GodDraw.Add(SunGoddessFx.Orange, 0.55f * env), 0.45f);
                GodDraw.Line(a, b, major ? 3.2f : 2f, GodDraw.Add(SunGoddessFx.Gold, 0.85f * env), 0.45f);
            }
            GodDraw.End();
        }

        private const int FlamePoints = 10;
        private static readonly Vector2[] flamePts = new Vector2[FlamePoints];
        private static readonly Vector2[] ringArcPts = new Vector2[RingSegments / 2 + 1];

        /// <summary>两侧上卷的弧形焰舌与光束内渐隐上行的亮丝,使用加法 Wrap 三角条两端收尖</summary>
        private static void DrawFlames(Vector2 c, float width, float env, float time) {
            float span = SunDirector.JudgmentBeamReach * 2f;
            float screenTop = Main.screenPosition.Y - 600f;
            float screenBottom = Main.screenPosition.Y + Main.screenHeight + 600f;
            const int tongues = 12;
            Texture2D fire = GodDraw.FireStreak;
            Texture2D soft = GodDraw.SoftLine;

            Main.spriteBatch.UseBlendState(BlendState.Additive, SamplerState.LinearWrap);
            for (int k = 0; k < tongues; k++) {
                float y = c.Y - SunDirector.JudgmentBeamReach + (k * span / tongues - time * 900f) % span;
                if (y < c.Y - SunDirector.JudgmentBeamReach) {
                    y += span;
                }
                if (y < screenTop || y > screenBottom) {
                    continue;
                }
                float scroll = time * 3.2f + k * 0.73f;
                for (int side = -1; side <= 1; side += 2) {
                    float baseX = c.X + side * width * 0.34f * env;
                    float swayPhase = time * 5.2f + k * 1.9f + side * 1.1f;
                    for (int i = 0; i < FlamePoints; i++) {
                        float t = i / (float)(FlamePoints - 1);
                        float curl = MathF.Sin(t * MathHelper.Pi) * width * 0.14f * env;
                        float wave = MathF.Sin(t * MathHelper.TwoPi + swayPhase) * width * 0.045f * env;
                        flamePts[i] = new Vector2(baseX + side * curl + wave, y - t * 440f);
                    }
                    //StreakFire 仅中段有火,半宽按约 3 倍放大,两端正弦收尖无平切
                    GodDraw.Strip(fire, flamePts, t => 54f * env * MathF.Sin(t * MathHelper.Pi),
                        t => GodDraw.Add(SunGoddessFx.Orange, 0.75f * env * MathF.Sin(t * MathHelper.Pi)), -scroll, 2.2f - scroll);
                    GodDraw.Strip(fire, flamePts, t => 24f * env * MathF.Sin(t * MathHelper.Pi),
                        t => GodDraw.Add(SunGoddessFx.Gold, 0.8f * env * MathF.Sin(t * MathHelper.Pi)), -scroll * 1.3f, 2.6f - scroll * 1.3f);
                }
                float inner = MathF.Sin(k * 2.3f + time * 1.2f) * width * 0.18f * env;
                for (int i = 0; i < FlamePoints; i++) {
                    float t = i / (float)(FlamePoints - 1);
                    float drift = MathF.Sin(t * MathHelper.TwoPi + time * 6f + k) * width * 0.03f * env;
                    flamePts[i] = new Vector2(c.X + inner + drift, y + 260f - t * 520f);
                }
                GodDraw.Strip(soft, flamePts, t => 8f * env * MathF.Sin(t * MathHelper.Pi),
                    t => GodDraw.Add(SunGoddessFx.WhiteHot, 0.45f * env * MathF.Sin(t * MathHelper.Pi)));
            }
            GodDraw.End();
        }

        /// <summary>
        /// 倾斜符文环:内外两道连续椭圆柔光线夹一圈笔画字符,椭圆下半(sin &gt; 0)算朝向镜头的一面
        /// front 为 false 只画背面且压暗,光束之后再画正面
        /// </summary>
        private static void DrawRings(Vector2 c, float env, float time, bool front) {
            Texture2D soft = GodDraw.SoftLine;
            GodDraw.BeginAdditive();
            int halfSegs = RingSegments / 2;
            float startPhi = front ? 0f : MathHelper.Pi;
            for (int r = 0; r < Rings.Length; r++) {
                Vector4 ring = Rings[r];
                Vector2 center = c + new Vector2(0f, ring.X + 18f * MathF.Sin(time * 1.3f + r * 2.1f));
                float a = ring.Y * (0.6f + 0.4f * env);
                float b = a * RingFlatten;
                float tilt = ring.Z;
                float shown = env * GodEase(env * 1.5f - r * 0.12f);
                if (shown <= 0.01f) {
                    continue;
                }
                Color lineCol = GodDraw.Add(SunGoddessFx.Gold, (front ? 0.85f : 0.35f) * shown);
                for (int line = 0; line < 2; line++) {
                    float scale = line == 0 ? 1f : 0.86f;
                    for (int i = 0; i <= halfSegs; i++) {
                        float phi = startPhi + MathHelper.Pi * i / halfSegs;
                        ringArcPts[i] = Ellipse(center, a * scale, b * scale, tilt, phi);
                    }
                    GodDraw.Strip(soft, ringArcPts, _ => 2.6f, _ => lineCol);
                }
                for (int j = 0; j < GlyphsPerRing; j++) {
                    float phi = MathHelper.TwoPi * j / GlyphsPerRing + time * ring.W * 0.4f;
                    float depth = MathF.Sin(phi);
                    if (depth > 0f != front) {
                        continue;
                    }
                    Vector2 at = Ellipse(center, a * 0.93f, b * 0.93f, tilt, phi);
                    float size = GlyphHalfHeight * (0.7f + 0.3f * (depth + 1f) * 0.5f);
                    Color color = GodDraw.Add(front ? SunGoddessFx.WhiteHot : SunGoddessFx.Gold, (front ? 0.9f : 0.32f) * shown);
                    foreach (Vector4 stroke in Glyphs[(j * 5 + r * 3) % Glyphs.Length]) {
                        Vector2 s = at + new Vector2(stroke.X, stroke.Y) * size;
                        Vector2 e = at + new Vector2(stroke.Z, stroke.W) * size;
                        GodDraw.Line(s, e, 2f, color, 0.15f);
                    }
                }
            }
            GodDraw.End();
        }

        private static Vector2 Ellipse(Vector2 center, float a, float b, float tilt, float phi)
            => center + new Vector2(a * MathF.Cos(phi), b * MathF.Sin(phi)).RotatedBy(tilt);

        private static float GodEase(float t) {
            t = MathHelper.Clamp(t, 0f, 1f);
            return 1f - (1f - t) * (1f - t);
        }
    }
}
