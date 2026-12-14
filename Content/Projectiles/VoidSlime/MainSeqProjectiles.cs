using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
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
    /// <summary>主序星弹幕配色</summary>
    internal static class MainSeqColors
    {
        public static readonly Color Core = new(255, 250, 228);
        public static readonly Color Gold = new(255, 204, 96);
        public static readonly Color Orange = new(255, 140, 48);
        public static readonly Color Dark = new(80, 34, 10); //暗底(配真透明贴图)
    }

    /// <summary>
    /// 主序星哨兵:贴背景太阳或月亮位置每20帧向125格内目标发射光球,落山或10分钟后消失
    /// ai[0]=0白天太阳哨兵,ai[0]=1夜晚将月亮化为太阳哨兵;不改变世界时间,位置仅使用者计算并每30帧同步
    /// </summary>
    public class MainSeqSentry : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Assets/Extra/Glow";

        public const int Life = 10 * 60 * 60;
        public const int FireInterval = 20;
        public const float Range = 125f * 16f;
        public const float OrbLaunchSpeed = 10f;
        public const int PhaseGrace = 60; //等时间同步宽限(帧)
        public const int SyncInterval = 30;
        public const float FallbackHeight = 600f; //地下或备用高度(px)
        private const float ScreenMargin = 60f; //屏幕边距(px)

        private bool MoonMode => Projectile.ai[0] >= 1f;
        private float Age => Projectile.localAI[1];

        public override void SetStaticDefaults() {
            ProjectileID.Sets.MinionTargettingFeature[Type] = true;
        }

        public override void SetDefaults() {
            Projectile.width = 48;
            Projectile.height = 48;
            Projectile.friendly = false;
            Projectile.sentry = true;
            Projectile.DamageType = DamageClass.Summon;
            Projectile.penetrate = -1;
            Projectile.timeLeft = Life;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.netImportant = true;
        }

        /// <summary>兼容旧入口:按当前昼夜换算背景天体世界坐标</summary>
        public static Vector2 SunWorldPosition(Player player) => CelestialWorldPosition(player, !Main.dayTime);

        /// <summary>将背景太阳(白天)或月亮(夜晚)屏幕位置换算为世界坐标(非使用者或地下取头顶高空)</summary>
        public static Vector2 CelestialWorldPosition(Player player, bool moonMode) {
            if (Main.dedServ || player.whoAmI != Main.myPlayer) {
                return player.Center - new Vector2(0f, FallbackHeight);
            }
            float w = Main.screenWidth;
            float h = Main.screenHeight;
            float x = w * 0.5f;
            float y = h * 0.12f;
            bool underground = player.Center.Y > Main.worldSurface * 16f;
            bool phaseMatch = moonMode ? !Main.dayTime : Main.dayTime;
            if (phaseMatch && !underground) {
                double span = moonMode ? 32400.0 : 54000.0;
                double halfSpan = span * 0.5;
                int moonIdx = Math.Clamp(Main.moonType, 0, TextureAssets.Moon.Length - 1);
                float bodyWidth = moonMode ? TextureAssets.Moon[moonIdx].Width() : TextureAssets.Sun.Width();
                double t = Main.time;
                x = (float)(t / span * (w + bodyWidth * 2f)) - bodyWidth;
                double curve = t < halfSpan ? Math.Pow(1.0 - t / span * 2.0, 2.0) : Math.Pow((t / span - 0.5) * 2.0, 2.0);
                float bgTop = (float)(-Main.screenPosition.Y / (Main.worldSurface * 16.0 - 600.0) * 200.0);
                y = bgTop + (float)(curve * 250.0) + 180f;
            }
            x = MathHelper.Clamp(x, ScreenMargin, w - ScreenMargin);
            y = MathHelper.Clamp(y, ScreenMargin, h * 0.45f);
            Vector2 half = new Vector2(w, h) * 0.5f;
            return Main.screenPosition + half + (new Vector2(x, y) - half) / Main.GameViewMatrix.Zoom;
        }

        public override void AI() {
            Player owner = Main.player[Projectile.owner];
            bool mine = Projectile.owner == Main.myPlayer;
            if (Projectile.localAI[0] == 0f) {
                Projectile.localAI[0] = 1f;
                if (!Main.dedServ) {
                    SoundEngine.PlaySound(SoundID.Item4 with { Pitch = -0.3f });
                }
            }
            Projectile.localAI[1]++;
            bool phaseEnded = MoonMode ? Main.dayTime : !Main.dayTime;
            if (Age > PhaseGrace && phaseEnded) {
                if (mine) {
                    Projectile.Kill();
                }
                return;
            }
            Projectile.velocity = Vector2.Zero;
            if (mine) {
                Projectile.Center = CelestialWorldPosition(owner, MoonMode);
                if ((int)Age % SyncInterval == 0) {
                    Projectile.netUpdate = true;
                }
                if ((int)Age % FireInterval == 0 && owner.active && !owner.dead) {
                    Fire(owner);
                }
            }
            if (MoonMode && !Main.dedServ && Main.rand.NextBool(4)) {
                Vector2 offset = Main.rand.NextVector2CircularEdge(22f, 22f);
                Dust d = Dust.NewDustPerfect(Projectile.Center + offset, Main.rand.NextBool() ? DustID.SolarFlare : DustID.GoldFlame,
                    offset * 0.06f + new Vector2(0f, -0.6f), 0, default, Main.rand.NextFloat(0.9f, 1.35f));
                d.noGravity = true;
            }
            Lighting.AddLight(Projectile.Center, 0.9f, 0.7f, 0.3f);
        }

        private void Fire(Player owner) {
            NPC target = Projectile.OwnerMinionAttackTargetNPC;
            if (target == null || !target.CanBeChasedBy(Projectile) || target.Distance(owner.Center) > Range) {
                target = null;
                float best = Range;
                foreach (NPC npc in Main.ActiveNPCs) {
                    float d = npc.Distance(owner.Center);
                    if (d < best && npc.CanBeChasedBy(Projectile)) {
                        best = d;
                        target = npc;
                    }
                }
            }
            if (target == null) {
                return;
            }
            Vector2 dir = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitY);
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, dir * OrbLaunchSpeed, ModContent.ProjectileType<MainSeqSunOrb>(),
                Projectile.damage, Projectile.knockBack, Projectile.owner, target.whoAmI);
        }

        /// <summary>太阳/化日月亮处日冕与聚光提示</summary>
        public override bool PreDraw(ref Color lightColor) {
            float time = Main.GlobalTimeWrappedHourly;
            float appear = MathHelper.Clamp(Age / 30f, 0f, 1f);
            float pulse = 0.85f + 0.15f * MathF.Sin(time * 3f);
            if (MoonMode) {
                //夜晚化月为日:深金不透明日球遮住冷月面,叠双层反旋日冕等离子纹与柔光球壳
                Texture2D disc = GodDraw.Disc;
                Texture2D smoke = CEUtils.getExtraTex("Smoke");
                Vector2 center = Projectile.Center - Main.screenPosition;
                Main.spriteBatch.Draw(disc, center, null, new Color(185, 72, 16) * appear, 0f, disc.Size() / 2f, 54f / disc.Width * pulse, SpriteEffects.None, 0f);
                Main.spriteBatch.Draw(disc, center, null, MainSeqColors.Orange * (0.95f * appear), 0f, disc.Size() / 2f, 46f / disc.Width * pulse, SpriteEffects.None, 0f);
                GodDraw.BeginAdditive();
                GodDraw.Centered(smoke, Projectile.Center, GodDraw.Add(MainSeqColors.Gold, 0.78f * appear), time * 0.65f, 56f / smoke.Width * pulse);
                GodDraw.Centered(smoke, Projectile.Center, GodDraw.Add(MainSeqColors.Core, 0.55f * appear), -time * 0.9f, 38f / smoke.Width * pulse);
                GodDraw.End();
            }
            GodDraw.BeginAdditive();
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(MainSeqColors.Gold, (MoonMode ? 0.55f : 0.35f) * appear), 0f, 1.15f * pulse);
            GodDraw.Centered(GodDraw.Corona, Projectile.Center, GodDraw.Add(MainSeqColors.Orange, (MoonMode ? 0.48f : 0.3f) * appear), time * 0.2f, 0.34f);
            GodDraw.Centered(GodDraw.BloomRing, Projectile.Center, GodDraw.Add(MainSeqColors.Gold, 0.45f * appear), 0f, GodDraw.RingScale(46f * pulse));
            GodDraw.Centered(GodDraw.ThinStar, Projectile.Center, GodDraw.Add(MainSeqColors.Core, (MoonMode ? 0.7f : 0.5f) * appear), time * 0.6f, 0.6f);
            GodDraw.End();
            return false;
        }
    }

    /// <summary>太阳光球:追踪ai[0]目标(失效改追),本身不判伤,触敌炸出金色日耀(100%)</summary>
    public class MainSeqSunOrb : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Assets/Extra/Glow";

        public const int GrowFrames = 18;
        public const float Speed = 18f;
        public const float Turn = 0.1f;
        public const float RetargetRange = 1600f;
        public const int Life = 240;
        private const int TrailLength = 14;

        private float Age => Projectile.localAI[0];

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
            ProjectileID.Sets.MinionShot[Type] = true;
        }

        public override void SetDefaults() {
            Projectile.width = 24;
            Projectile.height = 24;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Summon;
            Projectile.penetrate = -1;
            Projectile.timeLeft = Life;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
        }

        public override bool? CanHitNPC(NPC target) => false;

        public override void AI() {
            Projectile.localAI[0]++;
            Projectile.scale = MathHelper.Lerp(0.25f, 1f, GodDraw.EaseOut(Age / GrowFrames));
            Projectile.rotation += 0.1f;
            NPC target = Target();
            if (target == null && Projectile.owner == Main.myPlayer) {
                target = Retarget();
            }
            if (target != null && Age > 4f) {
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, Projectile.DirectionTo(target.Center) * Speed, Turn);
            }
            else if (Projectile.velocity.Length() < Speed) {
                Projectile.velocity *= 1.03f;
            }
            if (Projectile.owner == Main.myPlayer) {
                foreach (NPC npc in Main.ActiveNPCs) {
                    if (npc.CanBeChasedBy(Projectile) && npc.Hitbox.Intersects(Projectile.Hitbox)) {
                        Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<MainSeqFlare>(),
                            Projectile.damage, Projectile.knockBack, Projectile.owner);
                        Projectile.Kill();
                        return;
                    }
                }
            }
            Lighting.AddLight(Projectile.Center, 1f * Projectile.scale, 0.75f * Projectile.scale, 0.3f * Projectile.scale);
            if (!Main.dedServ && Main.rand.NextBool(2)) {
                Dust d = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(8f, 8f) * Projectile.scale, DustID.GoldFlame,
                    -Projectile.velocity * 0.15f + Main.rand.NextVector2Circular(0.5f, 0.5f), 0, default, Main.rand.NextFloat(0.6f, 1f) * Projectile.scale);
                d.noGravity = true;
            }
        }

        private NPC Target() {
            int index = (int)Projectile.ai[0];
            if (index < 0 || index >= Main.maxNPCs) {
                return null;
            }
            NPC npc = Main.npc[index];
            return npc.CanBeChasedBy(Projectile) ? npc : null;
        }

        private NPC Retarget() {
            NPC found = null;
            float best = RetargetRange;
            foreach (NPC npc in Main.ActiveNPCs) {
                float d = npc.Distance(Projectile.Center);
                if (d < best && npc.CanBeChasedBy(Projectile)) {
                    best = d;
                    found = npc;
                }
            }
            if (found != null) {
                Projectile.ai[0] = found.whoAmI;
                Projectile.netUpdate = true;
            }
            return found;
        }

        public override bool PreDraw(ref Color lightColor) {
            float s = Projectile.scale;
            float fade = MathHelper.Clamp(Projectile.timeLeft / 12f, 0f, 1f);
            Texture2D soft = GodDraw.Glow;
            Texture2D spark = GodDraw.StarSolid;
            Vector2 half = Projectile.Size / 2f;
            float time = Main.GlobalTimeWrappedHourly;
            //星尘拖尾
            GodDraw.BeginAdditive();
            for (int i = Projectile.oldPos.Length - 1; i >= 1; i--) {
                Vector2 old = Projectile.oldPos[i];
                if (old == Vector2.Zero) {
                    continue;
                }
                float t = i / (float)Projectile.oldPos.Length;
                Vector2 p = old + half;
                GodDraw.Centered(soft, p, GodDraw.Add(Color.Lerp(MainSeqColors.Gold, MainSeqColors.Orange, t), 0.45f * (1f - t) * fade), 0f, 0.12f * s * (1f - 0.6f * t));
                if (i % 3 == 0) {
                    GodDraw.Centered(spark, p, GodDraw.Add(MainSeqColors.Core, 0.6f * (1f - t) * fade), time * 3f + i, 0.12f * s * (1f - 0.5f * t));
                }
            }
            GodDraw.End();
            //暗底托轮廓
            Main.spriteBatch.Draw(soft, Projectile.Center - Main.screenPosition, null, MainSeqColors.Dark * (0.5f * fade), 0f, soft.Size() / 2f, 0.2f * s, SpriteEffects.None, 0f);
            GodDraw.BeginAdditive();
            float twinkle = 0.85f + 0.15f * MathF.Sin(time * 16f + Projectile.whoAmI);
            GodDraw.Centered(soft, Projectile.Center, GodDraw.Add(MainSeqColors.Orange, 0.6f * fade), 0f, 0.36f * s);
            GodDraw.Centered(soft, Projectile.Center, GodDraw.Add(MainSeqColors.Gold, 0.85f * fade), 0f, 0.22f * s);
            GodDraw.Centered(soft, Projectile.Center, GodDraw.Add(MainSeqColors.Core, fade), 0f, 0.1f * s);
            GodDraw.Centered(spark, Projectile.Center, GodDraw.Add(MainSeqColors.Core, fade), Projectile.rotation, 0.5f * s * twinkle);
            GodDraw.Centered(spark, Projectile.Center, GodDraw.Add(MainSeqColors.Gold, 0.7f * fade), Projectile.rotation + MathHelper.PiOver4, 0.32f * s * twinkle);
            GodDraw.End();
            return false;
        }
    }

    /// <summary>金色日耀爆炸(半径96px,前4帧判定100%)</summary>
    public class MainSeqFlare : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Assets/Extra/Glow";

        public const float Radius = 96f;
        public const int Life = 22;
        public const int DamageFrames = 4;

        private float Age => Projectile.localAI[0];

        public override void SetStaticDefaults() {
            ProjectileID.Sets.MinionShot[Type] = true;
        }

        public override void SetDefaults() {
            Projectile.width = (int)(Radius * 2f);
            Projectile.height = (int)(Radius * 2f);
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Summon;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = Life;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            if (Age == 0f && !Main.dedServ) {
                SoundEngine.PlaySound(SoundID.Item88 with { Volume = 0.6f, Pitch = 0.3f, MaxInstances = 4 }, Projectile.Center);
                PRTLoader.NewParticle<PRT_PulseRing>(Projectile.Center, Vector2.Zero, MainSeqColors.Gold, 0.1f).Configure(1.4f, 16);
                PRTLoader.NewParticle<PRT_SparkleCal>(Projectile.Center, Vector2.Zero, MainSeqColors.Core, 1.6f).Configure(MainSeqColors.Orange, 14, 0f, 2.2f);
                for (int i = 0; i < 24; i++) {
                    Vector2 v = Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(3f, 9f);
                    Dust d = Dust.NewDustPerfect(Projectile.Center, i % 3 == 0 ? DustID.SolarFlare : DustID.GoldFlame, v, 0, default, Main.rand.NextFloat(1f, 1.6f));
                    d.noGravity = true;
                }
            }
            Projectile.localAI[0]++;
            Lighting.AddLight(Projectile.Center, 1.4f, 1f, 0.4f);
        }

        public override bool? CanDamage() => Age <= DamageFrames ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            Vector2 closest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
            return Vector2.DistanceSquared(closest, Projectile.Center) <= Radius * Radius;
        }

        public override bool PreDraw(ref Color lightColor) {
            float p = Age / Life;
            float fade = 1f - p;
            float radius = Radius * GodDraw.EaseOut(Math.Min(1f, Age / 8f));
            GodDraw.BeginAdditive();
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(MainSeqColors.Orange, 0.7f * fade), 0f, radius * 3f / GodDraw.Glow.Width);
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(MainSeqColors.Gold, 0.9f * fade * fade), 0f, radius * 1.6f / GodDraw.Glow.Width);
            GodDraw.Centered(GodDraw.BloomRing, Projectile.Center, GodDraw.Add(MainSeqColors.Gold, 0.8f * fade), 0f, GodDraw.RingScale(radius));
            GodDraw.Centered(GodDraw.ThinStar, Projectile.Center, GodDraw.Add(MainSeqColors.Core, fade), p * 2f, 0.6f * fade + 0.2f);
            GodDraw.End();
            return false;
        }
    }
}
