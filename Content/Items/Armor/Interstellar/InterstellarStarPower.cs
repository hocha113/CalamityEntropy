using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault;
using InnoVault.PRT;
using InnoVault.Vectors;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Armor.Interstellar
{
    /// <summary>法师套的星力MAX;人物的彩色描边在 <see cref="InterstellarArmorPlayer.TransformDrawData"/></summary>
    public class StarPowerMax : ModBuff
    {
        public const float AllDamage = 0.1f;
        public const float MeleeSpeed = 0.1f;
        public const int LifeRegen = 4;                 //2 点每秒
        public const int ManaBonus = 80;
        public const int DefenseBonus = 10;

        public override void SetStaticDefaults() {
            Main.buffNoSave[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex) {
            player.GetDamage(DamageClass.Generic) += AllDamage;
            player.GetAttackSpeed(DamageClass.Melee) += MeleeSpeed;
            player.lifeRegen += LifeRegen;
            player.statManaMax2 += ManaBonus;
            player.statDefense += DefenseBonus;
        }
    }

    /// <summary>
    /// 星之舞:法师套魔法暴击时由拥有者生成的一圈彩虹波,不造成伤害
    /// netImportant 让全图的客户端都收到;每个客户端在第一帧只给本机玩家上星力MAX(本机就是拥有者,或与拥有者同队且队伍不为 0),增益随原版的增益同步给别人看
    /// </summary>
    public class InterstellarStarPowerPulse : ModProjectile
    {
        #region 调参旋钮
        public const int Duration = 30;
        public const float RingRadius = 170f;
        public const float RingWidth = 16f;
        public const int RingPoints = 72;
        public const int SparkCount = 14;
        #endregion

        private readonly Vector2[] ring = new Vector2[RingPoints];
        private StrokeStyle body;
        private StrokeStyle core;
        private float hueShift;
        private float alpha;
        private int age;

        public override string Texture => CEUtils.WhiteTexPath;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 600;
        }

        public override void SetDefaults() {
            Projectile.width = Projectile.height = 8;
            Projectile.friendly = false;
            Projectile.hostile = false;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.netImportant = true;
            Projectile.timeLeft = Duration;
        }

        public override bool ShouldUpdatePosition() => false;

        public override bool? CanDamage() => false;

        public override bool? CanCutTiles() => false;

        public override void AI() {
            Player owner = Main.player[Projectile.owner];
            if (!owner.active) {
                Projectile.Kill();
                return;
            }
            Projectile.Center = owner.Center;
            if (age == 0 && !Main.dedServ) {
                Grant(owner);
                StartFX(owner);
            }
            age++;
        }

        private static void Grant(Player owner) {
            Player me = Main.LocalPlayer;
            if (!me.active || me.dead) {
                return;
            }
            bool self = me.whoAmI == owner.whoAmI;
            if (!self && (owner.team == 0 || me.team != owner.team)) {
                return;
            }
            me.AddBuff(ModContent.BuffType<StarPowerMax>(), InterstellarArmorPlayer.StarPowerFrames);
            if (!self) {
                ReceiveFX(me);
            }
        }

        private static Color Hue(float h, float light) => Main.hslToRgb((h % 1f + 1f) % 1f, 1f, light);

        private static void StartFX(Player owner) {
            CEUtils.PlaySound("soulshine", 1.3f, owner.Center, 3, 0.55f);
            float baseHue = Main.rand.NextFloat();
            for (int i = 0; i < SparkCount; i++) {
                float angle = MathHelper.TwoPi * i / SparkCount + Main.rand.NextFloat(-0.15f, 0.15f);
                Color c = Hue(baseHue + i / (float)SparkCount, 0.7f);
                Vector2 vel = angle.ToRotationVector2() * Main.rand.NextFloat(4f, 8f);
                PRTLoader.NewParticle<PRT_GlowSparkCal>(owner.Center, vel, c, Main.rand.NextFloat(0.016f, 0.024f))
                    .Configure(false, Main.rand.Next(16, 24), new Vector2(0.35f, 1.4f));
                if (i % 2 == 0) {
                    PRTLoader.NewParticle<PRT_SparkleCal>(owner.Center + vel * 3f, vel * 0.35f, Color.White, Main.rand.NextFloat(0.22f, 0.32f))
                        .Configure(c, Main.rand.Next(18, 26), 0.05f, 1.6f);
                }
            }
            PRTLoader.NewParticle<PRT_SparkleCal>(owner.Center, Vector2.Zero, Color.White, 1.1f).Configure(new Color(255, 200, 255), 14, 0f, 2.2f);
        }

        //队友那一端:身上冒一圈彩色星点,提示收到了
        private static void ReceiveFX(Player me) {
            CEUtils.PlaySound("soulshine", 1.55f, me.Center, 2, 0.35f);
            for (int i = 0; i < 8; i++) {
                Vector2 at = me.Center + Main.rand.NextVector2Circular(me.width, me.height * 0.6f);
                PRTLoader.NewParticle<PRT_SparkleCal>(at, -Vector2.UnitY * Main.rand.NextFloat(0.5f, 1.5f), Color.White, Main.rand.NextFloat(0.2f, 0.3f))
                    .Configure(Hue(i / 8f, 0.72f), Main.rand.Next(18, 28), 0.05f, 1.5f);
            }
        }

        //彩虹环:本体预乘半透明压得住亮背景,窄芯 A = 0 加色发光
        public override bool PreDraw(ref Color lightColor) {
            float t = age / (float)Duration;
            if (t >= 1f) {
                return false;
            }
            float ease = 1f - MathF.Pow(1f - t, 3f);
            float radius = RingRadius * (0.12f + 0.88f * ease);
            alpha = MathF.Pow(1f - t, 1.4f);
            hueShift = Main.GlobalTimeWrappedHourly * 0.6f;
            Vector2 center = Projectile.Center;
            for (int i = 0; i < RingPoints; i++) {
                ring[i] = center + (MathHelper.TwoPi * i / RingPoints).ToRotationVector2() * radius;
            }
            if (body == null) {
                body = new StrokeStyle {
                    Join = LineJoin.Round,
                    ColorFunction = (u, _) => {
                        Color c = Hue(u + hueShift, 0.66f) * (0.75f * alpha);
                        return c with { A = (byte)(c.A * 0.7f) };
                    },
                };
                core = body.Clone();
                core.WidthScale = 0.3f;
                core.ColorFunction = (u, _) => (Color.Lerp(Color.White, Hue(u + hueShift, 0.8f), 0.35f) * alpha) with { A = 0 };
            }
            body.Width = RingWidth * (1f - 0.7f * t);
            core.Width = body.Width;
            SpriteBatch sb = Main.spriteBatch;
            SpriteBatchState state = sb.Capture();
            if (!state.IsValid) {
                return false;
            }
            sb.End();
            try {
                VectorDrawOptions options = new(VectorSpace.World) { Blend = BlendState.AlphaBlend, Antialias = 1.5f };
                VectorRenderer.DrawStroke(ring, body, options, closed: true);
                VectorRenderer.DrawStroke(ring, core, options with { Glow = 0.6f }, closed: true);
            }
            finally {
                sb.Begin(in state);
            }
            return false;
        }
    }
}
