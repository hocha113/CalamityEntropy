using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess;
using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess
{
    /// <summary>三阶段晨曦剑影(ai[0]=本体下标,ai[1]=存活帧,ai[2]=棱镜墙划向±1或冲刺航向;仅服务端定方向并同步)</summary>
    public class SunGoddessDawnSword : GodHostileProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.EmpressBlade;
        public override GodKind Kind => GodKind.Sun;
        public override int DefaultTimeLeft => SunDirector.DawnTotalFrames + 10;

        private const float SwordScale = 1.2f;
        private const float HitHalfLength = 52f;
        private const float HitWidth = 14f;
        private static readonly Color BodyColor = new(255, 226, 130);

        //仅服务端出招记录
        private int side = 1;
        private Vector2 sweepStart;
        private int prismsSpawned;
        private float dashTraveled;
        private float nextAfterimage;

        private int Age => (int)Projectile.ai[1];
        private static int CycleFrames => SunDirector.DawnBlinkFrames + SunDirector.DawnSweepFrames;
        private static int DashCycle => SunDirector.DawnAimFrames + SunDirector.DawnDashFrames;
        private static float DashSpeed => SunDirector.DawnDashDistance / SunDirector.DawnDashFrames;
        private static bool IsServer => Main.netMode != NetmodeID.MultiplayerClient;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = (int)SunDirector.DawnDashDistance + 400;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 40;
            Projectile.height = 40;
        }

        public override void AI() {
            NPC owner = OwnerNpc<SunGoddess>(Projectile.ai[0]);
            //招式不符仅服务端销毁防同步时序误杀
            if (owner == null || IsServer && ((SunGoddess)owner.ModNPC).CurrentStateIndex != SunStateIndex.DawnSword) {
                Projectile.Kill();
                return;
            }
            int age = Age;
            Projectile.ai[1]++;
            if (age >= SunDirector.DawnTotalFrames) {
                Projectile.Kill();
                return;
            }
            Projectile.timeLeft = Math.Max(Projectile.timeLeft, 2);
            Player target = Main.player[owner.target];
            Projectile.velocity = Vector2.Zero;

            int wallsEnd = SunDirector.DawnWallStart(SunDirector.DawnWalls);
            if (age < SunDirector.DawnSummonFrames) {
                Projectile.Center = owner.Center + SunDirector.DawnSummonOffset;
                Projectile.rotation = MathHelper.PiOver2;
                if (!Main.dedServ && age % 2 == 0) {
                    SunVfx.Converge(Projectile.Center, 60f, 220f);
                }
            }
            else if (age < wallsEnd) {
                Wall(target, age - SunDirector.DawnSummonFrames);
            }
            else if (age < SunDirector.DawnDashStart(0)) {
                Projectile.rotation = Projectile.rotation.AngleLerp((target.Center - Projectile.Center).ToRotation(), 0.12f);
                if (!Main.dedServ && age % 2 == 0) {
                    SunVfx.Converge(Projectile.Center, 40f, 160f);
                }
            }
            else if (age < SunDirector.DawnDashStart(SunDirector.DawnDashes)) {
                Dash(target, age - SunDirector.DawnDashStart(0));
            }
            Lighting.AddLight(Projectile.Center, 1.2f, 0.95f, 0.45f);
        }

        /// <summary>棱镜墙阶段(local 从第一面墙起算)</summary>
        private void Wall(Player target, int local) {
            int wall = local / CycleFrames;
            int frame = local % CycleFrames;
            int blink = SunDirector.DawnBlinkFrames;
            if (frame == blink / 2 && IsServer) {
                side = wall == 0 ? (Main.rand.NextBool() ? 1 : -1) : -side;
                int dir = Main.rand.NextBool() ? 1 : -1;
                sweepStart = target.Center + new Vector2(side * SunDirector.DawnWallDistance, -dir * SunDirector.DawnWallLength * 0.5f);
                Projectile.Center = sweepStart;
                Projectile.ai[2] = dir;
                prismsSpawned = 0;
                Projectile.netUpdate = true;
            }
            Projectile.rotation = Projectile.Center.X < target.Center.X ? 0f : MathHelper.Pi;
            if (frame < blink) {
                return;
            }
            int sweep = frame - blink;
            int sweepFrames = SunDirector.DawnSweepFrames;
            Projectile.velocity = new Vector2(0f, Projectile.ai[2] * SunDirector.DawnWallLength / sweepFrames);
            if (sweep % 6 == 0) {
                SunVfx.Sound(new SoundStyle("CalamityEntropy/Assets/Sounds/light_bolt") with { Volume = 0.55f, Pitch = 0.25f, PitchVariance = 0.12f, MaxInstances = 3 }, Projectile.Center);
            }
            if (!IsServer) {
                return;
            }
            int count = SunDirector.DawnWallCount;
            int want = (int)(sweep * (count - 1) / (float)(sweepFrames - 1)) + 1;
            float aim = side > 0 ? MathHelper.Pi : 0f;
            while (prismsSpawned < Math.Min(want, count)) {
                int i = prismsSpawned++;
                float t = i / (float)(count - 1);
                Vector2 pos = sweepStart + new Vector2(0f, Projectile.ai[2] * SunDirector.DawnWallLength * t);
                //先放的多等,划完后60帧齐射
                Spawn<SunGoddessPrism>(pos, Vector2.Zero, SunDirector.DmgPrism, aim, t, sweepFrames - 1 - sweep);
            }
        }

        /// <summary>冲刺阶段(local 从首冲瞄准起算)</summary>
        private void Dash(Player target, int local) {
            int frame = local % DashCycle;
            int turn = SunDirector.DawnAimFrames - SunDirector.DawnLockFrames;
            if (frame < turn) {
                Vector2 away = (Projectile.Center - target.Center).SafeNormalize(-Vector2.UnitY);
                Vector2 desired = target.Center + away * SunDirector.DawnAimDistance;
                Projectile.velocity = (desired - Projectile.Center) * 0.08f;
                Projectile.rotation = Projectile.rotation.AngleLerp((target.Center - Projectile.Center).ToRotation(), 0.2f);
                return;
            }
            //各端同式锁向,由服务端同步覆盖
            if (frame == turn) {
                Projectile.ai[2] = (target.Center - Projectile.Center).ToRotation();
                if (IsServer) {
                    Projectile.netUpdate = true;
                }
            }
            Projectile.rotation = Projectile.ai[2];
            if (frame < SunDirector.DawnAimFrames) {
                return;
            }
            Vector2 dir = Projectile.ai[2].ToRotationVector2();
            Projectile.velocity = dir * DashSpeed;
            int dashFrame = frame - SunDirector.DawnAimFrames;
            if (dashFrame == 0) {
                SunVfx.Sound(new SoundStyle("CalamityEntropy/Assets/Sounds/ExobladeBeamSlash") with { Volume = 0.72f, Pitch = 0.2f, PitchVariance = 0.1f, MaxInstances = 2 }, Projectile.Center);
                SunVfx.Burst(Projectile.Center, 1.2f);
                dashTraveled = 0f;
                nextAfterimage = SunDirector.DawnAfterimageSpacing * 0.5f;
            }
            if (!IsServer) {
                return;
            }
            //按路程在位移段内等距放置残影
            float before = dashTraveled;
            dashTraveled += DashSpeed;
            while (nextAfterimage <= dashTraveled) {
                Vector2 pos = Projectile.Center + dir * (nextAfterimage - before);
                Spawn<SunGoddessDawnAfterimage>(pos, Vector2.Zero, SunDirector.DmgDawnAfterimage, Projectile.ai[2]);
                nextAfterimage += SunDirector.DawnAfterimageSpacing;
            }
            if (dashFrame == SunDirector.DawnDashFrames - 1) {
                Vector2 end = Projectile.Center + Projectile.velocity;
                int orbs = SunDirector.DawnDashOrbs;
                float offset = Main.rand.NextFloat(MathHelper.TwoPi);
                for (int i = 0; i < orbs; i++) {
                    Vector2 v = (offset + MathHelper.TwoPi * i / orbs).ToRotationVector2();
                    Spawn<SunGoddessSolarOrb>(end + v * 24f, v * SunDirector.DawnDashOrbSpeed, SunDirector.DmgSolarOrb, 0f);
                }
            }
        }

        private void Spawn<T>(Vector2 pos, Vector2 vel, int normalBase, float ai0 = 0f, float ai1 = 0f, float ai2 = 0f) where T : ModProjectile {
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), pos, vel, ModContent.ProjectileType<T>(), SunGoddess.ProjDamage(normalBase), 0f,
                Main.myPlayer, ai0, ai1, ai2);
        }

        private bool Dashing {
            get {
                int local = Age - 1 - SunDirector.DawnDashStart(0);
                return local >= 0 && local < SunDirector.DawnDashes * DashCycle && local % DashCycle >= SunDirector.DawnAimFrames;
            }
        }

        public override bool? CanDamage() => Dashing ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            Vector2 half = Projectile.rotation.ToRotationVector2() * HitHalfLength;
            float point = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center - half, Projectile.Center + half, HitWidth, ref point);
        }

        public override void OnKill(int timeLeft) {
            SunVfx.Burst(Projectile.Center, 1.6f);
            SunVfx.Embers(Projectile.Center, 24, 3f, 10f);
        }

        #region 绘制
        public override bool PreDraw(ref Color lightColor) {
            int age = Age;
            int dashStart = SunDirector.DawnDashStart(0);
            int dashEnd = SunDirector.DawnDashStart(SunDirector.DawnDashes);
            float alpha = 1f;
            float bloom = 0f;
            if (age < SunDirector.DawnSummonFrames) {
                alpha = age / (float)SunDirector.DawnSummonFrames;
                bloom = 0.3f * alpha;
            }
            else if (age < SunDirector.DawnWallStart(SunDirector.DawnWalls)) {
                int frame = (age - SunDirector.DawnSummonFrames) % CycleFrames;
                float half = SunDirector.DawnBlinkFrames * 0.5f;
                if (frame < SunDirector.DawnBlinkFrames) {
                    alpha = Math.Abs(frame - half) / half;
                }
            }
            else if (age < dashStart) {
                bloom = SunDirector.Progress(age, SunDirector.DawnWallStart(SunDirector.DawnWalls), SunDirector.DawnBloomFrames);
            }
            else if (age >= dashEnd) {
                alpha = 1f - SunDirector.Progress(age, dashEnd, SunDirector.DawnFadeFrames);
                bloom = alpha * 0.5f;
            }
            else {
                bloom = 0.55f;
            }
            if (alpha <= 0.01f) {
                return false;
            }

            Vector2 center = Projectile.Center;
            Vector2 dir = Projectile.rotation.ToRotationVector2();
            float time = Main.GlobalTimeWrappedHourly;
            if (age >= dashStart && age < dashEnd) {
                int frame = (age - dashStart) % DashCycle;
                int turn = SunDirector.DawnAimFrames - SunDirector.DawnLockFrames;
                if (frame >= turn && frame < SunDirector.DawnAimFrames) {
                    DrawDashTelegraph(center, dir, (frame - turn) / (float)SunDirector.DawnLockFrames, alpha);
                    bloom = Math.Max(bloom, 0.8f);
                }
                else if (frame >= SunDirector.DawnAimFrames) {
                    DrawDashStreak(center, dir, frame - SunDirector.DawnAimFrames, alpha);
                    bloom = 1f;
                }
            }
            DrawSword(center, Projectile.rotation, SwordScale, alpha, bloom, time);
            return false;
        }

        /// <summary>绘制锁向期间80格预告线</summary>
        private static void DrawDashTelegraph(Vector2 center, Vector2 dir, float p, float alpha) {
            Texture2D streak = SunGoddessFx.Streak;
            Vector2 end = center + dir * SunDirector.DawnDashDistance;
            float k = alpha * MathHelper.Clamp(p * 4f, 0f, 1f);
            SunGoddessFx.Segment(streak, center, end, 5f + 2f * p, SunGoddessFx.Solid(SunGoddessFx.DarkAmber, 0.45f * k));
            SunGoddessFx.Segment(streak, center, end, 1.4f + 2f * p, SunGoddessFx.Glow(SunGoddessFx.Gold, (0.5f + 0.5f * p) * k));
            SunGoddessFx.Dot(SunGoddessFx.Soft, end, SunGoddessFx.Glow(SunGoddessFx.Gold, 0.5f * k), 60f + 40f * p);
        }

        /// <summary>绘制冲刺光痕与剑影</summary>
        private void DrawDashStreak(Vector2 center, Vector2 dir, int dashFrame, float alpha) {
            Texture2D streak = SunGoddessFx.Streak;
            Vector2 start = center - dir * DashSpeed * dashFrame;
            SunGoddessFx.Segment(streak, start, center, 1.6f, SunGoddessFx.Glow(SunGoddessFx.Gold, 0.8f * alpha));
            SunGoddessFx.Segment(streak, start, center, 0.6f, SunGoddessFx.Glow(SunGoddessFx.WhiteHot, 0.7f * alpha));
            Texture2D tex = SunGoddessFx.Vanilla(ProjectileID.EmpressBlade);
            for (int i = 1; i <= 4; i++) {
                float k = i / 4f;
                Vector2 pos = center - dir * DashSpeed * 0.6f * i - Main.screenPosition;
                Main.spriteBatch.Draw(tex, pos, null, SunGoddessFx.Glow(SunGoddessFx.Gold, 0.55f * (1f - k) * alpha), Projectile.rotation, tex.Size() / 2f,
                    SwordScale * (1f - 0.08f * i), SpriteEffects.None, 0f);
            }
        }

        /// <summary>绘制晨曦剑身(辉光垫底、描边、主体、发光层与绽放星芒)</summary>
        public static void DrawSword(Vector2 center, float rotation, float scale, float alpha, float bloom, float time) {
            Texture2D tex = SunGoddessFx.Vanilla(ProjectileID.EmpressBlade);
            Vector2 origin = tex.Size() / 2f;
            Vector2 pos = center - Main.screenPosition;
            SunGoddessFx.Dot(SunGoddessFx.Soft, center, SunGoddessFx.Glow(SunGoddessFx.Orange, (0.35f + 0.3f * bloom) * alpha),
                new Vector2(tex.Width * scale * 1.35f, tex.Height * scale * 2.6f), rotation);
            for (int i = 0; i < 4; i++) {
                Vector2 offset = (MathHelper.PiOver2 * i + MathHelper.PiOver4 + rotation).ToRotationVector2() * 3f;
                Main.spriteBatch.Draw(tex, pos + offset, null, SunGoddessFx.Solid(SunGoddessFx.DarkAmber, 0.9f * alpha), rotation, origin, scale, SpriteEffects.None, 0f);
            }
            Main.spriteBatch.Draw(tex, pos, null, SunGoddessFx.Solid(BodyColor, alpha), rotation, origin, scale, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(tex, pos, null, SunGoddessFx.Glow(SunGoddessFx.Gold, (0.45f + 0.3f * bloom) * alpha), rotation, origin, scale * 1.06f, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(tex, pos, null, SunGoddessFx.Glow(SunGoddessFx.WhiteHot, (0.4f + 0.4f * bloom) * alpha), rotation, origin, scale * 0.85f, SpriteEffects.None, 0f);
            if (bloom > 0.01f) {
                float pulse = 0.85f + 0.15f * MathF.Sin(time * 12f);
                SunGoddessFx.Dot(SunGoddessFx.Soft, center, SunGoddessFx.Glow(SunGoddessFx.Gold, 0.45f * bloom * alpha), 260f * bloom * pulse);
                SunGoddessFx.Dot(SunGoddessFx.Spark, center, SunGoddessFx.Glow(SunGoddessFx.WhiteHot, bloom * alpha), 220f * bloom * pulse, time * 1.5f);
                SunGoddessFx.Dot(SunGoddessFx.Spark, center, SunGoddessFx.Glow(SunGoddessFx.Gold, 0.7f * bloom * alpha), 150f * bloom * pulse, -time + MathHelper.PiOver4);
            }
        }
        #endregion
    }
}
