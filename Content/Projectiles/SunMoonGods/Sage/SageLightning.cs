using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.Buffs;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Sage
{
    /// <summary>
    /// 先知脉冲束的深蓝版:出生时沿速度方向随机折出 240 个点,80 帧内各点向中线收拢,第 81 帧起成束劈下、20 帧收窄
    /// 先知原类的点列是私有的,这里照它的生成与判定逐行复刻,只换绘制:预告是细浅蓝线,劈下是深蓝宽带加白芯
    /// 点列的折线各端各自掷,只是表现;判定按各端自己的点列,与原版一致
    /// </summary>
    public class SageLightning : ModProjectile, ISageProjectile
    {
        public override string Texture => "CalamityEntropy/Assets/Extra/white";

        private const int PointCount = 240;
        private const float Scatter = 32f;
        private const float ScatterScale = 1.64f;
        private const float Converge = 0.1f;
        private const float ConvergeDrag = 0.94f;
        private const float StepScale = 0.8f;
        private const float Wobble = 0.2f;
        /// <summary>第 80 帧响雷,81 帧起有判定,共存活 100 帧</summary>
        private const int StrikeAt = 80;
        private const int Life = 100;
        private const float StrikeHalfWidth = 26f;
        private const int HitWidth = 4;

        private readonly List<Vector2> points = new();
        private readonly List<Vector2> pointVels = new();

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 4000;
        }

        public override void SetDefaults() {
            Projectile.width = 1;
            Projectile.height = 1;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ArmorPenetration = 12;
            Projectile.timeLeft = Life;
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo info) {
            target.AddDebuffFixed(ModContent.BuffType<SoulDisorder>(), SageDirector.SoulDisorderFrames);
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            if (points.Count == 0) {
                Projectile.Center -= Projectile.velocity;
                Vector2 p = Projectile.Center;
                Vector2 v = Projectile.velocity;
                for (int i = 0; i < PointCount; i++) {
                    Vector2 rd = CEUtils.randomPointInCircle(Scatter);
                    points.Add(p + rd * ScatterScale);
                    pointVels.Add(-rd * Converge);
                    p += v * StepScale;
                    v = v.RotatedByRandom(Wobble);
                }
            }
            Projectile.ai[0]++;
            if (Projectile.ai[0] == StrikeAt && !Main.dedServ) {
                SoundEngine.PlaySound(new SoundStyle("CalamityEntropy/Assets/Sounds/flashback"), Projectile.Center);
                ScreenShaker.AddShake(new ScreenShaker.NoDirQuickShake(6));
            }
            if (Projectile.ai[0] < StrikeAt) {
                for (int i = 0; i < points.Count; i++) {
                    points[i] += pointVels[i];
                    pointVels[i] *= ConvergeDrag;
                }
            }
        }

        public override bool CanHitPlayer(Player target) => Projectile.ai[0] > StrikeAt;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            for (int i = 1; i < points.Count; i++) {
                if (CEUtils.LineThroughRect(points[i - 1], points[i], targetHitbox, HitWidth)) {
                    return true;
                }
            }
            return false;
        }

        public override bool PreDraw(ref Color lightColor) {
            if (points.Count < 2) {
                return false;
            }
            float age = Projectile.ai[0];
            GodDraw.BeginAdditive();
            if (age > StrikeAt) {
                //劈下:深蓝宽带垫色,白芯走原版的 Streak2 滚动纹理
                float width = (20f - (age - StrikeAt)) / 20f;
                float scroll = -16f * Main.GlobalTimeWrappedHourly;
                GodDraw.Strip(GodDraw.SoftLine, points, _ => StrikeHalfWidth * 1.8f * width, _ => GodDraw.Add(SageVfx.RuneBlue, 0.75f));
                GodDraw.Strip(CEExtraAssets.Streak2, points, _ => StrikeHalfWidth * width, _ => GodDraw.Add(SageVfx.RuneCore, 1f), scroll, scroll + PointCount * 0.1f);
            }
            else {
                //预告:收拢中的细线,越到劈下越亮
                float a = 0.6f * (age / StrikeAt);
                GodDraw.Strip(CEUtils.getExtraTex("white"), points, _ => 1.6f, _ => GodDraw.Add(SageVfx.RuneLight, a));
            }
            GodDraw.End();
            return false;
        }
    }
}
