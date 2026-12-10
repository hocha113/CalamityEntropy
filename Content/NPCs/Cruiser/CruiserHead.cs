using CalamityEntropy.Content.Biomes;
using CalamityEntropy.Content.Buffs;
using CalamityEntropy.Content.NPCs.Cruiser.Core;
using CalamityEntropy.Content.NPCs.Cruiser.States;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Content.Projectiles;
using CalamityEntropy.Content.Projectiles.Cruiser;
using CalamityEntropy.Content.Skies;
using CalamityEntropy.Core.AI;
using CalamityEntropy.Core.CalamityRef;
using InnoVault;
using InnoVault.PRT;
using InnoVault.StateMachines;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.Cruiser
{
    /// <summary>巡游者头部主控:ai[3] 存状态号,ai[2] 存阶段,关闭原版联机插值平滑防体节脱节</summary>
    [AutoloadBossHead]
    public partial class CruiserHead : ModNPC
    {
        #region 状态机与联机
        private NpcStateMachine<CruiserStateContext> stateMachine;
        public CruiserStateContext Context { get; private set; }
        private readonly CEBossNetMotion netMotion = new();

        /// <summary>当前状态号(读已同步 ai[3])</summary>
        public CruiserStateIndex CurrentState => (CruiserStateIndex)(int)NPC.ai[3];

        /// <summary>阶段 1 或 2(读 ai[2]),CEEntityOverlay 依赖此字段名</summary>
        public int phase => System.Math.Max(1, (int)NPC.ai[2]);
        #endregion

        #region 战斗状态字段
        public float DamageReduction = CruiserDirector.DRPhase1;  //承伤减伤,随包同步

        public int noaitime = CruiserDirector.IntroFrames;  //登场骑瓶倒计时(帧),归零揭幕
        public int phaseTrans = 0;  //转阶段进度 0~122,须同步
        public int notargettime = 0;  //无目标累计帧数(不清零)
        public float maxDistance = CruiserDirector.ArenaRadiusStart;  //战场半径(px)
        public float maxDistanceTarget = CruiserDirector.ArenaRadiusTargetStart;
        public Vector2 SpaceCenter = Vector2.Zero;  //战场中心
        public int tail = -1;  //尾节索引

        public bool DeathAnm = false;
        public int DeathAnmCount = CruiserDirector.DeathAnmFrames;

        private int length = CruiserDirector.ChainSegments;
        private bool b_added = false;
        private bool phase2SegmentsDone = false;
        private bool introRevealed = false;  //防同步改写跳过 0
        private bool phaseTransCued = false;
        #endregion

        #region 链条与表现字段
        //链条骨架在 CruiserChainRig.cs 中按已同步坐标本地解算

        public float flagellumAngle = 50;  //鞭毛张角(触发新星,须同步)
        private float flagellumRest = 50;
        public float whipSpeed = 0;  //鞭击角速度(须同步)
        public bool whipActive = false;  //鞭击中标志(须同步)

        public float alpha = 1;
        public float whiteLerp = 0;
        public float camLerp = 0;
        public float WarningAlpha = 0;
        public bool candraw = false;  //CEEntityOverlay 代绘标记
        #endregion

        #region 兼容公开字段
        public float ProgressDraw = 0;
        public float speedMuti = 1;
        public float speed = 18;
        public float targetSpeed = 18;
        public int slowDownTime = 0;
        public int nrc = 0;
        public int rotDist = 900;
        public Vector2 rotPos = Vector2.Zero;
        public int circleDir = 1;
        public bool flag = false;
        public int counterc = 0;
        public float jaslowdown = 0;
        public float aitype = 0;
        #endregion

        #region 定义
        public override void SetStaticDefaults() {
            Main.npcFrameCount[NPC.type] = 1;
            NPCID.Sets.MustAlwaysDraw[NPC.type] = true;
            NPCID.Sets.BossBestiaryPriority.Add(Type);
            NPCID.Sets.NPCBestiaryDrawModifiers value = new NPCID.Sets.NPCBestiaryDrawModifiers() {
                Scale = 0.48f,
                PortraitScale = 0.56f,
                CustomTexturePath = "CalamityEntropy/Assets/Extra/CruiserBes",
                PortraitPositionXOverride = 0,
                PortraitPositionYOverride = 0
            };
            NPCID.Sets.NPCBestiaryDrawOffset[Type] = value;
            NPCID.Sets.MPAllowedEnemies[Type] = true;
            NPCID.Sets.ImmuneToRegularBuffs[Type] = true;
            //头体尾均按类型禁用联机插值平滑
            NPCID.Sets.NoMultiplayerSmoothingByType[Type] = true;
        }

        public override void SetDefaults() {
            //减伤取 DRPhase1,转阶段换 DRPhase2
            DamageReduction = CruiserDirector.DRPhase1;
            NPC.boss = true;
            //状态号在 ai[3],模组 NPC 默认 aiStyle -1,原版 aiStyle == 0 从未为它跑过
            NPC.aiStyle = -1;
            NPC.width = CruiserDirector.Width;
            NPC.height = CruiserDirector.Height;
            NPC.damage = CruiserDirector.BaseDamage;
            if (Main.expertMode) {
                NPC.damage += CruiserDirector.DamageExpert;
            }
            if (Main.masterMode) {
                NPC.damage += CruiserDirector.DamageMaster;
            }
            NPC.defense = CruiserDirector.Defense;
            NPC.lifeMax = CruiserDirector.LifeMax;
            //装灾厄读死亡/复仇,缺席仍走大师/专家兜底
            if (CECal.IsDeathMode) {
                NPC.damage += CruiserDirector.DamageDeath;
                length += CruiserDirector.ChainSegmentsDeathBonus;
            }
            else if (CECal.IsRevengeance) {
                NPC.damage += CruiserDirector.DamageRevenge;
                length += CruiserDirector.ChainSegmentsRevengeBonus;
            }
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCHit4;
            NPC.value = CruiserDirector.Value;
            NPC.knockBackResist = 0f;
            NPC.noTileCollide = true;
            NPC.noGravity = true;
            NPC.Entropy().VoidTouchDR = CruiserDirector.VoidTouchDR;
            NPC.dontCountMe = true;
            NPC.scale = 1f;
            if (Main.masterMode) {
                NPC.scale = CruiserDirector.ScaleMaster;
            }
            if (Main.getGoodWorld) {
                NPC.scale = CruiserDirector.ScaleGetGood;
                NPC.lifeMax += CruiserDirector.LifeMaxGetGoodBonus;
            }
            if (Main.zenithWorld) {
                NPC.scale = CruiserDirector.ScaleZenith;
                length = CruiserDirector.ChainSegmentsZenith;
            }
            NPC.netAlways = true;
            NPC.Entropy().damageMul = CruiserDirector.DamageMulStart;
            if (!Main.dedServ) {
                Music = MusicLoader.GetMusicSlot(Mod, "Assets/Sounds/Music/CruiserBoss");
            }
            SpawnModBiomes = new int[] { ModContent.GetInstance<VoidDummyBoime>().Type };
        }
        #endregion

        #region 状态机装配
        private void EnsureContext() {
            Context ??= new CruiserStateContext {
                Npc = NPC,
                Owner = this,
            };
            Context.Npc = NPC;
            Context.Owner = this;
        }

        private void InitializeStateMachine() {
            EnsureContext();
            if (NPC.ai[2] < 1f) {
                NPC.ai[2] = 1f;
            }
            stateMachine = new NpcStateMachine<CruiserStateContext>(Context);
            CEBossHost.HookStateSwapAdoption(netMotion, stateMachine);

            IVaultState<CruiserStateContext> initial = null;
            if (VaultUtils.isClient) {
                initial = VaultStateRegistry<CruiserStateContext>.Create((int)NPC.ai[3]);
            }
            stateMachine.SetInitialState(initial ?? new CruiserTryToClosePlayerState());
        }
        #endregion

        #region AI
        public override void AI() {
            EnsureContext();
            if (stateMachine == null) {
                InitializeStateMachine();
            }

            bool client = VaultUtils.isClient;
            if (client) {
                netMotion.BeginFrame(NPC);
                CEBossHost.AdoptTimingAtFrameStart(netMotion, stateMachine);
            }

            UpdateHitRecords();

            if (DeathAnm) {
                UpdateDeathAnimation();
                if (!client) {
                    CEBossHost.Heartbeat(NPC);
                }
                UpdateChainRig();
                if (client) {
                    netMotion.EndFrame(NPC);
                }
                return;
            }

            NPC.Entropy().damageMul += CruiserDirector.DamageMulRamp;
            if (NPC.Entropy().damageMul > 1) {
                NPC.Entropy().damageMul = 1;
            }
            counterc++;
            ReportSky();

            if (noaitime > 0) {
                NPC.dontTakeDamage = true;
                //骑瓶期链骨全部钉在头部,由 UpdateChainRig 处理
                foreach (Projectile pj in Main.ActiveProjectiles) {
                    if (pj.ModProjectile is VoidBottleThrow) {
                        //骑瓶期是位置直写,不是速度积分,预测器会和它冲突,所以丢掉预测
                        NPC.Center = pj.Center;
                        netMotion.ForgetPrediction();
                        break;
                    }
                }
            }
            else if (CurrentState == CruiserStateIndex.PhaseTransing) {
                NPC.dontTakeDamage = true;
            }
            noaitime--;

            //用闩锁+区间防同步改写跳过 0
            if (!introRevealed && noaitime <= 0) {
                introRevealed = true;
                //中途加入客户端跳过揭幕闪电与免伤覆写
                if (noaitime > -CruiserStateBase.CueCatchUpGrace) {
                    NPC.dontTakeDamage = false;
                    CruiserSkyDrive.PushBurst(CruiserDirector.SkyIntroBurstBolts);
                    if (!client) {
                        NPC.netUpdate = true;
                    }
                }
            }

            if (noaitime < 0) {
                EnsureChainParts();
                Main.LocalPlayer.Entropy().crSky = CruiserDirector.LegacySkyTimer;
                int lastTarget = NPC.target;
                NPC.TargetClosest();
                if (!VaultUtils.isClient && NPC.target != lastTarget) {
                    NPC.netUpdate = true;
                }
                maxDistance += (maxDistanceTarget - maxDistance) * CruiserDirector.ArenaRadiusLerp;
                ApplyArenaDebuff();

                UpdateContextFacts();
                if (Context.TargetValid) {
                    UpdateMouthApproach();
                    EvaluatePhaseTransition();
                    SettleArena();
                }
                //脱战仍须跑状态机以接收服务端状态同步
                Context.BeginFrameDefaults();
                stateMachine.Update();

                if (Context.TargetValid) {
                    //虚空激光自管朝向
                    if (CurrentState != CruiserStateIndex.VoidLaser) {
                        NPC.rotation = NPC.velocity.ToRotation();
                    }
                }
                else {
                    notargettime++;
                    NPC.velocity.Y += CruiserDirector.NoTargetRise;
                    if (notargettime > CruiserDirector.DespawnNoTargetFrames && !client) {
                        NPC.active = false;
                        NPC.netUpdate = true;
                    }
                    NPC.rotation = NPC.velocity.ToRotation();
                }

                SettleMouth();
                UpdatePhase2Exhaust();
                UpdateFlagellum();
            }

            if (!client) {
                CEBossHost.Heartbeat(NPC);
            }
            UpdateChainRig();
            if (client) {
                netMotion.EndFrame(NPC);
            }
        }

        /// <summary>天空强度续租(各端本地):骑瓶蓄力期渐临到 0.6,揭幕后推满;P2 转换抬躁动</summary>
        private void ReportSky() {
            //死亡演出分支在上方提前 return,续租自然过期,天空威压随死亡消退
            float skyDrive = noaitime > 0
                ? (1f - noaitime / CruiserDirector.SkyIntroDivisor) * CruiserDirector.SkyIntroCap
                : 1f;
            float skyAgitation = Context.Phase == 2
                ? MathHelper.Clamp(phaseTrans / CruiserDirector.SkyAgitationDivisor, 0f, 1f)
                : 0f;
            CruiserSkyDrive.Report(skyDrive, skyAgitation);
        }

        private void UpdateDeathAnimation() {
            WarningAlpha = 0;
            if (camLerp < 1) {
                camLerp += CruiserDirector.DeathCamRamp;
            }
            else {
                camLerp = CruiserDirector.DeathCamHold;
            }
            Main.LocalPlayer.Entropy().screenShift = camLerp;
            Main.LocalPlayer.Entropy().screenPos = NPC.Center;
            if (NPC.velocity.Length() > CruiserDirector.DeathSpeedFloor) {
                NPC.velocity *= CruiserDirector.DeathDrag;
            }
            NPC.rotation = NPC.velocity.ToRotation();
            DeathAnmCount--;
            if (whiteLerp < 1) {
                whiteLerp += CruiserDirector.DeathWhiteRamp;
            }
            //死亡演出每 6 tick 放一颗爆闪,dedServ 守卫不能漏,否则服务端会多出对不上的粒子
            if (DeathAnmCount % CruiserDirector.DeathBurstInterval == 0 && !Main.dedServ) {
                PRTLoader.NewParticle<PRT_PremultBurst>(NPC.Center, Vector2.Zero, Color.LightBlue, 3.2f).Configure(1, true, PRTDrawModeEnum.AdditiveBlend, 0);
            }
            if (DeathAnmCount <= 0 && !VaultUtils.isClient) {
                NPC.StrikeInstantKill();
                NPC.netSpam = 9;
                NPC.netUpdate = true;
            }
        }

        /// <summary>仅服务端生成体节与尾节实体,并同步 ai 槽位</summary>
        private void EnsureChainParts() {
            if (b_added) {
                return;
            }
            b_added = true;
            if (VaultUtils.isClient) {
                return;
            }
            int syg = NPC.whoAmI;
            for (int i = 0; i < length + 1; i++) {
                int type = i == length ? ModContent.NPCType<CruiserTail>() : ModContent.NPCType<CruiserBody>();
                int bodyIndex = NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y, type);

                Main.npc[bodyIndex].ai[1] = syg;
                Main.npc[bodyIndex].ai[2] = i;
                //体节 ai[3] 存头部索引
                Main.npc[bodyIndex].ai[3] = NPC.whoAmI;
                Main.npc[bodyIndex].realLife = NPC.whoAmI;
                syg = bodyIndex;
                //NewNPC 首包早于 ai 赋值,须补同步
                if (Main.netMode == NetmodeID.Server) {
                    NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, bodyIndex);
                    Main.npc[bodyIndex].netUpdate = true;
                }
            }
            tail = syg;
            NPC.netUpdate = true;
        }

        private void ApplyArenaDebuff() {
            foreach (Player p in Main.ActivePlayers) {
                if (CEUtils.getDistance(SpaceCenter, p.Center) > maxDistance) {
                    if (!Main.dedServ) {
                        p.AddBuff(ModContent.BuffType<VoidTouch>(), CruiserDirector.ArenaDebuffFrames);
                    }
                }
            }
        }

        private void UpdateContextFacts() {
            Context.Npc = NPC;
            Context.Owner = this;
            Context.Target = NPC.HasValidTarget ? Main.player[NPC.target] : null;
            Context.TargetValid = NPC.HasValidTarget;
            Context.TargetDistance = Context.TargetValid ? NPC.Distance(Context.Target.Center) : 0f;
        }

        /// <summary>张嘴预备(纯绘制)。六个状态被排除在外,它们自己管嘴</summary>
        private void UpdateMouthApproach() {
            Player target = Context.Target;
            float dist = NPC.Distance(target.Center);
            CruiserStateIndex state = CurrentState;
            bool excluded = state == CruiserStateIndex.SplittingVoidStar
                || state == CruiserStateIndex.VoidResidue
                || state == CruiserStateIndex.BiteAndDash
                || state == CruiserStateIndex.EnergyBall
                || state == CruiserStateIndex.AroundPlayerAndShootVoidStar
                || state == CruiserStateIndex.AroundSpawnVoidBomb;
            if (!Context.Biting && dist < CruiserDirector.MouthOpenFar && !excluded) {
                Context.MouthRot += Utils.Remap(dist, CruiserDirector.MouthOpenFar, CruiserDirector.MouthOpenNear, 0, CruiserDirector.MouthOpenRate);
                if (dist < float.Max(CruiserDirector.BiteTriggerSpeedFloor, NPC.velocity.Length()) * CruiserDirector.BiteTriggerFactor) {
                    Context.Biting = true;
                }
            }
        }

        /// <summary>阶段判定与转阶段推进</summary>
        private void EvaluatePhaseTransition() {
            int phaseNow = NPC.life < NPC.lifeMax / CruiserDirector.Phase2LifeDivisor ? 2 : 1;
            if (Context.Phase != phaseNow) {
                Context.Phase = phaseNow;
                if (!VaultUtils.isClient) {
                    NPC.netUpdate = true;
                }
            }
            if (phaseNow != 2) {
                return;
            }

            if (phaseTrans < CruiserDirector.PhaseTransFrames) {
                if (!VaultUtils.isClient && CurrentState != CruiserStateIndex.PhaseTransing) {
                    stateMachine.ChangeState(new CruiserPhaseTransingState());
                }
                phaseTrans++;
                //转阶段首帧触发闪电爆发,中途加入跳过
                if (!phaseTransCued && phaseTrans >= 1) {
                    phaseTransCued = true;
                    if (phaseTrans <= 1 + CruiserStateBase.CueCatchUpGrace) {
                        CruiserSkyDrive.PushBurst(CruiserDirector.SkyPhaseTransBurstBolts);
                    }
                }
                alpha *= CruiserDirector.PhaseTransAlphaDecay;
                Context.AttackIndex = 0;
                if (phaseTrans <= CruiserDirector.PhaseTransClearWindow) {
                    flagellumAngle = 0;
                    whipSpeed = 0;
                    whipActive = false;
                    foreach (Projectile p in Main.ActiveProjectiles) {
                        if (p.ModProjectile is CruiserEnergyBall || p.ModProjectile is VoidResidue) {
                            p.active = false;
                        }
                    }
                }
                return;
            }

            //转阶段结束,应用二阶段属性与体节
            NPC.Entropy().VoidTouchDR = CruiserDirector.VoidTouchDRPhase2;
            NPC.dontTakeDamage = false;
            NPC.width = CruiserDirector.WidthPhase2;
            NPC.height = CruiserDirector.HeightPhase2;
            ApplyPhase2Segments();
            if (!VaultUtils.isClient && CurrentState == CruiserStateIndex.PhaseTransing) {
                //直接切 VoidSpike,不清 ChangeCounter 与 AttackIndex
                stateMachine.ChangeState(new CruiserVoidSpikeState());
                NPC.netUpdate = true;
            }
            if (alpha < 1) {
                alpha += CruiserDirector.PhaseTransAlphaRise;
                if (alpha > 1) {
                    alpha = 1;
                }
            }
        }

        /// <summary>二阶段体节缩尺寸(全端)与裁除(仅服务端);按体节 ai[3] 识别归属</summary>
        private void ApplyPhase2Segments() {
            if (phase2SegmentsDone) {
                return;
            }
            bool authority = !VaultUtils.isClient;
            bool found = false;
            foreach (NPC n in Main.npc) {
                if (!n.active || (n.ModNPC is not CruiserBody && n.ModNPC is not CruiserTail) || (int)n.ai[3] != NPC.whoAmI) {
                    continue;
                }
                found = true;
                if (n.ai[2] <= CruiserDirector.SegmentKeepMaxIndex && n.ai[2] > CruiserDirector.SegmentShrinkMinIndex) {
                    n.width = CruiserDirector.SegmentSizePhase2;
                    n.height = CruiserDirector.SegmentSizePhase2;
                }
                if (authority && n.ai[2] > CruiserDirector.SegmentKeepMaxIndex) {
                    n.active = false;
                    n.netUpdate = true;
                    if (Main.dedServ) {
                        NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, n.whoAmI, 0f, 0f, 0f, 0);
                    }
                }
            }
            if (found) {
                phase2SegmentsDone = true;
            }
        }

        private void SettleArena() {
            maxDistanceTarget = CruiserDirector.ArenaRadiusEngaged;
            if (ChainPointCount > 0) {
                SpaceCenter = (NPC.Center + ChainPoint(ChainPointCount - 1)) / 2f;
            }
            if (CurrentState == CruiserStateIndex.PhaseTransing) {
                SpaceCenter = Context.Target.Center;
                maxDistanceTarget = CruiserDirector.ArenaRadiusPhaseTrans;
            }
        }

        /// <summary>嘴部咬合动画结算(纯绘制)</summary>
        private void SettleMouth() {
            if (Context.Biting) {
                Context.MouthRot += CruiserDirector.BiteCloseRate;
                if (Context.MouthRot < CruiserDirector.MouthMin) {
                    Context.Biting = false;
                }
            }
            else {
                Context.MouthRot *= CruiserDirector.MouthDecay;
            }
            if (Context.MouthRot < CruiserDirector.MouthMin) {
                Context.MouthRot = CruiserDirector.MouthMin;
            }
        }

        /// <summary>二阶段尾焰与全场无限飞行(每帧回满翅膀时间)</summary>
        private void UpdatePhase2Exhaust() {
            if (phaseTrans <= CruiserDirector.PhaseTransDrawSwitch) {
                return;
            }
            foreach (var plr in Main.ActivePlayers) {
                plr.wingTime = plr.wingTimeMax;
            }
            if (Main.dedServ) {
                return;
            }
            var r = Main.rand;
            for (int i = 0; i < CruiserDirector.ExhaustCount; i++) {
                var p = PRTLoader.NewParticle<PRT_Void>(NPC.Center - NPC.rotation.ToRotationVector2() * CruiserDirector.ExhaustNozzleBack,
                    new Vector2((float)((r.NextDouble() - 0.5) * CruiserDirector.ExhaustJitterX), (float)((r.NextDouble() - 0.5) * CruiserDirector.ExhaustJitterY)), Color.White, 1f);
                p.shape = 4;
                p.Opacity = CruiserDirector.ExhaustOpacity * NPC.scale;
                p.ad = CruiserDirector.ExhaustFade;
            }
            for (int i = 0; i < CruiserDirector.ExhaustCount; i++) {
                var p = PRTLoader.NewParticle<PRT_Void>(NPC.Center - NPC.rotation.ToRotationVector2() * CruiserDirector.ExhaustNozzleBack - NPC.velocity * 0.5f,
                    new Vector2((float)((r.NextDouble() - 0.5) * CruiserDirector.ExhaustJitterX), (float)((r.NextDouble() - 0.5) * CruiserDirector.ExhaustJitterY)), Color.White, 1f);
                p.shape = 4;
                p.Opacity = CruiserDirector.ExhaustOpacity * NPC.scale;
                p.ad = CruiserDirector.ExhaustFade;
            }
        }
        #endregion

        #region 同步
        /// <summary>定长额外同步包,字段顺序须与 ReceiveExtraAI 严格一致</summary>
        public override void SendExtraAI(BinaryWriter writer) {
            EnsureContext();
            int stateId = (int)NPC.ai[3];
            int timer = 0;
            int counter = 0;
            if (stateMachine?.CurrentState is CruiserStateBase state) {
                stateId = state.StateId;
                timer = state.Timer;
                counter = state.Counter;
            }
            CEBossNetMotion.WriteTiming(writer, stateId, timer, counter);

            //持久累加量:被逐帧积分出来、又反过来决定出手时机的量
            writer.Write(NPC.rotation);
            writer.Write(flagellumAngle);
            writer.Write(whipSpeed);
            writer.Write(whipActive);
            writer.Write(maxDistance);
            writer.WriteVector2(SpaceCenter);

            //状态标量
            writer.Write(Context.ChangeCounter);
            writer.Write(Context.LaserAim);
            writer.Write(Context.AttackIndex);
            writer.Write(noaitime);
            writer.Write(phaseTrans);
            writer.Write(NPC.defense);
            writer.Write(DamageReduction);
            writer.Write(NPC.dontTakeDamage);
            writer.Write(DeathAnm);
            writer.Write(DeathAnmCount);

            //部件索引
            writer.Write(tail);
        }

        public override void ReceiveExtraAI(BinaryReader reader) {
            EnsureContext();
            int localStateId = -1;
            int localTimer = 0;
            if (stateMachine?.CurrentState is CruiserStateBase state) {
                localStateId = state.StateId;
                localTimer = state.Timer;
            }
            netMotion.ReceiveTiming(reader, NPC, localStateId, localTimer);

            NPC.rotation = reader.ReadSingle();
            flagellumAngle = reader.ReadSingle();
            whipSpeed = reader.ReadSingle();
            whipActive = reader.ReadBoolean();
            maxDistance = reader.ReadSingle();
            SpaceCenter = reader.ReadVector2();

            //帧计数被各状态做 == N 判定,需用容差采纳避免关键帧跳过或重放
            Context.ChangeCounter = CEBossNetAdopt.AdoptFrameCounter(Context.ChangeCounter, reader.ReadInt32());
            Context.LaserAim = CEBossNetAdopt.AdoptFrameCounter(Context.LaserAim, reader.ReadInt32());
            Context.AttackIndex = reader.ReadInt32();
            noaitime = reader.ReadInt32();
            phaseTrans = reader.ReadInt32();
            NPC.defense = reader.ReadInt32();
            DamageReduction = reader.ReadSingle();
            NPC.dontTakeDamage = reader.ReadBoolean();
            DeathAnm = reader.ReadBoolean();
            DeathAnmCount = reader.ReadInt32();

            tail = reader.ReadInt32();
        }
        #endregion

    }
}
