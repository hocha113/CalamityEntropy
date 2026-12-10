using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;
using Terraria.Utilities;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 空间裂隙:停于玩家侧方38格成波平射彗星凝胶,同时在玩家处定时裂开3道斜20度时空裂隙
    /// 随机参数仅服务端按种子生成并随弹幕同步
    /// </summary>
    [VaultState((int)VSlimeStateIndex.SpacetimeRift, typeof(VSlimeStateContext))]
    public class VSlimeSpacetimeRiftState : VSlimeStateBase
    {
        private const int Lead = 30;
        private const int Tail = 20;
        private const float MuzzleOffset = 70f; //凝胶侧向出生偏移(px)
        private const float MuzzleSpread = 46f; //上下散布(px)
        private const int LastRift = Lead + (VSlimeDirector.RiftCount - 1) * VSlimeDirector.RiftCycle;
        private const int End = LastRift + VSlimeDirector.RiftWarn + VSlimeDirector.RiftOpen + Tail;

        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.SpacetimeRift;

        public override Vector2 AnchorFor(VSlimeStateContext ctx) => SideSpot(ctx);

        private static Vector2 SideSpot(VSlimeStateContext ctx)
            => VSlimeDirector.ClampToArena(ctx, ctx.Target.Center + new Vector2(ctx.SideDir * VSlimeDirector.RiftSide, 0f));

        public override void OnEnter(VSlimeStateContext ctx) {
            base.OnEnter(ctx);
            Reseed(ctx);
        }

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            Hover(ctx, SideSpot(ctx), VSlimeDirector.RiftHoverSpeed, VSlimeDirector.RiftHoverAccel, 160f);
            ctx.RimGlow = 0.45f;
            ctx.Squash = 0.06f * MathF.Sin(Timer * 0.4f);

            int interval = VSlimeDirector.GelInterval(ctx.Phase);
            int wave = Every(Lead, interval, (End - Tail - Lead) / interval);
            if (wave >= 0) {
                Volley(ctx, wave);
            }
            int rift = Every(Lead, VSlimeDirector.RiftCycle, VSlimeDirector.RiftCount);
            if (rift >= 0) {
                WarnRift(ctx, rift);
            }
            return Timer >= End ? EndAttack(ctx) : null;
        }

        /// <summary>朝玩家侧齐射3~4个彗星凝胶</summary>
        private static void Volley(VSlimeStateContext ctx, int wave) {
            NPC npc = ctx.Npc;
            ctx.Owner.KickSpring(0.18f);
            if (!Main.dedServ) {
                Vector2 anchor = AudioAnchor(npc.Center);
                VSlimeVfx.Cue("LunarStar", anchor, Main.rand.NextFloat(0.88f, 1.04f), 0.72f, 4);
                VSlimeVfx.Sound(SoundID.Item167 with { Volume = 0.85f, Pitch = 0.15f, PitchVariance = 0.08f, MaxInstances = 4 }, anchor);
            }
            if (!IsServer) {
                return;
            }
            UnifiedRandom rng = Rng(ctx, 10 + wave);
            float facing = ctx.Target.Center.X >= npc.Center.X ? 1f : -1f;
            int count = rng.Next(VSlimeDirector.GelPerWaveMin, VSlimeDirector.GelPerWaveMax + 1);
            for (int i = 0; i < count; i++) {
                float lift = (i - (count - 1) * 0.5f) * MuzzleSpread + rng.NextFloat(-12f, 12f);
                float angle = (facing > 0f ? 0f : MathHelper.Pi) + rng.NextFloat(-VSlimeDirector.GelSpread, VSlimeDirector.GelSpread);
                float speed = rng.NextFloat(VSlimeDirector.GelSpeedMin, VSlimeDirector.GelSpeedMax);
                Vector2 pos = npc.Center + new Vector2(facing * MuzzleOffset, lift);
                Shoot<VSlimeRiftGel>(ctx, pos, angle.ToRotationVector2() * speed, VSlimeDirector.DmgRiftGel, facing);
            }
        }

        /// <summary>玩家处生成偏竖直20度时空裂隙</summary>
        private static void WarnRift(VSlimeStateContext ctx, int rift) {
            ctx.Pulse = Math.Max(ctx.Pulse, 0.4f);
            VSlimeVfx.Cue("soulshine", ctx.Npc.Center, 0.9f, 0.45f, 2);
            if (!IsServer) {
                return;
            }
            UnifiedRandom rng = Rng(ctx, 200 + rift);
            float angle = MathHelper.PiOver2 + (rng.NextBool() ? VSlimeDirector.RiftTilt : -VSlimeDirector.RiftTilt);
            Shoot<VSlimeSpacetimeRift>(ctx, ctx.Target.Center, Vector2.Zero, VSlimeDirector.DmgRift, angle, VSlimeDirector.RiftWarn, VSlimeDirector.RiftOpen);
        }
        /// <summary>将声源锚点拉近至420px内保左右声像</summary>
        private static Vector2 AudioAnchor(Vector2 source) {
            Player local = Main.LocalPlayer;
            if (local == null || !local.active) {
                return source;
            }
            Vector2 delta = source - local.Center;
            float dist = delta.Length();
            return dist > 420f && dist < 2400f ? local.Center + delta / dist * 420f : source;
        }
    }
}
