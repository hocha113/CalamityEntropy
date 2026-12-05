using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.VoidSlime
{
    /// <summary>
    /// 星门的画法,本体的传送门形态、传送两端与星辰射线的门都走这里
    /// VSlimePortal 着色器画在一个方块上,噪声绑 s1,画完把槽位还回去;着色器缺失时退回旋流盘
    /// </summary>
    public static class VSlimePortalDraw
    {
        /// <summary>门半径比史莱姆本体的半宽略大</summary>
        public const float Radius = 150f;
        /// <summary>方块半边长是门半径的这么多倍,与着色器的 UV 换算一致</summary>
        private const float QuadSpan = 1.25f;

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
            //门开到最大时半径就是 radius;开度由调用方折进 radius,这里按满开画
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
