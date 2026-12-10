using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.States
{
    /// <summary>
    /// 凤凰,占原版七彩矢 case 2 的槽位:悬在玩家斜上方,朝玩家一侧的手抬起,60 帧内逐只放出凤凰
    /// 起飞角围绕正上方摆开,凤凰先滑翔减速再限速追踪,过窗只直飞;尾等照原版 90 - num17 乘节奏倍率
    /// </summary>
    [VaultState((int)SunStateIndex.Phoenix, typeof(SunStateContext))]
    public class SunPhoenixState : SunStateBase
    {
        public override SunStateIndex StateIndex => SunStateIndex.Phoenix;

        public override Vector2 AnchorFor(SunStateContext ctx)
            => ctx.Target.Center + new Vector2(ctx.SideDir * SunDirector.PhoenixAnchor.X, SunDirector.PhoenixAnchor.Y);

        protected override IVaultState<SunStateContext> Run(SunStateContext ctx) {
            int count = SunDirector.PhoenixCount(ctx.Phase);
            int emit = SunDirector.PhoenixEmitFrames;
            //朝玩家一侧的那只手施法
            int hand = -ctx.SideDir;

            Follow(ctx, new Vector2(ctx.SideDir * SunDirector.PhoenixAnchor.X, SunDirector.PhoenixAnchor.Y));
            float cast = Timer < emit ? SunDirector.Progress(Timer, 0, 12) : 0f;
            int armFrame = ArmCast(Timer, 0, emit + 6);
            if (hand < 0) {
                ctx.ArmLeft = armFrame;
                ctx.CastLeft = cast;
            }
            else {
                ctx.ArmRight = armFrame;
                ctx.CastRight = cast;
            }
            ctx.HaloGlow = Math.Max(ctx.HaloGlow, 0.45f + 0.4f * cast);
            ctx.WingPose = -0.5f * cast;

            if (At(0)) {
                SunVfx.Sound(SoundID.Item164, ctx.Npc.Center);
            }
            if (Timer < emit && Timer % 2 == 0) {
                SunVfx.Converge(Hand(ctx, hand), 40f, 90f);
            }
            for (int k = 0; k < count; k++) {
                if (At(k * emit / count)) {
                    Release(ctx, k, hand);
                }
            }
            return Timer >= emit + SunDirector.PhoenixTail(ctx.Phase) ? EndAttack(ctx) : null;
        }

        private static void Release(SunStateContext ctx, int index, int hand) {
            Vector2 pos = Hand(ctx, hand);
            //起飞角不掷骰,按序号在扇面里来回摆,相邻两只错开
            float angle = -MathHelper.PiOver2 + SunDirector.PhoenixFanHalfAngle * MathF.Sin(index * 2.4f + 0.6f);
            Shoot<SunGoddessBird>(ctx, pos, angle.ToRotationVector2() * SunDirector.PhoenixLaunchSpeed, SunDirector.DmgPhoenix,
                ctx.Target.whoAmI, SunDirector.PhoenixCruiseSpeed(ctx.Phase));
            ctx.HaloPulse = Math.Max(ctx.HaloPulse, 0.45f);
            SunVfx.Embers(pos, 4, 1.5f, 4f);
        }
    }
}
