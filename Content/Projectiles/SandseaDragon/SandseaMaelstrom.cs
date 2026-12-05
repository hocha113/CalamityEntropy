using CalamityEntropy.Content.NPCs.SandseaDragon;
using CalamityEntropy.Content.NPCs.SandseaDragon.Core;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Projectiles.SandseaDragon
{
    /// <summary>
    /// 三阶段的巨型龙卷风:立在沙面上,高 80 格,底窄顶宽,顶宽 40 格,150 帧从地面卷到顶
    /// 卷满后像猪鲨的克苏鲁龙卷一样,每 40 帧(FTW 30 帧)从漏斗里朝目标喷出一只沙鲨,单数只瞄提前点;FTW 里有几率喷仙人球
    /// ai[0] 本体下标,ai[1] 中轴的世界 X,ai[2] 底部沙面的世界 Y;localAI[0] 成形帧,localAI[1] 消散帧,localAI[2] 喷射计时
    /// 判定按可见的漏斗轮廓逐高度算,只到已经卷起来的高度,半宽取可见半宽的 0.8
    /// </summary>
    public class SandseaMaelstrom : SandseaHostileProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.SandnadoHostile;
        public override bool Persistent => true;

        /// <summary>判定半宽占可见半宽的比例</summary>
        private const float HitShrink = 0.8f;
        /// <summary>沙鲨从漏斗外缘这一比例处喷出</summary>
        private const float SpitRim = 0.6f;
        /// <summary>喷口高度钳在漏斗高度的这一段里</summary>
        private const float SpitLowest = 120f;
        private const float SpitHighestRatio = 0.85f;

        private ref float Form => ref Projectile.localAI[0];
        private ref float Fade => ref Projectile.localAI[1];
        private ref float SpitClock => ref Projectile.localAI[2];
        private float Grown => MathHelper.Clamp(Form / SandseaDirector.MaelstromFormFrames, 0f, 1f);
        private float Opacity => 1f - Fade / SandseaDirector.MaelstromFadeFrames;
        private float FloorY => Projectile.ai[2];

        /// <summary>已经喷出的只数,只权威端用,决定单双</summary>
        private int spitCount;

        /// <summary>高度比例 t 处的可见半宽,绘制和判定共用</summary>
        public static float HalfWidthAt(float t)
            => MathHelper.Lerp(SandseaDirector.MaelstromBottomHalfWidth, SandseaDirector.MaelstromTopHalfWidth, MathF.Pow(MathHelper.Clamp(t, 0f, 1f), 0.8f));

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 2000;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 100;
            Projectile.height = 100;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            Projectile.velocity = Vector2.Zero;
            Projectile.Center = new Vector2(Projectile.ai[1], FloorY - SandseaDirector.MaelstromHeight / 2f);
            SandseaDragonHead head = OwnerHead(Projectile.ai[0]);
            if (head == null || head.Context.Dying) {
                Fade++;
                if (Fade >= SandseaDirector.MaelstromFadeFrames && Projectile.owner == Main.myPlayer) {
                    Projectile.Kill();
                }
                return;
            }
            Projectile.timeLeft = 600;
            if (Form < SandseaDirector.MaelstromFormFrames) {
                Form++;
            }
            else {
                SpitClock++;
                if (SpitClock >= SandseaDirector.TornadoSpitInterval) {
                    SpitClock = 0f;
                    Spit(head);
                }
            }

            if (Main.dedServ) {
                return;
            }
            if (Form == 1f) {
                SandseaVfx.Sound(SoundID.Item60 with { Pitch = -0.6f, Volume = 1f, MaxInstances = 2 }, Projectile.Center);
            }
            //沿漏斗外缘甩沙,只在已经卷起来的高度内
            for (int i = 0; i < 3; i++) {
                float t = Main.rand.NextFloat() * Grown;
                float half = HalfWidthAt(t);
                float side = Main.rand.NextBool() ? -1f : 1f;
                Vector2 pos = new Vector2(Projectile.Center.X + side * half * Main.rand.NextFloat(0.7f, 1.05f), FloorY - t * SandseaDirector.MaelstromHeight);
                Dust d = Dust.NewDustPerfect(pos, DustID.Sandnado, new Vector2(-side * Main.rand.NextFloat(2f, 6f), -Main.rand.NextFloat(2f, 7f)), 0, default, Main.rand.NextFloat(1f, 1.8f));
                d.noGravity = true;
            }
            //只在卷起的过程中震,成形后画面要静下来
            if (Form < SandseaDirector.MaelstromFormFrames && (int)Form % 6 == 0) {
                SandseaVfx.Shake(new Vector2(Projectile.Center.X, Main.LocalPlayer.Center.Y), 2.5f * Grown, 1800f);
            }
        }

        /// <summary>喷口在漏斗朝目标的一侧、目标所在的高度;各端放声音和沙浪,只权威端生成</summary>
        private void Spit(SandseaDragonHead head) {
            Player target = Main.player[head.NPC.target];
            if (target == null || !target.active || target.dead) {
                return;
            }
            float y = MathHelper.Clamp(target.Center.Y, FloorY - SandseaDirector.MaelstromHeight * SpitHighestRatio, FloorY - SpitLowest);
            float t = (FloorY - y) / SandseaDirector.MaelstromHeight;
            float side = target.Center.X >= Projectile.Center.X ? 1f : -1f;
            Vector2 mouth = new Vector2(Projectile.Center.X + side * HalfWidthAt(t) * SpitRim, y);
            if (!Main.dedServ) {
                SandseaVfx.Sound(SoundID.Zombie7 with { Pitch = 0.2f, Volume = 0.55f, MaxInstances = 3 }, mouth);
                SandseaVfx.SandBurst(mouth, 0.6f, new Vector2(side * 4f, 0f));
            }
            if (Main.netMode == NetmodeID.MultiplayerClient) {
                return;
            }
            spitCount++;
            Vector2 aim = target.Center;
            if (spitCount % 2 == 1) {
                aim += target.velocity * SandseaDirector.TornadoLeadFrames;
            }
            Vector2 dir = (aim - mouth).SafeNormalize(new Vector2(side, 0f));
            int damage = SandseaDirector.ProjDamage(SandseaDirector.DmgShark);
            if (Main.getGoodWorld && Main.rand.NextFloat() < SandseaDirector.TornadoCactusChance) {
                Projectile.NewProjectile(Projectile.GetSource_FromAI(), mouth, dir * SandseaDirector.CactusSpeed, ProjectileID.RollingCactus, damage, 0f, Main.myPlayer);
                return;
            }
            Projectile.NewProjectile(Projectile.GetSource_FromAI(), mouth, dir * SandseaDirector.TornadoSharkSpeed, ModContent.ProjectileType<SandseaTornadoShark>(), damage, 0f,
                Main.myPlayer, Main.rand.Next(4));
        }

        public override bool? CanDamage() => Fade <= 0f && Form >= 20f ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            float t = (FloorY - targetHitbox.Center.Y) / SandseaDirector.MaelstromHeight;
            if (t < -0.02f || t > Grown) {
                return false;
            }
            float half = HalfWidthAt(t) * HitShrink;
            return targetHitbox.Right > Projectile.Center.X - half && targetHitbox.Left < Projectile.Center.X + half;
        }

        public override bool PreDraw(ref Color lightColor) {
            float opacity = Opacity;
            if (opacity <= 0.01f) {
                return false;
            }
            SandseaTwisterDraw.DrawFunnel(new Vector2(Projectile.Center.X, FloorY), SandseaDirector.MaelstromHeight, HalfWidthAt, Grown, opacity);
            return false;
        }
    }
}
