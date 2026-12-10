using CalamityEntropy.Assets.Register;
using InnoVault.Rigs2D.Runtime;
using Terraria;

namespace CalamityEntropy.Content.NPCs.LuminarisMoth
{
    /// <summary>月华之蛾骨架:Rigs2D 本体图集(8 帧)与双条 9 节 Verlet 尾带</summary>
    public partial class Luminaris
    {
        private Rig2DInstance rig;
        [Rig2DPiece("body")]
        private int bodyPiece;

        public bool BodyRigReady => rig != null && rig.Bound && rig.Built;

        private void EnsureBodyRig() {
            if (rig != null) {
                return;
            }
            Vault2DRig asset = CERigAssets.Luminaris;
            if (asset == null || !asset.IsValid) {
                return;
            }
            rig = asset.CreateInstance(NPC.whoAmI);
            rig.Bind(this, null);
        }

        //根位取本帧积分后的 Center + velocity,使尾带与本体绘制重合
        private void UpdateBodyRig() {
            EnsureBodyRig();
            if (rig == null || !rig.Bound) {
                return;
            }
            rig.Scale = NPC.scale;
            rig.SetRoot(NPC.Center + NPC.velocity, NPC.rotation);
            rig.Pieces[bodyPiece].Frame = (frameCounter / 4) % Main.npcFrameCount[Type];
            rig.Step();
        }
    }
}
