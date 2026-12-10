using CalamityEntropy.Content.NPCs.VoidDestroyer.Core;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.VoidDestroyer.States
{
    /// <summary>招间衔接:服务端预选下一招写入 PendingState,按距离飞或闪现到锚点,场上残弹过多则顺延</summary>
    [VaultState((int)VDStateIndex.Hub, typeof(VDStateContext))]
    public class VDHubState : VDStateBase
    {
        public override string StateName => "Hub";
        public override VDStateIndex StateIndex => VDStateIndex.Hub;
        /// <summary>闪现是连接段拍一的一部分,计时不暂停</summary>
        public override bool RunsDuringBlink => true;
        /// <summary>hub 卡死只可能是目标失效,那由全局转移接走;这里给个宽松上限回到自己</summary>
        public override int TimeoutFrames => 60 * 10;

        /// <summary>按 PendingState 缓存的下一招实例(只用来问锚点/是否必须闪现,不进状态机)</summary>
        private VDStateBase pendingProbe;
        private int pendingProbeId = -1;
        /// <summary>进 hub 首帧记录的上一招深度,过渡段据此平滑爬向下一招的起手深度</summary>
        private float entryDepth;

        public override void OnEnter(VDStateContext ctx) {
            base.OnEnter(ctx);
            pendingProbe = null;
            pendingProbeId = -1;
            entryDepth = ctx.Depth;
            //仅服务端清零,防覆盖客户端同步包
            if (IsServer) {
                ctx.PendingState = -1;
            }
        }

        public override IVDState OnUpdate(VDStateContext ctx) {
            Timer++;
            if (!ctx.TargetValid) {
                ctx.Depth = entryDepth;
                return null;
            }
            NPC npc = ctx.Npc;
            int total = VDDirector.ConnectorFrames(ctx.Phase);
            int postureStart = total - VDDirector.ConnectorPostureFrames;

            //首帧服务端选招并决定闪现或飞行
            if (Timer == 1 && IsServer) {
                PickAndPosition(ctx);
            }

            VDStateBase probe = Probe(ctx.PendingState);
            Vector2 anchor = probe != null ? probe.AnchorFor(ctx) : DefaultAnchor(ctx);

            //深度过渡:从上一招结束深度平滑爬向下一招起手深度(退远预告轰炸,归零俯冲回归)
            float targetDepth = probe?.StartDepth(ctx) ?? 0f;
            float settle = MathHelper.Clamp(Timer / (float)VDDirector.ConnectorSettleFrames, 0f, 1f);
            ctx.Depth = MathHelper.Lerp(entryDepth, targetDepth, VDVfx.EaseOut(settle));
            if (Timer == VDDirector.ConnectorSettleFrames && entryDepth > VDDirector.DepthFarLayerZ && VDDepth.InHitBand(targetDepth)) {
                //从深处回到平面的落定一记(比正式俯冲轻)
                VDVfx.DiveShock(npc.Center, 0.5f);
                ctx.RimFlash = 0.6f;
            }

            if (Timer <= VDDirector.ConnectorSettleFrames) {
                //落定:刚闪现的话宿主正在换位,这里声明的运动被闪现接管;没闪现就开始飞
                DeclareHoverTo(ctx, anchor, VDDirector.ConnectorFlySpeed, 0.12f, 140f);
            }
            else if (Timer <= postureStart) {
                //重瞄:减速逼近锚点,核心暗
                DeclareHoverTo(ctx, anchor, VDDirector.ConnectorFlySpeed * 0.75f, 0.1f, 160f);
                ctx.CoreGlow = Math.Min(ctx.CoreGlow, 0.15f);
            }
            else {
                //起势:几乎停住,翼张核心亮
                DeclareHoverTo(ctx, anchor, 8f, 0.1f, 160f);
                float p = MathHelper.Clamp((Timer - postureStart) / (float)VDDirector.ConnectorPostureFrames, 0f, 1f);
                ctx.WingPulse = Math.Max(ctx.WingPulse, p);
                ctx.CoreGlow = Math.Max(ctx.CoreGlow, 0.3f + 0.7f * p);
                //描边提前换成下一招的家族色:起势那 12 帧里颜色就已经在告诉玩家要来的是哪一类招
                if (ctx.PendingState >= 0) {
                    ctx.RimColorTarget = VDDirector.RimColorFor((VDStateIndex)ctx.PendingState, ctx.Phase);
                }
                if (Timer == postureStart + 1) {
                    VDVfx.Sound("VoidAnticipation", 0.7f, npc.Center, 3, 0.7f);
                    //天幕力场跟着起势轻脉冲一下(不出冲击环)
                    VDSkyDrive.PushFlash(VDDirector.SkyFlashPosture);
                }
            }

            if (!IsServer || Timer < total) {
                return null;
            }

            //残弹过多时顺延起招
            if (CountHostileProjectiles() > VDDirector.ClutterThreshold && Timer < total + VDDirector.ClutterWaitMax) {
                return null;
            }

            if (ctx.PendingState < 0) {
                //选招失败(注册表缺项,框架已打日志):重选
                PickAndPosition(ctx);
                return null;
            }
            IVDState next = VDRotation.Create((VDStateIndex)ctx.PendingState);
            ctx.PendingState = -1;
            MarkNetUpdate(ctx);
            return next;
        }

        /// <summary>仅服务端选招并决定闪现或飞行</summary>
        private void PickAndPosition(VDStateContext ctx) {
            VDStateIndex pick = VDRotation.Pick(ctx);
            //每手左右轮换:同一招左右出场不同,顺序可读
            ctx.SideDir = -ctx.SideDir;
            ctx.RandCount = 0;
            ctx.PendingState = (int)pick;

            VDStateBase probe = Probe(ctx.PendingState);
            if (probe == null) {
                ctx.PendingState = -1;
                return;
            }
            Vector2 anchor = probe.AnchorFor(ctx);
            //距离按表观算:起手在深处的招其世界锚点天然很远(表观偏移 ÷ 缩放),用世界距离会误判成要闪现
            float dist = ApparentDistance(ctx, anchor, probe.StartDepth(ctx));
            if (probe.NeedsRepositionBlink || dist > VDDirector.ConnectorBlinkDistance) {
                ctx.Owner.StartBlink(anchor);
            }
            ctx.Npc.netUpdate = true;
        }

        /// <summary>本体当前投影位置(按进 hub 时的深度)到「锚点在起手深度下的投影位置」的距离,以目标玩家中心为相机代理(服务端没有相机)</summary>
        private float ApparentDistance(VDStateContext ctx, Vector2 anchor, float anchorDepth) {
            Vector2 proxy = ctx.Target.Center;
            Vector2 a = VDDepth.Project(anchor, anchorDepth, proxy);
            Vector2 b = VDDepth.Project(ctx.Npc.Center, entryDepth, proxy);
            return Vector2.Distance(a, b);
        }

        /// <summary>取下一招的探针实例(缓存,PendingState 变了才重建)</summary>
        private VDStateBase Probe(int pendingState) {
            if (pendingState < 0) {
                pendingProbe = null;
                pendingProbeId = -1;
                return null;
            }
            if (pendingProbe == null || pendingProbeId != pendingState) {
                pendingProbe = VDRotation.Create((VDStateIndex)pendingState) as VDStateBase;
                pendingProbeId = pendingState;
            }
            return pendingProbe;
        }

        private static Vector2 DefaultAnchor(VDStateContext ctx)
            => ctx.Target.Center + new Vector2(ctx.SideDir * VDDirector.ConnectorDefaultAnchor.X, VDDirector.ConnectorDefaultAnchor.Y);
    }
}
