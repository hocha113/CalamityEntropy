using CalamityEntropy.Content.Items.Armor.Sunblaze;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.SatelliteStaff
{
    /// <summary>耀斑射线,高速直线穿5敌,每次命中触发破晓式爆炸</summary>
    public class SatelliteStaffFlare : ModProjectile
    {
        #region 调参旋钮
        public const int Size = 16;                     //px
        public const int Lifetime = 200;                //更新(5次/帧)
        public const int ExtraUpdates = 4;
        public const int MaxHits = 5;
        public const float StreakLength = 150f;         //光带长(px)
        public const float HalfWidth = 7f;              //px
        public const float HeadGlow = 48f;              //头部光晕(px)
        public const float ExplosionMult = 1f;          //爆炸伤害倍率
        public const int BurnFrames = 180;              //烈日灼烧(帧,3秒)
        //光带分段与叠层
        public const float MidKnot = 0.5f;
        public const float HeadKnot = 0.85f;
        public const float TailWidth = 0.3f;
        public const float MinVisibleLength = 2f;       //px
        public const float OuterWidth = 2f;
        public const float OuterOpacity = 0.6f;
        public const float HeadGlowOpacity = 0.8f;
        public const float CoreWidth = 0.4f;
        public const float LightStrength = 0.8f;
        public const float SoundPitch = 1.2f;
        public const float SoundPitchBand = 0.1f;
        public const float SoundVolume = 0.4f;
        public const int SoundMaxInstances = 3;
        #endregion

        public static readonly Color Outer = new(255, 104, 28);
        public static readonly Color Body = new(255, 170, 60);
        public static readonly Color Core = new(255, 240, 170);

        private int age; //已过更新数

        public override string Texture => CEUtils.WhiteTexPath;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.MinionShot[Type] = true;
        }

        public override void SetDefaults() {
            Projectile.width = Projectile.height = Size;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Summon;
            Projectile.penetrate = MaxHits;
            Projectile.timeLeft = Lifetime;
            Projectile.extraUpdates = ExtraUpdates;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
        }

        public override bool? CanCutTiles() => false;

        public override void AI() {
            age++;
            Projectile.rotation = Projectile.velocity.ToRotation();
            Lighting.AddLight(Projectile.Center, Body.ToVector3() * LightStrength);
            if (Projectile.localAI[0] == 0f) {
                Projectile.localAI[0] = 1f;
                if (!Main.dedServ) {
                    VSlimeVfx.Cue("lasershoot", Projectile.Center, SoundPitch + Main.rand.NextFloat(-SoundPitchBand, SoundPitchBand), SoundVolume, SoundMaxInstances);
                }
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            target.AddBuff(ModContent.BuffType<SunblazeBurn>(), BurnFrames);
            if (Projectile.owner != Main.myPlayer) {
                return;
            }
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), target.Center, Vector2.Zero, ModContent.ProjectileType<SatelliteStaffExplosion>(),
                (int)(Projectile.damage * ExplosionMult), Projectile.knockBack, Projectile.owner);
        }

        //加法双层光带与头部光晕,直通道绘实色亮芯
        public override bool PreDraw(ref Color lightColor) {
            Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            float length = Math.Min(StreakLength, age * Projectile.velocity.Length());
            if (length < MinVisibleLength) {
                return false;
            }
            Vector2 head = Projectile.Center;
            Vector2 tail = head - dir * length;
            Vector2[] line = { tail, Vector2.Lerp(tail, head, MidKnot), Vector2.Lerp(tail, head, HeadKnot), head };
            GodDraw.BeginAdditive();
            GodDraw.Strip(GodDraw.SoftLine, line, t => HalfWidth * OuterWidth * MathHelper.Lerp(TailWidth, 1f, t), t => GodDraw.Add(Outer, OuterOpacity * t));
            GodDraw.Strip(GodDraw.SoftLine, line, t => HalfWidth * MathHelper.Lerp(TailWidth, 1f, t), t => GodDraw.Add(Body, t));
            GodDraw.Centered(GodDraw.Glow, head, GodDraw.Add(Body, HeadGlowOpacity), 0f, HeadGlow / GodDraw.Glow.Width);
            GodDraw.End();
            GodDraw.BeginStraightAlpha();
            GodDraw.Strip(CEUtils.getExtraTex("white"), line, t => HalfWidth * CoreWidth * t, t => GodDraw.Straight(Core, t));
            GodDraw.End();
            return false;
        }
    }
}
