using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>
    /// 黑日激光与黑洞射线合批绘制(VSlimeFinalFlash着色器+LinearWrap流光电弧)
    /// 调用Flush前后均保持默认SpriteBatch状态
    /// </summary>
    public static class VSlimeDarkBeam
    {
        private struct Beam
        {
            public Vector2 Start;
            public Vector2 End;
            public float Half;
            public float Fade;
            public bool Ornate;
        }

        private const float ShaderQuadMult = 2.8f;
        private const float StreakWidth = 1.05f;
        private const float StreakRepeat = 360f;
        private const float StreakScroll = 4.2f;
        private const int ArcPoints = 32;
        private const float ArcSpan = 1400f;
        private static readonly Vector4 OuterColor = new(1f, 0.56f, 0.14f, 1.05f);
        private static readonly Vector4 RimColor = new(1f, 0.91f, 0.62f, 1.15f);
        private static readonly Color ArcGold = new(255, 224, 130);
        private static readonly Color ArcViolet = new(196, 130, 255);
        private static readonly Color FallbackOuter = new(255, 170, 40);
        private static readonly Color FallbackBody = new(255, 214, 110);
        private static readonly Color FallbackSheath = new(24, 10, 32);

        private static readonly List<Beam> pending = new();
        private static readonly Vector2[] stripPts = new Vector2[2];
        private static readonly Vector2[] arcPts = new Vector2[ArcPoints];
        private static Asset<Effect> flashEffect;

        public static bool Pending => pending.Count > 0;

        /// <summary>登记射线(half半宽px,fade 0..1,ornate叠加双侧电弧)</summary>
        public static void Add(Vector2 start, Vector2 end, float half, float fade, bool ornate = false) {
            if (Main.dedServ || half <= 0.5f || fade <= 0.01f) {
                return;
            }
            pending.Add(new Beam { Start = start, End = end, Half = half, Fade = fade, Ornate = ornate });
        }

        public static void Flush(float seed) {
            if (pending.Count == 0) {
                return;
            }
            float time = Main.GlobalTimeWrappedHourly;
            flashEffect ??= ModContent.Request<Effect>("CalamityEntropy/Assets/Effects/VSlimeFinalFlash", AssetRequestMode.ImmediateLoad);
            Effect fx = flashEffect?.Value;

            if (fx != null) {
                DrawShaderPass(fx, time, seed);
            }
            else {
                DrawFallback();
            }

            DrawEnergyOverlays(time, seed);
            pending.Clear();
        }

        private static void DrawShaderPass(Effect fx, float time, float seed) {
            SpriteBatch sb = Main.spriteBatch;
            GraphicsDevice gd = Main.instance.GraphicsDevice;
            Texture2D noise = CEExtraAssets.TurbulentNoise ?? CEUtils.getExtraTex("TurbulentNoise");
            sb.End();
            sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, fx, Main.GameViewMatrix.TransformationMatrix);
            gd.Textures[1] = noise;
            gd.SamplerStates[1] = SamplerState.LinearWrap;
            fx.CurrentTechnique = fx.Techniques["Beam"];
            fx.Parameters["uOuterColor"]?.SetValue(OuterColor);
            fx.Parameters["uRimColor"]?.SetValue(RimColor);
            for (int i = 0; i < pending.Count; i++) {
                Beam b = pending[i];
                float length = Vector2.Distance(b.Start, b.End);
                if (length < 2f) {
                    continue;
                }
                fx.Parameters["uFlash"]?.SetValue(new Vector4(time, length, b.Half, seed + i * 0.29f));
                fx.CurrentTechnique.Passes[0].Apply();
                stripPts[0] = b.Start;
                stripPts[1] = b.End;
                float quadHalf = b.Half * ShaderQuadMult;
                Color col = Color.White * MathHelper.Clamp(b.Fade, 0f, 1f);
                GodDraw.Strip(CEUtils.pixelTex, stripPts, _ => quadHalf, _ => col);
            }
            sb.End();
            gd.Textures[1] = null;
            sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        }

        /// <summary>上层流光与双侧脉动电弧(LinearWrap防长距拉伸)</summary>
        private static void DrawEnergyOverlays(float time, float seed) {
            Texture2D streak = CEExtraAssets.EternityStreak ?? GodDraw.FireStreak;
            Texture2D soft = GodDraw.SoftLine;
            float scroll = time * StreakScroll;
            Main.spriteBatch.UseBlendState(BlendState.Additive, SamplerState.LinearWrap);
            for (int i = 0; i < pending.Count; i++) {
                Beam b = pending[i];
                Vector2 delta = b.End - b.Start;
                float length = delta.Length();
                if (length < 4f) {
                    continue;
                }
                Vector2 dir = delta / length;
                Vector2 normal = new(-dir.Y, dir.X);
                //双侧贴边流丝
                float offset = b.Half * 0.68f;
                for (int side = -1; side <= 1; side += 2) {
                    stripPts[0] = b.Start + normal * (side * offset);
                    stripPts[1] = b.End + normal * (side * offset);
                    float w = b.Half * StreakWidth * 0.42f;
                    float f = b.Fade;
                    GodDraw.Strip(streak, stripPts, _ => w, _ => GodDraw.Add(ArcGold, 0.36f * f), -scroll - i * 0.4f, length / StreakRepeat - scroll - i * 0.4f);
                }
                //黑洞射线外绕紫金电弧
                if (b.Ornate) {
                    float span = Math.Min(length, ArcSpan);
                    float phase = seed * 10f + i * 2.1f;
                    for (int side = -1; side <= 1; side += 2) {
                        for (int k = 0; k < ArcPoints; k++) {
                            float t = k / (float)(ArcPoints - 1);
                            float along = t * span;
                            float env = MathF.Sin(t * MathHelper.Pi);
                            float wave = MathF.Sin(along * 0.015f - time * 16f + phase * side)
                                + 0.5f * MathF.Sin(along * 0.037f + time * 11f - phase);
                            float lat = side * b.Half * (1.05f + 0.38f * wave) * (0.35f + 0.65f * env);
                            arcPts[k] = b.Start + dir * along + normal * lat;
                        }
                        Color arcCol = side > 0 ? ArcGold : ArcViolet;
                        float arcW = Math.Max(2f, b.Half * 0.14f);
                        float f = b.Fade;
                        GodDraw.Strip(soft, arcPts, t => arcW * (0.4f + 0.6f * MathF.Sin(t * MathHelper.Pi)),
                            t => GodDraw.Add(arcCol, 0.72f * f * MathF.Sin(t * MathHelper.Pi)));
                    }
                }
            }
            GodDraw.End();
        }

        private static void DrawFallback() {
            GodDraw.BeginStraightAlpha();
            foreach (Beam b in pending) {
                GodDraw.Line(b.Start, b.End, b.Half * 2.4f, GodDraw.Straight(FallbackSheath, 0.48f * b.Fade), 0.02f, GodDraw.SoftLineAlpha);
            }
            GodDraw.BeginAdditive();
            foreach (Beam b in pending) {
                GodDraw.Line(b.Start, b.End, b.Half * 1.9f, GodDraw.Add(FallbackOuter, 0.55f * b.Fade), 0.02f);
                GodDraw.Line(b.Start, b.End, b.Half * 1.15f, GodDraw.Add(FallbackBody, 0.9f * b.Fade), 0.02f);
            }
            GodDraw.BeginStraightAlpha();
            foreach (Beam b in pending) {
                GodDraw.Line(b.Start, b.End, b.Half * 0.62f, GodDraw.Straight(Color.Black, b.Fade), 0.02f, GodDraw.SoftLineAlpha);
            }
            GodDraw.End();
        }

        public static void Clear() => pending.Clear();
    }
}
