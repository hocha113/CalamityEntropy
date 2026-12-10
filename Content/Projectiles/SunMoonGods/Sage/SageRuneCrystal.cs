using CalamityEntropy.Content.NPCs.SunMoonGods.Sage;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Projectiles.Prophet;
using CalamityEntropy.Core.Graphics;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Sage
{
    /// <summary>
    /// 先知符文晶簇的深蓝版:晶体沿直线一节节长出、碎裂前抖动,判定与灵魂紊乱继承先知,存在时间是先知的两倍
    /// 绘制照原版顺序:碎裂前的加法外光(六向错开)→ 晶体本体,晶体本体染冰蓝,外光染深蓝
    /// </summary>
    public class SageRuneCrystal : RuneCrystalTop, ISageProjectile
    {
        public override string Texture => "CalamityEntropy/Content/Projectiles/Prophet/RuneCrystalTop";

        public override void SetDefaults() {
            base.SetDefaults();
            Projectile.timeLeft = SageDirector.CrystalLife;
        }

        /// <summary>碎裂前 60 帧开始抖,外光偏移 4 像素、六个方向</summary>
        private const int ShakeFrames = 60;
        private const float ShakeRadius = 6f;
        private const float GlowOffset = 4f;
        private static readonly Color BodyTint = new Color(176, 202, 255);

        public override bool PreDraw(ref Color lightColor) {
            Texture2D seg = CrystalTex.Value;
            Texture2D tip = TextureAssets.Projectile[Type].Value;
            float shake = Projectile.timeLeft < ShakeFrames ? (ShakeFrames - Projectile.timeLeft) / (float)ShakeFrames : 0f;
            float rotation = Projectile.velocity.ToRotation();
            List<Vector2> offset = new(segs.Count);
            for (int i = 0; i < segs.Count; i++) {
                offset.Add(CEUtils.randomPointInCircle(shake * ShakeRadius));
            }
            Vector2 tipOffset = CEUtils.randomPointInCircle(shake * ShakeRadius);

            if (shake > 0.01f) {
                Main.spriteBatch.UseAdditive();
                Color glow = SageVfx.RuneBlue * shake;
                for (float a = 0; a < MathHelper.TwoPi; a += MathHelper.Pi / 3f) {
                    Vector2 o = a.ToRotationVector2() * GlowOffset;
                    for (int i = 0; i < segs.Count; i++) {
                        Main.EntitySpriteDraw(seg, segs[i] - Main.screenPosition + offset[i] + o, null, glow, rotation, seg.Size() * 0.5f, Projectile.scale, SpriteEffects.None);
                    }
                    Main.EntitySpriteDraw(tip, Projectile.Center - Main.screenPosition + tipOffset + o, null, glow, rotation, tip.Size() * 0.5f, Projectile.scale, SpriteEffects.None);
                }
                Main.spriteBatch.ExitShaderRegion();
            }
            for (int i = 0; i < segs.Count; i++) {
                Main.EntitySpriteDraw(seg, segs[i] - Main.screenPosition + offset[i], null, BodyTint, rotation, seg.Size() * 0.5f, Projectile.scale, SpriteEffects.None);
            }
            Main.EntitySpriteDraw(tip, Projectile.Center - Main.screenPosition + tipOffset, null, BodyTint, rotation, tip.Size() * 0.5f, Projectile.scale, SpriteEffects.None);
            return false;
        }
    }
}
