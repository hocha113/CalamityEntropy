using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage;
using CalamityEntropy.Content.Projectiles.Prophet;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Sage
{
    /// <summary>
    /// 先知预言之眼激光的深蓝版:渐亮、追踪转向、把玩家往眼前吸与灵魂紊乱都继承先知,伤害取接触的 100%
    /// 绘制照原版三层顺序重画:深蓝宽底带 → 着色器滚动的电蓝中带 → 冰白芯带,头部 48 个点按四分之一正弦收尖
    /// </summary>
    public class SageFableEye : FableEye, ISageProjectile
    {
        public override string Texture => "CalamityEntropy/Content/Projectiles/Prophet/FableEye";

        /// <summary>三层带的半宽,与原版一致</summary>
        private const float OuterHalfWidth = 120f;
        private const float InnerHalfWidth = 54f;
        private const int TaperPoints = 48;
        /// <summary>着色器的纵向滚动速度,原版每帧 0.036</summary>
        private const float ScrollRate = 0.036f;
        private static readonly Color OuterColor = new Color(20, 40, 150);
        private static readonly Color MidColor = new Color(60, 120, 255);
        private static readonly Color CoreColor = new Color(214, 228, 255);
        private static readonly Color EyeTint = new Color(190, 210, 255);

        private float scroll;
        private readonly List<ColoredVertex> vertices = new();

        public override bool PreDraw(ref Color lightColor) {
            scroll += ScrollRate;
            List<Vector2> points = getSamplePoints();
            points.Insert(0, Projectile.Center - Projectile.velocity);
            Texture2D eye = TextureAssets.Projectile[Type].Value;
            Main.EntitySpriteDraw(eye, Projectile.Center - Main.screenPosition, null, EyeTint * w, 0f, eye.Size() * 0.5f, Projectile.scale, SpriteEffects.None);

            Main.spriteBatch.End();
            Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Additive, SamplerState.LinearWrap, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
            DrawBand(points, CEExtraAssets.MegaStreakBacking2, OuterHalfWidth, OuterColor, 0f, false);

            Main.spriteBatch.End();
            Effect effect = CEEffectAssets.fableeyelaser;
            effect.Parameters["yofs"].SetValue(scroll);
            Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Additive, SamplerState.LinearWrap, DepthStencilState.None, RasterizerState.CullNone, effect, Main.GameViewMatrix.TransformationMatrix);
            effect.CurrentTechnique.Passes["fableeyelaser"].Apply();
            DrawBand(points, CEExtraAssets.TurbulentNoise, InnerHalfWidth, MidColor * 0.66f, -Main.GlobalTimeWrappedHourly, true);
            effect.Parameters["yofs"].SetValue(-scroll);
            effect.CurrentTechnique.Passes["fableeyelaser"].Apply();
            DrawBand(points, CEExtraAssets.EternityStreak, InnerHalfWidth, CoreColor * 0.66f, -Main.GlobalTimeWrappedHourly * 2f, true);

            Main.spriteBatch.End();
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
            return false;
        }

        /// <summary>
        /// 沿采样点画一条带:走滚动纹理时 u 按点距累加,否则 u 按进度;头部 48 个点按四分之一正弦从 0 收到满宽
        /// </summary>
        private void DrawBand(List<Vector2> points, Texture2D tex, float halfWidth, Color color, float uStart, bool distanceU) {
            vertices.Clear();
            float u = uStart;
            for (int i = 1; i < points.Count; i++) {
                float taper = i < TaperPoints ? MathF.Sin(i / (float)TaperPoints * MathHelper.PiOver2) : 1f;
                Vector2 normal = (points[i] - points[i - 1]).SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2) * (halfWidth * Projectile.scale * w * taper);
                float uu = distanceU ? u : i / (float)points.Count;
                Vector2 p = points[i] - Main.screenPosition;
                vertices.Add(new ColoredVertex(p + normal, new Vector3(uu, 1f, 1f), color));
                vertices.Add(new ColoredVertex(p - normal, new Vector3(uu, 0f, 1f), color));
                if (distanceU) {
                    u += Vector2.Distance(points[i], points[i - 1]) / tex.Width * 0.3f;
                }
            }
            if (vertices.Count < 3) {
                return;
            }
            GraphicsDevice gd = Main.graphics.GraphicsDevice;
            gd.Textures[0] = tex;
            gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, vertices.ToArray(), 0, vertices.Count - 2);
        }
    }
}
