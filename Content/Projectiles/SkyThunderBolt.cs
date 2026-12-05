using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault;
using InnoVault.PRT;
using InnoVault.Vectors;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Projectiles
{
    /// <summary>
    /// 天落雷基类,画法照大修 Lightning:ThunderTrail 平铺本体走 NonPremultiplied,四分之一宽白流光走 Additive,主干、分叉、落点电弧都是 JitterPath
    /// 拥有者在 <see cref="SkyOrigin"/> 给的高空点生成,ai[2] = 目标 NPC 序号 + 1(0 为无目标);劈落时追着目标长,碰到目标或抵达落点后停留,再从起点一侧淡出
    /// ai[0] 状态,localAI[0] 计时(劈落期按更新、之后按帧),localAI[1] 当前半宽,localAI[2] 当前透明度
    /// </summary>
    public abstract class SkyThunderBolt : ModProjectile
    {
        [VaultLoaden("CalamityEntropy/Assets/Extra/ThunderTrail")]
        private static Asset<Texture2D> thunderTrailTex;
        [VaultLoaden("CalamityEntropy/Assets/Extra/Glow")]
        private static Asset<Texture2D> glowTex;

        public override string Texture => CEUtils.WhiteTexPath;

        public enum BoltState
        {
            Initializing,
            Striking,
            Lingering,
            Fading
        }

        #region 调参旋钮
        public const int StrikeExtraUpdates = 6;
        public const int MaxStrikeTicks = 420;          //劈落期上限,按更新计,约 1 秒
        public const int MaxTrailPoints = 100;
        public const float MainAmplitude = 6f;          //像素
        public const float MainSpread = 5f;
        public const float BranchAmplitude = 4f;
        public const float BranchSpread = 3f;
        public const float SplashAmplitude = 5f;
        public const float SplashMinLength = 36f;       //像素
        public const float SplashMaxLength = 84f;
        public const float SplashWidthRatio = 0.24f;    //相对主干半宽
        public const float ChainWidthRatio = 0.4f;
        public const float ChainPointSpacing = 14f;     //像素
        public const float SplashLifeRatio = 0.7f;      //占停留时间
        public const int SplashRerollFrames = 4;
        public const int ChainDamageFrames = 3;         //落地后连锁电弧可伤害的帧数
        public const int FlashFrames = 10;
        public const float FlashWidthBoost = 0.35f;
        public const float MinSkyHeight = 96f;          //像素
        public const float SkyDrift = 0.18f;            //起点水平偏移占高度的比例上限
        public const int LightSampleStep = 8;
        public const int SparkCount = 14;
        #endregion

        #region 子类参数
        public virtual int MaxBranches => 3;
        public virtual float BranchProbability => 0.12f;
        public virtual float BranchLengthRatio => 0.5f;
        /// <summary>像素每更新</summary>
        public virtual float BaseSpeed => 16f;
        /// <summary>帧</summary>
        public virtual int LingerTime => 25;
        /// <summary>帧</summary>
        public virtual int FadeTime => 15;
        /// <summary>半宽,像素</summary>
        public virtual float BaseWidth => 45f;
        public virtual float MinBranchWidthRatio => 0.4f;
        public virtual float MaxBranchWidthRatio => 0.7f;
        /// <summary>落点随机溅射电弧条数</summary>
        public virtual int SplashArcs => 4;
        /// <summary>落地后再连到附近几个敌人,0 为不连锁</summary>
        public virtual int ChainTargets => 0;
        public virtual float ChainRadius => 260f;
        public virtual float LandingShake => 0f;
        public virtual float FlashRadius => BaseWidth * 2.6f;
        /// <summary>沿主干 0(起点)到 1(落点)的本体色</summary>
        public abstract Color BoltColor(float factor);
        public virtual void SetBoltDefaults() { }
        /// <summary>落地瞬间,每个客户端都跑,子类放音效</summary>
        protected virtual void OnLand(Vector2 landPos) { }
        #endregion

        public BoltState State => (BoltState)(int)Projectile.ai[0];
        public ref float Timer => ref Projectile.localAI[0];
        public ref float ThunderWidth => ref Projectile.localAI[1];
        public ref float ThunderAlpha => ref Projectile.localAI[2];
        public NPC TargetNPC {
            get {
                int i = (int)Projectile.ai[2] - 1;
                return i >= 0 && i < Main.maxNPCs && Main.npc[i].active ? Main.npc[i] : null;
            }
        }

        public Vector2 TargetPosition;
        public float FadeValue;
        private BoltState applied;
        private bool hasSpawned;
        private uint lastFrameTick;
        private int flash;
        private Vector2 landPos;

        private sealed class Arc
        {
            public readonly JitterPath Path;
            public float WidthRatio;
            public float ColorScale = 1f;
            public int ChainTarget = -1;
            public float Bulge;
            public Arc(float amplitude, float spread) => Path = new JitterPath(amplitude, spread);
        }

        private readonly JitterPath thunder = new(MainAmplitude, MainSpread);
        private readonly List<Vector2> trailPoints = new();
        private readonly List<Arc> branches = new();
        private readonly List<Arc> splashes = new();
        private readonly List<Vector2> scratch = new();
        private StrokeStyle bodyStyle;
        private StrokeStyle flowStyle;
        private Arc drawArc;
        private bool drawSplash;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1600;
        }

        public override void SetDefaults() {
            Projectile.width = Projectile.height = 24;
            Projectile.friendly = true;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = 600;
            SetBoltDefaults();
        }

        /// <summary>落点正上方向上探到天花板,最高 maxHeight,带一点随机水平偏移;只在拥有者端调用,结果随生成包同步</summary>
        public static Vector2 SkyOrigin(Vector2 land, float maxHeight) {
            float h = 0f;
            while (h < maxHeight) {
                Point p = (land - new Vector2(0f, h + 16f)).ToTileCoordinates();
                if (!WorldGen.InWorld(p.X, p.Y, 10) || WorldGen.SolidTile(p.X, p.Y))
                    break;
                h += 16f;
            }
            h = Math.Max(h, MinSkyHeight);
            return land + new Vector2(Main.rand.NextFloat(-SkyDrift, SkyDrift) * h, -h);
        }

        #region 状态机
        public override void AI() {
            if (!hasSpawned) {
                hasSpawned = true;
                TargetPosition = TargetNPC?.Center ?? Projectile.Center + Projectile.velocity.SafeNormalize(Vector2.UnitY) * 480f;
            }
            //迟到的旧包不许把状态拉回去
            if (State < applied)
                Projectile.ai[0] = (int)applied;
            CatchUpState();
            switch (State) {
                case BoltState.Initializing:
                    GoTo(BoltState.Striking);
                    break;
                case BoltState.Striking:
                    UpdateStrike();
                    break;
                case BoltState.Lingering:
                    UpdateLinger();
                    break;
                case BoltState.Fading:
                    UpdateFade();
                    break;
            }
            EmitLight();
        }

        private void GoTo(BoltState next) {
            Projectile.ai[0] = (int)next;
            CatchUpState();
            Projectile.netUpdate = true;
        }

        //进入状态的本地副作用,同步包跳过的状态也按顺序补跑
        private void CatchUpState() {
            while (applied < State) {
                applied++;
                switch (applied) {
                    case BoltState.Striking:
                        EnterStrike();
                        break;
                    case BoltState.Lingering:
                        EnterLinger();
                        break;
                    case BoltState.Fading:
                        EnterFade();
                        break;
                }
            }
        }

        private void EnterStrike() {
            Timer = 0;
            ThunderAlpha = 1f;
            ThunderWidth = BaseWidth;
            Projectile.extraUpdates = StrikeExtraUpdates;
            Projectile.timeLeft = 1000;
            Projectile.velocity = (TargetPosition - Projectile.Center).SafeNormalize(Vector2.UnitY) * BaseSpeed;
            trailPoints.Clear();
            trailPoints.Add(Projectile.Center);
        }

        private void UpdateStrike() {
            Timer++;
            if (TargetNPC is NPC npc)
                TargetPosition = npc.Center;
            float speed = Projectile.velocity.Length();
            if (Projectile.Center.Distance(TargetPosition) < speed * 2f || Timer > MaxStrikeTicks) {
                GoTo(BoltState.Lingering);
                return;
            }
            Steer(speed);
            trailPoints.Add(Projectile.Center);
            if (trailPoints.Count > MaxTrailPoints)
                trailPoints.RemoveAt(0);
            if (Timer % Math.Max(1, Projectile.MaxUpdates / 2) == 0) {
                thunder.SetBase(CollectionsMarshal.AsSpan(trailPoints));
                if (thunder.Count > 2)
                    thunder.Reroll();
            }
            if (Timer % 8 == 0) {
                foreach (Arc branch in branches)
                    branch.Path.Reroll();
            }
            if (Timer % 12 == 0 && branches.Count < MaxBranches && Main.rand.NextFloat() < BranchProbability)
                CreateBranch();
        }

        //大修 Lightning 的折线步进:大比例拐向目标,叠正弦摆动与偶发随机折角
        private void Steer(float speed) {
            float distance = Projectile.Center.Distance(TargetPosition);
            float tracking = 1f - Math.Clamp(distance / 500f, 0f, 1f);
            float angle = Projectile.velocity.ToRotation().AngleLerp((TargetPosition - Projectile.Center).ToRotation(), 0.8f + 0.2f * tracking);
            angle += MathF.Sin(Timer * 0.35f) * 0.4f;
            if (Timer % 8 == 0)
                angle += Main.rand.NextFloat(-0.3f, 0.3f);
            Projectile.velocity = angle.ToRotationVector2() * speed;
            Projectile.position += new Vector2(MathF.Sin(Timer * 0.25f), MathF.Cos(Timer * 0.2f)) * 1.2f;
        }

        private void CreateBranch() {
            int minIndex = Math.Max(5, trailPoints.Count / 3);
            int maxIndex = (int)(trailPoints.Count * 0.67f);
            if (maxIndex <= minIndex)
                return;
            Vector2 current = trailPoints[Main.rand.Next(minIndex, maxIndex)];
            scratch.Clear();
            scratch.Add(current);
            Vector2 mainDir = (TargetPosition - Projectile.Center).SafeNormalize(Vector2.UnitY);
            float side = Main.rand.NextBool() ? 1f : -1f;
            float angle = mainDir.ToRotation() + side * Main.rand.NextFloat(0.5f, 1f);
            int length = Math.Clamp((int)(trailPoints.Count * BranchLengthRatio * Main.rand.NextFloat(0.5f, 0.8f)), 8, 125);
            for (int i = 0; i < length; i++) {
                float progress = i / (float)length;
                angle += 0.05f * side * (1f - progress);
                Vector2 dir = angle.ToRotationVector2();
                dir.Y += 0.1f * progress;
                dir = dir.SafeNormalize(Vector2.UnitY);
                Vector2 normal = dir.RotatedBy(MathHelper.PiOver2);
                current += dir * Main.rand.NextFloat(10f, 14f) * (1f - progress * 0.3f) + normal * Main.rand.NextFloat(-12f, 12f) * (1f - progress * 0.5f);
                scratch.Add(current);
                if (Main.rand.NextFloat() < 0.03f + progress * 0.07f)
                    break;
            }
            if (scratch.Count <= 3)
                return;
            Arc branch = new(BranchAmplitude, BranchSpread) {
                WidthRatio = Main.rand.NextFloat(MinBranchWidthRatio, MaxBranchWidthRatio),
                ColorScale = Main.rand.NextFloat(0.75f, 0.95f)
            };
            branch.Path.SetBase(CollectionsMarshal.AsSpan(scratch));
            branch.Path.Reroll();
            branches.Add(branch);
        }

        private void EnterLinger() {
            Timer = 0;
            Projectile.velocity = Vector2.Zero;
            Projectile.extraUpdates = 0;
            landPos = Projectile.Center;
            //本地模拟没走完(同步包先到)时补一段直线,让主干接上落点
            Vector2 last = trailPoints.Count > 0 ? trailPoints[^1] : landPos;
            float gap = last.Distance(landPos);
            for (float d = BaseSpeed; d < gap; d += BaseSpeed)
                trailPoints.Add(Vector2.Lerp(last, landPos, d / gap));
            trailPoints.Add(landPos);
            while (trailPoints.Count > MaxTrailPoints)
                trailPoints.RemoveAt(0);
            if (trailPoints.Count > 2) {
                thunder.SetBase(CollectionsMarshal.AsSpan(trailPoints));
                thunder.Reroll();
            }
            flash = FlashFrames;
            CreateSplashes();
            if (!Main.dedServ) {
                LandingBurst();
                OnLand(landPos);
                if (LandingShake > 0f)
                    CEUtils.SetShake(landPos, LandingShake);
            }
        }

        private void UpdateLinger() {
            if (!NewFrame())
                return;
            Timer++;
            if (flash > 0)
                flash--;
            if (Timer % 12 == 0 && Timer < LingerTime * 0.6f) {
                if (thunder.Count > 2)
                    thunder.Reroll();
                foreach (Arc branch in branches)
                    branch.Path.Reroll();
            }
            bool reroll = Timer % SplashRerollFrames == 0;
            foreach (Arc arc in splashes) {
                if (arc.ChainTarget >= 0) {
                    NPC npc = Main.npc[arc.ChainTarget];
                    if (npc.active)
                        BuildChainBase(arc, npc.Center);
                }
                if (reroll)
                    arc.Path.Reroll();
                else
                    arc.Path.Refresh();
            }
            if (Timer > LingerTime)
                GoTo(BoltState.Fading);
        }

        private void EnterFade() {
            Timer = 0;
            Projectile.timeLeft = FadeTime + 10;
        }

        private void UpdateFade() {
            if (!NewFrame())
                return;
            Timer++;
            FadeValue = Math.Min(Timer / FadeTime, 1f);
            ThunderWidth = BaseWidth * (1f - FadeValue * 0.6f);
            ThunderAlpha = 1f - FadeValue;
            if (Timer > FadeTime)
                Projectile.Kill();
        }

        //落地那一帧剩下的额外更新不计时,停留与淡出按真实帧数走
        private bool NewFrame() {
            if (lastFrameTick == Main.GameUpdateCount)
                return false;
            lastFrameTick = Main.GameUpdateCount;
            return true;
        }
        #endregion

        #region 落点
        private void CreateSplashes() {
            splashes.Clear();
            if (ChainTargets > 0) {
                int main = (int)Projectile.ai[2] - 1;
                for (int n = 0; n < ChainTargets; n++) {
                    NPC best = null;
                    float bestDist = ChainRadius;
                    foreach (NPC npc in Main.ActiveNPCs) {
                        if (npc.whoAmI == main || !npc.CanBeChasedBy(Projectile) || splashes.Exists(a => a.ChainTarget == npc.whoAmI))
                            continue;
                        float d = npc.Center.Distance(landPos);
                        if (d < bestDist) {
                            best = npc;
                            bestDist = d;
                        }
                    }
                    if (best == null)
                        break;
                    Arc chain = new(MainAmplitude, BranchSpread) {
                        WidthRatio = ChainWidthRatio,
                        ChainTarget = best.whoAmI,
                        Bulge = Main.rand.NextFloat(-0.22f, 0.22f)
                    };
                    BuildChainBase(chain, best.Center);
                    chain.Path.Reroll();
                    splashes.Add(chain);
                    if (!Main.dedServ)
                        ChainHitBurst(best.Center);
                }
            }
            if (Main.dedServ)
                return;
            for (int i = 0; i < SplashArcs; i++) {
                float angle = -MathHelper.PiOver2 + (i - (SplashArcs - 1) * 0.5f) * 0.75f + Main.rand.NextFloat(-0.3f, 0.3f);
                float length = Main.rand.NextFloat(SplashMinLength, SplashMaxLength);
                Arc arc = new(SplashAmplitude, BranchSpread) {
                    WidthRatio = SplashWidthRatio * Main.rand.NextFloat(0.8f, 1.2f),
                    ColorScale = Main.rand.NextFloat(0.8f, 1f)
                };
                scratch.Clear();
                Vector2 dir = angle.ToRotationVector2();
                float curl = Main.rand.NextFloat(-0.35f, 0.35f);
                Vector2 p = landPos;
                for (int k = 0; k <= 6; k++) {
                    scratch.Add(p);
                    dir = dir.RotatedBy(curl * 0.3f);
                    p += dir * length / 6f;
                }
                arc.Path.SetBase(CollectionsMarshal.AsSpan(scratch));
                arc.Path.Reroll();
                splashes.Add(arc);
            }
        }

        //落点到连锁目标之间的弧线基线,中段按 Bulge 往一侧鼓
        private void BuildChainBase(Arc arc, Vector2 end) {
            Vector2 delta = end - landPos;
            float length = delta.Length();
            int count = Math.Clamp((int)(length / ChainPointSpacing), 4, 24);
            Vector2 normal = delta.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2) * length * arc.Bulge;
            scratch.Clear();
            for (int k = 0; k <= count; k++) {
                float t = k / (float)count;
                scratch.Add(landPos + delta * t + normal * 4f * t * (1f - t));
            }
            arc.Path.SetBase(CollectionsMarshal.AsSpan(scratch));
        }

        private void LandingBurst() {
            Color edge = BoltColor(1f);
            PRTLoader.NewParticle<PRT_BloomCal>(landPos, Vector2.Zero, edge, 0.2f).Configure(FlashRadius / 100f, 14);
            PRTLoader.NewParticle<PRT_SparkleCal>(landPos, Vector2.Zero, Color.White, BaseWidth / 18f).Configure(edge, 14, 0f, 2.2f);
            for (int i = 0; i < SparkCount; i++) {
                Vector2 dir = (-MathHelper.PiOver2 + Main.rand.NextFloat(-1.35f, 1.35f)).ToRotationVector2();
                PRTLoader.NewParticle<PRT_GlowSparkCal>(landPos, dir * Main.rand.NextFloat(6f, 15f), i % 3 == 0 ? Color.White : edge, Main.rand.NextFloat(0.03f, 0.055f))
                    .Configure(true, Main.rand.Next(14, 23), new Vector2(0.4f, 1.4f), true);
            }
        }

        private void ChainHitBurst(Vector2 pos) {
            Color edge = BoltColor(1f);
            PRTLoader.NewParticle<PRT_SparkleCal>(pos, Vector2.Zero, Color.White, BaseWidth / 30f).Configure(edge, 12, 0f, 1.8f);
            for (int i = 0; i < 6; i++) {
                PRTLoader.NewParticle<PRT_GlowSparkCal>(pos, Main.rand.NextVector2Unit() * Main.rand.NextFloat(4f, 10f), edge, 0.035f)
                    .Configure(false, Main.rand.Next(9, 14), new Vector2(0.35f, 1.5f), true);
            }
        }

        private void EmitLight() {
            float a = ThunderAlpha;
            if (a <= 0f)
                return;
            Vector3 c = BoltColor(1f).ToVector3();
            if (State == BoltState.Striking) {
                Lighting.AddLight(Projectile.Center, c * 0.9f);
                return;
            }
            Lighting.AddLight(landPos, c * (1.2f + flash * 0.1f) * a);
            for (int i = 0; i < trailPoints.Count; i += LightSampleStep)
                Lighting.AddLight(trailPoints[i], c * 0.45f * a);
        }
        #endregion

        #region 判定
        public override bool? CanDamage() {
            if (State == BoltState.Striking)
                return null;
            if (State == BoltState.Lingering && Timer <= ChainDamageFrames && splashes.Exists(a => a.ChainTarget >= 0))
                return null;
            return false;
        }

        public override bool? CanHitNPC(NPC target) {
            if (State == BoltState.Lingering && !splashes.Exists(a => a.ChainTarget == target.whoAmI))
                return false;
            return null;
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            if (State != BoltState.Lingering)
                return null;
            foreach (Arc arc in splashes) {
                if (arc.ChainTarget < 0)
                    continue;
                ReadOnlySpan<Vector2> pts = arc.Path.Base;
                for (int i = 1; i < pts.Length; i++) {
                    if (CEUtils.LineThroughRect(pts[i - 1], pts[i], targetHitbox, 8))
                        return true;
                }
            }
            return false;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            NPC main = TargetNPC;
            if (State == BoltState.Striking && (main == null || main.whoAmI == target.whoAmI))
                GoTo(BoltState.Lingering);
        }
        #endregion

        #region 同步
        public override void SendExtraAI(BinaryWriter writer) {
            writer.Write(Timer);
            writer.Write(FadeValue);
            writer.WriteVector2(TargetPosition);
        }

        public override void ReceiveExtraAI(BinaryReader reader) {
            Timer = reader.ReadSingle();
            FadeValue = reader.ReadSingle();
            TargetPosition = reader.ReadVector2();
        }
        #endregion

        #region 绘制
        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = thunderTrailTex?.Value;
            if (tex == null || State == BoltState.Initializing)
                return false;
            bodyStyle ??= new StrokeStyle {
                Parameterization = StrokeParameterization.PointIndex,
                WidthFunction = BodyWidth,
                ColorFunction = BodyColor,
                UvMode = StrokeUvMode.Tile,
                Join = LineJoin.Round,
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
            };
            if (flowStyle == null) {
                flowStyle = bodyStyle.Clone();
                flowStyle.WidthScale = 0.25f;
                flowStyle.ColorFunction = FlowColor;
            }
            bodyStyle.TileLength = tex.Width;
            flowStyle.TileLength = tex.Width;

            drawSplash = false;
            drawArc = null;
            if (thunder.Count >= 2 && (State != BoltState.Striking || Timer >= 3))
                DrawBolt(thunder.Points, tex);
            foreach (Arc branch in branches) {
                drawArc = branch;
                DrawBolt(branch.Path.Points, tex);
            }
            if (SplashLife > 0f) {
                drawSplash = true;
                foreach (Arc arc in splashes) {
                    drawArc = arc;
                    DrawBolt(arc.Path.Points, tex);
                }
            }
            drawSplash = false;
            drawArc = null;
            DrawGlows(Main.spriteBatch);
            return false;
        }

        private float SplashLife => State == BoltState.Lingering ? Math.Clamp(1f - Timer / (LingerTime * SplashLifeRatio), 0f, 1f) : 0f;

        //描边先画,随后排进 Deferred 批次的光晕在批次结束时盖在它上面
        private void DrawBolt(ReadOnlySpan<Vector2> points, Texture2D tex) {
            if (points.Length < 2)
                return;
            VectorRenderer.DrawStroke(points, bodyStyle, new VectorDrawOptions(VectorSpace.World, null, tex) {
                Blend = BlendState.NonPremultiplied,
                Sampler = SamplerState.PointWrap,
                SpriteBatch = Main.spriteBatch,
            });
            VectorRenderer.DrawStroke(points, flowStyle, new VectorDrawOptions(VectorSpace.World, null, tex) {
                Blend = BlendState.Additive,
                Sampler = SamplerState.PointWrap,
                SpriteBatch = Main.spriteBatch,
            });
        }

        //大修 Lightning 的宽度曲线,中段偏落点一侧最粗
        private float MainWidth(float t) {
            float curve = MathF.Sin(t * MathHelper.Pi);
            float shape = curve * (0.6f + 0.4f * MathF.Sin(t * MathHelper.PiOver2));
            return ThunderWidth * shape * (1f + FlashWidthBoost * flash / FlashFrames);
        }

        private float BodyWidth(float t) {
            float w;
            if (!drawSplash)
                w = MainWidth(t) * (drawArc == null ? 1f : drawArc.WidthRatio * 0.8f);
            else if (drawArc.ChainTarget >= 0)
                w = ThunderWidth * drawArc.WidthRatio * MathF.Sin(MathHelper.Lerp(0.15f, 0.85f, t) * MathHelper.Pi);
            else
                w = ThunderWidth * drawArc.WidthRatio * MathF.Pow(1f - t, 0.7f);
            return w * 2f;
        }

        private float AlphaAt(float t) {
            if (drawSplash)
                return ThunderAlpha * SplashLife * (drawArc.ChainTarget >= 0 ? 1f : 1f - t * 0.6f);
            if (t < FadeValue)
                return 0f;
            return ThunderAlpha * (t - FadeValue) / Math.Max(1f - FadeValue, 0.001f);
        }

        private Color BodyColor(float t, float side) {
            Color c = BoltColor(drawSplash ? 1f : t);
            if (drawArc != null)
                c *= drawArc.ColorScale;
            c.A = (byte)(Math.Clamp(AlphaAt(t), 0f, 1f) * 255);
            return c;
        }

        private Color FlowColor(float t, float side) {
            Color c = Color.White;
            c.A = (byte)(Math.Clamp(AlphaAt(t), 0f, 1f) * 255);
            return c;
        }

        //光晕在 AlphaBlend 批次里以 A = 0 叠加
        private void DrawGlows(SpriteBatch sb) {
            Texture2D glow = glowTex?.Value;
            if (glow == null)
                return;
            Color edge = BoltColor(1f) with { A = 0 };
            Color white = Color.White with { A = 0 };
            Vector2 origin = glow.Size() / 2f;
            if (State == BoltState.Striking) {
                Vector2 tip = Projectile.Center - Main.screenPosition;
                float s = BaseWidth * 2.2f / glow.Width;
                sb.Draw(glow, tip, null, edge * 0.8f, 0f, origin, s, SpriteEffects.None, 0f);
                sb.Draw(glow, tip, null, white * 0.7f, 0f, origin, s * 0.45f, SpriteEffects.None, 0f);
                return;
            }
            float f = flash / (float)FlashFrames;
            float a = ThunderAlpha;
            Vector2 p = landPos - Main.screenPosition;
            float gs = FlashRadius * 2f / glow.Width * (0.75f + 0.25f * f);
            sb.Draw(glow, p, null, edge * ((0.5f + 0.5f * f) * a), 0f, origin, gs, SpriteEffects.None, 0f);
            sb.Draw(glow, p, null, white * ((0.3f + 0.7f * f) * a), 0f, origin, gs * 0.4f, SpriteEffects.None, 0f);
            Texture2D light = VaultAsset.Light?.Value;
            if (light == null || f <= 0f)
                return;
            //十字焦爆:竖条顺着雷身,横条短一截
            float ls = FlashRadius * 2.4f / light.Width * (0.6f + 0.4f * f);
            Vector2 lo = light.Size() / 2f;
            sb.Draw(light, p, null, white * f, 0f, lo, new Vector2(ls, ls * 1.2f), SpriteEffects.None, 0f);
            sb.Draw(light, p, null, edge * f, MathHelper.PiOver2, lo, new Vector2(ls, ls * 0.7f), SpriteEffects.None, 0f);
        }
        #endregion
    }
}
