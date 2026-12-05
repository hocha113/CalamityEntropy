using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 二阶段 40%:无敌,奇点史莱姆的身体卷成吸积盘收缩成黑洞,黑洞缩成白点后爆闪,生成被彩虹包绕的白色史莱姆「死兆星」
    /// 0-90 吸积盘收缩,90-150 黑洞缩成白点,150 爆闪换形态,150-230 落定;强透镜跟着黑洞的大小走
    /// </summary>
    [VaultState((int)VSlimeStateIndex.CollapseShift, typeof(VSlimeStateContext))]
    public class VSlimeCollapseShiftState : VSlimeStateBase
    {
        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.CollapseShift;
        public override int TimeoutFrames => int.MaxValue;
        public override bool RequiresTarget => false;

        public override void OnEnter(VSlimeStateContext ctx) {
            base.OnEnter(ctx);
            VSlimeHostileProjectile.ClearAll();
            VSlimeVfx.Cue("BlackholeSpawn", ctx.Npc.Center, 0.55f, 1f, 2);
            if (IsServer) {
                //超量伤害把血量直接打穿时补回 40%,三阶段从 40% 开始
                NPC npc = ctx.Npc;
                npc.life = Math.Max(npc.life, (int)(npc.lifeMax * VSlimeDirector.CollapseLifeRatio));
                npc.netUpdate = true;
            }
        }

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            int shrink = VSlimeDirector.CollapseShrink;
            int flash = VSlimeDirector.CollapseFlash;
            ctx.Invulnerable = true;
            ctx.NoContact = true;
            Direct(ctx);
            npc.velocity *= 0.85f;

            if (Timer < flash) {
                float k = VSlimeDirector.Progress(Timer, 0, shrink);
                float pinch = VSlimeDirector.Progress(Timer, shrink, flash - shrink);
                ctx.Shape = Timer < shrink / 2 ? VSlimeShape.Slime : VSlimeShape.Vortex;
                ctx.Squash = 0.4f * k;
                ctx.FormRadius = MathHelper.Lerp(VSlimeDirector.MaelstromRadius * 1.2f, 6f, VSlimeDirector.EaseIn(pinch));
                ctx.ShakeStrength = Math.Max(ctx.ShakeStrength, 0.4f + 0.6f * pinch);
                ctx.SkyDarkness = 0.5f * pinch;
                float lens = 0.06f + 0.08f * pinch;
                Content.NPCs.VoidDestroyer.VDScreenFx.ReportLens(npc.Center, lens, MathHelper.Lerp(520f, 160f, pinch));
                if (Timer % 2 == 0) {
                    VSlimeVfx.Converge(npc.Center, 160f, 420f, DustID.PurpleTorch);
                }
            }
            if (At(flash)) {
                if (IsServer) {
                    ctx.Phase = VSlimeForm.DeathStar;
                    ctx.AttackIndex = 0;
                    MarkNetUpdate(ctx);
                }
                ctx.Pulse = 1f;
                ctx.ShakeStrength = 1f;
                ctx.Owner.KickSpring(-0.5f);
                VSlimeVfx.Burst(npc.Center, 5f, Color.White, Color.White);
                VSlimeVfx.Stardust(npc.Center, 70, 6f, 20f, 1.5f);
                VSlimeVfx.Shake(npc.Center, 16f);
                VSlimeVfx.Flash(npc.Center, 0.6f);
                VSlimeVfx.SkyFlash(1f);
                VSlimeVfx.Cue("truemoonlighthit", npc.Center, 0.6f);
                VSlimeVfx.Sound(SoundID.Item119 with { Volume = 1f, Pitch = 0.2f }, npc.Center);
            }
            if (Timer >= flash) {
                float settle = VSlimeDirector.Progress(Timer, flash, VSlimeDirector.CollapseFrames - flash);
                ctx.BodyGlow = 1f - settle;
                ctx.Swell = 0.3f * (1f - settle);
            }
            return Timer >= VSlimeDirector.CollapseFrames && IsServer ? new VSlimeHubState() : null;
        }
    }
}
