using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.GameContent;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess
{
    /// <summary>太阳女神弹幕绘制工具(走默认预乘 AlphaBlend,暗层 A>0、发光层 A=0)</summary>
    internal static class SunGoddessFx
    {
        public static readonly Color WhiteHot = new(255, 250, 228);
        public static readonly Color Gold = new(255, 204, 96);
        public static readonly Color Orange = new(255, 132, 40);
        public static readonly Color Amber = new(200, 82, 20);
        public static readonly Color DarkAmber = new(78, 26, 8); //暗琥珀实底(配真透明贴图)

        public static Texture2D Streak => CEUtils.getExtraTex("StreakFire"); //真透明横向光带(发光段自动切StreakGlow)
        public const float StreakBand = 0.25f;
        public static Texture2D StreakGlow => CEUtils.getExtraTex("BasicTrail"); //亮度渐变柔光带(A=0边缘归零)
        public const float StreakGlowBand = 0.42f;
        public static Texture2D Soft => CEUtils.getExtraTex("Glow"); //真透明软圆点
        public static Texture2D Spark => CEUtils.getExtraTex("StarTexture_White"); //真透明四芒星
        public static Texture2D SparkGlow => CEUtils.getExtraTex("StarTexture"); //亮度渐变四芒星(A=0无硬边)
        public static Texture2D Smoke => CEUtils.getExtraTex("Smoke"); //真透明烟团

        /// <summary>发光色(RGB 乘 k,A=0)</summary>
        public static Color Glow(Color c, float k) {
            k = MathHelper.Clamp(k, 0f, 4f);
            return new Color((int)Math.Min(255f, c.R * k), (int)Math.Min(255f, c.G * k), (int)Math.Min(255f, c.B * k), 0);
        }

        /// <summary>预乘实体色</summary>
        public static Color Solid(Color c, float alpha) => c * MathHelper.Clamp(alpha, 0f, 1f);

        /// <summary>拉一段带状贴图(halfWidth 为可见亮带半宽)</summary>
        public static void Segment(Texture2D tex, Vector2 a, Vector2 b, float halfWidth, Color color, float band = StreakBand) {
            Vector2 d = b - a;
            float len = d.Length();
            if (len < 0.5f || halfWidth <= 0f) {
                return;
            }
            //StreakFire非预乘白图在预乘AlphaBlend下会成实心块,按通道分流
            if (tex == Streak) {
                if (color.A == 0) {
                    tex = StreakGlow;
                    band = StreakGlowBand;
                }
                else {
                    tex = Soft;
                    band = 0.55f;
                }
            }
            Vector2 scale = new Vector2(len / tex.Width, halfWidth * 2f / (tex.Height * band));
            Main.spriteBatch.Draw(tex, a - Main.screenPosition, null, color, d.ToRotation(), new Vector2(0f, tex.Height / 2f), scale, SpriteEffects.None, 0f);
        }

        /// <summary>按像素直径中心绘制贴图</summary>
        public static void Dot(Texture2D tex, Vector2 worldPos, Color color, float diameter, float rotation = 0f) {
            if (color.A == 0 && tex == Spark) {
                tex = SparkGlow;
            }
            Main.spriteBatch.Draw(tex, worldPos - Main.screenPosition, null, color, rotation, tex.Size() / 2f, diameter / tex.Width, SpriteEffects.None, 0f);
        }

        public static void Dot(Texture2D tex, Vector2 worldPos, Color color, Vector2 size, float rotation) {
            if (color.A == 0 && tex == Spark) {
                tex = SparkGlow;
            }
            Main.spriteBatch.Draw(tex, worldPos - Main.screenPosition, null, color, rotation, tex.Size() / 2f, size / tex.Size(), SpriteEffects.None, 0f);
        }

        /// <summary>金橙渐变色带(0白热,0.35金,0.7橙,1琥珀)</summary>
        public static Color Band(float t) {
            t = MathHelper.Clamp(t, 0f, 1f);
            if (t < 0.35f) {
                return Color.Lerp(WhiteHot, Gold, t / 0.35f);
            }
            if (t < 0.7f) {
                return Color.Lerp(Gold, Orange, (t - 0.35f) / 0.35f);
            }
            return Color.Lerp(Orange, Amber, (t - 0.7f) / 0.3f);
        }

        public static Texture2D Vanilla(int projectileId) {
            Main.instance.LoadProjectile(projectileId);
            return TextureAssets.Projectile[projectileId].Value;
        }
    }
}
