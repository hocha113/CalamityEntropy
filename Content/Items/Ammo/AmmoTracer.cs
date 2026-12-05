using InnoVault;
using InnoVault.Vectors;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Terraria;
using Terraria.GameContent;

namespace CalamityEntropy.Content.Items.Ammo
{
    /// <summary>
    /// 弹药曳光:每次更新记一个点,画成尾细头粗的两层描边(真透明本体走 NonPremultiplied,白热芯走 Additive)
    /// 命中或撞墙后调 <see cref="Collapse"/>:不再加点,尾部按进度逐点删掉,曳光缩回命中点;<see cref="Gone"/> 之后由调用方结束弹幕
    /// </summary>
    public sealed class AmmoTracer
    {
        [VaultLoaden("CalamityEntropy/Assets/Extra/Streak1w")]
        private static Asset<Texture2D> streakTex;

        //原版纺锤光 Extra_98 的可见长宽(缩放 1 时),像素
        private const float SpindleVisibleLength = 41f;
        private const float SpindleVisibleWidth = 20f;

        private readonly List<Vector2> points = new();
        private readonly int capacity;
        private readonly StrokeStyle bodyStyle;
        private readonly StrokeStyle coreStyle;
        private int collapseTotal;
        private int collapseTicks;
        private int collapseStart;

        /// <summary>本体全宽,像素</summary>
        public float Width;
        public Color BodyColor;
        public Color CoreColor = Color.White;
        public float Opacity = 1f;
        public bool Collapsing => collapseTotal > 0;
        public bool Gone => Collapsing && points.Count < 2;
        public int Count => points.Count;

        public AmmoTracer(int capacity, float width, Color bodyColor) {
            this.capacity = Math.Max(capacity, 2);
            Width = width;
            BodyColor = bodyColor;
            bodyStyle = new StrokeStyle {
                Parameterization = StrokeParameterization.PointIndex,
                WidthFunction = t => Width * (0.12f + 0.88f * MathF.Pow(t, 0.7f)),
                ColorFunction = (t, _) => BodyColor with { A = Alpha(MathF.Pow(t, 1.4f)) },
                UvMode = StrokeUvMode.Stretch,
                Join = LineJoin.Round,
                EndCap = LineCap.Round,
            };
            coreStyle = bodyStyle.Clone();
            coreStyle.WidthScale = 0.36f;
            coreStyle.ColorFunction = (t, _) => CoreColor with { A = Alpha(t * t) };
        }

        private byte Alpha(float k) => (byte)(255 * Math.Clamp(k * Opacity, 0f, 1f));

        public void Push(Vector2 point) {
            if (Collapsing) {
                return;
            }
            points.Add(point);
            if (points.Count > capacity) {
                points.RemoveAt(0);
            }
        }

        /// <summary>从新到旧删掉沿 forward 越过 point 的点;远端客户端的弹幕在同步包到达前会多飞一段</summary>
        public void TrimBeyond(Vector2 point, Vector2 forward) {
            while (points.Count > 0 && Vector2.Dot(points[^1] - point, forward) > 0f) {
                points.RemoveAt(points.Count - 1);
            }
        }

        /// <summary>开始收束,end 是命中点,frames 是缩完所需的 <see cref="UpdateCollapse"/> 次数;forward 非零时先删掉越过命中点的点</summary>
        public void Collapse(Vector2 end, int frames, Vector2 forward = default) {
            if (Collapsing) {
                return;
            }
            if (forward != Vector2.Zero) {
                TrimBeyond(end, forward);
            }
            if (points.Count == 0 || Vector2.DistanceSquared(points[^1], end) > 1f) {
                points.Add(end);
            }
            collapseTotal = Math.Max(1, frames);
            collapseTicks = 0;
            collapseStart = points.Count;
        }

        public void UpdateCollapse() {
            if (!Collapsing) {
                return;
            }
            collapseTicks++;
            int keep = (int)MathF.Ceiling(collapseStart * (1f - collapseTicks / (float)collapseTotal));
            while (points.Count > Math.Max(keep, 0)) {
                points.RemoveAt(0);
            }
        }

        /// <summary>head 是弹幕当前位置:记录的点停在每次更新的起点,画的时候临时接上,收束中忽略</summary>
        public void Draw(Vector2? head = null) {
            Texture2D tex = streakTex?.Value;
            if (tex == null) {
                return;
            }
            bool live = head.HasValue && !Collapsing && points.Count > 0 && Vector2.DistanceSquared(points[^1], head.Value) > 0.25f;
            if (live) {
                points.Add(head.Value);
            }
            try {
                if (points.Count < 2) {
                    return;
                }
                ReadOnlySpan<Vector2> span = CollectionsMarshal.AsSpan(points);
                VectorRenderer.DrawStroke(span, bodyStyle, new VectorDrawOptions(VectorSpace.World, null, tex) {
                    Blend = BlendState.NonPremultiplied,
                    Sampler = SamplerState.LinearClamp,
                    SpriteBatch = Main.spriteBatch,
                });
                VectorRenderer.DrawStroke(span, coreStyle, new VectorDrawOptions(VectorSpace.World, null, tex) {
                    Blend = BlendState.Additive,
                    Sampler = SamplerState.LinearClamp,
                    SpriteBatch = Main.spriteBatch,
                });
            }
            finally {
                if (live) {
                    points.RemoveAt(points.Count - 1);
                }
            }
        }

        /// <summary>
        /// 弹头:原版纺锤光 Extra_98 沿飞行方向摆放,外层以不透明色画实体,内层白色 A = 0 加亮;在 AlphaBlend 批次里调用
        /// Extra_98 是预乘贴图,A 大于 0 才能在亮背景上压得住
        /// </summary>
        public static void DrawHead(Vector2 worldPos, float rotation, Color color, float length, float width, float opacity) {
            if (opacity <= 0f) {
                return;
            }
            Texture2D spindle = TextureAssets.Extra[98].Value;
            Vector2 origin = spindle.Size() / 2f;
            Vector2 pos = worldPos - Main.screenPosition;
            float rot = rotation + MathHelper.PiOver2;
            Vector2 scale = new(width / SpindleVisibleWidth, length / SpindleVisibleLength);
            Main.spriteBatch.Draw(spindle, pos, null, color * opacity, rot, origin, scale, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(spindle, pos, null, (Color.White with { A = 0 }) * opacity, rot, origin, scale * new Vector2(0.5f, 0.7f), SpriteEffects.None, 0f);
        }
    }
}
