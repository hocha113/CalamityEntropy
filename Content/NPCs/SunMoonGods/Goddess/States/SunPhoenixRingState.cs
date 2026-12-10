using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.States
{
    /// <summary>
    /// 凤凰环,占原版二阶段七彩矢螺旋 case 12 的槽位:起手向上一冲,10-60 帧绕整圈依次放出凤凰
    /// 凤凰滑翔散开后回头追踪,围成一圈从四面收拢;尾等照原版 90 - num17 乘节奏倍率
    /// </summary>
    [VaultState((int)SunStateIndex.PhoenixRing, typeof(SunStateContext))]
    public class SunPhoenixRingState : SunStateBase
    {
        public override SunStateIndex StateIndex => SunStateIndex.PhoenixRing;

        public override Vector2 AnchorFor(SunStateContext ctx) => ctx.Target.Center + new Vector2(0f, -260f);

        protected override IVaultState<SunStateContext> Run(SunStateContext ctx) {
            NPC npc = ctx.Npc;
            int count = SunDirector.PhoenixCount(ctx.Phase);
            int start = SunDirector.PhoenixRingStart;
            int end = SunDirector.PhoenixRingEnd;
            Direct(ctx);
            if (At(0)) {
                npc.velocity = new Vector2(0f, -SunDirector.PhoenixRingRise);
                SunVfx.Sound(SoundID.Item165, npc.Center);
            }
            npc.velocity *= 0.95f;

            bool casting = Timer >= start && Timer < end;
            ctx.ArmLeft = casting ? 4 : 1;
            ctx.ArmRight = ctx.ArmLeft;
            ctx.HaloGlow = Math.Max(ctx.HaloGlow, casting ? 0.9f : 0.5f);
            ctx.WingPose = casting ? -0.9f : -0.3f;
            if (casting && Timer % 3 == 0) {
                SunVfx.Converge(npc.Center + SunGoddess.HaloOffset, 50f, 120f);
            }

            for (int k = 0; k < count; k++) {
                if (At(start + k * (end - start) / count)) {
                    float progress = k / (float)count;
                    Vector2 vel = new Vector2(0f, -SunDirector.PhoenixRingLaunchSpeed).RotatedBy(MathHelper.TwoPi * progress);
                    Vector2 pos = npc.Center + SunGoddess.HaloOffset;
                    Shoot<SunGoddessBird>(ctx, pos, vel, SunDirector.DmgPhoenix, ctx.Target.whoAmI, SunDirector.PhoenixCruiseSpeed(ctx.Phase));
                    ctx.HaloPulse = Math.Max(ctx.HaloPulse, 0.5f);
                }
            }
            return Timer >= end + SunDirector.PhoenixRingTail(ctx.Phase) ? EndAttack(ctx) : null;
        }
    }
}
