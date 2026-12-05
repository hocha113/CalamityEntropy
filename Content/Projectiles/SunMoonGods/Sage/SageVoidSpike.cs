using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage;
using CalamityEntropy.Content.Projectiles.Prophet;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Sage
{
    /// <summary>
    /// 先知虚空触手的深蓝版:伸缩、判定与灵魂紊乱继承先知,本体由 SageKitRenderer 集中画
    /// 触手沿出生方向排 24 个点,横向按正弦摆动,和原版逐点一致;贴图是真 alpha,染深蓝当实体,再叠一道浅蓝芯
    /// </summary>
    public class SageVoidSpike : ProphetVoidSpike, ISageProjectile
    {
        public override string Texture => "CalamityEntropy/Content/Projectiles/Prophet/ProphetVoidSpike";

        /// <summary>原版的点数、分母与摆幅系数</summary>
        private const int Points = 24;
        private const float PointDivisor = 31f;
        private const float WiggleAmp = 0.032f;
        /// <summary>伸出 70 帧之后才有判定,之前摆幅减半</summary>
        private const int LiveAge = 70;
        private const float HalfWidth = 12f;
        private static readonly Color BodyTint = new Color(120, 160, 255);

        private readonly List<Vector2> points = new(Points + 1);

        public override bool PreDraw(ref Color lightColor) => false;

        private void BuildPoints() {
            points.Clear();
            Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            Vector2 normal = dir.RotatedBy(MathHelper.PiOver2);
            float amp = Projectile.ai[0] < LiveAge ? 0.5f : 1f;
            points.Add(Projectile.Center);
            for (int i = 0; i < Points; i++) {
                float k = i / PointDivisor;
                float wiggle = MathF.Sin(Main.GlobalTimeWrappedHourly * 12f + i * 0.26f) * k * length * WiggleAmp * amp;
                points.Add(Projectile.Center + dir * (length * k) + normal * wiggle);
            }
        }

        /// <summary>实体层,批次须是 GodDraw.BeginStraightAlpha</summary>
        internal void DrawSolid() {
            if (length < 2f) {
                return;
            }
            BuildPoints();
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            float a = Projectile.Opacity;
            GodDraw.Strip(tex, points, _ => HalfWidth, _ => GodDraw.Straight(BodyTint, a));
        }

        /// <summary>光层,批次须是 GodDraw.BeginAdditive;只在伸出后亮起</summary>
        internal void DrawLight() {
            if (points.Count < 2) {
                return;
            }
            float live = Projectile.ai[0] < LiveAge ? 0.35f : 1f;
            float a = Projectile.Opacity * live;
            GodDraw.Strip(GodDraw.SoftLine, points, t => 4f * (1f - t * 0.7f), t => GodDraw.Add(Color.Lerp(SageVfx.RuneCore, SageVfx.RuneBlue, t), 0.8f * a));
        }
    }
}
