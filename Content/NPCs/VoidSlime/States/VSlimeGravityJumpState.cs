using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 重力大跳:蓄力跃至弧顶重锁落点后极速下砸,砸地爆双圈辉星(一阶段4跳18发/二阶段5跳20发)
    /// 位置按阶段帧与同步起落点插值,以速度写出位移保留拖尾与预测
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
            int cycle = VSlimeDirector.JumpCycle(ctx.Phase);
            if (Timer >= count * cycle) {
                return EndAttack(ctx);
            }
            int jump = Timer / cycle;
            int local = Timer - jump * cycle;
            int from = jump * cycle;
            Direct(ctx);
            ctx.RimGlow = 0.3f;
            ctx.SuppressHitSquash = local < ImpactAt;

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
                //蓄力
                float p = VSlimeDirector.Progress(local, 0, VSlimeDirector.JumpCrouch);
                npc.velocity *= 0.75f;
                ctx.Squash = 0.45f * p;
                ctx.RimGlow = 0.3f + 0.6f * p;
                if (local % 3 == 0) {
                    VSlimeVfx.Converge(npc.Center, 80f, 200f, DustID.PurpleTorch);
                }
            }
            else if (local < HangStart) {
                //腾起
                float p = VSlimeDirector.Progress(local, RiseStart, VSlimeDirector.JumpRise);
                Vector2 pos = new Vector2(MathHelper.Lerp(ctx.LeapFrom.X, apex.X, p), MathHelper.Lerp(ctx.LeapFrom.Y, apex.Y, VSlimeDirector.EaseOut(p)));
                MoveTo(npc, pos);
                ctx.Squash = -0.4f * (1f - p);
            }
            else if (local < DiveStart) {
                //弧顶重锁
                float p = VSlimeDirector.Progress(local, HangStart, VSlimeDirector.JumpHang);
                MoveTo(npc, apex - new Vector2(0f, 10f * MathF.Sin(p * MathHelper.Pi)));
                ctx.Squash = 0.2f;
                ShowMarker(ctx, p);
            }
            else if (local < ImpactAt) {
                //下砸
                float p = VSlimeDirector.Progress(local, DiveStart, VSlimeDirector.JumpDive);
                MoveTo(npc, Vector2.Lerp(apex, ctx.LockedPoint2, VSlimeDirector.EaseIn(p)));
                ctx.Squash = -0.45f;
                ctx.TrailBoost = 1f;
                ShowMarker(ctx, 1f);
                if (!Main.dedServ) {
                    VSlimeVfx.Stardust(npc.Center + Main.rand.NextVector2Circular(60f, 40f), 2, 1f, 3f, 0.9f);
                    Dust d = Dust.NewDustPerfect(npc.Center + Main.rand.NextVector2Circular(50f, 30f), DustID.RainbowMk2, -npc.velocity * 0.15f, 0, VSlimeVfx.Lavender, 1.2f);
                    d.noGravity = true;
                }
            }
            else {
                //落定
                MoveTo(npc, ctx.LockedPoint2);
                ctx.RimGlow = 0.3f * (1f - VSlimeDirector.Progress(local, ImpactAt, 20));
            }
            return null;
        }

        /// <summary>将本帧位移写入速度以兼容预测</summary>
        private static void MoveTo(NPC npc, Vector2 pos) {
            npc.velocity = pos - npc.Center;
        }

        /// <summary>弧顶:水平35%,高于起落点较高者26格</summary>
        private static Vector2 Apex(VSlimeStateContext ctx) {
            Vector2 a = ctx.LeapFrom;
            Vector2 b = ctx.LockedPoint;
            return new Vector2(MathHelper.Lerp(a.X, b.X, VSlimeDirector.JumpApexLean), Math.Min(a.Y, b.Y) - VSlimeDirector.JumpApexHeight);
        }

        private static void ShowMarker(VSlimeStateContext ctx, float k) {
            ctx.MarkerPos = ctx.LockedPoint2;
            ctx.MarkerStrength = k;
        }

        /// <summary>起跳记录起落点并同步(二阶段瞄准玩家左右20格)</summary>
        private static void TakeOff(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            if (IsServer) {
                ctx.LeapFrom = npc.Center;
                Vector2 aim = ctx.Target.Center;
                if (ctx.Phase >= VSlimeForm.Singularity) {
                    ctx.SideDir = Main.rand.NextBool() ? 1 : -1;
                    Vector2 candidate = VSlimeDirector.ClampToArena(ctx, aim + new Vector2(ctx.SideDir * VSlimeDirector.JumpSingularityOffset, 0f), 200f);
                    if (Math.Abs(candidate.X - aim.X) < VSlimeDirector.JumpSingularityOffset * 0.6f) {
                        ctx.SideDir = -ctx.SideDir;
                    }
                    aim += new Vector2(ctx.SideDir * VSlimeDirector.JumpSingularityOffset, 0f);
                }
                ctx.LockedPoint = VSlimeDirector.ClampToArena(ctx, aim, 200f);
                ctx.LockedPoint2 = ctx.LockedPoint;
                MarkNetUpdate(ctx);
            }
            ctx.Owner.KickSpring(-0.5f);
            VSlimeVfx.Sound(SoundID.Item167 with { Volume = 0.8f, Pitch = -0.4f, MaxInstances = 3 }, npc.Center);
        }

        /// <summary>弧顶按玩家速度外推重锁落点并同步</summary>
        private static void Retarget(VSlimeStateContext ctx) {
            if (!IsServer) {
                return;
            }
            Vector2 aim = PredictTarget(ctx, VSlimeDirector.JumpLead);
            if (ctx.Phase >= VSlimeForm.Singularity) {
                aim += new Vector2(ctx.SideDir * VSlimeDirector.JumpSingularityOffset, 0f);
            }
            ctx.LockedPoint2 = VSlimeDirector.ClampToArena(ctx, aim, 200f);
            MarkNetUpdate(ctx);
        }

        /// <summary>砸地爆双圈错位辉星(外快内慢)</summary>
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
            int n = VSlimeDirector.JumpRingCount(ctx.Phase);
            float baseAngle = (ctx.Target.Center - npc.Center).ToRotation();
            for (int i = 0; i < n; i++) {
                float a = baseAngle + MathHelper.TwoPi * i / n;
                Shoot<VSlimeStar>(ctx, npc.Center, a.ToRotationVector2() * VSlimeDirector.JumpRingFast, VSlimeDirector.DmgStar, VSlimeStar.ModeBurst, 1f, VSlimeDirector.JumpRingFast);
                float b = a + MathHelper.Pi / n;
                Shoot<VSlimeStar>(ctx, npc.Center, b.ToRotationVector2() * VSlimeDirector.JumpRingSlow, VSlimeDirector.DmgStar, VSlimeStar.ModeBurst, 1f, VSlimeDirector.JumpRingSlow);
            }
        }
    }
}
