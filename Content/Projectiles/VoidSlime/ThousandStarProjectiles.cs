using CalamityEntropy.Content.Items.Armor.Sunblaze;
using CalamityEntropy.Content.Items.VoidSlime;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidDestroyer;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>千星杖橙/蓝恒星配色</summary>
    internal readonly struct ThousandStarPalette
    {
        public readonly Color Core;
        public readonly Color Hot;
        public readonly Color Body;
        public readonly Color Rim;
        public readonly Color Dark; //暗底(配真透明贴图)

        private ThousandStarPalette(Color core, Color hot, Color body, Color rim, Color dark) {
            Core = core;
            Hot = hot;
            Body = body;
            Rim = rim;
            Dark = dark;
        }

        public static readonly ThousandStarPalette Orange = new(new Color(255, 250, 230), new Color(255, 214, 110), new Color(255, 128, 34), new Color(200, 50, 16), new Color(60, 14, 6));
        public static readonly ThousandStarPalette Blue = new(new Color(240, 250, 255), new Color(150, 220, 255), new Color(60, 140, 255), new Color(30, 60, 210), new Color(6, 12, 50));

        public static ThousandStarPalette For(bool blue) => blue ? Blue : Orange;
    }

    /// <summary>
    /// 千星杖蓄力:按住45帧射出压缩恒星,提前松手消散
    /// ai[0]=1为蓝色恒星,localAI[0]蓄力帧
    /// </summary>
    public class ThousandStarHeld : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Assets/Extra/Glow";

        public const int ChargeFrames = 45;
        public const float StarSpeed = 28f;
        public const float TipDistance = 68f; //杖头水晶中心距玩家中心(px)
        private const int FlashLeadFrames = 6; //满蓄前预闪帧数

        private bool flashSpawned;
        private bool fired;

        private bool Blue => Projectile.ai[0] >= 1f;
        private float Charge => Projectile.localAI[0] / ChargeFrames;

        public override void SetDefaults() {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = false;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = 600;
        }

        public override bool? CanDamage() => false;

        public override void AI() {
            Player owner = Main.player[Projectile.owner];
            if (!owner.active || owner.dead || owner.noItems || owner.CCed) {
                Projectile.Kill();
                return;
            }
            if (Projectile.owner == Main.myPlayer) {
                if (!owner.channel) {
                    Projectile.Kill();
                    return;
                }
                Vector2 aim = (Main.MouseWorld - owner.Center).SafeNormalize(Vector2.UnitX);
                if (Vector2.Dot(aim, Projectile.velocity.SafeNormalize(Vector2.Zero)) < 0.999f) {
                    Projectile.netUpdate = true;
                }
                Projectile.velocity = aim;
            }
            Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            owner.ChangeDir(dir.X >= 0f ? 1 : -1);
            owner.heldProj = Projectile.whoAmI;
            owner.itemTime = 2;
            owner.itemAnimation = 2;
            owner.itemRotation = MathF.Atan2(dir.Y * owner.direction, dir.X * owner.direction);
            Projectile.Center = owner.MountedCenter + dir * TipDistance;
            Projectile.rotation = dir.ToRotation();

            Projectile.localAI[0]++;
            ThousandStarPalette pal = ThousandStarPalette.For(Blue);
            float charge = MathHelper.Clamp(Charge, 0f, 1f);
            Lighting.AddLight(Projectile.Center, Color.Lerp(ThousandStarPalette.Orange.Body, pal.Body, Blue ? charge * 0.45f : 0f).ToVector3() * (0.45f + 0.95f * charge));
            if (!Main.dedServ) {
                int sparks = 1 + (int)(charge * 3f);
                for (int i = 0; i < sparks; i++) {
                    Vector2 from = Projectile.Center + Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(46f, 108f);
                    Color sparkCol = Blue && Main.rand.NextBool(3) ? pal.Hot : Color.Lerp(Color.OrangeRed, ThousandStarPalette.Orange.Hot, Main.rand.NextFloat());
                    PRT_GlowSparkDirecting gather = PRTLoader.NewParticle<PRT_GlowSparkDirecting>(from, Vector2.Zero, sparkCol, Main.rand.NextFloat(0.6f, 1.3f) * 0.06f)
                        .Configure(1, true, PRTDrawModeEnum.AdditiveBlend, 0, Main.rand.Next(10, 15));
                    gather.TargetPos = Projectile.Center;
                    gather.followOwner = owner;
                    gather.scaleX = Main.rand.NextFloat(1f, 1.8f);
                }
                if (Main.rand.NextBool(2)) {
                    Vector2 from = Projectile.Center + Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(36f, 80f);
                    Dust d = Dust.NewDustPerfect(from, DustID.Torch, (Projectile.Center - from) * 0.09f, 0, default, Main.rand.NextFloat(1.1f, 1.6f));
                    d.noGravity = true;
                }
                if (!flashSpawned && Projectile.localAI[0] >= ChargeFrames - FlashLeadFrames) {
                    flashSpawned = true;
                    SpawnCrystalFlash(owner, 0.78f);
                }
            }
            if (Projectile.localAI[0] >= ChargeFrames && !fired) {
                fired = true;
                Fire(owner, dir);
            }
        }

        private void SpawnCrystalFlash(Player owner, float scale) {
            PRTLoader.NewParticle<PRT_SparkleCal>(Projectile.Center, Vector2.Zero, Color.OrangeRed * 0.42f, 2f * scale).Configure(Color.OrangeRed * 0.42f, 14, 0f, 3f);
            PRT_ShineParticle outer = PRTLoader.NewParticle<PRT_ShineParticle>(Projectile.Center, Vector2.Zero, new Color(255, 165, 110), 1.25f * scale)
                .Configure(1, true, PRTDrawModeEnum.AdditiveBlend, 0, 12);
            outer.FollowOwner = owner;
            PRT_ShineParticle inner = PRTLoader.NewParticle<PRT_ShineParticle>(Projectile.Center, Vector2.Zero, new Color(255, 224, 180), 0.82f * scale)
                .Configure(1, true, PRTDrawModeEnum.AdditiveBlend, 0, 12);
            inner.FollowOwner = owner;
        }

        private void Fire(Player owner, Vector2 dir) {
            if (!Main.dedServ) {
                SpawnCrystalFlash(owner, 1.15f);
                ThousandStarPalette pal = ThousandStarPalette.For(Blue);
                PRTLoader.NewParticle<PRT_PulseRing>(Projectile.Center, Vector2.Zero, pal.Body, 0.1f).Configure(0.88f, 12);
                for (int i = 0; i < 10; i++) {
                    Vector2 vel = dir.RotatedByRandom(0.9f) * Main.rand.NextFloat(4.5f, 11f);
                    PRTLoader.NewParticle<PRT_GlowSparkCal>(Projectile.Center, vel, Color.Lerp(Color.OrangeRed, pal.Hot, Main.rand.NextFloat()), Main.rand.NextFloat(0.04f, 0.07f))
                        .Configure(false, Main.rand.Next(12, 20), new Vector2(0.45f, 1.6f));
                }
                CEUtils.PlaySound("ProminenceShoot", 1f, Projectile.Center);
            }
            if (Projectile.owner == Main.myPlayer) {
                owner.GetModPlayer<ThousandStarPlayer>().Advance(Blue);
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, dir * StarSpeed, ModContent.ProjectileType<ThousandStarCore>(),
                    Projectile.damage, Projectile.knockBack, Projectile.owner, Blue ? 1f : 0f);
                Projectile.Kill();
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            ThousandStarPalette pal = ThousandStarPalette.For(Blue);
            float c = MathHelper.Clamp(Charge, 0f, 1f);
            float time = Main.GlobalTimeWrappedHourly;
            float pulse = 0.85f + 0.15f * MathF.Sin(time * 18f);
            float convergeRadius = MathHelper.Lerp(54f, 14f, c * c);
            GodDraw.BeginAdditive();
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(ThousandStarPalette.Orange.Body, 0.65f * c), 0f, 0.72f * c * pulse);
            GodDraw.Centered(GodDraw.BloomRing, Projectile.Center, GodDraw.Add(ThousandStarPalette.Orange.Hot, 0.7f * c), -time * 3f, GodDraw.RingScale(convergeRadius));
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(pal.Hot, 0.82f * c), 0f, 0.34f * c);
            GodDraw.Centered(GodDraw.Corona, Projectile.Center, GodDraw.Add(pal.Body, 0.52f * c), time * 2.2f, 0.18f * c);
            GodDraw.Centered(GodDraw.StarSolid, Projectile.Center, GodDraw.Add(pal.Core, c), time, 0.34f * c * pulse);
            GodDraw.End();
            return false;
        }
    }

    /// <summary>
    /// 压缩恒星:直击100%,命中/撞墙/60帧炸出恒星大爆炸与5追踪火球
    /// 橙炸800%/火球80%,蓝炸1200%/火球100%(ai[0]=1蓝色)
    /// </summary>
    public class ThousandStarCore : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Assets/Extra/Glow";

        public const int Life = 120; //2倍更新下仍飞行60帧,飞行速度翻倍(56px/帧)防穿墙穿怪
        public const float BlastMultOrange = 8f;
        public const float BlastMultBlue = 12f;
        public const float FireballMultOrange = 0.8f;
        public const float FireballMultBlue = 1f;
        public const int Fireballs = 5;
        public const float FireballSpeed = 9f;
        private const int TrailLength = 18;

        private bool Blue => Projectile.ai[0] >= 1f;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetDefaults() {
            Projectile.width = 26;
            Projectile.height = 26;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 1;
            Projectile.extraUpdates = 1;
            Projectile.timeLeft = Life;
            Projectile.ignoreWater = true;
        }

        public override void AI() {
            Projectile.rotation += 0.15f;
            ThousandStarPalette pal = ThousandStarPalette.For(Blue);
            Lighting.AddLight(Projectile.Center, pal.Body.ToVector3() * 1.2f);
            if (!Main.dedServ) {
                Dust d = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(10f, 10f), Blue ? DustID.BlueTorch : DustID.Torch,
                    -Projectile.velocity * 0.15f, 0, default, Main.rand.NextFloat(1.3f, 1.9f));
                d.noGravity = true;
            }
        }

        public override void OnKill(int timeLeft) {
            if (Projectile.owner != Main.myPlayer) {
                return;
            }
            bool blue = Blue;
            int blast = (int)(Projectile.damage * (blue ? BlastMultBlue : BlastMultOrange));
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<ThousandStarBlast>(),
                blast, Projectile.knockBack * 2f, Projectile.owner, blue ? 1f : 0f);
            int fireball = (int)(Projectile.damage * (blue ? FireballMultBlue : FireballMultOrange));
            float start = Main.rand.NextFloat(MathHelper.TwoPi);
            for (int i = 0; i < Fireballs; i++) {
                Vector2 v = (start + MathHelper.TwoPi * i / Fireballs).ToRotationVector2() * FireballSpeed;
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, v, ModContent.ProjectileType<ThousandStarFireball>(),
                    fireball, Projectile.knockBack * 0.5f, Projectile.owner, blue ? 1f : 0f);
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            ThousandStarPalette pal = ThousandStarPalette.For(Blue);
            Vector2 half = Projectile.Size / 2f;
            float time = Main.GlobalTimeWrappedHourly;
            Texture2D smoke = CEUtils.getExtraTex("Smoke");
            Main.spriteBatch.Draw(GodDraw.Glow, Projectile.Center - Main.screenPosition, null, pal.Dark * 0.6f, 0f, GodDraw.Glow.Size() / 2f, 0.32f, SpriteEffects.None, 0f);
            GodDraw.BeginAdditive();
            for (int i = Projectile.oldPos.Length - 1; i >= 1; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = i / (float)Projectile.oldPos.Length;
                GodDraw.Centered(GodDraw.Glow, Projectile.oldPos[i] + half, GodDraw.Add(Color.Lerp(pal.Body, pal.Rim, t), 0.6f * (1f - t)), 0f, 0.26f * (1f - 0.6f * t));
            }
            //双层反向旋转火团
            GodDraw.Centered(smoke, Projectile.Center, GodDraw.Add(pal.Body, 0.8f), Projectile.rotation, 0.16f);
            GodDraw.Centered(smoke, Projectile.Center, GodDraw.Add(pal.Hot, 0.7f), -Projectile.rotation * 1.3f, 0.11f);
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(pal.Core, 1f), 0f, 0.12f);
            GodDraw.Centered(GodDraw.StarSolid, Projectile.Center, GodDraw.Add(pal.Core, 0.8f), time * 4f, 0.22f);
            GodDraw.End();
            return false;
        }
    }

    /// <summary>恒星大爆炸:半径260px(前6帧判定,橙800%/蓝1200%),附5秒烈日灼烧(ai[0]=1蓝色)</summary>
    public class ThousandStarBlast : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Assets/Extra/Glow";

        public const float Radius = 260f;
        public const int Life = 36;
        public const int DamageFrames = 6;
        public const int BurnFrames = 5 * 60;
        private const int GrowFrames = 8;

        private bool Blue => Projectile.ai[0] >= 1f;
        private float Age => Projectile.localAI[0];

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = (int)Radius * 3;
        }

        public override void SetDefaults() {
            Projectile.width = (int)(Radius * 2f);
            Projectile.height = (int)(Radius * 2f);
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = Life;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            ThousandStarPalette pal = ThousandStarPalette.For(Blue);
            if (Age == 0f && !Main.dedServ) {
                //复用太阳风暴星核的起爆与终爆音效
                SoundEngine.PlaySound(SoundID.Item73 with { MaxInstances = 3 }, Projectile.Center);
                SoundEngine.PlaySound(SoundID.NPCDeath56 with { MaxInstances = 3 }, Projectile.Center);
                CEUtils.SetShake(Projectile.Center, Blue ? 7f : 5f, 2400f);
                PRTLoader.NewParticle<PRT_PulseRing>(Projectile.Center, Vector2.Zero, pal.Body, 0.2f).Configure(3.2f, 20);
                for (int i = 0; i < 10; i++) {
                    Vector2 sv = Main.rand.NextVector2Circular(11f, 11f);
                    PRTLoader.NewParticle<PRT_SparkleCal>(Projectile.Center + sv * 2.5f, sv * 0.4f, pal.Core, Main.rand.NextFloat(0.75f, 1.35f))
                        .Configure(pal.Body, Main.rand.Next(18, 28), Main.rand.NextFloat(-0.08f, 0.08f), 1.8f);
                }
                for (int i = 0; i < 40; i++) {
                    Vector2 v = Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(6f, 20f);
                    PRTLoader.NewParticle<PRT_SparkCal>(Projectile.Center, v, Color.Lerp(pal.Rim, pal.Hot, Main.rand.NextFloat()), Main.rand.NextFloat(0.8f, 1.4f)).Configure(true, 34);
                }
            }
            Projectile.localAI[0]++;
            float fade = 1f - Age / Life;
            if (!Main.dedServ && Age < 14f) {
                VDScreenFx.ReportLens(Projectile.Center, 0.06f * fade, Radius * 1.3f);
            }
            Lighting.AddLight(Projectile.Center, pal.Body.ToVector3() * 3f * fade);
        }

        public override bool? CanDamage() => Age <= DamageFrames ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            Vector2 closest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
            return Vector2.DistanceSquared(closest, Projectile.Center) <= Radius * Radius;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            target.AddBuff(ModContent.BuffType<SunblazeBurn>(), BurnFrames);
        }

        public override bool PreDraw(ref Color lightColor) {
            ThousandStarPalette pal = ThousandStarPalette.For(Blue);
            float grow = GodDraw.EaseOut(Age / GrowFrames);
            float fade = 1f - GodDraw.Span(Age, GrowFrames, Life);
            float radius = Radius * (0.4f + 0.6f * grow);
            float time = Main.GlobalTimeWrappedHourly;
            Texture2D smoke = CEUtils.getExtraTex("Smoke");
            Texture2D glow = GodDraw.Glow;
            Vector2 c = Projectile.Center;

            //实底托轮廓
            Main.spriteBatch.Draw(glow, c - Main.screenPosition, null, pal.Dark * (0.55f * fade), 0f, glow.Size() / 2f, radius * 2.6f / glow.Width, SpriteEffects.None, 0f);
            GodDraw.BeginAdditive();
            GodDraw.Centered(glow, c, GodDraw.Add(pal.Rim, 0.7f * fade), 0f, radius * 2.4f / glow.Width);
            GodDraw.Centered(smoke, c, GodDraw.Add(pal.Body, 0.85f * fade), time * 0.9f + Age * 0.04f, radius * 2.2f / smoke.Width);
            GodDraw.Centered(smoke, c, GodDraw.Add(pal.Hot, 0.7f * fade), -time * 1.2f - Age * 0.05f, radius * 1.6f / smoke.Width);
            GodDraw.Centered(GodDraw.BloomRing, c, GodDraw.Add(pal.Hot, 0.9f * fade * (1f - 0.5f * grow)), 0f, GodDraw.RingScale(radius));
            GodDraw.Centered(glow, c, GodDraw.Add(pal.Core, fade), 0f, radius * 0.9f / glow.Width);
            //中心斜十字星芒
            float flash = (1f - GodDraw.Span(Age, 0f, Life * 0.7f)) * (0.6f + 0.4f * grow);
            if (flash > 0.01f) {
                float length = radius * 3.2f * flash;
                for (int k = 0; k < 2; k++) {
                    Vector2 dir = (MathHelper.PiOver4 + MathHelper.PiOver2 * k).ToRotationVector2();
                    GodDraw.Line(c - dir * length, c + dir * length, 30f * flash, GodDraw.Add(pal.Hot, 0.8f * flash), 0.45f);
                    GodDraw.Line(c - dir * length, c + dir * length, 11f * flash, GodDraw.Add(pal.Core, flash), 0.45f);
                }
                GodDraw.Centered(GodDraw.StarSolid, c, GodDraw.Add(pal.Core, flash), 0f, radius * 1.6f / GodDraw.StarSolid.Width * flash);
            }
            GodDraw.End();
            return false;
        }
    }

    /// <summary>追踪火球:散开10帧后追900px内目标,命中附2.5秒破晓(ai[0]=1蓝色)</summary>
    public class ThousandStarFireball : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Assets/Extra/Glow";

        public const int ScatterFrames = 10;
        public const float SeekRange = 900f;
        public const float Speed = 16f;
        public const float Turn = 0.12f;
        public const int DaybreakFrames = 150;
        private const int TrailLength = 12;

        private bool Blue => Projectile.ai[0] >= 1f;
        private float Age => Projectile.localAI[0];

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetDefaults() {
            Projectile.width = 18;
            Projectile.height = 18;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 150;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
        }

        public override void AI() {
            Projectile.localAI[0]++;
            if (Age > ScatterFrames) {
                NPC target = Projectile.FindTargetWithinRange(SeekRange);
                if (target != null) {
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity, Projectile.DirectionTo(target.Center) * Speed, Turn);
                }
            }
            else {
                Projectile.velocity *= 0.96f;
            }
            Projectile.rotation = Projectile.velocity.ToRotation();
            ThousandStarPalette pal = Blue ? ThousandStarPalette.Blue : ThousandStarPalette.Orange;
            Lighting.AddLight(Projectile.Center, pal.Body.ToVector3() * 0.6f);
            if (!Main.dedServ && Main.rand.NextBool(2)) {
                Dust d = Dust.NewDustPerfect(Projectile.Center, Blue ? DustID.BlueTorch : DustID.Torch, -Projectile.velocity * 0.2f, 0, default, Main.rand.NextFloat(1f, 1.5f));
                d.noGravity = true;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            target.AddBuff(BuffID.Daybreak, DaybreakFrames);
        }

        public override bool PreDraw(ref Color lightColor) {
            ThousandStarPalette pal = ThousandStarPalette.For(Blue);
            Color fire = Blue ? pal.Body : pal.Rim;
            Vector2 half = Projectile.Size / 2f;
            Texture2D streak = GodDraw.FireStreak;
            GodDraw.BeginAdditive();
            Vector2 prev = Projectile.Center;
            for (int i = 1; i < Projectile.oldPos.Length; i++) {
                Vector2 old = Projectile.oldPos[i];
                if (old == Vector2.Zero) {
                    break;
                }
                float t = i / (float)Projectile.oldPos.Length;
                Vector2 p = old + half;
                GodDraw.Line(prev, p, 9f * (1f - t) + 1.5f, GodDraw.Add(fire, 0.85f * (1f - t)), 0f, streak);
                prev = p;
            }
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(fire, 0.8f), 0f, 0.2f);
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(pal.Hot, 0.9f), 0f, 0.09f);
            GodDraw.End();
            return false;
        }
    }
}
