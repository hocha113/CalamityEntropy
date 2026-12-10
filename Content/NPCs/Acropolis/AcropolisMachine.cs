using CalamityEntropy.Common;
using CalamityEntropy.Content.Buffs;
using CalamityEntropy.Content.Items;
using CalamityEntropy.Content.Items.Lores;
using CalamityEntropy.Content.Items.MusicBoxes;
using CalamityEntropy.Content.Items.Tools;
using CalamityEntropy.Content.NPCs.Acropolis.Core;
using CalamityEntropy.Content.NPCs.Acropolis.States;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Content.Projectiles;
using CalamityEntropy.Core.AI;
using CalamityEntropy.Core.CalamityRef;
using InnoVault;
using InnoVault.PRT;
using InnoVault.StateMachines;
using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.Acropolis
{
    /// <summary>卫城机器主控:状态号写入 ai[3],形态写入 ai[2],服务端选招并生成弹幕</summary>
    [AutoloadBossHead]
    public partial class AcropolisMachine : ModNPC
    {
        #region 字段
        private NpcStateMachine<AcropolisStateContext> stateMachine;
        public AcropolisStateContext Context { get; private set; }
        private readonly CEBossNetMotion netMotion = new();
        private Player targetPlayer;

        public int _harpoon = -1;
        public bool Jumping = false;
        public bool JFlag = false;
        public int JumpCD = 0;  //允许跌至负数供追高跳判断
        public int dir = 1;     //翻转时 NPC.rotation 加 π,需同步
        public bool Dummy = false;
        public bool SetBoss = true;  //本地晋升切歌标记,不同步
        public bool Defeated = false;
        public int DeathCounter = AcropolisDirector.DeathCounterInit;
        public int dcounter = 0;
        public LoopSound chargeSnd = null;

        private int deathFrame = 0;
        private bool shotCueReady = false;
        private bool groundProbe = false;

        /// <summary>形态编号(写入 ai[2],1 未晋升,2 已晋升)</summary>
        public int phase {
            get => Context == null ? (int)NPC.ai[2] : Context.Phase;
            set {
                if (Context != null) {
                    Context.Phase = value;
                }
                else {
                    NPC.ai[2] = value;
                }
            }
        }
        #endregion

        #region 定义
        public override void SetStaticDefaults() {
            Main.npcFrameCount[NPC.type] = 1;
            NPCID.Sets.MustAlwaysDraw[NPC.type] = true;
            NPCID.Sets.BossBestiaryPriority.Add(Type);
            NPCID.Sets.NPCBestiaryDrawModifiers value = new NPCID.Sets.NPCBestiaryDrawModifiers() {
                Scale = 0.48f,
                PortraitScale = 0.56f,
                CustomTexturePath = "CalamityEntropy/Assets/BCL/AcropolisMachine",
                PortraitPositionXOverride = 0,
                PortraitPositionYOverride = -4
            };
            NPCID.Sets.NPCBestiaryDrawOffset[Type] = value;
            NPCID.Sets.MPAllowedEnemies[Type] = true;
            NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.OnFire] = true;
            NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.OnFire3] = true;
            //高速跳跃/鱼叉拉拽禁用原版联机平滑,使锁链两端读同一坐标层
            NPCID.Sets.NoMultiplayerSmoothingByType[Type] = true;
        }

        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[]
            {
                BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Biomes.TheUnderworld,
                new FlavorTextBestiaryInfoElement("Mods.CalamityEntropy.Acropolis")
            });
        }

        public override void SetDefaults() {
            NPC.aiStyle = -1;
            NPC.width = 142;
            NPC.height = 132;
            NPC.damage = 38;
            NPC.defense = 12;
            NPC.lifeMax = 3600;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = CEUtils.GetSound("chainsaw_break");
            NPC.value = 1600f;
            NPC.knockBackResist = 0f;
            NPC.noTileCollide = true;
            NPC.noGravity = true;
            NPC.dontCountMe = true;
            NPC.timeLeft *= 12;
            NPC.lavaImmune = true;
            NPC.scale = 1f;
            if (Main.getGoodWorld) {
                NPC.scale += 0.2f;
            }
            if (Main.zenithWorld) {
                NPC.scale += 0.8f;
            }
            NPC.boss = true;
        }

        public override bool CheckActive() {
            return !NPC.boss;
        }

        public static bool CanStandOn(Vector2 pos) {
            return !CEUtils.isAir(pos, true);
        }

        public bool CanStandOn(int x, int y) {
            if (!CEUtils.inWorld(x, y)) return false;
            return CanStandOn(new Vector2(x, y) * 16f);
        }
        #endregion

        #region 状态机装配
        private void EnsureContext() {
            Context ??= new AcropolisStateContext {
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
            stateMachine = new NpcStateMachine<AcropolisStateContext>(Context);
            CEBossHost.HookStateSwapAdoption(netMotion, stateMachine);

            IVaultState<AcropolisStateContext> initial = null;
            if (VaultUtils.isClient) {
                initial = VaultStateRegistry<AcropolisStateContext>.Create((int)NPC.ai[3]);
            }
            stateMachine.SetInitialState(initial ?? new AcropolisWalkState());
        }
        #endregion

        #region 鱼叉实体
        public NPC HarpoonEntity => _harpoon >= 0 && _harpoon < Main.maxNPCs ? Main.npc[_harpoon] : null;

        public bool HarpoonOnLauncher {
            get {
                NPC hp = HarpoonEntity;
                return hp != null && hp.ModNPC is Harpoon h && h.OnLauncher;
            }
        }

        private void EnsureHarpoonEntity() {
            if (_harpoon != -1 || VaultUtils.isClient) {
                return;
            }
            _harpoon = NPC.NewNPC(NPC.GetSource_FromAI(), 0, 0, ModContent.NPCType<Harpoon>(), 0, NPC.whoAmI);
            NPC spawned = HarpoonEntity;
            if (spawned != null) {
                spawned.Center = HarpoonPos;
                spawned.netSpam = 9;
                spawned.netUpdate = true;
            }
            NPC.netUpdate = true;
            NPC.netSpam = 0;
        }

        public void RequestHarpoonPull() {
            EnsureContext();
            Context.PullTimer = AcropolisDirector.PullTimerRefill;
            Jumping = true;
            JumpCD = AcropolisDirector.PullJumpCD;
        }

        public void ReleaseHarpoonPull() {
            JumpCD = AcropolisDirector.PullJumpCD;
            Jumping = false;
        }
        #endregion

        #region 主循环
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

            NPC.chaseable = NPC.boss;
            JumpCD--;
            EnsureRig();
            EnsureHarpoonEntity();

            if (NPC.life < 2) {
                Defeated = true;
            }
            if (Defeated) {
                RunDeathSequence();
                UpdateRig();
                if (client) {
                    netMotion.EndFrame(NPC);
                }
                return;
            }

            if (!NPC.HasValidTarget) {
                NPC.TargetClosest();
            }
            FindTarget();
            UpdateContextFacts();
            EvaluateGlobalTransitions();

            //未接战期仍调用 Update 以收状态同步包
            Context.BeginFrameDefaults();
            stateMachine.Update();

            if (Context.Engaged) {
                SettleCombatFrame();
                dcounter = 0;
            }
            else {
                if (stateMachine.CurrentState is AcropolisStateBase idle) {
                    idle.ResetTiming();
                }
                if (NPC.boss) {
                    RunDisengage();
                }
                else {
                    RunNonBossForm();
                }
            }

            ApplyBodyPhysics();
            UpdateDummyFlag();
            ApplyRotation();

            //骨架先步进再开火,使出膛位姿与本帧瞄准一致
            UpdateRig();
            FireQueuedShots();

            if (client) {
                netMotion.EndFrame(NPC);
            }
            else {
                CEBossHost.Heartbeat(NPC);
            }
        }

        private void FindTarget() {
            targetPlayer = NPC.HasValidTarget ? Main.player[NPC.target] : null;
        }

        private void UpdateContextFacts() {
            Context.Npc = NPC;
            Context.Owner = this;
            Context.Target = targetPlayer;
            Context.Enrange = AcropolisDirector.Enrange(NPC);
            Context.TargetDistance = targetPlayer == null ? 0f : CEUtils.getDistance(targetPlayer.Center, NPC.Center);
            Context.HarpoonOnLauncher = HarpoonOnLauncher;

            int onTile = 0;
            for (int i = 0; i < LegCount; i++) {
                if (LegOnTile(i)) {
                    onTile++;
                }
            }
            Context.LegsOnTile = onTile;
            Context.Grounded = onTile >= AcropolisDirector.LegsOnTileForGround || CEUtils.CheckSolidTile(NPC.getRect());

            bool promoted = (float)NPC.life / NPC.lifeMax < AcropolisDirector.BossPromoteLifeRatio;
            Context.Engaged = promoted && targetPlayer != null
                && Context.TargetDistance < AcropolisDirector.DisengageDistance;
            Context.TargetValid = Context.Engaged;

            if (Context.Engaged) {
                Context.TeslaCD -= Context.Enrange;
            }
        }

        private void EvaluateGlobalTransitions() {
            if ((float)NPC.life / NPC.lifeMax < AcropolisDirector.BossPromoteLifeRatio) {
                if (SetBoss) {
                    SetBoss = false;
                    if (!Main.dedServ) {
                        Music = MusicLoader.GetMusicSlot(Mod, "Assets/Sounds/Music/HellBlazenRobotics");
                    }
                    NPC.boss = true;
                    Context.Phase = 2;
                }
                NPC.noTileCollide = true;
            }
            else {
                NPC.boss = false;
                NPC.noTileCollide = false;
                Context.Phase = 1;
            }
        }
        #endregion

        #region 战斗背景行为
        private void SettleCombatFrame() {
            Player player = Context.Target;
            float enrange = Context.Enrange;

            //默认炮口瞄准玩家并按距离补抛物线落差
            if (Context.CannonAim == null) {
                float d = Context.TargetDistance;
                float drop = d > AcropolisDirector.IdleAimDropDistance
                    ? -(((d - AcropolisDirector.IdleAimDropDistance) * AcropolisDirector.IdleAimDropFactor)
                        * ((d - AcropolisDirector.IdleAimDropDistance) * AcropolisDirector.IdleAimDropFactor))
                    : 0f;
                Context.CannonAim = player.Center + new Vector2(0, AcropolisDirector.IdleAimRise) + new Vector2(0, drop);
            }

            if (!Jumping) {
                Context.JumpAndShoot = -1;
            }

            NPC harpoonEntity = HarpoonEntity;
            if (Context.HarpoonCharge <= AcropolisDirector.HarpoonAimChargeCap && Context.HarpoonOnLauncher) {
                harpoonAimTarget = player.Center;
            }
            else if (!Context.HarpoonOnLauncher && harpoonEntity != null) {
                harpoonAimTarget = harpoonEntity.Center;
            }

            ConsumeShotCue();
            UpdateHarpoonCycle(enrange, harpoonEntity);

            if (!Jumping || Context.KeepGroundedThisFrame) {
                UpdateGroundedMovement(player, enrange);
            }
            else {
                UpdateAirborneMovement();
            }

            UpdateFacing();

            if (Context.PullTimer-- > 0 && harpoonEntity != null) {
                NPC.velocity = (harpoonEntity.Center - NPC.Center).normalize() * AcropolisDirector.PullSpeed;
            }
        }

        //按 ShotCue 边沿变化触发单发电球排队
        private void ConsumeShotCue() {
            if (Context.LocalShotCue == Context.ShotCue) {
                return;
            }
            Context.LocalShotCue = Context.ShotCue;
            Context.QueueCannonShot(AcropolisDirector.SingleShotSpread, AcropolisDirector.SingleShotSpeed, 0f, AcropolisDirector.SingleShotRecoil);
        }

        //骨架步进后统一出膛:服务端生成弹幕,双端补后坐与音效
        private void FireQueuedShots() {
            List<AcropolisCannonShot> shots = Context.PendingShots;
            if (shots.Count == 0) {
                return;
            }
            Vector2 muzzle = Cannon.Muzzle;
            float barrel = Cannon.BarrelDir;
            for (int i = 0; i < shots.Count; i++) {
                AcropolisCannonShot shot = shots[i];
                if (!VaultUtils.isClient) {
                    Shoot<AcropolisTeslaBall>(muzzle, barrel.ToRotationVector2().RotatedByRandom(shot.Spread) * shot.Speed, 1f, shot.Ai0, NPC.whoAmI);
                }
                Cannon.Kick(shot.Recoil * dir);
                CEUtils.PlaySound("ofshoot", 1, muzzle);
            }
            shots.Clear();
        }

        private void UpdateHarpoonCycle(float enrange, NPC harpoonEntity) {
            if (Context.HarpoonOnLauncher) {
                Context.HarpoonCD -= enrange;
            }
            if (Context.HarpoonCD > 0f) {
                return;
            }
            if (!Context.HarpoonOnLauncher) {
                return;
            }
            Context.HarpoonCharge += AcropolisDirector.HarpoonChargeRate * enrange;
            if (Context.HarpoonCharge < 1f) {
                return;
            }
            Context.HarpoonCharge = 0f;
            Context.HarpoonCD = AcropolisDirector.HarpoonCDAfterLaunch;
            if (harpoonEntity == null || harpoonEntity.ModNPC is not Harpoon hp) {
                return;
            }
            hp.Back = AcropolisDirector.HarpoonBackFrames;
            hp.OnLauncher = false;
            harpoonEntity.velocity = HarpoonArm.BarrelDir.ToRotationVector2() * AcropolisDirector.HarpoonLaunchSpeed * NPC.scale;
            HarpoonArm.Kick(AcropolisDirector.HarpoonRecoil * dir);
            CEUtils.PlaySound("chainsawHit", 1, NPC.Center);
            if (!VaultUtils.isClient) {
                NPC.netUpdate = true;
                harpoonEntity.netUpdate = true;
            }
        }

        private void UpdateGroundedMovement(Player player, float enrange) {
            bool flag = false;
            if (Context.LegsOnTile >= AcropolisDirector.LegsOnTileForGround) {
                flag = true;
                if (JFlag) {
                    JFlag = false;
                    if (NPC.velocity.Y > 0) {
                        NPC.velocity.Y = 0;
                    }
                }
            }
            if (!(flag || CEUtils.CheckSolidTile(NPC.getRect()))) {
                NPC.velocity.Y += AcropolisDirector.FreeFallAccel;
                if (NPC.velocity.Y > AcropolisDirector.FreeFallMaxSpeed) {
                    NPC.velocity.Y = AcropolisDirector.FreeFallMaxSpeed;
                }
                return;
            }

            float yof = AcropolisDirector.HoverYOffset * NPC.scale;
            float hoverRise = -AcropolisDirector.HoverYOffset;
            //本体已经压到玩家下方时限速并额外阻尼,免得继续下落
            if (NPC.Center.Y - yof + hoverRise * NPC.scale * NPC.scale > player.Center.Y) {
                if (NPC.velocity.Y > AcropolisDirector.HoverFallClamp * NPC.scale) {
                    NPC.velocity.Y = AcropolisDirector.HoverFallClamp * NPC.scale;
                }
                if (NPC.velocity.Y > 0) {
                    NPC.velocity.Y *= AcropolisDirector.HoverFallDamp;
                }
            }

            float v = AcropolisDirector.HoverThrustNear;
            if (Math.Abs(NPC.Center.Y + yof - player.Center.Y) > AcropolisDirector.HoverFarDistance * NPC.scale) {
                v = AcropolisDirector.HoverThrustFar;
            }
            if (Math.Abs(NPC.Center.Y + yof - player.Center.Y) < AcropolisDirector.HoverDeadZone * NPC.scale) {
                v = 0;
                NPC.velocity.Y *= AcropolisDirector.HoverDeadZoneDamp;
            }
            v *= NPC.scale;

            if (Context.HarpoonOnLauncher && Math.Abs(yof + player.Center.Y - NPC.Center.Y) > AcropolisDirector.HoverGate * NPC.scale) {
                if (player.Center.Y + yof > NPC.Center.Y) {
                    NPC.velocity.Y += AcropolisDirector.HoverDownAccel * enrange * v;
                }
                else {
                    bool f = true;
                    bool f2 = false;
                    for (int i = 0; i < LegCount; i++) {
                        if (!LegOnTile(i)) {
                            continue;
                        }
                        float footY = LegFoot(i).Y;
                        if (footY > NPC.Center.Y + AcropolisDirector.LegLowThreshold * NPC.scale) {
                            f = false;
                        }
                        if (footY > NPC.Center.Y + AcropolisDirector.LegVeryLowThreshold * NPC.scale) {
                            f2 = true;
                        }
                    }
                    if (f || CEUtils.CheckSolidTile(NPC.getRect())) {
                        NPC.velocity.Y += AcropolisDirector.HoverUpAccel * enrange * v;
                    }
                    else if (f2) {
                        NPC.velocity.Y += AcropolisDirector.HoverPushDownAccel * enrange * v;
                    }
                }
            }

            if (Context.HarpoonOnLauncher
                && CEUtils.getDistance(NPC.Center, player.Center) > AcropolisDirector.WalkKeepDistance * NPC.scale) {
                NPC.velocity.X += Math.Sign(player.Center.X - NPC.Center.X) * AcropolisDirector.WalkAccel * enrange * NPC.scale;
            }
        }

        private void UpdateAirborneMovement() {
            if (Context.JumpAndShoot <= AcropolisDirector.JumpEndCounterGate && Context.PullTimer <= 0) {
                if (JumpCD < AcropolisDirector.JumpEndJumpCD
                    || (NPC.velocity.Y > 0 && CEUtils.CheckSolidTileOrPlatform(GroundProbeRect()))
                        && NPC.velocity.Y > AcropolisDirector.JumpEndFallSpeed) {
                    Jumping = false;
                    NPC.velocity *= 0;
                }
            }
            JFlag = true;
        }

        private Rectangle GroundProbeRect()
            => new Rectangle((int)NPC.position.X, (int)NPC.position.Y, NPC.width,
                (int)(NPC.height * AcropolisDirector.GroundProbeHeightScale));

        private void UpdateFacing() {
            if (NPC.velocity.X > 0) {
                if (dir == -1) {
                    NPC.rotation += MathHelper.Pi;
                }
                dir = 1;
            }
            if (NPC.velocity.X < 0) {
                if (dir == 1) {
                    NPC.rotation += MathHelper.Pi;
                }
                dir = -1;
            }
        }
        #endregion

        #region 形态分叉
        private void RunDisengage() {
            dcounter++;
            NPC.velocity.X += AcropolisDirector.DriftAccelX;
            if (CEUtils.CheckSolidTile(NPC.getRect())) {
                NPC.velocity.Y += AcropolisDirector.DriftUp;
            }
            else {
                NPC.velocity.Y += AcropolisDirector.DriftDown;
            }
            if (dcounter > AcropolisDirector.DespawnFrames && !VaultUtils.isClient) {
                NPC.active = false;
                NPC.netUpdate = true;
            }
        }

        private void RunNonBossForm() {
            NPC.velocity.Y += AcropolisDirector.DummyGravity;
            if (CEUtils.CheckSolidTile(NPC.getRect())) {
                NPC.velocity.Y = 0;
            }
        }

        private void ApplyBodyPhysics() {
            if (Jumping) {
                NPC.velocity.Y += AcropolisDirector.JumpGravity * NPC.scale;
            }
            else {
                NPC.velocity *= AcropolisDirector.GroundDrag;
            }
        }

        private void UpdateDummyFlag() {
            Dummy = false;
            groundProbe = CEUtils.CheckSolidTileOrPlatform(GroundProbeRect());
            if (NPC.boss) {
                return;
            }
            if (groundProbe) {
                NPC.velocity.X *= AcropolisDirector.DummyGroundDragX;
            }
            else {
                Dummy = true;
                NPC.rotation = CEUtils.RotateTowardsAngle(NPC.rotation,
                    NPC.velocity.X * AcropolisDirector.DummyTiltFactor, AcropolisDirector.DummyTiltRate, false);
            }
        }

        //腾空按横速倾斜,落地按左右支撑点连线对齐地形倾角
        private void ApplyRotation() {
            if (Jumping) {
                NPC.rotation = (Math.Abs(NPC.velocity.X * AcropolisDirector.AirRotationFactor).ToRotationVector2()
                    * new Vector2(dir, 1)).ToRotation();
                return;
            }
            if (!(NPC.boss || groundProbe)) {
                return;
            }

            Vector2 lr = Vector2.Zero;
            Vector2 rr = Vector2.Zero;
            int lc = 0;
            int rc = 0;
            int ontile = 0;
            for (int i = 0; i < LegCount; i++) {
                if (!LegOnTile(i)) {
                    continue;
                }
                ontile++;
                Vector2 foot = LegFoot(i);
                if (LegSide(i) < 0) {
                    lr += foot;
                    lc++;
                }
                else {
                    rr += foot;
                    rc++;
                }
            }

            if (ontile > 2) {
                if (lc > 0 && rc > 0) {
                    float r = ((rr / rc) - (lr / lc)).ToRotation();
                    float maxr = MathHelper.ToRadians(AcropolisDirector.MaxTerrainTiltDegrees);
                    if (r > maxr) {
                        r = maxr;
                    }
                    if (r < -maxr) {
                        r = -maxr;
                    }
                    if (dir < 0) {
                        r += MathHelper.Pi;
                    }
                    NPC.rotation = CEUtils.RotateTowardsAngle(NPC.rotation, r, AcropolisDirector.TerrainRotateRate, false);
                }
                else if (lc > rc) {
                    NPC.rotation += AcropolisDirector.SingleSideSpinRate;
                }
                else if (lc < rc) {
                    NPC.rotation -= AcropolisDirector.SingleSideSpinRate;
                }
                else {
                    float r = dir == 1 ? 0 : MathHelper.Pi;
                    NPC.rotation = CEUtils.RotateTowardsAngle(NPC.rotation, r, AcropolisDirector.FacingSnapRate, false);
                }
            }
            else {
                float r = dir == 1 ? 0 : MathHelper.Pi;
                NPC.rotation = CEUtils.RotateTowardsAngle(NPC.rotation, r, AcropolisDirector.FacingFallbackRate, false);
            }
        }
        #endregion

        #region 死亡演出
        public override bool CheckDead() {
            if (DeathCounter <= 0) {
                return true;
            }

            Defeated = true;
            NPC.dontTakeDamage = true;
            NPC.active = true;
            NPC.netUpdate = true;
            NPC.damage = 0;
            NPC.boss = true;
            NPC.life = 1;
            if (Main.dedServ) {
                NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, NPC.whoAmI);
            }

            return false;
        }

        //死亡过场:充能音升调、隔帧震屏与充能粒子,倒计时归零自爆
        private void RunDeathSequence() {
            NPC.netUpdate = true;
            if (NPC.netSpam >= 10) {
                NPC.netSpam = 9;
            }
            deathFrame++;
            int d = 1;
            if (CECal.IsDeathMode && deathFrame % 2 == 0) {
                d++;
            }
            if (Main.zenithWorld) {
                d = 1;
            }
            DeathCounter -= d;
            NPC.velocity *= 0;
            Jumping = false;
            Context.JumpAndShoot = -1;

            if (!Main.dedServ) {
                if (chargeSnd == null) {
                    chargeSnd = new LoopSound(CalamityEntropy.ofCharge);
                    chargeSnd.instance.Pitch = 0;
                    chargeSnd.instance.Volume = 0;
                    chargeSnd.play();
                    chargeSnd.timeleft = 2;
                }
                chargeSnd.setVolume_Dist(NPC.Center, 400, 1800, 1);
                chargeSnd.instance.Pitch = (1 - (DeathCounter / (float)AcropolisDirector.DeathCounterInit)) * AcropolisDirector.DeathPitchScale;
                chargeSnd.timeleft = 2;

                if (deathFrame % 2 == 0) {
                    ScreenShaker.AddShake(new ScreenShaker.ScreenShake(Vector2.Zero,
                        Utils.Remap(Main.LocalPlayer.Center.Distance(NPC.Center),
                            AcropolisDirector.DeathShakeFarDistance, AcropolisDirector.DeathShakeNearDistance, 0, AcropolisDirector.DeathShakeMaxPower)));
                    PRTLoader.NewParticle<PRT_ShockParticle>(NPC.Center, Vector2.Zero, Color.White, AcropolisDirector.DeathParticleScale * NPC.scale)
                        .Configure(1, true, PRTDrawModeEnum.NonPremultiplied, CEUtils.randomRot());
                }
            }

            if (DeathCounter < 0) {
                if (chargeSnd != null) {
                    chargeSnd.timeleft = 0;
                }
                if (!VaultUtils.isClient) {
                    NPC.dontTakeDamage = false;
                    NPC.StrikeInstantKill();
                    NPC.netUpdate = true;
                }
            }
            if (Main.netMode == NetmodeID.Server) {
                NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, NPC.whoAmI);
            }
        }
        #endregion

        #region 伤害与交互
        public override bool CanHitPlayer(Player target, ref int cooldownSlot) {
            return NPC.boss;
        }

        public override bool? CanBeHitByProjectile(Projectile projectile) {
            return Defeated ? false : null;
        }

        public override bool? CanBeHitByItem(Player player, Item item) {
            return Defeated ? false : null;
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo) {
            target.velocity = (target.Center - NPC.Center).SafeNormalize(Vector2.UnitX) * 8;
            target.AddBuff(ModContent.BuffType<MechanicalTrauma>(), 180);
        }

        public override void ModifyHitPlayer(Player target, ref Player.HurtModifiers modifiers) {
        }

        public override bool ModifyCollisionData(Rectangle victimHitbox, ref int immunityCooldownSlot, ref MultipliableFloat damageMultiplier, ref Rectangle npcHitbox) {
            return false;
        }

        /// <summary>生成敌对弹幕:伤害 <c>NPC.damage / 6.2</c>,击退 4,owner 传 -1。客户端不生成</summary>
        public void Shoot<T>(Vector2 pos, Vector2 velocity, float damageMult = 1, float ai0 = 0, float ai1 = 0, float ai2 = 0) where T : ModProjectile {
            if (Main.netMode != NetmodeID.MultiplayerClient) {
                int baseDamage = (int)(NPC.damage / AcropolisDirector.ProjDamageDivisor);
                Projectile.NewProjectile(NPC.GetSource_FromAI(), pos, velocity, ModContent.ProjectileType<T>(),
                    (int)(baseDamage * damageMult), AcropolisDirector.ProjKnockback, -1, ai0, ai1, ai2);
            }
        }
        #endregion

        #region 同步
        //定长同步块:计时、朝向、冷却/状态标量与鱼叉索引(SetBoss 本地保留,避免中途加入跳过切歌)
        public override void SendExtraAI(BinaryWriter writer) {
            EnsureContext();

            int stateId = (int)NPC.ai[3];
            int timer = 0;
            int counter = 0;
            if (stateMachine?.CurrentState is AcropolisStateBase state) {
                stateId = state.StateId;
                timer = state.Timer;
                counter = state.Counter;
            }
            CEBossNetMotion.WriteTiming(writer, stateId, timer, counter);

            writer.Write(NPC.rotation);
            writer.Write((sbyte)dir);

            writer.Write(Context.TeslaCD);
            writer.Write(Context.TeslaUpCD);
            writer.Write(Context.HarpoonCD);
            writer.Write(Context.HarpoonCharge);
            writer.Write(Context.JumpAndShoot);
            writer.Write(Context.PullTimer);
            writer.Write(Context.ShotCue);
            writer.Write(JumpCD);
            writer.Write(Jumping);
            writer.Write(JFlag);

            writer.Write(NPC.boss);
            writer.Write(Defeated);
            writer.Write(DeathCounter);

            writer.Write(_harpoon);
        }

        public override void ReceiveExtraAI(BinaryReader reader) {
            EnsureContext();

            int localStateId = -1;
            int localTimer = 0;
            if (stateMachine?.CurrentState is AcropolisStateBase state) {
                localStateId = state.StateId;
                localTimer = state.Timer;
            }
            netMotion.ReceiveTiming(reader, NPC, localStateId, localTimer);

            NPC.rotation = reader.ReadSingle();
            dir = reader.ReadSByte();

            Context.TeslaCD = reader.ReadSingle();
            Context.TeslaUpCD = reader.ReadSingle();
            Context.HarpoonCD = reader.ReadSingle();
            Context.HarpoonCharge = reader.ReadSingle();
            Context.JumpAndShoot = reader.ReadInt32();
            Context.PullTimer = reader.ReadInt32();
            Context.ShotCue = reader.ReadByte();
            JumpCD = reader.ReadInt32();
            Jumping = reader.ReadBoolean();
            JFlag = reader.ReadBoolean();

            NPC.boss = reader.ReadBoolean();
            Defeated = reader.ReadBoolean();
            DeathCounter = reader.ReadInt32();

            _harpoon = reader.ReadInt32();

            //中途加入:先对齐开火计数,免得补放一声不属于自己的炮响
            if (!shotCueReady) {
                shotCueReady = true;
                Context.LocalShotCue = Context.ShotCue;
            }
        }
        #endregion

        #region 掉落
        public override void OnKill() {
            NPC.SetEventFlagCleared(ref EDownedBosses.downedAcropolis, -1);
            int dmg = AcropolisDirector.DeathBlastDamage;
            if (Main.expertMode) {
                dmg *= 2;
            }
            if (Main.masterMode || CECal.IsDeathMode) {
                dmg *= 2;
            }
            dmg = (int)(dmg * NPC.scale);
            if (Main.netMode != NetmodeID.MultiplayerClient) {
                CEUtils.SpawnExplotionHostile(NPC.GetSource_FromAI(), NPC.Center, dmg, AcropolisDirector.DeathBlastRadius * NPC.scale, true);
            }
        }

        public override void BossLoot(ref int potionType) {
            potionType = ItemID.HealingPotion;
        }

        public override void ModifyNPCLoot(NPCLoot npcLoot) {
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<HellIndustrialComponents>(), 1, 48, 64));
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<AzafurePlating>(), 1, 18, 36));
            npcLoot.Add(new CommonDrop(ModContent.ItemType<MottledSpear>(), 5, 1, 1, 2));
            npcLoot.Add(ItemDropRule.ByCondition(new Conditions.IsMasterMode(), ModContent.ItemType<AcropolisRelic>()));
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<AcropolisTrophy>(), 10));
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<AzafurePhonograph>(), 8));
            npcLoot.Add(new DropPerPlayerOnThePlayer(ModContent.ItemType<LoreAcropolis>(), 1, 1, 1, new LoreFirstKill()));
        }

        //首杀每人掉落一份传记
        private class LoreFirstKill : IItemDropRuleCondition, IProvideItemConditionDescription
        {
            public bool CanDrop(DropAttemptInfo info) => !EDownedBosses.downedAcropolis;
            public bool CanShowItemDropInUI() => true;
            public string GetConditionDescription() => null;
        }
        #endregion
    }
}
