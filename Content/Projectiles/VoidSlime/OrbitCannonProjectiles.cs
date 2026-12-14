using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>辉光动能炮配色与爆点</summary>
    internal static class OrbitCannonFx
    {
        public static readonly Color Core = new(255, 246, 214);
        public static readonly Color Gold = new(255, 196, 84);
        public static readonly Color Orange = new(255, 120, 32);
        public static readonly Color Dark = new(70, 24, 6); //暗底(配真透明贴图)

        /// <summary>纯本地橙金爆点</summary>
        public static void Blast(Vector2 pos, float size) {
            if (Main.dedServ) {
                return;
            }
            bool mainBlast = size >= 1f;
            SoundEngine.PlaySound(new SoundStyle("CalamityEntropy/Assets/Sounds/explosionbig") with { Volume = mainBlast ? 0.72f : 0.42f, Pitch = mainBlast ? -0.05f : 0.25f, PitchVariance = 0.12f, MaxInstances = mainBlast ? 4 : 3 }, pos);
            PRTLoader.NewParticle<PRT_PulseRing>(pos, Vector2.Zero, Orange, 0.1f).Configure(1.1f * size, 14);
            PRTLoader.NewParticle<PRT_SparkleCal>(pos, Vector2.Zero, Core, 1.3f * size).Configure(Orange, 12, 0f, 2f);
            for (int i = 0; i < (int)(14 * size); i++) {
                Vector2 v = Main.rand.NextVector2Circular(7f, 7f) * size;
                PRTLoader.NewParticle<PRT_SparkCal>(pos, v, Color.Lerp(Orange, Gold, Main.rand.NextFloat()), Main.rand.NextFloat(0.6f, 1f)).Configure(true, 24);
            }
            for (int i = 0; i < 3; i++) {
                PRTLoader.NewParticle<PRT_HeavySmokeCal>(pos, Main.rand.NextVector2Circular(2f, 2f), new Color(60, 40, 30), Main.rand.NextFloat(0.6f, 0.9f) * size)
                    .Configure(0.6f, 40, Main.rand.NextFloat(-0.04f, 0.04f));
            }
        }
    }

    /// <summary>辉光集束火箭:52格内全速追踪,无目标67%巡航,炸开分出6发花瓣子火箭</summary>
    public class OrbitCannonRocket : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.RocketI;

        public const float FullSpeed = 16f;
        public const float CruiseMult = 0.67f;
        public const float SeekRange = 52f * 16f;
        public const float Turn = 0.165f;
        public const int Petals = 6;
        public const float PetalTargetRange = 800f;
        private const int TrailLength = 12;

        private int struck = -1; //命中目标下标,-1为无

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetDefaults() {
            Projectile.width = 14;
            Projectile.height = 14;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 240;
            Projectile.ignoreWater = true;
        }

        public override void AI() {
            NPC target = Projectile.FindTargetWithinRange(SeekRange);
            float speed = target != null ? FullSpeed : FullSpeed * CruiseMult;
            Vector2 heading = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            if (target != null) {
                heading = Vector2.Lerp(heading, Projectile.DirectionTo(target.Center), Turn).SafeNormalize(heading);
            }
            Projectile.velocity = Vector2.Lerp(Projectile.velocity, heading * speed, 0.26f);
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
            Lighting.AddLight(Projectile.Center, 1f, 0.55f, 0.2f);
            if (!Main.dedServ) {
                Vector2 back = Projectile.Center - Projectile.velocity.SafeNormalize(Vector2.Zero) * 10f;
                Dust d = Dust.NewDustPerfect(back, DustID.Torch, -Projectile.velocity * 0.2f + Main.rand.NextVector2Circular(0.8f, 0.8f), 0, default, Main.rand.NextFloat(1.2f, 1.7f));
                d.noGravity = true;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            struck = target.whoAmI;
        }

        public override void OnKill(int timeLeft) {
            OrbitCannonFx.Blast(Projectile.Center, 1.4f);
            if (Projectile.owner != Main.myPlayer) {
                return;
            }
            int target = struck;
            if (target < 0 || !Main.npc[target].CanBeChasedBy(Projectile)) {
                target = -1;
                float best = PetalTargetRange;
                foreach (NPC npc in Main.ActiveNPCs) {
                    float d = npc.Distance(Projectile.Center);
                    if (d < best && npc.CanBeChasedBy(Projectile)) {
                        best = d;
                        target = npc.whoAmI;
                    }
                }
            }
            float start = Projectile.velocity.ToRotation();
            for (int i = 0; i < Petals; i++) {
                float angle = start + MathHelper.TwoPi * i / Petals;
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, angle.ToRotationVector2() * 8f, ModContent.ProjectileType<OrbitCannonPetal>(),
                    Projectile.damage, Projectile.knockBack * 0.5f, Projectile.owner, target, angle);
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Vector2 origin = tex.Size() / 2f;
            Vector2 half = Projectile.Size / 2f;
            Texture2D streak = GodDraw.FireStreak;
            GodDraw.BeginAdditive();
            //橙色尾迹与残影
            Vector2 prev = Projectile.Center;
            for (int i = 1; i < Projectile.oldPos.Length; i++) {
                Vector2 old = Projectile.oldPos[i];
                if (old == Vector2.Zero) {
                    break;
                }
                float t = i / (float)Projectile.oldPos.Length;
                Vector2 p = old + half;
                GodDraw.Line(prev, p, 10f * (1f - t) + 2f, GodDraw.Add(OrbitCannonFx.Orange, 0.8f * (1f - t)), 0f, streak);
                Main.spriteBatch.Draw(tex, p - Main.screenPosition, null, GodDraw.Add(OrbitCannonFx.Gold, 0.35f * (1f - t)), Projectile.rotation, origin, 1f, SpriteEffects.None, 0f);
                prev = p;
            }
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(OrbitCannonFx.Orange, 0.7f), 0f, 0.3f);
            GodDraw.End();
            Main.spriteBatch.Draw(tex, Projectile.Center - Main.screenPosition, null, Color.White, Projectile.rotation, origin, 1f, SpriteEffects.None, 0f);
            GodDraw.BeginAdditive();
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(OrbitCannonFx.Core, 0.6f), 0f, 0.1f);
            GodDraw.End();
            return false;
        }
    }

    /// <summary>
    /// 花瓣子火箭:34帧沿三次贝塞尔由爆点张开拐回目标(失效就近改追)
    /// ai[0]目标下标(-1为无),ai[1]花瓣朝向,localAI[0]存活帧
    /// </summary>
    public class OrbitCannonPetal : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Assets/Extra/Glow";

        public const int PathFrames = 34;
        public const float PetalReach = 360f;
        public const float PetalOpen = 0.5f;
        public const float RetargetRange = 900f;
        private const int TrailLength = 22;

        private static readonly List<Vector2> trail = new(TrailLength);

        private Vector2 origin;
        private Vector2 lastEnd;
        private bool initialized;

        private float Age => Projectile.localAI[0];

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 800;
        }

        public override void SetDefaults() {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = 1;
            Projectile.timeLeft = PathFrames + 30;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
        }

        public override bool ShouldUpdatePosition() => false;

        private NPC Target() {
            int index = (int)Projectile.ai[0];
            if (index < 0 || index >= Main.maxNPCs) {
                return null;
            }
            NPC npc = Main.npc[index];
            return npc.CanBeChasedBy(Projectile) ? npc : null;
        }

        public override void AI() {
            if (!initialized) {
                initialized = true;
                origin = Projectile.Center;
                lastEnd = origin;
            }
            Projectile.localAI[0]++;
            NPC target = Target();
            if (target == null && Projectile.owner == Main.myPlayer && Projectile.ai[0] >= 0f) {
                Projectile.ai[0] = -1f;
                float best = RetargetRange;
                foreach (NPC npc in Main.ActiveNPCs) {
                    float d = npc.Distance(Projectile.Center);
                    if (d < best && npc.CanBeChasedBy(Projectile)) {
                        best = d;
                        Projectile.ai[0] = npc.whoAmI;
                    }
                }
                Projectile.netUpdate = true;
                target = Target();
            }
            if (target != null) {
                lastEnd = target.Center;
            }

            float t = Math.Min(1f, Age / PathFrames);
            Vector2 pos = Bezier(t);
            Projectile.velocity = pos - Projectile.Center;
            Projectile.Center = pos;
            if (Projectile.velocity.LengthSquared() > 0.01f) {
                Projectile.rotation = Projectile.velocity.ToRotation();
            }
            if (Age >= PathFrames && Projectile.owner == Main.myPlayer) {
                Projectile.Kill();
            }
            Lighting.AddLight(Projectile.Center, 0.9f, 0.5f, 0.15f);
        }

        /// <summary>三次贝塞尔曲线(左右张开控制点接追踪终点)</summary>
        private Vector2 Bezier(float t) {
            float angle = Projectile.ai[1];
            Vector2 c1 = origin + (angle - PetalOpen).ToRotationVector2() * PetalReach;
            Vector2 c2 = origin + (angle + PetalOpen).ToRotationVector2() * PetalReach;
            float u = 1f - t;
            return u * u * u * origin + 3f * u * u * t * c1 + 3f * u * t * t * c2 + t * t * t * lastEnd;
        }

        public override void OnKill(int timeLeft) {
            OrbitCannonFx.Blast(Projectile.Center, 0.8f);
        }

        /// <summary>加法橙金花瓣光轨(单批次绘制)</summary>
        public override bool PreDraw(ref Color lightColor) {
            trail.Clear();
            trail.Add(Projectile.Center);
            Vector2 half = Projectile.Size / 2f;
            for (int i = 1; i < Projectile.oldPos.Length; i++) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    break;
                }
                trail.Add(Projectile.oldPos[i] + half);
            }
            GodDraw.BeginAdditive();
            if (trail.Count >= 2) {
                GodDraw.Strip(GodDraw.SoftLine, trail, t => 11f * (1f - t) + 1f, t => GodDraw.Add(Color.Lerp(OrbitCannonFx.Orange, OrbitCannonFx.Dark, t), 0.9f * (1f - t)));
                GodDraw.Strip(GodDraw.SoftLine, trail, t => 3.5f * (1f - t) + 0.5f, t => GodDraw.Add(Color.Lerp(OrbitCannonFx.Core, OrbitCannonFx.Gold, t), 0.9f * (1f - t)));
            }
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(OrbitCannonFx.Orange, 0.7f), 0f, 0.26f);
            GodDraw.Centered(GodDraw.StarSolid, Projectile.Center, GodDraw.Add(OrbitCannonFx.Core, 0.8f), Projectile.rotation, 0.12f);
            GodDraw.End();
            return false;
        }
    }
}
