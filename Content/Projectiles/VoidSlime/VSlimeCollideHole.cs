using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using InnoVault;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using VoidSlimeNPC = CalamityEntropy.Content.NPCs.VoidSlime.VoidSlime;
using VSlimeScreenFx = CalamityEntropy.Content.NPCs.VoidSlime.VSlimeScreenFx;
using VSlimeVfx = CalamityEntropy.Content.NPCs.VoidSlime.VSlimeVfx;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>
    /// 黑洞对撞黑洞(200/400/600):双颗绕枢轴旋转后对撞,0号炸出15发辉星并画预警线
    /// velocity存枢轴(锁前9px/帧追玩家),ai[0]起始角,ai[1]转角,ai[2]序号0/1
    /// </summary>
    public class VSlimeCollideHole : VSlimeBatchedProjectile
    {
        private const float HitScale = 0.85f;
        private const float TrackSpeed = 9f;

        public override string Texture => CEUtils.WhiteTexPath;

        private static int Total => VSlimeDirector.CollideSpawn + VSlimeDirector.CollideOrbit + VSlimeDirector.CollideRush;
        private static int LockAt => VSlimeDirector.CollideSpawn + VSlimeDirector.CollideOrbit - VSlimeDirector.CollideWarn;
        private Vector2 Pivot => Projectile.velocity;
        private int Side => (int)Projectile.ai[2];
        private float Age => Projectile.localAI[0];
        private float FinalAngle => Projectile.ai[0] + Projectile.ai[1];
        internal override float CullMargin => VSlimeDirector.CollideDistance * 2f;

        public override void SetExtraDefaults() {
            Projectile.width = 100;
            Projectile.height = 100;
        }

        public override bool ShouldUpdatePosition() => false;

        private float AngleAt(float t) {
            float p = VSlimeDirector.Progress((int)t, VSlimeDirector.CollideSpawn, VSlimeDirector.CollideOrbit);
            return Projectile.ai[0] + Projectile.ai[1] * VSlimeDirector.Smooth(p) + Side * MathHelper.Pi;
        }

        private float RadiusAt(float t) {
            float p = VSlimeDirector.Progress((int)t, VSlimeDirector.CollideSpawn + VSlimeDirector.CollideOrbit, VSlimeDirector.CollideRush);
            return VSlimeDirector.CollideDistance * (1f - VSlimeDirector.EaseIn(p));
        }

        private float Grow => VSlimeDirector.EaseOut(VSlimeDirector.Progress((int)Age, 0, VSlimeDirector.CollideSpawn));

        public override void AI() {
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = Total + 2;
            }
            Projectile.localAI[0]++;
            if (Age <= LockAt) {
                Player p = Main.player[Player.FindClosest(Pivot, 1, 1)];
                if (p.active && !p.dead) {
                    Vector2 to = p.Center - Pivot;
                    float d = to.Length();
                    if (d > 0.5f) {
                        Projectile.velocity += to / d * Math.Min(d, TrackSpeed);
                    }
                }
            }
            Projectile.Center = Pivot + AngleAt(Age).ToRotationVector2() * RadiusAt(Age);
            Lighting.AddLight(Projectile.Center, 0.5f, 0.3f, 0.8f);
            if (Age == VSlimeDirector.CollideSpawn && Side == 0) {
                VSlimeVfx.Cue("BlackholeSpawn", Pivot, 1.4f, 0.6f, 3);
            }
            if (Age >= Total) {
                if (Side == 0) {
                    Collide();
                }
                Projectile.Kill();
            }
        }

        /// <summary>撞击爆闪并炸出15发辉星</summary>
        private void Collide() {
            Vector2 at = Pivot;
            if (!Main.dedServ) {
                VSlimeVfx.Burst(at, 3.2f, VSlimeVfx.VoidBright, Color.White);
                VSlimeVfx.Shake(at, 12f);
                VSlimeVfx.Flash(at, 0.25f);
                VSlimeVfx.Cue("blackholeEnd", at, 1.2f, 0.9f, 3);
            }
            if (VaultUtils.isClient) {
                return;
            }
            int type = ModContent.ProjectileType<VSlimeStar>();
            float offset = FinalAngle + MathHelper.Pi / VSlimeDirector.CollideBurst;
            for (int i = 0; i < VSlimeDirector.CollideBurst; i++) {
                Vector2 dir = (offset + MathHelper.TwoPi * i / VSlimeDirector.CollideBurst).ToRotationVector2();
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), at, dir * 3f, type, VoidSlimeNPC.ProjDamage(VSlimeDirector.DmgStar), 0f, Main.myPlayer,
                    VSlimeStar.ModeBurst, 1.05f, 14f);
            }
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            if (Grow < 0.8f) {
                return false;
            }
            return CircleHits(Projectile.Center, VSlimeDirector.CollideHoleRadius * HitScale, targetHitbox);
        }

        /// <summary>对撞连线预警(仅0号绘制)</summary>
        internal override bool GetLine(out VSlimeLine line) {
            line = default;
            int lineFrom = LockAt;
            if (Side != 0 || Age < lineFrom) {
                return false;
            }
            Vector2 dir = (FinalAngle).ToRotationVector2();
            float reach = VSlimeDirector.CollideDistance + VSlimeDirector.CollideHoleRadius;
            float p = VSlimeDirector.Progress((int)Age, lineFrom, VSlimeDirector.CollideWarn);
            line = new VSlimeLine {
                Start = Pivot - dir * reach,
                End = Pivot + dir * reach,
                HalfWidth = 4f + 10f * p,
                Intensity = (0.5f + 0.5f * p) * (0.75f + 0.25f * MathF.Sin(Age * 1.6f)),
                Hue = 0.75f,
            };
            return true;
        }

        public override bool PreDraw(ref Color lightColor) {
            float r = VSlimeDirector.CollideHoleRadius * Grow;
            VoidSlimeNPC.DrawHole(Projectile.Center, r, 0f, Math.Min(1f, Grow * 1.4f));
            return false;
        }
    }
}
