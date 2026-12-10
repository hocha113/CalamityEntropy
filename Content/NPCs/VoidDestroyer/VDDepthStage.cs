using CalamityEntropy.Content.NPCs.VoidDestroyer.Core;
using InnoVault.RenderHandles;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using Terraria;

namespace CalamityEntropy.Content.NPCs.VoidDestroyer
{
    /// <summary>纵深分层绘制接口,内部切换 shader 后须恢复 Deferred/AlphaBlend 批次</summary>
    public interface IVDDepthDrawable
    {
        float DepthZ { get; }
        void DrawDepthFar(SpriteBatch spriteBatch);  //墙后物块前
        void DrawDepthMarker(SpriteBatch spriteBatch);  //物块后 NPC 前
    }

    /// <summary>纵深分层绘制队列(本地),由 <see cref="VDDepthRenderHandle"/> 按阶段消费</summary>
    public static class VDDepthStage
    {
        private static readonly List<IVDDepthDrawable> far = new();
        private static readonly List<IVDDepthDrawable> markers = new();

        public static bool HasWork => far.Count > 0 || markers.Count > 0;

        public static void RegisterFar(IVDDepthDrawable drawable) {
            if (Main.dedServ || drawable == null) {
                return;
            }
            far.Add(drawable);
        }

        public static void RegisterMarker(IVDDepthDrawable drawable) {
            if (Main.dedServ || drawable == null) {
                return;
            }
            markers.Add(drawable);
        }

        internal static void DrawFar(SpriteBatch spriteBatch) {
            if (far.Count == 0) {
                return;
            }
            far.Sort(static (a, b) => b.DepthZ.CompareTo(a.DepthZ));
            for (int i = 0; i < far.Count; i++) {
                far[i].DrawDepthFar(spriteBatch);
            }
            far.Clear();
        }

        internal static void DrawMarkers(SpriteBatch spriteBatch) {
            for (int i = 0; i < markers.Count; i++) {
                markers[i].DrawDepthMarker(spriteBatch);
            }
            markers.Clear();
        }

        internal static void Clear() {
            far.Clear();
            markers.Clear();
        }
    }

    /// <summary>纵深绘制 RenderHandle(不依赖屏幕捕获)</summary>
    internal class VDDepthRenderHandle : RenderHandle
    {
        public override int ScreenSlot => 0;
        public override bool Active => VDDepthStage.HasWork;
        public override bool RequireScreenCapture => false;

        public override void DrawBeforeTiles(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice, RenderTarget2D screenSwap) {
            if (Main.gameMenu) {
                VDDepthStage.Clear();
                return;
            }
            VDDepthStage.DrawFar(spriteBatch);
        }

        public override void DrawNPCsOverTiles(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice, RenderTarget2D screenSwap) {
            if (Main.gameMenu) {
                VDDepthStage.Clear();
                return;
            }
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.Transform);
            VDDepthStage.DrawMarkers(spriteBatch);
            spriteBatch.End();
        }

        public override void OnWorldUnload() {
            VDDepthStage.Clear();
        }
    }
}
