using CalamityEntropy.Content.NPCs.VoidDestroyer;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using InnoVault.StateMachines;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace CalamityEntropy.Content.NPCs.VoidSlime.States
{
    /// <summary>
    /// 50% 血转阶段「史莱姆归墟」:化作黑色大漩涡,名字换成史莱姆归墟,原地不动、无敌、回满血,限制圈缩到 90 格
    /// 以本体为心 75 格的圆上展开星象法阵,法阵转动,边上均匀生成 12 个星座;场地外圈源源不断生成原版史莱姆,慢慢被吸进漩涡
    /// 吸入方式每 6 秒轮换:一排 20 只直线吸入每秒 2 排 → 一圈 9 只旋转吸入每秒 3 圈 → 随机位置每秒 3 批每批 8 到 12 只
    /// 星座全部碎掉后法阵化作紫色粒子散去,漩涡收回成奇点史莱姆,无敌解除,进入二阶段
    /// 星座碎完的那一帧存进 Combo 过线,收尾段从它往后数
    /// </summary>
    [VaultState((int)VSlimeStateIndex.MaelstromShift, typeof(VSlimeStateContext))]
    public class VSlimeMaelstromShiftState : VSlimeStateBase
    {
        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.MaelstromShift;
        public override int TimeoutFrames => int.MaxValue;
        public override bool RequiresTarget => false;

        /// <summary>一排直线吸入的史莱姆间距,史莱姆宽约 40,留出能侧身穿过的缝</summary>
        private const float RowSpacing = 74f;
        /// <summary>星座生成后至少过这么多帧才开始数存活,等生成包到齐</summary>
        private const int CountGrace = 30;

        private bool spawned;
        /// <summary>权威端数连续没有目标的帧,不过线</summary>
        private int noTarget;

        public override void OnEnter(VSlimeStateContext ctx) {
            base.OnEnter(ctx);
            NPC npc = ctx.Npc;
            VSlimeHostileProjectile.ClearAll();
            ctx.Combo = 0;
            if (IsServer) {
                ctx.Phase = VSlimeForm.Maelstrom;
                npc.life = npc.lifeMax;
                ctx.RollSeed = Main.rand.Next(1, 1 << 24);
                MarkNetUpdate(ctx);
            }
            ctx.Pulse = 1f;
            ctx.ShakeStrength = 1f;
            VSlimeVfx.VoidBurst(npc.Center, 3f);
            VSlimeVfx.Shake(npc.Center, 10f);
            VSlimeVfx.SkyFlash(1f);
            VSlimeVfx.Cue("BlackholeSpawn", npc.Center, 0.5f, 1f, 2);
            VSlimeVfx.Sound(SoundID.Item119 with { Volume = 0.9f, Pitch = -0.6f }, npc.Center);
        }

        protected override IVaultState<VSlimeStateContext> Run(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            int form = VSlimeDirector.MaelstromForm;
            ctx.Invulnerable = true;
            Direct(ctx);
            npc.velocity *= 0.8f;
            ctx.ArenaFollow = false;
            ctx.CircleAngle = (Timer - form) * VSlimeDirector.CircleSpin;
            bool ending = ctx.Combo > 0;
            int endFrom = ctx.Combo;

            //漩涡本体:前 70 帧从史莱姆卷成漩涡;收尾段最后 80 帧收回成奇点史莱姆
            int revealStart = endFrom + VSlimeDirector.CircleFade;
            float reveal = ending ? VSlimeDirector.Progress(Timer, revealStart, VSlimeDirector.SingularityReveal) : 0f;
            float wind = VSlimeDirector.Progress(Timer, 0, form);
            float radius = VSlimeDirector.MaelstromRadius * VSlimeDirector.EaseOut(wind) * (1f - VSlimeDirector.EaseIn(reveal));
            ctx.Shape = (Timer < form / 3 || reveal > 0.6f) ? VSlimeShape.Slime : VSlimeShape.Vortex;
            ctx.FormRadius = Math.Max(radius, 20f);
            ctx.Squash = Timer < form / 3 ? 0.35f * wind * 3f : 0f;
            ctx.SkyDarkness = 0.35f * wind * (1f - reveal);
            if (radius > 40f) {
                ctx.ContactBase = VSlimeDirector.MaelstromContact;
                ctx.HazardRadius = VSlimeDirector.MaelstromHitRadius * (radius / VSlimeDirector.MaelstromRadius);
                VDScreenFx.ReportLens(npc.Center, 0.07f * (radius / VSlimeDirector.MaelstromRadius), radius * 2.8f);
            }
            else {
                ctx.NoContact = true;
            }
            if (Timer < form && Timer % 2 == 0) {
                VSlimeVfx.Converge(npc.Center, 140f, 360f, DustID.PurpleTorch);
            }

            //法阵:展开后常亮,收尾时 60 帧散成紫色粒子
            float fade = ending ? 1f - VSlimeDirector.Progress(Timer, endFrom, VSlimeDirector.CircleFade) : VSlimeDirector.Progress(Timer, form, 40);
            ctx.CircleStrength = fade;
            if (ending && Timer < revealStart && !Main.dedServ) {
                ScatterCircle(ctx);
            }

            if (At(form)) {
                SpawnConstellations(ctx);
                ctx.Pulse = 0.8f;
                VSlimeVfx.Cue("soulshine", npc.Center, 0.6f, 1f, 2);
            }
            if (!ending && Timer > form) {
                FeedSlimes(ctx);
            }
            if (Timer > form && Timer % 150 == 0) {
                VSlimeVfx.Cue("BlackholeSpawn", npc.Center, 0.4f, 0.55f, 2);
            }

            ctx.Halo = reveal;
            int endBeat = revealStart + VSlimeDirector.SingularityReveal;
            if (ending && At(endBeat)) {
                Reveal(ctx);
            }

            if (!IsServer) {
                return null;
            }
            //全场玩家都失效时归墟不等人,直接离场;星座看到本体失效会自己散掉
            noTarget = ctx.TargetValid ? 0 : noTarget + 1;
            if (noTarget > VSlimeDirector.NoTargetDespawnFrames) {
                VSlimeHostileProjectile.ClearAll();
                npc.active = false;
                npc.netUpdate = true;
                return null;
            }
            if (!ending && spawned && Timer > form + CountGrace && CountConstellations(npc) == 0) {
                ctx.Combo = Timer;
                MarkNetUpdate(ctx);
                VSlimeHostileProjectile.ClearType<VSlimeSuckedSlime>();
            }
            if (ending && Timer >= endBeat) {
                ctx.Phase = VSlimeForm.Singularity;
                ctx.AttackIndex = 0;
                ctx.Combo = 0;
                MarkNetUpdate(ctx);
                return new VSlimeHubState();
            }
            return null;
        }

        private void SpawnConstellations(VSlimeStateContext ctx) {
            spawned = true;
            if (!IsServer) {
                return;
            }
            NPC npc = ctx.Npc;
            int type = ModContent.NPCType<VSlimeConstellation>();
            for (int i = 0; i < VSlimeDirector.Constellations; i++) {
                Vector2 at = VoidSlime.CirclePoint(npc.Center, 0f, i, VSlimeDirector.CircleRadius);
                NPC.NewNPC(npc.GetSource_FromAI(), (int)at.X, (int)at.Y + 100, type, 0, i, npc.whoAmI);
            }
        }

        private static int CountConstellations(NPC boss) {
            int type = ModContent.NPCType<VSlimeConstellation>();
            int count = 0;
            foreach (NPC n in Main.ActiveNPCs) {
                if (n.type == type && (int)n.ai[1] == boss.whoAmI) {
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// 吸入的三种方式每 6 秒轮换,拍点用离漩涡展开的帧数取模,各端对得上;生成只在权威端
        /// 出生半径在法阵外、限制圈里,史莱姆一路穿过星座所在的那一圈
        /// </summary>
        private void FeedSlimes(VSlimeStateContext ctx) {
            if (!IsServer) {
                return;
            }
            int t = Timer - VSlimeDirector.MaelstromForm;
            int pattern = t / VSlimeDirector.SuckPatternFrames % 3;
            int local = t % VSlimeDirector.SuckPatternFrames;
            NPC npc = ctx.Npc;
            UnifiedRandom rng = Rng(ctx, t);
            switch (pattern) {
                case 0:
                    if (local % VSlimeDirector.SuckLineInterval == 0) {
                        //一排 20 只:排在外圈一条切线上,各自直线奔向漩涡,越靠近越挤
                        float face = rng.NextFloat(MathHelper.TwoPi);
                        Vector2 dir = face.ToRotationVector2();
                        Vector2 along = dir.RotatedBy(MathHelper.PiOver2);
                        Vector2 mid = npc.Center + dir * VSlimeDirector.SuckSpawnRadius;
                        for (int i = 0; i < VSlimeDirector.SuckLineCount; i++) {
                            float offset = (i - (VSlimeDirector.SuckLineCount - 1) * 0.5f) * RowSpacing;
                            SpawnSlime(ctx, mid + along * offset, 0f, rng);
                        }
                    }
                    break;
                case 1:
                    if (local % VSlimeDirector.SuckSpiralInterval == 0) {
                        //一圈 9 只,整圈一起转着往里收,转向逐圈交替
                        float baseAngle = rng.NextFloat(MathHelper.TwoPi);
                        float turn = VSlimeDirector.SuckSpiralTurn * (local / VSlimeDirector.SuckSpiralInterval % 2 == 0 ? 1f : -1f);
                        for (int i = 0; i < VSlimeDirector.SuckSpiralCount; i++) {
                            float a = baseAngle + MathHelper.TwoPi * i / VSlimeDirector.SuckSpiralCount;
                            SpawnSlime(ctx, npc.Center + a.ToRotationVector2() * VSlimeDirector.SuckSpawnRadius, turn, rng);
                        }
                    }
                    break;
                default:
                    if (local % VSlimeDirector.SuckRandomInterval == 0) {
                        int count = rng.Next(VSlimeDirector.SuckRandomMin, VSlimeDirector.SuckRandomMax + 1);
                        for (int i = 0; i < count; i++) {
                            float a = rng.NextFloat(MathHelper.TwoPi);
                            float r = VSlimeDirector.SuckSpawnRadius * rng.NextFloat(0.92f, 1.06f);
                            SpawnSlime(ctx, npc.Center + a.ToRotationVector2() * r, rng.NextFloat(-0.002f, 0.002f), rng);
                        }
                    }
                    break;
            }
        }

        private static void SpawnSlime(VSlimeStateContext ctx, Vector2 pos, float turn, UnifiedRandom rng) {
            Shoot<VSlimeSuckedSlime>(ctx, pos, Vector2.Zero, VSlimeDirector.DmgSuckedSlime, rng.Next(VSlimeSuckedSlime.LookCount), turn, ctx.Npc.whoAmI);
        }

        /// <summary>法阵散成紫色粒子:沿星轨与符号盘随机撒,向外飘</summary>
        private static void ScatterCircle(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            for (int i = 0; i < 6; i++) {
                float a = Main.rand.NextFloat(MathHelper.TwoPi);
                float r = VSlimeDirector.CircleRadius * (Main.rand.NextBool() ? 1f : 0.66f) + Main.rand.NextFloat(-30f, 30f);
                Vector2 pos = npc.Center + a.ToRotationVector2() * r;
                Dust d = Dust.NewDustPerfect(pos, Main.rand.NextBool(3) ? DustID.GemAmethyst : DustID.PurpleTorch, a.ToRotationVector2() * Main.rand.NextFloat(1f, 4f), 80, default,
                    Main.rand.NextFloat(1.1f, 1.8f));
                d.noGravity = true;
            }
        }

        /// <summary>变身奇点史莱姆:头顶白色十字星环亮起,周身白光,爆闪</summary>
        private static void Reveal(VSlimeStateContext ctx) {
            NPC npc = ctx.Npc;
            ctx.Pulse = 1f;
            ctx.Owner.KickSpring(-0.45f);
            VSlimeVfx.Burst(npc.Center, 4f, Color.White, VSlimeVfx.StarCore);
            VSlimeVfx.Stardust(npc.Center, 50, 4f, 14f, 1.3f);
            VSlimeVfx.Shake(npc.Center, 10f);
            VSlimeVfx.Flash(npc.Center, 0.4f);
            VSlimeVfx.SkyFlash(1f);
            VSlimeVfx.Cue("truemoonlighthit", npc.Center, 0.8f);
        }
    }
}
