using CalamityEntropy.Common;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using static CalamityEntropy.CalamityEntropy;

namespace CalamityEntropy.Core.Graphics.Screen
{
    /// <summary>闪光与切屏依赖 RT,黑幕无 RT 依赖(推进在 PostUpdateDusts)</summary>
    internal static class CECinematicScreen
    {
        /// <summary>16 层逐级放大叠加过曝闪光</summary>
        public static void DrawFlashBloom(GraphicsDevice graphicsDevice) {
            if (FlashEffectStrength <= 0) {
                return;
            }

            RenderTarget2D screen0 = CEScreenPipeline.Screen0;
            if (screen0 == null) {
                return;
            }
            CEScreenPipeline.CaptureScreenTo(graphicsDevice, screen0);

            graphicsDevice.SetRenderTarget(Main.screenTarget);
            graphicsDevice.Clear(Color.Transparent);
            Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend);
            Main.spriteBatch.Draw(screen0, Vector2.Zero, Color.White);
            Main.spriteBatch.End();
            Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Additive);

            for (float i = 1; i <= 16; i++) {
                Main.spriteBatch.Draw(screen0, screen0.Size() / 2, null, Color.White * ((16f / i) * 0.1f * FlashEffectStrength), 0, screen0.Size() / 2, 1 + FlashEffectStrength * 0.08f * i, SpriteEffects.None, 0);
            }
            Main.spriteBatch.End();
            //Immediate 空批次将混合状态复位回 AlphaBlend
            Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend);
            Main.spriteBatch.End();
        }

        /// <summary>斩击切屏(占 Screen0/Screen1 两个 RT 槽)</summary>
        public static void DrawCutScreen(GraphicsDevice graphicsDevice) {
            if (cutScreen <= 0) {
                return;
            }
            if (!Config.Instance.ScreenWarpEffects) {
                return;
            }
            if (CEScreenPipeline.Screen0 == null || CEScreenPipeline.Screen1 == null) {
                return;
            }

            CEScreenPipeline.CaptureScreenTo(graphicsDevice, CEScreenPipeline.Screen0);
            Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
            CEUtils.drawLine(cutScreenCenter, cutScreenCenter + cutScreenRot.ToRotationVector2().RotatedBy(MathHelper.PiOver2) * 9000, Color.Black, 9000);
            Main.spriteBatch.End();

            CEScreenPipeline.CaptureScreenTo(graphicsDevice, CEScreenPipeline.Screen1);
            Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
            CEUtils.drawLine(cutScreenCenter, cutScreenCenter + cutScreenRot.ToRotationVector2().RotatedBy(MathHelper.PiOver2) * -9000, Color.Black, 9000);
            Main.spriteBatch.End();

            graphicsDevice.SetRenderTarget(Main.screenTarget);
            graphicsDevice.Clear(Color.Black);
            Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Additive);
            Effect blur = EffectLoader.BlurShader;
            blur.CurrentTechnique = blur.Techniques["GaussianBlur"];
            blur.Parameters["resolution"].SetValue(Main.ScreenSize.ToVector2());
            blur.Parameters["blurAmount"].SetValue(cutScreen * 0.036f);
            blur.CurrentTechnique.Passes[0].Apply();
            Main.spriteBatch.Draw(CEScreenPipeline.Screen0, cutScreenRot.ToRotationVector2().RotatedBy(MathHelper.PiOver2) * -cutScreen * Main.GameViewMatrix.Zoom.X, null, Color.White, 0, Vector2.Zero, 1, SpriteEffects.None, 0);
            Main.spriteBatch.Draw(CEScreenPipeline.Screen1, cutScreenRot.ToRotationVector2().RotatedBy(MathHelper.PiOver2) * cutScreen * Main.GameViewMatrix.Zoom.X, null, Color.White, 0, Vector2.Zero, 1, SpriteEffects.None, 0);
            Main.spriteBatch.End();
        }

        /// <summary>整屏压暗黑幕(兼容复古/迷幻光照)</summary>
        public static void DrawBlackMask() {
            Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend);
            Main.spriteBatch.Draw(CEUtils.pixelTex, new Rectangle(0, 0, Main.screenWidth, Main.screenHeight), Color.Black * 0.5f * blackMaskAlpha);
            Main.spriteBatch.End();
        }

        /// <summary>黑幕淡入淡出,由 EModSys.PostUpdateDusts 按游戏帧推进</summary>
        public static void UpdateBlackMask() {
            if (blackMaskTime > 0) {
                blackMaskAlpha = Math.Min(blackMaskAlpha + 0.05f, 1f);
            }
            else {
                blackMaskAlpha = Math.Max(blackMaskAlpha - 0.025f, 0f);
            }
        }
    }
}
