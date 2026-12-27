using CalamityEntropy.Core.AI;

namespace CalamityEntropy.Content.NPCs.VoidSlime.Core
{
    /// <summary>形态号写入ai[2]:虚空史莱姆/史莱姆归墟/奇点史莱姆/死兆星</summary>
    public static class VSlimeForm
    {
        public const int Void = 1; //一阶段(100%->50%)
        public const int Maelstrom = 2; //归墟大漩涡,无敌
        public const int Singularity = 3; //二阶段(回满后100%->40%)
        public const int DeathStar = 4; //三阶段与尾杀(ftw名宇宙之卵)
    }

    /// <summary>状态运动意图,由宿主执行</summary>
    public enum VSlimeMoveMode
    {
        Hold, //默认指数刹停
        HoverTo, //带减速带飞向目标
        Orbit, //绕玩家画弧(衔接段)
        Direct, //状态直接写速度
    }

    /// <summary>本体外观形态,宿主在相邻形态间过渡</summary>
    public enum VSlimeShape
    {
        Slime, //果冻本体(按形态切贴图)
        Portal, //旋转星门
        Vortex, //归墟大漩涡
        MiniHole, //凝胶冲刺小黑洞(半径见FormRadius)
        Hole, //终极黑洞(半径见FormRadius)
        Meteor, //开场坠落流星
        Hidden, //隐藏本体
    }

    /// <summary>同步字段联机同步,每帧声明字段在BeginFrameDefaults重置</summary>
    public class VSlimeStateContext : CEBossStateContext
    {
        public VoidSlime Owner { get; set; }

        #region 同步状态
        public int PendingState { get; set; } = -1; //下招状态号,-1为无
        public int SideDir { get; set; } = 1; //侧向±1,每手翻转
        public Vector2 AnchorPos { get; set; } //传送与跃迁落点
        public Vector2 LeapFrom { get; set; } //跃迁起点
        public Vector2 LockedPoint { get; set; } //锁定点1
        public Vector2 LockedPoint2 { get; set; } //锁定点2
        public float LockedAngle { get; set; } //锁定角度(弧度)
        public int RollSeed { get; set; } //本招随机种子(各端一致)
        public int Combo { get; set; } //招内计数
        public int BlinkTimer { get; set; } //传送计时(前缩进,过半换位,后吐出)
        public int NoContactTimer { get; set; }
        public bool ArenaActive { get; set; }
        public Vector2 ArenaCenter { get; set; }
        public float ArenaRadius { get; set; } //限制圈当前半径(px)
        public bool Dying { get; set; } //尾杀开始,CheckDead拦住真死
        public bool DeathFinished { get; set; }
        #endregion

        #region 声明:运动
        public VSlimeMoveMode Mode { get; set; }
        public Vector2 MoveTarget { get; set; }
        public float MoveSpeed { get; set; }
        public float Accel { get; set; } = 0.1f;
        public float SlowRadius { get; set; } = 120f;
        public bool ArenaFollow { get; set; } = true; //本帧圈心跟随本体
        public float ArenaRadiusTarget { get; set; } //目标圈半径(px)
        #endregion

        #region 声明:判定
        public bool NoContact { get; set; }
        public bool Invulnerable { get; set; } //过场不可受伤
        public float HazardRadius { get; set; } //圆形接触半径(px,0用本体框)
        public int ContactBase { get; set; } //接触弹幕基础伤害(0用本体接触伤)
        public Vector2 HitboxTarget { get; set; } //目标受击框(零用形态默认)
        public float PullStrength { get; set; } //对本地玩家吸力(px/帧)
        public float PullRange { get; set; } //吸力半径(px)
        public float DamageReduction { get; set; } = VSlimeDirector.DamageReduction; //常态22.5%,各端同算
        #endregion

        #region 本地表现
        public VSlimeShape Shape { get; set; }
        public float Squash { get; set; } //弹簧目标(-0.4~0.5,正压扁负拉长)
        public bool SuppressHitSquash { get; set; } //屏蔽受击压扁(蓄力/引导/跃迁/变身)
        public float Swell { get; set; } //整体放大量(0原大)
        public float RimGlow { get; set; } //描边强度0..1
        public float Outline { get; set; } //起手发光描边0..1
        public float TrailBoost { get; set; } //残影加强0..1
        public float BodyGlow { get; set; } //全身白热0..1
        public float Pulse { get; set; } //爆闪脉冲0..1(自衰减)
        public float AlphaDeclared { get; set; } = float.NaN; //透明度(NaN拉回1)
        public float ShakeStrength { get; set; } //绘制抖动0..1(自衰减)
        public float PortalOpen { get; set; } //传送门开度0..1
        public float FormRadius { get; set; } //漩涡/黑洞可见半径(px)
        public float Halo { get; set; } //奇点头顶十字星环0..1
        public int OrbitComets { get; set; } //环身彗星只数
        public float CircleStrength { get; set; } //归墟法阵亮度0..1
        public float CircleAngle { get; set; } //法阵与星座公转角(弧度)
        public float SkyIntensity { get; set; } = 1f; //天幕强度0..1
        public float SkyDarkness { get; set; } //天幕压黑0..1
        public Vector2 CameraFocus { get; set; } //开场镜头焦点
        public float CameraWeight { get; set; } //镜头权重0..1
        public float FanAngle { get; set; } //星辰利箭首道角(弧度)
        public int FanCount { get; set; }
        public float FanStrength { get; set; } //0..1
        public Vector2 MarkerPos { get; set; } //落点标记位置
        public float MarkerStrength { get; set; } //0..1
        public float DashLine { get; set; } //凝胶冲刺预警线0..1(LockedPoint到LockedPoint2)
        public float Blackout { get; set; } //尾杀全屏黑幕0..1(在本体前铺满)
        public float RayBurst { get; set; } //尾杀放射白光0..1(本体隐去仍画)
        #endregion

        /// <summary>形态常态圈半径(一阶段120格,归墟起90格)</summary>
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
            DamageReduction = VSlimeDirector.DamageReduction;

            Shape = VSlimeShape.Slime;
            Squash = 0f;
            SuppressHitSquash = false;
            Swell = 0f;
            RimGlow = 0f;
            Outline = 0f;
            TrailBoost = 0f;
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
            FanCount = 0;
            FanStrength = 0f;
            MarkerStrength = 0f;
            DashLine = 0f;
            Blackout = 0f;
            RayBurst = 0f;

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
