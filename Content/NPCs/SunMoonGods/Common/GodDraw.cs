using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Common
{
    /// <summary>日月双神绘制工具(进出默认 Deferred/AlphaBlend,发光层走加法批次,黑底贴图仅加法有效)</summary>
    internal static class GodDraw
    {
        private static ColoredVertex[] buffer = new ColoredVertex[256];

        public static Texture2D Glow => CEUtils.getExtraTex("Glow");
        public static Texture2D SoftLight => CEUtils.getExtraTex("light");
        public static Texture2D BloomRing => CEUtils.getExtraTex("BloomRing");
        public static Texture2D Corona => CEUtils.getExtraTex("Corona");
        public static Texture2D Flash => CEUtils.getExtraTex("BrightFlash");
        public static Texture2D Star => CEUtils.getExtraTex("StarTexture");
        public static Texture2D StarSolid => CEUtils.getExtraTex("StarTexture_White");
        public static Texture2D ThinStar => CEUtils.getExtraTex("Star2");
        public static Texture2D Disc => CEUtils.getExtraTex("BasicCircle");
        public static Texture2D SoftLine => CEUtils.getExtraTex("BasicTrailThin"); //黑底柔光线(A=255),仅加法
        public static Texture2D SoftLineAlpha => CEUtils.getExtraTex("Streak2Trans"); //真透明柔光线,暗底用
        public static Texture2D FireStreak => CEUtils.getExtraTex("StreakFire");
        public static Texture2D Spindle => TextureAssets.Extra[98].Value; //原版纺锤光(真透明)

        public const float BloomRingVisible = 0.85f; //可见环带占贴图宽比例

        /// <summary>切换加法 Immediate 批次</summary>
        public static void BeginAdditive() => Main.spriteBatch.UseAdditive();

        /// <summary>切换 NonPremultiplied 直通道批次</summary>
        public static void BeginStraightAlpha() => Main.spriteBatch.UseBlendState(BlendState.NonPremultiplied, SamplerState.LinearClamp);

        public static void End() => CEUtils.ReSetToEndShader();

        /// <summary>加法批次染色(仅缩 RGB、A=255,避免 Color*k 平方衰减)</summary>
        public static Color Add(Color color, float intensity) {
            intensity = MathHelper.Clamp(intensity, 0f, 4f);
            return new Color(
                (int)Math.Min(255f, color.R * intensity),
                (int)Math.Min(255f, color.G * intensity),
                (int)Math.Min(255f, color.B * intensity),
                255);
        }

        /// <summary>直通道染色(RGB 不变,写入 A)</summary>
        public static Color Straight(Color color, float alpha) {
            return new Color(color.R, color.G, color.B, (int)(255f * MathHelper.Clamp(alpha, 0f, 1f)));
        }

        /// <summary>BloomRing 缩放到目标半径</summary>
        public static float RingScale(float radius) => radius * 2f / (BloomRing.Width * BloomRingVisible);

        /// <summary>世界坐标中心绘制贴图</summary>
        public static void Centered(Texture2D tex, Vector2 worldPos, Color color, float rotation, float scale) {
            Main.spriteBatch.Draw(tex, worldPos - Main.screenPosition, null, color, rotation, tex.Size() / 2f, scale, SpriteEffects.None, 0f);
        }

        public static void Centered(Texture2D tex, Vector2 worldPos, Color color, float rotation, Vector2 scale) {
            Main.spriteBatch.Draw(tex, worldPos - Main.screenPosition, null, color, rotation, tex.Size() / 2f, scale, SpriteEffects.None, 0f);
        }

        /// <summary>沿世界坐标折线画三角条(需 Immediate 批次,halfWidth 参数为 0-1 进度)</summary>
        public static void Strip(Texture2D tex, IReadOnlyList<Vector2> points, Func<float, float> halfWidth, Func<float, Color> color,
            float uFrom = 0f, float uTo = 1f) {
            int n = points.Count;
            if (n < 2) {
                return;
            }
            EnsureBuffer(n * 2);
            for (int i = 0; i < n; i++) {
                float t = i / (float)(n - 1);
                Vector2 along = i == 0 ? points[1] - points[0] : i == n - 1 ? points[n - 1] - points[n - 2] : points[i + 1] - points[i - 1];
                Vector2 normal = along.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2);
                float w = halfWidth(t);
                Color c = color(t);
                Vector2 p = points[i] - Main.screenPosition;
                float u = MathHelper.Lerp(uFrom, uTo, t);
                buffer[i * 2] = new ColoredVertex(p + normal * w, c, new Vector3(u, 0f, 1f));
                buffer[i * 2 + 1] = new ColoredVertex(p - normal * w, c, new Vector3(u, 1f, 1f));
            }
            Flush(tex, n * 2);
        }

        /// <summary>两端渐隐直线光带(需加法批次,capFraction 为单端渐隐占比)</summary>
        public static void Line(Vector2 start, Vector2 end, float halfWidth, Color color, float capFraction = 0.12f, Texture2D tex = null) {
            Vector2 diff = end - start;
            float length = diff.Length();
            if (length < 1f || halfWidth <= 0f) {
                return;
            }
            Vector2 dir = diff / length;
            Vector2 normal = dir.RotatedBy(MathHelper.PiOver2) * halfWidth;
            Vector2 s = start - Main.screenPosition;
            EnsureBuffer(8);
            float cap = MathHelper.Clamp(capFraction, 0f, 0.5f);
            WriteCross(0, s, normal, Color.Transparent, 0f);
            WriteCross(2, s + dir * (length * cap), normal, color, cap);
            WriteCross(4, s + dir * (length * (1f - cap)), normal, color, 1f - cap);
            WriteCross(6, s + dir * length, normal, Color.Transparent, 1f);
            Flush(tex ?? SoftLine, 8);
        }

        /// <summary>等宽圆环/圆弧三角条(需 Immediate 批次,arc 为弧度)</summary>
        public static void RingStrip(Texture2D tex, Vector2 center, float radius, float halfWidth, Color color,
            float startAngle = 0f, float arc = MathHelper.TwoPi, int segments = 48, float uRepeat = 1f) {
            if (radius <= 0f || halfWidth <= 0f || segments < 3) {
                return;
            }
            EnsureBuffer((segments + 1) * 2);
            Vector2 c = center - Main.screenPosition;
            for (int i = 0; i <= segments; i++) {
                float t = i / (float)segments;
                Vector2 dir = (startAngle + arc * t).ToRotationVector2();
                buffer[i * 2] = new ColoredVertex(c + dir * (radius + halfWidth), color, new Vector3(t * uRepeat, 0f, 1f));
                buffer[i * 2 + 1] = new ColoredVertex(c + dir * (radius - halfWidth), color, new Vector3(t * uRepeat, 1f, 1f));
            }
            Flush(tex, (segments + 1) * 2);
        }

        private static void WriteCross(int index, Vector2 center, Vector2 normal, Color color, float u) {
            buffer[index] = new ColoredVertex(center + normal, color, new Vector3(u, 0f, 1f));
            buffer[index + 1] = new ColoredVertex(center - normal, color, new Vector3(u, 1f, 1f));
        }

        private static void EnsureBuffer(int count) {
            if (buffer.Length < count) {
                buffer = new ColoredVertex[Math.Max(count, buffer.Length * 2)];
            }
        }

        private static void Flush(Texture2D tex, int vertexCount) {
            GraphicsDevice gd = Main.graphics.GraphicsDevice;
            gd.Textures[0] = tex;
            gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, buffer, 0, vertexCount - 2);
        }

        public static float EaseOut(float t) {
            t = MathHelper.Clamp(t, 0f, 1f);
            return 1f - (1f - t) * (1f - t);
        }

        public static float EaseIn(float t) {
            t = MathHelper.Clamp(t, 0f, 1f);
            return t * t;
        }

        public static float Smooth(float t) {
            t = MathHelper.Clamp(t, 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        /// <summary>区间线性归一到 0..1</summary>
        public static float Span(float value, float from, float to) => Utils.GetLerpValue(from, to, value, true);
    }
}