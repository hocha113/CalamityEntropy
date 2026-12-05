using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Sage;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States
{
    /// <summary>
    /// 尾杀:二阶段血量归零后不死,白雾从远处合拢到目标周围 30 格,涌满后可见区钉死;本体退进雾里,三招放完后雾散,本体在可见区中心凝出并转死亡演出
    /// 1 蓝色坠星 8 轮,照搬原三阶段起手的流星雨;2 从雾里斜穿可见区的 30 个 Boss 简影;3 玩家附近不断炸开的白色十字
    /// 全程不可受伤、没有接触伤害;拍点都由 Timer 推出,弹幕只在权威端生成,圆心在涌雾期间跟着目标,涌满那一拍过线钉死
    /// </summary>
    [VaultState((int)SageStateIndex.Finale, typeof(SageStateContext))]
    public class SageFinaleState : SageStateBase
    {
        public override SageStateIndex StateIndex => SageStateIndex.Finale;
        public override int TimeoutFrames => int.MaxValue;
        public override bool RequiresTarget => false;

        /// <summary>权威端数连续没有目标的帧,不过线</summary>
        private int noTarget;

        public override void OnEnter(SageStateContext ctx) {
            base.OnEnter(ctx);
            NPC npc = ctx.Npc;
            ctx.InFinale = true;
            noTarget = 0;
            SageProjectiles.ClearAll();
            if (IsServer) {
                ctx.FinaleCenter = ctx.TargetValid ? ctx.Target.Center : npc.Center;
                MarkNetUpdate(ctx);
            }
            ctx.CrestPulse = 1f;
            ctx.ShakeStrength = 0.8f;
            SageVfx.Burst(npc.Center, 3f);
            SageVfx.Stardust(npc.Center, 50, 4f, 14f, 1.3f);
            SageVfx.Shake(npc.Center, 8f);
            SageVfx.Flash(npc.Center, 0.25f);
            SageVfx.SkyFlash(1f);
            SageVfx.Cue("bell", npc.Center, 0.6f);
            SageVfx.Cue("runesong3", npc.Center, 0.7f, 0.9f);
        }

        protected override IVaultState<SageStateContext> Run(SageStateContext ctx) {
            NPC npc = ctx.Npc;
            int t = Timer;
            ctx.Invulnerable = true;
            Direct(ctx);

            if (t < SageDirector.FogIn && ctx.TargetValid) {
                ctx.FinaleCenter = ctx.Target.Center;
            }
            if (At(SageDirector.FogIn)) {
                MarkNetUpdate(ctx);
            }
            ctx.FogStrength = FogCurve(t);

            if (t < SageDirector.CrossEnd) {
                Hide(ctx, t);
            }
            else {
                Reform(ctx, t);
            }

            for (int k = 0; k < SageDirector.CometWaves; k++) {
                if (At(SageDirector.CometStart + k * SageDirector.CometWaveInterval)) {
                    CallCometWave(ctx, k);
                }
            }
            for (int i = 0; i < SageDirector.ShadowCount; i++) {
                if (At(SageDirector.ShadowStart + i * SageDirector.ShadowInterval)) {
                    CallShadow(ctx, i);
                }
            }
            int[] batches = SageDirector.CrossBatches;
            for (int b = 0; b < batches.Length; b++) {
                if (At(SageDirector.CrossStart + batches[b])) {
                    CallCross(ctx);
                }
            }
            if (At(SageDirector.CrossEnd) && IsServer) {
                //雾开始散,本体挪到可见区中心,接下来在那里凝出;瞬移流水号过线,客户端补演两端星爆
                ctx.Owner.TeleportTo(ctx.FinaleCenter);
            }

            if (!IsServer) {
                return null;
            }
            noTarget = ctx.TargetValid ? 0 : noTarget + 1;
            if (noTarget > SageDirector.FinaleNoTargetFrames) {
                SageProjectiles.ClearAll();
                npc.active = false;
                npc.netUpdate = true;
                return null;
            }
            if (t >= SageDirector.FinaleEnd) {
                ctx.Dying = true;
                MarkNetUpdate(ctx);
                return new SageDeathState();
            }
            return null;
        }

        /// <summary>雾 60 帧涌满,尾声 60 帧散尽</summary>
        private static float FogCurve(int t) {
            if (t < SageDirector.FogIn) {
                return GodDraw.Smooth(t / (float)SageDirector.FogIn);
            }
            if (t < SageDirector.CrossEnd) {
                return 1f;
            }
            return 1f - GodDraw.Smooth((t - SageDirector.CrossEnd) / (float)SageDirector.FogOut);
        }

        /// <summary>本体收翼退到可见区上方的雾里,40 帧淡出并化成星尘,之后一直隐着跟住那个点</summary>
        private static void Hide(SageStateContext ctx, int t) {
            NPC npc = ctx.Npc;
            Vector2 lair = ctx.FinaleCenter + new Vector2(0f, -SageDirector.FinaleHideLift);
            npc.velocity = Vector2.Lerp(npc.velocity, (lair - npc.Center) * 0.06f, 0.2f);
            ctx.Face = SageFaceMode.Velocity;
            float fade = 1f - SageDirector.Progress(t, 0, SageDirector.FinaleHideFrames);
            ctx.AlphaDeclared = fade;
            ctx.WingSpread = -0.8f;
            ctx.CrestGlow = Math.Max(ctx.CrestGlow, fade);
            ctx.BodyGlow = 0.6f * fade;
            if (fade > 0.05f && Main.rand.NextBool(2)) {
                SageVfx.Stardust(npc.Center + Main.rand.NextVector2Circular(90f, 90f), 2, 1f, 4f, fade);
            }
        }

        /// <summary>雾散的同时本体在可见区中心凝出:星尘向它收束,最后 FinaleReformFrames 帧淡入,随即转死亡演出</summary>
        private static void Reform(SageStateContext ctx, int t) {
            NPC npc = ctx.Npc;
            npc.velocity *= 0.8f;
            FaceTo(ctx, MathHelper.PiOver2);
            float k = SageDirector.Progress(t, SageDirector.FinaleEnd - SageDirector.FinaleReformFrames, SageDirector.FinaleReformFrames);
            ctx.AlphaDeclared = k;
            ctx.BodyGlow = 1f - 0.6f * k;
            ctx.WingSpread = k - 1f;
            ctx.CrestGlow = Math.Max(ctx.CrestGlow, k);
            if (t % 2 == 0) {
                SageVfx.Converge(npc.Center, 120f, 300f);
            }
        }

        private static Vector2 TargetOr(SageStateContext ctx) => ctx.TargetValid ? ctx.Target.Center : ctx.FinaleCenter;

        /// <summary>把点收进以 center 为心、radius 为半径的圆里</summary>
        private static Vector2 KeepInside(Vector2 point, Vector2 center, float radius) {
            Vector2 d = point - center;
            float length = d.Length();
            return length > radius ? center + d / length * radius : point;
        }

        /// <summary>
        /// 一轮坠星,照原三阶段起手:13 道平行航线排成雨幕,斜向 1.05 弧度,左右两个方向逐轮交替,奇数轮整排错开半个间距
        /// 航线以玩家为中心,玩家跑进雾里时收回到可见区边上,雨幕始终盖住可见区
        /// </summary>
        private static void CallCometWave(SageStateContext ctx, int wave) {
            Vector2 center = ctx.FinaleCenter;
            ctx.CrestPulse = 0.8f;
            SageVfx.SkyFlash(0.5f);
            SageVfx.Cue("LunarStar", center, 0.8f, 0.9f);
            if (!IsServer) {
                return;
            }
            int side = wave % 2 == 0 ? 1 : -1;
            Vector2 dir = new Vector2(side * MathF.Cos(SageDirector.CometAngle), MathF.Sin(SageDirector.CometAngle));
            Vector2 normal = dir.RotatedBy(MathHelper.PiOver2);
            float shift = wave % 2 == 1 ? 0.5f : 0f;
            int half = SageDirector.CometLanes / 2;
            Vector2 aim = KeepInside(TargetOr(ctx), center, SageDirector.FogRadius);
            Vector2 origin = aim - dir * SageDirector.CometSpawnDistance;
            for (int j = -half; j <= half; j++) {
                //起飞顺着倾斜方向逐道推过去
                int order = side > 0 ? j + half : half - j;
                Shoot<SageMeteor>(ctx, origin + normal * ((j + shift) * SageDirector.CometSpacing), Vector2.Zero, SageDirector.DmgProj, dir.ToRotation(),
                    SageDirector.MeteorTelegraph + order * SageDirector.CometRipple);
            }
        }

        /// <summary>
        /// 一个简影:航线斜着穿过可见区,离玩家的横向偏移不超过 ShadowAimSpread;出发点是航线倒推到出发圈上的交点,航程是出发圈里的弦长
        /// </summary>
        private static void CallShadow(SageStateContext ctx, int index) {
            if (!IsServer) {
                return;
            }
            Vector2 center = ctx.FinaleCenter;
            float angle = Main.rand.NextFloat(SageDirector.ShadowAngleMin, SageDirector.ShadowAngleMax);
            Vector2 dir = new Vector2((Main.rand.NextBool() ? 1f : -1f) * MathF.Cos(angle), (Main.rand.NextBool() ? 1f : -1f) * MathF.Sin(angle));
            Vector2 aim = KeepInside(TargetOr(ctx), center, SageDirector.FogRadius)
                + dir.RotatedBy(MathHelper.PiOver2) * Main.rand.NextFloat(-SageDirector.ShadowAimSpread, SageDirector.ShadowAimSpread);
            Vector2 q = aim - center;
            float ring = SageDirector.ShadowRing;
            float b = Vector2.Dot(dir, q);
            float s0 = b + MathF.Sqrt(Math.Max(0f, b * b - q.LengthSquared() + ring * ring));
            Vector2 start = aim - dir * s0;
            float path = -2f * Vector2.Dot(dir, start - center);
            Shoot<SageShadow>(ctx, start, Vector2.Zero, SageDirector.DmgProj, SageDirector.ShadowKindFor(index), dir.ToRotation(), path);
        }

        /// <summary>一批十字闪光:落在玩家周围,中心收进可见区以内</summary>
        private static void CallCross(SageStateContext ctx) {
            if (!IsServer) {
                return;
            }
            Vector2 center = ctx.FinaleCenter;
            Vector2 near = TargetOr(ctx);
            for (int n = 0; n < SageDirector.CrossPerBatch; n++) {
                Vector2 pos = near + Main.rand.NextVector2Circular(SageDirector.CrossScatter, SageDirector.CrossScatter);
                pos = KeepInside(pos, center, SageDirector.FogRadius - SageDirector.CrossEdgeKeep);
                Shoot<SageCrossBlast>(ctx, pos, Vector2.Zero, SageDirector.DmgProj);
            }
        }
    }
}
