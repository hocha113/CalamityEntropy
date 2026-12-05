using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess
{
    /// <summary>
    /// 太阳女神的凤凰(替原版七彩矢):先散开减速,再在追踪窗内限速转向,过窗直飞,身后拖一条连续的橙色火带
    /// ai[0] 目标玩家下标,ai[1] 巡航速度;localAI[0] 存活帧
    /// </summary>
    public class SunGoddessBird : GodHostileProjectile
    {
        public override string Texture => "CalamityEntropy/Content/Items/Armor/Sunblaze/Sunbird";
        public override GodKind Kind => GodKind.Sun;
        public override int DefaultTimeLeft => SunDirector.PhoenixLife;

        /// <summary>火带头部可见半宽,鸟身高约 22,火带宽不低于身高一半</summary>
        private const float TrailHalfWidth = 9f;

        private float Age => Projectile.localAI[0];

        public override void SetStaticDefaults() {
            Main.projFrames[Type] = 8;
            ProjectileID.Sets.TrailCacheLength[Type] = SunDirector.PhoenixTrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 2;
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 900;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 26;
            Projectile.height = 26;
            Projectile.scale = 0.95f;
        }

        public override void AI() {
            Projectile.localAI[0]++;
            if (Age == 1f && !Main.dedServ) {
                SoundEngine.PlaySound(SoundID.DD2_PhantomPhoenixShot with { Volume = 0.3f, PitchVariance = 0.25f, MaxInstances = 3 }, Projectile.Center);
            }
            if (++Projectile.frameCounter >= 4) {
                Projectile.frameCounter = 0;
                Projectile.frame = (Projectile.frame + 1) % Main.projFrames[Type];
            }
            Projectile.Opacity = MathHelper.Clamp(Age / 8f, 0f, 1f) * MathHelper.Clamp(Projectile.timeLeft / 15f, 0f, 1f);

            float cruise = Projectile.ai[1] > 0f ? Projectile.ai[1] : SunDirector.PhoenixCruiseSpeed(1);
            if (Age < SunDirector.PhoenixGlideFrames) {
                Projectile.velocity *= 0.955f;
            }
            else if (Age < SunDirector.PhoenixGlideFrames + SunDirector.PhoenixHomingFrames) {
                Player target = TargetPlayer();
                if (target != null) {
                    float speed = MathHelper.Lerp(Projectile.velocity.Length(), cruise, 0.08f);
                    float current = Projectile.velocity.ToRotation();
                    float want = (target.Center - Projectile.Center).ToRotation();
                    float turn = MathHelper.Clamp(MathHelper.WrapAngle(want - current), -SunDirector.PhoenixTurnRate, SunDirector.PhoenixTurnRate);
                    Projectile.velocity = (current + turn).ToRotationVector2() * speed;
                }
            }
            else if (Projectile.velocity.Length() < SunDirector.PhoenixMaxSpeed) {
                Projectile.velocity *= 1.012f;
            }
            Projectile.rotation = Projectile.velocity.ToRotation();

            Lighting.AddLight(Projectile.Center, 1f, 0.6f, 0.2f);
            if (!Main.dedServ && Main.rand.NextBool(3)) {
                Vector2 tail = Projectile.Center - Projectile.velocity.SafeNormalize(Vector2.Zero) * 14f + Main.rand.NextVector2Circular(8f, 8f);
                Dust d = Dust.NewDustPerfect(tail, DustID.SolarFlare, -Projectile.velocity * 0.15f, 100, default, Main.rand.NextFloat(0.8f, 1.2f));
                d.noGravity = true;
            }
        }

        private Player TargetPlayer() {
            int index = (int)Projectile.ai[0];
            if (index < 0 || index >= Main.maxPlayers) {
                return null;
            }
            Player player = Main.player[index];
            return player.active && !player.dead ? player : null;
        }

        public override bool? CanDamage() => Projectile.Opacity > 0.6f ? null : false;

        public override void OnKill(int timeLeft) {
            if (Main.dedServ) {
                return;
            }
            for (int i = 0; i < 8; i++) {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.SolarFlare, Main.rand.NextVector2Circular(5f, 5f), 100, default, Main.rand.NextFloat(0.9f, 1.4f));
                d.noGravity = true;
            }
        }

        /// <summary>贴图鸟头朝右,往左飞时竖直翻转保持背朝上;火带、残影、描边、本体都在默认批次里画完</summary>
        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            int frameHeight = tex.Height / Main.projFrames[Type];
            Rectangle frame = new(0, frameHeight * Projectile.frame, tex.Width, frameHeight - 2);
            Vector2 origin = frame.Size() / 2f;
            SpriteEffects effects = Projectile.velocity.X < 0f ? SpriteEffects.FlipVertically : SpriteEffects.None;
            float opacity = Projectile.Opacity;
            Vector2 half = Projectile.Size / 2f;
            Texture2D streak = SunGoddessFx.Streak;

            //连续火带:暗琥珀衬底 → 橙身 → 金芯
            Vector2 prev = Projectile.Center - Projectile.velocity.SafeNormalize(Vector2.UnitX) * 6f;
            int count = Projectile.oldPos.Length;
            for (int i = 1; i < count; i++) {
                Vector2 old = Projectile.oldPos[i];
                if (old == Vector2.Zero) {
                    break;
                }
                Vector2 point = old + half;
                float t = i / (float)(count - 1);
                float w = TrailHalfWidth * (1f - 0.8f * t);
                float fade = opacity * (1f - t);
                SunGoddessFx.Segment(streak, prev, point, w * 1.5f, SunGoddessFx.Solid(SunGoddessFx.DarkAmber, 0.4f * fade));
                SunGoddessFx.Segment(streak, prev, point, w, SunGoddessFx.Glow(Color.Lerp(SunGoddessFx.Orange, SunGoddessFx.Amber, t), 0.85f * fade));
                SunGoddessFx.Segment(streak, prev, point, w * 0.4f, SunGoddessFx.Glow(SunGoddessFx.Gold, 0.8f * fade * (1f - t)));
                prev = point;
            }

            for (int i = count - 1; i > 0; i -= 3) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = 1f - i / (float)count;
                Main.spriteBatch.Draw(tex, Projectile.oldPos[i] + half - Main.screenPosition, frame, SunGoddessFx.Glow(SunGoddessFx.Orange, 0.45f * t * opacity),
                    Projectile.oldRot[i], origin, Projectile.scale * (0.8f + 0.2f * t), effects, 0f);
            }

            Vector2 pos = Projectile.Center - Main.screenPosition;
            SunGoddessFx.Dot(SunGoddessFx.Soft, Projectile.Center, SunGoddessFx.Glow(SunGoddessFx.Orange, 0.6f * opacity), 110f);
            for (int i = 0; i < 4; i++) {
                Vector2 offset = (MathHelper.PiOver2 * i + MathHelper.PiOver4).ToRotationVector2() * 2f;
                Main.spriteBatch.Draw(tex, pos + offset, frame, SunGoddessFx.Solid(SunGoddessFx.DarkAmber, 0.85f * opacity), Projectile.rotation, origin,
                    Projectile.scale, effects, 0f);
            }
            Main.spriteBatch.Draw(tex, pos, frame, Color.White * opacity, Projectile.rotation, origin, Projectile.scale, effects, 0f);
            Main.spriteBatch.Draw(tex, pos, frame, SunGoddessFx.Glow(SunGoddessFx.Gold, 0.3f * opacity), Projectile.rotation, origin, Projectile.scale * 1.08f, effects, 0f);
            return false;
        }
    }
}
