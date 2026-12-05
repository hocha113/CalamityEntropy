using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.States
{
    /// <summary>
    /// 永恒彩虹,对应原版 case 5:悬在玩家头顶 350,右手一次放出 19 道火带,初速 12.8,逐渐偏转成外扩的螺旋
    /// 原版 13 发、初速 8;角速度不变,螺旋半径随速度一起放大 60%;尾等照原版 30 - num17 乘节奏倍率
    /// </summary>
    [VaultState((int)SunStateIndex.Rainbow, typeof(SunStateContext))]
    public class SunRainbowState : SunStateBase
    {
        public override SunStateIndex StateIndex => SunStateIndex.Rainbow;

        public override Vector2 AnchorFor(SunStateContext ctx) => ctx.Target.Center + SunDirector.RainbowAnchor;

        protected override IVaultState<SunStateContext> Run(SunStateContext ctx) {
            NPC npc = ctx.Npc;
            int window = SunDirector.RainbowWindow;
            Follow(ctx, SunDirector.RainbowAnchor);
            bool casting = Timer < window;
            ctx.ArmRight = ArmCast(Timer, 0, window + 6);
            ctx.CastRight = casting ? 1f - SunDirector.Progress(Timer, 0, window) * 0.6f : 0f;
            ctx.HaloGlow = Math.Max(ctx.HaloGlow, casting ? 0.8f : 0.45f);
            Vector2 hand = npc.Center + SunDirector.RainbowHand;
            if (casting && Timer % 2 == 0) {
                SunVfx.Converge(hand, 30f, 70f);
            }

            if (At(0)) {
                SunVfx.Sound(SoundID.Item163, npc.Center);
                ctx.HaloPulse = 1f;
                SunVfx.Burst(hand, 1.2f);
                if (IsServer) {
                    float baseAngle = MathHelper.TwoPi * Main.rand.NextFloat();
                    int count = SunDirector.RainbowCount;
                    for (int k = 0; k < count; k++) {
                        float t = k / (float)count;
                        Vector2 dir = Vector2.UnitY.RotatedBy(MathHelper.PiOver2 + MathHelper.TwoPi * t + baseAngle);
                        Vector2 pos = hand + dir.RotatedBy(-MathHelper.PiOver2) * SunDirector.RainbowSideOffset;
                        Shoot<SunGoddessRainbow>(ctx, pos, dir * SunDirector.RainbowSpeed, SunDirector.DmgProj, 0f, t);
                    }
                }
            }
            return Timer >= window + SunDirector.RainbowTail(ctx.Phase) ? EndAttack(ctx) : null;
        }
    }
}
