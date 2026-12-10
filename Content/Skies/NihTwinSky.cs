using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace CalamityEntropy.Content.Skies
{
    /// <summary>虚寂双子暗幕:深蓝纯色罩,压暗原版视差背景</summary>
    public class NihTwinSky : CESkyBase
    {
        protected override bool KeepActive() => Main.LocalPlayer.Entropy().NihSky > 0;

        public override float GetCloudAlpha() => (1f - opacity) * 0.97f + 0.03f;

        protected override void DrawFront(SpriteBatch spriteBatch) {
            spriteBatch.Draw(CEUtils.pixelTex, CESkyDrawing.CallerFullscreen, new Color(0, 10, 60) * (0.85f * opacity));
        }
    }
}
