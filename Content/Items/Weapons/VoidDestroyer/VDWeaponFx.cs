using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.NPCs.VoidDestroyer;
using CalamityEntropy.Core.Graphics;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Utilities;

namespace CalamityEntropy.Content.Items.Weapons.VoidDestroyer
{
    /// <summary>手持贴图锚点换算(Pivot 为贴图像素握点,翻转时镜像原点与局部点)</summary>
    public struct HeldSprite
    {
        public Texture2D Texture;
        public Vector2 World;
        public Vector2 Pivot;
        public float Rotation;
        public SpriteEffects Effects;
        public float Scale;

        public bool FlipH => (Effects & SpriteEffects.FlipHorizontally) != 0;
        public bool FlipV => (Effects & SpriteEffects.FlipVertically) != 0;

        public Vector2 Origin => new Vector2(FlipH ? Texture.Width - Pivot.X : Pivot.X, FlipV ? Texture.Height - Pivot.Y : Pivot.Y);

        /// <summary>贴图内一点的世界坐标</summary>
        public Vector2 ToWorld(Vector2 texPoint) {
            Vector2 d = texPoint - Pivot;
            if (FlipH) {
                d.X = -d.X;
            }
            if (FlipV) {
                d.Y = -d.Y;
            }
            return World + (d * Scale).RotatedBy(Rotation);
        }

        public void Draw(Color color) {
            Main.spriteBatch.Draw(Texture, World - Main.screenPosition, null, color, Rotation, Origin, Scale, Effects, 0f);
        }

        public void Draw(Texture2D tex, Color color) {
            Main.spriteBatch.Draw(tex, World - Main.screenPosition, null, color, Rotation, Origin, Scale, Effects, 0f);
        }

        /// <summary>局部区域绘制(对齐整图锚点,供局部发光层用)</summary>
        public void DrawPart(Texture2D tex, Rectangle src, Color color) {
            float x0 = FlipH ? Texture.Width - (src.X + src.Width) : src.X;
            float y0 = FlipV ? Texture.Height - (src.Y + src.Height) : src.Y;
            Main.spriteBatch.Draw(tex, World - Main.screenPosition, src, color, Rotation, Origin - new Vector2(x0, y0), Scale, Effects, 0f);
        }

        /// <summary>沿贴图轴线持握的长物(axisAngle 为握点到尖端角,facing&lt;0 水平翻转)</summary>
        public static HeldSprite Along(Texture2D tex, Vector2 pivot, float axisAngle, Vector2 world, float aimRotation, int facing, float scale = 1f) {
            bool left = facing < 0;
            float shown = left ? MathHelper.Pi - axisAngle : axisAngle;
            return new HeldSprite {
                Texture = tex,
                World = world,
                Pivot = pivot,
                Rotation = aimRotation - shown,
                Effects = left ? SpriteEffects.FlipHorizontally : SpriteEffects.None,
                Scale = scale
            };
        }

        /// <summary>横向枪械(贴图朝右,facing&lt;0 垂直翻转)</summary>
        public static HeldSprite Gun(Texture2D tex, Vector2 pivot, Vector2 world, float rotation, int facing, float scale = 1f) {
            bool left = facing < 0;
            return new HeldSprite {
                Texture = tex,
                World = world,
                Pivot = pivot,
                Rotation = rotation,
                Effects = left ? SpriteEffects.FlipVertically : SpriteEffects.None,
                Scale = scale
            };
        }
    }

    /// <summary>驱逐舰武器共用加法绘制件;调用前须 <see cref="BeginAdditive"/>,结束调 <see cref="End"/></summary>
    public static class VDWeaponFx
    {
        private static ColoredVertex[] strip = new ColoredVertex[64];

        public static Texture2D Trail => CEExtraAssets.BasicTrail ?? CEUtils.getExtraTex("BasicTrail");
        public static Texture2D GlowTex => CEExtraAssets.Glow ?? CEUtils.getExtraTex("Glow");
        public static Texture2D RingTex => CEExtraAssets.BloomRing ?? CEUtils.getExtraTex("BloomRing");

        public static void BeginAdditive() => Main.spriteBatch.UseAdditive();

        public static void End() => CEUtils.ReSetToEndShader();

        /// <summary>按可见半径绘 Glow(加法批次内调用)</summary>
        public static void Glow(Vector2 world, Color color, float radius) {
            Texture2D tex = GlowTex;
            Main.spriteBatch.Draw(tex, world - Main.screenPosition, null, color, 0f, tex.Size() / 2f, radius * 2f / tex.Width, SpriteEffects.None, 0f);
        }

        /// <summary>沿方向拉伸绘椭圆 Glow(加法批次内调用)</summary>
        public static void GlowStretched(Vector2 world, Color color, float rotation, float length, float width) {
            Texture2D tex = GlowTex;
            Main.spriteBatch.Draw(tex, world - Main.screenPosition, null, color, rotation, tex.Size() / 2f, new Vector2(length / tex.Width, width / tex.Height), SpriteEffects.None, 0f);
        }

        /// <summary>按环半径等比绘 BloomRing(环中线约0.38倍边长,加法批次)</summary>
        public static void Ring(Vector2 world, Color color, float radius) {
            Texture2D tex = RingTex;
            Main.spriteBatch.Draw(tex, world - Main.screenPosition, null, color, 0f, tex.Size() / 2f, radius / (tex.Width * 0.38f), SpriteEffects.None, 0f);
        }

        /// <summary>沿点列绘加法顶点带(进度0→1取宽与色,须在 <see cref="BeginAdditive"/> 内调用)</summary>
        public static void Ribbon(IList<Vector2> points, Func<float, float> width, Func<float, Color> color, Texture2D tex = null) {
            int n = points.Count;
            if (n < 2) {
                return;
            }
            if (strip.Length < n * 2) {
                strip = new ColoredVertex[n * 2 + 16];
            }
            for (int i = 0; i < n; i++) {
                Vector2 prev = points[Math.Max(i - 1, 0)];
                Vector2 next = points[Math.Min(i + 1, n - 1)];
                Vector2 tangent = (next - prev).SafeNormalize(Vector2.UnitX);
                Vector2 normal = new Vector2(-tangent.Y, tangent.X);
                float t = i / (float)(n - 1);
                float half = width(t) * 0.5f;
                Color c = color(t);
                Vector2 p = points[i] - Main.screenPosition;
                strip[i * 2] = new ColoredVertex(p + normal * half, c, new Vector3(t, 0f, 1f));
                strip[i * 2 + 1] = new ColoredVertex(p - normal * half, c, new Vector3(t, 1f, 1f));
            }
            GraphicsDevice gd = Main.instance.GraphicsDevice;
            gd.Textures[0] = tex ?? Trail;
            gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, strip, 0, n * 2 - 2);
        }

        /// <summary>两点间锥形曳光(头宽亮尾细淡)</summary>
        public static void Streak(Vector2 head, Vector2 tail, float width, Color headColor, Color tailColor) {
            pair[0] = head;
            pair[1] = Vector2.Lerp(head, tail, 0.35f);
            pair[2] = tail;
            Ribbon(pair, t => width * (1f - t * 0.85f), t => Color.Lerp(headColor, tailColor, t) * (1f - t));
        }

        private static readonly Vector2[] pair = new Vector2[3];

        /// <summary>生成 a→b 锯齿电弧(中段正弦包络抖动,jitter 单位 px)</summary>
        public static void BuildArc(List<Vector2> into, Vector2 a, Vector2 b, int segments, float jitter, UnifiedRandom rand) {
            into.Clear();
            Vector2 d = b - a;
            float len = d.Length();
            Vector2 n = len > 0.01f ? new Vector2(-d.Y, d.X) / len : Vector2.UnitY;
            for (int i = 0; i <= segments; i++) {
                float t = i / (float)segments;
                float env = MathF.Sin(t * MathHelper.Pi);
                float off = i == 0 || i == segments ? 0f : rand.NextFloat(-1f, 1f) * jitter * env;
                into.Add(a + d * t + n * off);
            }
        }

        /// <summary>绘电弧(宽色晕+细白芯,须在加法批次内调用)</summary>
        public static void DrawArc(IList<Vector2> points, Color glow, Color core, float width, float opacity) {
            if (opacity <= 0.01f) {
                return;
            }
            Ribbon(points, _ => width * 3.2f, _ => glow * (0.55f * opacity));
            Ribbon(points, _ => width, _ => core * opacity);
        }
    }

    /// <summary>等离子球:主体走 VDPlasmaOrb(AlphaBlend),叠加加法电丝与外跃电弧</summary>
    public class PlasmaBall
    {
        public const int MaxFilaments = 6;
        /// <summary>球壳归一半径(uRadius),壳外为辉光</summary>
        public const float OrbShellRadius = 0.6f;
        public static readonly Color Deep = new Color(22, 6, 46);

        private readonly float[] endAngle = new float[MaxFilaments];
        private readonly float[] drift = new float[MaxFilaments];
        private readonly List<Vector2>[] filaments = new List<Vector2>[MaxFilaments];
        private readonly List<Vector2> leap = new List<Vector2>();
        private readonly float seed;
        private float leapLife;
        private int frame;

        public PlasmaBall() {
            for (int i = 0; i < MaxFilaments; i++) {
                filaments[i] = new List<Vector2>();
                endAngle[i] = i * MathHelper.TwoPi / MaxFilaments + Main.rand.NextFloat(-0.3f, 0.3f);
                drift[i] = Main.rand.NextFloat(-0.08f, 0.08f);
            }
            seed = Main.rand.NextFloat(10f);
        }

        /// <summary>每帧更新电丝与外跃电弧(仅客户端,charge 0-1)</summary>
        public void Update(float charge) {
            frame++;
            for (int i = 0; i < MaxFilaments; i++) {
                endAngle[i] += drift[i];
                if (Main.rand.NextBool(40)) {
                    drift[i] = Main.rand.NextFloat(-0.08f, 0.08f);
                }
            }
            if (frame % 3 == 0) {
                for (int i = 0; i < MaxFilaments; i++) {
                    Vector2 end = endAngle[i].ToRotationVector2() * Main.rand.NextFloat(0.9f, 1f);
                    VDWeaponFx.BuildArc(filaments[i], CEUtils.randomPointInCircle(0.12f), end, 5, 0.22f, Main.rand);
                }
            }
            leapLife -= 1f;
            if (leapLife <= 0f && Main.rand.NextFloat() < 0.04f + 0.2f * charge) {
                float a = Main.rand.NextFloat(MathHelper.TwoPi);
                Vector2 from = a.ToRotationVector2();
                Vector2 to = (a + Main.rand.NextFloat(-0.6f, 0.6f)).ToRotationVector2() * Main.rand.NextFloat(1.35f, 1.9f);
                VDWeaponFx.BuildArc(leap, from, to, 4, 0.25f, Main.rand);
                leapLife = 4f;
            }
        }

        /// <summary>绘等离子球(radius 单位 px,进出保持 Deferred/AlphaBlend)</summary>
        public void Draw(Vector2 center, float radius, float charge, float opacity, Color main, Color core) {
            if (opacity <= 0.01f || radius < 1f) {
                return;
            }
            float flicker = 0.92f + 0.08f * MathF.Sin(frame * 0.9f) * MathF.Sin(frame * 0.37f);
            DrawBody(center, radius, charge, opacity, main, core);

            VDWeaponFx.BeginAdditive();
            int count = 2 + (int)((MaxFilaments - 2) * charge);
            float w = MathHelper.Clamp(radius * 0.045f, 1f, 2f);
            for (int i = 0; i < count; i++) {
                var f = filaments[i];
                if (f.Count < 2) {
                    continue;
                }
                scratchList.Clear();
                foreach (Vector2 p in f) {
                    scratchList.Add(center + p * radius);
                }
                VDWeaponFx.DrawArc(scratchList, main, core, w, opacity * (0.55f + 0.35f * flicker));
                VDWeaponFx.Glow(scratchList[^1], core * (0.5f * opacity), w * 3.5f);
            }
            if (leapLife > 0f && leap.Count > 1) {
                scratchList.Clear();
                foreach (Vector2 p in leap) {
                    scratchList.Add(center + p * radius);
                }
                VDWeaponFx.DrawArc(scratchList, main, core, w * 0.9f, opacity * (leapLife / 4f));
            }
            VDWeaponFx.End();
        }

        /// <summary>VDPlasmaOrb 主体绘制(着色器缺失时回退 Glow+Ring)</summary>
        private void DrawBody(Vector2 center, float radius, float charge, float opacity, Color main, Color core) {
            Effect fx = CEEffectAssets.VDPlasmaOrb?.Value;
            Texture2D glow = VDWeaponFx.GlowTex;
            if (fx == null) {
                Main.spriteBatch.Draw(glow, center - Main.screenPosition, null, Deep * (0.75f * opacity), 0f, glow.Size() / 2f, radius * 2.5f / glow.Width, SpriteEffects.None, 0f);
                VDWeaponFx.BeginAdditive();
                VDWeaponFx.Glow(center, main * (0.35f * opacity), radius * 2.2f);
                VDWeaponFx.Ring(center, main * (0.65f * opacity), radius);
                VDWeaponFx.Glow(center, core * (0.85f * opacity), radius * (0.42f + 0.1f * charge));
                VDWeaponFx.End();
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
            fx.Parameters["uOpacity"]?.SetValue(opacity);
            fx.Parameters["uRadius"]?.SetValue(OrbShellRadius);
            fx.Parameters["uSeed"]?.SetValue(seed);
            fx.Parameters["uColorMain"]?.SetValue(main.ToVector3());
            fx.Parameters["uColorCore"]?.SetValue(core.ToVector3());
            fx.Parameters["uColorDeep"]?.SetValue(Deep.ToVector3());
            fx.CurrentTechnique.Passes[0].Apply();
            Texture2D white = CEExtraAssets.white ?? CEUtils.getExtraTex("white");
            float half = radius / OrbShellRadius;
            Main.spriteBatch.Draw(white, center - Main.screenPosition, null, Color.White, 0f, white.Size() / 2f, half * 2f / white.Width, SpriteEffects.None, 0f);
            Main.spriteBatch.ExitShaderRegion();
            gd.Textures[1] = null;
            gd.Textures[2] = null;
        }

        private readonly List<Vector2> scratchList = new List<Vector2>(16);
    }
}
