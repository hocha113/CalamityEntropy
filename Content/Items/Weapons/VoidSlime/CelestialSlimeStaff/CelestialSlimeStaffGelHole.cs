using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using VoidSlimeNPC = CalamityEntropy.Content.NPCs.VoidSlime.VoidSlime;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.CelestialSlimeStaff
{
    /// <summary>小型凝胶黑洞,黏附于命中边缘跟随目标并复用VDSingularity金色旋流绘制</summary>
    //ai[0]跟随敌人下标,ai[1]/ai[2]相对目标中心的边缘黏附偏移
    public class CelestialSlimeStaffGelHole : ModProjectile
    {
        #region 调参旋钮
        public const float Radius = 38f;                //略微缩小视觉与判定尺寸(48->38)
        public const int Lifetime = 54;                 //帧(0.9秒)
        public const int HitCooldown = 36;              //局部无敌帧
        public const int ArmorPen = 40;
        public const int OpenFrames = 8;                //张开(帧)
        public const int CloseFrames = 12;              //收拢(帧)
        public const float Spin = 1.8f;
        public const float CoreFraction = 0.5f;         //黑盘占比
        public const int DustEvery = 2;                 //金尘间隔(帧)
        public const float DustMinDistance = 30f;       //px
        public const float DustMaxDistance = 72f;       //px
        public const float GlowSize = 5f;               //半径倍率
        public const float GlowOpacity = 0.7f;
        public const float SwirlSize = 2f;              //旋流半宽倍率
        public const float MinVisibleOpen = 0.01f;
        public const float LightStrength = 0.6f;
        public const float SoundPitch = 1.6f;
        public const float SoundPitchBand = 0.1f;
        public const float SoundVolume = 0.3f;
        public const int SoundMaxInstances = 3;
        #endregion

        //吸积盘金、热边浅金
        public static readonly Color Disk = new(255, 186, 60);
        public static readonly Color Hot = new(255, 238, 176);

        public override string Texture => CEUtils.WhiteTexPath;

        private int Age => Lifetime - Projectile.timeLeft;
        private float Open => GodDraw.EaseOut(Age / (float)OpenFrames) * GodDraw.Span(Projectile.timeLeft, 0f, CloseFrames);

        public override void SetStaticDefaults() {
            ProjectileID.Sets.MinionShot[Type] = true;
        }

        public override void SetDefaults() {
            Projectile.width = Projectile.height = (int)(Radius * 2f);
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Summon;
            Projectile.penetrate = -1;
            Projectile.timeLeft = Lifetime;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = HitCooldown;
            Projectile.ArmorPenetration = ArmorPen;
        }

        public override bool? CanCutTiles() => false;

        public override void AI() {
            int index = (int)Projectile.ai[0];
            NPC host = index >= 0 && index < Main.maxNPCs ? Main.npc[index] : null;
            if (host != null && host.active) {
                Projectile.Center = host.Center + new Vector2(Projectile.ai[1], Projectile.ai[2]);
                Projectile.velocity = Vector2.Zero;
            }
            else {
                Projectile.velocity = Vector2.Zero;
            }
            Lighting.AddLight(Projectile.Center, Disk.ToVector3() * LightStrength * Open);
            if (Main.dedServ) {
                return;
            }
            if (Projectile.localAI[0] == 0f) {
                Projectile.localAI[0] = 1f;
                VSlimeVfx.Cue("BlackholeSpawn", Projectile.Center, SoundPitch + Main.rand.NextFloat(-SoundPitchBand, SoundPitchBand), SoundVolume, SoundMaxInstances);
            }
            if (Age % DustEvery == 0) {
                VSlimeVfx.Converge(Projectile.Center, DustMinDistance, DustMaxDistance, DustID.GoldFlame);
            }
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            Vector2 closest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
            return Vector2.DistanceSquared(closest, Projectile.Center) <= Radius * Radius;
        }

        //先加法底光,再绘旋流与黑盘
        public override bool PreDraw(ref Color lightColor) {
            float open = Open;
            if (open <= MinVisibleOpen) {
                return false;
            }
            GodDraw.BeginAdditive();
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(Disk, GlowOpacity * open), 0f, Radius * GlowSize / GodDraw.Glow.Width);
            GodDraw.End();
            VoidSlimeNPC.DrawSwirl(Projectile.Center, Radius * SwirlSize * open, CoreFraction, Disk, Hot, Spin, open);
            return false;
        }
    }
}
