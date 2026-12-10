using CalamityEntropy.Common;
using CalamityEntropy.Content.Buffs;
using CalamityEntropy.Content.Items;
using CalamityEntropy.Content.Items.Potions;
using CalamityEntropy.Content.Items.SunMoonGods;
using CalamityEntropy.Content.Items.Weapons.BossLoot.Moonrise;
using CalamityEntropy.Content.Items.Weapons.BossLoot.StarryNight;
using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Fx;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.States;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Content.Projectiles.SunMoonGods.Sage;
using CalamityEntropy.Content.Skies;
using CalamityEntropy.Core.AI;
using InnoVault;
using InnoVault.PRT;
using InnoVault.StateMachines;
using System;
using System.IO;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage
{
    /// <summary>星月贤者 Boss(ai[3]=状态号,ai[2]=阶段,存在期间锁定午夜,仅服务端切态、发弹与瞬移)</summary>
    [AutoloadBossHead]
    public partial class StarmoonSage : ModNPC
    {
        private NpcStateMachine<SageStateContext> stateMachine;
        public SageStateContext Context { get; private set; }
        private readonly CEBossNetMotion netMotion = new();
        private Player targetPlayer;
        private int musicNormal;
        private int musicLate;
        private Vector2 lastSeenCenter; //上一帧位置,客户端瞬移补特效起点
        public PRT_ProminenceTrail DashTrail; //冲刺尾焰(仅本地)
        private bool laserAlive; //场上有符文激光时提升减伤

        #region 本地视觉字段
        public float Alpha = 1f;
        public float CrestGlow;
        public float WingSpread;
        public float BodyGlow;
        public float CastGlow;
        private float wingPhase; //翼扇动相位
        #endregion

        public SageStateIndex CurrentStateIndex => (SageStateIndex)(int)NPC.ai[3];
        public int Phase => Context?.Phase ?? Math.Max(1, (int)NPC.ai[2]);

        #region 定义
        public override void SetStaticDefaults() {
            Main.npcFrameCount[NPC.type] = 1;
            NPCID.Sets.MustAlwaysDraw[NPC.type] = true;
            NPCID.Sets.BossBestiaryPriority.Add(Type);
            NPCID.Sets.MPAllowedEnemies[Type] = true;
            //高速冲刺与瞬移关闭原版netOffset平滑
            NPCID.Sets.NoMultiplayerSmoothingByType[Type] = true;
            NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.Confused] = true;
            NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.Frostburn] = true;
            NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.Frostburn2] = true;
            NPCID.Sets.NPCBestiaryDrawOffset[Type] = new NPCID.Sets.NPCBestiaryDrawModifiers() {
                CustomTexturePath = "CalamityEntropy/Assets/BCL/StarmoonSage",
                Scale = 0.4f,
                PortraitScale = 0.5f,
                PortraitPositionXOverride = 0,
                PortraitPositionYOverride = 0
            };
        }

        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[]
            {
                BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Biomes.Sky,
                BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Times.NightTime,
                new FlavorTextBestiaryInfoElement("Mods.CalamityEntropy.StarmoonSageBestiary")
            });
        }

        public override void SetDefaults() {
            NPC.boss = true;
            NPC.aiStyle = -1;
            NPC.width = 110;
            NPC.height = 110;
            NPC.damage = SageDirector.BaseDamage;
            NPC.defense = SageDirector.BaseDefense;
            NPC.lifeMax = SageDirector.BaseLife;
            NPC.knockBackResist = 0f;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.netAlways = true;
            NPC.npcSlots = 15f;
            NPC.HitSound = CEUtils.GetSound("prophet_hurt", 1.15f, 1);
            NPC.DeathSound = null;
            NPC.value = Item.buyPrice(gold: 20);
            if (!Main.dedServ) {
                musicNormal = MusicLoader.GetMusicSlot(Mod, "Assets/Sounds/Music/SpectralForesight");
                musicLate = MusicLoader.GetMusicSlot(Mod, "Assets/Sounds/Music/Prophet2");
                Music = musicNormal;
            }
        }

        public override void OnSpawn(IEntitySource source) {
            EnsureContext();
            //召唤后挪至召唤者头顶
            if (source is EntitySource_BossSpawn bossSpawn && bossSpawn.Target is Player summoner) {
                NPC.target = summoner.whoAmI;
                NPC.Center = summoner.Center + new Vector2(0f, -SageDirector.EntranceSpawnHeight);
            }
            else {
                NPC.TargetClosest(false);
            }
            NPC.velocity = Vector2.Zero;
            NPC.rotation = MathHelper.PiOver2;
            NPC.ai[3] = (int)SageStateIndex.Entrance;
            NPC.ai[2] = 1;
            NPC.dontTakeDamage = true;
            NPC.damage = 0;
            NPC.netUpdate = true;
            lastSeenCenter = NPC.Center;
        }

        public override bool CheckActive() => false;

        /// <summary>淡出或隐身时隐藏地图头像</summary>
        public override void BossHeadSlot(ref int index) {
            if (Alpha < 0.3f) {
                index = -1;
            }
        }
        #endregion

        #region 承伤与判定
        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers) {
            modifiers.FinalDamage *= 1f - CurrentDamageReduction;
        }

        /// <summary>符文激光期间70%,虚空触手30%,其余18%(白影共享)</summary>
        public float CurrentDamageReduction {
            get {
                if (laserAlive) {
                    return SageDirector.DamageReductionLaser;
                }
                return CurrentStateIndex == SageStateIndex.VoidSpike ? SageDirector.DamageReductionSpike : SageDirector.DamageReduction;
            }
        }

        public override bool CanHitPlayer(Player target, ref int cooldownSlot) {
            cooldownSlot = ImmunityCooldownID.Bosses;
            return ContactDamageActive();
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo) {
            target.AddDebuffFixed(ModContent.BuffType<SoulDisorder>(), SageDirector.SoulDisorderFrames);
        }

        /// <summary>仅在状态声明窗口开启接触伤害</summary>
        public bool ContactDamageActive() {
            if (Context == null || Context.Dying || Context.Invulnerable || Alpha < 0.5f) {
                return false;
            }
            return Context.ContactWindow;
        }

        /// <summary>普通档基值转弹幕伤害(FTW 按接触倍率同步放大)</summary>
        public int ProjDamage(int normalBase) {
            float mult = 1f;
            if (Main.getGoodWorld && !Main.GameModeInfo.IsJourneyMode) {
                float m = Main.GameModeInfo.EnemyDamageMultiplier;
                mult = (m + 1f) / m;
            }
            return Math.Max(1, (int)Math.Round(normalBase * mult));
        }
        #endregion

        #region 掉落
        public override void BossLoot(ref int potionType) {
            potionType = ModContent.ItemType<VoidHealingPotion>();
        }

        public override void ModifyNPCLoot(NPCLoot npcLoot) {
            //按人掉落
            npcLoot.Add(new DropPerPlayerOnThePlayer(ModContent.ItemType<WraithSoulEssence>(), 1, 35, 45, null));
            npcLoot.Add(new DropPerPlayerOnThePlayer(ModContent.ItemType<PowerOfStarmoon>(), 1, 1, 1, null));

            npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<StarmoonSageBag>()));
            LeadingConditionRule normalOnly = new LeadingConditionRule(new Conditions.NotExpert());
            normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<Moonrise>(), 3, 1, 1, 2));
            normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<StarryNight>(), 3, 1, 1, 2));
            npcLoot.Add(normalOnly);
        }

        public override void OnKill() {
            NPC.SetEventFlagCleared(ref EDownedBosses.downedStarmoonSage, -1);
        }
        #endregion

        #region 死亡
        /// <summary>死亡过场未完时锁血(白影共享血量,留容差防击杀包误救活)</summary>
        public override bool CheckDead() {
            EnsureContext();
            if (Context.DeathFinished) {
                return true;
            }
            if (Context.Dying && stateMachine?.CurrentState is SageDeathState death
                && death.Counter >= SageDirector.DeathDuration - SageDirector.DeathKillTolerance) {
                return true;
            }
            if (!Context.Dying) {
                Context.Dying = true;
                if (!VaultUtils.isClient && stateMachine != null && stateMachine.CurrentState is not SageDeathState) {
                    stateMachine.ChangeState(new SageDeathState());
                }
                NPC.netUpdate = true;
            }
            NPC.life = 1;
            NPC.dontTakeDamage = true;
            NPC.damage = 0;
            NPC.active = true;
            return false;
        }
        #endregion

        #region 状态机装配
        private void EnsureContext() {
            Context ??= new SageStateContext();
            Context.Npc = NPC;
            Context.Owner = this;
        }

        private void InitializeStateMachine() {
            EnsureContext();
            if (NPC.ai[2] < 1f) {
                NPC.ai[2] = 1f;
            }
            stateMachine = new NpcStateMachine<SageStateContext>(Context);
            CEBossHost.HookStateSwapAdoption(netMotion, stateMachine);

            //中途加入客户端按ai[3]恢复状态
            IVaultState<SageStateContext> initial = null;
            if (VaultUtils.isClient) {
                initial = VaultStateRegistry<SageStateContext>.Create((int)NPC.ai[3]);
            }
            stateMachine.SetInitialState(initial ?? new SageEntranceState());
        }
        #endregion

        #region 主 AI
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

            LockMidnight();
            laserAlive = AnyLaser();
            FindTarget();
            Context.Target = targetPlayer;
            bool inDash = stateMachine.CurrentState is SageDashState or SageAltRuneChargeState;
            Context.TargetValid = NPC.HasValidTarget && targetPlayer != null && targetPlayer.active && !targetPlayer.dead
                && (inDash || NPC.Distance(targetPlayer.Center) <= SageDirector.MaxFindDistance);
            EvaluateGlobalTransitions();

            Context.BeginFrameDefaults();
            stateMachine.Update();
            ApplyDeclaredMovement();
            ApplyFacing();

            NPC.damage = ContactDamageActive() ? NPC.defDamage : 0;
            NPC.dontTakeDamage = Context.Dying || Context.Invulnerable;
            UpdateVisualState();

            if (client) {
                netMotion.EndFrame(NPC);
            }
            else {
                CEBossHost.Heartbeat(NPC);
            }
            lastSeenCenter = NPC.Center;
        }

        /// <summary>存活期间锁定午夜</summary>
        private static void LockMidnight() {
            Main.dayTime = false;
            Main.time = SageDirector.MidnightTime;
        }

        private static bool AnyLaser() {
            int type = ModContent.ProjectileType<SageFableEye>();
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.type == type) {
                    return true;
                }
            }
            return false;
        }

        private void FindTarget() {
            if (NPC.target < 0 || NPC.target >= Main.maxPlayers || !Main.player[NPC.target].active || Main.player[NPC.target].dead) {
                NPC.TargetClosest(false);
            }
            targetPlayer = Main.player[NPC.target];
        }

        /// <summary>仅服务端全局切态(死亡、脱战、转阶段,过场不打断)</summary>
        private void EvaluateGlobalTransitions() {
            if (VaultUtils.isClient || stateMachine?.CurrentState == null) {
                return;
            }
            IVaultState<SageStateContext> current = stateMachine.CurrentState;
            if (Context.Dying) {
                if (current is not SageDeathState) {
                    stateMachine.ChangeState(new SageDeathState());
                }
                return;
            }
            if (current is SageEntranceState or SagePhaseShiftState or SageDespawnState) {
                return;
            }
            if (!Context.TargetValid) {
                stateMachine.ChangeState(new SageDespawnState());
                return;
            }
            bool toPhase2 = Context.Phase == 1 && NPC.life <= NPC.lifeMax * SageDirector.Phase2LifeRatio;
            bool toPhase3 = Context.Phase == 2 && NPC.life <= NPC.lifeMax * SageDirector.Phase3LifeRatio;
            if (toPhase2 || toPhase3) {
                stateMachine.ChangeState(new SagePhaseShiftState());
            }
        }
        #endregion

        #region 运动落地
        /// <summary>按状态声明更新速度(默认指数刹停)</summary>
        private void ApplyDeclaredMovement() {
            switch (Context.Mode) {
                case SageMoveMode.HoverTo: {
                    Vector2 diff = Context.MoveTarget - NPC.Center;
                    float dist = diff.Length();
                    Vector2 desired = Vector2.Zero;
                    if (dist > 1f) {
                        desired = diff / dist * Math.Min(Context.MoveSpeed, dist / Context.SlowRadius * Context.MoveSpeed);
                    }
                    NPC.velocity = Vector2.Lerp(NPC.velocity, desired, Context.Accel);
                    break;
                }
                case SageMoveMode.Direct:
                    break;
                default:
                    NPC.velocity *= 0.9f;
                    if (NPC.velocity.LengthSquared() < 0.01f) {
                        NPC.velocity = Vector2.Zero;
                    }
                    break;
            }
        }

        private void ApplyFacing() {
            float desired = NPC.rotation;
            switch (Context.Face) {
                case SageFaceMode.Target:
                    if (Context.TargetValid) {
                        desired = (targetPlayer.Center - NPC.Center).ToRotation();
                    }
                    break;
                case SageFaceMode.Velocity:
                    if (NPC.velocity.LengthSquared() > 4f) {
                        desired = NPC.velocity.ToRotation();
                    }
                    break;
                case SageFaceMode.Angle:
                    desired = Context.FaceAngle;
                    break;
            }
            NPC.rotation = NPC.rotation.AngleLerp(desired, SageDirector.TurnRate);
        }
        #endregion

        #region 瞬移
        /// <summary>仅服务端瞬移(清速度、播两端星爆、重建骨架并同步流水号)</summary>
        public void TeleportTo(Vector2 pos) {
            NPC.velocity = Vector2.Zero;
            TeleportCue(NPC.Center);
            NPC.Center = pos;
            TeleportCue(pos);
            SnapRig();
            //重置预测避免纠偏误判
            netMotion.ForgetPrediction();
            lastSeenCenter = pos;
            Context.TeleportSeq++;
            Context.TeleportPos = pos;
            NPC.netUpdate = true;
        }

        /// <summary>客户端收到瞬移后补两端星爆、重建骨架并重置预测</summary>
        private void ReplayTeleport(Vector2 pos) {
            TeleportCue(lastSeenCenter);
            TeleportCue(pos);
            SnapRig();
            netMotion.ForgetPrediction();
            lastSeenCenter = pos;
        }

        private static void TeleportCue(Vector2 at) {
            SageVfx.Burst(at, SageDirector.TeleportBurst);
            SageVfx.Stardust(at, 10, 2f, 6f);
        }
        #endregion

        #region 视觉推导
        private void UpdateVisualState() {
            Alpha = float.IsNaN(Context.AlphaDeclared) ? MathHelper.Lerp(Alpha, 1f, 0.2f) : Context.AlphaDeclared;
            CrestGlow = MathHelper.Lerp(CrestGlow, Context.CrestGlow, 0.12f);
            WingSpread = MathHelper.Lerp(WingSpread, Context.WingSpread, 0.14f);
            BodyGlow = MathHelper.Lerp(BodyGlow, Context.BodyGlow, 0.2f);
            CastGlow = MathHelper.Lerp(CastGlow, Context.CastGlow, 0.25f);
            wingPhase += 0.08f + NPC.velocity.Length() * 0.004f;

            if (Main.dedServ) {
                return;
            }
            UpdateRig();
            if (DashTrail != null && DashTrail.Lifetime > 0) {
                Vector2 dir = NPC.velocity.SafeNormalize(NPC.rotation.ToRotationVector2());
                DashTrail.AddPoint(NPC.Center + dir * (NPC.velocity.Length() + ProphetDirector.TrailPointForward));
            }
            Music = Context.Phase >= 2 ? musicLate : musicNormal;
            GodSkyDrive.Moon.Report(Context.SkyIntensity, Context.Phase, NPC.Center);
            SageDarkFx.Report(Context.Darkness);
            Lighting.AddLight(NPC.Center, 0.55f * Alpha, 0.7f * Alpha, 1.3f * Alpha);

            //翼尖星尘(二阶段更密)
            if (Alpha > 0.5f && Main.rand.NextBool(Context.Phase >= 2 ? 2 : 4)) {
                Vector2 pos = NPC.Center + Main.rand.NextVector2Circular(150f, 150f);
                Dust d = Dust.NewDustPerfect(pos, Main.rand.NextBool(3) ? DustID.PurpleTorch : DustID.MagicMirror,
                    NPC.velocity * 0.2f + Main.rand.NextVector2Circular(0.6f, 0.6f), 100, default, Main.rand.NextFloat(0.8f, 1.3f));
                d.noGravity = true;
            }
        }

        /// <summary>创建或续命冲刺尾焰(每帧续13帧)</summary>
        public void KeepDashTrail() {
            if (Main.dedServ) {
                return;
            }
            if (DashTrail == null || DashTrail.Lifetime < 1) {
                DashTrail = PRTLoader.NewParticle<PRT_ProminenceTrail>(NPC.Center, Vector2.Zero, Color.White, ProphetDirector.TrailSpawnScale);
                DashTrail.color1 = SageVfx.RuneBlue;
                DashTrail.color2 = SageVfx.RuneCore;
                DashTrail.maxLength = ProphetDirector.TrailMaxLength;
                DashTrail.Configure(1, true, PRTDrawModeEnum.AlphaBlend, 0, -1);
            }
            DashTrail.Lifetime = ProphetDirector.TrailKeepAlive;
        }
        #endregion

        #region 同步
        /// <summary>定长同步包</summary>
        public override void SendExtraAI(BinaryWriter writer) {
            EnsureContext();
            int stateId = (int)NPC.ai[3];
            int timer = 0;
            int counter = 0;
            if (stateMachine?.CurrentState is SageStateBase state) {
                stateId = state.StateId;
                timer = state.Timer;
                counter = state.Counter;
            }
            CEBossNetMotion.WriteTiming(writer, stateId, timer, counter);

            writer.Write(Context.AttackIndex);
            writer.Write(Context.LockedAngle);
            writer.Write(Context.TeleportSeq);
            writer.WriteVector2(Context.TeleportPos);
            writer.WriteVector2(Context.OrbitCenter);
            writer.Write(Context.Dying);
            writer.Write(Context.DeathFinished);
        }

        public override void ReceiveExtraAI(BinaryReader reader) {
            EnsureContext();
            int localStateId = -1;
            int localTimer = 0;
            if (stateMachine?.CurrentState is SageStateBase state) {
                localStateId = state.StateId;
                localTimer = state.Timer;
            }
            netMotion.ReceiveTiming(reader, NPC, localStateId, localTimer);

            Context.AttackIndex = reader.ReadInt32();
            Context.LockedAngle = reader.ReadSingle();
            int seq = reader.ReadInt32();
            Vector2 pos = reader.ReadVector2();
            Context.OrbitCenter = reader.ReadVector2();
            Context.Dying = reader.ReadBoolean();
            Context.DeathFinished = reader.ReadBoolean();
            if (seq != Context.TeleportSeq) {
                Context.TeleportSeq = seq;
                Context.TeleportPos = pos;
                if (VaultUtils.isClient) {
                    ReplayTeleport(pos);
                }
            }
            NPC.netOffset = Vector2.Zero;
        }
        #endregion
    }
}
