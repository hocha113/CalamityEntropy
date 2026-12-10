using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Content.Particles.CalamityPorts;
using CalamityEntropy.Core.Graphics;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.Aftermath.NebulaVortexStaff
{
    /// <summary>星云涡旋,追踪30格敌人并周期发射烈焰,到期释放4团蓝焰</summary>
    //ai[0]=目标NPC序号+1(0无目标),主人端写入同步
    public class NebulaVortexStaffVortex : ModProjectile
    {
        #region 调参旋钮
        public const int Life = 30 * 60;            //帧(30秒)
        public const float ContactDamageMult = 2f;
        public const int ContactHitCooldown = 15;   //帧
        public const float ContactRadius = 56f;     //px(3.5格)
        public const float VisualRadius = 72f;      //px(4.5格)
        public const float ChaseRange = 30f * 16f;  //px(30格)
        public const float FireRange = 40f * 16f;   //px(40格)
        public const int RetargetInterval = 10;     //帧
        public const int SyncInterval = 120;        //主人端同步间隔(帧)
        public const float ChaseSpeed = 2.6f;       //px/帧
        public const float WanderSpeed = 1.6f;      //px/帧
        public const float ArriveRadius = 48f;      //减速停靠半径(px)
        public const float SteerLerp = 0.06f;       //每帧速度插值
        public const int FireInterval = 20;         //帧
        public const float BlazeSpeed = 6f;         //px/更新(3次/帧)
        public const int ArmCount = 3;
        public const float ArmTipRadius = 50f;      //px
        public const float ArmSpin = 0.05f;         //rad/帧
        //终结蓝焰与缩放节奏
        public const int FinaleCount = 4;
        public const float FinaleDamageMult = 3f;
        public const float FinaleSpeed = 4f;        //px/更新(4次/帧)
        public const float FinaleFanStep = 0.3f;    //扇形夹角(rad)
        public const int GrowFrames = 20;           //帧
        public const int CollapseFrames = 40;       //收拢帧数(期间停火)
        public const float CollapseMinScale = 0.35f;
        public const float PulseAmount = 0.04f;
        public const float PulseSpeed = 0.08f;      //rad/帧
        public const float CoreRadius = 22f;        //px
        public const float TipGlowRadius = 12f;     //px
        public const float GlowVisibleFrac = 0.4f;  //Glow2可见半径占比
        public const float RingTexSize = 156f;      //HollowCircleHardEdge边长(px)
        //粒子与音效
        public const float MoteSwirl = 2.5f;        //切向(px/帧)
        public const float MoteInward = 1.5f;       //向内(px/帧)
        public const float MoteInwardCollapse = 4f; //收拢向内(px/帧)
        public const int MoteLife = 24;             //帧
        public const int PoofMoteCount = 14;        //提前移除星尘数
        public const float SpawnVolume = 0.6f;
        public const float LightStrength = 1f;
        public const int SpawnMaxInstances = 2;
        public const float RingStartScale = 0.1f;
        public const int SpawnRingLife = 20;        //帧
        public const float MoteMinRadius = 0.85f;
        public const float MoteMaxRadius = 1.15f;
        public const float MoteMinScale = 0.25f;
        public const float MoteMaxScale = 0.4f;
        public const float MoteOpacity = 0.85f;
        public const float PoofSpread = 0.7f;
        public const float PoofSpeed = 4f;          //px/帧
        public const float PoofMinScale = 0.3f;
        public const float PoofMaxScale = 0.5f;
        public const float CoreBaseOpacity = 0.7f;
        public const float TipGlowOpacity = 0.8f;
        #endregion

        //暗底旋涡(自转倍率,缩放,颜色),真alpha压暗背景
        private static readonly (float Spin, float Scale, Color Tint)[] DarkLayers = {
            (0.6f, 1f, new Color(50, 18, 90, 210)),
            (-1.1f, 0.72f, new Color(96, 40, 150, 150)),
        };
        //星云奥秘层(原版617贴图60px),三层反向旋转
        private static readonly (float Spin, float Scale, Color Tint)[] ArcanumLayers = {
            (1.4f, 1.15f, new Color(255, 80, 200) * 0.6f),
            (-2f, 0.85f, new Color(170, 110, 255) * 0.6f),
            (2.8f, 0.55f, new Color(255, 210, 245) * 0.75f),
        };
        private const float ArcanumSize = 60f;
        private const float RayScale = 1.4f;        //Star2尖刺光芒(128px)
        public const int MotesPerFrame = 2;
        public const int DarkMoteOdds = 3;
        public const float RedMoteChance = 0.25f;
        public static readonly Color NebulaRed = new Color(255, 70, 110);

        public static readonly Color NebulaPink = new Color(255, 90, 210);
        public static readonly Color NebulaLavender = new Color(170, 120, 255);
        public static readonly Color NebulaCore = new Color(255, 210, 245);

        private int age;

        private NPC Target {
            get {
                int t = (int)Projectile.ai[0] - 1;
                if (t < 0 || t >= Main.maxNPCs) {
                    return null;
                }
                NPC npc = Main.npc[t];
                return npc.CanBeChasedBy(Projectile) ? npc : null;
            }
        }

        //绘制走PreDraw,无独立贴图
        public override string Texture => CEUtils.WhiteTexPath;

        public override void SetDefaults() {
            Projectile.width = Projectile.height = (int)(ContactRadius * 2f);
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = ContactHitCooldown;
            Projectile.timeLeft = Life;
            Projectile.netImportant = true;
        }

        public override bool? CanCutTiles() => false;

        public override void AI() {
            age++;
            if (!Main.player[Projectile.owner].active) {
                Projectile.Kill();
                return;
            }
            bool mine = Projectile.owner == Main.myPlayer;
            if (mine && age % RetargetInterval == 0) {
                float want = FindTarget(ChaseRange, false) + 1;
                if (want != Projectile.ai[0]) {
                    Projectile.ai[0] = want;
                    Projectile.netUpdate = true;
                }
            }
            if (mine && age % SyncInterval == 0) {
                Projectile.netUpdate = true;
            }
            Steer();
            Projectile.rotation += ArmSpin;
            Projectile.scale = CurrentScale();
            bool collapsing = Projectile.timeLeft <= CollapseFrames;
            if (mine && !collapsing && age % FireInterval == 0) {
                Fire();
            }
            Lighting.AddLight(Projectile.Center, NebulaLavender.ToVector3() * LightStrength * Projectile.scale);
            if (!Main.dedServ) {
                Effects(collapsing);
            }
        }

        private int FindTarget(float range, bool needSight) {
            int best = -1;
            float bestDist = range;
            foreach (NPC npc in Main.ActiveNPCs) {
                if (!npc.CanBeChasedBy(Projectile)) {
                    continue;
                }
                if (needSight && !Collision.CanHitLine(Projectile.Center, 1, 1, npc.position, npc.width, npc.height)) {
                    continue;
                }
                float d = Vector2.Distance(npc.Center, Projectile.Center);
                if (d < bestDist) {
                    bestDist = d;
                    best = npc.whoAmI;
                }
            }
            return best;
        }

        private void Steer() {
            NPC target = Target;
            Vector2 desired;
            if (target != null) {
                Vector2 to = target.Center - Projectile.Center;
                desired = to.SafeNormalize(Vector2.Zero) * ChaseSpeed * MathHelper.Clamp(to.Length() / ArriveRadius, 0f, 1f);
            }
            else {
                desired = Projectile.velocity.SafeNormalize(Vector2.UnitX) * WanderSpeed;
            }
            Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, SteerLerp);
        }

        private float CurrentScale() {
            float grow = MathHelper.Clamp(age / (float)GrowFrames, 0f, 1f);
            grow = 1f - (1f - grow) * (1f - grow);
            float collapse = MathHelper.Clamp(Projectile.timeLeft / (float)CollapseFrames, 0f, 1f);
            return grow * MathHelper.Lerp(CollapseMinScale, 1f, collapse);
        }

        private Vector2 ArmTip(int arm) {
            float angle = Projectile.rotation + MathHelper.TwoPi * arm / ArmCount;
            return Projectile.Center + angle.ToRotationVector2() * (ArmTipRadius * Projectile.scale);
        }

        private void Fire() {
            int t = FindTarget(FireRange, true);
            if (t < 0) {
                return;
            }
            NPC target = Main.npc[t];
            Vector2 tip = ArmTip(age / FireInterval % ArmCount);
            //旋臂尖卡墙时改由涡心发射
            if (!Collision.CanHitLine(tip, 1, 1, target.position, target.width, target.height)) {
                tip = Projectile.Center;
            }
            Vector2 vel = (target.Center - tip).SafeNormalize(Vector2.UnitX) * BlazeSpeed;
            Projectile.NewProjectile(Projectile.GetSource_FromAI(), tip, vel, ModContent.ProjectileType<NebulaVortexStaffBlaze>(), Projectile.damage, Projectile.knockBack, Projectile.owner);
        }

        private void Effects(bool collapsing) {
            if (age == 1) {
                CEUtils.PlaySound("VortexSpawn", 1f, Projectile.Center, SpawnMaxInstances, SpawnVolume);
                PRTLoader.NewParticle<PRT_PulseRing>(Projectile.Center, Vector2.Zero, NebulaPink, RingStartScale).Configure(VisualRadius * 2f / RingTexSize, SpawnRingLife);
            }
            //外缘卷入中心的星屑与暗紫烟尘
            float inward = collapsing ? MoteInwardCollapse : MoteInward;
            for (int i = 0; i < MotesPerFrame; i++) {
                Vector2 radial = CEUtils.randomRot().ToRotationVector2();
                Vector2 spawn = Projectile.Center + radial * (VisualRadius * Projectile.scale * Main.rand.NextFloat(MoteMinRadius, MoteMaxRadius));
                Vector2 vel = radial.RotatedBy(MathHelper.PiOver2) * MoteSwirl - radial * inward + Projectile.velocity;
                Color mote = Main.rand.NextFloat() < RedMoteChance ? NebulaRed : Main.rand.NextBool() ? NebulaPink : NebulaLavender;
                PRTLoader.NewParticle<PRT_Light>(spawn, vel, mote, Main.rand.NextFloat(MoteMinScale, MoteMaxScale)).Configure(MoteOpacity, lifetime: MoteLife);
            }
            if (Main.rand.NextBool(DarkMoteOdds)) {
                Vector2 radial = CEUtils.randomRot().ToRotationVector2();
                Vector2 at = Projectile.Center + radial * (VisualRadius * Projectile.scale * Main.rand.NextFloat(0.5f, 1.1f));
                Dust d = Dust.NewDustPerfect(at, DustID.Shadowflame, radial.RotatedBy(MathHelper.PiOver2) * MoteSwirl + Projectile.velocity, 0, default, Main.rand.NextFloat(1f, 1.5f));
                d.noGravity = true;
            }
        }

        private bool InContact(Rectangle box) {
            Vector2 nearest = Vector2.Clamp(Projectile.Center, box.TopLeft(), box.BottomRight());
            float r = ContactRadius * Projectile.scale;
            return Vector2.DistanceSquared(nearest, Projectile.Center) < r * r;
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => InContact(targetHitbox);

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) {
            modifiers.SourceDamage *= ContactDamageMult;
            modifiers.HitDirectionOverride = target.Center.X >= Projectile.Center.X ? 1 : -1;
        }

        public override void OnKill(int timeLeft) {
            //自然到期释放终结蓝焰,声光由带FinaleTag的蓝焰播
            if (timeLeft <= 0 && Projectile.owner == Main.myPlayer) {
                int type = ModContent.ProjectileType<NebulaVortexStaffBlazeBlue>();
                int damage = (int)(Projectile.damage * FinaleDamageMult);
                int t = FindTarget(FireRange, false);
                for (int i = 0; i < FinaleCount; i++) {
                    float angle = t >= 0
                        ? (Main.npc[t].Center - Projectile.Center).ToRotation() + (i - (FinaleCount - 1) / 2f) * FinaleFanStep
                        : Projectile.rotation + MathHelper.TwoPi * i / FinaleCount;
                    Vector2 vel = angle.ToRotationVector2() * FinaleSpeed;
                    float tag = i == 0 ? NebulaVortexStaffBlazeBlue.FinaleTag : 0f;
                    Projectile.NewProjectile(Projectile.GetSource_Death(), Projectile.Center, vel, type, damage, Projectile.knockBack, Projectile.owner, 0f, 0f, tag);
                }
            }
            if (Main.dedServ || timeLeft <= CollapseFrames) {
                return;
            }
            //被替掉或主人离开时仅散成星尘
            float r = VisualRadius * Projectile.scale;
            for (int i = 0; i < PoofMoteCount; i++) {
                Color mote = Main.rand.NextBool() ? NebulaPink : NebulaLavender;
                PRTLoader.NewParticle<PRT_Light>(Projectile.Center + CEUtils.randomPointInCircle(r * PoofSpread), CEUtils.randomPointInCircle(PoofSpeed), mote, Main.rand.NextFloat(PoofMinScale, PoofMaxScale)).Configure(MoteOpacity, lifetime: MoteLife);
            }
        }

        /// <summary>暗底旋涡、星云奥秘层、尖刺光芒与核心旋臂光点</summary>
        public override bool PreDraw(ref Color lightColor) {
            Texture2D vortex = CEUtils.getExtraTex("SoulVortex");
            Texture2D glow = CEExtraAssets.Glow2;
            Main.instance.LoadProjectile(ProjectileID.NebulaArcanum);
            Texture2D arcanum = TextureAssets.Projectile[ProjectileID.NebulaArcanum].Value;
            Texture2D ray = CEUtils.getExtraTex("Star2");
            Vector2 center = Projectile.Center - Main.screenPosition;
            float pulse = 1f + PulseAmount * MathF.Sin(age * PulseSpeed);
            float bodyScale = VisualRadius / (vortex.Width / 2f) * Projectile.scale * pulse;
            Vector2 vo = vortex.Size() / 2f;
            foreach (var layer in DarkLayers) {
                Main.EntitySpriteDraw(vortex, center, null, layer.Tint, Projectile.rotation * layer.Spin, vo, bodyScale * layer.Scale, SpriteEffects.None);
            }
            Main.spriteBatch.UseBlendState(BlendState.Additive);
            float arcanumScale = VisualRadius * 2f / ArcanumSize * Projectile.scale * pulse;
            foreach (var layer in ArcanumLayers) {
                Main.EntitySpriteDraw(arcanum, center, null, layer.Tint, Projectile.rotation * layer.Spin, arcanum.Size() / 2f, arcanumScale * layer.Scale, SpriteEffects.None);
            }
            float rayScale = RayScale * Projectile.scale * pulse;
            Main.EntitySpriteDraw(ray, center, null, NebulaPink * 0.7f, Projectile.rotation * 0.5f, ray.Size() / 2f, rayScale, SpriteEffects.None);
            Main.EntitySpriteDraw(ray, center, null, NebulaLavender * 0.6f, -Projectile.rotation * 0.7f + MathHelper.PiOver4, ray.Size() / 2f, rayScale * 0.75f, SpriteEffects.None);
            //收拢时核心增亮放大
            float collapse = 1f - MathHelper.Clamp(Projectile.timeLeft / (float)CollapseFrames, 0f, 1f);
            float glowUnit = glow.Width * GlowVisibleFrac;
            Vector2 go = glow.Size() / 2f;
            Main.EntitySpriteDraw(glow, center, null, NebulaCore * MathHelper.Lerp(CoreBaseOpacity, 1f, collapse), 0f, go, CoreRadius * (1f + collapse) / glowUnit * pulse, SpriteEffects.None);
            for (int k = 0; k < ArmCount; k++) {
                Main.EntitySpriteDraw(glow, ArmTip(k) - Main.screenPosition, null, NebulaLavender * TipGlowOpacity, 0f, go, TipGlowRadius * Projectile.scale / glowUnit, SpriteEffects.None);
            }
            Main.spriteBatch.ExitShaderRegion();
            return false;
        }
    }
}
