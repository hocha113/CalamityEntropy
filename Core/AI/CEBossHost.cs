using InnoVault;
using InnoVault.StateMachines;
using Terraria;
using Terraria.Utilities;

namespace CalamityEntropy.Core.AI
{
    /// <summary>SendExtraAI 须定长:先 WriteTiming 再写积分状态量</summary>
    public static class CEBossHost
    {
        /// <summary>同态包在帧初采纳计时</summary>
        public static void AdoptTimingAtFrameStart<TCtx>(CEBossNetMotion motion, VaultStateMachine<TCtx> machine)
            where TCtx : CEBossStateContext {
            if (!VaultUtils.isClient || motion == null) {
                return;
            }
            if (machine?.CurrentState is ICEBossNetTiming timed
                && motion.TryTakeTiming(timed.StateId, out int timer, out int counter)) {
                timed.AdoptNetTiming(timer, counter);
            }
        }

        /// <summary>挂载 OnStateChanged 采纳换态包计时</summary>
        public static void HookStateSwapAdoption<TCtx>(CEBossNetMotion motion, VaultStateMachine<TCtx> machine)
            where TCtx : CEBossStateContext {
            if (motion == null || machine == null) {
                return;
            }
            machine.OnStateChanged += (_, next, _) => {
                if (VaultUtils.isClient && next is ICEBossNetTiming timed
                    && motion.TryTakeTiming(timed.StateId, out int timer, out int counter)) {
                    timed.AdoptNetTiming(timer, counter);
                }
            };
        }

        /// <summary>服务端空闲心跳同步</summary>
        public static void Heartbeat(NPC npc) {
            if (npc != null && !VaultUtils.isClient && Main.GameUpdateCount % CEBossNetMotion.HeartbeatFrames == 0) {
                npc.netUpdate = true;
            }
        }

        /// <summary>锚定部件清 netOffset(段切换帧须调 ForgetPrediction 并同步切换)</summary>
        public static void RunAnchoredPartFrame(NPC npc) {
            if (npc != null) {
                CEBossNetMotion.ClearSmoothing(npc);
            }
        }

        /// <summary>直写位置并清除预测缓存</summary>
        public static void PlaceEntity(NPC npc, Vector2 center, CEBossNetMotion motion) {
            if (npc == null) {
                return;
            }
            npc.Center = center;
            motion?.ForgetPrediction();
        }

        /// <summary>确定性随机数(sequence 须同步,单体 partIndex 填 0)</summary>
        public static UnifiedRandom SeededRandom(NPC npc, int partIndex, int sequence)
            => new UnifiedRandom((npc == null ? 0 : npc.whoAmI * 7919) + partIndex * 131 + sequence);
    }
}
