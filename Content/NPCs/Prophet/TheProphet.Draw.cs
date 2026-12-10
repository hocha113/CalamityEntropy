using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.NPCs.Prophet.Core;
using InnoVault.Rigs2D.Runtime;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Prophet
{
    /// <summary>netOffset 已清零,骨架根按 Center 推进</summary>
    public partial class TheProphet
    {
        //贴图由 Rigs2D 骨架(Assets/Rigs/Prophet.rig.json)持有

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
            if (!RigReady) {
                return false;
            }
            if (Main.zenithWorld) {
                //天顶世界骨架仅绘翅与尾,本体由旧巡洋舰绘制
                DrawRig(spriteBatch);
                return zenithAI.PreDraw(NPC, spriteBatch, screenPos, drawColor);
            }
            Draw();
            return false;
        }

        public void Draw() {
            if (Main.zenithWorld) {
                spawnAnm = 0;
            }
            if (spawnAnm < ProphetDirector.SpawnAnimDrawFrames) {
                DrawRig(Main.spriteBatch);
            }
            if (spawnAnm > 0) {
                float a = (float)Math.Sin(spawnAnm / 120f * MathHelper.Pi);
                Main.spriteBatch.End();

                Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Additive, SamplerState.LinearWrap, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
                {
                    List<ColoredVertex> ve = new List<ColoredVertex>();
                    List<Vector2> points = GP(0);
                    List<Vector2> pointsOutside = GP(360 * a);
                    int i;
                    for (i = 0; i < points.Count; i++) {
                        ve.Add(new ColoredVertex(NPC.Center - Main.screenPosition + points[i],
                        new Vector3((float)i / points.Count, 1, 0.9f),
                              Color.SkyBlue * a));
                        ve.Add(new ColoredVertex(NPC.Center - Main.screenPosition + pointsOutside[i],
                              new Vector3((float)i / points.Count, 0, 0.9f),
                              Color.SkyBlue * a));

                    }
                    GraphicsDevice gd = Main.graphics.GraphicsDevice;
                    if (ve.Count >= 3) {
                        Texture2D tx = CEExtraAssets.AbyssalCircle2;
                        gd.Textures[0] = tx;
                        gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, ve.ToArray(), 0, ve.Count - 2);
                    }
                }
                {
                    List<ColoredVertex> ve = new List<ColoredVertex>();
                    List<Vector2> points = GP(0, -1);
                    List<Vector2> pointsOutside = GP(420 * a, -1);
                    int i;
                    for (i = 0; i < points.Count; i++) {
                        ve.Add(new ColoredVertex(NPC.Center - Main.screenPosition + points[i],
                              new Vector3((float)i / points.Count, 1, 0.9f),
                              Color.White * a));
                        ve.Add(new ColoredVertex(NPC.Center - Main.screenPosition + pointsOutside[i],
                              new Vector3((float)i / points.Count, 0, 0.9f),
                              Color.White * a));

                    }
                    GraphicsDevice gd = Main.graphics.GraphicsDevice;
                    if (ve.Count >= 3) {
                        Texture2D tx = CEExtraAssets.AbyssalCircle2;
                        gd.Textures[0] = tx;
                        gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, ve.ToArray(), 0, ve.Count - 2);
                    }
                }
                {
                    List<ColoredVertex> ve = new List<ColoredVertex>();
                    List<Vector2> points = GP(0, 0.6f);
                    List<Vector2> pointsOutside = GP(420 * a, -1);
                    int i;
                    for (i = 0; i < points.Count; i++) {
                        ve.Add(new ColoredVertex(NPC.Center - Main.screenPosition + points[i],
                              new Vector3((float)i / points.Count, 1, 0.9f),
                              Color.SkyBlue * a));
                        ve.Add(new ColoredVertex(NPC.Center - Main.screenPosition + pointsOutside[i],
                              new Vector3((float)i / points.Count, 0, 0.9f),
                              Color.SkyBlue * a));

                    }
                    GraphicsDevice gd = Main.graphics.GraphicsDevice;
                    if (ve.Count >= 3) {
                        Texture2D tx = CEExtraAssets.AbyssalCircle2;
                        gd.Textures[0] = tx;
                        gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, ve.ToArray(), 0, ve.Count - 2);
                    }
                }
                Main.spriteBatch.End();
                Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.AnisotropicClamp, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);

            }
        }

        /// <summary>绘制骨架(尾带、尾环、内翅、外翅、本体)</summary>
        private void DrawRig(SpriteBatch spriteBatch) {
            Rig2DDrawContext ctx = Rig2DDrawContext.World().Flat(Color.White);
            Rig2DRenderer.DrawAll(spriteBatch, rig, in ctx);
        }

        /// <summary>生成出生光环采样点(61点),c 控制转速与方向</summary>
        public List<Vector2> GP(float distAdd = 0, float c = 1) {
            float dist = distAdd;
            List<Vector2> points = new List<Vector2>();
            for (int i = 0; i <= 60; i++) {
                points.Add(new Vector2(dist, 0).RotatedBy(MathHelper.ToRadians(i * 6 - 80 * c * Main.GlobalTimeWrappedHourly)));
            }
            return points;
        }
    }
}
