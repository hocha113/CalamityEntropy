using System;

namespace CalamityEntropy.Core.Construction
{
    /// <summary>缓动函数(输入 t 范围 0-1)</summary>
    public static class EasingHandler
    {
        public static float EaseInOutQuad(float t)
            => t < 0.5f ? 2f * t * t : 1f - (-2f * t + 2f) * (-2f * t + 2f) / 2f;
        public static float EaseOutExpo(float t)
            => t == 1f ? 1f : 1f - MathF.Pow(2f, -10f * t);
        public static float EaseInOutExpo(float t)
            => t < 0.5f ? 2 * t * t : 1 - MathF.Pow(-2 * t + 2, 2) / 2;
        public static float EaseInCubic(float t)
            => t * t * t;
        public static float EaseOutCubic(float t)
            => (float)(1 - Math.Pow(1 - t, 3));

        public static float EaseOutBack(float t) {
            if (t == 1)
                return 1;
            const float c1 = 1.70158f;
            const float c3 = c1 + 1;

            return (float)(1 + c3 * Math.Pow(t - 1, 3) + c1 * Math.Pow(t - 1, 2));
        }
        public static float EaseInBack(float t) {
            if (t == 1)
                return 1;
            const float c1 = 1.70158f;
            const float c3 = c1 + 1;

            return c3 * t * t * t - c1 * t * t;
        }
        public static float EaseInOutSin(float t) {
            float num = (float)Math.Sin(MathF.PI * t);
            return num;
        }
    }
}