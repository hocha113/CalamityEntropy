using Microsoft.Xna.Framework.Graphics;
using System;
using System.Diagnostics;
using Terraria;

namespace CalamityEntropy.Core.Integrations.BossLog
{
    /// <summary>图鉴画布帧上下文(场景原点在画布中心,WorldMatrix 含缩放与 UIScale)</summary>
    internal readonly struct CEPortraitFrame
    {
        public readonly Rectangle Canvas;         //UI 空间画布(已让开标题区)
        public readonly Matrix WorldMatrix;       //场景坐标 -> 屏幕
        public readonly RasterizerState Scissor;  //重启批次须沿用此裁剪态
        public readonly Color Mask;               //进度隐藏蒙版色(正常 White,隐藏 Black)
        public readonly bool Masked;              //为真时剪影模式(跳过加色辉光)
        public readonly Vector2 SceneHalf;        //画布场景坐标半宽高

        public CEPortraitFrame(Rectangle canvas, Matrix worldMatrix, RasterizerState scissor,
            Color mask, bool masked, Vector2 sceneHalf) {
            Canvas = canvas;
            WorldMatrix = worldMatrix;
            Scissor = scissor;
            Mask = mask;
            Masked = masked;
            SceneHalf = sceneHalf;
        }

        public Color Tint(Color color) => Masked ? color.MultiplyRGB(Mask) : color;

        public Color Dim(Color color, float maskedMul = 0.42f) {
            if (!Masked) {
                return color;
            }
            return new Color((int)(color.R * maskedMul), (int)(color.G * maskedMul), (int)(color.B * maskedMul), color.A);
        }
    }

    /// <summary>图鉴动态预览演员基类(独立于世界与 NPC)</summary>
    internal abstract class CEBossPortraitActor
    {
        public abstract Vector2 SceneHalfSize { get; }  //场景半尺寸,决定舞台缩放
        public abstract CEBossLogTheme Theme { get; }
        protected float Time { get; private set; }      //场景时钟(秒)
        internal long LastStamp;                        //Stopwatch tick
        internal float StepDebt;                        //固定步进余量(秒)

        internal void Step(float dt) {
            Time += dt;
            Update(dt);
        }

        internal void ResetScene() {
            Time = 0f;
            Reset();
        }

        protected abstract void Update(float dt);  //限幅步长(秒)
        protected abstract void Reset();
        public abstract void Draw(SpriteBatch sb, in CEPortraitFrame frame);
    }

    /// <summary>图鉴动态舞台(墙钟 60fps 固定步进,Draw 供 customPortrait 回退)</summary>
    internal static class CEBossPortraitStage
    {
        private const int TopReserve = 52;          //回退路径顶部标题留白(UI px)
        private const int EdgeInset = 8;
        private const float StepSeconds = 1f / 60f;
        private const int MaxStepsPerDraw = 3;
        private const float StaleSeconds = 2.5f;    //离页超时重开阈值(秒)

        private static readonly RasterizerState scissorState = new() {
            CullMode = CullMode.None,
            ScissorTestEnable = true,
        };

        public static void Draw(SpriteBatch sb, Rectangle pageRect, Color mask, CEBossPortraitActor actor) {
            Rectangle canvas = new(pageRect.X + EdgeInset, pageRect.Y + TopReserve,
                pageRect.Width - EdgeInset * 2, pageRect.Height - TopReserve - EdgeInset);
            DrawScene(sb, canvas, mask, actor);
        }

        public static void DrawScene(SpriteBatch sb, Rectangle canvas, Color mask, CEBossPortraitActor actor) {
            if (Main.dedServ || actor == null || sb == null) {
                return;
            }
            if (canvas.Width < 60 || canvas.Height < 60) {
                return;
            }

            //固定步 1/60s,用 Stopwatch 避开 TickCount64 15.6ms 粒度抖动
            long now = Stopwatch.GetTimestamp();
            if (actor.LastStamp == 0) {
                actor.ResetScene();
                actor.StepDebt = StepSeconds;
            }
            else {
                double gapSec = (now - actor.LastStamp) / (double)Stopwatch.Frequency;
                if (gapSec > StaleSeconds) {
                    actor.ResetScene();
                    actor.StepDebt = StepSeconds;
                }
                else if (gapSec > 0) {
                    actor.StepDebt = MathF.Min(actor.StepDebt + (float)gapSec,
                        StepSeconds * (MaxStepsPerDraw + 0.5f));
                }
            }
            actor.LastStamp = now;

            int steps = 0;
            while (actor.StepDebt >= StepSeconds && steps < MaxStepsPerDraw) {
                actor.StepDebt -= StepSeconds;
                actor.Step(StepSeconds);
                steps++;
            }

            Vector2 half = actor.SceneHalfSize;
            float zoom = MathF.Min(canvas.Width / (half.X * 2f), canvas.Height / (half.Y * 2f));
            if (zoom <= 0f) {
                return;
            }
            Vector2 center = canvas.Center.ToVector2();
            Matrix worldMatrix = Matrix.CreateScale(zoom, zoom, 1f)
                * Matrix.CreateTranslation(center.X, center.Y, 0f)
                * Main.UIScaleMatrix;

            bool masked = mask.R < 40 && mask.G < 40 && mask.B < 40;
            CEPortraitFrame frame = new(canvas, worldMatrix, scissorState, mask, masked,
                new Vector2(canvas.Width * 0.5f / zoom, canvas.Height * 0.5f / zoom));

            GraphicsDevice gd = sb.GraphicsDevice;
            Rectangle prevScissor = gd.ScissorRectangle;
            sb.End();
            gd.ScissorRectangle = UiToScreen(canvas, gd);
            sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
                DepthStencilState.None, scissorState, null, worldMatrix);

            try {
                actor.Draw(sb, in frame);
            } finally {
                sb.End();
                gd.ScissorRectangle = prevScissor;
                sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
                    DepthStencilState.None, RasterizerState.CullCounterClockwise, null, Main.UIScaleMatrix);
            }
        }

        //以下批次切换辅助均要求调用方先 End
        public static void BeginAlpha(SpriteBatch sb, in CEPortraitFrame frame) {
            sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp,
                DepthStencilState.None, frame.Scissor, null, frame.WorldMatrix);
        }

        public static void BeginAdditive(SpriteBatch sb, in CEPortraitFrame frame) {
            sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp,
                DepthStencilState.None, frame.Scissor, null, frame.WorldMatrix);
        }

        public static void BeginShader(SpriteBatch sb, in CEPortraitFrame frame, Effect effect) {
            sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp,
                DepthStencilState.None, frame.Scissor, effect, frame.WorldMatrix);
        }

        private static Rectangle UiToScreen(Rectangle ui, GraphicsDevice gd) {
            Vector2 tl = Vector2.Transform(new Vector2(ui.X, ui.Y), Main.UIScaleMatrix);
            Vector2 br = Vector2.Transform(new Vector2(ui.Right, ui.Bottom), Main.UIScaleMatrix);
            Rectangle rect = new((int)tl.X, (int)tl.Y,
                (int)MathF.Ceiling(br.X - tl.X), (int)MathF.Ceiling(br.Y - tl.Y));
            return Rectangle.Intersect(rect, gd.Viewport.Bounds);
        }
    }
}
