using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.StarDance
{
    /// <summary>
    /// 三体问题的施法体:跟着玩家,玩家周身亮起金光;玩家 12 格内三颗金色小恒星按软化引力混乱互绕,75 帧内由小到大凝成
    /// 成形后每颗每 18 帧朝光标射一发黑洞星,三颗错开 6 帧;离玩家超过 0.8 倍半径有弹簧拉回,最远不出 12 格
    /// 三星只算相对玩家的位置,初值由 ai[0] 种子推出,各端每帧同样积分;射弹只在使用者那端生成,魔力也只在那端扣
    /// </summary>
    public class StarDanceHeld : ModProjectile
    {
        #region 调参旋钮
        public const int Stars = 3;
        public const int FormFrames = 75;
        public const int FireInterval = 18;
        public const int FireStagger = 6;
        public const float Radius = 12f * 16f;
        /// <summary>软化引力:引力常数取到正三角排布时绕一圈约 2.5 秒,软化距离防止贴近时爆速</summary>
        public const float Gravity = 2200f;
        public const float Softening = 40f;
        public const float LeashStart = 0.8f;
        public const float LeashStiffness = 0.01f;
        public const float Damping = 0.998f;
        public const float MaxSpeed = 7f;
        public const float StartRadius = 90f;
        public const float StartSpeed = 3.6f;
        public const float DarkStarSpeed = 14f;
        public const float AimJitter = 0.08f;
        public const float StarSize = 14f;
        public const int TrailLength = 12;
        public const float LightStrength = 1.1f;
        #endregion

        private static readonly Color Gold = new(255, 196, 70);
        private static readonly Color PaleGold = new(255, 236, 170);

        public override string Texture => CEUtils.WhiteTexPath;

        private readonly Vector2[] offset = new Vector2[Stars];
        private readonly Vector2[] velocity = new Vector2[Stars];
        private readonly Vector2[,] trail = new Vector2[Stars, TrailLength];
        private int manaTimer;
        private bool seeded;
        private float Age => Projectile.localAI[0];
        private float Form => MathHelper.Clamp(Age / FormFrames, 0f, 1f);
        private Player Owner => Main.player[Projectile.owner];

        public override void SetDefaults() {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = false;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = 2;
        }

        public override bool? CanDamage() => false;

        public override void AI() {
            Player owner = Owner;
            if (!owner.active || owner.dead || owner.noItems || owner.CCed || owner.HeldItem.type != ModContent.ItemType<StarDance>()) {
                Projectile.Kill();
                return;
            }
            if (Projectile.owner == Main.myPlayer) {
                if (!owner.channel) {
                    Projectile.Kill();
                    return;
                }
                if (++manaTimer >= StarDance.ManaTick) {
                    manaTimer = 0;
                    if (!owner.CheckMana(owner.HeldItem, -1, true)) {
                        Projectile.Kill();
                        return;
                    }
                }
                Vector2 aim = (Main.MouseWorld - owner.Center).SafeNormalize(Vector2.UnitX);
                owner.ChangeDir(aim.X >= 0f ? 1 : -1);
                owner.itemRotation = MathF.Atan2(aim.Y * owner.direction, aim.X * owner.direction);
            }
            owner.itemTime = 2;
            owner.itemAnimation = 2;
            Projectile.Center = owner.Center;
            Projectile.timeLeft = 2;
            if (!seeded) {
                Seed();
            }
            Projectile.localAI[0]++;
            Step();
            for (int k = 0; k < Stars; k++) {
                for (int i = TrailLength - 1; i > 0; i--) {
                    trail[k, i] = trail[k, i - 1];
                }
                trail[k, 0] = owner.Center + offset[k];
            }
            Lighting.AddLight(owner.Center, Gold.ToVector3() * LightStrength * (0.5f + 0.5f * Form));
            for (int k = 0; k < Stars; k++) {
                Lighting.AddLight(owner.Center + offset[k], PaleGold.ToVector3() * 0.6f * Form);
            }
            if (Projectile.owner == Main.myPlayer && Age >= FormFrames) {
                for (int k = 0; k < Stars; k++) {
                    if (((int)Age - FormFrames + k * FireStagger) % FireInterval == 0) {
                        Fire(owner, k);
                    }
                }
            }
            if (!Main.dedServ && Age < FormFrames && Age % 2 == 0) {
                int k = (int)(Age / 2) % Stars;
                Vector2 at = owner.Center + offset[k];
                Vector2 from = at + Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(30f, 60f);
                Dust d = Dust.NewDustPerfect(from, DustID.GoldFlame, (at - from) * 0.08f, 0, default, 1.2f);
                d.noGravity = true;
            }
        }

        /// <summary>三星大致排成正三角,半径、角度与初速各带一点种子决定的扰动,混沌从这里开始</summary>
        private void Seed() {
            seeded = true;
            UnifiedRandom rng = new UnifiedRandom((int)Projectile.ai[0]);
            float spin = rng.NextBool() ? 1f : -1f;
            for (int k = 0; k < Stars; k++) {
                float a = MathHelper.TwoPi * k / Stars + rng.NextFloat(-0.3f, 0.3f);
                float r = StartRadius + rng.NextFloat(-15f, 15f);
                Vector2 dir = a.ToRotationVector2();
                offset[k] = dir * r;
                velocity[k] = dir.RotatedBy(MathHelper.PiOver2 * spin) * (StartSpeed + rng.NextFloat(-0.5f, 0.5f)) + dir * rng.NextFloat(-0.4f, 0.4f);
                for (int i = 0; i < TrailLength; i++) {
                    trail[k, i] = Projectile.Center + offset[k];
                }
            }
        }

        /// <summary>一帧的软化引力积分:先算全部加速度再一起更新,外加牵引弹簧、轻微阻尼与速度上限</summary>
        private void Step() {
            Span<Vector2> accel = stackalloc Vector2[Stars];
            for (int i = 0; i < Stars; i++) {
                Vector2 a = Vector2.Zero;
                for (int j = 0; j < Stars; j++) {
                    if (i == j) {
                        continue;
                    }
                    Vector2 d = offset[j] - offset[i];
                    float s = d.LengthSquared() + Softening * Softening;
                    a += d * (Gravity / (s * MathF.Sqrt(s)));
                }
                float len = offset[i].Length();
                float leash = Radius * LeashStart;
                if (len > leash) {
                    a -= offset[i] / len * ((len - leash) * LeashStiffness);
                }
                accel[i] = a;
            }
            for (int i = 0; i < Stars; i++) {
                Vector2 v = (velocity[i] + accel[i]) * Damping;
                if (v.LengthSquared() > MaxSpeed * MaxSpeed) {
                    v = v.SafeNormalize(Vector2.Zero) * MaxSpeed;
                }
                velocity[i] = v;
                Vector2 o = offset[i] + v;
                if (o.LengthSquared() > Radius * Radius) {
                    o = o.SafeNormalize(Vector2.Zero) * Radius;
                }
                offset[i] = o;
            }
        }

        private void Fire(Player owner, int k) {
            Vector2 from = owner.Center + offset[k];
            Vector2 dir = (Main.MouseWorld - from).SafeNormalize(Vector2.UnitX).RotatedBy(Main.rand.NextFloat(-AimJitter, AimJitter));
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), from, dir * DarkStarSpeed, ModContent.ProjectileType<StarDanceDarkStar>(),
                Projectile.damage, Projectile.knockBack, Projectile.owner, -1f);
        }

        private static readonly Vector2[] strip = new Vector2[TrailLength];

        public override bool PreDraw(ref Color lightColor) {
            Player owner = Owner;
            float f = Form;
            float time = Main.GlobalTimeWrappedHourly;
            GodDraw.BeginAdditive();
            GodDraw.Centered(GodDraw.Glow, owner.Center, GodDraw.Add(Gold, 0.35f * (0.4f + 0.6f * f)), 0f, new Vector2(owner.width * 3.4f, owner.height * 2.4f) / GodDraw.Glow.Size());
            for (int k = 0; k < Stars; k++) {
                for (int i = 0; i < TrailLength; i++) {
                    strip[i] = trail[k, i];
                }
                GodDraw.Strip(GodDraw.SoftLine, strip, t => StarSize * 0.6f * f * (1f - t), t => GodDraw.Add(Gold, 0.6f * f * (1f - t)));
                Vector2 at = owner.Center + offset[k];
                float s = StarSize * GodDraw.EaseOut(f) * (0.92f + 0.08f * MathF.Sin(time * 8f + k * 2f));
                GodDraw.Centered(GodDraw.Glow, at, GodDraw.Add(Gold, 0.8f), 0f, s * 6f / GodDraw.Glow.Width);
                GodDraw.Centered(GodDraw.Corona, at, GodDraw.Add(PaleGold, 0.6f), time * 1.2f + k, s * 3.6f / GodDraw.Corona.Width);
                GodDraw.Centered(GodDraw.Glow, at, GodDraw.Add(Color.White, 0.9f), 0f, s * 1.8f / GodDraw.Glow.Width);
                GodDraw.Centered(GodDraw.ThinStar, at, GodDraw.Add(Color.White, f), 0f, s / 36f);
            }
            GodDraw.End();
            return false;
        }
    }
}
