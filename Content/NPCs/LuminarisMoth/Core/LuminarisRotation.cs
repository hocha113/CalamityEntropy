using InnoVault.StateMachines;

namespace CalamityEntropy.Content.NPCs.LuminarisMoth.Core
{
    /// <summary>月华之蛾出招轮换:0~6 槽循环,转二阶段不重置序号</summary>
    public static class LuminarisRotation
    {
        public static IVaultState<LuminarisStateContext> Create(LuminarisStateIndex state)
            => VaultStateRegistry<LuminarisStateContext>.Create((int)state);

        /// <summary>仅服务端调用,清零上下文锚点并切至下一招</summary>
        public static IVaultState<LuminarisStateContext> Pick(LuminarisStateContext ctx, LuminarisStateIndex current) {
            ctx.Vec1 = Vector2.Zero;
            ctx.Vec2 = Vector2.Zero;
            ctx.Num1 = 0f;
            ctx.Num2 = 0f;
            ctx.Num3 = 0f;

            LuminarisStateIndex next = SetAISyyle(ctx, current);
            ctx.AttackIndex++;
            ctx.Countdown = LuminarisDirector.DurationOf(next);
            if (ctx.Npc != null) {
                ctx.Npc.netUpdate = true;
            }
            return Create(next);
        }

        private static LuminarisStateIndex SetAISyyle(LuminarisStateContext ctx, LuminarisStateIndex current) {
            int round = ctx.AttackIndex;
            LuminarisStateIndex next = current;

            if (ctx.Phase == 1) {
                next = (LuminarisStateIndex)round;
            }
            else {
                if (round == 0) {
                    next = LuminarisStateIndex.Shoot360;
                }
                if (round == 1) {
                    next = LuminarisStateIndex.SmashDown;
                }
                if (round == 2) {
                    next = LuminarisStateIndex.RoundAndDash;
                }
                if (round == 3) {
                    next = LuminarisStateIndex.Subduction;
                }
                if (round == 4) {
                    next = LuminarisStateIndex.ShootTriangle;
                }
                if (round == 5) {
                    next = LuminarisStateIndex.AstralSpike;
                }
                if (round == 6) {
                    next = LuminarisStateIndex.Dashing;
                }
            }

            //置 -1 配合外层紧随的自增归零
            if (round >= 6) {
                ctx.AttackIndex = -1;
            }
            return next;
        }
    }
}
