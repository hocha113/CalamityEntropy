using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;

namespace CalamityEntropy.Content.Particles
{
    public class PRT_ShadeDashParticle : BasePRT
    {
        public bool Glow = true;
        //左右轨迹点,不启用对象池防残留脏轨迹
        public List<Vector2> odpl = new List<Vector2>();
        public List<Vector2> odpr = new List<Vector2>();
        public float c = Main.rand.NextFloat() * MathHelper.TwoPi;
        public Color c1 = new Color(40, 40, 40, 255);
        public Color c2 = new Color(0, 0, 0, 255);
        public int TL = 160;
        public int dir = Main.rand.NextBool() ? 1 : -1;

        public override string Texture => "CalamityEntropy/Content/Particles/ShadeDashParticle";

        public PRT_ShadeDashParticle Configure(float opacity, bool glow, PRTDrawModeEnum mode,
            float rotation = 0f, int lifetime = -1) {
            Opacity = opacity;
            Glow = glow;
            PRTDrawMode = mode;
            Rotation = rotation;
            if (lifetime > 0)
                Lifetime = lifetime;
            return this;
        }

        public override void SetProperty() {
            ShouldKillWhenOffScreen = false;
            if (Lifetime <= 0)
                Lifetime = 14;
        }

        //AI 内手动更新位置,禁用基类位移
        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            //首帧 Time 已自增为 1,改用 odpl 为空判首帧
            bool firstTick = odpl.Count == 0;
            if (firstTick) {
                Rotation = Velocity.ToRotation();
                Lifetime += 8;
            }
            int ac = firstTick ? 8 : 1;
            for (int i = 0; i < ac; i++) {
                Position += Velocity;
                Opacity = 1f - LifetimeCompletion;
                Velocity = Rotation.ToRotationVector2() * Velocity.Length();
                Rotation += (float)Math.Sin(c) * 0.065f;
                Velocity *= 0.98f;
                c += 0.46f;
                odpl.Insert(0, Position + Velocity.RotatedBy(MathHelper.PiOver2).normalize() * Scale * 13);
                odpr.Insert(0, Position - Velocity.RotatedBy(MathHelper.PiOver2).normalize() * Scale * 13);
                if (odpl.Count > TL) {
                    odpl.RemoveAt(odpl.Count - 1);
                    odpr.RemoveAt(odpr.Count - 1);
                }
            }
        }

        public override bool PreDraw(SpriteBatch sb) {
            Texture2D trail = PRTSharedAssets.ShadeDashParticle.Value;
            List<ColoredVertex> ve = new List<ColoredVertex>();
            //左右轨组装为 TriangleStrip(图元数=ve.Count-2)
            for (int i = 0; i < odpr.Count; i++) {
                Color b = new Color(220, 200, 255);
                ve.Add(new ColoredVertex(odpl[i] - Main.screenPosition, new Vector3(i / ((float)odpl.Count - 1), 1, 1), b));
                ve.Add(new ColoredVertex(odpr[i] - Main.screenPosition, new Vector3(i / ((float)odpr.Count - 1), 0, 1), b));
            }
            if (ve.Count >= 3) {
                var gd = Main.graphics.GraphicsDevice;
                Effect shader = PRTSharedAssets.ShadeDashParticleShader.Value;
                sb.End();
                shader.Parameters["color1"].SetValue(c1.ToVector4());
                shader.Parameters["color2"].SetValue(c2.ToVector4());
                shader.Parameters["alpha"].SetValue(1f - LifetimeCompletion);
                sb.Begin(SpriteSortMode.Immediate, BlendState.NonPremultiplied, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, shader, Main.GameViewMatrix.TransformationMatrix);
                shader.CurrentTechnique.Passes["EffectPass"].Apply();
                gd.Textures[0] = trail;
                gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, ve.ToArray(), 0, ve.Count - 2);
                sb.End();
                //恢复 PRT 批次
                PRTLoader.BeginDrawingWithMode(PRTDrawMode, sb);
            }
            return false;
        }
    }


}
