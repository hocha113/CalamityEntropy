using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 开场过场:流星按Timer弧线坠落化成虚空史莱姆(全程无敌无接触伤)
    /// 镜头各客户端本地接管,服务端按固定帧数推进
    /// </summary>
    [VaultState((int)VSlimeStateIndex.Entrance, typeof(VSlimeStateContext))]
    public class VSlimeEntranceState : VSlimeStateBase
    {
        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.Entrance;
        public override int TimeoutFrames => int.MaxValue;
        public override bool RequiresTarget => false;

        private const int CameraIn = 30; //镜头切入(帧)
        private const int FallStart = 30; //流星起落(帧)
        private const int CameraOut = 40; //落地放回镜头(帧)

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            int impact = VSlimeDirector.EntranceImpactFrame;
            ctx.Invulnerable = true;
            ctx.NoContact = true;
            Direct(ctx);
            ctx.ArenaFollow = false;

            if (Timer < impact) {
                //弧线坠落
                float fall = VSlimeDirector.EaseIn(VSlimeDirector.Progress(Timer, FallStart, impact - FallStart));
                Vector2 from = ctx.LeapFrom;
                Vector2 to = ctx.LockedPoint;
                Vector2 control = new Vector2(MathHelper.Lerp(from.X, to.X, 0.15f), MathHelper.Lerp(from.Y, to.Y, 0.55f));
                Vector2 pos = Bezier(from, control, to, fall);
                npc.velocity = pos - npc.Center;
                npc.Center = pos;
                npc.velocity = Vector2.Zero;
                ctx.Shape = VSlimeShape.Meteor;
                ctx.AlphaDeclared = VSlimeDirector.Progress(Timer, 0, 24);
                ctx.CameraFocus = pos;
                ctx.CameraWeight = VSlimeDirector.Smooth(VSlimeDirector.Progress(Timer, 0, CameraIn));
                ctx.SkyIntensity = VSlimeDirector.Progress(Timer, 0, 40);
                if (Timer > FallStart && Timer % 3 == 0) {
                    VSlimeVfx.Stardust(pos, 2, 1f, 3f, 0.8f);
                }
            }
            else {
                npc.Center = ctx.LockedPoint;
                npc.velocity = Vector2.Zero;
                float settle = VSlimeDirector.Progress(Timer, impact, CameraOut);
                ctx.CameraFocus = Vector2.Lerp(ctx.LockedPoint, ctx.Target?.Center ?? ctx.LockedPoint, settle);
                ctx.CameraWeight = 1f - VSlimeDirector.Smooth(settle);
                ctx.Squash = 0.15f * (1f - settle);
                ctx.RimGlow = 1f - settle;
                ctx.ArenaRadiusTarget = VSlimeDirector.ArenaRadius;
            }

            if (At(FallStart)) {
                SoundEngine.PlaySound(SoundID.Item88 with { Volume = 0.7f, Pitch = -0.4f }, npc.Center);
            }
            if (At(impact)) {
                Impact(ctx);
            }
            return Timer >= VSlimeDirector.EntranceFrames && IsServer ? new VSlimeHubState() : null;
        }

        private static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, float t) {
            float u = 1f - t;
            return a * (u * u) + b * (2f * u * t) + c * (t * t);
        }

        /// <summary>落地炸开成史莱姆并展开限制圈</summary>
        private static void Impact(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            ctx.Pulse = 1f;
            ctx.ShakeStrength = 1f;
            ctx.Owner.KickSpring(0.55f);
            VSlimeVfx.VoidBurst(npc.Center, 4f);
            VSlimeVfx.Stardust(npc.Center, 60, 4f, 16f, 1.4f);
            VSlimeVfx.Shake(npc.Center, 12f);
            VSlimeVfx.Flash(npc.Center, 0.35f);
            VSlimeVfx.SkyFlash(1f);
            VSlimeVfx.Cue("BlackholeSpawn", npc.Center, 0.7f, 1f, 2);
            VSlimeVfx.Sound(SoundID.Item14 with { Volume = 1f, Pitch = -0.3f }, npc.Center);
            if (IsServer) {
                ctx.ArenaActive = true;
                ctx.ArenaCenter = npc.Center;
                ctx.ArenaRadius = 300f;
                MarkNetUpdate(ctx);
            }
        }
    }
}
