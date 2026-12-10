using CalamityEntropy.Common;
using CalamityEntropy.Content.NPCs.SpiritFountain.Core;
using CalamityEntropy.Content.Particles;
using InnoVault.PRT;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SpiritFountain.States
{
    /// <summary>出场演出:300 帧聚魂期跳过尾声并锁定计时,随后显形并由服务端放出一号柱魂环</summary>
    [VaultState((int)SpiritFountainStateIndex.SpawnAnimation, typeof(SpiritFountainStateContext))]
    public class SpiritFountainSpawnAnimationState : SpiritFountainStateBase
    {
        public override SpiritFountainStateIndex StateIndex => SpiritFountainStateIndex.SpawnAnimation;

        private bool shineFired;

        public override void OnEnter(SpiritFountainStateContext ctx) {
            base.OnEnter(ctx);
            shineFired = false;
        }

        protected override IVaultState<SpiritFountainStateContext> RunBody(SpiritFountainStateContext ctx) {
            NPC npc = ctx.Npc;
            SpiritFountain owner = ctx.Owner;

            ctx.StareAtLocalPlayer = false;

            if (!ctx.SetPos) {
                owner.column1.rotation = -MathHelper.PiOver2;
                npc.Opacity = 0;
                ctx.SetPos = true;
                //档案馆坐标无效时回退至玩家中心
                Vector2 pos = EDownedBosses.GetDungeonArchiveCenterPos();
                npc.Center = pos.X < SpiritFountainDirector.ArchivePosValidX
                    ? (npc.HasValidTarget ? npc.target.ToPlayer().Center : Main.player[0].Center)
                    : pos;
                ctx.StarePoint = npc.Center;
                MarkNetUpdate(ctx);
            }

            //本地一次性出场闪光
            if (!shineFired && ctx.GatheringAnimation > 0) {
                shineFired = true;
                if (IsLocal) {
                    PRT_ShineParticle shine1 = PRTLoader.NewParticle<PRT_ShineParticle>(npc.Center, Vector2.Zero, Color.AliceBlue, SpiritFountainDirector.GatheringShineScale1);
                    shine1.flag = true;
                    shine1.Configure(1, true, PRTDrawModeEnum.AdditiveBlend, 0, SpiritFountainDirector.GatheringShineLife);
                    PRT_ShineParticle shine2 = PRTLoader.NewParticle<PRT_ShineParticle>(npc.Center, Vector2.Zero, Color.White, SpiritFountainDirector.GatheringShineScale2);
                    shine2.flag = true;
                    shine2.Configure(1, true, PRTDrawModeEnum.AdditiveBlend, 0, SpiritFountainDirector.GatheringShineLife);
                }
            }

            if (ctx.GatheringAnimation-- > 0) {
                if (ctx.GatheringAnimation > SpiritFountainDirector.GatheringSpiritStopAt && IsLocal) {
                    float chance = SpiritFountainDirector.GatheringSpiritChanceBase
                        + (1 - (ctx.GatheringAnimation - SpiritFountainDirector.GatheringSpiritChanceOffset) / SpiritFountainDirector.GatheringSpiritChanceSpan);
                    if (Main.rand.NextFloat() < chance) {
                        float rr = CEUtils.randomRot();
                        PRT_HomingSpiritParticle spirit = PRTLoader.NewParticle<PRT_HomingSpiritParticle>(
                            npc.Center + rr.ToRotationVector2() * SpiritFountainDirector.GatheringSpiritRadius,
                            rr.ToRotationVector2().RotatedByRandom(SpiritFountainDirector.GatheringSpiritScatter)
                                .RotatedBy(SpiritFountainDirector.GatheringSpiritSwirl * (Main.rand.NextBool() ? 1 : -1))
                                * Main.rand.NextFloat(SpiritFountainDirector.GatheringSpiritSpeedMin, SpiritFountainDirector.GatheringSpiritSpeedMax),
                            Color.AliceBlue, 1);
                        spirit.TargetPos = npc.Center;
                        spirit.Configure(1, true, PRTDrawModeEnum.AdditiveBlend, 0, -1);
                    }
                }
                Timer = 0;
                ctx.HaltFrame = true;
                return null;
            }

            if (Timer > SpiritFountainDirector.SpawnStareStartFrame) {
                ctx.StarePoint = Vector2.Lerp(ctx.StarePoint, Main.LocalPlayer.Center, SpiritFountainDirector.SpawnStareLerp);
            }
            if (npc.Opacity < 1 && ctx.EyeAlpha >= SpiritFountainDirector.SpawnEyeAlphaGate) {
                npc.Opacity += SpiritFountainDirector.SpawnOpacityStep;
            }
            else {
                if (ctx.EyeAlpha < SpiritFountainDirector.SpawnEyeAlphaGate) {
                    ctx.EyeAlpha += SpiritFountainDirector.SpawnEyeAlphaStep;
                }
            }
            owner.column1.alpha = npc.Opacity * SpiritFountainDirector.SpawnColumnAlphaFactor;
            if (Timer > SpiritFountainDirector.SpawnSlowDownFrame) {
                ctx.FountainSpeed = float.Lerp(ctx.FountainSpeed, SpiritFountainDirector.SpawnFountainSpeedTarget, SpiritFountainDirector.SpawnFountainSpeedLerp);
            }

            IVaultState<SpiritFountainStateContext> next = null;
            if (Timer > SpiritFountainDirector.SpawnEndFrame) {
                npc.Opacity = 1;
                owner.column1.alpha = SpiritFountainDirector.SpawnEndColumnAlpha;
                ctx.EyeAlpha = SpiritFountainDirector.SpawnEndEyeAlpha;
                ctx.FountainSpeed = SpiritFountainDirector.SpawnFountainSpeedTarget;
                next = Advance(ctx, StateIndex);
                if (ctx.SpawnSpirits) {
                    ctx.SpawnSpirits = false;
                    ctx.CenterRing = (int)Math.Ceiling(owner.SpiritCount / 2f);
                    owner.SpawnRingSet(0);
                }
            }
            ctx.EyeAlphaTarget = ctx.EyeAlpha;
            return next;
        }
    }
}
