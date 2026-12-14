using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.Particles;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.CelestialSlimeStaff
{
    /// <summary>宇宙能量,借原版夜光贴图按形态换色,先漂移后追踪</summary>
    //ai[0]目标NPC下标,ai[1]形态
    public class CelestialSlimeStaffEnergy : ModProjectile
    {
        #region 调参旋钮
        public const int Size = 14;                     //px
        public const float DrawScale = 0.8f;
        public const float BodyScale = 0.9f;
        public const int Lifetime = 420;                //更新(2次/帧)
        public const int FadeUpdates = 16;              //尾段渐隐(更新)
        public const int DriftUpdates = 24;             //漂移段(更新)
        public const float DriftDrag = 0.93f;
        public const float HomingSpeed = 12.8f;         //px/更新(弹速-60%)
        public const float HomingLerpMin = 0.06f;
        public const float HomingLerpMax = 0.3f;
        public const int HomingRampUpdates = 20;        //转向爬升(更新)
        public const float RetargetRange = 1600f;       //重索敌半径(100格)
        public const float IdleAccel = 1.04f;           //无目标加速比
        public const float LightStrength = 0.45f;
        //拖尾与星芒
        public const int TrailLength = 16;
        public const float TrailOpacity = 0.6f;
        public const float TrailScaleMin = 0.45f;
        public const float TrailScaleMax = 0.8f;
        public const float GlowOpacity = 0.45f;
        public const float GlowDiameter = 34f;          //px
        public const float SparkLong = 0.7f;
        public const float SparkShort = 0.35f;
        public const float SparkCrossOpacity = 0.8f;
        public const float SparkCrossLength = 0.7f;
        public const float PulseDepth = 0.15f;
        public const float PulseSpeed = 0.3f;           //rad/更新
        public const float BodyWhiten = 0.3f;
        public const int KillSparks = 4;
        public const float KillSparkSpeed = 2.5f;       //px/帧
        public const float KillSparkScale = 0.25f;
        public const int KillSparkLife = 14;            //帧
        #endregion

        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.FairyQueenMagicItemShot;

        private int Form => (int)Projectile.ai[1];

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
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
                float lerp = MathHelper.Lerp(HomingLerpMin, HomingLerpMax, GodDraw.Smooth((age - DriftUpdates) / HomingRampUpdates));
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, Projectile.DirectionTo(target.Center) * HomingSpeed, lerp);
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
            if (Projectile.velocity != Vector2.Zero) {
                Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
            }
            Lighting.AddLight(Projectile.Center, CelestialSlimeStaffSlime.MainColor(Form).ToVector3() * LightStrength);
        }

        //步长32px大于判定边长,改线段扫掠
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

        public override void OnKill(int timeLeft) {
            if (Main.dedServ) {
                return;
            }
            for (int i = 0; i < KillSparks; i++) {
                PRTLoader.NewParticle<PRT_Light>(Projectile.Center, Main.rand.NextVector2Circular(KillSparkSpeed, KillSparkSpeed), Color.White, KillSparkScale)
                    .Configure(1f, lifetime: KillSparkLife);
            }
        }

        //拖尾光晕星芒走加法,本体普通混合保实体感
        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Texture2D spark = GodDraw.Spindle;
            Texture2D soft = GodDraw.Glow;
            Color main = CelestialSlimeStaffSlime.MainColor(Form);
            Color trail = CelestialSlimeStaffSlime.TrailColor(Form);
            Vector2 origin = tex.Size() / 2f;
            float fade = Utils.GetLerpValue(0f, FadeUpdates, Projectile.timeLeft, true);
            float pulse = 1f + PulseDepth * MathF.Sin(Projectile.localAI[0] * PulseSpeed);

            GodDraw.BeginAdditive();
            int count = Projectile.oldPos.Length;
            for (int i = count - 1; i >= 1; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = 1f - i / (float)count;
                Vector2 pos = Projectile.oldPos[i] + Projectile.Size / 2f;
                Main.spriteBatch.Draw(tex, pos - Main.screenPosition, null, GodDraw.Add(trail, TrailOpacity * t * fade), Projectile.oldRot[i], origin,
                    DrawScale * MathHelper.Lerp(TrailScaleMin, TrailScaleMax, t), SpriteEffects.None, 0f);
            }
            GodDraw.Centered(soft, Projectile.Center, GodDraw.Add(trail, GlowOpacity * fade), 0f, GlowDiameter / soft.Width);
            GodDraw.Centered(spark, Projectile.Center, GodDraw.Add(main, fade), 0f, new Vector2(SparkShort, SparkLong) * DrawScale * pulse);
            GodDraw.Centered(spark, Projectile.Center, GodDraw.Add(main, SparkCrossOpacity * fade), MathHelper.PiOver2,
                new Vector2(SparkShort, SparkLong * SparkCrossLength) * DrawScale * pulse);
            GodDraw.End();

            Main.spriteBatch.Draw(tex, Projectile.Center - Main.screenPosition, null, Color.Lerp(main, Color.White, BodyWhiten) * fade, Projectile.rotation, origin,
                DrawScale * BodyScale, SpriteEffects.None, 0f);
            return false;
        }
    }
}
