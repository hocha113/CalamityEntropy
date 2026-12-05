using CalamityEntropy.Core.AI;

namespace CalamityEntropy.Content.NPCs.VoidSlime.Core
{
    /// <summary>形态号写在 ai[2]:虚空史莱姆 → 史莱姆归墟 → 奇点史莱姆 → 死兆星</summary>
    public static class VSlimeForm
    {
        /// <summary>一阶段,100%→50%</summary>
        public const int Void = 1;
        /// <summary>转阶段的黑色大漩涡,名字换成史莱姆归墟,全程无敌</summary>
        public const int Maelstrom = 2;
        /// <summary>二阶段,回满后 100%→40%</summary>
        public const int Singularity = 3;
        /// <summary>三阶段与尾杀,ftw 叫宇宙之卵</summary>
        public const int DeathStar = 4;
    }

    /// <summary>状态声明意图,宿主统一落地</summary>
    public enum VSlimeMoveMode
    {
        /// <summary>未声明,指数刹停</summary>
        Hold,
        /// <summary>朝目标点飞,带减速带</summary>
        HoverTo,
        /// <summary>绕玩家画弧游动,连接段用</summary>
        Orbit,
        /// <summary>状态自己写速度</summary>
        Direct,
    }

    /// <summary>本体的外形,宿主在相邻两种之间做过渡</summary>
    public enum VSlimeShape
    {
        /// <summary>果冻本体,按形态换贴图</summary>
        Slime,
        /// <summary>旋转的星门</summary>
        Portal,
        /// <summary>归墟的黑色大漩涡</summary>
        Vortex,
        /// <summary>三体运动里化成的恒星</summary>
        Star,
        /// <summary>终极黑洞,半径读 FormRadius,死兆星缩在视界里</summary>
        Hole,
        /// <summary>坠落的流星,开场用</summary>
        Meteor,
        /// <summary>不画本体</summary>
        Hidden,
    }

    /// <summary>事实字段要过线,声明每帧清回默认,漏声明就回到无害值</summary>
    public class VSlimeStateContext : CEBossStateContext
    {
        public VoidSlime Owner { get; set; }

        #region 事实:过线
        /// <summary>连接段开头选定的下一招,-1 为无;各端都按它的锚点画弧游动</summary>
        public int PendingState { get; set; } = -1;
        /// <summary>侧向 ±1,每手翻转</summary>
        public int SideDir { get; set; } = 1;
        /// <summary>传送与跃迁的落点</summary>
        public Vector2 AnchorPos { get; set; }
        /// <summary>跃迁的起点</summary>
        public Vector2 LeapFrom { get; set; }
        /// <summary>出手前锁死的点</summary>
        public Vector2 LockedPoint { get; set; }
        /// <summary>第二个锁定点</summary>
        public Vector2 LockedPoint2 { get; set; }
        /// <summary>出手前锁死的角度,单位是弧度</summary>
        public float LockedAngle { get; set; }
        /// <summary>本招的随机种子,各端用它算同一组偏移</summary>
        public int RollSeed { get; set; }
        /// <summary>招内计数</summary>
        public int Combo { get; set; }
        /// <summary>大于 0 正在传送:前段缩进星门,过半换位,后段吐出来</summary>
        public int BlinkTimer { get; set; }
        public int NoContactTimer { get; set; }
        public bool ArenaActive { get; set; }
        public Vector2 ArenaCenter { get; set; }
        /// <summary>限制圈当前半径,单位是像素</summary>
        public float ArenaRadius { get; set; }
        /// <summary>尾杀已开始,CheckDead 拦住真死</summary>
        public bool Dying { get; set; }
        public bool DeathFinished { get; set; }
        #endregion

        #region 声明:运动
        public VSlimeMoveMode Mode { get; set; }
        public Vector2 MoveTarget { get; set; }
        public float MoveSpeed { get; set; }
        public float Accel { get; set; } = 0.1f;
        public float SlowRadius { get; set; } = 120f;
        /// <summary>本帧圈心跟随本体</summary>
        public bool ArenaFollow { get; set; } = true;
        /// <summary>限制圈半径的目标值,不声明按形态取常态值</summary>
        public float ArenaRadiusTarget { get; set; }
        #endregion

        #region 声明:判定
        public bool NoContact { get; set; }
        /// <summary>演出态声明,本帧不可受伤</summary>
        public bool Invulnerable { get; set; }
        /// <summary>圆形接触判定的半径,0 用本体判定框</summary>
        public float HazardRadius { get; set; }
        /// <summary>本帧接触伤害按弹幕倍率换算的基础伤害,0 用本体三档接触伤害</summary>
        public int ContactBase { get; set; }
        /// <summary>受击判定框的目标边长,零向量用形态默认值</summary>
        public Vector2 HitboxTarget { get; set; }
        /// <summary>对本地玩家的吸力,单位是像素每帧,0 为无</summary>
        public float PullStrength { get; set; }
        /// <summary>吸力的作用半径,单位是像素</summary>
        public float PullRange { get; set; }
        #endregion

        #region 声明:表现(纯本地,不过线)
        public VSlimeShape Shape { get; set; }
        /// <summary>弹簧形变的目标:正值压扁,负值拉长,约 -0.4 到 0.5</summary>
        public float Squash { get; set; }
        /// <summary>整体放大量,0 为原大</summary>
        public float Swell { get; set; }
        /// <summary>描边强度 0..1</summary>
        public float RimGlow { get; set; }
        /// <summary>全身白热叠层 0..1</summary>
        public float BodyGlow { get; set; }
        /// <summary>爆闪脉冲 0..1,自衰减</summary>
        public float Pulse { get; set; }
        /// <summary>透明度声明,NaN 时宿主拉回 1</summary>
        public float AlphaDeclared { get; set; } = float.NaN;
        /// <summary>全身抖动 0..1,只是绘制偏移,自衰减</summary>
        public float ShakeStrength { get; set; }
        /// <summary>传送门开度 0..1</summary>
        public float PortalOpen { get; set; }
        /// <summary>漩涡与恒星的可见半径,单位是像素</summary>
        public float FormRadius { get; set; }
        /// <summary>头顶白色十字星环与周身白光 0..1,奇点形态常亮</summary>
        public float Halo { get; set; }
        /// <summary>环绕本体的彗星史莱姆只数</summary>
        public int OrbitComets { get; set; }
        /// <summary>归墟法阵亮度 0..1</summary>
        public float CircleStrength { get; set; }
        /// <summary>归墟法阵与星座的公转角,由状态按 Timer 推出</summary>
        public float CircleAngle { get; set; }
        /// <summary>天幕存在强度 0..1</summary>
        public float SkyIntensity { get; set; } = 1f;
        /// <summary>天幕压黑程度 0..1,尾杀拉满</summary>
        public float SkyDarkness { get; set; }
        /// <summary>开场镜头焦点与强度,强度为 0 不接管镜头</summary>
        public Vector2 CameraFocus { get; set; }
        public float CameraWeight { get; set; }
        /// <summary>彩虹激光起点的棱镜星环 0..1</summary>
        public float Prism { get; set; }
        /// <summary>落点标记,强度为 0 不画</summary>
        public Vector2 MarkerPos { get; set; }
        public float MarkerStrength { get; set; }
        /// <summary>尾杀爆炸后留下的残核亮度 0..1 与大小倍率,本体隐去后照样画</summary>
        public float CoreGlow { get; set; }
        public float CoreSize { get; set; } = 1f;
        /// <summary>白色十字闪光 0..1</summary>
        public float CrossFlash { get; set; }
        #endregion

        /// <summary>形态的常态圈半径:一阶段 120 格,归墟起 90 格</summary>
        public float DefaultArenaRadius => Phase >= VSlimeForm.Maelstrom ? VSlimeDirector.ArenaMaelstromRadius : VSlimeDirector.ArenaRadius;

        public override void BeginFrameDefaults() {
            base.BeginFrameDefaults();
            Mode = VSlimeMoveMode.Hold;
            MoveSpeed = 0f;
            Accel = 0.1f;
            SlowRadius = 120f;
            ArenaFollow = true;
            ArenaRadiusTarget = DefaultArenaRadius;

            NoContact = false;
            Invulnerable = false;
            HazardRadius = 0f;
            ContactBase = 0;
            HitboxTarget = Vector2.Zero;
            PullStrength = 0f;
            PullRange = 0f;

            Shape = VSlimeShape.Slime;
            Squash = 0f;
            Swell = 0f;
            RimGlow = 0f;
            BodyGlow = 0f;
            AlphaDeclared = float.NaN;
            PortalOpen = 0f;
            FormRadius = 0f;
            Halo = Phase == VSlimeForm.Singularity ? 1f : 0f;
            OrbitComets = 0;
            CircleStrength = 0f;
            SkyIntensity = 1f;
            SkyDarkness = 0f;
            CameraWeight = 0f;
            Prism = 0f;
            MarkerStrength = 0f;
            CoreGlow = 0f;
            CoreSize = 1f;
            CrossFlash = 0f;

            Pulse *= 0.9f;
            if (Pulse < 0.02f) {
                Pulse = 0f;
            }
            ShakeStrength *= 0.84f;
            if (ShakeStrength < 0.02f) {
                ShakeStrength = 0f;
            }
        }
    }
}
