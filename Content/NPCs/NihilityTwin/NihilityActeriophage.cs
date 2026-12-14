using CalamityEntropy.Common;
using CalamityEntropy.Content.Biomes;
using CalamityEntropy.Content.Buffs;
using CalamityEntropy.Content.Items;
using CalamityEntropy.Content.Items.Accessories;
using CalamityEntropy.Content.Items.Books.BookMarks;
using CalamityEntropy.Content.Items.Lores;
using CalamityEntropy.Content.Items.Potions;
using CalamityEntropy.Content.Items.Weapons;
using CalamityEntropy.Content.Items.Weapons.BossLoot.ManmadeCalamity;
using CalamityEntropy.Content.NPCs.NihilityTwin.Core;
using CalamityEntropy.Content.NPCs.NihilityTwin.States;
using CalamityEntropy.Core.AI;
using CalamityEntropy.Core.CalamityRef;
using InnoVault;
using InnoVault.StateMachines;
using System.IO;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.NihilityTwin
{
    /// <summary>虚无噬菌体主控:细胞 realLife 指向本体,服务端切换状态并同步 ai[2]/ai[3]</summary>
    [AutoloadBossHead]
    public partial class NihilityActeriophage : ModNPC
    {
        #region 字段
        private NpcStateMachine<NihilityStateContext> stateMachine;
        public NihilityStateContext Context { get; private set; }
        private readonly CEBossNetMotion netMotion = new();
        private Player targetPlayer;

        public NPC cell = null;
        public int cellIndex = -1;
        private bool spawnCell = true;

        public int spawnAnm = NihilityDirector.SpawnAnimFrames;
        private float shake = 0f;
        private ScreenShaker.ScreenShake spawnShake = null;
        private int escapeCounter = 0;

        public float ropeLerp = 1;  //二阶段每帧减 1 收起,对撞合体时置 1
        #endregion

        #region 定义
        public override void SetStaticDefaults() {
            Main.npcFrameCount[NPC.type] = 1;
            NPCID.Sets.MustAlwaysDraw[NPC.type] = true;
            NPCID.Sets.BossBestiaryPriority.Add(Type);
            NPCID.Sets.NPCBestiaryDrawModifiers value = new NPCID.Sets.NPCBestiaryDrawModifiers() {
                Scale = 0.65f,
                PortraitScale = 0.7f,
                CustomTexturePath = "CalamityEntropy/Assets/Extra/NABes",
                PortraitPositionXOverride = 0,
                PortraitPositionYOverride = -14
            };
            NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.Poisoned] = true;
            NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.Confused] = true;
            NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.Burning] = true;
            NPCID.Sets.SpecificDebuffImmunity[Type][ModContent.BuffType<VoidVirus>()] = true;
            NPCID.Sets.NPCBestiaryDrawOffset[Type] = value;
            NPCID.Sets.MPAllowedEnemies[Type] = true;
            //高速冲刺禁用原版联机平滑,防止本体与细胞/绳索错位
            NPCID.Sets.NoMultiplayerSmoothingByType[Type] = true;
        }

        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[]
            {
                new FlavorTextBestiaryInfoElement("Mods.CalamityEntropy.NihilityTwinBestiary")
            });
        }

        public override void SetDefaults() {
            NPC.boss = true;
            NPC.aiStyle = -1;
            NPC.width = 140;
            NPC.height = 140;
            NPC.damage = 106;
            if (Main.expertMode) {
                NPC.damage += 2;
            }
            if (Main.masterMode) {
                NPC.damage += 2;
            }
            NPC.defense = 75;
            NPC.lifeMax = 360000;
            if (CECal.IsDeathMode) {
                NPC.damage += 5;
            }
            else if (CECal.IsRevengeance) {
                NPC.damage += 4;
            }
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCHit4;
            NPC.value = Item.buyPrice(1, 2, 60, 0);
            NPC.knockBackResist = 0f;
            NPC.noTileCollide = true;
            NPC.noGravity = true;
            NPC.Entropy().VoidTouchDR = 0.5f;
            NPC.dontCountMe = true;
            NPC.netAlways = true;
            SpawnModBiomes = new int[] { ModContent.GetInstance<VoidDummyBoime>().Type };
        }

        public float DamageReduction = 0.15f;
        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers) {
            modifiers.FinalDamage *= 1f - DamageReduction;
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo info) {
            target.AddDebuffFixed(ModContent.BuffType<VoidVirus>(), 270);
        }

        public override bool CheckActive() {
            return false;
        }

        public override void BossHeadRotation(ref float rotation) {
            rotation = NPC.rotation + MathHelper.PiOver2;
        }

        public override void OnSpawn(IEntitySource source) {
        }
        #endregion

        #region 状态机装配
        private void EnsureContext() {
            Context ??= new NihilityStateContext {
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
            stateMachine = new NpcStateMachine<NihilityStateContext>(Context);
            CEBossHost.HookStateSwapAdoption(netMotion, stateMachine);

            IVaultState<NihilityStateContext> initial = null;
            if (VaultUtils.isClient) {
                initial = VaultStateRegistry<NihilityStateContext>.Create((int)NPC.ai[3]);
            }
            stateMachine.SetInitialState(initial ?? new NihilityP1HoverBurstState());
        }
        #endregion

        #region 细胞实体
        //服务端生成细胞,客户端经 cellIndex 认领并校验类型
        private void EnsureCell() {
            if (Main.netMode != NetmodeID.MultiplayerClient) {
                if (spawnCell) {
                    spawnCell = false;
                    if (NPC.realLife < 0) {
                        SpawnCellAndZenithClone();
                    }
                }
                if (Main.GameUpdateCount % NihilityDirector.CellRespawnPollFrames == 0
                    && (cell == null || !cell.active) && NPC.realLife < 0) {
                    SpawnCellAndZenithClone(cloneToo: false);
                }
            }

            if (cell == null && cellIndex >= 0) {
                cell = cellIndex.ToNPC();
            }
            if (cell != null && (!cell.active || cell.ModNPC is not ChaoticCell)) {
                cell = null;
            }
        }

        private void SpawnCellAndZenithClone(bool cloneToo = true) {
            int n = NPC.NewNPC(NPC.GetSource_FromThis(), (int)NPC.Center.X, (int)NPC.Center.Y, ModContent.NPCType<ChaoticCell>());
            n.ToNPC().realLife = NPC.whoAmI;
            n.ToNPC().netUpdate = true;
            cell = n.ToNPC();
            cellIndex = cell.whoAmI;
            NPC.netUpdate = true;
            NPC.netSpam = NihilityDirector.NetSpamClampTo;

            if (cloneToo && Main.zenithWorld) {
                int n2 = NPC.NewNPC(NPC.GetSource_FromThis(), (int)NPC.Center.X, (int)NPC.Center.Y, ModContent.NPCType<NihilityActeriophage>());
                n2.ToNPC().realLife = NPC.whoAmI;
                n2.ToNPC().netUpdate = true;
                n2.ToNPC().position += CEUtils.randomPointInCircle(NihilityDirector.ZenithCloneScatter);
                if (n2.ToNPC().ModNPC is NihilityActeriophage na) {
                    na.cell = cell;
                    na.cellIndex = cellIndex;
                }
            }
        }
        #endregion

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

            //天顶分身清掉 boss 标记,避免多条 Boss 血条
            if (NPC.realLife >= 0) {
                NPC.boss = false;
            }

            EnsureCell();

            if (spawnAnm > 0) {
                UpdateSpawnAnimation();
                UpdateBodyRig();
                if (client) {
                    netMotion.EndFrame(NPC);
                }
                return;
            }

            if (cell == null) {
                UpdateBodyRig();
                if (client) {
                    netMotion.EndFrame(NPC);
                }
                return;
            }

            Context.FrameCounter++;
            if (!Main.dedServ) {
                Main.LocalPlayer.Entropy().NihSky = NihilityDirector.NihSkyRefresh;
            }
            NPC.localAI[0]++;

            FindTarget();
            UpdateContextFacts();

            if (Context.TargetValid) {
                escapeCounter = 0;
                EvaluateGlobalTransitions();
                if (Context.Phase >= 2 && ropeLerp > 0) {
                    ropeLerp -= 1f;
                }
            }
            Context.BeginFrameDefaults();
            //脱战期仍调用 Update 以收状态同步包
            stateMachine.Update();
            if (Context.TargetValid) {
                SettleDeclarations();
            }
            else {
                UpdateEscapeMotion();
            }

            cell.life = NPC.life;
            cell.target = NPC.target;
            NPC.velocity *= NihilityDirector.GlobalDrag;
            UpdateBodyRig();

            if (client) {
                netMotion.EndFrame(NPC);
            }
            else {
                CEBossHost.Heartbeat(NPC);
            }
        }

        private void UpdateSpawnAnimation() {
            spawnAnm--;
            shake += NihilityDirector.SpawnShakeRise;
            if (cell != null) {
                cell.Center = NPC.Center;
                cell.velocity *= 0;
                NPC.velocity *= 0;
                if (!Main.dedServ) {
                    if (spawnShake == null || !spawnShake.active) {
                        spawnShake = new ScreenShaker.ScreenShake(Vector2.Zero, 0);
                        ScreenShaker.AddShake(spawnShake);
                    }
                    spawnShake.amplitude = NihilityDirector.SpawnShakeAmplitude * shake;
                }
            }
        }

        private void FindTarget() {
            if (!NPC.HasValidTarget) {
                NPC.TargetClosest(false);
            }
            targetPlayer = NPC.HasValidTarget ? NPC.target.ToPlayer() : null;
        }

        private void UpdateContextFacts() {
            Context.Npc = NPC;
            Context.Owner = this;
            Context.Target = targetPlayer;
            Context.TargetValid = NPC.HasValidTarget;
            Context.TargetDistance = Context.TargetValid ? NPC.Distance(targetPlayer.Center) : 0f;
        }

        //血量过半转二阶段:全员获无敌帧,服务端切至整备
        private void EvaluateGlobalTransitions() {
            if (Context.Phase != 1 || NPC.life >= NPC.lifeMax / NihilityDirector.Phase2LifeDivisor) {
                return;
            }
            foreach (Player plr in Main.ActivePlayers) {
                plr.Entropy().immune = NihilityDirector.Phase2GraceFrames;
            }
            Context.Phase = 2;
            if (!VaultUtils.isClient) {
                Context.Num1 = 0;
                stateMachine.ChangeState(new NihilityRegroupState());
            }
        }

        private void SettleDeclarations() {
            if (!Context.KeepRotSpeed) {
                Context.RotSpeed = 0f;
            }
        }

        private void UpdateEscapeMotion() {
            if (cell != null) {
                cell.velocity += (NPC.Center - cell.Center) * NihilityDirector.EscapeCellPull;
            }
            NPC.velocity.Y -= NihilityDirector.EscapeRiseAccel;
            escapeCounter++;
            if (escapeCounter > NihilityDirector.EscapeDespawnFrames && !VaultUtils.isClient) {
                NPC.active = false;
                NPC.netUpdate = true;
            }
            NPC.velocity *= NihilityDirector.EscapeDrag;
            NPC.rotation = NPC.velocity.ToRotation();
        }

        #region 位置辅助
        //直写细胞位置并清除纠偏预测
        public void PlaceCell(Vector2 center) {
            if (cell == null) {
                return;
            }
            cell.Center = center;
            if (cell.ModNPC is ChaoticCell cc) {
                cc.ForgetPrediction();
            }
        }

        public void TeleportBody(Vector2 center) {
            NPC.Center = center;
            netMotion.ForgetPrediction();
        }
        #endregion

        #region 同步
        //定长 48 字节同步:计时、朝向、自旋速度、状态标量与细胞索引
        public override void SendExtraAI(BinaryWriter writer) {
            EnsureContext();
            int stateId = (int)NPC.ai[3];
            int timer = 0;
            int counter = 0;
            if (stateMachine?.CurrentState is NihilityStateBase state) {
                stateId = state.StateId;
                timer = state.Timer;
                counter = state.Counter;
            }
            CEBossNetMotion.WriteTiming(writer, stateId, timer, counter);

            writer.Write(NPC.rotation);
            writer.Write(Context.RotSpeed);
            writer.Write(Context.Num2);

            writer.Write(Context.Num3);
            writer.Write(Context.Nz.X);
            writer.Write(Context.Nz.Y);
            writer.Write(Context.Num1);
            writer.Write(spawnAnm);

            writer.Write(cellIndex);
        }

        public override void ReceiveExtraAI(BinaryReader reader) {
            EnsureContext();
            int localStateId = -1;
            int localTimer = 0;
            if (stateMachine?.CurrentState is NihilityStateBase state) {
                localStateId = state.StateId;
                localTimer = state.Timer;
            }
            netMotion.ReceiveTiming(reader, NPC, localStateId, localTimer);

            NPC.rotation = reader.ReadSingle();
            Context.RotSpeed = reader.ReadSingle();
            //Num2 客户端仅用作冲刺子计时,按帧容差收养
            Context.Num2 = CEBossNetAdopt.AdoptFrameCounter(Context.Num2, reader.ReadSingle());

            Context.Num3 = reader.ReadSingle();
            float nzX = reader.ReadSingle();
            float nzY = reader.ReadSingle();
            Context.Nz = new Vector2(nzX, nzY);
            Context.Num1 = CEBossNetAdopt.AdoptFrameCounter(Context.Num1, reader.ReadInt32());
            spawnAnm = reader.ReadInt32();

            cellIndex = reader.ReadInt32();
            if (cellIndex >= 0) {
                NPC candidate = cellIndex.ToNPC();
                cell = candidate != null && candidate.active && candidate.ModNPC is ChaoticCell ? candidate : null;
            }
        }

        #endregion

        #region 掉落
        public override void OnKill() {
            NPC.SetEventFlagCleared(ref EDownedBosses.downedNihilityTwin, -1);
            if (cell != null) {
                cell.StrikeInstantKill();
            }
        }

        public override void BossLoot(ref int potionType) {
            potionType = ModContent.ItemType<VoidHealingPotion>();
        }

        public override void ModifyNPCLoot(NPCLoot npcLoot) {
            npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<NihilityTwinBag>()));

            if (!CERef.Has) {
                npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<BookMarkAbyss>(), 2));
            }

            npcLoot.Add(new DropPerPlayerOnThePlayer(ModContent.ItemType<VoidHealingPotion>(), 1, 5, 15, new HiddenDropCondition()));

            LeadingConditionRule normalOnly = new LeadingConditionRule(new Conditions.NotExpert());
            {
                normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<Voidseeker>(), 5, 1, 1, 4));
                normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<EventideSniper>(), 5, 1, 1, 4));
                normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<StarlessNight>(), 5, 1, 1, 4));
                normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<NihilityBacteriophageWand>(), 5, 1, 1, 4));
                normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<VoidPathology>(), 5, 1, 1, 4));
                normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<ManmadeCalamity>(), 5, 1, 1, 2));
                normalOnly.OnSuccess(ItemDropRule.Common(ModContent.ItemType<NihilityFragments>(), 1, 18, 24));
                normalOnly.OnSuccess(ItemDropRule.Common(ModContent.ItemType<ChaoticPiece>(), 1, 18, 24));
            }
            npcLoot.Add(normalOnly);
            npcLoot.Add(ItemDropRule.ByCondition(new Conditions.IsMasterMode(), ModContent.ItemType<NihilityTwinRelic>()));
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<NihilityTwinTrophy>(), 10));

            npcLoot.Add(new DropPerPlayerOnThePlayer(ModContent.ItemType<NihilityTwinLore>(), 1, 1, 1, new LoreFirstKill()));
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
            public bool CanDrop(DropAttemptInfo info) => !EDownedBosses.downedNihilityTwin;
            public bool CanShowItemDropInUI() => true;
            public string GetConditionDescription() => null;
        }
        #endregion
    }
}
