using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using InnoVault;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using VoidSlimeNPC = CalamityEntropy.Content.NPCs.VoidSlime.VoidSlime;
using VSlimeVfx = CalamityEntropy.Content.NPCs.VoidSlime.VSlimeVfx;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>
    /// 被扔出的彗星史莱姆:在空中打着转飞,微弱追踪最近的玩家;飞满 70 格或贴到玩家时炸出一圈 16 发加速的彩虹辉星
    /// 爆开由权威端判定(玩家端的命中钩子不过线),Kill 自带同步;伤害 150 / 300 / 450,爆出的辉星 128 / 256 / 384
    /// </summary>
    public class VSlimeComet : VSlimeBatchedProjectile
    {
        private const int TrailLength = 10;
        /// <summary>离玩家这么近就算命中,当场炸开</summary>
        private const float BurstProximity = 46f;
        private const float HitRadius = 22f;

        public override string Texture => "CalamityEntropy/Content/NPCs/VoidSlime/CometSlime";
        public override int DefaultTimeLeft => 400;

        private float Traveled {
            get => Projectile.localAI[0];
            set => Projectile.localAI[0] = value;
        }

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 36;
            Projectile.height = 36;
        }

        public override void AI() {
            Player p = Main.player[Player.FindClosest(Projectile.position, Projectile.width, Projectile.height)];
            if (p.active && !p.dead) {
                float current = Projectile.velocity.ToRotation();
                float turn = MathHelper.Clamp(MathHelper.WrapAngle((p.Center - Projectile.Center).ToRotation() - current), -VSlimeDirector.CometTurn, VSlimeDirector.CometTurn);
                Projectile.velocity = (current + turn).ToRotationVector2() * Projectile.velocity.Length();
            }
            Traveled += Projectile.velocity.Length();
            Projectile.rotation += 0.32f * Math.Sign(Projectile.velocity.X + 0.01f);
            Projectile.frameCounter++;
            if (!Main.dedServ && Main.rand.NextBool(2)) {
                Dust d = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(12f, 12f), DustID.IceTorch, -Projectile.velocity * 0.2f, 100, default, 1.2f);
                d.noGravity = true;
            }
            Lighting.AddLight(Projectile.Center, 0.3f, 0.5f, 0.9f);

            if (VaultUtils.isClient) {
                return;
            }
            bool near = p.active && !p.dead && Vector2.Distance(p.Center, Projectile.Center) < BurstProximity;
            if (near || Traveled >= VSlimeDirector.CometRange) {
                Burst();
                Projectile.Kill();
            }
        }

        /// <summary>16 发辉星均匀撒成一圈,从慢到快</summary>
        private void Burst() {
            float offset = Main.rand.NextFloat(MathHelper.TwoPi);
            int type = ModContent.ProjectileType<VSlimeStar>();
            for (int i = 0; i < VSlimeDirector.CometBurst; i++) {
                Vector2 dir = (offset + MathHelper.TwoPi * i / VSlimeDirector.CometBurst).ToRotationVector2();
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, dir * VSlimeDirector.CometBurstSpeed, type,
                    VoidSlimeNPC.ProjDamage(VSlimeDirector.DmgStar), 0f, Main.myPlayer, VSlimeStar.ModeBurst, VSlimeDirector.CometBurstAccel, VSlimeDirector.CometBurstMaxSpeed);
            }
        }

        public override void OnKill(int timeLeft) {
            if (Main.dedServ) {
                return;
            }
            VSlimeVfx.StarBurst(Projectile.Center, 1.6f);
            VSlimeVfx.Scatter(Projectile.Center, DustID.IceTorch, 16, 3f, 9f, 1.3f);
            SoundEngine.PlaySound(SoundID.Item9 with { Volume = 0.7f, Pitch = -0.2f, MaxInstances = 6 }, Projectile.Center);
            SoundEngine.PlaySound(SoundID.NPCDeath1 with { Volume = 0.5f, Pitch = 0.3f, MaxInstances = 4 }, Projectile.Center);
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => CircleHits(Projectile.Center, HitRadius, targetHitbox);

        internal override void AddTrail() {
            if (VSlimeTrail.Gather(Projectile, TrailLength + 1) < 2) {
                return;
            }
            VSlimeTrail.AddLerp(15f, new Color(190, 230, 255), new Color(40, 80, 200), 0.85f);
        }

        internal override void DrawLight(SpriteBatch sb) {
            Texture2D glow = GodDraw.Glow;
            Vector2 pos = Projectile.Center - Main.screenPosition;
            sb.Draw(glow, pos, null, GodDraw.Add(new Color(120, 180, 255), 0.55f), 0f, glow.Size() / 2f, 0.42f, SpriteEffects.None, 0f);
        }

        /// <summary>彗星史莱姆本体,两帧轮播,打着转</summary>
        internal override void DrawSolid(SpriteBatch sb) {
            Texture2D tex = VoidSlimeNPC.CometTex;
            Rectangle frame = tex.Frame(1, 2, 0, Projectile.frameCounter / 6 % 2);
            sb.Draw(tex, Projectile.Center - Main.screenPosition, frame, Color.White, Projectile.rotation, frame.Size() / 2f, 1.3f * VoidSlimeNPC.SizeScale, SpriteEffects.None, 0f);
        }
    }
}
