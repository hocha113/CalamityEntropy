using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.VoidSlime
{
    /// <summary>绘制星门(绑定s1噪声并归还槽位,着色器缺失时退回旋流盘)</summary>
    public static class VSlimePortalDraw
    {
        public const float Radius = 120f; //门半径(px)
        private const float QuadSpan = 1.25f; //方块半边倍率(与着色器UV一致)

        private static Asset<Effect> effect;
        private static Asset<Texture2D> noise;

        public static void Draw(Vector2 worldCenter, float radius, float opacity, float time, float spin = 1f) {
            if (Main.dedServ || radius <= 1f || opacity <= 0.01f) {
                return;
            }
            effect ??= ModContent.Request<Effect>("CalamityEntropy/Assets/Effects/VSlimePortal", AssetRequestMode.ImmediateLoad);
            noise ??= ModContent.Request<Texture2D>("CalamityEntropy/Content/NPCs/SunMoonGods/Sage/Fx/SageFogNoise", AssetRequestMode.ImmediateLoad);
            Effect fx = effect.Value;
            if (fx == null) {
                VoidSlime.DrawSwirl(worldCenter, radius * 1.6f, 0.4f, VSlimeVfx.VoidBright, VSlimeVfx.Lavender, 2.4f * spin, opacity);
                return;
            }
            //开度已折入radius,按满开绘制
            float pixels = radius * Main.GameViewMatrix.Zoom.Y;
            float turn = time * 0.3f * spin;
            fx.Parameters["uLook"]?.SetValue(new Vector4(time, 1f, spin, Math.Max(1f, pixels / 1.5f)));
            fx.Parameters["uTurn"]?.SetValue(new Vector4(1f, MathF.Cos(turn), MathF.Sin(turn), 0f));

            GraphicsDevice gd = Main.instance.GraphicsDevice;
            Main.spriteBatch.End();
            gd.Textures[1] = noise.Value;
            gd.SamplerStates[1] = SamplerState.LinearWrap;
            Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, Main.Rasterizer, fx, Main.GameViewMatrix.TransformationMatrix);
            fx.CurrentTechnique.Passes[0].Apply();
            Main.spriteBatch.Draw(CEUtils.pixelTex, worldCenter - Main.screenPosition, null, Color.White * opacity, 0f, new Vector2(0.5f), radius * QuadSpan * 2f, SpriteEffects.None, 0f);
            Main.spriteBatch.End();
            gd.Textures[1] = null;
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
        }
    }
}
