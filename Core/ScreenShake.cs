using CalamityEntropy.Core.Construction;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Core
{
    public class ScreenShakeInfo(Vector2 ShakePosition, float ShakeStrength, int ShakeTime, float ShakeDirection, float ShakeAngleOffset, bool useDiatanceFade, int ShakeEffectDistance)
    {
        public bool UseDiatanceFade = useDiatanceFade;
        public int ShakeTime = 0;                       //已过帧数
        public int ShakeLifeTime = ShakeTime;           //总持续帧数
        public int ShakeEffectDistance = ShakeEffectDistance;  //衰减半径(px)
        public float ShakeStrength = ShakeStrength;
        public float ShakeAngleOffset = ShakeAngleOffset;      //随机角度偏置(弧度)
        public float ShakeDirection = ShakeDirection;          //基础方向(弧度)
        public Vector2 ShakePosition = ShakePosition;
        public void Update() {
            float Shake = MathHelper.Lerp(ShakeStrength, 0, EasingHandler.EaseOutCubic(ShakeTime / (float)ShakeLifeTime));
            if (UseDiatanceFade) {
                Player player = Main.LocalPlayer;

                float toPlayerLength = (ShakePosition - player.Center).Length();
                Shake *= 1 - (toPlayerLength / ShakeEffectDistance);
            }

            Main.screenPosition += Vector2.UnitX.RotatedBy(ShakeDirection).RotatedByRandom(ShakeAngleOffset) * Shake;
            ShakeTime++;
        }
    }
    public class ScreenShakeSystem : ModSystem
    {
        public static readonly List<ScreenShakeInfo> ScreenShakes = [];
        public override void ModifyScreenPosition() {
            if (ScreenShakes.Count == 0)
                return;

            foreach (ScreenShakeInfo shake in ScreenShakes) {
                shake.Update();
            }
            ScreenShakes.RemoveAll(s => s.ShakeTime >= s.ShakeLifeTime);
        }
        public static void AddScreenShakes(Vector2 shakePosition, float shakeStrength, int shakeLifeTime, float shakeDirection, float randomAngleoffset = MathHelper.TwoPi, bool useDistanceFade = true, int ShakeEffectDistance = 1000) {
            ScreenShakeInfo screenShakeInfo = new ScreenShakeInfo(shakePosition, shakeStrength, shakeLifeTime, shakeDirection, randomAngleoffset, useDistanceFade, ShakeEffectDistance);
            ScreenShakes.Add(screenShakeInfo);
        }
    }
}
