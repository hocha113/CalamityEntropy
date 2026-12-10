using CalamityEntropy.Common;
using CalamityEntropy.Content.NPCs.Acropolis.Core;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Content.Particles.CalamityPorts;
using CalamityEntropy.Core.Graphics;
using InnoVault;
using InnoVault.PRT;
using InnoVault.Rigs2D.Runtime;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace CalamityEntropy.Content.NPCs.Acropolis
{
    /// <summary>卫城机器绘制与死亡粒子表现</summary>
    public partial class AcropolisMachine
    {
        [VaultLoaden("CalamityEntropy/Content/NPCs/Acropolis/HarpoonOutline")]
        internal static Asset<Texture2D> harpoonOutlineTex;
        [VaultLoaden("CalamityEntropy/Content/NPCs/Acropolis/Harpoon")]
        private static Asset<Texture2D> harpoonTex;
        [VaultLoaden("CalamityEntropy/Assets/Extra/cloudNoise")]
        private static Asset<Texture2D> cloudNoiseTex;

        private float[] charredAlpha = [];
        private Vector2[] charredOfs = [];

        private static void BeginCharredBatch(SpriteBatch spriteBatch, Effect shader, Texture2D noise) {
            spriteBatch.End();
            spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone, shader, Main.GameViewMatrix.TransformationMatrix);
            Main.graphics.GraphicsDevice.Textures[1] = noise;
        }

        private void CharredPieceHook(Rig2DInstance r, int pieceIndex, Texture2D texture, Rectangle frame) {
            Effect shader = CommonEffects.charred;
            if (shader == null || pieceIndex >= charredAlpha.Length) {
                return;
            }
            shader.Parameters["minAlpha"].SetValue(charredAlpha[pieceIndex]);
            shader.Parameters["noiseOffset"].SetValue(charredOfs[pieceIndex]);
            shader.Parameters["texSize"].SetValue(texture.Size());
        }

        //按 whoAmI 播种逐件焦痕参数,保持固定随机序列
        private void RollCharred(UnifiedRandom random, Texture2D noise) {
            if (charredAlpha.Length != rig.Pieces.Length) {
                charredAlpha = new float[rig.Pieces.Length];
                charredOfs = new Vector2[rig.Pieces.Length];
            }
            float cAlpha = random.NextBool(6) ? random.NextFloat(0.6f, 1f) : random.NextFloat(0.8f, 1f);
            void roll(int piece) {
                float al = float.Clamp(cAlpha + random.NextFloat(-0.1f, 0.1f), 0, 1);
                if (random.NextBool(5)) {
                    al = 0;
                }
                Vector2 ofs = new Vector2(random.NextFloat(0, 0.5f), random.NextFloat(0, 0.5f)) * noise.Size();
                if (piece >= 0 && piece < charredAlpha.Length) {
                    charredAlpha[piece] = al;
                    charredOfs[piece] = ofs;
                }
            }
            foreach (int leg in AcropolisDirector.LegCharredOrder) {
                for (int p = 0; p < LegPartCount; p++) {
                    roll(legPieces[leg, p]);
                }
            }
            roll(armLinkPieces[0]);
            roll(facingPieces[4]);
            roll(facingPieces[3]);
            roll(facingPieces[0]);
            roll(armLinkPieces[1]);
            roll(facingPieces[2]);
            roll(facingPieces[1]);
        }

        //分两层带套焦痕绘制,中间插入停靠鱼叉的蓄力轮廓光环
        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
            if (!RigReady) {
                return false;
            }
            Effect shader = CommonEffects.charred;
            Texture2D noise = cloudNoiseTex?.Value;
            if (shader == null || noise == null) {
                Rig2DDrawContext plain = Rig2DDrawContext.World().Flat(drawColor);
                Rig2DRenderer.Draw(spriteBatch, rig, in plain);
                return false;
            }
            UnifiedRandom random = new UnifiedRandom(NPC.type + NPC.whoAmI * 47);
            RollCharred(random, noise);
            if (Main.zenithWorld) {
                drawColor = Main.DiscoColor;
            }
            shader.Parameters["cColor"].SetValue((Color.Black * 0.4f).ToVector4());
            shader.Parameters["noiseSize"].SetValue(noise.Size() * 2f);

            Rig2DDrawContext ctx = Rig2DDrawContext.World().Flat(drawColor).WithPieceHook(CharredPieceHook);
            bool docked = _harpoon < 0 || HarpoonOnLauncher;

            BeginCharredBatch(spriteBatch, shader, noise);
            Rig2DDrawContext lower = ctx.Layers(float.NegativeInfinity, LayerHarpoonArm);
            Rig2DRenderer.Draw(spriteBatch, rig, in lower);
            if (docked) {
                spriteBatch.ExitShaderRegion();
                DrawHarpoonOutline();
                BeginCharredBatch(spriteBatch, shader, noise);
            }
            Rig2DDrawContext upper = ctx.Layers(LayerHarpoonDocked, float.PositiveInfinity);
            Rig2DRenderer.Draw(spriteBatch, rig, in upper);
            spriteBatch.ExitShaderRegion();
            return false;
        }

        private void DrawHarpoonOutline() {
            float charge = Context?.HarpoonCharge ?? 0f;
            Texture2D outline = harpoonOutlineTex?.Value;
            Texture2D harpoon = harpoonTex?.Value;
            if (outline == null || harpoon == null || charge <= 0.001f) {
                return;
            }
            Vector2 muzzle = HarpoonPos;
            float rot = HarpoonArm.BarrelDir;
            SpriteEffects fx = dir > 0 ? SpriteEffects.None : SpriteEffects.FlipVertically;
            Vector2 origin = new Vector2(70, harpoon.Height / 2f);
            for (float r = 0; r <= 360; r += 60) {
                Main.EntitySpriteDraw(outline, MathHelper.ToRadians(r).ToRotationVector2() * 2 + muzzle - Main.screenPosition, null,
                    Color.OrangeRed * charge, rot, origin, NPC.scale, fx);
            }
        }

        public override void HitEffect(NPC.HitInfo hit) {
            if (DeathCounter > 0) {
                return;
            }
            if (chargeSnd != null) {
                chargeSnd.timeleft = 0;
            }
            if (NPC.life > 0 || Main.dedServ) {
                return;
            }

            if (Main.zenithWorld) {
                PRTLoader.NewParticle<PRT_RealisticExplosion>(NPC.Center, Vector2.Zero, Color.White, 18f * NPC.scale).Configure(1, true, PRTDrawModeEnum.AlphaBlend, 0, -1);
            }
            else {
                PRTLoader.NewParticle<PRT_PulseRing>(NPC.Center, Vector2.Zero, Color.Firebrick, 0.1f).Configure(7f, 8);
                PRTLoader.NewParticle<PRT_ShineParticle>(NPC.Center, Vector2.Zero, Color.Firebrick, 14f).Configure(1, true, PRTDrawModeEnum.AdditiveBlend, 0, 16);
                PRTLoader.NewParticle<PRT_ShineParticle>(NPC.Center, Vector2.Zero, Color.White, 10f).Configure(1, true, PRTDrawModeEnum.AdditiveBlend, 0, 16);
                ScreenShaker.AddShakeWithRangeFade(new ScreenShaker.ScreenShake(Vector2.Zero, 100), CEUtils.getDistance(NPC.Center, Main.LocalPlayer.Center), 1200);

                for (int i = 0; i < 40; i++) {
                    PRTLoader.NewParticle<PRT_EMediumSmoke>(NPC.Center + CEUtils.randomPointInCircle(60 * NPC.scale), CEUtils.randomPointInCircle(32 * NPC.scale), Color.Lerp(new Color(255, 255, 0), Color.White, (float)Main.rand.NextDouble()), Main.rand.NextFloat(1f, 4f) * NPC.scale).Configure(1, true, PRTDrawModeEnum.AlphaBlend, CEUtils.randomRot(), 120);
                }
            }
            SpawnGore("AcrGore0", 1);
            SpawnGore("AcrGore1", 1);
            SpawnGore("AcrGore2", 1);
            SpawnGore("AcrGore3", 1);
            SpawnGore("AcrGore4", 4);
            SpawnGore("AcrGore5", 4);
            SpawnGore("AcrGore6", 1);
            SpawnGore("AcrGore7", 4);
            SpawnGore("AcrGore8", 1);
            SpawnGore("AcrGore9", 1);
        }

        private void SpawnGore(string name, int count) {
            int type = Mod.Find<ModGore>(name).Type;
            for (int i = 0; i < count; i++) {
                Gore.NewGore(NPC.GetSource_FromAI(), NPC.Center + CEUtils.randomPointInCircle(46), CEUtils.randomPointInCircle(16), type, NPC.scale);
            }
        }
    }
}
