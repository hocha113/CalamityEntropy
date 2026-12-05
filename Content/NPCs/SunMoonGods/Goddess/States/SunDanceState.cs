using CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Goddess;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess.States
{
    /// <summary>
    /// 太阳舞,对应原版 case 6:每 60 帧一波,共 3 波,每波 8 道贴着本体旋转的光柱,相邻波错开半格
    /// 光柱大小 ×1.3;本体只以 0.3 倍速度缓慢跟随 (-80, -500),尾等照原版 120 - num17 乘节奏倍率
    /// 公平阀:光柱 20 帧从 0 长起、50 帧才开始转,转角只有 π/9,波与波之间的缺口固定
    /// </summary>
    [VaultState((int)SunStateIndex.SunDance, typeof(SunStateContext))]
    public class SunDanceState : SunStateBase
    {
        public override SunStateIndex StateIndex => SunStateIndex.SunDance;

        public override Vector2 AnchorFor(SunStateContext ctx)
            => ctx.Target.Center + new Vector2(ctx.SideDir * SunDirector.DanceAnchor.X, SunDirector.DanceAnchor.Y);

        protected override IVaultState<SunStateContext> Run(SunStateContext ctx) {
            NPC npc = ctx.Npc;
            int waves = SunDirector.DanceWaves;
            int interval = SunDirector.DanceWaveInterval;
            int active = waves * interval;
            Follow(ctx, new Vector2(ctx.SideDir * SunDirector.DanceAnchor.X, SunDirector.DanceAnchor.Y), SunDirector.DanceFollowMult, 0.7f);

            bool dancing = Timer < active;
            ctx.ArmLeft = dancing ? 4 : 0;
            ctx.ArmRight = ctx.ArmLeft;
            ctx.HaloGlow = Math.Max(ctx.HaloGlow, dancing ? 0.85f : 0.4f);
            ctx.WingPose = dancing ? -0.8f : 0f;
            ctx.BodyGlow = dancing ? 0.25f : 0f;

            int wave = Every(0, active, interval);
            if (wave >= 0) {
                int rays = SunDirector.DanceRays;
                float step = 1f / rays;
                for (int i = 0; i < rays; i++) {
                    float frac = (i * step + step * 0.5f + wave * step * 0.5f) % 1f;
                    Shoot<SunGoddessSunDance>(ctx, npc.Center, Vector2.Zero, SunDirector.DmgProj, MathHelper.TwoPi * frac, npc.whoAmI);
                }
                ctx.HaloPulse = 1f;
                SunVfx.Burst(npc.Center, 1.4f);
                SunVfx.Sound(SoundID.Item159 with { Volume = 0.9f }, npc.Center);
                SunVfx.SkyFlash(0.35f);
            }
            //光柱贴着本体,最后一波熄灭前不离场,免得连接段的冲刺拖着光柱扫过屏幕
            int lastRayEnd = (waves - 1) * interval + SunDirector.DanceRayLife;
            return Timer >= Math.Max(active + SunDirector.DanceTail(ctx.Phase), lastRayEnd) ? EndAttack(ctx) : null;
        }
    }
}
