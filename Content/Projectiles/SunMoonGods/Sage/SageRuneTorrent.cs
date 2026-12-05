using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage;
using CalamityEntropy.Content.Projectiles.Prophet;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Sage
{
    /// <summary>
    /// 先知符文洪流的深蓝版:飞行、摆动与灵魂紊乱全部继承先知,只换绘制
    /// 原版的条带只画在像素层里且按类型认,换色版由 SageKitRenderer 集中画:真 alpha 的深蓝实体带垫底,加法的浅蓝芯压在上面
    /// </summary>
    public class SageRuneTorrent : RuneTorrent, ISageProjectile
    {
        /// <summary>实体带与光芯的半宽,原版条带半宽 6</summary>
        private const float BodyHalfWidth = 7f;
        private const float CoreHalfWidth = 3.2f;
        private const float HeadGlowScale = 0.11f;

        public override bool PreDraw(ref Color lightColor) => false;

        /// <summary>实体层,批次须是 GodDraw.BeginStraightAlpha</summary>
        internal void DrawSolid(Texture2D body) {
            float s = Projectile.scale;
            GodDraw.Strip(body, odp, t => BodyHalfWidth * s * MathF.Sqrt(t), t => GodDraw.Straight(Color.Lerp(SageVfx.RuneDeep, SageVfx.RuneBlue, t), 0.85f * t));
        }

        /// <summary>光层,批次须是 GodDraw.BeginAdditive</summary>
        internal void DrawLight() {
            float s = Projectile.scale;
            GodDraw.Strip(GodDraw.SoftLine, odp, t => CoreHalfWidth * s * t, t => GodDraw.Add(Color.Lerp(SageVfx.RuneBlue, SageVfx.RuneCore, t), 0.9f * t));
            Vector2 head = odp[^1];
            GodDraw.Centered(GodDraw.Glow, head, GodDraw.Add(SageVfx.RuneLight, 0.55f), 0f, HeadGlowScale * s);
        }
    }
}
