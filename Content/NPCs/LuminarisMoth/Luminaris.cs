using CalamityEntropy.Common;
using CalamityEntropy.Content.Items;
using CalamityEntropy.Content.Items.Accessories;
using CalamityEntropy.Content.Items.Books.BookMarks;
using CalamityEntropy.Content.Items.Lores;
using CalamityEntropy.Content.Items.Weapons;
using CalamityEntropy.Content.NPCs.LuminarisMoth.Core;
using CalamityEntropy.Content.NPCs.LuminarisMoth.States;
using CalamityEntropy.Core.AI;
using CalamityEntropy.Core.CalamityRef;
using CalamityEntropy.Utilities;
using InnoVault;
using InnoVault.StateMachines;
using System.IO;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.LuminarisMoth
{
    /// <summary>
    /// 月华之蛾主控,夜间 Boss;状态号写入 ai[3],阶段写入 ai[2]
    /// 服务端选招、掷骰与生成弹幕,出招倒计时/朝向/锚点/标量经 SendExtraAI 同步
    /// </summary>
    [AutoloadBossHead]
    public partial class Luminaris : ModNPC
    {
        #region 字段
        private NpcStateMachine<LuminarisStateContext> stateMachine;
        public LuminarisStateContext Context { get; private set; }
        private readonly CEBossNetMotion netMotion = new();
        private Player targetPlayer;

        public int frameCounter = 0;
        public int SD = LuminarisDirector.SpawnFreezeFrames;  //生成冻结倒数
        public bool SpawnFlag = true;
        public int deactiveCount = LuminarisDirector.DeactiveFramesInitial;
        #endregion

        #region 定义
        public override void SetStaticDefaults() {
            Main.npcFrameCount[NPC.type] = 8;
            NPCID.Sets.MustAlwaysDraw[NPC.type] = true;
            NPCID.Sets.BossBestiaryPriority.Add(Type);
            NPCID.Sets.NPCBestiaryDrawModifiers value = new NPCID.Sets.NPCBestiaryDrawModifiers() {
                Scale = 0.48f,
                PortraitScale = 0.56f,
                CustomTexturePath = "CalamityEntropy/Assets/BCL/LuminarisBossCheckList",
                PortraitPositionXOverride = 0,
                PortraitPositionYOverride = -4
            };
            NPCID.Sets.NPCBestiaryDrawOffset[Type] = value;
            NPCID.Sets.MPAllowedEnemies[Type] = true;
            //高速冲刺与直接写 Center 禁用原版联机平滑,交由 CEBossNetMotion 纠偏
            NPCID.Sets.NoMultiplayerSmoothingByType[Type] = true;
        }

        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[]
            {
                BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Times.NightTime,
                new FlavorTextBestiaryInfoElement("Mods.CalamityEntropy.LuminarisBestiary")
            });
        }

        public override void SetDefaults() {
            NPC.boss = true;
            NPC.aiStyle = -1;
            NPC.width = 96;
            NPC.height = 96;
            NPC.damage = 63;
            NPC.defense = 10;
            NPC.lifeMax = 25800;
            NPC.HitSound = SoundID.NPCHit32;
            NPC.DeathSound = SoundID.NPCDeath22;
            NPC.value = 1600f;
            NPC.knockBackResist = 0f;
            NPC.noTileCollide = true;
            NPC.noGravity = true;
            NPC.dontCountMe = true;
            NPC.timeLeft *= 4;
            if (!Main.dedServ) {
                Music = MusicLoader.GetMusicSlot(Mod, "Assets/Sounds/Music/LuminarisBoss");
            }
            if (Main.zenithWorld) {
                NPC.scale *= 0.5f;
            }
        }

        public float DamageReduction = 0.1f;
        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers) {
            modifiers.FinalDamage *= 1f - DamageReduction;
        }
        #endregion

        #region 状态机装配
        private void EnsureContext() {
            Context ??= new LuminarisStateContext {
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
            stateMachine = new NpcStateMachine<LuminarisStateContext>(Context);
            CEBossHost.HookStateSwapAdoption(netMotion, stateMachine);

            IVaultState<LuminarisStateContext> initial = null;
            if (VaultUtils.isClient) {
                initial = VaultStateRegistry<LuminarisStateContext>.Create((int)NPC.ai[3]);
            }
            stateMachine.SetInitialState(initial ?? new LuminarisRoundShootingState());
        }

        /// <summary>设置生成时的出招倒计时(自减前语义,内部减 1 写入)</summary>
        public void SetSpawnCountdown(int value) {
            EnsureContext();
            Context.Countdown = value - 1;
        }
        #endregion

        #region 生成与从属
        //天顶世界由本体在服务端生成 5 只分身并错开初始倒计时
        private void SpawnZenithSwarm() {
            if (!SpawnFlag) {
                return;
            }
            if (Main.zenithWorld && Main.netMode != NetmodeID.MultiplayerClient) {
                if (NPC.realLife < 0) {
                    for (int i = 0; i < LuminarisDirector.ZenithCloneCount; i++) {
                        int n = NPC.NewNPC(NPC.GetSource_FromAI(),
                            (int)NPC.Center.X + Main.rand.Next(-LuminarisDirector.ZenithCloneSpreadX, LuminarisDirector.ZenithCloneSpreadX),
                            (int)NPC.Center.Y - LuminarisDirector.ZenithCloneOffsetY, NPC.type);
                        n.ToNPC().realLife = NPC.whoAmI;
                        n.ToNPC().netUpdate = true;
                        if (n.ToNPC().ModNPC is Luminaris clone) {
                            clone.SetSpawnCountdown(Main.rand.Next(LuminarisDirector.ZenithCloneCountdownMin, LuminarisDirector.ZenithCloneCountdownMax));
                        }
                    }
                    SetSpawnCountdown(Main.rand.Next(LuminarisDirector.ZenithCloneCountdownMin, LuminarisDirector.ZenithCloneCountdownMax));
                }
            }
        }

        //双端镜像本体血量与存活,保持客户端分身血条同步
        private void FollowRealLife() {
            if (NPC.realLife >= 0) {
                if (!NPC.realLife.ToNPC().active) {
                    NPC.active = false;
                }
                else {
                    NPC.life = NPC.realLife.ToNPC().life;
                    NPC.boss = false;
                }
            }
        }

        public override bool CheckDead() {
            if (NPC.realLife >= 0 && NPC.realLife.ToNPC().active) {
                NPC.life = NPC.realLife.ToNPC().life;
                return false;
            }
            return true;
        }
        #endregion

        public override void AI() {
            EnsureContext();
            if (stateMachine == null) {
                InitializeStateMachine();
            }

            SpawnZenithSwarm();
            FollowRealLife();
            SpawnFlag = false;
            if (SD-- > 0) {
                return;
            }

            bool client = VaultUtils.isClient;
            if (client) {
                netMotion.BeginFrame(NPC);
                CEBossHost.AdoptTimingAtFrameStart(netMotion, stateMachine);
            }

            if (Context.MegaTrail > 0) {
                Context.MegaTrail -= LuminarisDirector.MegaTrailDecay;
            }
            if (Context.OldPos == Vector2.Zero) {
                Context.OldPos = NPC.Center;
            }
            frameCounter++;
            if (Context.AfterImageTime > 0) {
                Context.AfterImageTime--;
            }
            //整数除法 lifeMax / 2 转二阶段,单向不回退
            if (NPC.life <= NPC.lifeMax / LuminarisDirector.Phase2LifeDivisor && Context.Phase != 2) {
                Context.Phase = 2;
                if (!client) {
                    NPC.netUpdate = true;
                }
            }

            FindTarget();
            UpdateContextFacts();

            Context.BeginFrameDefaults();
            //脱战期间仍调用 Update 以收状态同步包;状态体受 RequiresTarget 门控暂停倒计时
            stateMachine.Update();
            if (Context.TargetValid) {
                deactiveCount = LuminarisDirector.DeactiveFrames;
            }
            else {
                //脱战期归零基类计时以防误触超时
                if (stateMachine.CurrentState is CEBossStateBase<LuminarisStateContext> timed) {
                    timed.ResetTiming();
                }
                UpdateDisengageMotion();
                deactiveCount--;
                if (deactiveCount <= 0 && !client) {
                    NPC.active = false;
                    NPC.netUpdate = true;
                }
            }

            UpdateBodyRig();
            Context.OldPos = NPC.Center;
            PushTrail();

            if (client) {
                netMotion.EndFrame(NPC);
            }
            else {
                CEBossHost.Heartbeat(NPC);
            }
        }

        private void FindTarget() {
            if (!NPC.HasValidTarget) {
                NPC.TargetClosest();
            }
            targetPlayer = NPC.HasValidTarget ? Main.player[NPC.target] : null;
        }

        private void UpdateContextFacts() {
            Context.Npc = NPC;
            Context.Owner = this;
            Context.Target = targetPlayer;
            Context.TargetValid = NPC.HasValidTarget;
            Context.Enrange = LuminarisDirector.Enrange();
        }

        private void UpdateDisengageMotion() {
            NPC.velocity *= LuminarisDirector.DisengageDrag;
            NPC.velocity.Y -= LuminarisDirector.DisengageRise;
            NPC.rotation = 0;
        }

        #region 尾迹
        private void PushTrail() {
            Context.Trail.Add(NPC.Center);
            int odMax = LuminarisDirector.TrailBaseLength + (int)Context.MegaTrail * LuminarisDirector.TrailPerMegaTrail;
            for (int i = 0; i < LuminarisDirector.TrailTrimPerFrame; i++) {
                if (Context.Trail.Count > odMax) {
                    Context.Trail.RemoveAt(0);
                }
            }
        }
        #endregion

        //RoundShooting 全程及 SmashDown 非砸落段关闭接触伤害
        public override bool CanHitPlayer(Player target, ref int cooldownSlot) {
            LuminarisStateIndex state = CurrentStateIndex;
            if (state == LuminarisStateIndex.RoundShooting) {
                return false;
            }
            if (state == LuminarisStateIndex.SmashDown && (Context?.MegaTrail ?? 0f) <= 0) {
                return false;
            }
            return true;
        }

        private LuminarisStateIndex CurrentStateIndex
            => stateMachine?.CurrentState is LuminarisStateBase state ? state.StateIndex : (LuminarisStateIndex)(int)NPC.ai[3];

        #region 同步
        //定长 52 字节同步:计时、rotation(Dashing 依赖)、Countdown、AttackIndex、锚点与标量
        public override void SendExtraAI(BinaryWriter writer) {
            EnsureContext();
            int stateId = (int)NPC.ai[3];
            int timer = 0;
            int counter = 0;
            if (stateMachine?.CurrentState is LuminarisStateBase state) {
                stateId = state.StateId;
                timer = state.Timer;
                counter = state.Counter;
            }
            CEBossNetMotion.WriteTiming(writer, stateId, timer, counter);
            writer.Write(NPC.rotation);
            writer.Write(Context.Countdown);
            writer.Write(Context.AttackIndex);
            writer.WriteVector2(Context.Vec1);
            writer.WriteVector2(Context.Vec2);
            writer.Write(Context.Num1);
            writer.Write(Context.Num2);
            writer.Write(Context.Num3);
        }

        public override void ReceiveExtraAI(BinaryReader reader) {
            EnsureContext();
            int localStateId = -1;
            int localTimer = 0;
            if (stateMachine?.CurrentState is LuminarisStateBase state) {
                localStateId = state.StateId;
                localTimer = state.Timer;
            }
            netMotion.ReceiveTiming(reader, NPC, localStateId, localTimer);

            NPC.rotation = reader.ReadSingle();
            Context.Countdown = CEBossNetMotion.AdoptTimer(Context.Countdown, reader.ReadInt32());
            Context.AttackIndex = reader.ReadInt32();
            Context.Vec1 = reader.ReadVector2();
            Context.Vec2 = reader.ReadVector2();
            //标量为几何量/方向 ±1,直接覆盖不做帧容差
            Context.Num1 = reader.ReadSingle();
            Context.Num2 = reader.ReadSingle();
            Context.Num3 = reader.ReadSingle();
        }
        #endregion

        #region 掉落
        public override void OnKill() {
            NPC.SetEventFlagCleared(ref EDownedBosses.downedLuminaris, -1);
        }

        public override void BossLoot(ref int potionType) {
            potionType = ItemID.GreaterHealingPotion;
        }

        public override void ModifyNPCLoot(NPCLoot npcLoot) {
            npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<LuminarisBag>()));
            if (!CERef.Has) {
                npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<BookMarkAstral>(), 3));
            }

            npcLoot.Add(new DropPerPlayerOnThePlayer(ItemID.GreaterHealingPotion, 1, 5, 15, new HiddenDropCondition()));

            LeadingConditionRule normalOnly = new LeadingConditionRule(new Conditions.NotExpert());
            {
                normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<StarlitPiercer>(), 5, 1, 1, 3));
                normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<Luminar>(), 5, 1, 1, 3));
                normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<StarSootInjector>(), 5, 1, 1, 3));
                normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<PhantomLightWing>(), 5, 1, 1, 3));
                normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<BottledStarlightCocoon>(), 5, 1, 1, 3));
                normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<LunarPlank>(), 5, 1, 1, 3));
                normalOnly.OnSuccess(ItemDropRule.Common(ModContent.ItemType<StarlitScaleDust>(), 1, 42, 64));
            }
            npcLoot.Add(normalOnly);
            npcLoot.Add(ItemDropRule.ByCondition(new Conditions.IsMasterMode(), ModContent.ItemType<LuminarisRelic>()));

            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<LuminarisTrophy>(), 10));

            npcLoot.Add(new DropPerPlayerOnThePlayer(ModContent.ItemType<LuminarisLore>(), 1, 1, 1, new LoreFirstKill()));
        }

        //恒真但隐藏图鉴条目
        private class HiddenDropCondition : IItemDropRuleCondition, IProvideItemConditionDescription
        {
            public bool CanDrop(DropAttemptInfo info) => true;
            public bool CanShowItemDropInUI() => false;
            public string GetConditionDescription() => null;
        }

        //首杀每人掉落一份传记
        private class LoreFirstKill : IItemDropRuleCondition, IProvideItemConditionDescription
        {
            public bool CanDrop(DropAttemptInfo info) => !EDownedBosses.downedLuminaris;
            public bool CanShowItemDropInUI() => true;
            public string GetConditionDescription() => null;
        }
        #endregion
    }
}
