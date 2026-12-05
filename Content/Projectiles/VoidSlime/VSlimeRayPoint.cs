using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using VSlimeVfx = CalamityEntropy.Content.NPCs.VoidSlime.VSlimeVfx;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>
    /// 星辰射线的十字彩虹光点:比辉星大,原地亮出一条彩虹预警线,线头追着玩家的预判点转;射出前 20 帧锁死方向,到点沿线射出一道彩虹射线
    /// ai[0] 预判系数(一排里逐点不同,铺开成一道扇),ai[1] 锁定角 + 10(权威端锁定那一拍写入并过线,之前为 0),ai[2] 蓄力帧数
    /// 光点本身没有判定;伤害字段原样交给射出的射线,150 / 300 / 450
    /// </summary>
    public class VSlimeRayPoint : VSlimeBatchedProjectile
    {
        private const float WarnLength = 2600f;
        /// <summary>锁定角写进 ai[1] 时加的偏移,0 留给"还没锁"</summary>
        private const float LockMark = 10f;
        private const int AfterFire = 24;

        public override string Texture => "CalamityEntropy/Assets/Extra/Star2";

        private int Charge => Math.Max(30, (int)Projectile.ai[2]);
        private float Age => Projectile.localAI[0];
        private bool Locked => Projectile.ai[1] != 0f;
        private bool Fired => Age >= Charge;
        internal override float CullMargin => WarnLength;

        public override void SetExtraDefaults() {
            Projectile.width = 30;
            Projectile.height = 30;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = Charge + AfterFire;
                Projectile.rotation = Aim();
            }
            Projectile.localAI[0]++;
            int lockAt = Charge - VSlimeDirector.RayLockBefore;
            if (Locked) {
                Projectile.rotation = Projectile.ai[1] - LockMark;
            }
            else if (Age < lockAt) {
                //没锁之前线头平滑地追着预判点转,看得出它在改向
                Projectile.rotation = Projectile.rotation.AngleLerp(Aim(), 0.2f);
            }
            if (Age == lockAt && !VaultUtils.isClient) {
                Projectile.ai[1] = Projectile.rotation + LockMark;
                Projectile.netUpdate = true;
            }
            if (Age == lockAt && !Main.dedServ) {
                SoundEngine.PlaySound(SoundID.Item9 with { Volume = 0.35f, Pitch = 0.8f, MaxInstances = 10 }, Projectile.Center);
            }
            if (Age == Charge) {
                Fire();
            }
            Lighting.AddLight(Projectile.Center, 0.6f, 0.6f, 0.8f);
        }

        /// <summary>按最近玩家的速度外推:系数越大预判越远,一排光点的线因此铺成一道扇</summary>
        private float Aim() {
            Player p = Main.player[Player.FindClosest(Projectile.position, Projectile.width, Projectile.height)];
            if (!p.active || p.dead) {
                return Projectile.rotation;
            }
            Vector2 predicted = p.Center + p.velocity * (VSlimeDirector.RayLead * Projectile.ai[0]);
            return (predicted - Projectile.Center).ToRotation();
        }

        private void Fire() {
            Vector2 dir = Projectile.rotation.ToRotationVector2();
            if (!VaultUtils.isClient) {
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, dir * VSlimeDirector.RaySpeed, ModContent.ProjectileType<VSlimeRainbowRay>(),
                    Projectile.damage, 0f, Main.myPlayer);
            }
            if (!Main.dedServ) {
                VSlimeVfx.Burst(Projectile.Center, 0.8f, Main.hslToRgb(Projectile.identity * 0.61803f % 1f, 1f, 0.62f), Color.White);
            }
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => false;

        internal override bool GetLine(out VSlimeLine line) {
            line = default;
            if (Fired) {
                return false;
            }
            float p = Age / Charge;
            float grow = GodDraw.Span(Age, 0f, VSlimeDirector.RayPointGrow);
            float flicker = Locked ? 0.75f + 0.25f * MathF.Sin(Age * 1.9f) : 1f;
            line = new VSlimeLine {
                Start = Projectile.Center,
                End = Projectile.Center + Projectile.rotation.ToRotationVector2() * WarnLength * grow,
                HalfWidth = 3.5f + (Locked ? 3f : 1f) * p,
                Intensity = grow * (0.5f + 0.5f * p) * flicker,
                Hue = Projectile.identity * 0.21f,
            };
            return true;
        }

        /// <summary>十字光点:大星芒随蓄力拉长,锁定后转成白色,射出后迅速收掉</summary>
        internal override void DrawLight(SpriteBatch sb) {
            float grow = GodDraw.Span(Age, 0f, VSlimeDirector.RayPointGrow);
            float after = Fired ? 1f - GodDraw.Span(Age, Charge, Charge + AfterFire) : 1f;
            float a = grow * after;
            if (a <= 0.01f) {
                return;
            }
            float p = Math.Min(1f, Age / Charge);
            Texture2D cross = GodDraw.ThinStar;
            Texture2D glow = GodDraw.Glow;
            Vector2 pos = Projectile.Center - Main.screenPosition;
            Color hue = Main.hslToRgb((Projectile.identity * 0.61803f + Age * 0.01f) % 1f, 1f, 0.62f);
            Color tint = Locked ? Color.Lerp(hue, Color.White, 0.6f) : hue;
            float size = 0.55f + 0.35f * p;
            sb.Draw(glow, pos, null, GodDraw.Add(hue, 0.6f * a), 0f, glow.Size() / 2f, 0.38f + 0.12f * p, SpriteEffects.None, 0f);
            sb.Draw(cross, pos, null, GodDraw.Add(tint, 0.9f * a), Age * 0.02f + MathHelper.PiOver4, cross.Size() / 2f, size * 0.55f, SpriteEffects.None, 0f);
            sb.Draw(cross, pos, null, GodDraw.Add(Color.White, a), 0f, cross.Size() / 2f, new Vector2(size * 0.8f, size), SpriteEffects.None, 0f);
        }
    }

    /// <summary>
    /// 星辰射线射出的彩虹射线:原版彩虹魔杖的弹体(79 号,白色四芒星)做成敌对版,速度极快,身后一条彩虹缎带(彩虹枪的色带贴图)
    /// 掠过本地玩家身边时留下一团彩色烟雾,响一声破空声(各端各管自己的玩家,纯表现)
    /// 判定是上一帧到这一帧的整段,快速弹体不会从玩家身上跳过去
    /// </summary>
    public class VSlimeRainbowRay : VSlimeBatchedProjectile
    {
        private const int TrailLength = 12;
        private const float PassDistance = 110f;

        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.RainbowRodBullet;
        public override int DefaultTimeLeft => VSlimeDirector.RayLife;

        private bool passed;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 20;
            Projectile.height = 20;
            Projectile.extraUpdates = 0;
        }

        public override void AI() {
            Projectile.rotation = Projectile.velocity.ToRotation();
            Projectile.localAI[0]++;
            if (Main.dedServ) {
                return;
            }
            Lighting.AddLight(Projectile.Center, 0.8f, 0.7f, 0.9f);
            Player me = Main.LocalPlayer;
            if (!passed && me.active && !me.dead && Vector2.Distance(me.Center, Projectile.Center) < PassDistance) {
                passed = true;
                SoundEngine.PlaySound(SoundID.Item1 with { Volume = 0.7f, Pitch = 0.75f, MaxInstances = 6 }, Projectile.Center);
                VSlimeVfx.Cue("swing2", Projectile.Center, 1.45f, 0.5f, 4);
                for (int i = 0; i < 7; i++) {
                    Color c = Main.hslToRgb((i / 7f + Main.GlobalTimeWrappedHourly * 0.3f) % 1f, 1f, 0.66f);
                    Vector2 v = Projectile.velocity * 0.05f + Main.rand.NextVector2Circular(1.6f, 1.6f);
                    PRTLoader.NewParticle<PRT_HeavySmokeCal>(Projectile.Center + Main.rand.NextVector2Circular(20f, 20f), v, c, Main.rand.NextFloat(0.5f, 0.9f))
                        .Configure(0.5f, Main.rand.Next(26, 40), Main.rand.NextFloat(-0.04f, 0.04f), true);
                }
            }
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            float point = 0f;
            Vector2 from = Projectile.Center - Projectile.velocity;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), from, Projectile.Center, 22f, ref point);
        }

        internal override void AddTrail() {
            if (VSlimeTrail.Gather(Projectile, TrailLength + 1) < 2) {
                return;
            }
            float a = GodDraw.Span(Projectile.timeLeft, 0f, 8f);
            VSlimeTrail.AddRibbon(13f, 0.95f * a);
            VSlimeTrail.AddLerp(4f, Color.White, new Color(200, 200, 255), 0.7f * a);
        }

        internal override void DrawLight(SpriteBatch sb) {
            Texture2D glow = GodDraw.Glow;
            Texture2D tex = Terraria.GameContent.TextureAssets.Projectile[Type].Value;
            Vector2 pos = Projectile.Center - Main.screenPosition;
            Color hue = Main.hslToRgb(Main.GlobalTimeWrappedHourly * 0.8f % 1f, 1f, 0.65f);
            sb.Draw(glow, pos, null, GodDraw.Add(hue, 0.6f), 0f, glow.Size() / 2f, 0.3f, SpriteEffects.None, 0f);
            //白色四芒星顺着飞行方向拉长一点,读作一枚极快的星
            sb.Draw(tex, pos, null, GodDraw.Add(Color.White, 0.95f), Projectile.rotation, tex.Size() / 2f, new Vector2(1.5f, 0.9f), SpriteEffects.None, 0f);
        }
    }
}
