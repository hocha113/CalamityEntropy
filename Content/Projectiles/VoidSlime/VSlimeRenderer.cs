using CalamityEntropy.Assets.Register;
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
    /// <summary>预警线或射线数据(Beam为true走射线pass)</summary>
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

    /// <summary>合批弹幕基类(VSlimeRenderer按星系/射线/黑束/拖尾/光层/实体分批绘制)</summary>
    public abstract class VSlimeBatchedProjectile : VSlimeHostileProjectile
    {
        public override bool PreDraw(ref Color lightColor) => false;

        /// <summary>追加拖尾三角条(不直接绘制)</summary>
        internal virtual void AddTrail() {
        }

        /// <summary>Deferred+Additive光层(颜色用GodDraw.Add)</summary>
        internal virtual void DrawLight(SpriteBatch sb) {
        }

        /// <summary>Deferred+AlphaBlend实体层</summary>
        internal virtual void DrawSolid(SpriteBatch sb) {
        }

        /// <summary>提供本帧预警线或射线(无则false)</summary>
        internal virtual bool GetLine(out VSlimeLine line) {
            line = default;
            return false;
        }

        /// <summary>登记黑芯射线(不直接绘制)</summary>
        internal virtual void QueueDarkBeam() {
        }

        /// <summary>true时进入VSlimeGalaxy星系批次</summary>
        internal virtual bool DrawsGalaxy => false;

        internal virtual void DrawGalaxy(SpriteBatch sb) {
        }

        /// <summary>屏幕裁剪外扩边距(px)</summary>
        internal virtual float CullMargin => 400f;
    }

    /// <summary>
    /// 拖尾合批(柔光线与彩虹缎带各一次DrawUserPrimitives)
    /// 顶点为屏幕像素坐标,调用前须处于Immediate批次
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

        /// <summary>收集中心与非零oldPos(最多max个)</summary>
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

        /// <summary>两色渐变淡出拖尾</summary>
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

        /// <summary>彩虹渐变淡出拖尾(whiten为掺白比例)</summary>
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

        /// <summary>彩虹魔杖色带拖尾</summary>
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

        /// <summary>折线展开为头宽尾尖三角列表</summary>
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

    /// <summary>虚空史莱姆弹幕合批绘制(PostDrawTiles固定批次,星系最先)</summary>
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
        private const float DarkBeamSeed = 0.61f; //同屏黑芯射线共用湍流种子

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
                    p.QueueDarkBeam();
                }
                if (VSlimeDarkBeam.Pending) {
                    sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, RasterizerState.CullNone, null, matrix);
                    VSlimeDarkBeam.Flush(DarkBeamSeed);
                    sb.End();
                }
                foreach (VSlimeBatchedProjectile p in items) {
                    p.AddTrail();
                }
                if (VSlimeTrail.Pending) {
                    //彩虹枪竖向色带(RainbowBack)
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
                VSlimeDarkBeam.Clear();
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

        /// <summary>单批次绘制全部星系(End前绑s1噪声,缺着色器跳过)</summary>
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

        /// <summary>预警线与射线(同着色器双technique,缺着色器退回柔光线)</summary>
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
            if (beams.Count > 0) {
                DrawStreaks(sb, matrix, time);
            }
        }

        private const float StreakWidth = 1.2f; //流光宽度倍率
        private const float CoreWidth = 0.42f;
        private const float StreakRepeat = 520f; //重复长(px)
        private const float CoreRepeat = 380f;
        private const float StreakScroll = 2f; //滚速
        private const float CoreScroll = 3f;
        private static readonly Vector2[] streakPts = new Vector2[2];

        /// <summary>射线顶层双流光(LinearWrap背衬彩虹+反向白芯)</summary>
        private static void DrawStreaks(SpriteBatch sb, Matrix matrix, float time) {
            Texture2D backing = CEExtraAssets.MegaStreakBacking2 ?? GodDraw.SoftLine;
            Texture2D core = CEExtraAssets.EternityStreak ?? GodDraw.SoftLine;
            sb.Begin(SpriteSortMode.Immediate, BlendState.Additive, SamplerState.LinearWrap, DepthStencilState.None, RasterizerState.CullNone, null, matrix);
            foreach (VSlimeLine l in beams) {
                float length = Vector2.Distance(l.Start, l.End);
                if (length < 2f) {
                    continue;
                }
                streakPts[0] = l.Start;
                streakPts[1] = l.End;
                float k = MathHelper.Clamp(l.Intensity, 0f, 1f);
                float hue = l.Hue + time * 0.2f;
                Color tint = Main.hslToRgb(hue - MathF.Floor(hue), 1f, 0.65f);
                float half = l.HalfWidth;
                float u = time * StreakScroll;
                GodDraw.Strip(backing, streakPts, _ => half * StreakWidth, _ => GodDraw.Add(tint, 0.45f * k), -u, length / StreakRepeat - u);
                float c = time * CoreScroll;
                GodDraw.Strip(core, streakPts, _ => half * CoreWidth, _ => GodDraw.Add(Color.White, 0.6f * k), c, length / CoreRepeat + c);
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
