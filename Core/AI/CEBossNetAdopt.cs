using System;

namespace CalamityEntropy.Core.AI
{
    /// <summary>客户端步长 ±1 帧计数采纳(超容差才覆写,服务端不调用)</summary>
    public static class CEBossNetAdopt
    {
        public static int AdoptFrameCounter(int local, int synced, int tolerance = CEBossNetMotion.TimerTolerance)
            => Math.Abs(synced - local) > tolerance ? synced : local;

        /// <summary>仅限帧计数槽(勿用于角度/比例)</summary>
        public static float AdoptFrameCounter(float local, float synced, float tolerance = CEBossNetMotion.TimerTolerance)
            => Math.Abs(synced - local) > tolerance ? synced : local;
    }
}
