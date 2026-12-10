using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Sage;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States
{
    /// <summary>三阶段超级灵魂射线(服务端随机左右40格,纵向跟随90帧、悬停预警30帧后放150帧水平射线并后坐)</summary>
    [VaultState((int)SageStateIndex.SuperSoulRay, typeof(SageStateContext))]
    public class SageSuperSoulRayState : SageStateBase
    {
        public override SageStateIndex StateIndex => SageStateIndex.SuperSoulRay;

        protected override IVaultState<SageStateContext> Run(SageStateContext ctx) {
            NPC npc = ctx.Npc;
            Player target = ctx.Target;
            int track = SageDirector.RayTrackFrames;
            int fire = track + SageDirector.RayHoldFrames;
            int stop = fire + SageDirector.RayFireFrames;
            int end = stop + SageDirector.RayEndFrames;
            Direct(ctx);

            if (At(0) && IsServer) {
                int pick = Main.rand.NextBool() ? 1 : -1;
                ctx.LockedAngle = pick > 0 ? MathHelper.Pi : 0f;
                ctx.Owner.TeleportTo(target.Center + new Vector2(pick * SageDirector.RaySideDistance, 0f));
                MarkNetUpdate(ctx);
            }
            Vector2 forward = ctx.LockedAngle.ToRotationVector2();
            int side = forward.X > 0f ? -1 : 1;
            FaceTo(ctx, ctx.LockedAngle);

            if (Timer < track) {
                float wantY = target.Center.Y + target.velocity.Y * SageDirector.RayTrackLead;
                float vy = MathHelper.Clamp((wantY - npc.Center.Y) * SageDirector.RayTrackLerp, -SageDirector.RayTrackMaxSpeed, SageDirector.RayTrackMaxSpeed);
                float vx = (target.Center.X + side * SageDirector.RaySideDistance - npc.Center.X) * SageDirector.RaySideLerp;
                npc.velocity = new Vector2(vx, vy);
                ctx.CastGlow = 0.6f * SageDirector.Progress(Timer, 0, track);
                ctx.WingSpread = 0.5f;
            }
            else if (Timer < fire) {
                npc.velocity *= 0.8f;
                ctx.RayWarn = SageDirector.Progress(Timer, track, SageDirector.RayHoldFrames);
                ctx.CastGlow = 1f;
                ctx.WingSpread = 1f;
                SageVfx.Converge(Muzzle(ctx), 60f, 200f);
            }
            else if (Timer < stop) {
                npc.velocity = -forward * SageDirector.RayRecoil;
                ctx.CastGlow = 1f;
                ctx.WingSpread = -0.6f;
                ctx.BodyGlow = 0.4f;
                ctx.ShakeStrength = Math.Max(ctx.ShakeStrength, 0.3f);
            }
            else {
                npc.velocity *= 0.85f;
            }

            if (At(track)) {
                ctx.CrestPulse = 1f;
                SageVfx.Burst(Muzzle(ctx), 2.2f);
                SageVfx.Flash(npc.Center, 0.25f);
                SageVfx.Cue("bell", npc.Center, 1.4f, 0.7f);
            }
            if (At(fire)) {
                Shoot<SageSuperSoulRay>(ctx, Muzzle(ctx), Vector2.Zero, SageDirector.DmgSuperRay, npc.whoAmI);
                ctx.CrestPulse = 1f;
                SageVfx.Shake(npc.Center, 10f);
                SageVfx.SkyFlash(0.8f);
                SageVfx.Cue("truemoonlighthit", npc.Center, 0.8f);
            }
            return Timer >= end ? EndAttack(ctx) : null;
        }
    }
}
