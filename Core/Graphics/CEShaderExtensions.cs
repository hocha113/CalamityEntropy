using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Graphics.Shaders;

namespace CalamityEntropy.Core.Graphics
{
    /// <summary>着色器与 SpriteBatch 绘制扩展</summary>
    public static class CEShaderExtensions
    {
        /// <summary>按槽位(0/1/2)设置 MiscShaderData 采样贴图</summary>
        public static MiscShaderData SetShaderTexture(this MiscShaderData shader, Asset<Texture2D> texture, int index = 1) {
            return index switch {
                0 => shader.UseImage0(texture),
                2 => shader.UseImage2(texture),
                _ => shader.UseImage1(texture),
            };
        }

        /// <summary>切到 Immediate 批次应用着色器</summary>
        public static void EnterShaderRegion(this SpriteBatch spriteBatch, BlendState newBlendState = null, Effect effect = null, Matrix? matrix = null) {
            spriteBatch.End();
            spriteBatch.Begin(SpriteSortMode.Immediate, newBlendState ?? BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, effect, matrix ?? Main.GameViewMatrix.TransformationMatrix);
        }

        /// <summary>恢复默认 Deferred/AlphaBlend 批次</summary>
        public static void ExitShaderRegion(this SpriteBatch spriteBatch, Matrix? matrix = null) {
            spriteBatch.End();
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, matrix ?? Main.GameViewMatrix.TransformationMatrix);
        }
    }
}
