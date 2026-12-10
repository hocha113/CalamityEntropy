using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.Particles.CalamityPorts;
using CalamityEntropy.Content.Projectiles.VoidDestroyer;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Enums;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.AetherRay
{
    /// <summary>以太射线光束,不位移按鼠标重算并撞墙截断,同侧新光束到达即让位</summary>
    //ai[0]发射口(-1上/1下),ai[1]1衔接不展开,localAI[0]更新数
    public class AetherRayBeam : ModProjectile
    {
        public override string Texture => CEUtils.WhiteTexPath;

        #region 调参旋钮
        public static readonly int[] Sides = { -1, 1 };    //ai[0]上/下发射口
        public const int NoTwin = -1;                   //非朋友盒复制
        public const int DamageUpdates = 36;            //判伤寿命(更新)
        public const int HitCooldown = 12;              //局部无敌帧(更新)
        public const int FadeUpdates = 8;               //停火淡出(更新)
        public const int OpenUpdates = 4;               //首对展开(更新)
        public const int KeepAlive = 2;
        public const int HitboxSize = 16;               //占位(px),判定走Colliding
        public const float MaxLength = 1600f;           //射程上限(px,100格)
        public const float ScanStep = 8f;               //撞墙步长(px)
        public const float ScanRefine = 2f;             //撞墙细化(px)
        public const float BeamWidth = 24f;             //可见宽(px)
        public const float HitWidth = 22f;              //判定宽(px)
        public const float OverloadDamageMult = 1.2f;   //过载伤害倍率
        //束形与暗鞘
        public const float StartCap = 0.02f;
        public const float OpenEndCap = 0.24f;
        public const float OpenEndTaper = 0.3f;
        public const float BlockedEndCap = 0.015f;
        public const float BlockedEndTaper = 0.85f;
        public const float UnderlayWidthMult = 1.9f;
        public const float UnderlayOpacity = 0.45f;
        public const float SeedSpread = 0.37f;
        public const float MinVisible = 0.01f;
        //过载六股彩虹绞线
        public const int StrandCount = 6;
        public const float PrismSaturation = 1f;
        public const float PrismLuminance = 0.5f;
        public const float HueFlowRate = 0.5f;          //圈/秒
        public const float StrandAmplitude = 0.55f;     //占束宽
        public const float StrandWave = 150f;           //周期(px)
        public const float StrandSpin = 7f;             //rad/秒
        public const float StrandHalfWidth = 2.5f;      //px
        public const float StrandSpacing = 16f;         //折线点距(px)
        public const float StrandIntensity = 0.9f;
        public const float StrandBackDim = 0.3f;        //背面股亮度
        public const float StrandCap = 0.04f;
        //光点与粒子
        public const float FlareSize = 44f;             //发射口光晕(px)
        public const float EndFlareSize = 56f;          //撞墙光晕(px)
        public const float FlareIntensity = 0.8f;
        public const float CoreFlareRatio = 0.45f;
        public const float LightStrength = 0.5f;
        public const int WallSparkChance = 3;           //每帧1/3
        public const float WallSparkSpread = 1.1f;      //rad
        public const float WallSparkMinSpeed = 2f;      //px/帧
        public const float WallSparkMaxSpeed = 6f;      //px/帧
        public const float WallSparkScale = 0.045f;
        public const int WallSparkLife = 12;            //帧
        public const int MoteChance = 4;                //每帧1/4
        public const float MoteDrift = 1.2f;            //px/帧
        public const float MoteMinScale = 0.25f;
        public const float MoteMaxScale = 0.4f;
        public const int MoteLife = 14;                 //帧
        public const float MoteSpin = 0.1f;             //rad/帧
        public const float MoteBloom = 1.3f;
        //三层光束(冰蓝外/品粉中/炽白芯,过载外中转彩虹)
        public const float OuterLayerWidth = 2f;
        public const float OuterLayerOpacity = 0.8f;
        public const float MidLayerWidth = 1.25f;
        public const float MidLayerOpacity = 0.9f;
        public const float CoreLayerWidth = 0.55f;
        public const float MidHueOffset = 0.33f;        //过载中层色相差
        //枪口星爆与末端白芒(SharpTears,rad/秒)
        public static readonly Vector2 MuzzleStarLong = new(0.55f, 3.4f);
        public static readonly Vector2 MuzzleStarShort = new(0.45f, 2.1f);
        public static readonly Vector2 MuzzleStarDiag = new(0.3f, 1.1f);
        public static readonly Vector2 EndStarLong = new(0.6f, 2.6f);
        public static readonly Vector2 EndStarShort = new(0.5f, 1.8f);
        public const float StarPulse = 0.12f;
        public const float StarPulseSpeed = 20f;
        public const float EndGlowSize = 96f;           //末端光晕(px)
        public const float OpenEndGlare = 0.55f;        //打空末端强度
        public static readonly Vector2 SparkSquash = new(0.3f, 1f);
        public static readonly Color BeamColor = new(110, 200, 255);
        public static readonly Color PinkColor = new(255, 120, 220);
        public static readonly Color CoreColor = new(240, 250, 255);
        public static readonly Color UnderlayColor = new(18, 4, 36);
        #endregion

        private static readonly List<Vector2> strandPoints = new();

        private Vector2 start;
        private Vector2 end;
        private float length;
        private bool blocked;
        private bool overloaded;

        private int Side => SideOf(Projectile);
        private bool Chained => Projectile.ai[1] > 0f;
        private ref float Age => ref Projectile.localAI[0];

        private static int SideOf(Projectile p) => p.ai[0] < 0f ? -1 : 1;

        public static Color RainbowColor(float offset) {
            float hue = (Main.GlobalTimeWrappedHourly * HueFlowRate + offset) % 1f;
            return Main.hslToRgb(hue, PrismSaturation, PrismLuminance);
        }

        /// <summary>同侧存在判伤旧光束时新光束直接满宽衔接</summary>
        public static bool CanChain(int owner, int side, int twin) {
            int type = ModContent.ProjectileType<AetherRayBeam>();
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.type == type && p.owner == owner && SideOf(p) == side && p.localAI[0] <= DamageUpdates && p.Entropy().IndexOfTwistedTwinShootedThisProj == twin) {
                    return true;
                }
            }
            return false;
        }

        public static bool AnyAlive(int owner) {
            int type = ModContent.ProjectileType<AetherRayBeam>();
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.type == type && p.owner == owner && p.Entropy().IndexOfTwistedTwinShootedThisProj == NoTwin) {
                    return true;
                }
            }
            return false;
        }

        private static bool HasYounger(int owner, int side, int twin, float age) {
            int type = ModContent.ProjectileType<AetherRayBeam>();
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.type == type && p.owner == owner && SideOf(p) == side && p.localAI[0] < age && p.Entropy().IndexOfTwistedTwinShootedThisProj == twin) {
                    return true;
                }
            }
            return false;
        }

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = (int)MaxLength;
        }

        public override void SetDefaults() {
            Projectile.width = Projectile.height = HitboxSize;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = HitCooldown;
            Projectile.timeLeft = KeepAlive;
        }

        public override void AI() {
            Player player = Main.player[Projectile.owner];
            if (!player.active || player.dead) {
                Projectile.Kill();
                return;
            }
            Projectile.timeLeft = KeepAlive;
            Age++;
            //AI内销毁当更新不再判伤,交接不叠伤
            int twin = Projectile.Entropy().IndexOfTwistedTwinShootedThisProj;
            if (Age > DamageUpdates + FadeUpdates || HasYounger(Projectile.owner, Side, twin, Age)) {
                Projectile.Kill();
                return;
            }
            UpdateGeometry(player);
            overloaded = AetherRayHeld.IsOverloaded(Projectile.owner);
            if (!Main.dedServ && length > 0f && Projectile.FinalExtraUpdate()) {
                Visuals();
            }
        }

        private void UpdateGeometry(Player player) {
            Vector2 aim = AetherRayHeld.AimOf(player);
            start = AetherRayHeld.EmitterPoint(player, aim, Side);
            //发射口在墙内时不出光
            blocked = true;
            length = Collision.CanHitLine(player.MountedCenter, 0, 0, start, 0, 0) ? Scan(start, aim, out blocked) : 0f;
            end = start + aim * length;
            Projectile.Center = start;
            Projectile.velocity = aim;
            Projectile.rotation = aim.ToRotation();
        }

        private static float Scan(Vector2 from, Vector2 dir, out bool hitWall) {
            for (float d = 0f; d < MaxLength; d += ScanStep) {
                float next = Math.Min(d + ScanStep, MaxLength);
                if (Solid(from + dir * next)) {
                    while (d + ScanRefine < next && !Solid(from + dir * (d + ScanRefine))) {
                        d += ScanRefine;
                    }
                    hitWall = true;
                    return d;
                }
            }
            hitWall = false;
            return MaxLength;
        }

        private static bool Solid(Vector2 world) {
            Point p = world.ToTileCoordinates();
            return WorldGen.InWorld(p.X, p.Y) && WorldGen.SolidOrSlopedTile(p.X, p.Y);
        }

        private float Envelope() {
            float open = Chained ? 1f : Math.Min(Age / OpenUpdates, 1f);
            float fade = Age <= DamageUpdates ? 1f : 1f - (Age - DamageUpdates) / FadeUpdates;
            return MathHelper.Clamp(Math.Min(open, fade), 0f, 1f);
        }

        private Color CurrentColor() => Color.Lerp(BeamColor, RainbowColor(0f), AetherRayHeld.OverloadBlend(Projectile.owner));

        private void Visuals() {
            Color color = CurrentColor();
            DelegateMethods.v3_1 = color.ToVector3() * LightStrength * Envelope();
            Utils.PlotTileLine(start, end, BeamWidth, DelegateMethods.CastLight);
            Vector2 dir = Projectile.velocity;
            if (blocked && Main.rand.NextBool(WallSparkChance)) {
                Vector2 vel = (-dir).RotatedByRandom(WallSparkSpread) * Main.rand.NextFloat(WallSparkMinSpeed, WallSparkMaxSpeed);
                PRTLoader.NewParticle<PRT_GlowSparkCal>(end, vel, color, WallSparkScale).Configure(true, WallSparkLife, SparkSquash, true);
            }
            if (Main.rand.NextBool(MoteChance)) {
                Vector2 at = start + dir * Main.rand.NextFloat(length);
                Vector2 drift = dir.RotatedBy(MathHelper.PiOver2) * Main.rand.NextFloat(-MoteDrift, MoteDrift);
                PRTLoader.NewParticle<PRT_SparkleCal>(at, drift, CoreColor, Main.rand.NextFloat(MoteMinScale, MoteMaxScale)).Configure(color, MoteLife, MoteSpin, MoteBloom);
            }
        }

        public override bool? CanDamage() => Age <= DamageUpdates && length > 0f ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            return CEUtils.LineThroughRect(start, end, targetHitbox, (int)(HitWidth * Projectile.scale));
        }

        public override void CutTiles() {
            if (length <= 0f) {
                return;
            }
            DelegateMethods.tilecut_0 = TileCuttingContext.AttackProjectile;
            Utils.PlotTileLine(start, end, BeamWidth * Projectile.scale, DelegateMethods.CutTiles);
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) {
            if (overloaded) {
                modifiers.SourceDamage *= OverloadDamageMult;
            }
        }

        public override bool ShouldUpdatePosition() {
            return false;
        }

        public override bool PreDraw(ref Color lightColor) {
            float env = Envelope();
            if (length <= 1f || env < MinVisible) {
                return false;
            }
            float blend = AetherRayHeld.OverloadBlend(Projectile.owner);
            Color main = Color.Lerp(BeamColor, RainbowColor(0f), blend);
            Color mid = Color.Lerp(PinkColor, RainbowColor(MidHueOffset), blend);
            float width = BeamWidth * Projectile.scale * env;
            float taper = blocked ? BlockedEndTaper : OpenEndTaper;
            float capEnd = blocked ? BlockedEndCap : OpenEndCap;
            float seed = Side * SeedSpread;
            //暗鞘底层(着色器缺失跳过)
            if (VDBeamDraw.BeginTapered(UnderlayColor, UnderlayColor, UnderlayOpacity, seed, BlendState.AlphaBlend)) {
                VDBeamDraw.TaperedQuad(start, end, width * UnderlayWidthMult, width * taper * UnderlayWidthMult, 1f, capStart: StartCap, capEnd: capEnd);
                VDBeamDraw.EndTapered();
            }
            //冰蓝外层、品粉中层、炽白芯
            VDBeamDraw.DrawTapered(start, end, width * OuterLayerWidth, width * OuterLayerWidth * taper, main, mid, 1f, OuterLayerOpacity, seed, endGlow: false, capStart: StartCap, capEnd: capEnd);
            VDBeamDraw.DrawTapered(start, end, width * MidLayerWidth, width * MidLayerWidth * taper, mid, CoreColor, 1f, MidLayerOpacity, seed + 0.5f, endGlow: false, capStart: StartCap, capEnd: capEnd);
            VDBeamDraw.DrawTapered(start, end, width * CoreLayerWidth, width * CoreLayerWidth * taper, CoreColor, Color.White, 1f, 1f, seed + 1f, endGlow: false, capStart: StartCap, capEnd: capEnd);
            GodDraw.BeginAdditive();
            if (blend > MinVisible) {
                DrawStrands(width, capEnd, blend);
            }
            DrawFlares(main, mid, Projectile.scale * env, env, capEnd);
            GodDraw.End();
            return false;
        }

        private void DrawStrands(float width, float capEnd, float blend) {
            Vector2 dir = Projectile.velocity;
            Vector2 normal = dir.RotatedBy(MathHelper.PiOver2);
            int count = Math.Max(2, (int)(length / StrandSpacing) + 1);
            float time = Main.GlobalTimeWrappedHourly * StrandSpin;
            float hueShift = Main.GlobalTimeWrappedHourly * HueFlowRate;
            float amplitude = width * StrandAmplitude;
            float halfWidth = StrandHalfWidth * Projectile.scale;
            float len = length;
            for (int k = 0; k < StrandCount; k++) {
                float phase = MathHelper.TwoPi * k / StrandCount;
                strandPoints.Clear();
                for (int i = 0; i < count; i++) {
                    float d = len * i / (count - 1);
                    strandPoints.Add(start + dir * d + normal * (MathF.Sin(Twist(d, time, phase)) * amplitude));
                }
                Color hue = Main.hslToRgb(((float)k / StrandCount + hueShift) % 1f, PrismSaturation, PrismLuminance);
                GodDraw.Strip(GodDraw.SoftLine, strandPoints, t => halfWidth,
                    t => GodDraw.Add(hue, StrandIntensity * blend * Edge(t, capEnd) * Depth(t * len, time, phase)));
            }
        }

        private static float Twist(float distance, float time, float phase) => distance / StrandWave * MathHelper.TwoPi - time + phase;

        //背面股压暗营造环绕感
        private static float Depth(float distance, float time, float phase) {
            return MathHelper.Lerp(StrandBackDim, 1f, (MathF.Cos(Twist(distance, time, phase)) + 1f) * 0.5f);
        }

        private static float Edge(float t, float capEnd) => Math.Min(GodDraw.Span(t, 0f, StrandCap), GodDraw.Span(1f - t, 0f, capEnd));

        //枪口星爆与末端白芒(撞墙满强度,打空衰减)
        private void DrawFlares(Color main, Color mid, float scale, float env, float capEnd) {
            Texture2D glow = GodDraw.Glow;
            Texture2D star = GodDraw.Spindle;
            Vector2 so = star.Size() / 2f;
            float angle = Projectile.velocity.ToRotation();
            float pulse = 1f + StarPulse * MathF.Sin(Main.GlobalTimeWrappedHourly * StarPulseSpeed + Side);
            Color outer = GodDraw.Add(main, FlareIntensity * env);
            Color inner = GodDraw.Add(CoreColor, FlareIntensity * env);
            GodDraw.Centered(glow, start, outer, 0f, FlareSize * scale / glow.Width);
            GodDraw.Centered(glow, start, inner, 0f, FlareSize * CoreFlareRatio * scale / glow.Width);
            GodDraw.Centered(star, start, GodDraw.Add(CoreColor, env), angle - MathHelper.PiOver2, MuzzleStarLong * (scale * pulse));
            GodDraw.Centered(star, start, GodDraw.Add(mid, env), angle, MuzzleStarShort * (scale * pulse));
            GodDraw.Centered(star, start, GodDraw.Add(main, 0.7f * env), angle + MathHelper.PiOver4, MuzzleStarDiag * (scale * pulse));
            GodDraw.Centered(star, start, GodDraw.Add(main, 0.7f * env), angle - MathHelper.PiOver4, MuzzleStarDiag * (scale * pulse));

            float glare = blocked ? 1f : OpenEndGlare;
            Vector2 tip = blocked ? end : start + Projectile.velocity * (length * (1f - capEnd * 0.6f));
            GodDraw.Centered(glow, tip, GodDraw.Add(main, FlareIntensity * env * glare), 0f, EndGlowSize * scale / glow.Width);
            GodDraw.Centered(glow, tip, GodDraw.Add(Color.White, env * glare), 0f, EndFlareSize * CoreFlareRatio * scale / glow.Width);
            GodDraw.Centered(star, tip, GodDraw.Add(Color.White, env * glare), angle - MathHelper.PiOver2 + Main.GlobalTimeWrappedHourly, EndStarLong * (scale * pulse));
            GodDraw.Centered(star, tip, GodDraw.Add(CoreColor, env * glare), angle + Main.GlobalTimeWrappedHourly, EndStarShort * (scale * pulse));
        }
    }
}
