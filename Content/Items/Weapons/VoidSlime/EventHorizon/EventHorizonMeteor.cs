using CalamityEntropy.Content.Items.Armor.Sunblaze;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.Renderers;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.EventHorizon
{
    /// <summary>
    /// 破碎星河的火流星:从天上斜着砸向光标附近,穿墙,身后一串同色残影;ai[0] 颜色 0 橙、1 蓝、2 粉
    /// 橙色命中给 3 秒烈日灼烧,蓝色给 3 秒深空冰蚀,粉色每次更新最多转 0.04 弧度追 25 格内的敌人
    /// 命中或寿终炸出换色的星星吉他星爆:四芒星粒子、星形碎片与彩色尘
    /// </summary>
    public class EventHorizonMeteor : ModProjectile
    {
        public const int Orange = 0;
        public const int Blue = 1;
        public const int Pink = 2;

        private const int TrailLength = 14;
        private const int HitboxSize = 22;
        private const int LifeUpdates = 140;
        private const float HomingRange = 25f * 16f;
        private const float HomingTurn = 0.04f;
        private const int DebuffFrames = 180;
        private const int BurstSparkles = 5;
        private const float BurstSparkleSpeed = 1.05f;
        private const float BurstSparkleLife = 60f;

        public override string Texture => CEUtils.WhiteTexPath;

        private int Kind => Math.Clamp((int)Projectile.ai[0], Orange, Pink);

        private static Color Outer(int kind) => kind == Orange ? new Color(255, 120, 30) : kind == Blue ? new Color(70, 150, 255) : new Color(255, 90, 190);
        private static Color Inner(int kind) => kind == Orange ? new Color(255, 220, 120) : kind == Blue ? new Color(190, 235, 255) : new Color(255, 200, 240);

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetDefaults() {
            Projectile.width = HitboxSize;
            Projectile.height = HitboxSize;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = 1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.extraUpdates = 1;
            Projectile.timeLeft = LifeUpdates;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
        }

        public override void AI() {
            if (Kind == Pink) {
                NPC target = Projectile.FindTargetWithinRange(HomingRange);
                if (target != null) {
                    float current = Projectile.velocity.ToRotation();
                    float turn = MathHelper.Clamp(MathHelper.WrapAngle((target.Center - Projectile.Center).ToRotation() - current), -HomingTurn, HomingTurn);
                    Projectile.velocity = (current + turn).ToRotationVector2() * Projectile.velocity.Length();
                }
            }
            Projectile.rotation = Projectile.velocity.ToRotation();
            Lighting.AddLight(Projectile.Center, Outer(Kind).ToVector3() * 0.6f);
            if (!Main.dedServ && Main.rand.NextBool(3)) {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.RainbowMk2, -Projectile.velocity * 0.1f, 0, Outer(Kind), 1.1f);
                d.noGravity = true;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            if (Kind == Orange) {
                target.AddBuff(ModContent.BuffType<SunblazeBurn>(), DebuffFrames);
            }
            else if (Kind == Blue) {
                target.AddBuff(ModContent.BuffType<DeepSpaceFrostbite>(), DebuffFrames);
            }
        }

        /// <summary>换色的星星吉他星爆;只在屏幕附近放星形碎片</summary>
        public override void OnKill(int timeLeft) {
            if (Main.dedServ) {
                return;
            }
            Color outer = Outer(Kind);
            Color inner = Inner(Kind);
            SoundEngine.PlaySound(SoundID.Item9 with { Volume = 0.55f, Pitch = 0.2f, MaxInstances = 6 }, Projectile.Center);
            for (float t = 0f; t < 1f; t += 0.34f) {
                Vector2 v = Vector2.UnitY.RotatedBy(t * MathHelper.TwoPi + Main.rand.NextFloat() * MathHelper.Pi) * (4f + Main.rand.NextFloat() * 2f);
                Dust.NewDustPerfect(Projectile.Center, DustID.RainbowMk2, v, 150, Color.Lerp(Color.White, outer, Main.rand.NextFloat() * 0.5f + 0.5f), 1.2f).noGravity = true;
                Dust.NewDustPerfect(Projectile.Center, DustID.RainbowMk2, v * 0.5f, 150, Color.Lerp(Color.White, inner, Main.rand.NextFloat() * 0.5f + 0.5f), 1f).noGravity = true;
            }
            Vector2 screen = new Vector2(Main.screenWidth, Main.screenHeight);
            if (Projectile.Hitbox.Intersects(Utils.CenteredRectangle(Main.screenPosition + screen / 2f, screen + new Vector2(400f)))) {
                Gore.NewGore(Projectile.GetSource_Death(), Projectile.Center, Main.rand.NextVector2CircularEdge(0.5f, 0.5f) * 3f, 16);
            }
            float start = Main.rand.NextFloat(MathHelper.TwoPi);
            Vector2 scale = new Vector2(0.7f);
            for (int i = 0; i < BurstSparkles; i++) {
                float a = MathHelper.TwoPi * i / BurstSparkles + start + Main.rand.NextFloatDirection() * 0.25f;
                Vector2 v = a.ToRotationVector2() * (BurstSparkleSpeed * scale.X);
                PrettySparkleParticle p = new PrettySparkleParticle {
                    Velocity = v,
                    AccelerationPerFrame = -v / BurstSparkleLife,
                    ColorTint = Color.Lerp(outer, inner, Main.rand.NextFloat()),
                    LocalPosition = Projectile.Center + Main.rand.NextVector2Circular(12f, 12f) * scale,
                    Rotation = a,
                    Scale = scale * (Main.rand.NextFloat() * 0.8f + 0.2f) * 1.6f,
                };
                Main.ParticleSystem_World_OverPlayers.Add(p);
            }
        }

        /// <summary>同色残影一串由淡到浓,头部一团光压一颗白芯</summary>
        public override bool PreDraw(ref Color lightColor) {
            Color outer = Outer(Kind);
            Color inner = Inner(Kind);
            Texture2D spindle = GodDraw.Spindle;
            Texture2D glow = GodDraw.Glow;
            float rot = Projectile.rotation + MathHelper.PiOver2;
            GodDraw.BeginAdditive();
            for (int i = Projectile.oldPos.Length - 1; i >= 0; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = 1f - i / (float)Projectile.oldPos.Length;
                Vector2 pos = Projectile.oldPos[i] + Projectile.Size / 2f;
                GodDraw.Centered(spindle, pos, GodDraw.Add(Color.Lerp(outer, inner, t * 0.5f), 0.55f * t), rot, new Vector2(0.55f, 1.1f) * (0.5f + 0.5f * t));
            }
            GodDraw.Centered(glow, Projectile.Center, GodDraw.Add(outer, 0.8f), 0f, 0.42f);
            GodDraw.Centered(spindle, Projectile.Center, GodDraw.Add(inner, 1f), rot, new Vector2(0.7f, 1.5f));
            GodDraw.Centered(glow, Projectile.Center, GodDraw.Add(Color.White, 0.9f), 0f, 0.14f);
            GodDraw.End();
            return false;
        }
    }
}
