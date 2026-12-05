using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;
using VSlimeVfx = CalamityEntropy.Content.NPCs.VoidSlime.VSlimeVfx;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>一条预警线或射线:起止点、半宽、强度、色相偏移;Beam 为真走射线 pass,否则走预警线 pass</summary>
    public struct VSlimeLine
    {
        public Vector2 Start;
        public Vector2 End;
        public float HalfWidth;
        public float Intensity;
        public float Hue;
        public float Wobble;
        public bool Beam;
    }

    /// <summary>
    /// 合批绘制的弹幕基类:自己的 PreDraw 不画,由 VSlimeRenderer 统一开批次后分阶段调用
    /// 阶段顺序:着色器线(预警线与射线)→ 拖尾三角条 → 加法光层 → 默认批次的实体
    /// </summary>
    public abstract class VSlimeBatchedProjectile : VSlimeHostileProjectile
    {
        public override bool PreDraw(ref Color lightColor) => false;

        /// <summary>往 VSlimeTrail 里加三角条,不直接画</summary>
        internal virtual void AddTrail() {
        }

        /// <summary>批次是 Deferred + Additive,颜色用 GodDraw.Add</summary>
        internal virtual void DrawLight(SpriteBatch sb) {
        }

        /// <summary>批次是 Deferred + AlphaBlend</summary>
        internal virtual void DrawSolid(SpriteBatch sb) {
        }

        /// <summary>本帧要画的预警线或射线,没有返回 false</summary>
        internal virtual bool GetLine(out VSlimeLine line) {
            line = default;
            return false;
        }

        /// <summary>为真时进星系批次:Deferred + AlphaBlend + VSlimeGalaxy 着色器,颜色是编码过的参数</summary>
        internal virtual bool DrawsGalaxy => false;

        internal virtual void DrawGalaxy(SpriteBatch sb) {
        }

        /// <summary>离屏幕多远还要收进批次,长条和远处出生的弹幕调大</summary>
        internal virtual float CullMargin => 400f;
    }

    /// <summary>
    /// 拖尾合批:所有弹幕的渐细三角条拼进两个三角列表(柔光线一张、彩虹缎带一张),各一次 DrawUserPrimitives 画完
    /// 顶点是屏幕像素坐标,批次矩阵负责缩放;调用前须在 Immediate 批次里
    /// </summary>
    internal static class VSlimeTrail
    {
        private const int MaxPoints = 40;
        private static readonly Vector2[] pts = new Vector2[MaxPoints];
        private static readonly Vector2[] left = new Vector2[MaxPoints];
        private static readonly Vector2[] right = new Vector2[MaxPoints];
        private static readonly Color[] cols = new Color[MaxPoints];
        private static int n;

        private static ColoredVertex[] soft = new ColoredVertex[12288];
        private static int softCount;
        private static ColoredVertex[] ribbon = new ColoredVertex[3072];
        private static int ribbonCount;

        public static bool Pending => softCount >= 3 || ribbonCount >= 3;

        /// <summary>头是弹幕中心,往后接 oldPos 里非零的点,最多 max 个,返回点数</summary>
        public static int Gather(Projectile p, int max) {
            n = 0;
            pts[n++] = p.Center;
            Vector2 half = p.Size / 2f;
            for (int i = 0; i < p.oldPos.Length && n < max && n < MaxPoints; i++) {
                if (p.oldPos[i] == Vector2.Zero) {
                    break;
                }
                pts[n++] = p.oldPos[i] + half;
            }
            return n;
        }

        /// <summary>颜色从头到尾在两色间渐变并淡出</summary>
        public static void AddLerp(float width, Color head, Color tail, float intensity) {
            if (n < 2) {
                return;
            }
            for (int i = 0; i < n; i++) {
                float t = i / (float)(n - 1);
                cols[i] = GodDraw.Add(Color.Lerp(head, tail, t), intensity * (1f - t));
            }
            Emit(width, ref soft, ref softCount, false);
        }

        /// <summary>颜色沿尾巴扫过一段色相并淡出,whiten 是掺白的比例</summary>
        public static void AddRainbow(float width, float hue, float span, float intensity, float whiten = 0.25f) {
            if (n < 2) {
                return;
            }
            for (int i = 0; i < n; i++) {
                float t = i / (float)(n - 1);
                Color c = Color.Lerp(Main.hslToRgb(Frac(hue + span * t), 1f, 0.6f), Color.White, whiten * (1f - t));
                cols[i] = GodDraw.Add(c, intensity * (1f - t));
            }
            Emit(width, ref soft, ref softCount, false);
        }

        /// <summary>彩虹缎带:贴图是原版彩虹魔杖那条竖向色带,色带横跨缎带宽度</summary>
        public static void AddRibbon(float width, float intensity) {
            if (n < 2) {
                return;
            }
            for (int i = 0; i < n; i++) {
                float t = i / (float)(n - 1);
                cols[i] = GodDraw.Add(Color.White, intensity * (1f - t * t));
            }
            Emit(width, ref ribbon, ref ribbonCount, true);
        }

        private static float Frac(float v) => v - MathF.Floor(v);

        /// <summary>折线转三角列表:每个点按前后两点求法线,宽度从头到尾线性收到 0</summary>
        private static void Emit(float width, ref ColoredVertex[] buffer, ref int count, bool swapUv) {
            int need = count + (n - 1) * 6;
            if (buffer.Length < need) {
                Array.Resize(ref buffer, Math.Max(need, buffer.Length * 2));
            }
            Vector2 screen = Main.screenPosition;
            for (int i = 0; i < n; i++) {
                Vector2 along = i == 0 ? pts[0] - pts[1] : i == n - 1 ? pts[n - 2] - pts[n - 1] : pts[i - 1] - pts[i + 1];
                Vector2 normal = along.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2);
                float w = width * (1f - i / (float)(n - 1));
                left[i] = pts[i] - screen + normal * w;
                right[i] = pts[i] - screen - normal * w;
            }
            for (int i = 0; i < n - 1; i++) {
                float u0 = i / (float)(n - 1);
                float u1 = (i + 1) / (float)(n - 1);
                Write(buffer, ref count, left[i], cols[i], u0, 0f, swapUv);
                Write(buffer, ref count, right[i], cols[i], u0, 1f, swapUv);
                Write(buffer, ref count, left[i + 1], cols[i + 1], u1, 0f, swapUv);
                Write(buffer, ref count, right[i], cols[i], u0, 1f, swapUv);
                Write(buffer, ref count, right[i + 1], cols[i + 1], u1, 1f, swapUv);
                Write(buffer, ref count, left[i + 1], cols[i + 1], u1, 0f, swapUv);
            }
        }

        private static void Write(ColoredVertex[] buffer, ref int count, Vector2 pos, Color color, float u, float v, bool swapUv) {
            buffer[count++] = new ColoredVertex(pos, color, swapUv ? new Vector3(v, u, 1f) : new Vector3(u, v, 1f));
        }

        public static void Flush(Texture2D softTex, Texture2D ribbonTex) {
            GraphicsDevice gd = Main.instance.GraphicsDevice;
            if (softCount >= 3) {
                gd.Textures[0] = softTex;
                gd.DrawUserPrimitives(PrimitiveType.TriangleList, soft, 0, softCount / 3);
            }
            if (ribbonCount >= 3) {
                gd.Textures[0] = ribbonTex;
                gd.DrawUserPrimitives(PrimitiveType.TriangleList, ribbon, 0, ribbonCount / 3);
            }
            softCount = 0;
            ribbonCount = 0;
        }

        public static void Clear() {
            softCount = 0;
            ribbonCount = 0;
        }
    }

    /// <summary>
    /// 虚空史莱姆同屏上百发的弹幕集中画:辉星、星云箭矢、彗星、射线、被吸入的史莱姆、尾杀的星系等
    /// 物块画完后开固定的几个批次,每帧的切换次数不随弹幕数量增加;射线与预警线一条一条设 uniform,数量只有几十
    /// 星系最先画,压在其余弹幕底下
    /// </summary>
    public class VSlimeRenderer : ModSystem
    {
        private static readonly List<VSlimeBatchedProjectile> items = new();
        private static readonly List<VSlimeLine> warns = new();
        private static readonly List<VSlimeLine> beams = new();
        private static readonly Vector2[] linePts = new Vector2[2];
        private static Asset<Effect> beamEffect;
        private static Asset<Effect> galaxyEffect;
        private static Asset<Texture2D> galaxyNoise;
        private static Asset<Texture2D> ribbonTex;
        private static bool anyGalaxy;

        public override void PostDrawTiles() {
            if (Main.dedServ) {
                return;
            }
            Collect();
            if (items.Count == 0) {
                return;
            }
            SpriteBatch sb = Main.spriteBatch;
            Matrix matrix = Main.GameViewMatrix.TransformationMatrix;
            try {
                if (anyGalaxy) {
                    DrawGalaxies(sb, matrix);
                }
                if (warns.Count + beams.Count > 0) {
                    DrawLines(sb, matrix);
                }
                foreach (VSlimeBatchedProjectile p in items) {
                    p.AddTrail();
                }
                if (VSlimeTrail.Pending) {
                    //彩虹枪身后那条竖向色带(251 号 RainbowBack),横着铺满缎带的宽度
                    ribbonTex ??= ModContent.Request<Texture2D>("Terraria/Images/Projectile_" + Terraria.ID.ProjectileID.RainbowBack, AssetRequestMode.ImmediateLoad);
                    sb.Begin(SpriteSortMode.Immediate, BlendState.Additive, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, null, matrix);
                    VSlimeTrail.Flush(GodDraw.SoftLine, ribbonTex.Value);
                    sb.End();
                }
                sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, null, matrix);
                foreach (VSlimeBatchedProjectile p in items) {
                    p.DrawLight(sb);
                }
                sb.End();
                sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, RasterizerState.CullNone, null, matrix);
                foreach (VSlimeBatchedProjectile p in items) {
                    p.DrawSolid(sb);
                }
                sb.End();
            }
            finally {
                VSlimeTrail.Clear();
                items.Clear();
                warns.Clear();
                beams.Clear();
            }
        }

        private static void Collect() {
            items.Clear();
            warns.Clear();
            beams.Clear();
            anyGalaxy = false;
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.ModProjectile is not VSlimeBatchedProjectile b) {
                    continue;
                }
                float m = b.CullMargin;
                if (p.Center.X < Main.screenPosition.X - m || p.Center.X > Main.screenPosition.X + Main.screenWidth + m
                    || p.Center.Y < Main.screenPosition.Y - m || p.Center.Y > Main.screenPosition.Y + Main.screenHeight + m) {
                    continue;
                }
                items.Add(b);
                anyGalaxy |= b.DrawsGalaxy;
                if (b.GetLine(out VSlimeLine line) && line.Intensity > 0.005f) {
                    (line.Beam ? beams : warns).Add(line);
                }
            }
        }

        /// <summary>全部星系一个 Deferred 批次;噪声绑 s1,End 时才真正落笔,所以在 End 之前绑;着色器缺失时不画</summary>
        private static void DrawGalaxies(SpriteBatch sb, Matrix matrix) {
            galaxyEffect ??= ModContent.Request<Effect>("CalamityEntropy/Assets/Effects/VSlimeGalaxy", AssetRequestMode.ImmediateLoad);
            galaxyNoise ??= ModContent.Request<Texture2D>("CalamityEntropy/Content/NPCs/SunMoonGods/Sage/Fx/SageFogNoise", AssetRequestMode.ImmediateLoad);
            Effect fx = galaxyEffect.Value;
            if (fx == null) {
                return;
            }
            GraphicsDevice gd = Main.instance.GraphicsDevice;
            fx.Parameters["uGalaxy"]?.SetValue(new Vector4(Main.GlobalTimeWrappedHourly, 0f, 0f, 0f));
            sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, fx, matrix);
            foreach (VSlimeBatchedProjectile p in items) {
                if (p.DrawsGalaxy) {
                    p.DrawGalaxy(sb);
                }
            }
            gd.Textures[1] = galaxyNoise.Value;
            gd.SamplerStates[1] = SamplerState.LinearWrap;
            sb.End();
            gd.Textures[1] = null;
        }

        /// <summary>预警线与射线:同一个着色器两个 technique,每条线重设 uniform 再画;着色器缺失时退回柔光线</summary>
        private static void DrawLines(SpriteBatch sb, Matrix matrix) {
            beamEffect ??= ModContent.Request<Effect>("CalamityEntropy/Assets/Effects/VSlimeRainbowBeam", AssetRequestMode.ImmediateLoad);
            Effect fx = beamEffect.Value;
            if (fx == null) {
                sb.Begin(SpriteSortMode.Immediate, BlendState.Additive, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, null, matrix);
                foreach (VSlimeLine l in warns) {
                    GodDraw.Line(l.Start, l.End, l.HalfWidth, GodDraw.Add(VSlimeVfx.Lavender, l.Intensity), 0.05f);
                }
                foreach (VSlimeLine l in beams) {
                    GodDraw.Line(l.Start, l.End, l.HalfWidth, GodDraw.Add(Color.White, l.Intensity), 0.05f);
                }
                sb.End();
                return;
            }
            float time = Main.GlobalTimeWrappedHourly;
            sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, fx, matrix);
            fx.CurrentTechnique = fx.Techniques["Warn"];
            foreach (VSlimeLine l in warns) {
                DrawOne(fx, l, time);
            }
            fx.CurrentTechnique = fx.Techniques["Beam"];
            foreach (VSlimeLine l in beams) {
                DrawOne(fx, l, time);
            }
            sb.End();
        }

        private static void DrawOne(Effect fx, VSlimeLine l, float time) {
            float length = Vector2.Distance(l.Start, l.End);
            if (length < 2f) {
                return;
            }
            fx.Parameters["uBeam"]?.SetValue(new Vector4(time, length, l.Wobble, l.Hue));
            fx.CurrentTechnique.Passes[0].Apply();
            linePts[0] = l.Start;
            linePts[1] = l.End;
            float half = l.HalfWidth;
            Color color = Color.White * MathHelper.Clamp(l.Intensity, 0f, 1f);
            GodDraw.Strip(CEUtils.pixelTex, linePts, _ => half, _ => color);
        }
    }

}
