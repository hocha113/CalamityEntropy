using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace CalamityEntropy.Core.AI
{
    /// <summary>DEBUG 联机诊断(Release 下 Conditional 自动剥离)</summary>
    public static class CEBossNetDiag
    {
#if DEBUG
        private static readonly Dictionary<string, long> blockMarks = new();  //键: 标签|W 或 标签|R
        private static readonly HashSet<string> sizeReported = new();
        private static readonly object gate = new();  //socket 线程并发锁

        private static void Log(string line, bool warn) {
            CalamityEntropy inst = CalamityEntropy.Instance;
            if (inst == null) {
                return;
            }
            if (warn) {
                inst.Logger.Warn(line);
            }
            else {
                inst.Logger.Debug(line);
            }
        }

        private static void Mark(string key, Stream stream) {
            if (stream == null || !stream.CanSeek) {
                return;
            }
            lock (gate) {
                blockMarks[key] = stream.Position;
            }
        }

        private static void Measure(string key, string tag, string side, Stream stream, int expectedBytes) {
            if (stream == null || !stream.CanSeek) {
                return;
            }
            long start;
            bool first;
            lock (gate) {
                if (!blockMarks.TryGetValue(key, out start)) {
                    return;
                }
                blockMarks.Remove(key);
                first = expectedBytes < 0 && sizeReported.Add(key);
            }
            int len = (int)(stream.Position - start);
            if (expectedBytes < 0) {
                if (first) {
                    Log($"[CEBossNet] {tag} {side} 定长块实测 {len} 字节,把它填进两端共用的常量里", false);
                }
                return;
            }
            if (len != expectedBytes) {
                Log($"[CEBossNet] {tag} {side} 定长块字节数不符:实测 {len},契约 {expectedBytes}。"
                    + "这一侧的读写顺序已经和契约脱节,整条共享流会从这里开始错位", true);
            }
        }
#endif

        /// <summary>计时采纳超容差时记录日志(须挂在 AdoptNetTiming,勿放 ReceiveExtraAI)</summary>
        [Conditional("DEBUG")]
        public static void TimingAdopted(string state, int stateId, int localTimer, int syncedTimer) {
#if DEBUG
            int delta = syncedTimer - localTimer;
            if (Math.Abs(delta) > CEBossNetMotion.TimerTolerance) {
                Log($"[CEBossNet] {state}(#{stateId}) 计时收养越过容差:本地 {localTimer} ← 权威 {syncedTimer}(Δ{delta})", false);
            }
#endif
        }

        /// <summary>校验 SendExtraAI 定长块起点</summary>
        [Conditional("DEBUG")]
        public static void BeginWrite(string tag, BinaryWriter writer) {
#if DEBUG
            Mark(tag + "|W", writer?.BaseStream);
#endif
        }

        /// <summary>校验 SendExtraAI 定长块字节数(expectedBytes&lt;0 仅首次输出实测长度)</summary>
        [Conditional("DEBUG")]
        public static void EndWrite(string tag, BinaryWriter writer, int expectedBytes = -1) {
#if DEBUG
            Measure(tag + "|W", tag, "写侧", writer?.BaseStream, expectedBytes);
#endif
        }

        /// <summary>校验 ReceiveExtraAI 定长块起点</summary>
        [Conditional("DEBUG")]
        public static void BeginRead(string tag, BinaryReader reader) {
#if DEBUG
            Mark(tag + "|R", reader?.BaseStream);
#endif
        }

        /// <summary>校验 ReceiveExtraAI 定长块字节数(与 EndWrite 共用常量)</summary>
        [Conditional("DEBUG")]
        public static void EndRead(string tag, BinaryReader reader, int expectedBytes = -1) {
#if DEBUG
            Measure(tag + "|R", tag, "读侧", reader?.BaseStream, expectedBytes);
#endif
        }
    }
}
