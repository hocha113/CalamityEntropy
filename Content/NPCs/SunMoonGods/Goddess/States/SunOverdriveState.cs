using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.States
{
    /// <summary>
    /// 超速长枪,三阶段起手招与每随机出满 10 手的插入招:长枪墙的变体,每 0.33 秒一排,连续 18 排(三套长枪墙首尾相接)
    /// 长枪带金雾鞘;起手 40 帧双臂高举,金丝向日轮汇聚
    /// 公平阀:每排仍按 左、右、左上、右上、左下、右下 固定轮换,每支定 60 帧才飞,任何时刻最多三排在预告
    /// </summary>
    [VaultState((int)SunStateIndex.Overdrive, typeof(SunStateContext))]
    public class SunOverdriveState : SunStateBase
    {
        public override SunStateIndex StateIndex => SunStateIndex.Overdrive;

        public override Vector2 AnchorFor(SunStateContext ctx) => ctx.Target.Center + SunDirector.LanceAnchor;

        protected override IVaultState<SunStateContext> Run(SunStateContext ctx) {
            NPC npc = ctx.Npc;
            int windup = SunDirector.OverdriveWindup;
            int active = windup + SunDirector.OverdriveWalls * SunDirector.OverdriveInterval;
            Follow(ctx, SunDirector.LanceAnchor, SunLanceWallState.WallFollowMult);

            float charge = SunDirector.Progress(Timer, 0, windup);
            bool casting = Timer < active;
            ctx.ArmLeft = casting ? 4 : 0;
            ctx.ArmRight = ctx.ArmLeft;
            ctx.HaloGlow = Math.Max(ctx.HaloGlow, casting ? 0.6f + 0.4f * charge : 0.5f);
            ctx.WingPose = casting ? -1f * charge : 0f;
            ctx.BodyGlow = Timer < windup ? 0.5f * charge : 0.2f;

            if (At(0)) {
                SunVfx.Sound(SoundID.Item161 with { Pitch = 0.2f }, npc.Center);
                SunVfx.SkyFlash(0.6f);
            }
            if (Timer < windup && Timer % 2 == 0) {
                SunVfx.Converge(npc.Center + SunGoddess.HaloOffset, 120f, 300f);
                SunVfx.Converge(npc.Center + SunGoddess.HaloOffset, 120f, 300f);
            }
            if (At(windup)) {
                ctx.HaloPulse = 1f;
                SunVfx.Burst(npc.Center, 2.4f);
                SunVfx.Shake(npc.Center, 6f);
            }
            int wall = Every(windup, active, SunDirector.OverdriveInterval);
            if (wall >= 0) {
                SunLanceWallState.SpawnWall(ctx, wall, true);
                SunVfx.Sound(SoundID.Item162 with { MaxInstances = 3 }, npc.Center);
                ctx.HaloPulse = Math.Max(ctx.HaloPulse, 0.5f);
                ctx.ShakeStrength = Math.Max(ctx.ShakeStrength, 0.25f);
            }
            return Timer >= active + SunDirector.OverdriveTail ? EndAttack(ctx) : null;
        }
    }
}
