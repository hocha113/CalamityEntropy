using System;

namespace CalamityEntropy.Core.AI
{
    /// <summary>同步帧计数上的一次性触发器(窗内触发,越窗仅标记;服务端副作用仍判 IsServer,须为 class)</summary>
    public sealed class CEBossCue
    {
        public const int CatchUpGrace = 20;  //补发宽限(帧)

        private bool fired;
        private int periodicFired;

        public bool Fired => fired;  //已触发或已越窗

        /// <summary>进状态时调用</summary>
        public void Reset() {
            fired = false;
            periodicFired = 0;
        }

        /// <summary>递增计数触发</summary>
        public bool TryFire(float counter, int beat, int grace = CatchUpGrace) {
            if (fired || counter < beat) {
                return false;
            }
            fired = true;
            return counter <= beat + grace;
        }

        /// <summary>递减计数触发,窗口 [beat - grace, beat]</summary>
        public bool TryFireDescending(float countdown, int beat, int grace = CatchUpGrace) {
            if (fired || countdown > beat) {
                return false;
            }
            fired = true;
            return countdown >= beat - grace;
        }

        /// <summary>周期触发(不取模防跳帧/重放,无递减版)</summary>
        public bool TryFirePeriodic(float counter, int interval) {
            if (interval <= 0) {
                return false;
            }
            int due = (int)Math.Floor(counter / interval) + 1;
            if (due <= periodicFired) {
                return false;
            }
            periodicFired = due;
            return true;
        }

        public static bool Passed(float counter, int beat, int grace = CatchUpGrace)
            => counter > beat + grace;

        public static bool PassedDescending(float countdown, int beat, int grace = CatchUpGrace)
            => countdown < beat - grace;
    }
}
