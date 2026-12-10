using CalamityEntropy.Assets.Register;
using CalamityEntropy.Core.Graphics;
using InnoVault.Rigs2D.Runtime;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using Terraria;

namespace CalamityEntropy.Content.NPCs.LuminarisMoth
{
    /// <summary>月华之蛾绘制层:Rigs2D 尾带与本体、流光着色器及四层尾迹</summary>
    public partial class Luminaris
    {
        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
            if (!BodyRigReady) {
                return false;
            }

            List<Vector2> trail = Context?.Trail;
            int afterImageTime = Context?.AfterImageTime ?? 0;
            List<Vector2> afterImagePoints = new List<Vector2>();
            if (afterImageTime > 0 && trail != null && trail.Count > 8) {
                for (int i = trail.Count - 1; i > trail.Count / 2; i--) {
                    for (float j = 0; j < 1; j += 0.2f) {
                        afterImagePoints.Add(Vector2.Lerp(trail[i], trail[i - 1], j));
                    }
                }
                for (int i = 0; i < afterImagePoints.Count; i++) {
                    DrawMyself(afterImagePoints[i], Color.White * (1 - ((i + 1f) / afterImagePoints.Count)) * 0.16f * (afterImageTime / 16f), true);
                }
            }

            DrawMyself(NPC.Center, Color.White);

            return false;
        }

        //绘制整副骨架:先尾带(层 0~1),再本体(层 10,非残影叠 EnchantedPass)
        public void DrawMyself(Vector2 pos, Color color, bool afterImage = false) {
            Rig2DDrawContext ctx = Rig2DDrawContext.World().Flat(color, NPC.Opacity);
            ctx.ViewOffset = Main.screenPosition - (pos - NPC.Center);
            Rig2DRibbonRenderer.Draw(Main.spriteBatch, rig, in ctx);

            int phase = Context?.Phase ?? 1;
            if (!afterImage) {
                Asset<Texture2D> textured = CEExtraAssets.EnchantedAsset;
                Effect shader = CEEffectAssets.Transform3;
                shader.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly * 0.2f);
                shader.Parameters["color"].SetValue((phase == 1 ? new Color(0, 190, 250, 255) : new Color(160, 80, 255, 255)).ToVector4());
                shader.Parameters["strength"].SetValue(phase == 1 ? 0.2f : 1f);

                shader.CurrentTechnique.Passes["EnchantedPass"].Apply();
                Main.instance.GraphicsDevice.Textures[1] = textured.Value;
                Main.spriteBatch.End();
                Main.spriteBatch.Begin(0, Main.spriteBatch.GraphicsDevice.BlendState, Main.spriteBatch.GraphicsDevice.SamplerStates[0], Main.spriteBatch.GraphicsDevice.DepthStencilState, Main.spriteBatch.GraphicsDevice.RasterizerState, shader, Main.Transform);
            }
            Rig2DDrawContext bodyCtx = ctx.Layers(10, 10);
            Rig2DRenderer.Draw(Main.spriteBatch, rig, in bodyCtx);

            if (!afterImage) {
                Main.spriteBatch.UseBlendState(BlendState.Additive);
                float starX = 1f + (float)Math.Cos(Main.GlobalTimeWrappedHourly * 26) * 0.4f;
                Vector2 starScale = new Vector2(starX, starX) * (1 + (Context?.MegaTrail ?? 0f) * 1.6f);
                Texture2D texStar = CEExtraAssets.StarTexture_White;
                Main.spriteBatch.Draw(texStar, pos - Main.screenPosition, null, Color.LightBlue * (color.A / 255f) * NPC.Opacity, 0, texStar.Size() * 0.5f, new Vector2(1f, 0.8f * 0.7f) * starScale * NPC.scale * 0.74f, SpriteEffects.None, 0);
                Main.spriteBatch.Draw(texStar, pos - Main.screenPosition, null, Color.LightBlue * (color.A / 255f) * NPC.Opacity, 0, texStar.Size() * 0.5f, new Vector2(0.8f, 1f * 0.7f) * starScale * NPC.scale * 0.74f, SpriteEffects.None, 0);
                Main.spriteBatch.ExitShaderRegion();
                drawT();
            }
        }

        //绘制四层尾迹(临时首尾配对补当前 Center 以衔接本体)
        public void drawT() {
            List<Vector2> odp = Context?.Trail;
            if (odp == null) {
                return;
            }
            Main.spriteBatch.End();
            Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Additive, SamplerState.LinearWrap, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);

            GraphicsDevice gd = Main.graphics.GraphicsDevice;
            odp.Add(NPC.Center);
            if (odp.Count > 2) {
                {
                    List<ColoredVertex> ve = new List<ColoredVertex>();
                    Color b = Color.SkyBlue * NPC.Opacity;

                    float a = 0;
                    for (int i = 1; i < odp.Count; i++) {
                        a += 1f / (float)odp.Count;

                        ve.Add(new ColoredVertex(odp[i] - Main.screenPosition + (odp[i] - odp[i - 1]).ToRotation().ToRotationVector2().RotatedBy(MathHelper.ToRadians(90)) * 20 * ((i - 1f) / (odp.Count - 2f)),
                              new Vector3((float)(i + 1) / odp.Count + Main.GlobalTimeWrappedHourly, 1, 1),
                            b * a));
                        ve.Add(new ColoredVertex(odp[i] - Main.screenPosition + (odp[i] - odp[i - 1]).ToRotation().ToRotationVector2().RotatedBy(MathHelper.ToRadians(-90)) * 20 * ((i - 1f) / (odp.Count - 2f)),
                              new Vector3((float)(i + 1) / odp.Count + Main.GlobalTimeWrappedHourly, 0, 1),
                              b * a));
                    }

                    if (ve.Count >= 3) {
                        Texture2D tx = CEExtraAssets.MegaStreakBacking2;
                        gd.Textures[0] = tx;
                        gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, ve.ToArray(), 0, ve.Count - 2);
                    }
                }
                {
                    List<ColoredVertex> ve = new List<ColoredVertex>();
                    Color b = Color.White * NPC.Opacity;

                    float a = 0;
                    for (int i = 1; i < odp.Count; i++) {
                        a += 1f / (float)odp.Count;

                        ve.Add(new ColoredVertex(odp[i] - Main.screenPosition + (odp[i] - odp[i - 1]).ToRotation().ToRotationVector2().RotatedBy(MathHelper.ToRadians(90)) * 16 * ((i - 1f) / (odp.Count - 2f)),
                              new Vector3((float)(i + 1) / odp.Count + Main.GlobalTimeWrappedHourly, 1, 1),
                            b * a));
                        ve.Add(new ColoredVertex(odp[i] - Main.screenPosition + (odp[i] - odp[i - 1]).ToRotation().ToRotationVector2().RotatedBy(MathHelper.ToRadians(-90)) * 16 * ((i - 1f) / (odp.Count - 2f)),
                              new Vector3((float)(i + 1) / odp.Count + Main.GlobalTimeWrappedHourly, 0, 1),
                              b * a));
                    }

                    if (ve.Count >= 3) {
                        Texture2D tx = CEExtraAssets.Streak1;
                        gd.Textures[0] = tx;
                        gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, ve.ToArray(), 0, ve.Count - 2);
                    }
                }
                if ((Context?.MegaTrail ?? 0f) > 0) {
                    float megaTrail = Context.MegaTrail;
                    {
                        List<ColoredVertex> ve = new List<ColoredVertex>();
                        Color b = Color.SkyBlue * NPC.Opacity * megaTrail;
                        var ptd = CEUtils.WrapPoints(odp, 5);
                        float a = 0;
                        for (int i = 1; i < ptd.Count; i++) {
                            a += 1f / (float)ptd.Count;
                            ve.Add(new ColoredVertex(ptd[i] - Main.screenPosition + (ptd[i] - ptd[i - 1]).ToRotation().ToRotationVector2().RotatedBy(MathHelper.ToRadians(90)) * 70 * ((i - 1f) / (ptd.Count - 2f)),
                                  new Vector3((float)(i + 1) / ptd.Count + Main.GlobalTimeWrappedHourly, 1, 1),
                                b * a));
                            ve.Add(new ColoredVertex(ptd[i] - Main.screenPosition + (ptd[i] - ptd[i - 1]).ToRotation().ToRotationVector2().RotatedBy(MathHelper.ToRadians(-90)) * 70 * ((i - 1f) / (ptd.Count - 2f)),
                                  new Vector3((float)(i + 1) / ptd.Count + Main.GlobalTimeWrappedHourly, 0, 1),
                                  b * a));
                        }

                        if (ve.Count >= 3) {
                            Texture2D tx = CEExtraAssets.MegaStreakInner;
                            gd.Textures[0] = tx;
                            gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, ve.ToArray(), 0, ve.Count - 2);
                        }
                    }
                    {
                        List<ColoredVertex> ve = new List<ColoredVertex>();
                        Color b = Color.White * NPC.Opacity * megaTrail;
                        var ptd = CEUtils.WrapPoints(odp, 5);
                        float a = 0;
                        for (int i = 1; i < ptd.Count; i++) {
                            a += 1f / (float)ptd.Count;
                            ve.Add(new ColoredVertex(ptd[i] - Main.screenPosition + (ptd[i] - ptd[i - 1]).ToRotation().ToRotationVector2().RotatedBy(MathHelper.ToRadians(90)) * 64 * ((i - 1f) / (ptd.Count - 2f)),
                                  new Vector3((float)(i + 1) / ptd.Count + Main.GlobalTimeWrappedHourly, 1, 1),
                                b * a));
                            ve.Add(new ColoredVertex(ptd[i] - Main.screenPosition + (ptd[i] - ptd[i - 1]).ToRotation().ToRotationVector2().RotatedBy(MathHelper.ToRadians(-90)) * 64 * ((i - 1f) / (ptd.Count - 2f)),
                                  new Vector3((float)(i + 1) / ptd.Count + Main.GlobalTimeWrappedHourly, 0, 1),
                                  b * a));
                        }

                        if (ve.Count >= 3) {
                            Texture2D tx = CEExtraAssets.Streak2;
                            gd.Textures[0] = tx;
                            gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, ve.ToArray(), 0, ve.Count - 2);
                        }
                    }
                }
            }
            odp.RemoveAt(odp.Count - 1);
            Main.spriteBatch.End();
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
        }

    }
}
