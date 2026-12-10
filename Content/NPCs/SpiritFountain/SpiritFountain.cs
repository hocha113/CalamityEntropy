using CalamityEntropy.Content.Buffs;
using CalamityEntropy.Content.Items.Potions;
using CalamityEntropy.Content.NPCs.SpiritFountain.Core;
using CalamityEntropy.Content.NPCs.SpiritFountain.States;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Core.AI;
using InnoVault;
using InnoVault.PRT;
using InnoVault.StateMachines;
using System;
using System.IO;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.SpiritFountain
{
    /// <summary>魂柱数据(offset/rotation/alpha/Num 随包同步,其余仅用于绘制)</summary>
    public class FountainColumn
    {
        public Vector2 offset = Vector2.Zero;
        public float rotation = -MathHelper.PiOver2;
        public float trailDrawOffset = 0;
        public float alpha = 1;
        public float scale = 1;
        public float Num = 0;
        public int id = 0;
        public FountainColumn(float a) {
            alpha = a;
        }
        public Vector2 GetPointAtMe(float poffset) {
            return offset + rotation.ToRotationVector2() * poffset;
        }
    }

    /// <summary>灵泉本体(定桩不写 velocity;ai[3] 为状态号,ai[2] 为阶段)</summary>
    [AutoloadBossHead]
    public partial class SpiritFountain : ModNPC
    {
        #region 字段
        private NpcStateMachine<SpiritFountainStateContext> stateMachine;
        public SpiritFountainStateContext Context { get; private set; }
        /// <summary>仅用计时同步(本体定桩,不跑位移预测)</summary>
        private readonly CEBossNetMotion netMotion = new();

        public FountainColumn column1 = new FountainColumn(0) { id = 0 };
        public FountainColumn column2 = new FountainColumn(0) { id = 1 };

        public int SpiritCount = SpiritFountainDirector.SpiritCountBase;

        /// <summary>清弹计时(供 SpiritRing 读取)</summary>
        public int ClearMyProjs = 0;
        #endregion

        #region 对外属性
        /// <summary>当前状态号(映射 ai[3])</summary>
        public SpiritFountainStateIndex ai => (SpiritFountainStateIndex)(int)NPC.ai[3];

        /// <summary>状态体自增前的计时(供魂环读取)</summary>
        public int aiTimer => (stateMachine?.CurrentState as SpiritFountainStateBase)?.BodyTimer ?? 0;

        public float Counter => Context?.GlobalCounter ?? 0f;

        /// <summary>回旋进度(魂环按 Index 比较)</summary>
        public float num1 => Context?.Num1 ?? 0f;

        /// <summary>阶段号(1~7,映射 ai[2])</summary>
        public int phase => Context?.Phase ?? 1;

        public float enrage => Context?.Enrage ?? 1f;

        /// <summary>转阶段期间魂环免伤</summary>
        public bool DontTakeDmg => Context?.DontTakeDmg ?? false;

        /// <summary>生成敌对弹幕(伤害为 NPC.damage / 6 整数除法乘倍率,击退 3,owner -1)</summary>
        public void Shoot(int type, Vector2 pos, Vector2 velo, float damageMult = 1, float ai0 = 0, float ai1 = 0, float ai2 = 0) {
            if (Main.netMode != NetmodeID.MultiplayerClient) {
                Projectile.NewProjectile(NPC.GetSource_FromAI(), pos, velo, type,
                    (int)(NPC.damage / SpiritFountainDirector.ProjDamageDivisor * damageMult),
                    SpiritFountainDirector.ProjKnockback, -1, ai0, ai1, ai2);
            }
        }
        #endregion

        #region 定义
        public override void SetStaticDefaults() {
            Main.npcFrameCount[NPC.type] = 1;
            NPCID.Sets.MustAlwaysDraw[NPC.type] = true;
            //隐藏图鉴条目
            NPCID.Sets.NPCBestiaryDrawOffset[Type] = new NPCID.Sets.NPCBestiaryDrawModifiers() { Hide = true };
            //定桩本体关闭原版联机平滑,与魂环保持一致
            NPCID.Sets.NoMultiplayerSmoothingByType[NPC.type] = true;
        }

        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
        }

        public override void SetDefaults() {
            NPC.boss = true;
            //ai[3] 存状态号,停用原版 AI
            NPC.aiStyle = -1;
            NPC.width = SpiritFountainDirector.BodySize;
            NPC.height = SpiritFountainDirector.BodySize;
            NPC.damage = SpiritFountainDirector.BaseDamage;
            if (Main.expertMode) {
                NPC.damage += SpiritFountainDirector.DamageExpertBonus;
            }
            if (Main.masterMode) {
                NPC.damage += SpiritFountainDirector.DamageMasterBonus;
            }
            SpiritCount = SpiritFountainDirector.SpiritCount();
            NPC.buffImmune[ModContent.BuffType<SoulDisorder>()] = true;
            NPC.defense = 0;
            NPC.lifeMax = SpiritFountainDirector.LifeMax;
            NPC.HitSound = SoundID.NPCHit11;
            NPC.DeathSound = SoundID.NPCDeath11;
            NPC.value = SpiritFountainDirector.Value;
            NPC.knockBackResist = 0f;
            NPC.noTileCollide = true;
            NPC.noGravity = true;
            NPC.Entropy().VoidTouchDR = SpiritFountainDirector.VoidTouchDR;
            NPC.dontCountMe = true;
            NPC.scale = 1f;
            NPC.timeLeft *= SpiritFountainDirector.TimeLeftMul;
            if (Main.masterMode) {
                NPC.scale = SpiritFountainDirector.MasterScale;
            }
            NPC.netAlways = true;
            NPC.Entropy().damageMul = SpiritFountainDirector.DamageMul;
            if (!Main.dedServ) {
                Music = MusicID.OtherworldlyTowers;
            }
        }
        #endregion

        #region 掉落
        public override void BossLoot(ref int potionType) {
            potionType = ModContent.ItemType<VoidHealingPotion>();
        }

        public override void ModifyNPCLoot(NPCLoot npcLoot) {
            npcLoot.Add(new DropPerPlayerOnThePlayer(ModContent.ItemType<VoidHealingPotion>(), 1, 8, 23, new HiddenDropCondition()));
        }

        //恒真但不在图鉴显示的掉落条件
        private class HiddenDropCondition : IItemDropRuleCondition, IProvideItemConditionDescription
        {
            public bool CanDrop(DropAttemptInfo info) => true;
            public bool CanShowItemDropInUI() => false;
            public string GetConditionDescription() => null;
        }

        public override void OnKill() {
        }
        #endregion

        #region 判定开关
        public override bool CheckActive() => false;

        public override bool CheckDead() => true;

        public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;

        public override bool CanHitNPC(NPC target) => false;

        public override bool? CanBeHitByItem(Player player, Item item) => null;

        public override bool? CanBeHitByProjectile(Projectile projectile) => null;

        public override bool CanBeHitByNPC(NPC attacker) => false;

        public override bool? DrawHealthBar(byte hbPosition, ref float scale, ref Vector2 position) => false;

        public override bool ModifyCollisionData(Rectangle victimHitbox, ref int immunityCooldownSlot, ref MultipliableFloat damageMultiplier, ref Rectangle npcHitbox) => false;
        #endregion

        #region 状态机装配
        private void EnsureContext() {
            Context ??= new SpiritFountainStateContext {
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
            stateMachine = new NpcStateMachine<SpiritFountainStateContext>(Context);
            CEBossHost.HookStateSwapAdoption(netMotion, stateMachine);

            IVaultState<SpiritFountainStateContext> initial = null;
            if (VaultUtils.isClient) {
                //中途加入的客户端按 ai[3] 恢复当前状态
                initial = VaultStateRegistry<SpiritFountainStateContext>.Create((int)NPC.ai[3]);
            }
            stateMachine.SetInitialState(initial ?? new SpiritFountainSpawnAnimationState());
        }
        #endregion

        #region 魂环生成
        /// <summary>在指定柱子上生成一圈魂环(仅服务端)</summary>
        public void SpawnRingSet(int columnId) {
            if (Main.netMode == NetmodeID.MultiplayerClient) {
                return;
            }
            for (int i = 0; i < SpiritCount; i++) {
                int idx = NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y,
                    ModContent.NPCType<SpiritRing>(), 0, NPC.whoAmI, float.Lerp(-1, 1, i / (float)(SpiritCount - 1)), columnId);
                if (Main.netMode == NetmodeID.Server) {
                    NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, idx);
                    Main.npc[idx].netUpdate = true;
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
            //定桩本体仅清空原版平滑,与魂环对齐
            CEBossHost.RunAnchoredPartFrame(NPC);
            if (client) {
                CEBossHost.AdoptTimingAtFrameStart(netMotion, stateMachine);
            }

            RunPrologue();
            EvaluatePhaseTransition();
            RunStateChain();
            RunEpilogue();

            if (!client) {
                CEBossHost.Heartbeat(NPC);
            }
        }

        private void RunPrologue() {
            Context.Phase = SpiritFountainDirector.PhaseFor(NPC);
            ClearMyProjs--;
            Context.Enrage = SpiritFountainDirector.Enrage();
            ApplyColumnSoulDisorder();
            NPC.dontTakeDamage = true;
            Context.GlobalCounter++;
            column1.trailDrawOffset += Context.FountainSpeed;
            column2.trailDrawOffset += Context.FountainSpeed;
            Context.BeginFrameDefaults();
            NPC.TargetClosest();
            UpdateContextFacts();
            SpawnColumnParticles();
        }

        private void UpdateContextFacts() {
            Context.Npc = NPC;
            Context.Owner = this;
            Player target = NPC.HasValidTarget ? Main.player[NPC.target] : null;
            Context.Target = target;
            Context.TargetValid = target != null && target.active && !target.dead;
        }

        /// <summary>双柱判定线:接触玩家持续施加魂乱(非专用服务端)</summary>
        private void ApplyColumnSoulDisorder() {
            if (Main.netMode == NetmodeID.Server) {
                return;
            }
            int width = (int)(SpiritFountainDirector.ColumnBuffLineWidth * NPC.scale);
            foreach (Player plr in Main.ActivePlayers) {
                if (column1.alpha > SpiritFountainDirector.ColumnBuffAlphaGate
                    && CEUtils.LineThroughRect(NPC.Center + column1.GetPointAtMe(-SpiritFountainDirector.ColumnBuffLineHalfLength),
                        NPC.Center + column1.GetPointAtMe(SpiritFountainDirector.ColumnBuffLineHalfLength), plr.getRect(), width)) {
                    plr.AddBuff(ModContent.BuffType<SoulDisorder>(), SpiritFountainDirector.ColumnBuffDuration);
                }
                if (column2.alpha > SpiritFountainDirector.ColumnBuffAlphaGate
                    && CEUtils.LineThroughRect(NPC.Center + column2.GetPointAtMe(-SpiritFountainDirector.ColumnBuffLineHalfLength),
                        NPC.Center + column2.GetPointAtMe(SpiritFountainDirector.ColumnBuffLineHalfLength), plr.getRect(), width)) {
                    plr.AddBuff(ModContent.BuffType<SoulDisorder>(), SpiritFountainDirector.ColumnBuffDuration);
                }
            }
        }

        /// <summary>双柱烟雾粒子(3200px 屏心裁剪)</summary>
        private void SpawnColumnParticles() {
            if (Main.dedServ) {
                return;
            }
            Vector2 screenCenter = Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight).Half();
            for (int i = 0; i < SpiritFountainDirector.ColumnSmokeLoop; i++) {
                if (column1.alpha > 0) {
                    SpawnOneColumnParticle(column1, SpiritFountainDirector.ColumnSmokeAcross1, screenCenter);
                }
                if (column2.alpha > 0) {
                    SpawnOneColumnParticle(column2, SpiritFountainDirector.ColumnSmokeAcross2, screenCenter);
                }
            }
        }

        private void SpawnOneColumnParticle(FountainColumn column, float across, Vector2 screenCenter) {
            Vector2 pos = NPC.Center + column.offset
                + column.rotation.ToRotationVector2() * Main.rand.NextFloat(-SpiritFountainDirector.ColumnSmokeAlong, SpiritFountainDirector.ColumnSmokeAlong)
                + column.rotation.ToRotationVector2().RotatedBy(MathHelper.PiOver2) * Main.rand.NextFloat(-across, across) * column.scale;
            if (Vector2.Distance(pos, screenCenter) >= SpiritFountainDirector.ColumnSmokeCullRadius) {
                return;
            }
            if (Main.rand.NextBool()) {
                PRT_Smoke smoke = PRTLoader.NewParticle<PRT_Smoke>(pos, Vector2.Zero,
                    Color.AliceBlue * column.alpha * SpiritFountainDirector.ColumnSmokeColorMul,
                    Main.rand.NextFloat(SpiritFountainDirector.ColumnSmokeScaleMin, SpiritFountainDirector.ColumnSmokeScaleMax));
                smoke.Configure(1, true, PRTDrawModeEnum.AdditiveBlend, CEUtils.randomRot(), SpiritFountainDirector.ColumnSmokeLife);
            }
            else {
                PRTLoader.NewParticle<PRT_GlowLightParticle>(pos, CEUtils.randomPointInCircle(SpiritFountainDirector.ColumnGlowVelRadius),
                    Color.AliceBlue * column.alpha * SpiritFountainDirector.ColumnGlowColorMul,
                    Main.rand.NextFloat(SpiritFountainDirector.ColumnGlowScaleMin, SpiritFountainDirector.ColumnGlowScaleMax))
                    .Configure(1, true, PRTDrawModeEnum.AdditiveBlend, CEUtils.randomRot(), SpiritFountainDirector.ColumnGlowLife);
            }
        }

        /// <summary>阶段号超过 3 时立刻切入转阶段(仅服务端换态与生环)</summary>
        private void EvaluatePhaseTransition() {
            if (Context.Phase <= SpiritFountainDirector.PhaseTransThreshold || !Context.SpawnSpirits2) {
                return;
            }
            Context.SpawnSpirits2 = false;
            Context.CenterRing = (int)Math.Ceiling(SpiritCount / 2f);
            column2.rotation = 0;
            if (VaultUtils.isClient) {
                return;
            }
            SpawnRingSet(1);
            stateMachine.ChangeState(new SpiritFountainPhaseTranse1State());
            NPC.netUpdate = true;
        }

        /// <summary>服务端按链序同帧续跑后置状态;客户端仅单步更新</summary>
        private void RunStateChain() {
            if (VaultUtils.isClient) {
                stateMachine.Update();
                return;
            }
            for (int step = 0; step <= SpiritFountainDirector.MaxChainStepsPerFrame; step++) {
                IVaultState<SpiritFountainStateContext> before = stateMachine.CurrentState;
                int beforeOrder = SpiritFountainRotation.ChainOrder(before);
                stateMachine.Update();
                IVaultState<SpiritFountainStateContext> after = stateMachine.CurrentState;
                if (ReferenceEquals(before, after)) {
                    return;
                }
                if (SpiritFountainRotation.ChainOrder(after) > beforeOrder) {
                    continue;
                }
                if (after is SpiritFountainStateBase deferred) {
                    deferred.AdoptDeferredEntry();
                }
                return;
            }
        }

        /// <summary>帧末收尾:摇摆重置、脱战检查与眼睛插值(聚魂期跳过)</summary>
        private void RunEpilogue() {
            if (Context.StareAtLocalPlayer) {
                Context.StarePoint = Main.LocalPlayer.Center;
            }
            if (Context.HaltFrame) {
                return;
            }
            if (!Context.KeepMovingSway) {
                Context.MCounter = 0;
                Context.MAmp = 0;
            }

            NPC.localAI[2] = NPC.HasValidTarget ? 0 : NPC.localAI[2] + 1;
            if (NPC.localAI[2] > SpiritFountainDirector.DeactiveFrames
                || (NPC.HasValidTarget && !NPC.target.ToPlayer().Center
                        .getRectCentered(SpiritFountainDirector.DespawnPlayerBox, SpiritFountainDirector.DespawnPlayerBox)
                        .Intersects(NPC.Center.getRectCentered(SpiritFountainDirector.DespawnBoxTiles * 16, SpiritFountainDirector.DespawnBoxTiles * 16)))) {
                //脱战消失仅由服务端写入并同步
                if (!VaultUtils.isClient) {
                    NPC.active = false;
                    NPC.netUpdate = true;
                }
            }
            Context.EyeAlpha = float.Lerp(Context.EyeAlpha, Context.EyeAlphaTarget, SpiritFountainDirector.EyeAlphaLerp);
        }

        #region 同步
        /// <summary>定长同步包(含双柱状态与状态机计时)</summary>
        public override void SendExtraAI(BinaryWriter writer) {
            EnsureContext();
            int stateId = (int)NPC.ai[3];
            int timer = 0;
            int counter = 0;
            if (stateMachine?.CurrentState is SpiritFountainStateBase state) {
                stateId = state.StateId;
                timer = state.Timer;
                counter = state.Counter;
            }
            CEBossNetMotion.WriteTiming(writer, stateId, timer, counter);

            writer.Write(column1.offset.X);
            writer.Write(column1.offset.Y);
            writer.Write(column1.rotation);
            writer.Write(column1.alpha);
            writer.Write(column1.Num);
            writer.Write(column2.offset.X);
            writer.Write(column2.offset.Y);
            writer.Write(column2.rotation);
            writer.Write(column2.alpha);
            writer.Write(column2.Num);
            writer.Write(Context.MCounter);
            writer.Write(Context.MAmp);

            writer.Write(Context.GlobalCounter);
            writer.Write(Context.Num1);
            writer.Write(Context.GatheringAnimation);
            writer.Write(Context.SpawnSpirits);
            writer.Write(Context.SpawnSpirits2);
        }

        public override void ReceiveExtraAI(BinaryReader reader) {
            EnsureContext();
            int localStateId = -1;
            int localTimer = 0;
            if (stateMachine?.CurrentState is SpiritFountainStateBase state) {
                localStateId = state.StateId;
                localTimer = state.Timer;
            }
            netMotion.ReceiveTiming(reader, NPC, localStateId, localTimer);

            column1.offset.X = reader.ReadSingle();
            column1.offset.Y = reader.ReadSingle();
            column1.rotation = reader.ReadSingle();
            column1.alpha = reader.ReadSingle();
            column1.Num = reader.ReadSingle();
            column2.offset.X = reader.ReadSingle();
            column2.offset.Y = reader.ReadSingle();
            column2.rotation = reader.ReadSingle();
            column2.alpha = reader.ReadSingle();
            column2.Num = reader.ReadSingle();
            Context.MCounter = reader.ReadSingle();
            Context.MAmp = reader.ReadSingle();

            Context.GlobalCounter = CEBossNetAdopt.AdoptFrameCounter(Context.GlobalCounter, reader.ReadSingle());
            //回旋进度范围小(0~1.66),不走帧容差直接采用服务端值
            Context.Num1 = reader.ReadSingle();
            Context.GatheringAnimation = CEBossNetAdopt.AdoptFrameCounter(Context.GatheringAnimation, reader.ReadInt32());
            Context.SpawnSpirits = reader.ReadBoolean();
            Context.SpawnSpirits2 = reader.ReadBoolean();
        }
        #endregion
    }
}
