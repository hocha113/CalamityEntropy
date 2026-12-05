using CalamityEntropy.Core.Dash;
using InnoVault;
using InnoVault.PRT;
using InnoVault.Vectors;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Terraria;

namespace CalamityEntropy.Content.Items.Accessories.Aftermath
{
    /// <summary>
    /// 破晓冲刺的火焰。Trail 为真是身后的火羽丝带(玩家之前画),为假是身前的尖锥焰盾(玩家之后画)
    /// 每个客户端在冲刺 OnStart 各自生成,冲刺中由 <see cref="DaybreakAegisDash"/> 每帧喂位置,End 之后自己淡出
    /// 本体是 StreakFire 平铺滚动的真透明描边(NonPremultiplied),上面叠一层窄的白热芯(Additive)
    /// </summary>
    public class PRT_DaybreakAegisFlame : BasePRT
    {
        [VaultLoaden("CalamityEntropy/Assets/Extra/StreakFire")]
        private static Asset<Texture2D> streakTex;
        [VaultLoaden("CalamityEntropy/Assets/Extra/Glow")]
        private static Asset<Texture2D> glowTex;

        #region 调参旋钮
        //StreakFire 只有中间约 31% 高有火,描边宽按它放大,下面的宽度都是看得见的宽度
        public const float StreakBand = 0.31f;
        public const float TileLength = 96f;            //贴图沿路径重复的长度,像素
        public const float FlowSpeed = 0.06f;           //贴图每帧滚动量,按 u 计
        public const int TrailPoints = 14;              //每帧一个点
        public const float TrailWidth = 34f;            //丝带根部宽,像素
        public const float TrailBack = 10f;             //丝带根部在玩家中心后方
        public const float TongueSpread = 0.32f;        //两侧火舌外张,占丝带宽
        public const float TongueWobble = 5f;           //像素
        public const int TrailFade = 16;                //帧,收尾时每帧收掉一个尾点
        public const float ShieldReach = 34f;           //锥尖在玩家中心前方
        public const float ShieldBack = 8f;             //锥翼末端在中心后方
        public const float ShieldHalfSpan = 28f;        //锥翼半宽
        public const float ShieldWidth = 16f;           //锥尖处的宽
        public const int ShieldSegments = 9;
        public const int ShieldFade = 8;
        public const float ShieldFlicker = 2f;          //像素
        public const float TipGlowSize = 70f;           //像素
        public static readonly Color WhiteGold = new(255, 244, 214);
        public static readonly Color Gold = new(255, 214, 120);
        public static readonly Color Ember = new(255, 120, 36);
        public static readonly Color Crimson = new(176, 40, 18);
        #endregion

        public int PlayerIndex;
        public bool Trail;
        public Vector2 Direction = Vector2.UnitX;
        /// <summary>焰盾强度,随冲刺减速收小</summary>
        public float Level = 1f;

        private bool ending;
        private int fadeTimer;
        private float flow;
        private float alpha = 1f;
        private readonly List<Vector2> points = new();
        private readonly List<Vector2> scratch = new();
        private StrokeStyle body;
        private StrokeStyle core;
        private StrokeStyle tongue;

        public override string Texture => CEUtils.WhiteTexPath;

        public static PRT_DaybreakAegisFlame Spawn(Player player, Vector2 direction, bool trail) {
            var flame = PRTLoader.NewParticle<PRT_DaybreakAegisFlame>(player.Center, Vector2.Zero, Color.White, 1f);
            if (flame == null) {
                return null;
            }
            flame.PlayerIndex = player.whoAmI;
            flame.Trail = trail;
            flame.Direction = direction;
            flame.RenderLayer = trail ? PRTRenderLayer.BeforePlayers : PRTRenderLayer.AfterPlayers;
            return flame;
        }

        public override void SetProperty() {
            ShouldKillWhenOffScreen = false;
            Lifetime = 600;
        }

        public void Feed(Player player, CEDashState state) {
            Direction = state.Direction;
            Level = 0.35f + 0.65f * (1f - state.Progress * state.Progress);
            if (!Trail) {
                return;
            }
            points.Add(player.Center - Direction * TrailBack);
            if (points.Count > TrailPoints) {
                points.RemoveAt(0);
            }
        }

        public void End() => ending = true;

        public override void AI() {
            Player player = Main.player[PlayerIndex];
            if (!player.active || player.dead) {
                ending = true;
            }
            Position = player.Center;
            Velocity = Vector2.Zero;
            flow += FlowSpeed;
            if (!ending) {
                return;
            }
            fadeTimer++;
            int fade = Trail ? TrailFade : ShieldFade;
            alpha = Math.Max(0f, 1f - fadeTimer / (float)fade);
            if (Trail && points.Count > 0) {
                points.RemoveAt(0);
            }
            if (fadeTimer >= fade) {
                Kill();
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch) {
            Texture2D tex = streakTex?.Value;
            if (tex == null || alpha <= 0f) {
                return false;
            }
            BuildStyles();
            if (Trail) {
                DrawTrail(spriteBatch, tex);
            }
            else {
                DrawShield(spriteBatch, tex);
            }
            return false;
        }

        private void BuildStyles() {
            if (body != null) {
                return;
            }
            body = new StrokeStyle {
                Parameterization = StrokeParameterization.PointIndex,
                UvMode = StrokeUvMode.Tile,
                TileLength = TileLength,
                Join = LineJoin.Round,
            };
            if (Trail) {
                //t 为 0 在尾端,1 在根部
                body.WidthFunction = t => TrailWidth / StreakBand * MathF.Pow(t, 0.8f);
                body.ColorFunction = (t, _) => Ramp(t) with { A = A(MathF.Pow(t, 1.1f) * 0.95f) };
            }
            else {
                //t 为 0 在锥尖,1 在锥翼末端
                body.WidthFunction = t => ShieldWidth / StreakBand * (1f - 0.75f * t) * Level;
                body.ColorFunction = (t, _) => Color.Lerp(WhiteGold, Ember, t) with { A = A((1f - MathF.Pow(t, 2.5f)) * Level) };
            }
            core = body.Clone();
            core.WidthScale = 0.4f;
            if (Trail) {
                core.ColorFunction = (t, _) => WhiteGold with { A = A(t * t) };
            }
            else {
                core.ColorFunction = (t, _) => Color.White with { A = A(MathF.Pow(1f - t, 1.5f) * Level) };
            }
            tongue = body.Clone();
            tongue.WidthFunction = t => TrailWidth * 0.35f / StreakBand * MathF.Pow(t, 1.2f);
            tongue.ColorFunction = (t, _) => Color.Lerp(Ember, Gold, t) with { A = A(MathF.Pow(t, 1.5f) * 0.8f) };
        }

        private byte A(float k) => (byte)(255 * Math.Clamp(k * alpha, 0f, 1f));

        //尾端暗红,中段余烬橙,根部淡金
        private static Color Ramp(float t) => t < 0.55f ? Color.Lerp(Crimson, Ember, t / 0.55f) : Color.Lerp(Ember, Gold, (t - 0.55f) / 0.45f);

        private void DrawTrail(SpriteBatch sb, Texture2D tex) {
            if (points.Count < 2) {
                return;
            }
            body.UvOffset = -flow;
            core.UvOffset = -flow * 1.3f;
            tongue.UvOffset = -flow * 1.6f;
            ReadOnlySpan<Vector2> span = CollectionsMarshal.AsSpan(points);
            Stroke(sb, tex, span, body, BlendState.NonPremultiplied);
            for (float tongueSide = -1f; tongueSide <= 1f; tongueSide += 2f) {
                scratch.Clear();
                for (int i = 0; i < points.Count; i++) {
                    Vector2 tangent = i < points.Count - 1 ? points[i + 1] - points[i] : points[i] - points[i - 1];
                    Vector2 normal = tangent.SafeNormalize(Direction).RotatedBy(MathHelper.PiOver2);
                    float t = i / (float)(points.Count - 1);
                    float spread = TrailWidth * TongueSpread + MathF.Sin(flow * 9f + i * 0.9f + tongueSide) * TongueWobble;
                    scratch.Add(points[i] + normal * tongueSide * spread * t);
                }
                Stroke(sb, tex, CollectionsMarshal.AsSpan(scratch), tongue, BlendState.NonPremultiplied);
            }
            Stroke(sb, tex, span, core, BlendState.Additive);
        }

        private void DrawShield(SpriteBatch sb, Texture2D tex) {
            Player player = Main.player[PlayerIndex];
            Vector2 center = player.Center + new Vector2(0f, player.gfxOffY);
            Vector2 side = Direction.RotatedBy(MathHelper.PiOver2);
            float reach = ShieldReach * (0.8f + 0.2f * Level);
            body.UvOffset = -flow;
            core.UvOffset = -flow * 1.4f;
            for (int s = -1; s <= 1; s += 2) {
                scratch.Clear();
                for (int i = 0; i <= ShieldSegments; i++) {
                    float u = i / (float)ShieldSegments;
                    float forward = MathHelper.Lerp(reach, -ShieldBack, u * u);
                    float lateral = ShieldHalfSpan * u + MathF.Sin(flow * 14f + u * 5f + s) * ShieldFlicker * u;
                    scratch.Add(center + Direction * forward + side * lateral * s);
                }
                ReadOnlySpan<Vector2> span = CollectionsMarshal.AsSpan(scratch);
                Stroke(sb, tex, span, body, BlendState.NonPremultiplied);
                Stroke(sb, tex, span, core, BlendState.Additive);
            }
            //锥尖的热点,AlphaBlend 批次里 A = 0 即叠加,批次结束时盖在描边上
            Texture2D glow = glowTex?.Value;
            if (glow != null) {
                Vector2 tip = center + Direction * reach - Main.screenPosition;
                float scale = TipGlowSize / (glow.Width * 0.44f);
                sb.Draw(glow, tip, null, (Gold with { A = 0 }) * (0.55f * Level * alpha), 0f, glow.Size() / 2f, scale, SpriteEffects.None, 0f);
            }
        }

        private static void Stroke(SpriteBatch sb, Texture2D tex, ReadOnlySpan<Vector2> span, StrokeStyle style, BlendState blend) {
            if (span.Length < 2) {
                return;
            }
            VectorRenderer.DrawStroke(span, style, new VectorDrawOptions(VectorSpace.World, null, tex) {
                Blend = blend,
                Sampler = SamplerState.LinearWrap,
                SpriteBatch = sb,
            });
        }
    }
}
