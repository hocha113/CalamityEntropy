namespace CalamityEntropy.Content.Items.Weapons.BossLoot.StarryNight
{
    /// <summary>粉紫小彗星(100%伤,每波2颗)</summary>
    public sealed class StarryNightCometSmall : StarryNightComet
    {
        #region 调参旋钮
        public const float FlightSpeed = 9f; //px/更新(约18px/帧)
        //须在SmallLook前声明(静态字段按文本顺序初始化)
        public static readonly Color GlowColor = new(236, 140, 255);
        public static readonly Color TrailColor = new(226, 120, 255);
        public static readonly Color SparkColor = new(255, 205, 255);
        private static readonly Look SmallLook = new() {
            Speed = FlightSpeed,
            Hitbox = 18,
            Pivot = new Vector2(34f, 7f),       //42x14星核中心
            Glow = GlowColor,
            GlowRadius = 22f,
            GlowIntensity = 0.45f,
            Light = 0.6f,
            TwinkleScale = new Vector2(0.44f, 0.26f),
            TwinkleIntensity = 0.8f,
            Trail = TrailColor,
            TrailScale = 1.6f,                  //宽约19px
            TrailPoints = 26,                   //长约230px
            SparkleInterval = 6,
            SparkleMinScale = 0.16f,
            SparkleMaxScale = 0.26f,
            RingScale = 0.38f,                  //约60px直径
            FlashScale = 0.7f,
            SparkCount = 4,
            SparkScale = 0.035f,
            Spark = SparkColor,
            ImpactPitchMin = 1.15f,
            ImpactPitchMax = 1.35f,
            ImpactVolume = 0.28f,
        };
        #endregion

        protected override Look Style => SmallLook;
    }
}
