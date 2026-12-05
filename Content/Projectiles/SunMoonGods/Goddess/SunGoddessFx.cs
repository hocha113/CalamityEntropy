using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.GameContent;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess
{
    /// <summary>
    /// 太阳女神弹幕的绘制小件,全部画在原版默认的预乘 AlphaBlend 批次里,不切批次
    /// 实体暗层用 A > 0 的颜色(正午亮天上靠它出轮廓),发光层用 A = 0 的颜色(预乘混合下等于加色)
    /// 黑底贴图只能走发光色,暗层只能用真透明贴图
    /// </summary>
    internal static class SunGoddessFx
    {
        public static readonly Color WhiteHot = new(255, 250, 228);
        public static readonly Color Gold = new(255, 204, 96);
        public static readonly Color Orange = new(255, 132, 40);
        public static readonly Color Amber = new(200, 82, 20);
        /// <summary>暗琥珀实底,只配真透明贴图</summary>
        public static readonly Color DarkAmber = new(78, 26, 8);

        /// <summary>真透明横向光带,沿 X 均匀,亮带约占高度的 1/4</summary>
        public static Texture2D Streak => CEUtils.getExtraTex("StreakFire");
        public const float StreakBand = 0.25f;
        /// <summary>真透明软圆点</summary>
        public static Texture2D Soft => CEUtils.getExtraTex("Glow");
        /// <summary>真透明四芒星</summary>
        public static Texture2D Spark => CEUtils.getExtraTex("StarTexture_White");
        /// <summary>真透明烟团,金雾用</summary>
        public static Texture2D Smoke => CEUtils.getExtraTex("Smoke");

        /// <summary>发光色:RGB 乘强度,A 写 0</summary>
        public static Color Glow(Color c, float k) {
            k = MathHelper.Clamp(k, 0f, 4f);
            return new Color((int)Math.Min(255f, c.R * k), (int)Math.Min(255f, c.G * k), (int)Math.Min(255f, c.B * k), 0);
        }

        /// <summary>实体色:预乘,整体乘不透明度</summary>
        public static Color Solid(Color c, float alpha) => c * MathHelper.Clamp(alpha, 0f, 1f);

        /// <summary>从 a 到 b 拉一段带状贴图,halfWidth 是可见亮带的半宽</summary>
        public static void Segment(Texture2D tex, Vector2 a, Vector2 b, float halfWidth, Color color, float band = StreakBand) {
            Vector2 d = b - a;
            float len = d.Length();
            if (len < 0.5f || halfWidth <= 0f) {
                return;
            }
            Vector2 scale = new Vector2(len / tex.Width, halfWidth * 2f / (tex.Height * band));
            Main.spriteBatch.Draw(tex, a - Main.screenPosition, null, color, d.ToRotation(), new Vector2(0f, tex.Height / 2f), scale, SpriteEffects.None, 0f);
        }

        /// <summary>中心对齐画一张贴图,scale 按像素直径给</summary>
        public static void Dot(Texture2D tex, Vector2 worldPos, Color color, float diameter, float rotation = 0f) {
            Main.spriteBatch.Draw(tex, worldPos - Main.screenPosition, null, color, rotation, tex.Size() / 2f, diameter / tex.Width, SpriteEffects.None, 0f);
        }

        public static void Dot(Texture2D tex, Vector2 worldPos, Color color, Vector2 size, float rotation) {
            Main.spriteBatch.Draw(tex, worldPos - Main.screenPosition, null, color, rotation, tex.Size() / 2f, size / tex.Size(), SpriteEffects.None, 0f);
        }

        /// <summary>金橙色带上取色:0 白热芯,0.35 金,0.7 橙,1 琥珀</summary>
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
