using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.SatelliteStaff
{
    /// <summary>火球史莱姆,占1栏位按identity环绕玩家,火球与耀斑交替发射</summary>
    //ai[0]攻击计时(帧),ai[1]攻击次数,目标与开火仅主人端决策
    public class SatelliteStaffSlime : ModProjectile
    {
        #region 调参旋钮
        public const float OrbitRadius = 96f;           //环绕半径(px,6格)
        public const int OrbitPeriod = 360;             //公转周期(帧)
        public const float FollowLerp = 0.3f;
        public const float TeleportDistance = 2000f;    //px
        public const int AttackInterval = 40;           //帧
        public const float SeekRange = 1920f;           //索敌半径(px,120格)
        public const int FlareEvery = 2;                //每2次交替发射耀斑
        public const float FireballSpeed = 14f;         //px/更新(2次/帧)
        public const int FireballUpdates = 2;
        public const float FireballMult = 1.5f;
        public const float FlareSpeed = 12f;            //px/更新
        public const float FlareMult = 1f;
        public const int HitboxWidth = 28;              //px
        public const int HitboxHeight = 22;             //px
        public const int KeepAliveFrames = 2;           //帧
        public const int Frames = 4;
        public const int FrameTicks = 6;                //帧
        public const float LightStrength = 0.8f;
        public const float GlowDiameter = 64f;          //px
        public const float GlowOpacity = 0.5f;
        public const float PulseDepth = 0.15f;
        public const float PulseSpeed = 6f;             //rad/秒
        #endregion

        public static readonly Color GlowColor = new(255, 120, 40);

        public override void SetStaticDefaults() {
            Main.projFrames[Type] = Frames;
            Main.projPet[Type] = true;
            ProjectileID.Sets.MinionSacrificable[Type] = true;
            ProjectileID.Sets.MinionTargettingFeature[Type] = true;
        }

        public override void SetDefaults() {
            Projectile.width = HitboxWidth;
            Projectile.height = HitboxHeight;
            Projectile.minion = true;
            Projectile.minionSlots = 1f;
            Projectile.DamageType = DamageClass.Summon;
            Projectile.penetrate = -1;
            Projectile.timeLeft = KeepAliveFrames;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.netImportant = true;
        }

        public override bool? CanCutTiles() => false;
        public override bool MinionContactDamage() => false;
        public override bool? CanDamage() => false;

        public override void AI() {
            Player owner = Main.player[Projectile.owner];
            if (!owner.active || owner.dead) {
                owner.ClearBuff(ModContent.BuffType<SatelliteStaffBuff>());
                return;
            }
            if (owner.HasBuff(ModContent.BuffType<SatelliteStaffBuff>())) {
                Projectile.timeLeft = KeepAliveFrames;
            }
            Orbit(owner);
            if (++Projectile.frameCounter >= FrameTicks) {
                Projectile.frameCounter = 0;
                Projectile.frame = (Projectile.frame + 1) % Main.projFrames[Type];
            }
            Lighting.AddLight(Projectile.Center, GlowColor.ToVector3() * LightStrength);
            if (Projectile.owner == Main.myPlayer) {
                Attack();
            }
        }

        //按identity排号保证各端一致,角度随GameUpdateCount转
        private void Orbit(Player owner) {
            int index = 0;
            int total = 0;
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.owner == Projectile.owner && p.type == Type) {
                    total++;
                    if (p.identity < Projectile.identity) {
                        index++;
                    }
                }
            }
            float turn = Main.GameUpdateCount % OrbitPeriod / (float)OrbitPeriod + index / (float)Math.Max(total, 1);
            Vector2 home = owner.MountedCenter + (MathHelper.TwoPi * turn).ToRotationVector2() * OrbitRadius;
            if (Projectile.Distance(home) > TeleportDistance) {
                Projectile.Center = home;
                Projectile.netUpdate = true;
            }
            Projectile.velocity = (home - Projectile.Center) * FollowLerp;
        }

        private void Attack() {
            if (Projectile.ai[0] < AttackInterval) {
                Projectile.ai[0]++;
                return;
            }
            NPC target = FindTarget();
            if (target == null) {
                return;
            }
            Projectile.ai[0] = 0f;
            Projectile.ai[1]++;
            Projectile.netUpdate = true;
            IEntitySource source = Projectile.GetSource_FromThis();
            if (Projectile.ai[1] % FlareEvery == 0f) {
                Projectile.NewProjectile(source, Projectile.Center, Projectile.DirectionTo(target.Center) * FlareSpeed, ModContent.ProjectileType<SatelliteStaffFlare>(),
                    (int)(Projectile.damage * FlareMult), Projectile.knockBack, Projectile.owner);
                return;
            }
            //按目标当前速度提前量瞄准
            float frames = Projectile.Distance(target.Center) / (FireballSpeed * FireballUpdates);
            Vector2 aim = (target.Center + target.velocity * frames - Projectile.Center).SafeNormalize(Vector2.UnitX);
            Projectile.NewProjectile(source, Projectile.Center, aim * FireballSpeed, ModContent.ProjectileType<SatelliteStaffFireball>(),
                (int)(Projectile.damage * FireballMult), Projectile.knockBack, Projectile.owner, target.whoAmI);
        }

        //优先主人手动锁定目标,否则取最近
        private NPC FindTarget() {
            NPC manual = Projectile.OwnerMinionAttackTargetNPC;
            if (manual != null && manual.CanBeChasedBy(Projectile) && Projectile.Distance(manual.Center) <= SeekRange) {
                return manual;
            }
            NPC best = null;
            float bestDistance = SeekRange;
            foreach (NPC npc in Main.ActiveNPCs) {
                if (!npc.CanBeChasedBy(Projectile)) {
                    continue;
                }
                float distance = Projectile.Distance(npc.Center);
                if (distance < bestDistance) {
                    bestDistance = distance;
                    best = npc;
                }
            }
            return best;
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            int frameHeight = tex.Height / Main.projFrames[Type];
            Rectangle frame = new Rectangle(0, Projectile.frame * frameHeight, tex.Width, frameHeight);
            float pulse = 1f - PulseDepth + PulseDepth * MathF.Sin(Main.GlobalTimeWrappedHourly * PulseSpeed + Projectile.identity);
            GodDraw.BeginAdditive();
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(GlowColor, GlowOpacity * pulse), 0f, GlowDiameter / GodDraw.Glow.Width);
            GodDraw.End();
            Main.spriteBatch.Draw(tex, (Projectile.Center - Main.screenPosition).Floor(), frame, Color.White, 0f, frame.Size() / 2f, 1f, SpriteEffects.None, 0f);
            return false;
        }
    }
}
