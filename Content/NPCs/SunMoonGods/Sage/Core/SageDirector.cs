using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core
{
    /// <summary>
    /// 星月贤者的全部数值,状态里只留姿态与亮度系数
    /// 一二阶段照搬先知的技能树,招式本体的节拍与参数直接读 ProphetDirector,这里只放贤者自己的部分
    /// 伤害存普通档基值,专家和大师由原版在血量缩放与命中结算时乘
    /// </summary>
    public static class SageDirector
    {
        //==================== 基础数值 ====================

        /// <summary>普通 / 专家 / 大师 = 320000 / 640000 / 960000,原版缩放即是</summary>
        public const int BaseLife = 320000;
        /// <summary>接触 144 / 288 / 432,只在冲刺类招式里开</summary>
        public const int BaseDamage = 144;
        public const int BaseDefense = 60;
        public const float DamageReduction = 0.18f;
        /// <summary>一阶段 100%→50%,二阶段 50%→0,归零后进尾杀</summary>
        public const float Phase2LifeRatio = 0.5f;
        public const float MaxFindDistance = 6400f;
        public const int NoTargetDespawnFrames = 150;
        /// <summary>午夜的刻数:夜晚 32400 刻从 19:30 起算,4.5 小时后是 0:00</summary>
        public const double MidnightTime = 16200.0;

        //==================== 伤害档(普通档基值) ====================
        //敌对弹幕命中玩家时原版乘 2 再乘难度倍率 1 / 2 / 3

        /// <summary>全部弹幕取接触的 75%:54 × 2 = 108 = 144 × 0.75</summary>
        public const int DmgProj = 54;
        /// <summary>激光取接触的 100%:72 × 2 = 144</summary>
        public const int DmgLaser = 72;
        /// <summary>全部伤害附带灵魂紊乱 6 秒,尾杀的彗星 3 秒,不随难度变</summary>
        public const int SoulDisorderFrames = 6 * 60;
        public const int CometSoulDisorderFrames = 3 * 60;

        //==================== 节奏 ====================

        /// <summary>
        /// 技能切换速度提升 50%:每招最后一个与本体相关的动作之后的空档缩到 1 / 1.5,招内节拍不变
        /// 先知没有连接段,招与招的空档就是这段尾巴
        /// </summary>
        public const float SwitchSpeedup = 1.5f;
        public const int AttackTimeoutFrames = 60 * 14;
        /// <summary>冲刺类招式起冲前这么多帧星光向嘴前收拢,是代替预警线的读招信号</summary>
        public const int DashGatherFrames = 12;
        /// <summary>朝向每帧追目标角的比例</summary>
        public const float TurnRate = 0.12f;

        //==================== 演出 ====================

        /// <summary>出场 150 帧:0-110 星门展开本体淡入,110 爆闪展翼,110-150 落定</summary>
        public const int EntranceDuration = 150;
        public const int EntranceBurstFrame = 110;
        public const float EntranceSpawnHeight = 320f;
        /// <summary>转二阶段 100 帧:0-50 聚星,50 爆闪并切阶段,50-100 落定</summary>
        public const int ShiftDuration = 100;
        public const int ShiftBurstFrame = 50;
        /// <summary>死亡 170 帧:0-120 星爆逐个炸开,120 十字星爆,120-170 星尘散尽</summary>
        public const int DeathDuration = 170;
        public const int DeathNovaFrame = 120;
        /// <summary>客户端计时可能落后几帧,收到击杀包时不把自己救活</summary>
        public const int DeathKillTolerance = 10;

        //==================== 尾杀:可见区与白雾 ====================

        /// <summary>可见区半径 30 格</summary>
        public const float FogRadius = 30f * 16f;
        /// <summary>白雾 60 帧涌起,这段时间圆心跟着玩家,涌满后钉死</summary>
        public const int FogIn = 60;
        public const int FogOut = 60;
        /// <summary>本体退到圆心正上方这么远,已在雾墙以外;淡出帧数</summary>
        public const float FinaleHideLift = FogRadius + 200f;
        public const int FinaleHideFrames = 40;
        /// <summary>白雾浓度过半才开始给认知错乱</summary>
        public const float DisarrayFogThreshold = 0.5f;
        /// <summary>雾里每帧把认知错乱续到这么多帧,回到圈内后照常倒数消失</summary>
        public const int DisarrayRefreshFrames = 30;
        /// <summary>认知错乱每秒失去 100 点生命</summary>
        public const int DisarrayLifePerSecond = 100;

        //==================== 尾杀 1:蓝色坠星(照搬原三阶段的流星雨) ====================

        /// <summary>进入尾杀 2 秒后开始,共 8 轮,每 40 帧一轮</summary>
        public const int CometStart = 120;
        public const int CometWaves = 8;
        public const int CometWaveInterval = 40;
        /// <summary>每轮 13 道航线,相邻航线间距 140,航线与水平夹 1.05 弧度,左右两个方向逐轮交替</summary>
        public const int CometLanes = 13;
        public const float CometSpacing = 140f;
        public const float CometAngle = 1.05f;
        /// <summary>彗星出生点沿航线退到玩家上方的距离</summary>
        public const float CometSpawnDistance = 900f;
        /// <summary>预告 40 帧,同一轮里相邻航线错开 2 帧起飞</summary>
        public const int MeteorTelegraph = 40;
        public const int CometRipple = 2;
        public const float MeteorSpeed = 30f;
        public const int MeteorFlyFrames = 70;
        public const float MeteorHitRadius = 16f;
        public static int CometEnd => CometStart + (CometWaves - 1) * CometWaveInterval + MeteorTelegraph + (CometLanes - 1) * CometRipple + MeteorFlyFrames;

        //==================== 尾杀 2:Boss 简影 ====================

        /// <summary>坠星结束 1 秒后开始,每 15 帧一个,持续 7.5 秒,共 30 个</summary>
        public static int ShadowStart => CometEnd + 60;
        public const int ShadowInterval = 15;
        public const int ShadowWindow = 450;
        public static int ShadowCount => ShadowWindow / ShadowInterval;
        /// <summary>预警 40 帧后起飞,速度 24</summary>
        public const int ShadowWarn = 40;
        public const float ShadowSpeed = 24f;
        /// <summary>影子从圈外这么远的雾里出发,飞到另一侧同样远处消失</summary>
        public const float ShadowMargin = 320f;
        /// <summary>航线离玩家的横向偏移上限,保证每一道都真的扫过玩家附近</summary>
        public const float ShadowAimSpread = 140f;
        /// <summary>航线与水平夹角的范围,斜着飞,不走正横或正竖</summary>
        public const float ShadowAngleMin = 0.35f;
        public const float ShadowAngleMax = 1.2f;
        /// <summary>出发圈的半径:可见区外再退 ShadowMargin,影子从这个圈上出发,飞到圈的另一侧消失</summary>
        public static float ShadowRing => FogRadius + ShadowMargin;
        /// <summary>航程上限是出发圈的直径,实际航程是航线在出发圈里的弦长</summary>
        public static float ShadowPath => 2f * ShadowRing;
        public static int ShadowFlyFrames => (int)System.MathF.Ceiling(ShadowPath / ShadowSpeed);
        public static int ShadowEnd => ShadowStart + (ShadowCount - 1) * ShadowInterval + ShadowWarn + ShadowFlyFrames;
        /// <summary>五种简影依次登场,相邻两个不重样:0 魔眼、2 机械骷髅王、4 血肉墙、1 骷髅王、3 魔焰眼</summary>
        public const int ShadowKinds = 5;
        public static int ShadowKindFor(int index) => index * 2 % ShadowKinds;

        //==================== 尾杀 3:白色十字爆炸(喵喵炸弹换色) ====================

        /// <summary>影子结束 1.25 秒后开始,持续 7.5 秒</summary>
        public static int CrossStart => ShadowEnd + 75;
        public const int CrossWindow = 450;
        /// <summary>每批 2 个,间隔从 30 帧在 3 秒内线性缩到 20 帧</summary>
        public const int CrossPerBatch = 2;
        public const int CrossIntervalStart = 30;
        public const int CrossIntervalEnd = 20;
        public const int CrossRampFrames = 180;
        /// <summary>闪光预告 0.5 秒后炸开,判定 4 帧,余光 16 帧</summary>
        public const int CrossTelegraph = 30;
        public const int CrossBlastFrames = 4;
        public const int CrossFade = 16;
        /// <summary>喵喵炸弹未强化的十字:每臂 320 像素,判定宽 26</summary>
        public const int CrossArm = 320;
        public const int CrossWidth = 26;
        /// <summary>落点在玩家周围这么大的圆里</summary>
        public const float CrossScatter = 260f;
        /// <summary>闪光中心离可见区边缘至少这么远,十字的中心总落在看得见的地方</summary>
        public const float CrossEdgeKeep = 60f;
        public static int CrossEnd => CrossStart + CrossWindow + CrossTelegraph + CrossBlastFrames + CrossFade;
        public static int FinaleEnd => CrossEnd + FogOut;

        /// <summary>每批十字闪光相对 CrossStart 的帧,间隔按已过时间从 30 线性缩到 20,3 秒后保持 20</summary>
        public static readonly int[] CrossBatches = BuildCrossBatches();

        private static int[] BuildCrossBatches() {
            System.Collections.Generic.List<int> list = new();
            float t = 0f;
            while (t < CrossWindow) {
                list.Add((int)t);
                t += MathHelper.Lerp(CrossIntervalStart, CrossIntervalEnd, MathHelper.Clamp(t / CrossRampFrames, 0f, 1f));
            }
            return list.ToArray();
        }

        //==================== 尾杀:本体 ====================

        /// <summary>雾散前这么多帧本体从可见区中心的星尘里重新凝出来</summary>
        public const int FinaleReformFrames = 40;
        /// <summary>尾杀里所有玩家都失效这么久就离场</summary>
        public const int FinaleNoTargetFrames = 150;

        //==================== 表现 ====================

        /// <summary>嘴部到本体中心的距离,弹幕从这里出</summary>
        public const float MuzzleDistance = 62f;
        /// <summary>月轮常态亮度,二阶段抬高</summary>
        public static float CrestIdle(int phase) => phase >= 2 ? 0.5f : 0.26f;
        /// <summary>月轮的弧长:一阶段新月,二阶段合成整环</summary>
        public static float CrestArc(int phase) => phase >= 2 ? MathHelper.TwoPi : MathHelper.Pi * 0.8f;
        public const float SkyFadePerTick = 0.02f;
        /// <summary>瞬移两端的星爆大小</summary>
        public const float TeleportBurst = 1.2f;

        /// <summary>已经过的帧数在区间里的进度,钳到 0..1</summary>
        public static float Progress(int timer, int from, int length)
            => length <= 0 ? 1f : MathHelper.Clamp((timer - from) / (float)length, 0f, 1f);
    }
}
