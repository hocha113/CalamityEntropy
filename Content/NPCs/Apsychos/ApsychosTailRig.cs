using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.NPCs.Apsychos.Core;
using InnoVault.Rigs2D.Runtime;
using InnoVault.Rigs2D.Solvers;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Apsychos
{
    /// <summary>Apsychos 尾巴骨架:Follow 链与 Bezier 链双求解器切换(双端由已同步位姿驱动)</summary>
    public partial class Apsychos
    {
        private Rig2DInstance rig;
        [Rig2DBone("seg{0}", Count = ApsychosDirector.TailSegCount)]
        private readonly int[] segBones = new int[ApsychosDirector.TailSegCount];
        [Rig2DBone("tip")]
        private int tipBone;
        [Rig2DPiece("segA{0}", Count = ApsychosDirector.TailSegCount)]
        private readonly int[] segPiecesA = new int[ApsychosDirector.TailSegCount];
        [Rig2DPiece("segB{0}", Count = ApsychosDirector.TailSegCount)]
        private readonly int[] segPiecesB = new int[ApsychosDirector.TailSegCount];
        [Rig2DPiece("bodyA", "tailA")]
        private readonly int[] phase1Pieces = new int[2];
        [Rig2DPiece("bodyB", "tailB")]
        private readonly int[] phase2Pieces = new int[2];
        [Rig2DSolver("follow")]
        private ChainFollowSolver followSolver;
        [Rig2DSolver("bezier")]
        private BezierChainSolver bezierSolver;

        public bool TailRigReady => rig != null && rig.Bound && rig.Built;
        public int TailSegCount => segBones.Length;

        public Vector2 TailSegCenter(int index) {
            if (!TailRigReady || index < 0 || index >= segBones.Length) {
                return NPC.Center;
            }
            return rig.Bones[segBones[index]].Pos;
        }

        private void EnsureTailRig() {
            if (rig != null) {
                return;
            }
            Vault2DRig asset = CERigAssets.Apsychos;
            if (asset == null || !asset.IsValid) {
                return;
            }
            rig = asset.CreateInstance(NPC.whoAmI);
            rig.Bind(this, OnTailRigBound);
        }

        private void OnTailRigBound(Rig2DInstance r) {
        }

        //根取本帧积分后的 Center + velocity,使尾骨与绘制本体重合
        public void UpdateTail() {
            EnsureTailRig();
            if (rig == null || !rig.Bound || tail == null) {
                return;
            }
            ApsychosTailStyle style = Context?.TailStyle ?? ApsychosTailStyle.Follow;
            bool followMode = style == ApsychosTailStyle.Follow;

            rig.Scale = NPC.scale;
            rig.SetRoot(NPC.Center + NPC.velocity, NPC.rotation);
            followSolver.Enabled = followMode;
            bezierSolver.Enabled = !followMode;

            if (!followMode) {
                Vector2 tipPos = tail.Center + tail.velocity;
                bezierSolver.Target = tipPos;
                if (style == ApsychosTailStyle.TwoPoint) {
                    bezierSolver.HandleB = float.NaN;
                    bezierSolver.TargetDir = tail.rotation.ToRotationVector2();
                }
                else {
                    bezierSolver.HandleB = 0f;
                    bezierSolver.TargetDir = null;
                }
                rig.SetBoneWorld(segBones[^1], tipPos, tail.rotation);
                rig.SetBoneWorld(tipBone, tipPos, tail.rotation);
            }

            rig.Step();

            if (followMode) {
                ref Bone2D tb = ref rig.Bones[tipBone];
                tail.Center = tb.Pos;
                tail.rotation = MathHelper.WrapAngle(tb.Dir + MathHelper.Pi);
            }
            else if (style == ApsychosTailStyle.OnePoint) {
                tail.rotation = rig.Bones[segBones[^2]].Dir;
            }

            //两种求解器骨轴相反,贝塞尔模式对尾件补 π 旋转
            float extra = followMode ? 0f : MathHelper.Pi;
            for (int i = 0; i < segBones.Length; i++) {
                rig.Pieces[segPiecesA[i]].ExtraRotation = extra;
                rig.Pieces[segPiecesB[i]].ExtraRotation = extra;
            }
            rig.Pieces[phase1Pieces[1]].ExtraRotation = extra;
            rig.Pieces[phase2Pieces[1]].ExtraRotation = extra;
        }

        private void SyncTailRigPhase(int phase) {
            bool p2 = phase == 2;
            for (int i = 0; i < segBones.Length; i++) {
                rig.Pieces[segPiecesA[i]].Visible = !p2;
                rig.Pieces[segPiecesB[i]].Visible = p2;
            }
            for (int i = 0; i < phase1Pieces.Length; i++) {
                rig.Pieces[phase1Pieces[i]].Visible = !p2;
                rig.Pieces[phase2Pieces[i]].Visible = p2;
            }
        }
    }
}
