namespace CalamityEntropy.Core.Construction
{
    public struct AnimationHandler(int slots)
    {
        public int[] CurAniProgress = new int[slots];    //当前帧
        public int[] TotalAniProgress = new int[slots];  //总帧数
        public float[] AuxFloat = new float[slots];
        public bool[] Finished = new bool[slots];
        public float[] RotSpeed = new float[slots];      //旋转速度增量
    }
    public class AnimationState
    {
        public const int Begin = 0;
        public const int Middle = 1;
        public const int End = 2;
    }
    public static class AnimationFunction
    {
        public static bool IsDone(this AnimationHandler animationHandler, int slot) => animationHandler.CurAniProgress[slot] == animationHandler.TotalAniProgress[slot];
        public static void IsDoneDirect(this ref AnimationHandler animationHandler, int slot) {
            if (animationHandler.IsDone(slot))
                animationHandler.Finished[slot] = true;
            else
                return;
        }
    }
}