using CalamityEntropy.Content.Projectiles.Pets.Abyss;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Projectiles
{
    /// <summary>
    /// 贴图用虚空珍珠的头身尾,冲撞参考沧溟龙契,简化成单头三段
    /// EModPlayer 在 VFHelmSummoner 时自动召,不占仆从栏
    /// </summary>
    public class MiniVoidDevourer : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Content/Projectiles/Pets/Abyss/Head";

        public override void SetDefaults() {
            Projectile.width = 26;
            Projectile.height = 26;
            Projectile.friendly = true;
            Projectile.minion = true;
            Projectile.minionSlots = 0f;
            Projectile.DamageType = DamageClass.Summon;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.timeLeft = 6;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 24;
            Projectile.netImportant = true;
        }

        private const float IdleOrbitRadius = 68f;
        private const float IdleOrbitAngularSpeed = 0.075f;
        private const float ChaseSpeed = 19f;
        private const float CloseCoilSpeed = 14.5f;

        public Vector2 bodyP = Vector2.Zero;
        public Vector2 tailP = Vector2.Zero;
        private float orbitAngle;
        private float weaveTimer;

        public override void AI() {
            Player owner = Projectile.GetOwner();
            if (owner == null || !owner.active || owner.dead) {
                Projectile.Kill();
                return;
            }
            if (owner.Entropy().VFHelmSummoner) {
                Projectile.timeLeft = 2;
            }
            weaveTimer += 1f;
            NPC manual = owner.HasMinionAttackTargetNPC ? Main.npc[owner.MinionAttackTargetNPC] : null;
            NPC target = manual != null && manual.CanBeChasedBy(Projectile) && Projectile.Distance(manual.Center) < 1600f
                ? manual
                : FindTarget(Projectile, 1100);
            if (target != null && target.active) {
                //持续紧贴撕咬目标:远距离高速直追,近距离沿平滑8字轨迹反复穿行目标中心避免原地抽搐
                Vector2 toTarget = target.Center - Projectile.Center;
                float dist = toTarget.Length();
                Vector2 dir = toTarget.SafeNormalize(Vector2.UnitX);
                if (dist > 84f) {
                    Vector2 desired = dir * ChaseSpeed;
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, 0.18f);
                }
                else {
                    float phase = weaveTimer * 0.14f;
                    Vector2 aimPos = target.Center + new Vector2(MathF.Cos(phase) * 48f, MathF.Sin(phase * 2f) * 28f);
                    Vector2 desired = (aimPos - Projectile.Center).SafeNormalize(dir) * CloseCoilSpeed;
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, 0.22f);
                }
            }
            else {
                //常态围绕玩家稳定转小圈
                orbitAngle = MathHelper.WrapAngle(orbitAngle + IdleOrbitAngularSpeed);
                Vector2 orbitPoint = owner.Center + orbitAngle.ToRotationVector2() * IdleOrbitRadius;
                Vector2 tangent = (orbitAngle + MathHelper.PiOver2).ToRotationVector2() * (IdleOrbitRadius * IdleOrbitAngularSpeed);
                Vector2 toOrbit = orbitPoint - Projectile.Center;
                float dOwner = CEUtils.getDistance(Projectile.Center, owner.Center);
                if (dOwner > 1400f) {
                    Projectile.Center = orbitPoint;
                    Projectile.velocity = tangent;
                    bodyP = tailP = orbitPoint;
                }
                else {
                    Vector2 desired = toOrbit.Length() > 140f
                        ? toOrbit.SafeNormalize(Vector2.UnitX) * 16f
                        : tangent + toOrbit * 0.18f;
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, 0.22f);
                }
            }
            if (Projectile.velocity.LengthSquared() > 0.04f) {
                Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
            }

            if (bodyP == Vector2.Zero) {
                bodyP = tailP = Projectile.Center;
            }
            ChainFollow(ref bodyP, Projectile.Center, 20);
            ChainFollow(ref tailP, bodyP, 18);

            if (Main.rand.NextBool(5)) {
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.PurpleTorch, -Projectile.velocity * 0.1f);
                d.noGravity = true;
                d.scale = 1.1f;
            }
        }

        /// <summary>原版 FindTargetWithinRange 会跳过本地无敌帧内的 NPC,命中一次就丢目标并飞回玩家身边</summary>
        private static NPC FindTarget(Projectile proj, float range) {
            NPC result = null;
            float best = range;
            for (int i = 0; i < Main.maxNPCs; i++) {
                NPC n = Main.npc[i];
                if (!n.CanBeChasedBy(proj)) {
                    continue;
                }
                float d = proj.Distance(n.Center);
                if (d < best) {
                    best = d;
                    result = n;
                }
            }
            return result;
        }

        private static void ChainFollow(ref Vector2 seg, Vector2 ahead, float dist) {
            Vector2 diff = seg - ahead;
            if (diff.Length() > dist) {
                seg = ahead + diff.SafeNormalize(Vector2.UnitY) * dist;
            }
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            // 头身尾三段整条判定
            return CEUtils.LineThroughRect(Projectile.Center, tailP, targetHitbox, 24);
        }

        public override bool PreDraw(ref Color lightColor) {
            float scale = Projectile.scale * 0.8f;
            Texture2D head = AbyssPetTextures.Head.Value;
            Texture2D body = AbyssPetTextures.Body.Value;
            Texture2D tail = AbyssPetTextures.Tail.Value;
            float tailRot = (bodyP - tailP).ToRotation() + MathHelper.PiOver2;
            float bodyRot = (Projectile.Center - bodyP).ToRotation() + MathHelper.PiOver2;
            Main.EntitySpriteDraw(tail, tailP - Main.screenPosition, null, lightColor, tailRot, tail.Size() / 2f, scale, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(body, bodyP - Main.screenPosition, null, lightColor, bodyRot, body.Size() / 2f, scale, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(head, Projectile.Center - Main.screenPosition, null, lightColor, Projectile.rotation, head.Size() / 2f, scale, SpriteEffects.None, 0);
            return false;
        }
    }
}
