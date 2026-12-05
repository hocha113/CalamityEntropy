using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage;
using CalamityEntropy.Content.Projectiles.Prophet;
using CalamityEntropy.Core.Graphics;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.Graphics.Shaders;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Sage
{
    /// <summary>先知符文飞剑的深蓝版:散开、转向与 80 帧后的突刺继承先知,拖尾从天蓝换成深蓝到冰蓝,剑身染冰蓝</summary>
    public class SageRuneSword : RuneSword, ISageProjectile
    {
        public override string Texture => "CalamityEntropy/Content/Projectiles/Prophet/RuneSword";

        private static readonly Color BladeTint = new Color(186, 208, 255);

        private Color TrailColor(float completion, Vector2 vertex) {
            float breathe = MathHelper.Lerp(0.65f, 1f, MathF.Cos(-Main.GlobalTimeWrappedHourly * 3f) * 0.5f + 0.5f);
            float fade = Utils.GetLerpValue(1f, 0.64f, completion, true);
            Color end = Color.Lerp(SageVfx.RuneBlue, SageVfx.RuneLight, MathF.Sin(completion * MathHelper.Pi * 1.6f - Main.GlobalTimeWrappedHourly * 4f) * 0.5f + 0.5f);
            return Color.Lerp(SageVfx.RuneCore, end, breathe) * fade;
        }

        public override bool PreDraw(ref Color lightColor) {
            GameShaders.Misc["CalamityEntropy:TrailStreak"].SetShaderTexture(CEExtraAssets.StreakFadedAsset);
            CEPrimitiveRenderer.RenderTrail(Projectile.oldPos, new CEPrimitiveSettings(WidthFunction, TrailColor, (_, _) => Projectile.Size * 0.5f,
                shader: GameShaders.Misc["CalamityEntropy:TrailStreak"]), 30);
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, null, BladeTint, Projectile.rotation, tex.Size() / 2f, Projectile.scale, SpriteEffects.None, 0);
            return false;
        }
    }
}
