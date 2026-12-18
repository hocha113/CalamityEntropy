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

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.StellarFury
{
    /// <summary>
    /// 星之怒的施法体:跟着玩家,法杖朝光标,杖前悬一颗小太阳;脚底一座透视压扁、缓缓旋转的橙色法阵,玩家周身一层橙黄光
    /// 小太阳每 6 帧重选玩家周围 66 格内最近的至多 5 个敌人,向每个拉一道太阳射线;射线只打自己锁定的那一个,路上的别的敌人不吃
    /// 伤害倍率 = 2 - (锁定数 - 1) × 0.125,1 个 200%、5 个 150%;局部无敌 9 帧
    /// 各端都按同一规则自己选目标画射线,判伤只在使用者那端;光标朝向只在使用者那端读,方向变了就同步
    /// </summary>
    public class StellarFuryHeld : ModProjectile
    {
        #region 调参旋钮
        public const float SearchRange = 66f * 16f;
        public const int MaxTargets = 5;
        public const float MultSingle = 2f;
        public const float MultStep = 0.125f;
        public const int HitCooldown = 9;
        public const int RetargetInterval = 6;
        public const int GrowFrames = 20;
        /// <summary>法杖握点与小太阳离玩家中心的距离,像素</summary>
        public const float HoldDistance = 16f;
        public const float SunReach = 74f;
        public const float SunRadius = 18f;
        public const float BeamHalf = 9f;
        /// <summary>脚底法阵:半径、纵向压扁比例、每帧转角</summary>
        public const float CircleRadius = 64f;
        public const float CircleSquash = 0.32f;
        public const float CircleSpin = 0.025f;
        public const int CircleSegments = 48;
        public const int CircleMarks = 8;
        public const float AuraIntensity = 0.45f;
        public const float LightStrength = 0.9f;
        public const int HumInterval = 20;
        #endregion

        private static readonly Color SunOrange = new(255, 150, 40);
        private static readonly Color SunGold = new(255, 214, 110);
        private static readonly Color SunWhite = new(255, 248, 225);

        public override string Texture => "CalamityEntropy/Content/Items/Weapons/VoidSlime/StellarFury/StellarFury";

        private readonly int[] targets = new int[MaxTargets];
        private readonly float[] targetDist = new float[MaxTargets];
        private int targetCount;
        private int manaTimer;
        private float Age => Projectile.localAI[0];
        private float Grow => MathHelper.Clamp(Age / GrowFrames, 0f, 1f);
        private Vector2 Aim => Projectile.velocity.SafeNormalize(Vector2.UnitX);
        private Player Owner => Main.player[Projectile.owner];
        private Vector2 SunPosition => Owner.MountedCenter + Aim * SunReach;

        public static float DamageMult(int count) => MultSingle - (Math.Clamp(count, 1, MaxTargets) - 1) * MultStep;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = (int)(SearchRange * 2f);
        }

        public override void SetDefaults() {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = HitCooldown;
            Projectile.timeLeft = 2;
        }

        public override void AI() {
            Player owner = Owner;
            if (!owner.active || owner.dead || owner.noItems || owner.CCed || owner.HeldItem.type != ModContent.ItemType<StellarFury>()) {
                Projectile.Kill();
                return;
            }
            if (Projectile.owner == Main.myPlayer) {
                if (!owner.channel) {
                    Projectile.Kill();
                    return;
                }
                Vector2 aim = (Main.MouseWorld - owner.MountedCenter).SafeNormalize(Vector2.UnitX);
                if (Vector2.Dot(aim, Aim) < 0.999f) {
                    Projectile.netUpdate = true;
                }
                Projectile.velocity = aim;
                if (++manaTimer >= StellarFury.UseTime) {
                    manaTimer = 0;
                    if (!owner.CheckMana(owner.HeldItem, -1, true)) {
                        Projectile.Kill();
                        return;
                    }
                }
            }
            Vector2 dir = Aim;
            owner.ChangeDir(dir.X >= 0f ? 1 : -1);
            owner.heldProj = Projectile.whoAmI;
            owner.itemTime = 2;
            owner.itemAnimation = 2;
            owner.itemRotation = MathF.Atan2(dir.Y * owner.direction, dir.X * owner.direction);
            Projectile.Center = owner.MountedCenter + dir * HoldDistance;
            Projectile.rotation = dir.ToRotation();
            Projectile.timeLeft = 2;
            Projectile.localAI[0]++;

            if (Age % RetargetInterval == 1) {
                Retarget(owner);
            }
            Lighting.AddLight(owner.Center, SunOrange.ToVector3() * LightStrength * Grow);
            Lighting.AddLight(SunPosition, SunGold.ToVector3() * LightStrength * Grow);
            if (Main.dedServ) {
                return;
            }
            if (Age == 1) {
                SoundEngine.PlaySound(SoundID.Item20 with { Pitch = -0.2f, Volume = 0.8f }, owner.Center);
            }
            if (targetCount > 0 && Age % HumInterval == 0) {
                SoundEngine.PlaySound(SoundID.Item72 with { Volume = 0.3f, Pitch = 0.3f, MaxInstances = 3 }, SunPosition);
            }
            Motes(owner);
        }

        /// <summary>选玩家周围 66 格内最近的至多 5 个可追的敌人,插入排序维持从近到远</summary>
        private void Retarget(Player owner) {
            targetCount = 0;
            float[] dist = targetDist;
            float range = SearchRange * SearchRange;
            foreach (NPC npc in Main.ActiveNPCs) {
                if (!npc.CanBeChasedBy(Projectile)) {
                    continue;
                }
                float d = Vector2.DistanceSquared(npc.Center, owner.Center);
                if (d > range) {
                    continue;
                }
                int slot = targetCount < MaxTargets ? targetCount : MaxTargets;
                while (slot > 0 && dist[slot - 1] > d) {
                    if (slot < MaxTargets) {
                        dist[slot] = dist[slot - 1];
                        targets[slot] = targets[slot - 1];
                    }
                    slot--;
                }
                if (slot < MaxTargets) {
                    dist[slot] = d;
                    targets[slot] = npc.whoAmI;
                    targetCount = Math.Min(MaxTargets, targetCount + 1);
                }
            }
        }

        private bool IsLocked(int whoAmI) {
            for (int i = 0; i < targetCount; i++) {
                if (targets[i] == whoAmI) {
                    return true;
                }
            }
            return false;
        }

        private int LiveTargets() {
            int n = 0;
            for (int i = 0; i < targetCount; i++) {
                NPC npc = Main.npc[targets[i]];
                if (npc.active && npc.CanBeChasedBy(Projectile)) {
                    n++;
                }
            }
            return n;
        }

        public override bool? CanHitNPC(NPC target) => Grow >= 1f && IsLocked(target.whoAmI) ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => true;

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) {
            modifiers.SourceDamage *= DamageMult(LiveTargets());
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            if (Main.dedServ) {
                return;
            }
            Vector2 sunPos = Main.player[Projectile.owner].MountedCenter + Projectile.velocity.SafeNormalize(Vector2.UnitX) * SunReach;
            Vector2 beamDir = (target.Center - sunPos).SafeNormalize(Vector2.UnitX);
            SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.45f, Pitch = 0.25f, PitchVariance = 0.12f, MaxInstances = 5 }, target.Center);
            SandseaConquerorVfx.OrbHitStar(target.Center, beamDir);
            PRTLoader.NewParticle<PRT_SparkleCal>(target.Center, Vector2.Zero, SunGold, 0.7f).Configure(SunGold, 12, 0f, 1.5f);
        }

        /// <summary>法阵边缘往上飘的金色火星</summary>
        private void Motes(Player owner) {
            if (Age % 2 != 0) {
                return;
            }
            float a = Main.rand.NextFloat(MathHelper.TwoPi);
            Vector2 foot = owner.Bottom + new Vector2(0f, -2f);
            Vector2 pos = foot + new Vector2(MathF.Cos(a) * CircleRadius, MathF.Sin(a) * CircleRadius * CircleSquash);
            Dust d = Dust.NewDustPerfect(pos, DustID.GoldFlame, new Vector2(0f, -Main.rand.NextFloat(1.5f, 3.5f)), 0, default, Main.rand.NextFloat(1f, 1.5f) * Grow);
            d.noGravity = true;
        }

        private static readonly Vector2[] ellipse = new Vector2[CircleSegments + 1];
        private static readonly Vector2[] segment = new Vector2[2];

        private static void Ellipse(Vector2 center, float radius, float squash, float spin) {
            for (int i = 0; i <= CircleSegments; i++) {
                float a = spin + MathHelper.TwoPi * i / CircleSegments;
                ellipse[i] = center + new Vector2(MathF.Cos(a) * radius, MathF.Sin(a) * radius * squash);
            }
        }

        private static Vector2 OnEllipse(Vector2 center, float radius, float squash, float angle)
            => center + new Vector2(MathF.Cos(angle) * radius, MathF.Sin(angle) * radius * squash);

        public override bool PreDraw(ref Color lightColor) {
            Player owner = Owner;
            float g = Grow;
            float time = Main.GlobalTimeWrappedHourly;
            Vector2 foot = owner.Bottom + new Vector2(0f, -2f);
            float spin = Age * CircleSpin;
            float r = CircleRadius * (0.4f + 0.6f * GodDraw.EaseOut(g));

            GodDraw.BeginAdditive();
            //脚底法阵:外圈粗环、内圈细环、两个交叠的三角、沿外圈转的星点
            Ellipse(foot, r, CircleSquash, spin);
            GodDraw.Strip(GodDraw.SoftLine, ellipse, _ => 4f, _ => GodDraw.Add(SunOrange, 0.85f * g));
            Ellipse(foot, r * 0.72f, CircleSquash, -spin * 1.6f);
            GodDraw.Strip(GodDraw.SoftLine, ellipse, _ => 2f, _ => GodDraw.Add(SunGold, 0.7f * g));
            for (int k = 0; k < 6; k++) {
                segment[0] = OnEllipse(foot, r * 0.92f, CircleSquash, spin + MathHelper.TwoPi * k / 6f);
                segment[1] = OnEllipse(foot, r * 0.92f, CircleSquash, spin + MathHelper.TwoPi * (k + 2) / 6f);
                GodDraw.Strip(GodDraw.SoftLine, segment, _ => 1.6f, _ => GodDraw.Add(SunGold, 0.55f * g));
            }
            for (int k = 0; k < CircleMarks; k++) {
                Vector2 p = OnEllipse(foot, r, CircleSquash, -spin * 2f + MathHelper.TwoPi * k / CircleMarks);
                GodDraw.Centered(GodDraw.ThinStar, p, GodDraw.Add(SunWhite, 0.8f * g), 0f, 0.14f);
            }
            GodDraw.Centered(GodDraw.Glow, foot, GodDraw.Add(SunOrange, 0.35f * g), 0f, new Vector2(r * 2.4f, r * 2.4f * CircleSquash) / GodDraw.Glow.Size());
            //周身一层橙黄光,像一圈光照轮廓
            GodDraw.Centered(GodDraw.Glow, owner.Center, GodDraw.Add(SunGold, AuraIntensity * g), 0f, new Vector2(owner.width * 3.2f, owner.height * 2.2f) / GodDraw.Glow.Size());
            //太阳射线:外层橙、中层金、白芯,落点一团跳动的橙白光
            Vector2 sun = SunPosition;
            float pulse = 0.85f + 0.15f * MathF.Sin(time * 20f);
            for (int i = 0; i < targetCount && g >= 1f; i++) {
                NPC npc = Main.npc[targets[i]];
                if (!npc.active || !npc.CanBeChasedBy(Projectile)) {
                    continue;
                }
                GodDraw.Line(sun, npc.Center, BeamHalf * pulse, GodDraw.Add(SunOrange, 0.75f), 0.04f);
                GodDraw.Line(sun, npc.Center, BeamHalf * 0.5f, GodDraw.Add(SunGold, 0.9f), 0.04f);
                GodDraw.Line(sun, npc.Center, BeamHalf * 0.18f, GodDraw.Add(Color.White, 1f), 0.04f);
                GodDraw.Centered(GodDraw.Glow, npc.Center, GodDraw.Add(SunOrange, 0.7f * pulse), 0f, 0.5f);
                GodDraw.Centered(GodDraw.ThinStar, npc.Center, GodDraw.Add(SunWhite, 0.9f), time * 3f, 0.35f * pulse);
            }
            GodDraw.End();

            DrawStaff(owner);

            GodDraw.BeginAdditive();
            float s = SunRadius * (0.3f + 0.7f * GodDraw.EaseOut(g)) * (0.95f + 0.05f * MathF.Sin(time * 9f));
            GodDraw.Centered(GodDraw.Glow, sun, GodDraw.Add(SunOrange, 0.8f * g), 0f, s * 7f / GodDraw.Glow.Width);
            GodDraw.Centered(GodDraw.Corona, sun, GodDraw.Add(SunGold, 0.7f * g), time * 1.5f, s * 4.4f / GodDraw.Corona.Width);
            GodDraw.Centered(GodDraw.Glow, sun, GodDraw.Add(SunGold, g), 0f, s * 3f / GodDraw.Glow.Width);
            GodDraw.Centered(GodDraw.Glow, sun, GodDraw.Add(SunWhite, g), 0f, s * 1.5f / GodDraw.Glow.Width);
            GodDraw.Centered(GodDraw.ThinStar, sun, GodDraw.Add(Color.White, g), 0f, s / 40f);
            GodDraw.End();
            return false;
        }

        /// <summary>法杖贴图斜 45 度朝右上,握柄在左下;朝左时镜像</summary>
        private void DrawStaff(Player owner) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            bool left = owner.direction < 0;
            float rotation = Projectile.rotation + (left ? MathHelper.Pi * 0.75f : MathHelper.PiOver4);
            Vector2 origin = left ? new Vector2(tex.Width, tex.Height) : new Vector2(0f, tex.Height);
            SpriteEffects fx = left ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            Color light = Lighting.GetColor(Projectile.Center.ToTileCoordinates());
            Main.EntitySpriteDraw(tex, owner.MountedCenter - Main.screenPosition, null, Color.Lerp(light, Color.White, 0.4f), rotation, origin, Projectile.scale, fx);
        }
    }
}
