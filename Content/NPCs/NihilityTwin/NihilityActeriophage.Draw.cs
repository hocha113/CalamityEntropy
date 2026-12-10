using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.NPCs.NihilityTwin.Core;
using InnoVault.Rigs2D.Runtime;
using InnoVault.Rigs2D.Solvers;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.NihilityTwin
{
    /// <summary>虚无噬菌体绘制与 29 节绳索骨架</summary>
    public partial class NihilityActeriophage
    {
        private Rig2DInstance rig;
        [Rig2DBone("backL", "backR", "midL", "midR", "frontL", "frontR")]
        private readonly int[] layerBones = new int[6];
        [Rig2DPiece("body")]
        private int bodyPiece;
        [Rig2DPiece("bodyAlt")]
        private int bodyAltPiece;
        [Rig2DRibbon("rope")]
        private int ropeRibbon;
        [Rig2DSolver("rope")]
        private VerletStrandSolver ropeSolver;

        public Vector2 buttom => NPC.Center + new Vector2(0, NihilityDirector.RopeAnchorOffset).RotatedBy(NPC.rotation + MathHelper.PiOver2);
        public bool BodyRigReady => rig != null && rig.Bound && rig.Built;

        public void SpawnParticle(Vector2 center) {
            Vector2 vel = (NPC.rotation + MathHelper.PiOver2).ToRotationVector2() * (float)Math.Cos(NPC.localAI[0] * 0.3f) * 16;
            Vector2 vel2 = vel * -1;
            vel -= NPC.velocity * 1f;
            vel2 -= NPC.velocity * 1f;
            Dust.NewDust(center, 1, 1, DustID.MagicMirror, vel.X, vel.Y);
            Dust.NewDust(center, 1, 1, DustID.MagicMirror, vel2.X, vel2.Y);
        }

        private bool InLaserPose => Context != null && Context.Phase == 2
            && (int)NPC.ai[3] == (int)NihilityStateIndex.P2Laser;

        private void EnsureBodyRig() {
            if (rig != null) {
                return;
            }
            Vault2DRig asset = CERigAssets.Nihility;
            if (asset == null || !asset.IsValid) {
                return;
            }
            rig = asset.CreateInstance(NPC.whoAmI);
            rig.Bind(this, OnBodyRigBound);
        }

        private void OnBodyRigBound(Rig2DInstance r) {
        }

        private void UpdateBodyRig() {
            EnsureBodyRig();
            if (rig == null || !rig.Bound) {
                return;
            }
            rig.Scale = NPC.scale;
            rig.SetRoot(NPC.Center, NPC.rotation);

            float erot = (1f - 1f / (1f + NPC.velocity.Length())) * NihilityDirector.TentacleSpreadFactor;
            rig.SetBoneLocalRotation(layerBones[0], -erot);
            rig.SetBoneLocalRotation(layerBones[1], erot);
            rig.SetBoneLocalRotation(layerBones[2], -erot * NihilityDirector.TentacleMidSpreadMul);
            rig.SetBoneLocalRotation(layerBones[3], erot * NihilityDirector.TentacleMidSpreadMul);
            rig.SetBoneLocalRotation(layerBones[4], -erot);
            rig.SetBoneLocalRotation(layerBones[5], erot);

            bool ropeOn = ropeLerp > 0 && cell != null;
            ropeSolver.Enabled = ropeOn;
            rig.Ribbons[ropeRibbon].Visible = ropeOn;
            if (ropeOn) {
                ropeSolver.EndTarget = Vector2.Lerp(buttom, cell.Center, ropeLerp);
            }
            rig.Step();
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
            if (spawnAnm > 0 || !BodyRigReady) {
                return false;
            }
            bool alt = InLaserPose;
            rig.Pieces[bodyPiece].Visible = !alt;
            rig.Pieces[bodyAltPiece].Visible = alt;
            //绳带交由 ChaoticCell 通过 drawRope 绘于底层
            Rig2DDrawContext ctx = Rig2DDrawContext.World().Flat(Color.White);
            Rig2DRenderer.Draw(spriteBatch, rig, in ctx);
            return false;
        }

        public void drawRope() {
            if (!BodyRigReady || cell == null || ropeLerp <= 0) {
                return;
            }
            Rig2DDrawContext ctx = Rig2DDrawContext.World().Flat(Color.White);
            Rig2DRibbonRenderer.DrawIndices(Main.spriteBatch, rig, rig.Bones, in ctx, [ropeRibbon]);
        }
    }
}
