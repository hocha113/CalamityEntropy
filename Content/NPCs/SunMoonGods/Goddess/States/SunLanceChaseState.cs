using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.States
{
    /// <summary>追身长枪(每3帧在玩家身后按速度预判放长枪,共40支)</summary>
    [VaultState((int)SunStateIndex.LanceChase, typeof(SunStateContext))]
    public class SunLanceChaseState : SunStateBase
    {
        public override SunStateIndex StateIndex => SunStateIndex.LanceChase;

        private const float ChaseMaxDistance = 1500f; //px,身后出生距离上限
        private const float IdleAngleStep = 2.39996f; //rad,玩家静止时黄金角步进

        public override Vector2 AnchorFor(SunStateContext ctx) => ctx.Target.Center + SunDirector.LanceAnchor;

        protected override IVaultState<SunStateContext> Run(SunStateContext ctx) {
            NPC npc = ctx.Npc;
            int emit = SunDirector.ChaseEmitFrames;
            Follow(ctx, SunDirector.LanceAnchor);
            bool casting = Timer < emit;
            ctx.ArmLeft = ArmCast(Timer, 0, emit + 6);
            ctx.ArmRight = ctx.ArmLeft;
            float cast = casting ? SunDirector.Progress(Timer, 6, 20) : 0f;
            ctx.CastLeft = cast;
            ctx.CastRight = cast;
            ctx.HaloGlow = Math.Max(ctx.HaloGlow, 0.55f + 0.35f * cast);

            if (At(0)) {
                SunVfx.Sound(SoundID.Item162, npc.Center);
            }
            int k = Every(0, emit, SunDirector.ChaseInterval);
            if (k >= 0) {
                float hue = Timer / (float)emit;
                if (npc.Distance(ctx.Target.Center) <= 2400f) {
                    ChaseLance(ctx, ctx.Target, k, hue);
                }
                if (IsServer) {
                    for (int i = 0; i < Main.maxPlayers; i++) {
                        if (npc.Boss_CanShootExtraAt(i, k % 3, 3, 2400f)) {
                            ChaseLance(ctx, Main.player[i], k, hue);
                        }
                    }
                }
            }
            return Timer >= emit + SunDirector.ChaseTail(ctx.Phase) ? EndAttack(ctx) : null;
        }

        private static void ChaseLance(SunStateContext ctx, Player player, int k, float hue) {
            Vector2 center = player.Center;
            Vector2 vel = player.velocity;
            Vector2 back = -vel * SunDirector.ChaseBackScale;
            if (back.Length() < SunDirector.ChaseMinDistance) {
                Vector2 fallback = vel.LengthSquared() > 0.25f ? -vel : Vector2.UnitY.RotatedBy(k * IdleAngleStep);
                back = Vector2.Normalize(fallback) * SunDirector.ChaseMinDistance;
            }
            if (back.Length() > ChaseMaxDistance) {
                back = Vector2.Normalize(back) * ChaseMaxDistance;
            }
            Vector2 spawn = center + back;
            Vector2 aimAt = center + vel * SunDirector.LanceAimLead;
            Shoot<SunGoddessLance>(ctx, spawn, Vector2.Zero, SunDirector.DmgLance, (aimAt - spawn).ToRotation(), hue);
        }
    }
}
