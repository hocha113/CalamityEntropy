using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.StarDance
{
    /// <summary>
    /// 三体问题的施法体:跟着玩家,三颗金色恒星在0~16格不同半径的圆形轨道上以互异角速度环绕玩家公转
    /// 75帧内展开成形,成形后每颗每18帧朝光标射一发黑洞星(三颗错开6帧);初角由ai[0]种子推出,各端同算
    /// </summary>
    public class StarDanceHeld : ModProjectile
    {
        #region 调参旋钮
        public const int Stars = 3;
        public const int FormFrames = 75;
        public const int FireInterval = 18;
        public const int FireStagger = 6;
        public const float DarkStarSpeed = 14f;
        public const float AimJitter = 0.08f;
        public const float StarSize = 21f; //恒星半径+50%(14->21)
        public const int TrailLength = 18;
        public const float LightStrength = 1.2f;
        //三颗恒星各自的圆形轨道半径(0~16格内互异)与公转角速度(rad/帧,互异)
        private static readonly float[] OrbitRadii = { 6.5f * 16f, 11f * 16f, 15.5f * 16f };
        private static readonly float[] OrbitSpeeds = { 0.072f, -0.048f, 0.032f };
        #endregion

        private static readonly Color Gold = new(255, 196, 70);
        private static readonly Color PaleGold = new(255, 236, 170);

        public override string Texture => CEUtils.WhiteTexPath;

        private readonly float[] startAngles = new float[Stars];
        private readonly Vector2[] offset = new Vector2[Stars];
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
                Lighting.AddLight(owner.Center + offset[k], PaleGold.ToVector3() * 0.75f * Form);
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
                Vector2 from = at + Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(36f, 72f);
                Dust d = Dust.NewDustPerfect(from, DustID.GoldFlame, (at - from) * 0.08f, 0, default, 1.3f);
                d.noGravity = true;
            }
        }

        private void Seed() {
            seeded = true;
            UnifiedRandom rng = new UnifiedRandom((int)Projectile.ai[0]);
            float baseRot = rng.NextFloat(MathHelper.TwoPi);
            for (int k = 0; k < Stars; k++) {
                startAngles[k] = baseRot + MathHelper.TwoPi * k / Stars + rng.NextFloat(-0.25f, 0.25f);
                offset[k] = startAngles[k].ToRotationVector2() * (OrbitRadii[k] * 0.3f);
                for (int i = 0; i < TrailLength; i++) {
                    trail[k, i] = Projectile.Center + offset[k];
                }
            }
        }

        /// <summary>各恒星按各自固定半径与角速度做匀速圆周运动,成形期平滑舒展至目标轨道</summary>
        private void Step() {
            float expand = MathHelper.Lerp(0.3f, 1f, GodDraw.EaseOut(Form));
            for (int k = 0; k < Stars; k++) {
                float angle = startAngles[k] + Age * OrbitSpeeds[k];
                offset[k] = angle.ToRotationVector2() * (OrbitRadii[k] * expand);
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
                GodDraw.Strip(GodDraw.SoftLine, strip, t => StarSize * 0.65f * f * (1f - t), t => GodDraw.Add(Gold, 0.65f * f * (1f - t)));
                GodDraw.Strip(GodDraw.SoftLine, strip, t => StarSize * 0.25f * f * (1f - t), t => GodDraw.Add(PaleGold, 0.75f * f * (1f - t)));
                Vector2 at = owner.Center + offset[k];
                float s = StarSize * GodDraw.EaseOut(f) * (0.92f + 0.08f * MathF.Sin(time * 8f + k * 2f));
                GodDraw.Centered(GodDraw.Glow, at, GodDraw.Add(Gold, 0.85f), 0f, s * 6f / GodDraw.Glow.Width);
                GodDraw.Centered(GodDraw.Corona, at, GodDraw.Add(PaleGold, 0.65f), time * 1.2f + k, s * 3.6f / GodDraw.Corona.Width);
                GodDraw.Centered(GodDraw.Glow, at, GodDraw.Add(Color.White, 0.9f), 0f, s * 1.8f / GodDraw.Glow.Width);
                GodDraw.Centered(GodDraw.ThinStar, at, GodDraw.Add(Color.White, f), 0f, s / 36f);
            }
            GodDraw.End();
            return false;
        }
    }
}
