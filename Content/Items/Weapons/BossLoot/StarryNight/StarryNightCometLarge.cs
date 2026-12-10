namespace CalamityEntropy.Content.Items.Weapons.BossLoot.StarryNight
{
    /// <summary>青蓝大彗星(200%伤,每波2颗)</summary>
    public sealed class StarryNightCometLarge : StarryNightComet
    {
        #region 调参旋钮
        public const float FlightSpeed = StarryNightCometSmall.FlightSpeed * 4f / 3f; //px/更新
        public const float DamageMult = 2f;
        //须在LargeLook前声明(静态字段按文本顺序初始化)
        public static readonly Color GlowColor = new(120, 196, 255);
        public static readonly Color TrailColor = new(100, 200, 255);
        public static readonly Color SparkColor = new(200, 235, 255);
        private static readonly Look LargeLook = new() {
            Speed = FlightSpeed,
            Hitbox = 26,
            Pivot = new Vector2(50f, 9f),       //60x18星核中心
            Glow = GlowColor,
            GlowRadius = 30f,
            GlowIntensity = 0.5f,
            Light = 0.9f,
            TwinkleScale = new Vector2(0.6f, 0.36f),
            TwinkleIntensity = 0.9f,
            Trail = TrailColor,
            TrailScale = 2.3f,                  //宽约28px
            TrailPoints = 36,                   //长约430px
            SparkleInterval = 4,
            SparkleMinScale = 0.22f,
            SparkleMaxScale = 0.34f,
            RingScale = 0.55f,                  //约86px直径
            FlashScale = 1f,
            SparkCount = 7,
            SparkScale = 0.045f,
            Spark = SparkColor,
            ImpactPitchMin = 0.8f,
            ImpactPitchMax = 0.95f,
            ImpactVolume = 0.4f,
        };
        #endregion

        protected override Look Style => LargeLook;
    }
}
