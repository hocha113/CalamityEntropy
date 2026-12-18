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
    /// 50%血转阶段史莱姆归墟:化漩涡回满血无敌并缩圈90格,75格法阵生12星座并轮换吸史莱姆与辉星
    /// 星座全碎帧存入Combo同步,随后法阵消散并变身奇点史莱姆进二阶段
    /// </summary>
    [VaultState((int)VSlimeStateIndex.MaelstromShift, typeof(VSlimeStateContext))]
    public class VSlimeMaelstromShiftState : VSlimeStateBase
    {
        public override VSlimeStateIndex StateIndex => VSlimeStateIndex.MaelstromShift;
        public override int TimeoutFrames => int.MaxValue;
        public override bool RequiresTarget => false;

        private const float RowSpacing = 74f; //直线排间距(px)
        private const int CountGrace = 30; //星座生成同步宽限(帧)

        private bool spawned;
        private int noTarget; //仅服务端连续无目标帧(不同步)
        private int barrageFrom = -1; //仅服务端第三段预警起始段内帧,-1等待清场(不同步)

        public override void OnEnter(VSlimeStateContext ctx) {
            base.OnEnter(ctx);
            NPC npc = ctx.Npc;
            VSlimeHostileProjectile.ClearAll();
            ctx.Combo = 0;
            if (IsServer) {
                ctx.Phase = VSlimeForm.Maelstrom;
                if (!ctx.ArenaActive) {
                    ctx.ArenaActive = true;
                    ctx.ArenaCenter = npc.Center;
                }
                if (ctx.ArenaRadius < VSlimeDirector.ArenaMaelstromRadius) {
                    ctx.ArenaRadius = VSlimeDirector.ArenaMaelstromRadius;
                }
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
            ctx.CircleAngle = (Timer - form) * VSlimeDirector.CircleSpin;
            bool ending = ctx.Combo > 0;
            int endFrom = ctx.Combo;

            //漩涡成形与收尾变形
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

            //法阵亮度与消散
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
            //全员失效直接离场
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

        /// <summary>三段各5秒轮换(仅服务端生成,出生在法阵外限制圈内)</summary>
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
                        //切线排14只直线吸入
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
                        //一圈9只交替转向螺旋吸入
                        float baseAngle = rng.NextFloat(MathHelper.TwoPi);
                        float turn = VSlimeDirector.SuckSpiralTurn * (local / VSlimeDirector.SuckSpiralInterval % 2 == 0 ? 1f : -1f);
                        for (int i = 0; i < VSlimeDirector.SuckSpiralCount; i++) {
                            float a = baseAngle + MathHelper.TwoPi * i / VSlimeDirector.SuckSpiralCount;
                            SpawnSlime(ctx, npc.Center + a.ToRotationVector2() * VSlimeDirector.SuckSpawnRadius, turn, rng);
                        }
                    }
                    break;
                default:
                    Barrage(ctx, local);
                    break;
            }
        }

        /// <summary>第三段:清场后拉30帧紫预警连射高速辉星,末120帧改每60帧5发30度扇形</summary>
        private void Barrage(VSlimeStateContext ctx, int local) {
            NPC npc = ctx.Npc;
            int fanFrom = VSlimeDirector.SuckPatternFrames - VSlimeDirector.SuckFanTail;
            if (local == 0) {
                barrageFrom = -1;
            }
            if (local >= fanFrom) {
                if ((local - fanFrom) % VSlimeDirector.SuckFanInterval == 0) {
                    float aim = (ctx.Target.Center - npc.Center).ToRotation();
                    for (int i = 0; i < VSlimeDirector.SuckFanCount; i++) {
                        float a = aim + VSlimeDirector.SuckFanSpread * (i / (float)(VSlimeDirector.SuckFanCount - 1) - 0.5f);
                        FireStar(ctx, a);
                    }
                }
                return;
            }
            if (barrageFrom < 0) {
                if (local >= VSlimeDirector.SuckWaitMax || !AnySuckedSlime(npc)) {
                    barrageFrom = local;
                    Shoot<VSlimeAimLine>(ctx, npc.Center, Vector2.Zero, 1, npc.whoAmI, ctx.Target.whoAmI, fanFrom - local);
                }
                return;
            }
            int since = local - barrageFrom - VSlimeDirector.SuckBarrageWarn;
            if (since >= 0 && since % VSlimeDirector.SuckBarrageInterval == 0) {
                FireStar(ctx, (ctx.Target.Center - npc.Center).ToRotation());
            }
        }

        private static void FireStar(VSlimeStateContext ctx, float angle) {
            Vector2 dir = angle.ToRotationVector2();
            float speed = VSlimeDirector.SuckBarrageSpeed;
            Shoot<VSlimeStar>(ctx, ctx.Npc.Center + dir * VSlimeDirector.MaelstromRadius * 0.6f, dir * speed, VSlimeDirector.DmgStar, VSlimeStar.ModeBurst, 1f, speed);
        }

        private static bool AnySuckedSlime(NPC boss) {
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.ModProjectile is VSlimeSuckedSlime && (int)p.ai[2] == boss.whoAmI) {
                    return true;
                }
            }
            return false;
        }

        private static void SpawnSlime(VSlimeStateContext ctx, Vector2 pos, float turn, UnifiedRandom rng) {
            Shoot<VSlimeSuckedSlime>(ctx, pos, Vector2.Zero, VSlimeDirector.DmgSuckedSlime, rng.Next(VSlimeSuckedSlime.LookCount), turn, ctx.Npc.whoAmI);
        }

        /// <summary>法阵散成紫色粒子</summary>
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

        /// <summary>奇点显形爆闪</summary>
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
