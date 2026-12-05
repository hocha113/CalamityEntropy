using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>
    /// 彩色辉星:白色四芒十字星芒,身后一小段七彩拖尾,和玩家差不多大;满屏可能上百颗,由 VSlimeRenderer 合批画
    /// ai[0] 运动方式,ai[1] ai[2] 按方式解读:
    /// 0 扩散:速度每帧乘 ai[1](0 当 1),到 ai[2] 封顶(0 当 30);1 坠落:原地凝出后向下加速;2 追踪:蓝色,追最近的玩家一段时间
    /// 3 吸入:ai[1] 本体下标,被拉向本体并在 ai[2] 半径内没入;4 天降:直接向下加速
    /// 色相按 identity 取,各端一致;伤害 128 / 256 / 384
    /// </summary>
    public class VSlimeStar : VSlimeBatchedProjectile
    {
        public const int ModeBurst = 0;
        public const int ModeRain = 1;
        public const int ModeHoming = 2;
        public const int ModeFeed = 3;
        public const int ModeSky = 4;

        public const float HitRadius = 14f;
        private const int TrailLength = 10;
        private const float TrailWidth = 8f;
        /// <summary>Star2 贴图 128 像素,星芒约 54 像素</summary>
        private const float CrossScale = 0.42f;

        public override string Texture => "CalamityEntropy/Assets/Extra/Star2";

        private int Mode => (int)Projectile.ai[0];
        private float Age => Projectile.localAI[0];
        private float Hue => Mode == ModeHoming ? 0.6f : Projectile.identity * 0.61803f % 1f;
        private float Appear => GodDraw.Span(Age, 0f, 6f) * GodDraw.Span(Projectile.timeLeft, 0f, 12f);

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 28;
            Projectile.height = 28;
        }

        public override void AI() {
            //timeLeft 不过线,首帧各端按方式自己定
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = Mode switch {
                    ModeRain => 300,
                    ModeFeed => 240,
                    ModeHoming => 260,
                    _ => 240,
                };
            }
            Projectile.localAI[0]++;
            Vector2 v = Projectile.velocity;
            switch (Mode) {
                case ModeBurst: {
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
                    v.Y = Math.Min(v.Y + 0.25f, 17f);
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
                    //引力随距离变强:外圈只拐出一道弧,越靠近越快,最后拉成一根丝没进视界
                    Vector2 to = boss.NPC.Center - Projectile.Center;
                    float d = to.Length();
                    if (d < Projectile.ai[2] * 0.85f) {
                        Projectile.Kill();
                        return;
                    }
                    v += to / Math.Max(d, 1f) * (0.45f + 900f / Math.Max(d, 120f));
                    if (v.LengthSquared() > 34f * 34f) {
                        v = v.SafeNormalize(Vector2.Zero) * 34f;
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

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => Age > 4f && CircleHits(Projectile.Center, HitRadius, targetHitbox);

        internal override void AddTrail() {
            float a = Appear;
            if (a <= 0.01f || VSlimeTrail.Gather(Projectile, TrailLength + 1) < 2) {
                return;
            }
            if (Mode == ModeHoming) {
                VSlimeTrail.AddLerp(TrailWidth, new Color(170, 220, 255), new Color(40, 70, 210), 0.95f * a);
            }
            else {
                VSlimeTrail.AddRainbow(TrailWidth, Hue, 0.55f, 0.95f * a);
            }
        }

        /// <summary>光晕、主星芒、斜向小星芒,白芯压在最上面</summary>
        internal override void DrawLight(SpriteBatch sb) {
            float a = Appear;
            if (a <= 0.01f) {
                return;
            }
            Texture2D cross = GodDraw.ThinStar;
            Texture2D glow = GodDraw.Glow;
            Vector2 pos = Projectile.Center - Main.screenPosition;
            Color hue = Mode == ModeHoming ? new Color(110, 170, 255) : Main.hslToRgb(Hue, 1f, 0.62f);
            float twinkle = 0.85f + 0.15f * MathF.Sin(Age * 0.4f + Projectile.identity);
            sb.Draw(glow, pos, null, GodDraw.Add(hue, 0.55f * a), 0f, glow.Size() / 2f, 0.3f, SpriteEffects.None, 0f);
            sb.Draw(cross, pos, null, GodDraw.Add(hue, 0.8f * a), Projectile.rotation + MathHelper.PiOver4, cross.Size() / 2f, CrossScale * 0.5f, SpriteEffects.None, 0f);
            sb.Draw(cross, pos, null, GodDraw.Add(Color.White, a * twinkle), 0f, cross.Size() / 2f, new Vector2(CrossScale * 0.8f, CrossScale), SpriteEffects.None, 0f);
            sb.Draw(glow, pos, null, GodDraw.Add(Color.White, 0.7f * a), 0f, glow.Size() / 2f, 0.07f, SpriteEffects.None, 0f);
        }
    }
}
