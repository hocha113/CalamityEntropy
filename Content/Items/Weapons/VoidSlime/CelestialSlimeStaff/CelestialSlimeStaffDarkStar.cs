using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.CelestialSlimeStaff
{
    /// <summary>黑洞星,先散开再追踪,命中在目标处生成凝胶黑洞</summary>
    //ai[0]目标NPC下标,ai[1]出手面板伤(算黑洞伤害)
    public class CelestialSlimeStaffDarkStar : ModProjectile
    {
        #region 调参旋钮
        public const int Size = 20;                     //px
        public const int Lifetime = 480;                //更新(2次/帧)
        public const int DriftUpdates = 20;             //减速散开(更新)
        public const float DriftDrag = 0.95f;
        public const float HomingSpeed = 9.6f;          //px/更新(弹速-60%)
        public const float HomingLerp = 0.15f;
        public const float RetargetRange = 1600f;       //重索敌半径(100格)
        public const float IdleAccel = 1.04f;           //无目标加速比
        public const float SpinSpeed = 0.1f;            //rad/更新
        public const float LightStrength = 0.4f;
        public const float GlowDiameter = 44f;          //px
        public const float GlowOpacity = 0.45f;
        public const int AfterimageCount = 7;
        public const float AfterimageOpacity = 0.5f;
        public const float AfterimageMinScale = 0.6f;
        public const float KillSparkleScale = 0.5f;
        public const int KillSparkleLife = 12;          //帧
        public const float KillSparkleBloom = 1.2f;
        public const float HoleMult = 1f;               //凝胶黑洞伤害倍率
        #endregion

        public static readonly Color Gold = new(255, 196, 70);

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = AfterimageCount;
            ProjectileID.Sets.TrailingMode[Type] = 2;
            ProjectileID.Sets.MinionShot[Type] = true;
            ProjectileID.Sets.CultistIsResistantTo[Type] = true;
        }

        public override void SetDefaults() {
            Projectile.width = Projectile.height = Size;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Summon;
            Projectile.penetrate = 1;
            Projectile.timeLeft = Lifetime;
            Projectile.extraUpdates = 1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
        }

        public override void AI() {
            float age = ++Projectile.localAI[0];
            NPC target = Target();
            if (age <= DriftUpdates) {
                Projectile.velocity *= DriftDrag;
            }
            else if (target != null) {
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, Projectile.DirectionTo(target.Center) * HomingSpeed, HomingLerp);
            }
            else {
                if (Projectile.owner == Main.myPlayer) {
                    NPC next = Projectile.FindTargetWithinRange(RetargetRange);
                    if (next != null) {
                        Projectile.ai[0] = next.whoAmI;
                        Projectile.netUpdate = true;
                    }
                }
                if (Projectile.velocity.Length() < HomingSpeed) {
                    Projectile.velocity *= IdleAccel;
                }
            }
            Projectile.rotation += SpinSpeed;
            Lighting.AddLight(Projectile.Center, Gold.ToVector3() * LightStrength);
        }

        //步长24px大于判定边长,改线段扫掠
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            if (projHitbox.Intersects(targetHitbox)) {
                return true;
            }
            float point = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center - Projectile.velocity, Projectile.Center, Size, ref point);
        }

        private NPC Target() {
            int index = (int)Projectile.ai[0];
            if (index < 0 || index >= Main.maxNPCs) {
                return null;
            }
            NPC npc = Main.npc[index];
            return npc.CanBeChasedBy(Projectile) ? npc : null;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            if (Projectile.owner != Main.myPlayer) {
                return;
            }
            //黑洞黏附在命中位置的目标模型边缘,而非直接落在正中心
            Vector2 hitEdge = Vector2.Clamp(Projectile.Center, target.Hitbox.TopLeft(), target.Hitbox.BottomRight());
            Vector2 attachPos = Vector2.Lerp(hitEdge, target.Center, 0.1f);
            Vector2 rel = attachPos - target.Center;
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), attachPos, Vector2.Zero, ModContent.ProjectileType<CelestialSlimeStaffGelHole>(),
                (int)(Projectile.ai[1] * HoleMult), 0f, Projectile.owner, target.whoAmI, rel.X, rel.Y);
        }

        public override void OnKill(int timeLeft) {
            if (Main.dedServ) {
                return;
            }
            PRTLoader.NewParticle<PRT_SparkleCal>(Projectile.Center, Vector2.Zero, Gold, KillSparkleScale).Configure(Gold, KillSparkleLife, bloomScale: KillSparkleBloom);
        }

        //残影加法留金边,本体普通混合
        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Vector2 origin = tex.Size() / 2f;
            GodDraw.BeginAdditive();
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(Gold, GlowOpacity), 0f, GlowDiameter / GodDraw.Glow.Width);
            int count = Projectile.oldPos.Length;
            for (int i = count - 1; i >= 1; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = 1f - i / (float)count;
                Vector2 pos = Projectile.oldPos[i] + Projectile.Size / 2f;
                Main.spriteBatch.Draw(tex, pos - Main.screenPosition, null, GodDraw.Add(Gold, AfterimageOpacity * t), Projectile.oldRot[i], origin,
                    MathHelper.Lerp(AfterimageMinScale, 1f, t), SpriteEffects.None, 0f);
            }
            GodDraw.End();
            Main.spriteBatch.Draw(tex, Projectile.Center - Main.screenPosition, null, Color.White, Projectile.rotation, origin, 1f, SpriteEffects.None, 0f);
            return false;
        }
    }
}
