using CalamityEntropy.Content.NPCs.SandseaDragon;
using CalamityEntropy.Content.NPCs.SandseaDragon.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace CalamityEntropy.Content.Projectiles.SandseaDragon
{
    /// <summary>
    /// 雷暴落雷区:ai[0]=模式(ModeSmall/ModeBig),ai[1]=出生沙面 Y,ai[2]=追踪玩家下标;
    /// 大区追踪期服务端每 10 帧及停住时同步,由 SandseaZoneRenderer 集中绘制
    /// </summary>
    public class SandseaStrikeZone : SandseaHostileProjectile
    {
        public const float ModeSmall = 0f;
        public const float ModeBig = 1f;

        public override string Texture => CEUtils.WhiteTexPath;
        public override int DebuffType => BuffID.Electrified;
        public override int DebuffTime => SandseaDirector.LightningElectrifiedFrames;

        /// <summary>预警开始时边线比实际区宽出 60%,随预警收拢到实宽</summary>
        private const float WarnSpread = 0.6f;
        /// <summary>区的填充从沙面往上淡出,高过这一比例就没了</summary>
        private const float FillReach = 0.55f;
        /// <summary>边线画到区高的这一比例</summary>
        private const float EdgeReach = 0.7f;
        /// <summary>预警最后这么多帧闪烁</summary>
        private const int FlickerFrames = 8;
        /// <summary>大区追踪期间的对账间隔</summary>
        private const int SyncInterval = 10;
        private const int RestrikeFrames = 9;  //劈下后电弧每 3 帧重抖持续帧数
        /// <summary>电弧从区顶以上这么高处劈下来</summary>
        private const float BoltOverhead = 160f;
        /// <summary>大区移动时底边重新贴地的范围;只从沙面上方 3 格起往下探,头顶的屋顶与平台不会被当成地面</summary>
        private const float GroundProbeRange = 200f;
        private const float GroundProbeAbove = 48f;
        /// <summary>劈下后整列闪白的帧数</summary>
        private const int FlashFrames = 14;
        private const int MaxBranches = 6;

        private bool Big => Projectile.ai[0] == ModeBig;
        private float SpawnGround => Projectile.ai[1];
        private float Age => Projectile.localAI[0];
        private float Half => (Big ? SandseaDirector.BigZoneWidth : SandseaDirector.ZoneWidth) / 2f;
        private int StrikeAge => Big ? SandseaDirector.BigStrikeAge : SandseaDirector.ZoneWarn;
        private int HitFrames => Big ? SandseaDirector.BigHitFrames : SandseaDirector.ZoneHitFrames;
        private int Life => StrikeAge + HitFrames + SandseaDirector.ZoneAfterglow;
        private Color GlowColor => Big ? SandseaVfx.ThunderGold : SandseaVfx.StormBlue;
        private Color CoreColor => Big ? new Color(255, 246, 214) : new Color(214, 236, 255);
        /// <summary>区的填充色走真 alpha,亮沙地上也读得出;大区偏暗金,小区偏深蓝</summary>
        private Color FillColor => Big ? new Color(110, 70, 18) : SandseaVfx.StormDeep;

        /// <summary>当前帧的沙面,本地按横坐标重新探测</summary>
        private float ground;
        private readonly List<Vector2> trunk = new();
        private readonly List<Vector2>[] branches = { new(), new(), new(), new(), new(), new() };
        private int branchCount;
        private int boltBuilds;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = (int)SandseaDirector.ZoneHeight + 400;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 16;
            Projectile.height = 16;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = Life;
                ground = SpawnGround;
                if (Big) {
                    SandseaVfx.Sound(SoundID.DD2_LightningAuraZap with { Volume = 0.8f, Pitch = -0.5f, MaxInstances = 2 }, Projectile.Center);
                }
            }
            Projectile.localAI[0]++;
            Projectile.velocity = Vector2.Zero;
            if (Big && Age <= SandseaDirector.BigTrack) {
                Track();
                ground = ProbeGround(Projectile.Center.X);
            }
            Projectile.Center = new Vector2(Projectile.Center.X, ground - SandseaDirector.ZoneHeight / 2f);

            if (Main.dedServ) {
                return;
            }
            if (Age == StrikeAge) {
                Strike();
            }
            else if (Age > StrikeAge && Age <= StrikeAge + RestrikeFrames && (int)(Age - StrikeAge) % 3 == 0) {
                BuildBolt();
            }
            if (Age >= StrikeAge) {
                float light = 1f - SandseaDirector.Progress((int)Age, StrikeAge, SandseaDirector.ZoneAfterglow);
                Vector3 c = GlowColor.ToVector3() * (1.4f * light);
                for (float y = 0f; y < SandseaDirector.ZoneHeight; y += 240f) {
                    Lighting.AddLight(new Vector2(Projectile.Center.X, ground - y), c);
                }
            }
        }

        /// <summary>追玩家的预判点,最后 BigTrackFade 帧追踪力线性降到 0,停住</summary>
        private void Track() {
            int index = (int)Projectile.ai[2];
            if (index < 0 || index >= Main.maxPlayers) {
                return;
            }
            Player target = Main.player[index];
            if (!target.active || target.dead) {
                return;
            }
            float desired = target.Center.X + target.velocity.X * SandseaDirector.BigLeadFrames;
            float follow = 1f - SandseaDirector.Progress((int)Age, SandseaDirector.BigTrack - SandseaDirector.BigTrackFade, SandseaDirector.BigTrackFade);
            float dx = MathHelper.Clamp(desired - Projectile.Center.X, -SandseaDirector.BigMaxSpeed, SandseaDirector.BigMaxSpeed) * follow;
            Projectile.Center += new Vector2(dx, 0f);
            if (Main.netMode == NetmodeID.Server && ((int)Age % SyncInterval == 0 || Age == SandseaDirector.BigTrack)) {
                Projectile.netUpdate = true;
            }
        }

        private float ProbeGround(float x) {
            float g = SandseaTerrain.Surface(x, SpawnGround - GroundProbeAbove, true);
            return MathHelper.Clamp(g, SpawnGround - GroundProbeRange, SpawnGround + GroundProbeRange);
        }

        /// <summary>劈下:电弧、落点溅射、音效与震屏,纯本地</summary>
        private void Strike() {
            BuildBolt();
            Vector2 foot = new Vector2(Projectile.Center.X, ground);
            if (Big) {
                SandseaVfx.Cue("ThunderStrike", foot, 1f, 0.8f, 3);
                SandseaVfx.Sound(SoundID.Item89 with { Volume = 0.7f, Pitch = -0.3f, MaxInstances = 2 }, foot);
                SandseaVfx.Shake(foot, SandseaDirector.BigShake, 2400f);
            }
            else {
                SandseaVfx.Cue("ThunderStrike", foot, 0.5f, Main.rand.NextFloat(0.95f, 1.15f), 4);
                SandseaVfx.Shake(foot, 1.6f, 1400f);
            }
            SandseaVfx.SandBurst(foot, Big ? 1.4f : 0.6f, new Vector2(0f, -2f));
            int sparks = Big ? 22 : 9;
            for (int i = 0; i < sparks; i++) {
                Vector2 v = new Vector2(Main.rand.NextFloat(-1f, 1f), -Main.rand.NextFloat(0.3f, 1f)) * Main.rand.NextFloat(5f, Big ? 16f : 11f);
                Color c = Main.rand.NextBool(3) ? SandseaVfx.ThunderGold : GlowColor;
                PRTLoader.NewParticle<PRT_SparkCal>(foot + new Vector2(Main.rand.NextFloat(-Half, Half), -4f), v, Color.Lerp(c, Color.White, Main.rand.NextFloat(0.4f)),
                    Main.rand.NextFloat(0.6f, 1.1f)).Configure(true, Main.rand.Next(22, 36));
            }
        }

        private void BuildBolt() {
            UnifiedRandom rand = new UnifiedRandom(Projectile.identity * 131 + boltBuilds * 7919);
            boltBuilds++;
            float x = Projectile.Center.X;
            Vector2 top = new Vector2(x + rand.NextFloat(-0.5f, 0.5f) * Half, ground - SandseaDirector.ZoneHeight - BoltOverhead);
            Vector2 bottom = new Vector2(x + rand.NextFloat(-0.3f, 0.3f) * Half, ground);
            int segments = Big ? 26 : 20;
            SandseaVfx.BuildArc(trunk, top, bottom, segments, Half * (Big ? 0.5f : 0.6f), rand);
            branchCount = Big ? MaxBranches : 3;
            for (int b = 0; b < branchCount; b++) {
                Vector2 start = trunk[rand.Next(3, segments - 3)];
                float side = rand.NextBool() ? 1f : -1f;
                Vector2 end = start + new Vector2(side * rand.NextFloat(0.6f, 1.6f) * Half, rand.NextFloat(70f, 200f) * (Big ? 1.4f : 1f));
                SandseaVfx.BuildArc(branches[b], start, end, 6, 16f, rand);
            }
        }

        public override bool? CanDamage() => Age >= StrikeAge && Age < StrikeAge + HitFrames ? null : false;

        //判定贯穿整个竞技场高度,不受物块阻挡
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            float x = Projectile.Center.X;
            float top = Math.Min(ground, SpawnGround) - SandseaDirector.ZoneReachUp;
            float bottom = Math.Max(ground, SpawnGround) + SandseaDirector.ZoneReachDown;
            return targetHitbox.Right > x - Half && targetHitbox.Left < x + Half
                && targetHitbox.Bottom > top && targetHitbox.Top < bottom;
        }

        public override bool PreDraw(ref Color lightColor) => false;

        #region 集中绘制
        /// <summary>预警段的进度、收拢后的半宽与闪烁</summary>
        private void WarnShape(out float p, out float half, out float flicker) {
            p = MathHelper.Clamp(Age / StrikeAge, 0f, 1f);
            half = Half * (1f + WarnSpread * (1f - GodDraw.EaseOut(p)));
            flicker = Age > StrikeAge - FlickerFrames ? 0.55f + 0.45f * MathF.Sin(Age * 2.1f) : 1f;
            if (Big && Age > SandseaDirector.BigTrack) {
                //停住到劈下之间:边线定在实宽,快闪
                half = Half;
                flicker = 0.5f + 0.5f * MathF.Sin(Age * 2.8f);
            }
        }

        /// <summary>真 alpha 层:区的填充、向上爬的进度带、两条边线与沙面上的底边;批次须是 BeginStraightAlpha</summary>
        internal void DrawSolid(Texture2D white) {
            if (Age >= StrikeAge || Age < 1f) {
                return;
            }
            WarnShape(out float p, out float half, out float flicker);
            float fadeIn = GodDraw.Span(Age, 0f, 6f);
            float x = Projectile.Center.X;
            Vector2 bottom = new Vector2(x, ground);
            Vector2 up = new Vector2(0f, -SandseaDirector.ZoneHeight);
            Color edge = SandseaVfx.ThunderGold;
            float a = fadeIn * flicker;

            Vector2[] fill = { bottom, bottom + up * (FillReach * 0.5f), bottom + up * FillReach };
            float fillAlpha = (0.26f + 0.22f * p) * a;
            GodDraw.Strip(white, fill, _ => Half, t => GodDraw.Straight(FillColor, fillAlpha * (1f - t)));

            //进度带:从沙面往上爬,到劈下时爬满填充高度
            float climb = FillReach * GodDraw.EaseOut(p);
            Vector2[] band = { bottom, bottom + up * (climb * 0.5f), bottom + up * climb };
            GodDraw.Strip(white, band, _ => Half * 0.92f, t => GodDraw.Straight(GlowColor, 0.2f * a * (1f - t * 0.7f)));

            for (int side = -1; side <= 1; side += 2) {
                Vector2 from = bottom + new Vector2(side * half, 0f);
                Vector2[] line = { from, from + up * (EdgeReach * 0.5f), from + up * EdgeReach };
                GodDraw.Strip(white, line, _ => Big ? 2.2f : 1.6f, t => GodDraw.Straight(edge, (0.9f - 0.9f * t) * a));
            }
            Vector2[] floor = { bottom - new Vector2(half, 0f), bottom, bottom + new Vector2(half, 0f) };
            GodDraw.Strip(white, floor, _ => Big ? 4f : 3f, _ => GodDraw.Straight(edge, 0.95f * a));
        }

        /// <summary>加法层:预警时中线的电丝与底边辉光,劈下后的整列闪白、电弧与落点余光;批次须是 BeginAdditive</summary>
        internal void DrawLight() {
            float x = Projectile.Center.X;
            Vector2 bottom = new Vector2(x, ground);
            Vector2 up = new Vector2(0f, -SandseaDirector.ZoneHeight);
            Texture2D glow = GodDraw.Glow;
            if (Age < StrikeAge) {
                WarnShape(out float p, out float half, out float flicker);
                float a = GodDraw.Span(Age, 0f, 6f) * flicker;
                GodDraw.Line(bottom, bottom + up * 0.6f, 2f + 3f * p, GodDraw.Add(GlowColor, (0.2f + 0.5f * p) * a), 0.3f);
                GodDraw.Centered(glow, bottom, GodDraw.Add(GlowColor, 0.5f * p * a), 0f, new Vector2(half * 2.8f / glow.Width, 0.16f));
                return;
            }
            float after = SandseaDirector.Progress((int)Age, StrikeAge, SandseaDirector.ZoneAfterglow);
            float flash = 1f - SandseaDirector.Progress((int)Age, StrikeAge, FlashFrames);
            if (flash > 0.01f) {
                Vector2[] column = { bottom, bottom + up * 0.5f, bottom + up };
                Texture2D white = CEUtils.getExtraTex("white");
                GodDraw.Strip(white, column, _ => Half, t => GodDraw.Add(GlowColor, 0.45f * flash * flash * (1f - 0.6f * t)));
                GodDraw.Strip(white, column, _ => Half * 0.45f, t => GodDraw.Add(CoreColor, 0.35f * flash * flash * (1f - 0.5f * t)));
            }
            float bolt = (1f - after) * (1f - after);
            float width = Big ? 15f : 9f;
            SandseaVfx.DrawArc(trunk, GlowColor, CoreColor, width, bolt, 0.8f);
            for (int b = 0; b < branchCount; b++) {
                SandseaVfx.DrawArc(branches[b], GlowColor, CoreColor, width * 0.5f, bolt * 0.85f, 0.25f);
            }
            float splash = 1f - after;
            GodDraw.Centered(glow, bottom, GodDraw.Add(GlowColor, 0.9f * splash), 0f, new Vector2(Half * 4.4f / glow.Width, (Big ? 0.5f : 0.34f) * splash + 0.08f));
            GodDraw.Centered(glow, bottom, GodDraw.Add(CoreColor, 0.8f * splash * splash), 0f, new Vector2(Half * 1.8f / glow.Width, 0.16f));
        }
        #endregion
    }

    /// <summary>物块画完后集中画所有落雷区:先一个真 alpha 批次画区与边,再一个加法批次画光</summary>
    public class SandseaZoneRenderer : ModSystem
    {
        private static readonly List<SandseaStrikeZone> zones = new();

        public override void PostDrawTiles() {
            if (Main.dedServ) {
                return;
            }
            zones.Clear();
            int type = ModContent.ProjectileType<SandseaStrikeZone>();
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.type == type && p.ModProjectile is SandseaStrikeZone zone) {
                    zones.Add(zone);
                }
            }
            if (zones.Count == 0) {
                return;
            }
            Texture2D white = CEUtils.getExtraTex("white");
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
            GodDraw.BeginStraightAlpha();
            foreach (SandseaStrikeZone zone in zones) {
                zone.DrawSolid(white);
            }
            GodDraw.BeginAdditive();
            foreach (SandseaStrikeZone zone in zones) {
                zone.DrawLight();
            }
            Main.spriteBatch.End();
            zones.Clear();
        }
    }
}
