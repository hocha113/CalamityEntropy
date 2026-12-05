using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 三体运动:史莱姆化成一颗恒星,分出两颗伴星,三星按引力无规则地互绕,整体的质心快速逼近玩家;每 0.75 秒三颗星各向四周放 6 个金色暗离子球,持续 4 秒
    /// 互绕轨迹查 VSlimeThreeBody 的表(只依赖种子,各端一致);质心存在 LockedPoint,各端同算,权威端每 12 帧过线校正一次
    /// 本体与两颗伴星都有接触伤害,判定半径 44
    /// </summary>
    [VaultState((int)VSlimeStateIndex.ThreeBody, typeof(VSlimeStateContext))]
    public class VSlimeThreeBodyState : VSlimeStateBase
    {
        private const int SyncEvery = 12;

        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.ThreeBody;

        public override void OnEnter(VSlimeStateContext ctx) {
            base.OnEnter(ctx);
            Reseed(ctx);
            ctx.LockedPoint = ctx.Npc.Center;
        }

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            int seed = ctx.RollSeed;
            int morph = VSlimeDirector.TriMorph;
            Direct(ctx);

            //质心朝玩家逼近,每帧最多 TriApproach 像素;本体摆在质心加自己的表偏移上
            Vector2 toTarget = ctx.Target.Center - ctx.LockedPoint;
            float d = toTarget.Length();
            if (d > 1f) {
                ctx.LockedPoint += toTarget / d * Math.Min(d, VSlimeDirector.TriApproach);
            }
            ctx.LockedPoint = VSlimeDirector.ClampToArena(ctx, ctx.LockedPoint, 200f);
            Vector2 pos = ctx.LockedPoint + VSlimeThreeBody.Offset(seed, Timer, 0);
            npc.velocity = pos - npc.Center;
            if (IsServer && Timer % SyncEvery == 0) {
                MarkNetUpdate(ctx);
            }

            float grow = VSlimeDirector.EaseOut(VSlimeDirector.Progress(Timer, 0, morph));
            float shrink = VSlimeDirector.Progress(Timer, morph + VSlimeDirector.TriDuration, morph);
            ctx.Shape = Timer < morph / 2 || shrink > 0.6f ? VSlimeShape.Slime : VSlimeShape.Star;
            ctx.FormRadius = VSlimeDirector.TriStarRadius * Math.Max(0.2f, grow * (1f - shrink));
            ctx.Squash = Timer < morph / 2 ? -0.4f * grow : 0f;
            if (ctx.Shape == VSlimeShape.Star) {
                ctx.HazardRadius = VSlimeDirector.TriStarHitRadius;
                ctx.ContactBase = VSlimeDirector.DmgCompanionStar;
                ctx.HitboxTarget = new Vector2(VSlimeDirector.TriStarRadius * 2f);
            }

            if (At(0)) {
                SpawnCompanions(ctx, seed);
                ctx.Pulse = 0.8f;
                VSlimeVfx.Cue("pulseBlast", npc.Center, 1.2f, 0.7f, 2);
            }
            int wave = Every(morph, VSlimeDirector.TriOrbInterval, VSlimeDirector.TriDuration / VSlimeDirector.TriOrbInterval + 1);
            if (wave >= 0 && Timer < morph + VSlimeDirector.TriDuration) {
                EmitOrbs(ctx, seed, wave);
            }
            return Timer >= VSlimeThreeBody.Frames ? EndAttack(ctx) : null;
        }

        private static void SpawnCompanions(VSlimeStateContext ctx, int seed) {
            if (!IsServer) {
                return;
            }
            NPC npc = ctx.Npc;
            for (int body = 1; body <= 2; body++) {
                Shoot<VSlimeCompanionStar>(ctx, npc.Center, Vector2.Zero, VSlimeDirector.DmgCompanionStar, body, npc.whoAmI, seed);
            }
        }

        /// <summary>三颗星各放一圈 6 个,每一波整体转过一个角度,圈与圈不重叠</summary>
        private void EmitOrbs(VSlimeStateContext ctx, int seed, int wave) {
            NPC npc = ctx.Npc;
            ctx.Owner.KickSpring(0.1f);
            VSlimeVfx.Sound(SoundID.Item20 with { Volume = 0.6f, Pitch = 0.2f, MaxInstances = 4 }, npc.Center);
            if (!IsServer) {
                return;
            }
            Vector2 com = npc.Center - VSlimeThreeBody.Offset(seed, Timer, 0);
            for (int body = 0; body < 3; body++) {
                Vector2 from = com + VSlimeThreeBody.Offset(seed, Timer, body);
                float offset = wave * 0.42f + body * 0.7f;
                for (int j = 0; j < VSlimeDirector.TriOrbCount; j++) {
                    Vector2 dir = (offset + MathHelper.TwoPi * j / VSlimeDirector.TriOrbCount).ToRotationVector2();
                    Shoot<VSlimeIonOrb>(ctx, from + dir * 40f, dir * VSlimeDirector.TriOrbSpeed, VSlimeDirector.DmgIonOrb);
                }
            }
        }
    }
}
