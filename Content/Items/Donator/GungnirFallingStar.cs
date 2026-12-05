using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault;
using InnoVault.PRT;
using InnoVault.Vectors;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Donator
{
    /// <summary>
    /// 冈格尼尔投矛唤落的星,彗体是狂星之怒射弹换色(左列橙、右列青),星芯单独一张随位移旋转
    /// ai[0] = 目标 NPC 序号 + 1,ai[1] = 色系 0 橙 1 青;越过目标所在高度后才与物块碰撞,同原版狂星之怒
    /// </summary>
    public class GungnirFallingStar : ModProjectile
    {
        [VaultLoaden("CalamityEntropy/Content/Items/Donator/GungnirFallingStarCore")]
        private static Asset<Texture2D> coreTex;
        [VaultLoaden("CalamityEntropy/Assets/Extra/Streak1w")]
        private static Asset<Texture2D> tailTex;
        [VaultLoaden("CalamityEntropy/Assets/Extra/Glow")]
        private static Asset<Texture2D> glowTex;

        #region 调参旋钮
        public const int StarsPerHit = 8;
        public const int DamageDivisor = 6;             //每颗取投矛伤害的 1/6
        public const float SpawnHeight = 900f;          //像素,落点正上方
        public const float SpawnSpread = 600f;          //生成圆半径,像素
        public const float LaunchSpeed = 21f;           //像素每更新,每帧 42
        public const int ExtraUpdates = 1;
        public const int Life = 160;                    //更新
        public const float TurnRate = 0.035f;           //弧度每更新
        public const int FadeInUpdates = 8;
        public const int FrameWidth = 34;
        public const int FrameHeight = 90;
        public const int CoreSize = 18;
        public const int CoreHeight = 16;
        public static readonly Vector2 BodyOrigin = new(17f, 70f);   //彗头圆心,原版 503 同值
        public const float CoreSpin = 0.01f;            //星芯每像素位移转的弧度,原版同式
        public const int TailPoints = 18;
        public const float TailMinStep = 6f;            //像素
        public const float TailWidth = 26f;             //全宽,像素
        public const float TailCoreScale = 0.35f;
        public const float HeadGlowRadius = 30f;        //像素
        public const int DustInterval = 3;              //更新
        public const float BurstScale = 1.7f;
        public const int BurstLife = 14;                //帧
        public const float BurstBloom = 2.4f;
        public const int SplashCount = 10;
        public const float SplashMinSpeed = 7f;         //像素每帧
        public const float SplashMaxSpeed = 15f;
        public static readonly Vector2 SplashSquash = new(0.35f, 1.8f);
        public static readonly Color[] TailColors = [new(255, 150, 48), new(52, 186, 255)];
        public static readonly Color[] CoreColors = [new(255, 236, 190), new(214, 248, 255)];
        #endregion

        private readonly TrailHistory tail = new(TailPoints);
        private StrokeStyle tailStyle;
        private StrokeStyle tailCoreStyle;
        private float spin;
        private float floorY;
        private int age;

        private int Variant => (int)Projectile.ai[1] & 1;
        private Color TailColor => TailColors[Variant];
        private NPC Target {
            get {
                int i = (int)Projectile.ai[0] - 1;
                return i >= 0 && i < Main.maxNPCs && Main.npc[i].active ? Main.npc[i] : null;
            }
        }

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 960;
        }

        public override void SetDefaults() {
            Projectile.width = Projectile.height = 24;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = 1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.extraUpdates = ExtraUpdates;
            Projectile.timeLeft = Life;
        }

        public override void AI() {
            if (age++ == 0)
                floorY = Target?.Center.Y ?? Projectile.Center.Y + SpawnHeight;
            if (Target is NPC npc) {
                floorY = npc.Center.Y;
                float turned = Projectile.velocity.ToRotation().AngleTowards((npc.Center - Projectile.Center).ToRotation(), TurnRate);
                Projectile.velocity = turned.ToRotationVector2() * Projectile.velocity.Length();
            }
            if (!Projectile.tileCollide && Projectile.Center.Y > floorY)
                Projectile.tileCollide = true;
            Projectile.rotation = Projectile.velocity.ToRotation() - MathHelper.PiOver2;
            spin += Projectile.velocity.Length() * CoreSpin * (Projectile.velocity.X >= 0f ? 1f : -1f);
            Projectile.Opacity = Math.Min(age / (float)FadeInUpdates, 1f);
            Lighting.AddLight(Projectile.Center, TailColor.ToVector3() * 0.6f * Projectile.Opacity);
            if (Main.dedServ)
                return;
            tail.PushIfMoved(Projectile.Center, TailMinStep);
            if (age % DustInterval == 0)
                ShedStardust();
        }

        private void ShedStardust() {
            Vector2 back = -Projectile.velocity.SafeNormalize(Vector2.UnitY);
            Vector2 pos = Projectile.Center + back * Main.rand.NextFloat(8f, 26f) + Main.rand.NextVector2Circular(7f, 7f);
            PRTLoader.NewParticle<PRT_SparkleCal>(pos, Projectile.velocity * 0.08f + Main.rand.NextVector2Circular(0.6f, 0.6f), Color.White, Main.rand.NextFloat(0.16f, 0.28f) * Projectile.Opacity)
                .Configure(TailColor, Main.rand.Next(18, 28), Main.rand.NextFloat(-0.08f, 0.08f), 1.4f);
        }

        public override void OnKill(int timeLeft) {
            if (Main.dedServ)
                return;
            Vector2 c = Projectile.Center;
            Color edge = TailColor;
            if (timeLeft <= 0) {
                PRTLoader.NewParticle<PRT_SparkleCal>(c, Vector2.Zero, Color.White, BurstScale * 0.4f).Configure(edge, BurstLife, 0f, 1.4f);
                return;
            }
            SoundEngine.PlaySound(SoundID.Item10 with { Volume = 0.55f, PitchVariance = 0.25f, MaxInstances = 3 }, c);
            //十字星爆 + 柔光,再往回溅一圈细电火花
            PRTLoader.NewParticle<PRT_SparkleCal>(c, Vector2.Zero, Color.White, BurstScale).Configure(edge, BurstLife, 0f, BurstBloom);
            PRTLoader.NewParticle<PRT_BloomCal>(c, Vector2.Zero, edge, 0.1f).Configure(0.75f, BurstLife);
            Vector2 back = -Projectile.velocity.SafeNormalize(Vector2.UnitY);
            for (int i = 0; i < SplashCount; i++) {
                Vector2 dir = i % 3 == 0 ? Main.rand.NextVector2Unit() : back.RotatedByRandom(1.3f);
                PRTLoader.NewParticle<PRT_GlowSparkCal>(c, dir * Main.rand.NextFloat(SplashMinSpeed, SplashMaxSpeed), i % 3 == 0 ? Color.White : edge, Main.rand.NextFloat(0.03f, 0.05f))
                    .Configure(false, Main.rand.Next(8, 13), SplashSquash, true);
            }
            for (int i = 0; i < 4; i++) {
                PRTLoader.NewParticle<PRT_SparkleCal>(c, Main.rand.NextVector2CircularEdge(3f, 3f), Color.White, Main.rand.NextFloat(0.3f, 0.45f))
                    .Configure(edge, Main.rand.Next(20, 30), Main.rand.NextFloat(-0.1f, 0.1f), 1.5f);
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            float o = Projectile.Opacity;
            DrawTail(o);
            SpriteBatch sb = Main.spriteBatch;
            Vector2 pos = Projectile.Center - Main.screenPosition;
            Texture2D glow = glowTex?.Value;
            if (glow != null) {
                float gs = HeadGlowRadius * 2f / glow.Width;
                sb.Draw(glow, pos, null, (TailColor with { A = 0 }) * (0.85f * o), 0f, glow.Size() / 2f, gs, SpriteEffects.None, 0f);
            }
            Texture2D body = TextureAssets.Projectile[Type].Value;
            sb.Draw(body, pos, new Rectangle(Variant * FrameWidth, 0, FrameWidth, FrameHeight), Color.White * o, Projectile.rotation, BodyOrigin, Projectile.scale, SpriteEffects.None, 0f);
            Texture2D core = coreTex?.Value;
            if (core != null) {
                sb.Draw(core, pos, new Rectangle(Variant * CoreSize, 0, CoreSize, CoreHeight), Color.White * o, spin, new Vector2(CoreSize, CoreHeight) / 2f, Projectile.scale, SpriteEffects.None, 0f);
            }
            return false;
        }

        //长尾先画,随后排进 Deferred 批次的彗体在批次结束时盖在它上面
        private void DrawTail(float opacity) {
            Texture2D streak = tailTex?.Value;
            ReadOnlySpan<Vector2> points = tail.AsSpan();
            if (streak == null || points.Length < 2)
                return;
            tailStyle ??= new StrokeStyle {
                Parameterization = StrokeParameterization.PointIndex,
                WidthFunction = t => TailWidth * MathF.Pow(t, 0.8f) * Projectile.Opacity,
                ColorFunction = (t, _) => TailColor with { A = (byte)(255 * Math.Clamp(MathF.Pow(t, 1.6f) * 0.85f * Projectile.Opacity, 0f, 1f)) },
                UvMode = StrokeUvMode.Stretch,
                Join = LineJoin.Round,
                EndCap = LineCap.Round,
            };
            if (tailCoreStyle == null) {
                tailCoreStyle = tailStyle.Clone();
                tailCoreStyle.WidthScale = TailCoreScale;
                tailCoreStyle.ColorFunction = (t, _) => CoreColors[Variant] with { A = (byte)(255 * Math.Clamp(MathF.Pow(t, 2.2f) * Projectile.Opacity, 0f, 1f)) };
            }
            VectorRenderer.DrawStroke(points, tailStyle, new VectorDrawOptions(VectorSpace.World, null, streak) {
                Blend = BlendState.NonPremultiplied,
                Sampler = SamplerState.LinearClamp,
                SpriteBatch = Main.spriteBatch,
            });
            VectorRenderer.DrawStroke(points, tailCoreStyle, new VectorDrawOptions(VectorSpace.World, null, streak) {
                Blend = BlendState.Additive,
                Sampler = SamplerState.LinearClamp,
                SpriteBatch = Main.spriteBatch,
            });
        }
    }
}
