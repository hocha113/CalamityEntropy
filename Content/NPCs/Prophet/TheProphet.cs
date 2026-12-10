using CalamityEntropy.Common;
using CalamityEntropy.Content.Buffs;
using CalamityEntropy.Content.Items;
using CalamityEntropy.Content.Items.Accessories;
using CalamityEntropy.Content.Items.Accessories.SoulCards;
using CalamityEntropy.Content.Items.Books.BookMarks;
using CalamityEntropy.Content.Items.Lores;
using CalamityEntropy.Content.Items.Weapons;
using CalamityEntropy.Content.Items.Weapons.Whips;
using CalamityEntropy.Content.NPCs.Prophet.Core;
using CalamityEntropy.Content.NPCs.Prophet.States;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Content.Particles.CalamityPorts;
using CalamityEntropy.Core.AI;
using CalamityEntropy.Core.CalamityRef;
using InnoVault;
using InnoVault.PRT;
using InnoVault.StateMachines;
using System.IO;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.Prophet
{
    /// <summary>先知 Boss(ai[3]=状态号,ai[2]=阶段,ai[1]=冲刺窗,天顶世界委派给 OlderCruiserAIGNPC)</summary>
    [AutoloadBossHead]
    public partial class TheProphet : ModNPC
    {
        #region 字段
        private NpcStateMachine<ProphetStateContext> stateMachine;
        public ProphetStateContext Context { get; private set; }
        private readonly CEBossNetMotion netMotion = new(); //联机纠偏与计时同步
        private Player targetPlayer;
        private Vector2 lastSeenCenter; //上一帧位置,客户端瞬移补特效起点

        public float rl = 0; //绘制朝向(由NPC.rotation平滑插值)
        public float finRotCounter = 0; //鳍摆动相位
        public bool music2 = false; //二阶段切曲标记(仅本地)
        public PRT_ProminenceTrail trail = null; //冲刺尾焰(1号招创建)

        public OlderCruiserAIGNPC zenithAI = new OlderCruiserAIGNPC(); //天顶世界AI

        public ProphetStateIndex CurrentStateIndex => (ProphetStateIndex)(int)NPC.ai[3];
        public int AIStyle => (int)NPC.ai[3];
        /// <summary>当前阶段(ai[2],天顶世界恒为1)</summary>
        public int phase => Context?.Phase ?? 1;
        /// <summary>出生演出倒计时(帧)</summary>
        public int spawnAnm {
            get => Context?.SpawnAnim ?? ProphetDirector.SpawnAnimFrames;
            set {
                if (Context != null) {
                    Context.SpawnAnim = value;
                }
            }
        }

        public float DamageReduction = ProphetDirector.BaseDamageReduction; //当前减伤(AI每帧重算)
        #endregion

        #region 定义
        public override void SetStaticDefaults() {
            Main.npcFrameCount[NPC.type] = 1;
            NPCID.Sets.MustAlwaysDraw[NPC.type] = true;
            NPCID.Sets.BossBestiaryPriority.Add(Type);
            NPCID.Sets.NPCBestiaryDrawModifiers value = new NPCID.Sets.NPCBestiaryDrawModifiers() {
                Scale = 0.48f,
                PortraitScale = 0.56f,
                CustomTexturePath = "CalamityEntropy/Assets/BCL/Prophet",
                PortraitPositionXOverride = 0,
                PortraitPositionYOverride = -66
            };
            NPCID.Sets.NPCBestiaryDrawOffset[Type] = value;
            NPCID.Sets.MPAllowedEnemies[Type] = true;
            //高速冲刺与瞬移关掉原版netOffset平滑,由netMotion接管
            NPCID.Sets.NoMultiplayerSmoothingByType[Type] = true;
        }

        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[]
            {
                BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Biomes.TheDungeon,
                new FlavorTextBestiaryInfoElement("Mods.CalamityEntropy.ProphetBestiary")
            });
        }

        public override void SetDefaults() {
            NPC.boss = true;
            //状态机占ai[3]
            NPC.aiStyle = -1;
            NPC.width = 80;
            NPC.height = 80;
            //伤害78/156/234,血量56000/112000/168000
            NPC.damage = 78;
            DamageReduction = ProphetDirector.BaseDamageReduction;
            NPC.lifeMax = 56000;
            NPC.defense = ProphetDirector.Defense;
            var snd = CEUtils.GetSound("prophet_hurt", maxIns: 1);
            var snd2 = CEUtils.GetSound("prophet_death");
            NPC.HitSound = snd;
            NPC.DeathSound = snd2;
            NPC.value = 2000f;
            NPC.knockBackResist = 0f;
            NPC.noTileCollide = true;
            NPC.noGravity = true;
            NPC.Entropy().VoidTouchDR = 0.25f;
            NPC.dontCountMe = true;
            if (!Main.dedServ) {
                Music = MusicLoader.GetMusicSlot(Mod, "Assets/Sounds/Music/SpectralForesight");
            }
        }

        public override bool CheckActive() {
            return false;
        }

        public override bool CanHitPlayer(Player target, ref int cooldownSlot) {
            if (Main.zenithWorld) {
                return zenithAI.aitype != 3f;
            }
            //仅两支冲锋招带接触伤害
            return CurrentStateIndex == ProphetStateIndex.Dash || CurrentStateIndex == ProphetStateIndex.AltRuneCharge;
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo) {
            target.AddDebuffFixed(ModContent.BuffType<SoulDisorder>(), ProphetDirector.SoulDisorderFrames);
        }

        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers) {
            modifiers.FinalDamage *= 1f - DamageReduction;
            if (CurrentStateIndex == ProphetStateIndex.GrandLaser) {
                modifiers.FinalDamage *= 0.5f;
            }
        }

        public override void DrawBehind(int index) {
            Main.instance.DrawCacheNPCsOverPlayers.Add(index);
        }
        #endregion

        #region 状态机装配
        private void EnsureContext() {
            Context ??= new ProphetStateContext {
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
            stateMachine = new NpcStateMachine<ProphetStateContext>(Context);
            CEBossHost.HookStateSwapAdoption(netMotion, stateMachine);

            //中途加入客户端按ai[3]重建当前状态
            IVaultState<ProphetStateContext> initial = null;
            if (VaultUtils.isClient) {
                initial = VaultStateRegistry<ProphetStateContext>.Create((int)NPC.ai[3]);
            }
            stateMachine.SetInitialState(initial ?? new ProphetRuneVolleyState());
        }
        #endregion

        public override void AI() {
            rl = CEUtils.RotateTowardsAngle(rl, NPC.rotation, ProphetDirector.DrawRotateRate, false);
            UpdateFins();
            if (!Main.dedServ) {
                if (phase == 2 && !music2) {
                    music2 = true;
                    Music = MusicLoader.GetMusicSlot(Mod, "Assets/Sounds/Music/Prophet2");
                }
            }

            //天顶世界交给旧巡洋舰AI,仅更新骨架
            if (Main.zenithWorld) {
                zenithAI.PreAI(NPC);
                UpdateRig();
                return;
            }

            EnsureContext();
            if (stateMachine == null) {
                InitializeStateMachine();
            }

            bool client = VaultUtils.isClient;
            if (client) {
                netMotion.BeginFrame(NPC);
                CEBossHost.AdoptTimingAtFrameStart(netMotion, stateMachine);
            }

            if (Context.DrRamp > 0) {
                Context.DrRamp -= ProphetDirector.DrRampDecayPerFrame;
            }
            DamageReduction = ProphetDirector.DamageReductionFor(CurrentStateIndex, Context.DrRamp);

            if (Context.SpawnAnim > 0) {
                NPC.dontTakeDamage = true;
                NPC.rotation = ProphetDirector.SpawnAnimRotation;
            }
            //<=0防止客户端收包跳帧跨过0导致免伤不解除
            if (Context.SpawnAnim <= 0) {
                NPC.dontTakeDamage = false;
            }
            Context.SpawnAnim--;

            if (!NPC.HasValidTarget) {
                NPC.TargetClosest();
            }

            if (Context.SpawnAnim <= 0) {
                if (!NPC.HasValidTarget) {
                    //脱战上浮离场,仅服务端销毁
                    Context.Target = null;
                    Context.TargetValid = false;
                    NPC.localAI[0]++;
                    NPC.velocity.Y -= ProphetDirector.NoTargetRiseAccel;
                    NPC.velocity *= ProphetDirector.NoTargetDrag;
                    NPC.rotation = NPC.velocity.ToRotation();
                    if (NPC.localAI[0] > ProphetDirector.NoTargetDespawnFrames && !client) {
                        NPC.active = false;
                        NPC.netUpdate = true;
                    }
                }
                else {
                    NPC.localAI[0] = 0;
                    targetPlayer = NPC.target.ToPlayer();
                    RunAttackFrame(targetPlayer);
                }
            }

            //更新骨架(出生期spawnAnm<60起需绘制)
            UpdateRig();
            lastSeenCenter = NPC.Center;
            if (client) {
                netMotion.EndFrame(NPC);
            }
            else {
                CEBossHost.Heartbeat(NPC);
            }
        }

        /// <summary>更新阶段与难度,倒计时归零选招并同帧执行</summary>
        private void RunAttackFrame(Player target) {
            if (NPC.life < NPC.lifeMax / ProphetDirector.Phase2LifeDivisor && Context.Phase < 2) {
                Context.Phase = 2;
                if (!VaultUtils.isClient) {
                    NPC.netUpdate = true;
                }
            }

            Context.Target = target;
            Context.TargetValid = true;
            Context.Difficult = ProphetDirector.Difficult(NPC);

            //仅服务端选招
            if (Context.Countdown <= 0 && !VaultUtils.isClient) {
                IVaultState<ProphetStateContext> next = ProphetRotation.Pick(Context);
                if (next != null) {
                    stateMachine.ChangeState(next);
                }
            }

            Context.BeginFrameDefaults();
            stateMachine.Update();

            trail?.AddPoint(NPC.Center + NPC.rotation.ToRotationVector2()
                * (NPC.velocity.Length() + ProphetDirector.TrailPointForward));
            Context.Countdown--;
            //每帧清netSpam以保证高频瞬移即时同步
            if (Main.netMode == NetmodeID.Server) {
                NPC.netSpam = 0;
            }
        }

        #region 表现:鳍相位
        public void UpdateFins() {
            finRotCounter += NPC.velocity.Length() * ProphetDirector.FinPhaseSpeedFactor + ProphetDirector.FinPhaseBase;
            if (finRotCounter > 1) {
                finRotCounter--;
            }
            NPC.localAI[1]++;
        }
        #endregion

        #region 瞬移
        /// <summary>仅服务端调用,清速度、播两端火花并重建尾巴骨架</summary>
        public void TeleportTo(Vector2 pos) {
            NPC.velocity *= 0;
            Color impactColor = Main.rand.NextBool(3) ? Color.SkyBlue : Color.White;

            TeleportSparkles(NPC.Center, impactColor);
            NPC.Center = pos;
            TeleportSparkles(NPC.Center, impactColor);

            SnapRig();
            //重置预测避免纠偏误判
            netMotion.ForgetPrediction();
            lastSeenCenter = NPC.Center;
        }

        /// <summary>客户端收到瞬移后补两端火花、重建尾巴并重置预测</summary>
        private void ReplayTeleport(Vector2 pos) {
            Color impactColor = Main.rand.NextBool(3) ? Color.SkyBlue : Color.White;
            TeleportSparkles(lastSeenCenter, impactColor);
            TeleportSparkles(pos, impactColor);
            SnapRig();
            netMotion.ForgetPrediction();
            lastSeenCenter = pos;
        }

        private static void TeleportSparkles(Vector2 at, Color impactColor) {
            float impactParticleScale = ProphetDirector.TeleportSparkleScale;
            PRTLoader.NewParticle<PRT_SparkleCal>(at, Vector2.Zero, Color.White, impactParticleScale * 1.2f)
                .Configure(Color.SkyBlue, 12, 0, 4.5f);
            PRTLoader.NewParticle<PRT_SparkleCal>(at, Vector2.Zero, impactColor, impactParticleScale)
                .Configure(Color.SkyBlue, 10, 0, 3f);
        }
        #endregion

        #region 同步
        /// <summary>定长同步包(天顶分支两端一致)</summary>
        public override void SendExtraAI(BinaryWriter writer) {
            EnsureContext();
            int stateId = (int)NPC.ai[3];
            int timer = 0;
            int counter = 0;
            if (stateMachine?.CurrentState is ProphetStateBase state) {
                stateId = state.StateId;
                timer = state.Timer;
                counter = state.Counter;
            }
            CEBossNetMotion.WriteTiming(writer, stateId, timer, counter);

            //SyncNPC不含rotation,需显式同步
            writer.Write(NPC.rotation);

            writer.Write(Context.Countdown);
            writer.Write(Context.SpawnAnim);
            writer.Write(Context.DrRamp);
            writer.Write(Context.AttackIndex);

            writer.Write(Context.TeleportSeq);
            writer.WriteVector2(Context.TeleportPos);

            if (Main.zenithWorld) {
                zenithAI.SendExtraAI(NPC, writer);
            }
        }

        /// <summary>客户端解包并按计时差纠偏</summary>
        public override void ReceiveExtraAI(BinaryReader reader) {
            EnsureContext();
            int localStateId = -1;
            int localTimer = 0;
            if (stateMachine?.CurrentState is ProphetStateBase state) {
                localStateId = state.StateId;
                localTimer = state.Timer;
            }
            netMotion.ReceiveTiming(reader, NPC, localStateId, localTimer);

            //天顶世界自行算朝向,读取但忽略
            float syncedRotation = reader.ReadSingle();
            if (!Main.zenithWorld) {
                NPC.rotation = syncedRotation;
            }

            //带±2容差同步倒计时避免跳过关键帧
            Context.Countdown = CEBossNetMotion.AdoptTimer(Context.Countdown, reader.ReadInt32());
            Context.SpawnAnim = CEBossNetMotion.AdoptTimer(Context.SpawnAnim, reader.ReadInt32());
            Context.DrRamp = reader.ReadSingle();
            Context.AttackIndex = reader.ReadInt32();

            int seq = reader.ReadInt32();
            Vector2 pos = reader.ReadVector2();
            if (seq != Context.TeleportSeq) {
                Context.TeleportSeq = seq;
                Context.TeleportPos = pos;
                if (VaultUtils.isClient) {
                    ReplayTeleport(pos);
                }
            }

            if (Main.zenithWorld) {
                zenithAI.ReceiveExtraAI(NPC, reader);
            }

            //清netOffset避免原版平滑拉扯
            NPC.netOffset = Vector2.Zero;
        }
        #endregion

        #region 掉落
        public override void BossLoot(ref int potionType) {
            potionType = ItemID.SuperHealingPotion;
        }

        public override void ModifyNPCLoot(NPCLoot npcLoot) {
            npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<ProphetBag>()));

            //按人掉落5-15瓶超级治疗药水(图鉴隐藏)
            npcLoot.Add(new DropPerPlayerOnThePlayer(ItemID.SuperHealingPotion, 1, 5, 15, new HiddenDropCondition()));

            LeadingConditionRule normalOnly = new LeadingConditionRule(new Conditions.NotExpert());
            {
                normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<RuneSong>(), 5, 1, 1, 4));
                normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<UrnOfSouls>(), 5, 1, 1, 4));
                normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<SpiritBanner>(), 5, 1, 1, 4));
                normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<RuneMachineGun>(), 5, 1, 1, 4));
                normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<ProphecyFlyingKnife>(), 5, 1, 1, 4));
                normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<ForeseeOrb>(), 5, 1, 1, 4));
                normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<RuneWing>(), 5, 1, 1, 4));
                normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<ForeseeWhip>(), 5, 1, 1, 3));
                normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<BookMarkForesee>(), 5, 1, 1, 2));
                normalOnly.OnSuccess(ItemDropRule.Common(ModContent.ItemType<CursedThread>(), 1));
            }
            npcLoot.Add(normalOnly);
            //大师模式遗物
            npcLoot.Add(ItemDropRule.ByCondition(new Conditions.IsMasterMode(), ModContent.ItemType<ProphetRelic>()));

            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<ProphetTrophy>(), 10));

            //首杀按人掉落传说
            npcLoot.Add(new DropPerPlayerOnThePlayer(ModContent.ItemType<ProphetLore>(), 1, 1, 1, new LoreFirstKill()));
        }

        //恒真但隐藏图鉴条目
        private class HiddenDropCondition : IItemDropRuleCondition, IProvideItemConditionDescription
        {
            public bool CanDrop(DropAttemptInfo info) => true;
            public bool CanShowItemDropInUI() => false;
            public string GetConditionDescription() => null;
        }

        //首杀条件(未击败时每名玩家各掉一份)
        private class LoreFirstKill : IItemDropRuleCondition, IProvideItemConditionDescription
        {
            public bool CanDrop(DropAttemptInfo info) => !EDownedBosses.downedProphet;
            public bool CanShowItemDropInUI() => true;
            public string GetConditionDescription() => null;
        }

        public override void OnKill() {
            NPC.SetEventFlagCleared(ref EDownedBosses.downedProphet, -1);
        }
        #endregion
    }
}
