using CalamityEntropy.Common;
using InnoVault.RenderHandles;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace CalamityEntropy.Core.Graphics.Screen
{
    /// <summary>屏幕后处理管线(复古/迷幻跳过 EndCaptureDraw,无 RT 叠加改走 DrawBeforeInfernoRings)</summary>
    internal class CEScreenPipeline : RenderHandle
    {
        public const int MaxScreenSlot = 4;

        public override int ScreenSlot => MaxScreenSlot;

        public static CEScreenPipeline This { get; private set; }

        public static RenderTarget2D Screen0 => Slot(0);
        public static RenderTarget2D Screen1 => Slot(1);
        public static RenderTarget2D Screen2 => Slot(2);
        public static RenderTarget2D Screen3 => Slot(3);

        public static RenderTarget2D StaticScreenSwap => RenderHandleLoader.ScreenSwap;  //请用 EndCaptureDraw 参数 screenSwap

        /// <summary>RT 管线可用判定(排除菜单、全屏地图、复古与 drawToScreen)</summary>
        public static bool RTPipelineAvailable => !Main.gameMenu && !Main.mapFullscreen
            && Lighting.NotRetro && !Main.drawToScreen
            && Main.screenTarget != null && !Main.screenTarget.IsDisposed
            && Screen0 != null;

        /// <summary>管线代画开关(调用方读此项而非配置)</summary>
        public static bool PixelPassActive => RTPipelineAvailable && Config.Instance.EnablePixelEffect;

        public override void Load() => This = this;

        private static RenderTarget2D Slot(int index) {
            RenderTarget2D[] targets = This?.ScreenTargets;
            if (targets == null || index >= targets.Length) {
                return null;
            }
            RenderTarget2D target = targets[index];
            return target != null && !target.IsDisposed ? target : null;
        }

        /// <summary>返回后 dest 保持绑定</summary>
        public static void CaptureScreenTo(GraphicsDevice graphicsDevice, RenderTarget2D dest) {
            graphicsDevice.SetRenderTarget(dest);
            graphicsDevice.Clear(Color.Transparent);
            Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend);
            Main.spriteBatch.Draw(Main.screenTarget, Vector2.Zero, Color.White);
            Main.spriteBatch.End();
        }

        public static void CaptureScreenTo0(GraphicsDevice graphicsDevice) => CaptureScreenTo(graphicsDevice, Screen0);

        public override void EndCaptureDraw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice, RenderTarget2D screenSwap) {
            if (!PixelPassActive) {
                return;
            }

            //各段 RT 绑定顺序有依赖,勿重排
            CaptureScreenTo0(graphicsDevice);

            //虚空层
            CEVoidScreen.DrawVoidMasks(graphicsDevice);
            CEVoidScreen.DrawVoidParticles(graphicsDevice);
            CEVoidScreen.ApplyVoidBackground(graphicsDevice);
            CEVoidScreen.DrawNonPixVoid(graphicsDevice);

            //深渊与血色层
            CEAbyssScreen.DrawAbyssal(graphicsDevice);
            CEAbyssScreen.DrawBlood(graphicsDevice);

            CEVoidScreen.DrawVoidStarWake(graphicsDevice);

            //像素通道(Screen2 过 PixelShader)
            CEPixelScreen.PreparePixelShader(graphicsDevice);
            CEPixelScreen.DrawPixelPassContents();
            CEPixelScreen.ApplyPixelShader(graphicsDevice);

            //无 shader 实体叠加(复古下由 DrawBeforeInfernoRings 接管)
            CEEntityOverlay.DrawScreenOverlay(graphicsDevice);

            //扭曲层
            CEWarpScreen.DrawSlashWarp(graphicsDevice);
            CEWarpScreen.DrawFragWarp(graphicsDevice);

            //过场与后叠层
            CECinematicScreen.DrawFlashBloom(graphicsDevice);
            CEEntityOverlay.DrawLateOverlay();
            CECinematicScreen.DrawCutScreen(graphicsDevice);
            CECinematicScreen.DrawBlackMask();
        }

        /// <summary>复古/迷幻下补画无 RT 叠加(进入时批次活跃,返回前须还原 Deferred/AlphaBlend/Main.Transform)</summary>
        public override void DrawBeforeInfernoRings(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice, RenderTarget2D screenSwap) {
            if (RTPipelineAvailable) {
                return;
            }
            if (!Config.Instance.EnablePixelEffect) {
                return;
            }
            if (Main.gameMenu || Main.mapFullscreen) {
                return;
            }

            spriteBatch.End();

            CEEntityOverlay.DrawScreenOverlayDirect();
            CEEntityOverlay.DrawLateOverlay();
            CECinematicScreen.DrawBlackMask();

            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState
                , DepthStencilState.None, Main.Rasterizer, null, Main.Transform);
        }
    }
}
