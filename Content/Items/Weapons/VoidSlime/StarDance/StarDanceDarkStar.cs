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
        public const int Size = 30; //黑洞星半径+50%(20->30)
        public const float BodyScale = 1.5f;
        public const int LifeUpdates = 300;
        public const int ExtraUpdates = 1;
        /// <summary>局部无敌 6 帧,按更新次数算要乘 1 + 额外更新</summary>
        public const int HitCooldownUpdates = 6 * (1 + ExtraUpdates);
        public const int MaxHits = 2;
        public const int FadeUpdates = 12 * (1 + ExtraUpdates);
        public const float HomingRange = 36f * 16f; //追踪半径缩小至36格
        public const int StraightUpdates = 10;
        public const float HomingSpeed = 13f;
        public const float HomingLerp = 0.08f;
        public const float SpinSpeed = 0.1f;
        public const int AfterimageCount = 24; //加长金色拖尾
        public const float GlowDiameter = 92f;
        #endregion

        private static readonly Color Gold = new(255, 206, 80);
        private static readonly Color PaleGold = new(255, 245, 195);
        private static readonly Color DeepGold = new(220, 125, 25);
        private static readonly Vector2[] trailPts = new Vector2[AfterimageCount + 1];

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
                SoundEngine.PlaySound(SoundID.DD2_BetsysWrathShot with { Volume = 0.52f, PitchVariance = 0.12f, MaxInstances = 5 }, Projectile.Center);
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
            Lighting.AddLight(Projectile.Center, Gold.ToVector3() * 0.95f * Shrink);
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
                SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.45f, Pitch = 0.25f, PitchVariance = 0.12f, MaxInstances = 5 }, target.Center);
                SandseaConquerorVfx.OrbHitStar(target.Center, Projectile.velocity);
                PRTLoader.NewParticle<PRT_SparkleCal>(target.Center, Vector2.Zero, Gold, 0.7f).Configure(Gold, 12, 0f, 1.5f);
            }
        }

        public override void OnKill(int timeLeft) {
            if (Main.dedServ) {
                return;
            }
            PRTLoader.NewParticle<PRT_SparkleCal>(Projectile.Center, Vector2.Zero, Gold, 0.4f * Shrink + 0.1f).Configure(Gold, 12, 0f, 1.2f);
        }

        /// <summary>较长双层金色拖尾 + 金色光辉晕环 + 明显金色轮廓 + 1.5倍黑洞星本体</summary>
        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Vector2 origin = tex.Size() / 2f;
            Vector2 half = Projectile.Size / 2f;
            float s = Shrink * BodyScale;

            int n = 0;
            trailPts[n++] = Projectile.Center;
            for (int i = 0; i < Projectile.oldPos.Length && n < trailPts.Length; i++) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    break;
                }
                trailPts[n++] = Projectile.oldPos[i] + half;
            }

            GodDraw.BeginAdditive();
            if (n >= 3) {
                ArraySegment<Vector2> seg = new ArraySegment<Vector2>(trailPts, 0, n);
                GodDraw.Strip(GodDraw.SoftLine, seg, t => 18f * Shrink * (1f - t), t => GodDraw.Add(Color.Lerp(Gold, DeepGold, t), 0.85f * Shrink * (1f - t)));
                GodDraw.Strip(GodDraw.SoftLine, seg, t => 7f * Shrink * (1f - t), t => GodDraw.Add(Color.Lerp(PaleGold, Gold, t), 0.92f * Shrink * (1f - t)));
            }
            //金色光辉晕环(控制叠层强度,避免白爆压没黑星暗芯)
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(Gold, 0.58f * Shrink), 0f, GlowDiameter * Shrink / GodDraw.Glow.Width);
            GodDraw.Centered(GodDraw.Corona, Projectile.Center, GodDraw.Add(PaleGold, 0.46f * Shrink), -Projectile.rotation * 0.7f, GlowDiameter * 0.55f * Shrink / GodDraw.Corona.Width);
            int count = Math.Min(10, Projectile.oldPos.Length);
            for (int i = count - 1; i >= 1; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = 1f - i / (float)count;
                Vector2 pos = Projectile.oldPos[i] + half;
                Main.spriteBatch.Draw(tex, pos - Main.screenPosition, null, GodDraw.Add(Gold, 0.48f * t * Shrink), Projectile.oldRot[i], origin, MathHelper.Lerp(0.65f, 1f, t) * s, SpriteEffects.None, 0f);
            }
            //明显金色轮廓(8向加亮描边)
            Vector2 centerScreen = Projectile.Center - Main.screenPosition;
            for (int i = 0; i < 8; i++) {
                Vector2 off = (MathHelper.TwoPi * i / 8f).ToRotationVector2() * (2.6f * Shrink);
                Main.spriteBatch.Draw(tex, centerScreen + off, null, GodDraw.Add(Gold, 0.78f * Shrink), Projectile.rotation, origin, s * 1.06f, SpriteEffects.None, 0f);
            }
            GodDraw.Centered(GodDraw.BloomRing, Projectile.Center, GodDraw.Add(Gold, 0.68f * Shrink), 0f, GodDraw.RingScale(16f * s));
            GodDraw.End();

            Main.spriteBatch.Draw(tex, centerScreen, null, Color.White * Shrink, Projectile.rotation, origin, s, SpriteEffects.None, 0f);
            return false;
        }
    }
}
