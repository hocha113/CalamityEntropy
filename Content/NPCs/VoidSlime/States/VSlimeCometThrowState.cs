using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>彗星史莱姆:弧线跳至玩家身旁后3秒内逐只扔出10只环身彗星(位置按Timer各端同算)</summary>
    [VaultState((int)VSlimeStateIndex.CometThrow, typeof(VSlimeStateContext))]
    public class VSlimeCometThrowState : VSlimeStateBase
    {
        private const int Leap = VSlimeDirector.CometLeapFrames;
        private const int SummonEnd = Leap + VSlimeDirector.CometSummonFrames;
        private static int ThrowInterval => VSlimeDirector.CometThrowFrames / VSlimeDirector.CometCount;
        private static int End => SummonEnd + VSlimeDirector.CometThrowFrames + 40;
        private static readonly Vector2 Perch = new(24f * VSlimeDirector.Tile, -10f * VSlimeDirector.Tile); //玩家侧24格上10格(px)

        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.CometThrow;

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            if (At(0) && IsServer) {
                ctx.LeapFrom = npc.Center;
                ctx.LockedPoint = VSlimeDirector.ClampToArena(ctx, ctx.Target.Center + new Vector2(ctx.SideDir * Perch.X, Perch.Y));
                MarkNetUpdate(ctx);
            }

            if (Timer < Leap) {
                //弧线跳
                float p = VSlimeDirector.Progress(Timer, 0, Leap);
                Vector2 control = (ctx.LeapFrom + ctx.LockedPoint) * 0.5f - new Vector2(0f, 260f);
                float u = 1f - p;
                Vector2 pos = ctx.LeapFrom * (u * u) + control * (2f * u * p) + ctx.LockedPoint * (p * p);
                Direct(ctx);
                npc.velocity = pos - npc.Center;
                ctx.Squash = -0.35f * MathF.Sin(p * MathHelper.Pi);
                ctx.SuppressHitSquash = true;
            }
            else {
                Hover(ctx, VSlimeDirector.ClampToArena(ctx, ctx.Target.Center + new Vector2(ctx.SideDir * Perch.X, Perch.Y)), 13f, 0.07f, 140f);
                ctx.Squash = 0.06f * MathF.Sin(Timer * 0.12f);
            }
            if (At(0)) {
                ctx.Owner.KickSpring(-0.4f);
            }
            if (At(Leap)) {
                ctx.Owner.KickSpring(0.35f);
                VSlimeVfx.Cue("soulshine", npc.Center, 1.1f, 0.6f, 2);
            }

            int thrown = Timer < SummonEnd ? 0 : Math.Min(VSlimeDirector.CometCount, (Timer - SummonEnd) / ThrowInterval + 1);
            int summoned = Timer < Leap ? 0 : (int)MathF.Ceiling(VSlimeDirector.CometCount * VSlimeDirector.Progress(Timer, Leap, VSlimeDirector.CometSummonFrames));
            ctx.OrbitComets = Math.Max(0, Math.Min(summoned, VSlimeDirector.CometCount - thrown));
            ctx.RimGlow = Timer >= Leap ? 0.6f : 0.3f;
            if (Timer >= Leap && Timer < SummonEnd && Timer % 3 == 0) {
                VSlimeVfx.Converge(npc.Center, 100f, 220f, DustID.IceTorch);
            }

            int index = Every(SummonEnd, ThrowInterval, VSlimeDirector.CometCount);
            if (index >= 0) {
                Throw(ctx, index);
            }
            return Timer >= End ? EndAttack(ctx) : null;
        }

        /// <summary>从当前环上位置朝玩家扔出第index只</summary>
        private void Throw(VSlimeStateContext ctx, int index) {
            NPC npc = ctx.Npc;
            ctx.Owner.KickSpring(0.12f);
            VSlimeVfx.Sound(SoundID.Item1 with { Volume = 0.6f, Pitch = -0.2f, MaxInstances = 4 }, npc.Center);
            if (!IsServer) {
                return;
            }
            Vector2 pos = npc.Center + VoidSlime.CometOrbitOffset(index, Timer);
            Vector2 vel = (ctx.Target.Center - pos).SafeNormalize(Vector2.UnitY) * VSlimeDirector.CometSpeed;
            Shoot<VSlimeComet>(ctx, pos, vel, VSlimeDirector.DmgComet);
        }
    }
}
