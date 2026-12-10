using System;
using System.IO;
using Terraria;

namespace CalamityEntropy.Core.AI
{
    /// <summary>清原版 netOffset 后自管位置纠偏(超 SnapDistance 硬对齐;Timer/Counter 同包同步)</summary>
    public sealed class CEBossNetMotion
    {
        public const float SnapDistance = 160f;  //硬对齐阈值(px)
        public const float Rate = 0.25f;         //每帧消化比例
        public const int MaxFrameDelta = 2;      //投影帧差上限
        public const int TimerTolerance = 2;     //计时采纳容差(帧)
        public const int HeartbeatFrames = 45;   //空闲心跳间隔(帧)

        private Vector2 predictedNext;
        private bool hasPrediction;
        private Vector2 pending;  //未消化纠偏(服务端-本地)

        private bool timingPending;
        private int packetStateId = -1;
        private int packetTimer;
        private int packetCounter;

        public void BeginFrame(NPC npc) {
            npc.netOffset = Vector2.Zero;
            if (pending == Vector2.Zero) {
                return;
            }
            Vector2 step = pending.LengthSquared() < 1f ? pending : pending * Rate;
            npc.position += step;
            pending -= step;
        }

        /// <summary>在原版速度积分前记录预测位置</summary>
        public void EndFrame(NPC npc) {
            predictedNext = npc.position + npc.velocity;
            hasPrediction = true;
        }

        /// <summary>直写位置后清除预测缓存</summary>
        public void ForgetPrediction() {
            hasPrediction = false;
            pending = Vector2.Zero;
        }

        /// <summary>ReceiveExtraAI 中调用(frameDelta = 本地帧 - 包内帧,未知填 0)</summary>
        public void OnSnapshot(NPC npc, int frameDelta) {
            npc.netOffset = Vector2.Zero;
            if (!hasPrediction) {
                return;
            }

            //沿速度将服务端快照投影到本地时钟
            Vector2 serverNow = npc.position + npc.velocity * frameDelta;
            Vector2 error = serverNow - predictedNext;

            if (error.LengthSquared() > SnapDistance * SnapDistance) {
                npc.position = serverNow;
                pending = Vector2.Zero;
                return;
            }

            npc.position = predictedNext;
            pending = error;
        }

        public static void WriteTiming(BinaryWriter writer, int stateId, int timer, int counter) {
            writer.Write(stateId);
            writer.Write(timer);
            writer.Write(counter);
        }

        public void ReceiveTiming(BinaryReader reader, NPC npc, int localStateId, int localTimer) {
            int stateId = reader.ReadInt32();
            int timer = reader.ReadInt32();
            int counter = reader.ReadInt32();
            ReceiveTiming(stateId, timer, counter, npc, localStateId, localTimer);
        }

        public void ReceiveTiming(int stateId, int timer, int counter, NPC npc, int localStateId, int localTimer) {
            packetStateId = stateId;
            packetTimer = timer;
            packetCounter = counter;
            timingPending = true;

            //换态包不比相位,按 0 帧算
            int frameDelta = 0;
            if (stateId == localStateId) {
                int d = localTimer - timer;
                if (Math.Abs(d) <= MaxFrameDelta) {
                    frameDelta = d;
                }
            }
            OnSnapshot(npc, frameDelta);
        }

        /// <summary>同态在 AI 开头取,换态在 OnStateChanged 取(读后即清)</summary>
        public bool TryTakeTiming(int localStateId, out int timer, out int counter) {
            timer = 0;
            counter = 0;
            if (!timingPending || packetStateId != localStateId) {
                return false;
            }
            timingPending = false;
            timer = packetTimer;
            counter = packetCounter;
            return true;
        }

        /// <summary>容差内保留本地值,避免硬对齐跳过 Timer == N</summary>
        public static int AdoptTimer(int local, int synced, int tolerance = TimerTolerance) {
            return Math.Abs(synced - local) > tolerance ? synced : local;
        }

        public static void ClearSmoothing(NPC npc) {
            npc.netOffset = Vector2.Zero;
        }

        /// <summary>写 netOffset 做本帧绘制抖动(不改 position,下帧 BeginFrame 自动清零)</summary>
        public static void DrawShake(NPC npc, Vector2 offset) {
            npc.netOffset = offset;
        }
    }
}
