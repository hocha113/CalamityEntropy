using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using InnoVault;
using InnoVault.RenderHandles;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Fx
{
    /// <summary>影状态黑暗视野客户端驱动(每帧上报浓度,断报20帧渐隐,仅本地绘制于 SageDarkRender)</summary>
    public static class SageDarkFx
    {
        private const float FallPerTick = 1f / 20f;

        public static float Strength { get; private set; }
        public static bool ShadowsPresent { get; private set; } //场上有白影时保持绘制

        private static float pending;
        private static bool lease;

        public static void Report(float strength) {
            if (Main.dedServ || strength <= 0f) {
                return;
            }
            pending = Math.Max(pending, MathHelper.Clamp(strength, 0f, 1f));
            lease = true;
        }

        internal static void Update() {
            if (Main.dedServ) {
                return;
            }
            Strength = lease ? pending : Math.Max(0f, Strength - FallPerTick);
            pending = 0f;
            lease = false;
            ShadowsPresent = NPC.AnyNPCs(ModContent.NPCType<SageWhiteShadow>());
        }

        internal static void Reset() {
            Strength = 0f;
            pending = 0f;
            lease = false;
            ShadowsPresent = false;
        }
    }

    /// <summary>每帧更新黑暗浓度,换世界清零</summary>
    public class SageDarkFxSystem : ModSystem
    {
        public override void PostUpdateEverything() => SageDarkFx.Update();

        public override void ClearWorld() => SageDarkFx.Reset();

        public override void OnWorldUnload() => SageDarkFx.Reset();
    }

    /// <summary>在实体后、界面前绘制视野外黑幕及白影剪影(不依赖着色器/RT,进出保持默认批次)</summary>
    internal class SageDarkRender : RenderHandle
    {
        private const int Segments = 64;
        private const float CoverRadius = 6000f; //px,覆盖全屏

        private static readonly ColoredVertex[] ring = new ColoredVertex[(Segments + 1) * 2];

        public override float Weight => 10f;

        public override bool Active => !Main.dedServ && (SageDarkFx.Strength > 0.001f || SageDarkFx.ShadowsPresent);

        public override void DrawBeforeInfernoRings(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice, RenderTarget2D screenSwap) {
            float strength = SageDarkFx.Strength;
            if (strength > 0.001f) {
                GodDraw.BeginStraightAlpha();
                Vector2 center = Main.LocalPlayer.Center;
                Color black = new Color(0, 0, 0, (int)(255 * strength));
                DrawRing(center, SageDirector.DarkClearRadius, SageDirector.DarkEdgeRadius, Color.Transparent, black);
                DrawRing(center, SageDirector.DarkEdgeRadius, CoverRadius, black, black);
            }
            DrawShadows(spriteBatch);
            GodDraw.End();
        }

        /// <summary>内外不同顶点色的整圈三角条(需 Immediate 批次)</summary>
        private static void DrawRing(Vector2 center, float inner, float outer, Color innerColor, Color outerColor) {
            Vector2 c = center - Main.screenPosition;
            for (int i = 0; i <= Segments; i++) {
                Vector2 dir = (MathHelper.TwoPi * i / Segments).ToRotationVector2();
                ring[i * 2] = new ColoredVertex(c + dir * outer, outerColor, new Vector3(0f, 0f, 1f));
                ring[i * 2 + 1] = new ColoredVertex(c + dir * inner, innerColor, new Vector3(0f, 1f, 1f));
            }
            GraphicsDevice gd = Main.graphics.GraphicsDevice;
            gd.Textures[0] = CEUtils.pixelTex;
            gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, ring, 0, Segments * 2);
        }

        /// <summary>先绘冷白辉光再用 VDRimHalo 绘纯白剪影</summary>
        private static void DrawShadows(SpriteBatch spriteBatch) {
            if (!SageDarkFx.ShadowsPresent) {
                return;
            }
            GodDraw.BeginAdditive();
            foreach (NPC npc in Main.ActiveNPCs) {
                if (npc.ModNPC is SageWhiteShadow shadow) {
                    shadow.DrawGlow();
                }
            }
            Effect halo = CEEffectAssets.VDRimHalo?.Value;
            if (halo == null) {
                return;
            }
            spriteBatch.End();
            GraphicsDevice gd = Main.instance.GraphicsDevice;
            gd.Textures[1] = CEExtraAssets.TurbulentNoise ?? CEUtils.getExtraTex("TurbulentNoise");
            gd.SamplerStates[1] = SamplerState.LinearWrap;
            spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, halo,
                Main.GameViewMatrix.TransformationMatrix);
            foreach (NPC npc in Main.ActiveNPCs) {
                if (npc.ModNPC is SageWhiteShadow shadow) {
                    shadow.DrawSilhouette(halo);
                }
            }
            gd.Textures[1] = null;
        }
    }
}
