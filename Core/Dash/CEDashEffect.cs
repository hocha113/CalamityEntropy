using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Core.Dash
{
    /// <summary>OnHit 撞击输出(Damage=0 不结算,引擎自动套职业加成与暴击)</summary>
    public struct CEDashHit
    {
        public int Damage;
        public float Knockback;
        public int PlayerImmuneFrames;
        public DamageClass DamageClass;  //默认 Generic
    }

    /// <summary>单次冲刺运行时状态(效果本体为无状态单例)</summary>
    public sealed class CEDashState
    {
        public CEDashEffect Effect;
        public CEDashEnhancer Enhancer;
        public Vector2 Direction;                        //单位方向
        public int Timer;                                //首帧为 0
        public Vector2 EntryVelocity;                    //起手速度
        public int Duration;                             //帧
        public float[] Speeds = Array.Empty<float>();    //每帧位移(px)
        public bool Remote;                              //远端仅播视觉
        public int HitCount;
        public readonly HashSet<int> HitNPCs = new();
        public object EffectData;                        //效果私有槽
        public object EnhancerData;                      //强化器私有槽

        public bool Horizontal => Direction.Y == 0f;
        public float Progress => Duration <= 0 ? 1f : MathHelper.Clamp(Timer / (float)Duration, 0f, 1f);
        public float CurrentSpeed => Timer >= 0 && Timer < Speeds.Length ? Speeds[Timer] : 0f;
        public bool Invincible => Effect.Invincible || (Enhancer != null && Enhancer.Invincible);  //含弹幕无敌
        public bool Enhanced => Enhancer != null;
        public int HorizontalSign(Player player) => Direction.X != 0f ? Math.Sign(Direction.X) : player.direction;
    }

    /// <summary>无状态冲刺效果基类(无参构造,禁止持有随冲刺变化的字段;饰品在 UpdateAccessory 调 Offer)</summary>
    public abstract class CEDashEffect
    {
        public abstract string ID { get; }                     //写入 LastUsedDashID 供联机反查
        public virtual int Priority => 0;                      //高者接管,同级后登记者优先
        public virtual bool UsesDoubleTap => true;             //false 仅响应热键
        public virtual bool Omnidirectional => false;          //允许双击上下
        public virtual ModKeybind Hotkey => null;
        public virtual Vector2? HotkeyDirection(Player player) => null;  //null 则不起手
        public virtual bool CanInterrupt => false;
        public virtual bool ExternalMotion => false;           //原版驱动,引擎不写速度与判墙
        public abstract int Duration { get; }                  //帧
        public abstract float Distance { get; }                //自由空间总位移(px)
        public virtual int Cooldown => 30;                     //结束后锁定帧
        public virtual float Curve => 2f;                      //缓出指数(1 线性)
        public virtual float GravityMult => 0.3f;
        public virtual bool DampVertical => true;              //水平冲刺且未按跳时衰减竖直速度
        public virtual float VerticalRetain => 0.35f;          //全程竖直保留比
        public virtual float ExitVerticalCarry => 0.6f;        //收尾返还起手竖直速度比例
        public virtual bool Invincible => false;               //全程无敌(含弹幕)
        public virtual bool HitsEnemies => false;              //穿敌并触发 OnHit
        public virtual bool IgnorePlatforms => false;
        public virtual bool YieldsToOtherDashes => false;      //仅向上补速且不写 dashDelay
        public virtual bool CanBeEnhanced => true;

        public virtual float EndSpeed(Player player, Vector2 direction) {
            if (direction.Y != 0f)
                return 4f;
            return MathHelper.Clamp(Math.Max(player.accRunSpeed, player.maxRunSpeed), 3f, 9f);
        }

        /// <summary>调用前已排除坐骑、被控、死亡与锁定帧</summary>
        public virtual bool CanStart(Player player) => true;

        public virtual void OnStart(Player player, CEDashState state) { }  //仅本地
        public virtual void OnVisuals(Player player, CEDashState state) { }  //位移后,本地与远端均调
        public virtual void OnHit(Player player, NPC npc, CEDashState state, ref CEDashHit hit) { }  //每怪每次冲刺仅触发一次
        public virtual void OnEnd(Player player, CEDashState state) { }  //本地与远端均调
    }

    /// <summary>无状态冲刺强化器单例</summary>
    public abstract class CEDashEnhancer
    {
        public abstract string ID { get; }
        public abstract bool TryConsume(Player player);  //仅本地
        public virtual float SpeedMult => 1.2f;          //同时放大位移与收尾速度
        public virtual bool Invincible => true;

        public virtual void OnStart(Player player, CEDashState state) { }
        public virtual void OnVisuals(Player player, CEDashState state) { }
        public virtual void OnEnd(Player player, CEDashState state) { }
    }

    /// <summary>原版 DashMovement 代理,仅跟踪无敌与强化视觉</summary>
    public sealed class CEVanillaDashEffect : CEDashEffect
    {
        public override string ID => "VanillaDash";
        public override bool UsesDoubleTap => false;
        public override bool ExternalMotion => true;
        public override int Duration => 30;  //远端视觉时长(本地看 dashDelay>=0)
        public override float Distance => 0f;
        public override int Cooldown => 0;
        public override bool CanBeEnhanced => true;
    }
}
