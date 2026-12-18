using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.States
{
    /// <summary>
    /// 三阶段 B · 晨曦剑影:本体钉在原地,第 0 帧在头顶召出晨曦,两次棱镜墙与 6 次残影冲刺都由晨曦自己的时间线走完
    /// 本体只摆姿态:凝聚时双臂高举,之后单臂平举遥控;晨曦散去后收手离场
    /// </summary>
    [VaultState((int)SunStateIndex.DawnSword, typeof(SunStateContext))]
    public class SunDawnSwordState : SunStateBase
    {
        public override SunStateIndex StateIndex => SunStateIndex.DawnSword;
        /// <summary>晨曦散去后留给最后一圈火球的帧数</summary>
        private const int Tail = 10;

        public override Vector2 AnchorFor(SunStateContext ctx) => ctx.Npc.Center;

        protected override IVaultState<SunStateContext> Run(SunStateContext ctx) {
            NPC npc = ctx.Npc;
            Direct(ctx);
            npc.velocity *= 0.8f;
            int summon = SunDirector.DawnSummonFrames;
            int total = SunDirector.DawnTotalFrames;

            if (At(0)) {
                Shoot<SunGoddessDawnSword>(ctx, npc.Center + SunDirector.DawnSummonOffset, Vector2.Zero, SunDirector.DmgDawnSword, npc.whoAmI);
                SunVfx.Sound(new SoundStyle("CalamityEntropy/Assets/Sounds/soulshine") with { Volume = 0.8f, Pitch = 0.15f, MaxInstances = 2 }, npc.Center);
                SunVfx.SkyFlash(0.4f);
            }
            if (Timer < summon) {
                float p = SunDirector.Progress(Timer, 0, summon);
                ctx.ArmLeft = 4;
                ctx.ArmRight = 4;
                ctx.HaloGlow = Math.Max(ctx.HaloGlow, 0.6f + 0.4f * p);
                ctx.BodyGlow = 0.4f * p;
                ctx.WingPose = -p;
            }
            else if (Timer < total) {
                ctx.ArmRight = ArmCast(Timer, summon, total);
                ctx.CastRight = 0.8f;
                ctx.HaloGlow = Math.Max(ctx.HaloGlow, 0.8f);
                ctx.WingPose = -0.5f;
            }
            return Timer >= total + Tail ? EndAttack(ctx) : null;
        }
    }
}
