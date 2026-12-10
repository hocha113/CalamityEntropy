using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States
{
    /// <summary>三阶段影状态(本体隐身并罩黑幕,每2.5秒从8方向36格召白影共5只,第3只共享血量,仅服务端随机方位)</summary>
    [VaultState((int)SageStateIndex.Shadow, typeof(SageStateContext))]
    public class SageShadowState : SageStateBase
    {
        public override SageStateIndex StateIndex => SageStateIndex.Shadow;
        public override int TimeoutFrames => SageDirector.ShadowEnd + 120;

        protected override IVaultState<SageStateContext> Run(SageStateContext ctx) {
            NPC npc = ctx.Npc;
            int dismiss = SageDirector.ShadowDismiss;
            Direct(ctx);
            npc.velocity *= 0.85f;
            ctx.Invulnerable = true;
            bool hidden = Timer < dismiss;
            ctx.AlphaDeclared = hidden
                ? 1f - SageDirector.Progress(Timer, 0, SageDirector.ShadowVanishFrames)
                : SageDirector.Progress(Timer, dismiss, SageDirector.ShadowFadeFrames);
            ctx.Darkness = hidden
                ? SageDirector.Progress(Timer, 0, SageDirector.DarkRise)
                : 1f - SageDirector.Progress(Timer, dismiss, SageDirector.DarkFall);
            ctx.ShadowsDismiss = !hidden;

            if (At(0)) {
                ctx.CrestPulse = 1f;
                ctx.ShakeStrength = 0.8f;
                SageVfx.Burst(npc.Center, 3.5f);
                SageVfx.Stardust(npc.Center, 60, 6f, 18f, 1.4f);
                SageVfx.Shake(npc.Center, 9f);
                SageVfx.Flash(npc.Center, 0.3f);
                SageVfx.Cue("bell", npc.Center, 0.6f);
                SageVfx.Cue("rune_shatter", npc.Center, 0.7f);
            }
            for (int k = 0; k < SageDirector.ShadowCount; k++) {
                if (At(SageDirector.ShadowFirst + k * SageDirector.ShadowInterval)) {
                    SpawnShadow(ctx, k);
                }
            }
            if (At(dismiss)) {
                ctx.CrestPulse = 1f;
                SageVfx.Burst(npc.Center, 2.5f);
                SageVfx.Stardust(npc.Center, 40, 3f, 12f);
                SageVfx.Cue("runesong3", npc.Center, 1.1f, 0.8f);
            }
            return Timer >= SageDirector.ShadowEnd ? EndAttack(ctx) : null;
        }

        private static void SpawnShadow(SageStateContext ctx, int index) {
            SageVfx.Cue("prophet_hurt", ctx.Target.Center, 0.6f, 0.5f, 2);
            if (!IsServer) {
                return;
            }
            NPC npc = ctx.Npc;
            int slot = Main.rand.Next(SageDirector.ShadowDirections);
            Vector2 dir = (MathHelper.TwoPi * slot / SageDirector.ShadowDirections).ToRotationVector2();
            Vector2 pos = ctx.Target.Center + dir * SageDirector.ShadowSpawnDistance;
            int id = NPC.NewNPC(npc.GetSource_FromAI(), (int)pos.X, (int)pos.Y, ModContent.NPCType<SageWhiteShadow>(), npc.whoAmI + 1,
                npc.whoAmI, index, 0f, 0f, npc.target);
            if (id >= 0 && id < Main.maxNPCs) {
                Main.npc[id].Center = pos;
                Main.npc[id].netUpdate = true;
            }
        }
    }
}
