using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Graphics;
using Terraria.Graphics.Capture;
using Terraria.Graphics.Effects;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Skies
{
    /// <summary>每渲染帧递增一次的帧戳,用于 SkyManager 视差回调去重</summary>
    [Autoload(Side = ModSide.Client)]
    public class CESkyFrameStamp : ModSystem
    {
        public static int Current { get; private set; }

        public override void ModifyTransformMatrix(ref SpriteViewMatrix Transform) => Current++;
    }

    /// <summary>天幕绘制辅助,区分背景矩阵空间与原始像素空间</summary>
    public static class CESkyDrawing
    {
        /// <summary>还原 DrawBG 的背景矩阵(含重力翻转与缩放补偿)</summary>
        public static Matrix BackgroundMatrix() {
            Matrix m = Main.BackgroundViewMatrix.TransformationMatrix;
            m.Translation -= Main.BackgroundViewMatrix.ZoomMatrix.Translation
                * new Vector3(1f, Main.BackgroundViewMatrix.Effects.HasFlag(SpriteEffects.FlipVertically) ? -1f : 1f, 1f);
            return m;
        }

        /// <summary>背景窗口真实相机位置</summary>
        public static Vector2 RealScreenPosition => Main.screenPosition - Main.BackgroundViewMatrix.Translation;

        /// <summary>调用方空间全屏矩形</summary>
        public static Rectangle CallerFullscreen => new Rectangle(0, 0, Main.screenWidth, Main.screenHeight);

        /// <summary>原始像素空间全屏矩形(配无矩阵全屏 shader pass)</summary>
        public static Rectangle ViewportFullscreen {
            get {
                Viewport vp = Main.instance.GraphicsDevice.Viewport;
                return new Rectangle(0, 0, vp.Width, vp.Height);
            }
        }

        /// <summary>End 后按背景矩阵空间重开批次</summary>
        public static void BeginCallerSpace(SpriteBatch sb, BlendState blend, SamplerState sampler, SpriteSortMode sort = SpriteSortMode.Deferred) {
            sb.End();
            sb.Begin(sort, blend, sampler, DepthStencilState.None, Main.Rasterizer, null, BackgroundMatrix());
        }

        /// <summary>End 后在原始像素空间(无矩阵)重开批次;Begin 后改参数需再 Apply</summary>
        public static void BeginRawScreen(SpriteBatch sb, BlendState blend, SamplerState sampler, SpriteSortMode sort = SpriteSortMode.Immediate, Effect effect = null) {
            sb.End();
            sb.Begin(sort, blend, sampler, DepthStencilState.None, RasterizerState.CullNone, effect);
        }

        /// <summary>直接按调用方参数开批次(用于已 End 的场合)</summary>
        public static void OpenCallerBatch(SpriteBatch sb) {
            sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, Main.Rasterizer, null, BackgroundMatrix());
        }

        /// <summary>自开批次画完后还原调用方批次</summary>
        public static void RestoreCallerBatch(SpriteBatch sb) {
            sb.End();
            OpenCallerBatch(sb);
        }
    }

    /// <summary>
    /// 自定义天幕基类:DrawFront 画跨 0 切片,DrawFar 画最远切片(被山峦遮挡),自开批次须调 RestoreCallerBatch
    /// </summary>
    public abstract class CESkyBase : CustomSky
    {
        protected bool skyActive;
        protected float opacity;
        private int lastFarStamp = -1;
        private int lastFrontStamp = -1;

        protected virtual float FadeInStep => 0.02f;  //每 tick 淡入步长
        protected virtual float FadeOutStep => FadeInStep;

        /// <summary>每 tick 判定是否保持激活</summary>
        protected abstract bool KeepActive();

        public override void Activate(Vector2 position, params object[] args) => skyActive = true;

        public override void Deactivate(params object[] args) => skyActive = false;

        public override void Reset() {
            skyActive = false;
            opacity = 0f;
            OnReset();
        }

        protected virtual void OnReset() { }

        //淡出尾巴仍须返回 true,否则 SkyManager 停止更新
        public override bool IsActive() => skyActive || opacity > 0f;

        public sealed override void Update(GameTime gameTime) {
            skyActive = !Main.gameMenu && KeepActive();

            if (skyActive && opacity < 1f)
                opacity = Math.Min(1f, opacity + FadeInStep);
            else if (!skyActive && opacity > 0f)
                opacity = Math.Max(0f, opacity - FadeOutStep);

            Opacity = opacity;
            UpdatePayload(gameTime);
        }

        protected virtual void UpdatePayload(GameTime gameTime) { }

        public sealed override void Draw(SpriteBatch spriteBatch, float minDepth, float maxDepth) {
            if (opacity <= 0.004f)
                return;
            //全屏地图与截图路径批次无背景矩阵,直接跳过
            if (Main.mapFullscreen || CaptureManager.Instance.IsCapturing)
                return;

            //无背景或地下全区间回调时合并前景一起画
            bool wholeRange = minDepth <= float.MinValue && maxDepth >= float.MaxValue;

            //最远切片
            if (maxDepth >= float.MaxValue && minDepth < float.MaxValue && lastFarStamp != CESkyFrameStamp.Current) {
                lastFarStamp = CESkyFrameStamp.Current;
                DrawFar(spriteBatch);
            }

            //跨 0 切片
            bool frontSlice = minDepth < 0f && maxDepth >= 0f && maxDepth < float.MaxValue;
            if ((frontSlice || wholeRange) && lastFrontStamp != CESkyFrameStamp.Current) {
                lastFrontStamp = CESkyFrameStamp.Current;
                DrawFront(spriteBatch);
            }
        }

        /// <summary>最远切片载荷:画在一切视差背景层后面,会被原版山峦树影压住,只给刻意要躲在背景后的东西用。</summary>
        protected virtual void DrawFar(SpriteBatch spriteBatch) { }

        /// <summary>跨 0 切片;整帧没切片时基座并进那一次全区间回调</summary>
        protected virtual void DrawFront(SpriteBatch spriteBatch) { }
    }
}
