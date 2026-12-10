using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>凝星刃弹幕配色</summary>
    internal static class GelstarColors
    {
        public static readonly Color Violet = new(176, 92, 255);
        public static readonly Color Pale = new(232, 214, 255);
        public static readonly Color Gold = new(255, 226, 150);
        public static readonly Color Ink = new(8, 4, 18); //斩切黑芯(配真透明贴图)
    }

    /// <summary>
    /// 凝星刃宇宙镰刀:飞满64格折返,首击劈黑斩切(150%),每次命中迸8向幻影刀刃(60%)
    /// ai[0] 0飞出/1折返,ai[1]已劈斩切,localAI[0]累计路程
    /// </summary>
    public class GelstarBoomerang : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Content/Items/VoidSlime/GelstarBlade";

        public const float OutSpeed = 36f;
        public const float Range = 64f * 16f;
        public const float ReturnSpeed = 44f;
        public const float ReturnLerp = 0.22f;
        public const float CatchDistance = 48f;
        public const float SpinSpeed = 0.5f;
        public const float SlashMult = 1.5f;
        public const float PhantomMult = 0.6f;
        public const int Phantoms = 8;
        public const float PhantomSpeed = 22f;
        private const int TrailLength = 10;

        private bool Returning => Projectile.ai[0] >= 1f;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 2;
        }

        public override void SetDefaults() {
            Projectile.width = 40;
            Projectile.height = 40;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 20;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = 600;
        }

        public override void AI() {
            Player owner = Main.player[Projectile.owner];
            if (!owner.active || owner.dead) {
                Projectile.Kill();
                return;
            }
            Projectile.rotation += SpinSpeed * Math.Sign(Projectile.velocity.X == 0f ? 1f : Projectile.velocity.X);
            if (!Returning) {
                Projectile.localAI[0] += Projectile.velocity.Length();
                if (Projectile.localAI[0] >= Range && Projectile.owner == Main.myPlayer) {
                    Projectile.ai[0] = 1f;
                    Projectile.netUpdate = true;
                }
            }
            else {
                Vector2 toOwner = owner.Center - Projectile.Center;
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, toOwner.SafeNormalize(Vector2.UnitY) * ReturnSpeed, ReturnLerp);
                if (toOwner.Length() < CatchDistance && Projectile.owner == Main.myPlayer) {
                    Projectile.Kill();
                    return;
                }
            }
            Lighting.AddLight(Projectile.Center, 0.5f, 0.25f, 0.8f);
            if (!Main.dedServ && Main.rand.NextBool(2)) {
                Dust d = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(18f, 18f), DustID.PurpleTorch, -Projectile.velocity * 0.1f, 0, default, 1.2f);
                d.noGravity = true;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            if (Projectile.owner != Main.myPlayer) {
                return;
            }
            if (Projectile.ai[1] == 0f) {
                Projectile.ai[1] = 1f;
                Projectile.netUpdate = true;
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), target.Center, Vector2.Zero, ModContent.ProjectileType<GelstarSlash>(),
                    (int)(Projectile.damage * SlashMult), Projectile.knockBack, Projectile.owner, Main.rand.NextFloat(-1f, 1f));
            }
            float start = Main.rand.NextFloat(MathHelper.TwoPi);
            for (int i = 0; i < Phantoms; i++) {
                Vector2 dir = (start + MathHelper.TwoPi * i / Phantoms).ToRotationVector2();
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), target.Center, dir * PhantomSpeed, ModContent.ProjectileType<GelstarPhantom>(),
                    (int)(Projectile.damage * PhantomMult), Projectile.knockBack * 0.4f, Projectile.owner, target.whoAmI);
            }
            SoundEngine.PlaySound(SoundID.Item71 with { Volume = 0.6f, Pitch = 0.4f, MaxInstances = 3 }, target.Center);
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Vector2 origin = tex.Size() / 2f;
            Vector2 half = Projectile.Size / 2f;
            GodDraw.BeginAdditive();
            //残影
            for (int i = Projectile.oldPos.Length - 1; i >= 1; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = 1f - i / (float)Projectile.oldPos.Length;
                Main.spriteBatch.Draw(tex, Projectile.oldPos[i] + half - Main.screenPosition, null, GodDraw.Add(GelstarColors.Violet, 0.55f * t), Projectile.oldRot[i], origin,
                    Projectile.scale * (0.75f + 0.25f * t), SpriteEffects.None, 0f);
            }
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(GelstarColors.Violet, 0.5f), 0f, 0.5f);
            GodDraw.End();
            Main.spriteBatch.Draw(tex, Projectile.Center - Main.screenPosition, null, Color.White, Projectile.rotation, origin, Projectile.scale, SpriteEffects.None, 0f);
            GodDraw.BeginAdditive();
            Main.spriteBatch.Draw(tex, Projectile.Center - Main.screenPosition, null, GodDraw.Add(GelstarColors.Pale, 0.35f), Projectile.rotation, origin, Projectile.scale * 1.05f,
                SpriteEffects.None, 0f);
            GodDraw.End();
            return false;
        }
    }

    /// <summary>黑色斜斩(150%,前6帧判定,16帧淡出,ai[0]倾角随机-1..1)</summary>
    public class GelstarSlash : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Assets/Extra/Glow";

        public const float Length = 300f;
        public const float HitWidth = 36f;
        public const int Life = 16;
        public const int OpenFrames = 4;
        public const int DamageFrames = 6;
        private const float AngleMin = 0.52f; //斩线夹角30-60度(弧度)
        private const float AngleSpan = 0.52f;
        private const int Points = 24;

        private static readonly List<Vector2> points = new(Points);

        private float Age => Projectile.localAI[0];

        public override void SetDefaults() {
            Projectile.width = 32;
            Projectile.height = 32;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = Life;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            if (Age == 0f) {
                float k = Projectile.ai[0];
                float angle = AngleMin + AngleSpan * Math.Abs(k);
                Projectile.rotation = k >= 0f ? angle : MathHelper.Pi - angle;
                if (!Main.dedServ) {
                    SoundEngine.PlaySound(SoundID.Item71 with { Pitch = -0.4f, MaxInstances = 3 }, Projectile.Center);
                }
            }
            Projectile.localAI[0]++;
            Lighting.AddLight(Projectile.Center, 0.6f, 0.3f, 0.9f);
        }

        public override bool? CanDamage() => Age <= DamageFrames ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            Vector2 half = Projectile.rotation.ToRotationVector2() * (Length * 0.5f);
            float point = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center - half, Projectile.Center + half, HitWidth, ref point);
        }

        public override bool PreDraw(ref Color lightColor) {
            float open = GodDraw.EaseOut(Age / OpenFrames);
            float fade = 1f - GodDraw.Span(Age, OpenFrames, Life);
            if (fade <= 0.01f) {
                return false;
            }
            Vector2 dir = Projectile.rotation.ToRotationVector2();
            Vector2 normal = dir.RotatedBy(MathHelper.PiOver2);
            Vector2 from = Projectile.Center - dir * (Length * 0.5f);
            points.Clear();
            for (int i = 0; i < Points; i++) {
                points.Add(from + dir * (Length * open * i / (Points - 1)));
            }
            float Tip(float t) => MathF.Sin(t * MathHelper.Pi);
            GodDraw.BeginAdditive();
            GodDraw.Strip(GodDraw.SoftLine, points, t => 30f * Tip(t) * fade, t => GodDraw.Add(GelstarColors.Violet, 0.8f * fade));
            GodDraw.BeginStraightAlpha();
            GodDraw.Strip(GodDraw.SoftLine, points, t => 12f * Tip(t) * (0.6f + 0.4f * fade), t => GodDraw.Straight(GelstarColors.Ink, 0.95f * fade));
            GodDraw.BeginAdditive();
            for (int side = -1; side <= 1; side += 2) {
                Vector2 offset = normal * (7f * side * fade);
                GodDraw.Line(from + offset, from + offset + dir * (Length * open), 1.4f, GodDraw.Add(side > 0 ? GelstarColors.Gold : GelstarColors.Pale, fade), 0.15f);
            }
            GodDraw.End();
            return false;
        }
    }

    /// <summary>命中迸出的幻影刀刃(60%,不打ai[0]号触发目标,20帧减速淡出)</summary>
    public class GelstarPhantom : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Content/Items/VoidSlime/GelstarBlade";

        public const int Life = 20;
        public const float Drag = 0.9f;
        private const int TrailLength = 6;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 2;
        }

        public override void SetDefaults() {
            Projectile.width = 30;
            Projectile.height = 30;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = Life;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.scale = 0.8f;
        }

        public override bool? CanHitNPC(NPC target) => target.whoAmI == (int)Projectile.ai[0] ? false : null;

        public override void AI() {
            Projectile.velocity *= Drag;
            Projectile.rotation += 0.6f;
            Projectile.Opacity = Projectile.timeLeft / (float)Life;
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Vector2 origin = tex.Size() / 2f;
            Vector2 half = Projectile.Size / 2f;
            float a = Projectile.Opacity;
            GodDraw.BeginAdditive();
            for (int i = Projectile.oldPos.Length - 1; i >= 1; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = 1f - i / (float)Projectile.oldPos.Length;
                Main.spriteBatch.Draw(tex, Projectile.oldPos[i] + half - Main.screenPosition, null, GodDraw.Add(GelstarColors.Violet, 0.5f * t * a), Projectile.oldRot[i], origin,
                    Projectile.scale, SpriteEffects.None, 0f);
            }
            Main.spriteBatch.Draw(tex, Projectile.Center - Main.screenPosition, null, GodDraw.Add(GelstarColors.Pale, 0.9f * a), Projectile.rotation, origin, Projectile.scale,
                SpriteEffects.None, 0f);
            GodDraw.End();
            return false;
        }
    }
}
