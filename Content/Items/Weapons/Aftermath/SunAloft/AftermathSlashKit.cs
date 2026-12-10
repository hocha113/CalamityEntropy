using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.Graphics.Renderers;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.Aftermath
{
    /// <summary>原版断钢剑命中闪光的换色版:两组四向十字 PrettySparkle(外圈半透、内圈实色),再沿十字撒一圈尘;纯本地</summary>
    public static class ExcaliburHitFx
    {
        private const float Life = 30f;

        public static void Spawn(Vector2 pos, Color outer, Color inner, int dustType, float size = 1f) {
            if (Main.dedServ) {
                return;
            }
            for (int i = 0; i < 4; i++) {
                Vector2 v = (MathHelper.PiOver2 * i).ToRotationVector2() * 4f;
                bool longArm = i % 2 == 1;
                Add(pos, outer, v.ToRotation(), new Vector2(longArm ? 4f : 2f, 0.5f) * 1.1f * size * (longArm ? 1.5f : 1f), -v * 0.2f * (longArm ? 1.5f : 1f), 0.35f);
                Add(pos, inner, v.ToRotation(), new Vector2(longArm ? 4f : 2f, 0.5f) * 0.7f * size * (longArm ? 1.5f : 1f), v * 0.2f * (longArm ? 1.5f : 1f), 0f);
                Dust d = Dust.NewDustPerfect(pos, dustType, v.RotatedBy(Main.rand.NextFloatDirection() * MathHelper.TwoPi * 0.025f) * Main.rand.NextFloat(), 0, default, 1.4f);
                d.noGravity = true;
            }
        }

        private static void Add(Vector2 pos, Color tint, float rotation, Vector2 scale, Vector2 velocity, float additive) {
            PrettySparkleParticle p = new PrettySparkleParticle {
                ColorTint = tint,
                LocalPosition = pos,
                Rotation = rotation,
                Scale = scale,
                FadeInNormalizedTime = 5E-06f,
                FadeOutNormalizedTime = 0.95f,
                TimeToLive = Life,
                FadeOutEnd = Life,
                FadeInEnd = Life / 2f,
                FadeOutStart = Life / 2f,
                AdditiveAmount = additive,
                Velocity = velocity,
                DrawVerticalAxis = false,
            };
            Main.ParticleSystem_World_OverPlayers.Add(p);
        }
    }

    /// <summary>
    /// 照原版永夜刃 972 / 断钢剑 982 的挥剑刀光重写的基类:贴图、判定锥、缩放曲线照原版,配色、尺寸与命中效果由子类给
    /// 画法照原版四层:暗色本体 → 雾层 → 亮刃 → 高光帧,剑尖一枚四角星芒;远端按判定自己补命中特效
    /// ai[0] 朝向乘重力,ai[1] 挥剑帧数,ai[2] 物品缩放
    /// </summary>
    public abstract class AftermathVanillaSlash : ModProjectile
    {
        protected abstract int VanillaType { get; }
        public override string Texture => "Terraria/Images/Projectile_" + VanillaType;

        /// <summary>相对原版刀光的整体尺寸</summary>
        protected abstract float SizeMult { get; }
        /// <summary>挥到末尾时的缩放增量,原版 972 是 0.2、982 是 0.6</summary>
        protected abstract float ScaleGrowth { get; }
        protected abstract Color BodyColor { get; }
        protected abstract Color MistColor { get; }
        protected abstract Color EdgeColor { get; }
        /// <summary>A 为 0 的加法高光色</summary>
        protected abstract Color ShineColor { get; }
        protected abstract Color SparkleTint { get; }
        protected abstract Color SparkColor { get; }
        protected abstract int DustType { get; }

        private const int SheetFrames = 4;
        private const float ConeLength = 94f;
        private const float ConeHalfAngle = MathHelper.PiOver4;
        private const float ConeLead = MathHelper.TwoPi / 25f;
        private const float BackConeFrom = 0.3f;
        private const float BackConeTo = 0.5f;
        private const float CutReach = 60f;
        private const float OwnerHitCheckDistance = 300f;
        private const float DrawScale = 1.1f;
        private const float InnerScale = 0.975f;
        private const float MistScale = 0.8f;
        private const float PeakAt = 0.6f;
        private const float ShineLead = 0.01f;
        private const float SparkleInset = 4f;
        private const float BodyAlpha = 0.75f;
        private const float MistAlpha = 0.3f;
        private const float EdgeAlpha = 0.7f;
        private const float ShineAlpha = 0.5f;
        /// <summary>StarTexture_White 边长 326</summary>
        private const float SparkleScale = 0.1f;
        private const float SparkleGlowScale = 0.16f;
        private const float DustRadius = 84f;
        private const float DustSpread = 0.7f;
        private const int DustOdds = 3;
        private const float DustScale = 1.1f;
        private const float DustDrift = 1.5f;
        private const float DustInherit = 0.2f;
        private const int HitSparks = 6;
        private const float SparkSpread = 0.4f;
        private const float SparkSpeedMin = 3f;
        private const float SparkSpeedMax = 9f;
        private const float SparkScale = 0.035f;
        private const int SparkLife = 12;
        private static readonly Vector2 SparkSquash = new(0.7f, 1f);

        protected float Dir => Projectile.ai[0];
        private float Duration => Math.Max(Projectile.ai[1], 1f);
        private float Progress => Projectile.localAI[0] / Duration;
        private readonly bool[] fxShown = new bool[Main.maxNPCs];

        public override void SetDefaults() {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.ownerHitCheck = true;
            Projectile.ownerHitCheckDistance = OwnerHitCheckDistance;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            Projectile.localAI[0]++;
            Player owner = Main.player[Projectile.owner];
            float t = Progress;
            Projectile.rotation = MathHelper.Pi * Dir * t + Projectile.velocity.ToRotation() + Dir * MathHelper.Pi + owner.fullRotation;
            Projectile.Center = owner.RotatedRelativePoint(owner.MountedCenter) - Projectile.velocity;
            Projectile.scale = (1f + t * ScaleGrowth) * Projectile.ai[2] * SizeMult;
            if (!Main.dedServ && Main.rand.NextBool(DustOdds)) {
                Mist(owner);
            }
            if (Projectile.owner != Main.myPlayer) {
                RemoteHitFx();
            }
            if (Projectile.localAI[0] >= Duration) {
                Projectile.Kill();
            }
        }

        private void Mist(Player owner) {
            float f = Projectile.rotation + Main.rand.NextFloatDirection() * MathHelper.PiOver2 * DustSpread;
            Vector2 vel = (f + Dir * MathHelper.PiOver2).ToRotationVector2() * DustDrift + owner.velocity * DustInherit;
            Dust dust = Dust.NewDustPerfect(Projectile.Center + f.ToRotationVector2() * DustRadius * Projectile.scale, DustType, vel, 0, default, DustScale);
            dust.noGravity = true;
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            float length = ConeLength * Projectile.scale;
            float cone = Projectile.rotation + ConeLead * Dir;
            if (targetHitbox.IntersectsConeSlowMoreAccurate(Projectile.Center, length, cone, ConeHalfAngle)) {
                return true;
            }
            float back = Utils.Remap(Projectile.localAI[0], Duration * BackConeFrom, Duration * BackConeTo, 1f, 0f);
            return back > 0f && targetHitbox.IntersectsConeSlowMoreAccurate(Projectile.Center, length, cone - MathHelper.PiOver4 * Dir * back, ConeHalfAngle);
        }

        public override void CutTiles() {
            float reach = CutReach * Projectile.scale;
            Vector2 from = Projectile.Center + (Projectile.rotation - MathHelper.PiOver4).ToRotationVector2() * reach;
            Vector2 to = Projectile.Center + (Projectile.rotation + MathHelper.PiOver4).ToRotationVector2() * reach;
            Utils.PlotTileLine(from, to, reach, DelegateMethods.CutTiles);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            OnSlashHit(target);
            HitFx(target);
        }

        /// <summary>主人端的命中效果,子类写</summary>
        protected virtual void OnSlashHit(NPC target) {
        }

        private void RemoteHitFx() {
            if (Main.dedServ) {
                return;
            }
            foreach (NPC npc in Main.ActiveNPCs) {
                if (fxShown[npc.whoAmI] || !npc.CanBeChasedBy() || Colliding(Projectile.Hitbox, npc.Hitbox) != true) {
                    continue;
                }
                fxShown[npc.whoAmI] = true;
                HitFx(npc);
            }
        }

        /// <summary>命中特效:沿挥向撒一把火花,外加换色的断钢剑十字闪光</summary>
        protected virtual void HitFx(NPC target) {
            if (Main.dedServ) {
                return;
            }
            Vector2 sweep = (Projectile.rotation + Dir * MathHelper.PiOver2).ToRotationVector2();
            for (int i = 0; i < HitSparks; i++) {
                Vector2 vel = sweep.RotatedByRandom(SparkSpread) * Main.rand.NextFloat(SparkSpeedMin, SparkSpeedMax);
                PRTLoader.NewParticle<PRT_GlowSparkCal>(target.Center, vel, SparkColor, SparkScale).Configure(false, SparkLife, SparkSquash);
            }
            ExcaliburHitFx.Spawn(target.Center, SparkleTint, SparkColor, DustType);
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Rectangle body = tex.Frame(1, SheetFrames);
            Rectangle shine = tex.Frame(1, SheetFrames, 0, SheetFrames - 1);
            Vector2 origin = body.Size() * 0.5f;
            Vector2 pos = Projectile.Center - Main.screenPosition;
            float t = Progress;
            float fade = Utils.Remap(t, 0f, PeakAt, 0f, 1f) * Utils.Remap(t, PeakAt, 1f, 1f, 0f);
            float scale = Projectile.scale * DrawScale;
            SpriteEffects flip = Dir >= 0f ? SpriteEffects.None : SpriteEffects.FlipVertically;
            Main.EntitySpriteDraw(tex, pos, body, BodyColor * (fade * BodyAlpha), Projectile.rotation - Dir * MathHelper.PiOver4 * (1f - t), origin, scale * InnerScale, flip);
            Main.EntitySpriteDraw(tex, pos, body, MistColor * (fade * MistAlpha), Projectile.rotation, origin, scale * MistScale, flip);
            Main.EntitySpriteDraw(tex, pos, body, EdgeColor * (fade * EdgeAlpha), Projectile.rotation, origin, scale * InnerScale, flip);
            Main.EntitySpriteDraw(tex, pos, shine, ShineColor * (fade * ShineAlpha), Projectile.rotation + Dir * ShineLead, origin, scale, flip);
            float tipRot = Projectile.rotation + Utils.Remap(t, 0f, 1f, 0f, MathHelper.PiOver2) * Dir;
            DrawSparkle(pos + tipRot.ToRotationVector2() * (tex.Width * 0.5f - SparkleInset) * scale, fade);
            return false;
        }

        private void DrawSparkle(Vector2 pos, float fade) {
            Texture2D star = CEExtraAssets.StarTexture;
            Vector2 origin = star.Size() * 0.5f;
            Main.EntitySpriteDraw(star, pos, null, (SparkleTint with { A = 0 }) * fade, 0f, origin, SparkleGlowScale, SpriteEffects.None);
            Main.EntitySpriteDraw(star, pos, null, ShineColor * fade, 0f, origin, SparkleScale, SpriteEffects.None);
        }
    }
}
