using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.NPCs.VoidDestroyer;
using CalamityEntropy.Content.NPCs.VoidDestroyer.Core;
using CalamityEntropy.Core.Graphics;
using InnoVault;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;

namespace CalamityEntropy.Content.Projectiles.VoidDestroyer
{
    /// <summary>直射线与透视射线绘制工具,着色器缺失时回退至加法贴图</summary>
    public static class VDBeamDraw
    {
        //四边形比可见宽度宽 2.2 倍给辉光留余量
        private const float QuadWidthMult = 2.2f;
        public const float DefaultCapStart = 0.04f;
        public const float DefaultCapEnd = 0.08f;
        //smoothstep 端帽下限,防 0 除
        private const float CapMin = 0.002f;

        private static Effect Shader => CEEffectAssets.VDVoidBeam?.Value;
        private static Effect TaperedShader => CEEffectAssets.VDBeamTapered?.Value;

        /// <summary>沿 dir 绘制直射线,width 为可见宽(px),envelope 0..1</summary>
        public static void Draw(Vector2 start, Vector2 dir, float length, float width, Color color, Color coreColor, float envelope, float opacity, float seed = 0f) {
            if (envelope <= 0.001f || opacity <= 0.001f || length <= 1f) {
                return;
            }
            dir = dir.SafeNormalize(Vector2.UnitY);
            Effect shader = Shader;
            Vector2 screenStart = start - Main.screenPosition;
            float rot = dir.ToRotation();

            if (shader != null) {
                Texture2D strip = CEExtraAssets.white ?? CEUtils.getExtraTex("white");
                Texture2D noise = CEExtraAssets.TurbulentNoise ?? CEUtils.getExtraTex("TurbulentNoise");
                Main.spriteBatch.EnterShaderRegion(BlendState.Additive, shader);
                Main.instance.GraphicsDevice.Textures[1] = noise;
                Main.instance.GraphicsDevice.SamplerStates[1] = SamplerState.LinearWrap;
                shader.Parameters["uTime"]?.SetValue(Main.GlobalTimeWrappedHourly);
                shader.Parameters["uColor"]?.SetValue(color.ToVector3());
                shader.Parameters["uColor2"]?.SetValue(coreColor.ToVector3());
                shader.Parameters["uEnvelope"]?.SetValue(envelope / QuadWidthMult);
                shader.Parameters["uLength"]?.SetValue(length / Math.Max(width, 1f));
                shader.Parameters["uOpacity"]?.SetValue(opacity);
                shader.Parameters["uSeed"]?.SetValue(seed);
                shader.CurrentTechnique.Passes[0].Apply();
                Vector2 scale = new Vector2(length / strip.Width, width * QuadWidthMult / strip.Height);
                Main.spriteBatch.Draw(strip, screenStart, null, Color.White, rot, new Vector2(0f, strip.Height / 2f), scale, SpriteEffects.None, 0f);
                Main.spriteBatch.ExitShaderRegion();
            }
            else {
                Texture2D core = CEUtils.getExtraTex("VoidLaser");
                Texture2D glowBeam = CEUtils.getExtraTex("BasicTrail");
                Vector2 mid = screenStart + dir * length * 0.5f;
                float w = width * envelope;
                Main.spriteBatch.UseAdditive();
                Main.spriteBatch.Draw(glowBeam, mid, null, color * (0.6f * opacity), rot, glowBeam.Size() / 2f, new Vector2(length / glowBeam.Width, w * 3.2f / glowBeam.Height), SpriteEffects.None, 0f);
                Main.spriteBatch.Draw(core, screenStart, null, color * opacity, rot, new Vector2(0, core.Height / 2f), new Vector2(length / core.Width, w * 1.1f / core.Height), SpriteEffects.None, 0f);
                Main.spriteBatch.Draw(core, screenStart, null, coreColor * (0.9f * opacity), rot, new Vector2(0, core.Height / 2f), new Vector2(length / core.Width, w * 0.45f / core.Height), SpriteEffects.None, 0f);
                CEUtils.ReSetToEndShader();
            }

            //起点光球
            Main.spriteBatch.UseAdditive();
            Texture2D glow = CEUtils.getExtraTex("Glow");
            float glowScale = width / 120f * envelope;
            Main.spriteBatch.Draw(glow, screenStart, null, color * (0.9f * opacity), 0f, glow.Size() / 2f, glowScale * 1.6f, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(glow, screenStart, null, coreColor * (0.8f * opacity), 0f, glow.Size() / 2f, glowScale * 0.8f, SpriteEffects.None, 0f);
            CEUtils.ReSetToEndShader();
        }

        #region 透视射线
        private static readonly ColoredVertex[] quad = new ColoredVertex[4];
        private static ColoredVertex[] fallbackStrip;
        private static Effect batchShader;

        /// <summary>绘制透视梯形射线,start/end 为已投影世界坐标,Z>0 起雾</summary>
        public static void DrawTapered(Vector2 start, Vector2 end, float widthStart, float widthEnd, Color color, Color coreColor, float envelope, float opacity, float seed = 0f, bool endGlow = true,
            float zStart = 0f, float zEnd = 0f, float capStart = DefaultCapStart, float capEnd = DefaultCapEnd) {
            if (envelope <= 0.001f || opacity <= 0.001f) {
                return;
            }
            Vector2 delta = end - start;
            if (delta.Length() <= 1f) {
                return;
            }
            Effect shader = TaperedShader;
            SpriteBatch sb = Main.spriteBatch;

            if (shader != null) {
                sb.End();
                BeginTaperedBatch(sb, shader);
                ApplyShared(shader, color, coreColor, opacity, seed);
                DrawQuad(shader, start, end, widthStart, widthEnd, envelope, zStart, zEnd, capStart, capEnd);
                EndTaperedBatch(sb);
            }
            else {
                DrawTaperedFallback(start, end, widthStart, widthEnd, color, coreColor, envelope, opacity);
            }

            if (endGlow) {
                //粗端光球
                sb.UseAdditive();
                Texture2D glow = CEUtils.getExtraTex("Glow");
                bool startThick = widthStart >= widthEnd;
                Vector2 hub = (startThick ? start : end) - Main.screenPosition;
                float glowScale = Math.Max(widthStart, widthEnd) / 120f * envelope;
                sb.Draw(glow, hub, null, color * (0.8f * opacity), 0f, glow.Size() / 2f, glowScale * 1.5f, SpriteEffects.None, 0f);
                sb.Draw(glow, hub, null, coreColor * (0.7f * opacity), 0f, glow.Size() / 2f, glowScale * 0.7f, SpriteEffects.None, 0f);
                CEUtils.ReSetToEndShader();
            }
        }

        /// <summary>开启共享参数的梯形射线批处理,着色器缺失返回 false</summary>
        public static bool BeginTapered(Color color, Color coreColor, float opacity, float seed = 0f, BlendState blend = null) {
            Effect shader = TaperedShader;
            if (shader == null) {
                return false;
            }
            batchShader = shader;
            Main.spriteBatch.End();
            BeginTaperedBatch(Main.spriteBatch, shader, blend);
            ApplyShared(shader, color, coreColor, opacity, seed);
            return true;
        }

        public static void TaperedQuad(Vector2 start, Vector2 end, float widthStart, float widthEnd, float envelope,
            float zStart = 0f, float zEnd = 0f, float capStart = DefaultCapStart, float capEnd = DefaultCapEnd) {
            if (batchShader == null || envelope <= 0.001f) {
                return;
            }
            DrawQuad(batchShader, start, end, widthStart, widthEnd, envelope, zStart, zEnd, capStart, capEnd);
        }

        public static void EndTapered() {
            batchShader = null;
            EndTaperedBatch(Main.spriteBatch);
        }

        private static void BeginTaperedBatch(SpriteBatch sb, Effect shader, BlendState blend = null) {
            Texture2D strip = CEExtraAssets.white ?? CEUtils.getExtraTex("white");
            Texture2D noise = CEExtraAssets.TurbulentNoise ?? CEUtils.getExtraTex("TurbulentNoise");
            sb.Begin(SpriteSortMode.Immediate, blend ?? BlendState.Additive, SamplerState.LinearWrap, DepthStencilState.None, RasterizerState.CullNone, shader, Main.GameViewMatrix.TransformationMatrix);
            GraphicsDevice gd = Main.instance.GraphicsDevice;
            gd.Textures[0] = strip;
            gd.Textures[1] = noise;
            gd.SamplerStates[1] = SamplerState.LinearWrap;
        }

        private static void EndTaperedBatch(SpriteBatch sb) {
            sb.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
        }

        private static void ApplyShared(Effect shader, Color color, Color coreColor, float opacity, float seed) {
            shader.Parameters["uTime"]?.SetValue(Main.GlobalTimeWrappedHourly);
            shader.Parameters["uColor"]?.SetValue(color.ToVector3());
            shader.Parameters["uColor2"]?.SetValue(coreColor.ToVector3());
            shader.Parameters["uOpacity"]?.SetValue(opacity);
            shader.Parameters["uSeed"]?.SetValue(seed);
            shader.Parameters["uFogColor"]?.SetValue(VDVfx.FarFog.ToVector3());
        }

        //顶点 UV 存像素级沿轴/横向坐标,在着色器内归一化以避免梯形对角线折断
        private static void DrawQuad(Effect shader, Vector2 start, Vector2 end, float widthStart, float widthEnd, float envelope, float zStart, float zEnd, float capStart, float capEnd) {
            Vector2 delta = end - start;
            float length = delta.Length();
            if (length <= 1f) {
                return;
            }
            Vector2 dir = delta / length;
            Vector2 perp = new Vector2(-dir.Y, dir.X);
            Vector2 s = start - Main.screenPosition;
            Vector2 e = end - Main.screenPosition;
            float halfS = Math.Max(widthStart, 0.5f) * QuadWidthMult * 0.5f;
            float halfE = Math.Max(widthEnd, 0.5f) * QuadWidthMult * 0.5f;
            float wS = VDDepth.W(zStart);
            float wE = VDDepth.W(zEnd);
            float avgWidth = Math.Max((widthStart + widthEnd) * 0.5f, 1f);
            float tile = length * (wS + wE) * 0.5f / avgWidth;

            shader.Parameters["uLengthPx"]?.SetValue(length);
            shader.Parameters["uHalfStart"]?.SetValue(halfS);
            shader.Parameters["uHalfEnd"]?.SetValue(halfE);
            shader.Parameters["uEnvelope"]?.SetValue(envelope / QuadWidthMult);
            shader.Parameters["uWStart"]?.SetValue(wS);
            shader.Parameters["uWEnd"]?.SetValue(wE);
            shader.Parameters["uTile"]?.SetValue(tile);
            shader.Parameters["uFogStart"]?.SetValue(VDDepth.FogAmount(zStart) * VDDirector.BeamFogMult);
            shader.Parameters["uFogEnd"]?.SetValue(VDDepth.FogAmount(zEnd) * VDDirector.BeamFogMult);
            shader.Parameters["uAlphaStart"]?.SetValue(DepthAlpha(zStart));
            shader.Parameters["uAlphaEnd"]?.SetValue(DepthAlpha(zEnd));
            shader.Parameters["uCap"]?.SetValue(new Vector2(Math.Max(capStart, CapMin), Math.Max(capEnd, CapMin)));
            shader.CurrentTechnique.Passes[0].Apply();

            quad[0] = new ColoredVertex(s - perp * halfS, new Vector3(0f, -halfS, 1f), Color.White);
            quad[1] = new ColoredVertex(s + perp * halfS, new Vector3(0f, halfS, 1f), Color.White);
            quad[2] = new ColoredVertex(e - perp * halfE, new Vector3(length, -halfE, 1f), Color.White);
            quad[3] = new ColoredVertex(e + perp * halfE, new Vector3(length, halfE, 1f), Color.White);
            Main.instance.GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleStrip, quad, 0, 2);
        }

        private static float DepthAlpha(float z) => z > 0f ? VDDepth.Alpha(z) : 1f;

        //着色器缺失时按 BeamFallbackSegments 分段绘制双层加法条带
        private static void DrawTaperedFallback(Vector2 start, Vector2 end, float widthStart, float widthEnd, Color color, Color coreColor, float envelope, float opacity) {
            Texture2D glowBeam = CEExtraAssets.BasicTrail ?? CEUtils.getExtraTex("BasicTrail");
            SpriteBatch sb = Main.spriteBatch;
            sb.End();
            sb.Begin(SpriteSortMode.Immediate, BlendState.Additive, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
            GraphicsDevice gd = Main.instance.GraphicsDevice;
            gd.Textures[0] = glowBeam;
            DrawFallbackStrip(gd, start, end, widthStart * 1.6f * envelope, widthEnd * 1.6f * envelope, color * (0.7f * opacity));
            DrawFallbackStrip(gd, start, end, widthStart * 0.5f * envelope, widthEnd * 0.5f * envelope, coreColor * (0.9f * opacity));
            EndTaperedBatch(sb);
        }

        private static void DrawFallbackStrip(GraphicsDevice gd, Vector2 start, Vector2 end, float widthStart, float widthEnd, Color color) {
            int segs = Math.Max(VDDirector.BeamFallbackSegments, 1);
            int count = (segs + 1) * 2;
            if (fallbackStrip == null || fallbackStrip.Length != count) {
                fallbackStrip = new ColoredVertex[count];
            }
            Vector2 delta = end - start;
            Vector2 dir = delta.SafeNormalize(Vector2.UnitY);
            Vector2 perp = new Vector2(-dir.Y, dir.X);
            for (int i = 0; i <= segs; i++) {
                float t = i / (float)segs;
                Vector2 p = start + delta * t - Main.screenPosition;
                float half = Math.Max(MathHelper.Lerp(widthStart, widthEnd, t), 1f) * 0.5f;
                fallbackStrip[i * 2] = new ColoredVertex(p - perp * half, new Vector3(t, 0f, 1f), color);
                fallbackStrip[i * 2 + 1] = new ColoredVertex(p + perp * half, new Vector3(t, 1f, 1f), color);
            }
            gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, fallbackStrip, 0, count - 2);
        }
        #endregion
    }
}
