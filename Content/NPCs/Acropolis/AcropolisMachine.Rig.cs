using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.NPCs.Acropolis.Core;
using InnoVault.Rigs2D.Runtime;
using InnoVault.Rigs2D.Solvers;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.Acropolis
{
    /// <summary>两节 PointAt 机械臂门面:每帧声明瞄点,骨架 Step 后读取枪口位姿</summary>
    public sealed class AcropolisArm
    {
        private Rig2DInstance rig;
        private PointAtSolver seg1;
        private PointAtSolver seg2;
        private int seg1Bone = -1;
        private int seg2Bone = -1;
        private float turnRate = 0.06f;
        private readonly NPC npc;

        public Vector2 MountOffset { get; }
        public Vector2? AimTarget { get; private set; }
        public int AimTimes { get; private set; } = 1;
        public Vector2 DummyPos;

        public AcropolisArm(NPC npc, Vector2 mountOffset) {
            this.npc = npc;
            MountOffset = mountOffset;
            DummyPos = npc.Center;
        }

        internal void Wire(Rig2DInstance rig, PointAtSolver seg1, PointAtSolver seg2, int seg1Bone, int seg2Bone, float turnRate) {
            this.rig = rig;
            this.seg1 = seg1;
            this.seg2 = seg2;
            this.seg1Bone = seg1Bone;
            this.seg2Bone = seg2Bone;
            this.turnRate = MathHelper.Clamp(turnRate, 0.001f, 1f);
        }

        public bool Ready => rig != null && rig.Built && seg1 != null && seg2 != null && seg1Bone >= 0 && seg2Bone >= 0;
        public Vector2 Seg1End => Ready ? rig.Bones[seg1Bone].Tip : npc.Center;
        public float Seg1Dir => Ready ? rig.Bones[seg1Bone].Dir : MathHelper.PiOver2;
        public float BarrelDir => Ready ? rig.Bones[seg2Bone].Dir : MathHelper.PiOver2;
        public Vector2 Muzzle => Ready ? rig.Bones[seg2Bone].Tip : npc.Center;

        public void Aim(Vector2 target, int times = 1) {
            AimTarget = target;
            AimTimes = Math.Max(1, times);
        }

        public void Kick(float angularImpulse) => seg1?.Kick(angularImpulse);

        internal void Apply() {
            if (seg1 == null || seg2 == null || rig == null) {
                return;
            }
            if (!rig.Built) {
                Vector2 first = AimTarget ?? (rig.RootPosition + new Vector2(0f, 1000f));
                seg1.Target = first;
                seg2.Target = first;
            }
            else if (AimTarget is Vector2 target) {
                seg1.Target = PreLerp(seg1Bone, rig.RestPosition(seg1Bone), target);
                seg2.Target = PreLerp(seg2Bone, rig.Bones[seg1Bone].Tip, target);
            }
            else {
                seg1.Target = HoldTarget(seg1Bone);
                seg2.Target = HoldTarget(seg2Bone);
            }
            AimTarget = null;
            AimTimes = 1;
        }

        //将连瞄 N 次折算为单次等效目标角
        private Vector2 PreLerp(int bone, Vector2 anchor, Vector2 target) {
            if (AimTimes <= 1) {
                return target;
            }
            Vector2 d = target - anchor;
            float dist = d.Length();
            if (dist < 0.5f) {
                return target;
            }
            float k = (1f - MathF.Pow(1f - turnRate, AimTimes)) / turnRate;
            float cur = rig.Bones[bone].Dir;
            float want = MathF.Atan2(d.Y, d.X);
            float adjusted = cur + k * MathHelper.WrapAngle(want - cur);
            return anchor + adjusted.ToRotationVector2() * dist;
        }

        private Vector2 HoldTarget(int bone) {
            ref Bone2D b = ref rig.Bones[bone];
            return b.Pos + b.Dir.ToRotationVector2() * 100000f;
        }
    }

    /// <summary>卫城机器 Rigs2D 骨架:四足步态、双机械臂与鱼叉锁链(双端均 Step)</summary>
    public partial class AcropolisMachine
    {
        //腿序:0 内左,1 外左,2 内右,3 外右
        public const int LegCount = 4;
        private const int LegPartCount = 3;

        private const float LayerHarpoonArm = 20f;
        private const float LayerHarpoonDocked = 21f;

        private Rig2DInstance rig;

        [Rig2DBone("facing")]
        private int facingBone = -1;
        [Rig2DBone("cannonMount", "harpoonMount", "harpoonMuzzle", "chainTail")]
        private readonly int[] armAnchorBones = new int[4];
        [Rig2DBone("cannon1", "cannon2", "harpoon1", "harpoon2")]
        private readonly int[] armSegBones = new int[4];
        [Rig2DSolver("cannonAim1", "cannonAim2", "harpoonAim1", "harpoonAim2")]
        private readonly PointAtSolver[] armSolvers = new PointAtSolver[4];
        [Rig2DBone("coxa{0}", Count = LegCount)]
        private readonly int[] coxaBones = new int[LegCount];
        [Rig2DSolver("gait{0}", Count = LegCount)]
        private readonly FootPlantGaitSolver[] gaits = new FootPlantGaitSolver[LegCount];
        [Rig2DSolver("chain")]
        private HangChainSolver chainSolver;
        [Rig2DRibbon("chain")]
        private int chainRibbon = -1;
        [Rig2DPiece("coxa{0}", "femur{0}", "tibia{0}", Count = LegCount)]
        private readonly int[,] legPieces = new int[LegCount, LegPartCount];
        [Rig2DPiece("body", "shoulder", "cannon", "harpoonLauncher", "harpoonDocked")]
        private readonly int[] facingPieces = new int[5];
        [Rig2DPiece("harpoonArm", "cannonConnect")]
        private readonly int[] armLinkPieces = new int[2];

        public AcropolisArm Cannon { get; private set; }
        public AcropolisArm HarpoonArm { get; private set; }
        private Vector2? harpoonAimTarget;

        public bool RigReady => rig != null && rig.Bound && rig.Built;

        private int ArmAnchorBone(int i) => i < armAnchorBones.Length ? armAnchorBones[i] : -1;

        private void EnsureRig() {
            Cannon ??= new AcropolisArm(NPC, new Vector2(AcropolisDirector.CannonMountX, AcropolisDirector.CannonMountY));
            HarpoonArm ??= new AcropolisArm(NPC, new Vector2(AcropolisDirector.HarpoonMountX, AcropolisDirector.HarpoonMountY));
            if (rig != null) {
                return;
            }
            Vault2DRig asset = CERigAssets.Acropolis;
            if (asset == null || !asset.IsValid) {
                return;
            }
            rig = asset.CreateInstance(NPC.whoAmI);
            rig.Bind(this, OnRigBound);
        }

        private void OnRigBound(Rig2DInstance r) {
            float footTilt = MathHelper.ToRadians(AcropolisDirector.FootTiltDegrees);
            for (int i = 0; i < LegCount; i++) {
                FootPlantGaitSolver gait = gaits[i];
                gait.Probe = ProbeStandable;
                gait.GroundDir = Vector2.UnitY;
                gait.AutoPhase = true;
                gait.Attached = true;

                ref Piece2DState foot = ref r.PieceRef(legPieces[i, 2]);
                foot.ExtraRotation = LegSide(i) * footTilt;
                foot.Mirror = LegSide(i) < 0;
            }

            float cannonRate = SolverTurnRate(r, "cannonAim1");
            float harpoonRate = SolverTurnRate(r, "harpoonAim1");
            Cannon.Wire(r, armSolvers[0], armSolvers[1], armSegBones[0], armSegBones[1], cannonRate);
            HarpoonArm.Wire(r, armSolvers[2], armSolvers[3], armSegBones[2], armSegBones[3], harpoonRate);
        }

        private static float SolverTurnRate(Rig2DInstance r, string solverName) {
            int idx = r.Definition?.SolverIndex(solverName) ?? -1;
            return idx >= 0 ? r.Definition.Solvers[idx].GetFloat("turnRate", 1f) : 1f;
        }

        public static float LegSide(int leg) => leg < 2 ? -1f : 1f;
        public static bool LegIsOuter(int leg) => (leg & 1) == 1;

        //探测可落脚的实心块或平台;起点埋入实心块时逆向回退寻找表面
        private static bool ProbeStandable(Vector2 from, Vector2 dir, float maxDistance, out Vector2 hit) {
            const float step = 4f;
            if (!CEUtils.isAir(from, true)) {
                Vector2 back = from;
                float climbed = 0f;
                while (climbed < AcropolisDirector.LegProbePopUp) {
                    back -= dir * step;
                    climbed += step;
                    if (CEUtils.isAir(back, true)) {
                        hit = back;
                        return true;
                    }
                }
                hit = from;
                return true;
            }
            Vector2 p = from;
            Vector2 prev = from;
            float travelled = 0f;
            while (travelled <= maxDistance) {
                if (!CEUtils.isAir(p, true)) {
                    hit = prev;
                    return true;
                }
                prev = p;
                p += dir * step;
                travelled += step;
            }
            hit = from + dir * maxDistance;
            return false;
        }

        //步态查询:迈步中的腿也计入着地,避免站立时上下顿挫
        public bool LegOnTile(int leg) {
            if (!RigReady || leg < 0 || leg >= gaits.Length || gaits[leg] == null) {
                return false;
            }
            FootPlantGaitSolver.LegState ls = gaits[leg].Leg(0);
            return ls.Inited && (ls.Planted && ls.Grounded || ls.Swinging);
        }

        //支撑点:落地取足端,迈步途中取落点
        public Vector2 LegFoot(int leg) {
            if (!RigReady || leg < 0 || leg >= gaits.Length || gaits[leg] == null) {
                return NPC.Center;
            }
            FootPlantGaitSolver.LegState ls = gaits[leg].Leg(0);
            return ls.Swinging ? ls.SwingTo : ls.Foot;
        }

        private Vector2 HipPosition(int leg) {
            Vector2 offset = rig.LocalOffset(coxaBones[leg]) * rig.Scale;
            return rig.RootPosition + offset.RotatedBy(rig.RootRotation);
        }

        //鱼叉枪口与锁链尾端坐标
        public Vector2 HarpoonPos {
            get {
                int b = ArmAnchorBone(2);
                return RigReady && b >= 0 ? rig.Bones[b].Pos : NPC.Center;
            }
        }

        public Vector2 HarpoonChainTail {
            get {
                int b = ArmAnchorBone(3);
                return RigReady && b >= 0 ? rig.Bones[b].Pos : NPC.Center;
            }
        }

        private void UpdateRig() {
            EnsureRig();
            if (rig == null || !rig.Bound) {
                return;
            }
            bool left = dir < 0;
            rig.Scale = NPC.scale;
            rig.SetRoot(NPC.Center, NPC.rotation - (left ? MathHelper.Pi : 0f));
            rig.SetBoneLocalRotation(facingBone, left ? MathHelper.Pi : 0f);
            rig.SetBoneLocalOffset(armAnchorBones[0], new Vector2(AcropolisDirector.CannonMountX * dir, AcropolisDirector.CannonMountY));
            rig.SetBoneLocalOffset(armAnchorBones[1], new Vector2(AcropolisDirector.HarpoonMountX * dir, AcropolisDirector.HarpoonMountY));
            rig.SetBoneLocalOffset(armAnchorBones[2], new Vector2(0f, AcropolisDirector.HarpoonMuzzleSide * dir));
            rig.SetBoneLocalOffset(armAnchorBones[3], new Vector2(AcropolisDirector.HarpoonMuzzleReach - AcropolisDirector.HarpoonChainTail, AcropolisDirector.HarpoonMuzzleSide * dir));

            UpdateLegTargets();
            UpdateArmTargets();
            UpdateChainTarget();

            rig.Step();
            SyncFacingPieces(left);
        }

        private void UpdateLegTargets() {
            for (int i = 0; i < LegCount; i++) {
                FootPlantGaitSolver gait = gaits[i];
                gait.Velocity = NPC.velocity;
                if (Dummy) {
                    Vector2 mount = AcropolisDirector.LegMounts[i];
                    Vector2 hug = NPC.Center + (mount * new Vector2(AcropolisDirector.LegDummySpreadX, AcropolisDirector.LegDummySpreadY))
                        .RotatedBy(NPC.rotation) * NPC.scale;
                    gait.SetLegHold(0, hug);
                }
                else if (Jumping) {
                    gait.SetLegHold(0, AirborneFootTarget(i, gait));
                }
                else {
                    gait.SetLegMode(0, null);
                }
            }
        }

        private Vector2 AirborneFootTarget(int leg, FootPlantGaitSolver gait) {
            Vector2 hip = HipPosition(leg);
            float splay = MathHelper.ToRadians(LegIsOuter(leg) ? AcropolisDirector.LegAirSplayOuterDegrees : AcropolisDirector.LegAirSplayInnerDegrees);
            Vector2 dir = (MathHelper.PiOver2 - LegSide(leg) * splay).ToRotationVector2();
            float length = gait.Reach * AcropolisDirector.LegAirExtendFraction;
            Vector2 target = hip + dir * length;
            if (ProbeStandable(hip, dir, length, out Vector2 ground) && Vector2.Dot(ground - hip, dir) > 0f) {
                target = ground;
            }
            return target;
        }

        private void UpdateArmTargets() {
            if (!NPC.boss) {
                DummyAim(Cannon);
                DummyAim(HarpoonArm);
            }
            else {
                if (Context?.CannonAim is Vector2 aim) {
                    Cannon.Aim(aim, Context.CannonAimTimes);
                }
                if (harpoonAimTarget is Vector2 harpoonAim) {
                    HarpoonArm.Aim(harpoonAim);
                }
            }
            harpoonAimTarget = null;
            Cannon.Apply();
            HarpoonArm.Apply();
        }

        private void DummyAim(AcropolisArm arm) {
            int seg1 = ReferenceEquals(arm, Cannon) ? armSegBones[0] : armSegBones[2];
            float seg1Length = seg1 >= 0 ? rig.RestLength(seg1) : 0f;
            arm.Aim(arm.DummyPos);
            arm.DummyPos = Vector2.Lerp(arm.DummyPos, NPC.Center + arm.MountOffset + new Vector2(0f, seg1Length * 2f), AcropolisDirector.HandDummyLerp);
        }

        //链尾取鱼叉本帧积分后的 Center + velocity,避免绘制拖后一帧
        private void UpdateChainTarget() {
            NPC hp = HarpoonEntity;
            bool flying = hp != null && hp.active && hp.ModNPC is Harpoon h && !h.OnLauncher;
            chainSolver.Enabled = flying;
            rig.Ribbons[chainRibbon].Visible = flying;
            if (flying) {
                chainSolver.Target = hp.Center + hp.velocity;
            }
        }

        private void SyncFacingPieces(bool left) {
            for (int i = 0; i < facingPieces.Length; i++) {
                rig.Pieces[facingPieces[i]].Mirror = left;
            }
            for (int i = 0; i < armLinkPieces.Length; i++) {
                rig.Pieces[armLinkPieces[i]].Mirror = false;
            }
            rig.Pieces[facingPieces[4]].Visible = _harpoon < 0 || HarpoonOnLauncher;
        }

        //由 Harpoon 绘制路径回调,保持链在鱼叉下、机体上的层级
        public void DrawHarpoonChain(SpriteBatch spriteBatch) {
            if (!RigReady || chainRibbon < 0 || !rig.Ribbons[chainRibbon].Visible) {
                return;
            }
            Rig2DDrawContext ctx = Rig2DDrawContext.World();
            Rig2DRibbonRenderer.DrawIndices(spriteBatch, rig, rig.Bones, in ctx, [chainRibbon]);
        }
    }
}
