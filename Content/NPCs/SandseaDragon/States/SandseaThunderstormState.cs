using CalamityEntropy.Content.NPCs.SandseaDragon.Core;
using CalamityEntropy.Content.Projectiles.SandseaDragon;
using InnoVault.StateMachines;
using System;
using Terraria;

namespace CalamityEntropy.Content.NPCs.SandseaDragon.States
{
    /// <summary>
    /// 一、二阶段 4 雷暴:地面出 6 格宽的半透明预警区,30 帧后天上劈下蓝金色闪电,劈中区内的玩家
    /// 前三波在玩家两侧各 100 格内铺开,区与区隔 7 格,相邻两波错开半个周期交替覆盖;随后两波各 6 个重叠的区按玩家的移动预判覆盖 30 格;
    /// 最后在玩家当前位置连劈 8 道,每道隔 15 帧;前五波每波隔 50 帧
    /// 二阶段追加两道 10 格宽的大区:追着玩家的预判点走 1.5 秒后停住,随即劈下金色大闪电
    /// 一阶段本体潜在玩家脚下的沙里,二阶段盘在玩家上方的空中
    /// 子阶段:0 就位 1 落雷 2 收尾;LockedAngle 存铺开波的网格相位(像素)
    /// </summary>
    [VaultState((int)SandseaStateIndex.Thunderstorm, typeof(SandseaStateContext))]
    public class SandseaThunderstormState : SandseaStateBase
    {
        private const int SettlePhase = 0;
        private const int StormPhase = 1;
        private const int ExitPhase = 2;
        /// <summary>离锚点这么近就算就位</summary>
        private const float SettleReach = 140f;
        /// <summary>一阶段沙下跟随的游速比例</summary>
        private const float UnderSwimRatio = 0.8f;
        /// <summary>二阶段盘旋时身上冒电火花的间隔帧</summary>
        private const int SparkInterval = 5;

        public override SandseaStateIndex StateIndex => SandseaStateIndex.Thunderstorm;

        public override Vector2 AnchorFor(SandseaStateContext ctx) {
            if (ctx.Phase >= 2) {
                return HoverCenter(ctx);
            }
            float x = ctx.Target.Center.X;
            return new Vector2(x, SurfaceAt(ctx, x) + SandseaDirector.StormSwimDepth);
        }

        private static Vector2 HoverCenter(SandseaStateContext ctx)
            => ctx.Target.Center + new Vector2(ctx.SideDir * SandseaDirector.StormHoverOffset.X, SandseaDirector.StormHoverOffset.Y);

        private static int StormEnd(SandseaStateContext ctx) => ctx.Phase >= 2 ? SandseaDirector.BigStormEnd : SandseaDirector.SmallStormEnd;

        public override void OnEnter(SandseaStateContext ctx) {
            base.OnEnter(ctx);
            if (IsServer) {
                ctx.LockedAngle = Main.rand.NextFloat(SandseaDirector.ZonePeriod);
                MarkNetUpdate(ctx);
            }
        }

        protected override IVaultState<SandseaStateContext> Run(SandseaStateContext ctx) {
            NPC npc = ctx.Npc;
            bool airborne = ctx.Phase >= 2;
            switch (ctx.Combo) {
                case SettlePhase:
                    Move(ctx, airborne);
                    if (IsServer && (Vector2.Distance(npc.Center, AnchorFor(ctx)) < SettleReach + (airborne ? SandseaDirector.StormCoilRadius : 0f)
                        || PhaseTime(ctx) >= SandseaDirector.StormSettleMax)) {
                        SetPhase(ctx, StormPhase);
                    }
                    break;
                case StormPhase:
                    Move(ctx, airborne);
                    Crackle(ctx, airborne);
                    RunStorm(ctx, airborne);
                    if (IsServer && PhaseTime(ctx) >= StormEnd(ctx)) {
                        SetPhase(ctx, ExitPhase);
                    }
                    break;
                default:
                    if (airborne) {
                        Steer(ctx, base.AnchorFor(ctx), SandseaDirector.HubFlySpeed, 0.6f, SandseaDirector.HubFlyArrive);
                    }
                    else {
                        Swim(ctx, base.AnchorFor(ctx), SandseaDirector.SwimSpeed);
                    }
                    if (IsServer && PhaseTime(ctx) >= SandseaDirector.StormExitFrames) {
                        return EndAttack(ctx);
                    }
                    break;
            }
            return null;
        }

        private void Move(SandseaStateContext ctx, bool airborne) {
            if (airborne) {
                Orbit(ctx, HoverCenter(ctx), SandseaDirector.StormCoilRadius, SandseaDirector.StormCoilSpeed, ctx.SideDir);
                return;
            }
            Swim(ctx, AnchorFor(ctx), SandseaDirector.SwimSpeed * UnderSwimRatio);
        }

        /// <summary>二阶段盘在空中引雷:背鳍亮起、身上不时迸出电火花</summary>
        private static void Crackle(SandseaStateContext ctx, bool airborne) {
            if (!airborne) {
                return;
            }
            ctx.GlowBoost = 0.45f;
            ctx.JawOpen = 0.35f;
            if (Main.GameUpdateCount % SparkInterval == 0) {
                int joint = Main.rand.Next(SandseaDirector.SegmentCount + 1);
                SandseaVfx.Sparks(ctx.Owner.Joints[joint] + Main.rand.NextVector2Circular(30f, 30f), SandseaVfx.StormBlue, 2, 5f, 18);
            }
        }

        private void RunStorm(SandseaStateContext ctx, bool airborne) {
            int interval = SandseaDirector.StormWaveInterval;
            for (int w = 0; w < SandseaDirector.StormSpreadWaves + SandseaDirector.StormDenseWaves; w++) {
                if (!AtPhase(ctx, w * interval)) {
                    continue;
                }
                Cue(ctx);
                if (!IsServer) {
                    continue;
                }
                if (w < SandseaDirector.StormSpreadWaves) {
                    SpreadWave(ctx, w);
                }
                else {
                    DenseWave(ctx);
                }
            }
            for (int k = 0; k < SandseaDirector.FinalStrikes; k++) {
                if (AtPhase(ctx, SandseaDirector.FinalStart + k * SandseaDirector.FinalInterval) && IsServer) {
                    SpawnZone(ctx, ctx.Target.Center.X, false);
                }
            }
            if (!airborne) {
                return;
            }
            for (int b = 0; b < SandseaDirector.BigCount; b++) {
                if (AtPhase(ctx, SandseaDirector.BigFirstAt + b * SandseaDirector.BigGap)) {
                    Cue(ctx);
                    if (IsServer) {
                        SpawnZone(ctx, ctx.Target.Center.X, true);
                    }
                }
            }
        }

        /// <summary>每波放区时眼放蓝光,二阶段张口一吼</summary>
        private static void Cue(SandseaStateContext ctx) {
            ctx.EyeFlash = 1f;
            ctx.EyeTint = SandseaVfx.StormBlue;
            if (ctx.Phase >= 2) {
                SandseaVfx.Sparks(ctx.Owner.SnoutWorld(40f), SandseaVfx.StormBlue, 6, 7f);
            }
        }

        /// <summary>按网格相位在玩家两侧铺一排区,奇数波错开半个周期</summary>
        private static void SpreadWave(SandseaStateContext ctx, int wave) {
            float range = SandseaDirector.ZoneSpreadRange;
            float offset = ctx.LockedAngle + (wave % 2) * SandseaDirector.ZonePeriod * 0.5f;
            float center = ctx.Target.Center.X;
            for (float x = center - range + offset; x <= center + range; x += SandseaDirector.ZonePeriod) {
                SpawnZone(ctx, x, false);
            }
        }

        /// <summary>
        /// 密集条:玩家在横向移动时,条的近端落在玩家前方 DenseNearMargin,刹住或回头出得去,闷头冲进去出不去;
        /// 玩家站着不动时条直接盖在玩家身上
        /// </summary>
        private static void DenseWave(SandseaStateContext ctx) {
            float half = SandseaDirector.ZoneWidth / 2f;
            float vx = ctx.Target.velocity.X;
            float from;
            float to;
            if (Math.Abs(vx) < SandseaDirector.DenseStillSpeed) {
                from = ctx.Target.Center.X - SandseaDirector.DenseLength / 2f + half;
                to = ctx.Target.Center.X + SandseaDirector.DenseLength / 2f - half;
            }
            else {
                float sign = Math.Sign(vx);
                float near = ctx.Target.Center.X + sign * SandseaDirector.DenseNearMargin;
                from = near + sign * half;
                to = near + sign * (SandseaDirector.DenseLength - half);
            }
            for (int i = 0; i < SandseaDirector.DenseCount; i++) {
                float k = SandseaDirector.DenseCount == 1 ? 0.5f : i / (float)(SandseaDirector.DenseCount - 1);
                SpawnZone(ctx, MathHelper.Lerp(from, to, k), false);
            }
        }

        /// <summary>区立在 x 处的沙面上,向上延伸 ZoneHeight;大区由弹幕自己追玩家</summary>
        private static void SpawnZone(SandseaStateContext ctx, float x, bool big) {
            float ground = SandseaTerrain.Surface(x, ctx.Target.Center.Y, true);
            Vector2 pos = new Vector2(x, ground - SandseaDirector.ZoneHeight / 2f);
            if (big) {
                Shoot<SandseaStrikeZone>(ctx, pos, Vector2.Zero, SandseaDirector.DmgBigLightning, SandseaStrikeZone.ModeBig, ground, ctx.Target.whoAmI);
            }
            else {
                Shoot<SandseaStrikeZone>(ctx, pos, Vector2.Zero, SandseaDirector.DmgLightning, SandseaStrikeZone.ModeSmall, ground, -1f);
            }
        }
    }
}
