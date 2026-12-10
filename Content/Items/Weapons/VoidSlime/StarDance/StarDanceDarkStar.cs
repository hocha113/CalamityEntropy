using CalamityEntropy.Content.Items.Weapons.SandseaDragon.Conqueror;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.StarDance
{
    /// <summary>
    /// 三体问题的黑洞星:金边黑星带金色残影,外观借星辰史莱姆手杖的黑洞星;无限穿透,局部无敌 6 帧,追 60 格内的敌人
    /// 总共打出 2 次伤害后不再判伤,12 帧内缩小消失;命中特效借沙海征服者能量球的星芒
    /// ai[0] 目标下标(-1 为无),由使用者那端选定并同步;ai[1] 已命中次数,打满时同步一次让各端一起缩小
    /// </summary>
    public class StarDanceDarkStar : ModProjectile
    {
        #region 调参旋钮
        public const int Size = 20;
        public const int LifeUpdates = 300;
        public const int ExtraUpdates = 1;
        /// <summary>局部无敌 6 帧,按更新次数算要乘 1 + 额外更新</summary>
        public const int HitCooldownUpdates = 6 * (1 + ExtraUpdates);
        public const int MaxHits = 2;
        public const int FadeUpdates = 12 * (1 + ExtraUpdates);
        public const float HomingRange = 60f * 16f;
        public const int StraightUpdates = 10;
        public const float HomingSpeed = 13f;
        public const float HomingLerp = 0.08f;
        public const float SpinSpeed = 0.1f;
        public const int AfterimageCount = 8;
        public const float GlowDiameter = 44f;
        #endregion

        private static readonly Color Gold = new(255, 196, 70);

        public override string Texture => "CalamityEntropy/Content/Items/Weapons/VoidSlime/CelestialSlimeStaff/CelestialSlimeStaffDarkStar";

        private float Age => Projectile.localAI[0];
        private int Hits => (int)Projectile.ai[1];
        private bool Spent => Hits >= MaxHits;
        /// <summary>打满后开始缩小的那一更新,本地记</summary>
        private float FadeFrom {
            get => Projectile.localAI[1];
            set => Projectile.localAI[1] = value;
        }
        private float Shrink => Spent && FadeFrom > 0f ? MathHelper.Clamp(1f - (Age - FadeFrom) / FadeUpdates, 0f, 1f) : 1f;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = AfterimageCount;
            ProjectileID.Sets.TrailingMode[Type] = 2;
        }

        public override void SetDefaults() {
            Projectile.width = Projectile.height = Size;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.timeLeft = LifeUpdates;
            Projectile.extraUpdates = ExtraUpdates;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = HitCooldownUpdates;
        }

        public override void AI() {
            Projectile.localAI[0]++;
            if (Age == 1 && !Main.dedServ) {
                SoundEngine.PlaySound(SoundID.Item8 with { Volume = 0.45f, Pitch = 0.4f, MaxInstances = 6 }, Projectile.Center);
            }
            if (Spent) {
                if (FadeFrom <= 0f) {
                    FadeFrom = Age;
                }
                Projectile.velocity *= 0.9f;
                if (Shrink <= 0f) {
                    Projectile.Kill();
                    return;
                }
            }
            else if (Age > StraightUpdates) {
                Home();
            }
            Projectile.rotation += SpinSpeed;
            Lighting.AddLight(Projectile.Center, Gold.ToVector3() * 0.4f * Shrink);
        }

        private void Home() {
            NPC target = Target();
            if (target == null && Projectile.owner == Main.myPlayer) {
                NPC next = Projectile.FindTargetWithinRange(HomingRange);
                if (next != null) {
                    Projectile.ai[0] = next.whoAmI;
                    Projectile.netUpdate = true;
                    target = next;
                }
            }
            if (target != null) {
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, Projectile.DirectionTo(target.Center) * HomingSpeed, HomingLerp);
            }
        }

        private NPC Target() {
            int index = (int)Projectile.ai[0];
            if (index < 0 || index >= Main.maxNPCs) {
                return null;
            }
            NPC npc = Main.npc[index];
            return npc.CanBeChasedBy(Projectile) && npc.Distance(Projectile.Center) <= HomingRange ? npc : null;
        }

        public override bool? CanHitNPC(NPC target) => Spent ? false : null;

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            Projectile.ai[1]++;
            if (Spent) {
                Projectile.netUpdate = true;
            }
            if (!Main.dedServ) {
                SandseaConquerorVfx.OrbHitStar(target.Center, Projectile.velocity);
                PRTLoader.NewParticle<PRT_SparkleCal>(target.Center, Vector2.Zero, Gold, 0.6f).Configure(Gold, 12, 0f, 1.4f);
            }
        }

        public override void OnKill(int timeLeft) {
            if (Main.dedServ) {
                return;
            }
            PRTLoader.NewParticle<PRT_SparkleCal>(Projectile.Center, Vector2.Zero, Gold, 0.4f * Shrink + 0.1f).Configure(Gold, 12, 0f, 1.2f);
        }

        /// <summary>残影用加法画同一张贴图:黑色本体加不出亮度,只剩金边幽影;本体用普通混合</summary>
        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Vector2 origin = tex.Size() / 2f;
            float s = Shrink;
            GodDraw.BeginAdditive();
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(Gold, 0.45f * s), 0f, GlowDiameter * s / GodDraw.Glow.Width);
            int count = Projectile.oldPos.Length;
            for (int i = count - 1; i >= 1; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = 1f - i / (float)count;
                Vector2 pos = Projectile.oldPos[i] + Projectile.Size / 2f;
                Main.spriteBatch.Draw(tex, pos - Main.screenPosition, null, GodDraw.Add(Gold, 0.5f * t * s), Projectile.oldRot[i], origin, MathHelper.Lerp(0.6f, 1f, t) * s, SpriteEffects.None, 0f);
            }
            GodDraw.End();
            Main.spriteBatch.Draw(tex, Projectile.Center - Main.screenPosition, null, Color.White * s, Projectile.rotation, origin, s, SpriteEffects.None, 0f);
            return false;
        }
    }
}
