using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>
    /// 彩色/大号紫色辉星(VSlimeRenderer合批,色相按identity各端一致)
    /// ai[0]:0扩散(ai[1]倍率,ai[2]上限),1坠落,2蓝追踪,3吸入(ai[1]本体,ai[2]半径),4天降,5大号紫星(ai[1]倍率,ai[2]上限)
    /// </summary>
    public class VSlimeStar : VSlimeBatchedProjectile
    {
        public const int ModeBurst = 0;
        public const int ModeRain = 1;
        public const int ModeHoming = 2;
        public const int ModeFeed = 3;
        public const int ModeSky = 4;
        public const int ModeRiftPurple = 5;

        public const float HitRadius = 21f;
        private const int TrailLength = 10;
        private const float TrailWidth = 12f;
        private const float CrossScale = 0.63f; //Star2(128px)缩放后星芒约81px

        public override string Texture => "CalamityEntropy/Assets/Extra/Star2";

        private int Mode => (int)Projectile.ai[0];
        private bool IsLargePurple => Mode == ModeRiftPurple;
        private float VisualScale => IsLargePurple ? VSlimeDirector.RiftStarScale : 1f;
        private float EffectiveHitRadius => IsLargePurple ? HitRadius * 1.35f : HitRadius;
        private float Age => Projectile.localAI[0];
        private float Hue => Mode == ModeHoming ? 0.6f : IsLargePurple ? 0.78f : Projectile.identity * 0.61803f % 1f;
        private float Appear => GodDraw.Span(Age, 0f, 6f) * GodDraw.Span(Projectile.timeLeft, 0f, 12f);

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 42;
            Projectile.height = 42;
        }

        public override void AI() {
            //timeLeft不同步,首帧按模式初始化
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = Mode switch {
                    ModeRain => 300,
                    ModeFeed => 360,
                    ModeHoming => 260,
                    ModeRiftPurple => 220,
                    ModeSky => 300,
                    _ => 240,
                };
            }
            Projectile.localAI[0]++;
            Vector2 v = Projectile.velocity;
            switch (Mode) {
                case ModeBurst:
                case ModeRiftPurple: {
                    float accel = Projectile.ai[1] > 0f ? Projectile.ai[1] : 1f;
                    float max = Projectile.ai[2] > 0f ? Projectile.ai[2] : 30f;
                    if (v.LengthSquared() < max * max) {
                        v *= accel;
                    }
                    break;
                }
                case ModeRain:
                    if (Age < VSlimeDirector.RainHold) {
                        v *= 0.9f;
                    }
                    else {
                        v.Y = Math.Min(v.Y + VSlimeDirector.RainAccel, VSlimeDirector.RainMaxSpeed);
                        v.X *= 0.98f;
                    }
                    break;
                case ModeSky:
                    v.Y = Math.Min(v.Y + VSlimeDirector.FlashStarAccel, VSlimeDirector.FlashStarMaxSpeed);
                    break;
                case ModeHoming:
                    if (Age < VSlimeDirector.HomingFrames) {
                        Player p = Main.player[Player.FindClosest(Projectile.position, Projectile.width, Projectile.height)];
                        if (p.active && !p.dead) {
                            float current = v.ToRotation();
                            float turn = MathHelper.Clamp(MathHelper.WrapAngle((p.Center - Projectile.Center).ToRotation() - current), -VSlimeDirector.HomingTurn, VSlimeDirector.HomingTurn);
                            v = (current + turn).ToRotationVector2() * VSlimeDirector.HomingSpeed;
                        }
                    }
                    break;
                case ModeFeed: {
                    var boss = OwnerBoss(Projectile.ai[1]);
                    if (boss == null) {
                        Projectile.Kill();
                        return;
                    }
                    //近距引力增强拉丝没入视界
                    Vector2 to = boss.NPC.Center - Projectile.Center;
                    float d = to.Length();
                    if (d < Projectile.ai[2] * 0.85f) {
                        Projectile.Kill();
                        return;
                    }
                    v += to / Math.Max(d, 1f) * (VSlimeDirector.HoleFeedPull + VSlimeDirector.HoleFeedPullNear / Math.Max(d, 120f));
                    if (v.LengthSquared() > VSlimeDirector.HoleFeedMaxSpeed * VSlimeDirector.HoleFeedMaxSpeed) {
                        v = v.SafeNormalize(Vector2.Zero) * VSlimeDirector.HoleFeedMaxSpeed;
                    }
                    break;
                }
            }
            Projectile.velocity = v;
            Projectile.rotation += 0.03f;
            if (!Main.dedServ) {
                Vector3 light = Main.hslToRgb(Hue, 1f, 0.6f).ToVector3() * 0.35f;
                Lighting.AddLight(Projectile.Center, light);
            }
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => Age > 4f && CircleHits(Projectile.Center, EffectiveHitRadius, targetHitbox);

        internal override void AddTrail() {
            float a = Appear;
            if (a <= 0.01f || VSlimeTrail.Gather(Projectile, TrailLength + 1) < 2) {
                return;
            }
            if (Mode == ModeHoming) {
                VSlimeTrail.AddLerp(TrailWidth, new Color(170, 220, 255), new Color(40, 70, 210), 0.95f * a);
            }
            else if (IsLargePurple) {
                VSlimeTrail.AddLerp(TrailWidth * 1.55f, new Color(220, 150, 255), new Color(105, 35, 215), 0.95f * a);
                VSlimeTrail.AddLerp(TrailWidth * 0.65f, new Color(255, 235, 255), new Color(185, 110, 255), 0.85f * a);
            }
            else {
                VSlimeTrail.AddRainbow(TrailWidth, Hue, 0.55f, 0.95f * a);
            }
        }

        /// <summary>光晕、星芒与白芯叠加绘制</summary>
        internal override void DrawLight(SpriteBatch sb) {
            float a = Appear;
            if (a <= 0.01f) {
                return;
            }
            Texture2D cross = GodDraw.ThinStar;
            Texture2D glow = GodDraw.Glow;
            Vector2 pos = Projectile.Center - Main.screenPosition;
            Color hue = Mode == ModeHoming ? new Color(110, 170, 255)
                : IsLargePurple ? new Color(195, 100, 255)
                : Main.hslToRgb(Hue, 1f, 0.62f);
            float vs = VisualScale;
            float twinkle = 0.85f + 0.15f * MathF.Sin(Age * 0.4f + Projectile.identity);
            sb.Draw(glow, pos, null, GodDraw.Add(hue, (IsLargePurple ? 0.7f : 0.55f) * a), 0f, glow.Size() / 2f, 0.45f * vs, SpriteEffects.None, 0f);
            sb.Draw(cross, pos, null, GodDraw.Add(hue, (IsLargePurple ? 0.95f : 0.8f) * a), Projectile.rotation + MathHelper.PiOver4, cross.Size() / 2f, CrossScale * 0.5f * vs, SpriteEffects.None, 0f);
            sb.Draw(cross, pos, null, GodDraw.Add(Color.White, a * twinkle), 0f, cross.Size() / 2f, new Vector2(CrossScale * 0.8f, CrossScale) * vs, SpriteEffects.None, 0f);
            sb.Draw(glow, pos, null, GodDraw.Add(Color.White, (IsLargePurple ? 0.85f : 0.7f) * a), 0f, glow.Size() / 2f, 0.105f * vs, SpriteEffects.None, 0f);
        }
    }
}
