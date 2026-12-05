using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 重力大跳:压缩蓄力 → 稍微倾斜地高高跃起 → 弧顶停顿重新锁定玩家并亮出落点 → 极速砸下 → 砸地两圈 20 发辉星 → 45 帧后接下一跳
    /// 一阶段 4 跳;二阶段 5 跳,每次砸地另放 4 发快速追踪玩家的蓝色辉星
    /// 位置由拍点和过线的起跳点、弧顶参考点、落点推出,速度写成"本帧要走的位移",拖尾与预测都还有意义;"站在空气上",落点在半空也照样砸
    /// </summary>
    [VaultState((int)VSlimeStateIndex.GravityJump, typeof(VSlimeStateContext))]
    public class VSlimeGravityJumpState : VSlimeStateBase
    {
        private const int RiseStart = VSlimeDirector.JumpCrouch;
        private const int HangStart = RiseStart + VSlimeDirector.JumpRise;
        private const int DiveStart = HangStart + VSlimeDirector.JumpHang;
        private const int ImpactAt = DiveStart + VSlimeDirector.JumpDive;

        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.GravityJump;

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            int count = VSlimeDirector.JumpCount(ctx.Phase);
            int cycle = VSlimeDirector.JumpCycle;
            if (Timer >= count * cycle) {
                return EndAttack(ctx);
            }
            int jump = Timer / cycle;
            int local = Timer - jump * cycle;
            int from = jump * cycle;
            Direct(ctx);
            ctx.RimGlow = 0.3f;

            if (At(from)) {
                TakeOff(ctx);
            }
            if (At(from + HangStart)) {
                Retarget(ctx);
            }
            if (At(from + ImpactAt)) {
                Impact(ctx);
            }

            Vector2 apex = Apex(ctx);
            if (local < RiseStart) {
                //蓄力:身体压扁,描边越来越亮
                float p = VSlimeDirector.Progress(local, 0, VSlimeDirector.JumpCrouch);
                npc.velocity *= 0.75f;
                ctx.Squash = 0.45f * p;
                ctx.RimGlow = 0.3f + 0.6f * p;
                if (local % 3 == 0) {
                    VSlimeVfx.Converge(npc.Center, 80f, 200f, DustID.PurpleTorch);
                }
            }
            else if (local < HangStart) {
                //腾起:水平匀速、竖直先快后慢,身体拉长
                float p = VSlimeDirector.Progress(local, RiseStart, VSlimeDirector.JumpRise);
                Vector2 pos = new Vector2(MathHelper.Lerp(ctx.LeapFrom.X, apex.X, p), MathHelper.Lerp(ctx.LeapFrom.Y, apex.Y, VSlimeDirector.EaseOut(p)));
                MoveTo(npc, pos);
                ctx.Squash = -0.4f * (1f - p);
            }
            else if (local < DiveStart) {
                //弧顶:悬停微微上浮,团起身子,落点标记亮起
                float p = VSlimeDirector.Progress(local, HangStart, VSlimeDirector.JumpHang);
                MoveTo(npc, apex - new Vector2(0f, 10f * MathF.Sin(p * MathHelper.Pi)));
                ctx.Squash = 0.2f;
                ShowMarker(ctx, p);
            }
            else if (local < ImpactAt) {
                //下砸:越砸越快,拉成一道竖条
                float p = VSlimeDirector.Progress(local, DiveStart, VSlimeDirector.JumpDive);
                MoveTo(npc, Vector2.Lerp(apex, ctx.LockedPoint2, VSlimeDirector.EaseIn(p)));
                ctx.Squash = -0.45f;
                ShowMarker(ctx, 1f);
                if (!Main.dedServ) {
                    VSlimeVfx.Stardust(npc.Center + Main.rand.NextVector2Circular(60f, 40f), 1, 1f, 3f, 0.9f);
                }
            }
            else {
                //落定:停在落点,弹簧自己回弹
                MoveTo(npc, ctx.LockedPoint2);
                ctx.RimGlow = 0.3f * (1f - VSlimeDirector.Progress(local, ImpactAt, 20));
            }
            return null;
        }

        /// <summary>直写位置不好对上预测,改成把本帧位移写进速度,由原版这一帧挪过去</summary>
        private static void MoveTo(NPC npc, Vector2 pos) {
            npc.velocity = pos - npc.Center;
        }

        /// <summary>弧顶:水平走到起跳点到落点的 35%,高度比两者里较高的那个再高 26 格</summary>
        private static Vector2 Apex(VSlimeStateContext ctx) {
            Vector2 a = ctx.LeapFrom;
            Vector2 b = ctx.LockedPoint;
            return new Vector2(MathHelper.Lerp(a.X, b.X, VSlimeDirector.JumpApexLean), Math.Min(a.Y, b.Y) - VSlimeDirector.JumpApexHeight);
        }

        private static void ShowMarker(VSlimeStateContext ctx, float k) {
            ctx.MarkerPos = ctx.LockedPoint2;
            ctx.MarkerStrength = k;
        }

        /// <summary>起跳拍:记下起跳点和此刻的玩家位置,弧顶据此定;压扁的身体一下子弹开</summary>
        private static void TakeOff(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            if (IsServer) {
                ctx.LeapFrom = npc.Center;
                ctx.LockedPoint = VSlimeDirector.ClampToArena(ctx, ctx.Target.Center, 200f);
                ctx.LockedPoint2 = ctx.LockedPoint;
                MarkNetUpdate(ctx);
            }
            ctx.Owner.KickSpring(-0.5f);
            VSlimeVfx.Sound(SoundID.Item167 with { Volume = 0.8f, Pitch = -0.4f, MaxInstances = 3 }, npc.Center);
        }

        /// <summary>弧顶拍:按玩家此刻的位置稍作外推,重新锁定落点;客户端在停顿的 12 帧里收到</summary>
        private static void Retarget(VSlimeStateContext ctx) {
            if (!IsServer) {
                return;
            }
            Vector2 aim = PredictTarget(ctx, VSlimeDirector.JumpLead);
            ctx.LockedPoint2 = VSlimeDirector.ClampToArena(ctx, aim, 200f);
            MarkNetUpdate(ctx);
        }

        /// <summary>砸地:两圈辉星错开半个间隔,外圈快内圈慢;二阶段再放 4 发追踪蓝辉星</summary>
        private static void Impact(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            ctx.Pulse = 0.7f;
            ctx.ShakeStrength = 0.6f;
            ctx.Owner.KickSpring(0.75f);
            VSlimeVfx.VoidBurst(npc.Center, 2.2f);
            VSlimeVfx.Stardust(npc.Center, 30, 4f, 13f, 1.2f);
            VSlimeVfx.Shake(npc.Center, 9f);
            VSlimeVfx.Cue("shockBlast", npc.Center, 0.9f, 0.8f, 3);
            VSlimeVfx.Sound(SoundID.Item14 with { Volume = 0.8f, Pitch = -0.5f, MaxInstances = 3 }, npc.Center);
            if (!IsServer) {
                return;
            }
            int n = VSlimeDirector.JumpRingCount;
            float baseAngle = (ctx.Target.Center - npc.Center).ToRotation();
            for (int i = 0; i < n; i++) {
                float a = baseAngle + MathHelper.TwoPi * i / n;
                Shoot<VSlimeStar>(ctx, npc.Center, a.ToRotationVector2() * VSlimeDirector.JumpRingFast, VSlimeDirector.DmgStar, VSlimeStar.ModeBurst, 1f, VSlimeDirector.JumpRingFast);
                float b = a + MathHelper.Pi / n;
                Shoot<VSlimeStar>(ctx, npc.Center, b.ToRotationVector2() * VSlimeDirector.JumpRingSlow, VSlimeDirector.DmgStar, VSlimeStar.ModeBurst, 1f, VSlimeDirector.JumpRingSlow);
            }
            if (ctx.Phase >= VSlimeForm.Singularity) {
                for (int i = 0; i < VSlimeDirector.JumpHomingCount; i++) {
                    float a = baseAngle + MathHelper.TwoPi * i / VSlimeDirector.JumpHomingCount + MathHelper.PiOver4;
                    Shoot<VSlimeStar>(ctx, npc.Center, a.ToRotationVector2() * VSlimeDirector.HomingSpeed, VSlimeDirector.DmgStar, VSlimeStar.ModeHoming);
                }
            }
        }
    }
}
