using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Fx;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Sage
{
    /// <summary>
    /// 尾杀的 Boss 简影:原版 Boss 贴图画成纯黑剪影,从雾里斜穿可见区
    /// ai[0] 种类(0 魔眼一阶段、1 骷髅王头、2 机械骷髅王头、3 魔焰眼二阶段、4 血肉墙嘴),ai[1] 航向角,ai[2] 航程;localAI[0] 存活帧
    /// 出发前原地不动 ShadowWarn 帧:雾墙上撕开暗痕,圈内亮出浅色预警线;之后匀速直飞,身后拖真 alpha 的黑墨雾,穿雾时给雾浪
    /// 影子画在世界里,屏幕后处理的雾天然盖在上面;伤害取接触的 75%,不施加灵魂紊乱;绘制由 SageKitRenderer 集中做
    /// </summary>
    public class SageShadow : ModProjectile, ISageProjectile
    {
        public override string Texture => "Terraria/Images/NPC_4";

        private enum Facing
        {
            /// <summary>贴图朝下,转到航向</summary>
            Down,
            /// <summary>正脸,一路自转</summary>
            Spin,
            /// <summary>贴图朝左,往右飞时水平翻面</summary>
            Left,
        }

        /// <summary>一种简影的取材:原版 NPC 号、贴图总帧数、轮播的帧、每帧停留、身体中心(帧内像素)、判定半径、朝向方式</summary>
        private sealed class ShadowLook
        {
            public int Npc;
            public int FrameCount;
            public int[] Frames;
            public int FrameTicks;
            public Vector2 Body;
            public float HitRadius;
            public Facing Face;
        }

        //身体中心与半径按原版贴图实测:去掉细触手后的实心部分的形心,判定取等效半径的八成左右
        private static readonly ShadowLook[] ShadowLooks = {
            new() { Npc = NPCID.EyeofCthulhu, FrameCount = 6, Frames = new[] { 0, 1, 2 }, FrameTicks = 7, Body = new Vector2(55f, 107f), HitRadius = 46f, Face = Facing.Down },
            new() { Npc = NPCID.SkeletronHead, FrameCount = 1, Frames = new[] { 0 }, FrameTicks = 1, Body = new Vector2(40f, 48f), HitRadius = 36f, Face = Facing.Spin },
            new() { Npc = NPCID.SkeletronPrime, FrameCount = 6, Frames = new[] { 2, 5 }, FrameTicks = 8, Body = new Vector2(70f, 77f), HitRadius = 40f, Face = Facing.Spin },
            new() { Npc = NPCID.Spazmatism, FrameCount = 6, Frames = new[] { 3, 4, 5 }, FrameTicks = 6, Body = new Vector2(55f, 113f), HitRadius = 42f, Face = Facing.Down },
            new() { Npc = NPCID.WallofFlesh, FrameCount = 2, Frames = new[] { 0, 1 }, FrameTicks = 10, Body = new Vector2(60f, 49f), HitRadius = 40f, Face = Facing.Left },
        };

        /// <summary>骷髅头每帧自转的弧度</summary>
        private const float SpinSpeed = 0.3f;
        /// <summary>暗痕 12 帧内从出发点撕到全长,半宽 12</summary>
        private const int TearOpenFrames = 12;
        private const float TearWidth = 12f;
        private const int TearLinger = 12;
        /// <summary>起飞后 6 帧雾浪升满,最后 10 帧散去</summary>
        private const int WakeRise = 6;
        private const int WakeFade = 10;
        /// <summary>身后残影的份数与间隔帧</summary>
        private const int AfterImages = 4;
        private const float AfterImageStep = 0.9f;
        /// <summary>剪影背后一团被雾散射的冷光,外加一圈很淡的轮廓光:深夜里纯黑的剪影也托得出形状,又不读成描边贴纸</summary>
        private static readonly Color RimColor = new(196, 208, 236);
        private const float RimAlpha = 0.2f;
        private const float HaloIntensity = 0.2f;
        /// <summary>冷光团的直径是判定半径的这么多倍</summary>
        private const float HaloSpan = 5.2f;
        private static readonly Color InkColor = new(12, 9, 22);

        private ShadowLook Kind => ShadowLooks[Math.Clamp((int)Projectile.ai[0], 0, ShadowLooks.Length - 1)];
        private Vector2 Dir => Projectile.ai[1].ToRotationVector2();
        private float Path => Projectile.ai[2] > 0f ? Projectile.ai[2] : SageDirector.ShadowPath;
        private int FlyFrames => (int)MathF.Ceiling(Path / SageDirector.ShadowSpeed);
        private float Age => Projectile.localAI[0];
        private bool Flying => Age >= SageDirector.ShadowWarn;
        /// <summary>起飞后已飞的距离,雾浪通道的长度取它</summary>
        private float Traveled => Math.Max(0f, Age - SageDirector.ShadowWarn) * SageDirector.ShadowSpeed;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 2400;
        }

        public override void SetDefaults() {
            Projectile.width = 72;
            Projectile.height = 72;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.aiStyle = -1;
            Projectile.timeLeft = 600;
            CooldownSlot = ImmunityCooldownID.Bosses;
        }

        public override void AI() {
            //timeLeft 不过线,首帧各端自己定
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = SageDirector.ShadowWarn + FlyFrames;
            }
            Projectile.localAI[0]++;
            Vector2 dir = Dir;

            if (!Flying) {
                Projectile.velocity = Vector2.Zero;
                float open = GodDraw.EaseOut(Age / TearOpenFrames);
                float strength = GodDraw.Span(Age, 0f, 6f) * (0.6f + 0.4f * Age / SageDirector.ShadowWarn);
                SageFogFx.ReportTear(Projectile.Center, dir, Path * open, TearWidth, strength);
                return;
            }

            if (Age == SageDirector.ShadowWarn && !Main.dedServ) {
                SoundEngine.PlaySound(SoundID.DD2_WyvernDiveDown with { Volume = 0.5f, Pitch = -0.35f, MaxInstances = 3 }, Projectile.Center);
            }
            //起飞后暗痕再留 TearLinger 帧慢慢合上,交给雾浪接手,不当场消失
            float linger = 1f - GodDraw.Span(Age, SageDirector.ShadowWarn, SageDirector.ShadowWarn + TearLinger);
            if (linger > 0f) {
                SageFogFx.ReportTear(Projectile.Center - dir * Traveled, dir, Path, TearWidth * (0.5f + 0.5f * linger), linger);
            }
            Projectile.velocity = dir * SageDirector.ShadowSpeed;
            UpdateRotation(dir);

            float rise = GodDraw.Span(Age, SageDirector.ShadowWarn, SageDirector.ShadowWarn + WakeRise);
            float fade = GodDraw.Span(Projectile.timeLeft, 0f, WakeFade);
            SageFogFx.ReportWake(Projectile.Center, dir, Traveled, rise * fade);
            if (!Main.dedServ) {
                EmitInk(dir, rise * fade);
            }
        }

        private void UpdateRotation(Vector2 dir) {
            switch (Kind.Face) {
                case Facing.Down:
                    Projectile.rotation = dir.ToRotation() - MathHelper.PiOver2;
                    break;
                case Facing.Spin:
                    Projectile.rotation += SpinSpeed * (dir.X >= 0f ? 1f : -1f);
                    break;
                case Facing.Left:
                    Projectile.rotation = dir.X >= 0f ? dir.ToRotation() : dir.ToRotation() - MathHelper.Pi;
                    break;
            }
        }

        /// <summary>身后的黑墨雾:真 alpha 的重烟,翻滚着向后散开,再撒几粒暗紫尘</summary>
        private void EmitInk(Vector2 dir, float k) {
            if (k <= 0.05f) {
                return;
            }
            float r = Kind.HitRadius;
            for (int i = 0; i < 2; i++) {
                Vector2 pos = Projectile.Center - dir * Main.rand.NextFloat(r * 0.4f, r * 1.4f) + Main.rand.NextVector2Circular(r * 0.55f, r * 0.55f);
                Vector2 vel = -dir * Main.rand.NextFloat(1.5f, 4f) + Main.rand.NextVector2Circular(1.2f, 1.2f);
                PRTLoader.NewParticle<PRT_HeavySmokeCal>(pos, vel, InkColor, Main.rand.NextFloat(0.75f, 1.25f))
                    .Configure(0.78f * k, Main.rand.Next(34, 52), Main.rand.NextFloat(-0.04f, 0.04f));
            }
            if (Main.rand.NextBool(2)) {
                Dust d = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(r, r), DustID.Shadowflame, -dir * Main.rand.NextFloat(1f, 3f), 120, default,
                    Main.rand.NextFloat(0.9f, 1.4f));
                d.noGravity = true;
            }
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            if (!Flying) {
                return false;
            }
            float x = MathHelper.Clamp(Projectile.Center.X, targetHitbox.Left, targetHitbox.Right);
            float y = MathHelper.Clamp(Projectile.Center.Y, targetHitbox.Top, targetHitbox.Bottom);
            float r = Kind.HitRadius;
            return Vector2.DistanceSquared(Projectile.Center, new Vector2(x, y)) <= r * r;
        }

        public override bool PreDraw(ref Color lightColor) => false;

        /// <summary>预警线,批次须是 GodDraw.BeginAdditive;只在出发前画,圈外那段由雾上的暗痕接手</summary>
        internal void DrawWarning() {
            if (Flying) {
                return;
            }
            float p = Age / SageDirector.ShadowWarn;
            float open = GodDraw.EaseOut(Age / TearOpenFrames);
            float appear = GodDraw.Span(Age, 0f, 6f);
            float flicker = p > 0.75f ? 0.65f + 0.35f * MathF.Sin(Age * 1.7f) : 1f;
            Vector2 from = Projectile.Center;
            Vector2 to = from + Dir * (Path * open);
            GodDraw.Line(from, to, 9f + 6f * p, GodDraw.Add(SageVfx.MoonSilver, 0.08f * appear), 0.05f);
            GodDraw.Line(from, to, 1.3f + 1.7f * p, GodDraw.Add(RimColor, (0.25f + 0.5f * p) * flicker * appear), 0.05f);
        }

        /// <summary>剪影背后的冷光团,批次须是 GodDraw.BeginAdditive;本体随后压在它上面,只剩边缘一圈透出来</summary>
        internal void DrawHalo() {
            if (!Flying) {
                return;
            }
            float flight = Age - SageDirector.ShadowWarn;
            float appear = GodDraw.Span(flight, 0f, 4f) * GodDraw.Span(Projectile.timeLeft, 0f, 6f);
            Texture2D glow = GodDraw.Glow;
            float scale = Kind.HitRadius * HaloSpan / glow.Width;
            GodDraw.Centered(glow, Projectile.Center, GodDraw.Add(SageVfx.MoonSilver, HaloIntensity * appear), 0f, scale);
        }

        /// <summary>剪影本体,批次须是默认的 AlphaBlend:先画几份渐淡的残影,再画冷色轮廓,最后压纯黑</summary>
        internal void DrawBody() {
            if (!Flying) {
                return;
            }
            ShadowLook look = Kind;
            Main.instance.LoadNPC(look.Npc);
            Texture2D tex = TextureAssets.Npc[look.Npc].Value;
            int frameHeight = tex.Height / look.FrameCount;
            int flight = (int)(Age - SageDirector.ShadowWarn);
            int frame = look.Frames[flight / look.FrameTicks % look.Frames.Length];
            Rectangle source = new Rectangle(0, frame * frameHeight, tex.Width, frameHeight);
            Vector2 dir = Dir;
            bool flip = look.Face == Facing.Left && dir.X >= 0f;
            SpriteEffects fx = flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            Vector2 origin = flip ? new Vector2(source.Width - look.Body.X, look.Body.Y) : look.Body;
            float appear = GodDraw.Span(flight, 0f, 4f) * GodDraw.Span(Projectile.timeLeft, 0f, 6f);
            Vector2 pos = Projectile.Center - Main.screenPosition;

            for (int i = AfterImages; i >= 1; i--) {
                float t = 1f - i / (float)(AfterImages + 1);
                Vector2 at = pos - dir * (SageDirector.ShadowSpeed * AfterImageStep * i);
                Main.spriteBatch.Draw(tex, at, source, Color.Black * (0.4f * t * appear), Projectile.rotation, origin, 1f, fx, 0f);
            }
            Color rim = RimColor * (RimAlpha * appear);
            for (int k = 0; k < 8; k++) {
                Vector2 offset = (k * MathHelper.PiOver4).ToRotationVector2() * 2f;
                Main.spriteBatch.Draw(tex, pos + offset, source, rim, Projectile.rotation, origin, 1f, fx, 0f);
            }
            Main.spriteBatch.Draw(tex, pos, source, Color.Black * appear, Projectile.rotation, origin, 1f, fx, 0f);
        }
    }
}
