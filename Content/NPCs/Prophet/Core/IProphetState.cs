using CalamityEntropy.Core.AI;
using InnoVault.StateMachines;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.Prophet.Core
{
    /// <summary>写入 ai[3],CanHitPlayer 和 ModifyIncomingHit 按编号读取</summary>
    public enum ProphetStateIndex
    {
        RuneVolley = 0, //四轮符文弹
        Dash = 1, //三段冲刺
        RuneCluster = 2, //符文晶簇
        RuneTorrentFan = 3, //双层符文洪流
        RapidTorrent = 4, //速射符文洪流
        RingBlink = 5, //连续闪现环状符文
        RuneOrb = 6, //符文光球
        RuneImpact = 7, //符文冲击
        GrandLaser = 8, //大激光
        RuneDagger = 9, //符文飞匕
        VoidSpike = 10, //虚空触手
        AltRuneCharge = 11, //异形符文冲锋
    }

    /// <summary>以 Countdown 判定阶段帧,换招由宿主触发,OnUpdate 恒返回 null</summary>
    public abstract class ProphetStateBase : CEBossStateBase<ProphetStateContext>
    {
        public override int StateId => (int)StateIndex;
        public abstract ProphetStateIndex StateIndex { get; }
        public override string StateName => StateIndex.ToString();

        public override int TimeoutFrames => ProphetDirector.StateTimeoutFrames;

        /// <summary>超时按正常收招走轮换表(仅服务端选招)</summary>
        protected override IVaultState<ProphetStateContext> OnTimeout(ProphetStateContext ctx)
            => IsServer ? ProphetRotation.Pick(ctx) : null;

        /// <summary>客户端在倒计时归零、同步包未到前短暂走惯性漂移</summary>
        public sealed override IVaultState<ProphetStateContext> OnUpdate(ProphetStateContext ctx) {
            if (ctx.Countdown > 0) {
                RunAttack(ctx);
            }
            else {
                IdleDrift(ctx);
            }
            return null;
        }

        protected abstract void RunAttack(ProphetStateContext ctx);

        /// <summary>收招等待同步包时的惯性漂移</summary>
        private static void IdleDrift(ProphetStateContext ctx) {
            NPC npc = ctx.Npc;
            npc.rotation = npc.velocity.ToRotation();
            npc.velocity *= ProphetDirector.IdleDrag;
            npc.velocity += (ctx.Target.Center - npc.Center).SafeNormalize(Vector2.Zero) * ProphetDirector.IdleThrust;
        }

        /// <summary>常规弹幕伤害(NPC.damage / 6)</summary>
        protected static int ProjDamage(ProphetStateContext ctx)
            => ctx.Npc.damage / ProphetDirector.ProjDamageDivisor;

        /// <summary>符文结晶起手音</summary>
        protected static void CrystalCue(NPC npc) {
            if (!Main.dedServ) {
                SoundEngine.PlaySound(SoundID.Item9 with { Pitch = 0.2f, Volume = 0.85f, MaxInstances = 8 }, npc.Center);
                CEUtils.PlaySound("crystedge_spawn_crystal", Main.rand.NextFloat(0.8f, 1.2f), npc.Center);
            }
        }

        /// <summary>服务端生成敌对弹幕(owner 固定 -1)</summary>
        protected static void Shoot<T>(ProphetStateContext ctx, Vector2 pos, Vector2 velocity, int damage,
            float knockback, float ai0 = 0f, float ai1 = 0f, float ai2 = 0f) where T : ModProjectile {
            if (!IsServer) {
                return;
            }
            NPC npc = ctx.Npc;
            Projectile.NewProjectile(npc.GetSource_FromAI(), pos, velocity, ModContent.ProjectileType<T>(),
                damage, knockback, -1, ai0, ai1, ai2);
        }

        /// <summary>仅服务端瞬移并递增 TeleportSeq,同步落点供客户端补特效</summary>
        protected static void Teleport(ProphetStateContext ctx, Vector2 pos) {
            if (!IsServer) {
                return;
            }
            ctx.TeleportSeq++;
            ctx.TeleportPos = pos;
            ctx.Owner.TeleportTo(pos);
            ctx.Npc.netUpdate = true;
        }
    }
}
