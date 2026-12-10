using CalamityEntropy.Common;
using CalamityEntropy.Content.Biomes;
using CalamityEntropy.Content.Buffs;
using CalamityEntropy.Content.Events.VoidDestroyerAftermath;
using CalamityEntropy.Content.Items;
using CalamityEntropy.Content.Items.Potions;
using CalamityEntropy.Content.Items.Weapons.VoidDestroyer;
using CalamityEntropy.Content.NPCs.VoidDestroyer.Core;
using CalamityEntropy.Content.NPCs.VoidDestroyer.States;
using CalamityEntropy.Core.AI;
using InnoVault;
using InnoVault.StateMachines;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.IO;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.VoidDestroyer
{
    /// <summary>
    /// 虚空驱逐舰主控,状态机宿主,按状态声明依次驱动移动、判定、限制圈与视觉
    /// 服务端切状态并经 ai[2]/ai[3] 和 SendExtraAI 同步,客户端按本地状态机同步表现
    /// </summary>
    [AutoloadBossHead]
    public partial class VoidDestroyer : ModNPC
    {
        #region 资源与字段
        [VaultLoaden("CalamityEntropy/Content/NPCs/VoidDestroyer/VoidDestroyerP2")]
        private static Asset<Texture2D> p2Tex = null;
        [VaultLoaden("CalamityEntropy/Content/NPCs/VoidDestroyer/VoidDestroyerTransform")]
        private static Asset<Texture2D> transformTex = null;
        [VaultLoaden("CalamityEntropy/Content/NPCs/VoidDestroyer/EnergyWing")]
        private static Asset<Texture2D> wingTex = null;

        public static Color VoidPurple => VDVfx.VoidPurple;

        private NpcStateMachine<VDStateContext> stateMachine;
        public VDStateContext Context { get; private set; }
        private Player targetPlayer;
        private readonly CEBossNetMotion netMotion = new();

        #region 本地视觉字段
        public float Alpha = 1f;
        public float DrawScale = 1f;
        /// <summary>纵深平滑值(0 平面,+ 远,- 近)</summary>
        public float Depth;
        //闪现期间保留上一帧深度声明,避免本体缩回平面
        private float heldDepth;
        //仅在判定带内跟随本体,退入深处时固定
        private Vector2 arenaCenter;
        private bool arenaCenterSet;
        private VDDepthLayer drawLayer = VDDepthLayer.Plane;
        public float WingAlpha;
        public float WingExpand;
        public float WingRotation;
        public float ShieldAlpha;
        public float CoreGlow;
        public Color CoreColor = VDVfx.VoidPurple;
        public float RimGlow;
        public float RimActive;
        public float RimFlash;
        public float RimSuppress;
        public float RimRadialScroll;
        public Vector2 RimDirScroll;
        public Color RimColor = VDVfx.VoidPurple;
        public Color RimHotColor = VDDirector.RimHeatRed;
        #endregion

        public VDStateIndex CurrentStateIndex => (VDStateIndex)(int)NPC.ai[3];
        public Player Target => Main.player[NPC.target];
        public bool Dying => Context != null && Context.Dying;
        public int Phase => Context?.Phase ?? Math.Max(1, (int)NPC.ai[2]);
        public Vector2 AnchorPos => Context?.AnchorPos ?? NPC.Center;
        /// <summary>核心平面世界坐标(弹幕出手点)</summary>
        public Vector2 CorePos => NPC.Center + CoreOffset.RotatedBy(NPC.rotation) * DrawScale;
        /// <summary>本体当前声明深度(判定用)</summary>
        public float DeclaredDepth => Context?.Depth ?? 0f;
        public bool OnPlane => VDDepth.InHitBand(DeclaredDepth);
        public Vector2 ArenaCenter => arenaCenterSet ? arenaCenter : NPC.Center;
        public bool InCinematic => CurrentStateIndex is VDStateIndex.Entrance or VDStateIndex.Transform
            or VDStateIndex.ShieldUp or VDStateIndex.Death or VDStateIndex.Despawn;
        #endregion

        #region 定义
        public override void SetStaticDefaults() {
            Main.npcFrameCount[NPC.type] = 1;
            NPCID.Sets.MustAlwaysDraw[NPC.type] = true;
            NPCID.Sets.BossBestiaryPriority.Add(Type);
            NPCID.Sets.MPAllowedEnemies[Type] = true;
            NPCID.Sets.ImmuneToRegularBuffs[Type] = true;
            //高速冲刺禁用原版联机平滑,改借 netOffset 做纯绘制抖动
            NPCID.Sets.NoMultiplayerSmoothingByType[Type] = true;
            NPCID.Sets.TrailCacheLength[Type] = 10;
            NPCID.Sets.TrailingMode[Type] = 3;
            NPCID.Sets.NPCBestiaryDrawModifiers value = new NPCID.Sets.NPCBestiaryDrawModifiers() {
                Scale = 0.55f,
                PortraitScale = 0.7f,
                PortraitPositionXOverride = 0,
                PortraitPositionYOverride = 0
            };
            NPCID.Sets.NPCBestiaryDrawOffset[Type] = value;
        }

        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[]
            {
                new FlavorTextBestiaryInfoElement("Mods.CalamityEntropy.VoidDestroyerBestiary")
            });
        }

        public override void SetDefaults() {
            NPC.boss = true;
            NPC.aiStyle = -1;
            NPC.width = 140;
            NPC.height = 84;
            NPC.damage = VDDirector.BaseDamage;
            NPC.defense = VDDirector.BaseDefense;
            NPC.lifeMax = VDDirector.BaseLife;
            NPC.knockBackResist = 0f;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.netAlways = true;
            NPC.dontCountMe = true;
            NPC.HitSound = SoundID.NPCHit4;
            NPC.DeathSound = SoundID.NPCDeath14;
            NPC.value = Item.buyPrice(gold: 15);
            NPC.Entropy().VoidTouchDR = VDDirector.VoidTouchDR;
            if (!Main.dedServ) {
                //曲目缺失时回退巡游者主题
                Music = MusicLoader.MusicExists(Mod, "Assets/Sounds/Music/VoidDestroyerBoss")
                    ? MusicLoader.GetMusicSlot(Mod, "Assets/Sounds/Music/VoidDestroyerBoss")
                    : MusicLoader.GetMusicSlot(Mod, "Assets/Sounds/Music/CruiserBoss");
            }
            SpawnModBiomes = new int[] { ModContent.GetInstance<VoidDummyBoime>().Type };
        }

        public override void OnSpawn(IEntitySource source) {
            EnsureContext();
            //挪到召唤者头顶 420px 开出场门
            if (source is EntitySource_BossSpawn bossSpawn && bossSpawn.Target is Player summoner) {
                NPC.target = summoner.whoAmI;
                Context.AnchorPos = summoner.Center + new Vector2(0, -420);
            }
            else {
                NPC.TargetClosest(false);
                Context.AnchorPos = NPC.Center;
            }
            NPC.Center = Context.AnchorPos;
            NPC.velocity = Vector2.Zero;
            NPC.ai[3] = (int)VDStateIndex.Entrance;
            NPC.ai[2] = 1;
            NPC.dontTakeDamage = true;
            NPC.damage = 0;
            NPC.netUpdate = true;
        }
        #endregion

        #region 承伤
        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers) {
            if (Context != null && Context.Vulnerable) {
                return;
            }
            modifiers.FinalDamage *= 1f - (Context?.DamageReduction ?? VDDirector.DRPhase12);
        }

        public override void ModifyHitByProjectile(Projectile projectile, ref NPC.HitModifiers modifiers) {
            //天顶剑与七彩水晶召唤杖只造成一半伤害
            if (projectile.type == ProjectileID.FinalFractal || projectile.type == ProjectileID.RainbowCrystal || projectile.type == ProjectileID.RainbowCrystalExplosion) {
                modifiers.SourceDamage *= 0.5f;
            }
        }

        public override bool CanHitPlayer(Player target, ref int cooldownSlot) {
            cooldownSlot = ImmunityCooldownID.Bosses;
            return ContactDamageActive();
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo) {
            target.AddDebuffFixed(ModContent.BuffType<VoidFire>(), 180);
        }

        /// <summary>普通档基值转弹幕 damage,FTW 世界补齐与本体接触伤一致的倍率</summary>
        public int ProjDamage(int normalBase) {
            float mult = 1f;
            if (Main.getGoodWorld && !Main.GameModeInfo.IsJourneyMode) {
                float m = Main.GameModeInfo.EnemyDamageMultiplier;
                mult = (m + 1f) / m;
            }
            return Math.Max(1, (int)Math.Round(normalBase * mult));
        }

        public bool ContactDamageActive() {
            if (Context == null || Context.Dying || InCinematic || Context.BlinkTimer > 0 || Context.NoContactTimer > 0) {
                return false;
            }
            if (Alpha < 0.6f || !OnPlane) {
                return false;
            }
            return Context.ContactWindow;
        }

        //带外隐藏悬停血条,避免画在未投影坐标上
        public override bool? DrawHealthBar(byte hbPosition, ref float scale, ref Vector2 position) {
            if (!OnPlane) {
                return false;
            }
            return null;
        }
        #endregion

        #region 掉落
        public override void BossLoot(ref int potionType) {
            potionType = ModContent.ItemType<VoidHealingPotion>();
        }

        public override void ModifyNPCLoot(NPCLoot npcLoot) {
            npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<VoidDestroyerBag>()));
            npcLoot.Add(new DropPerPlayerOnThePlayer(ModContent.ItemType<VoidHealingPotion>(), 1, 5, 15, new HiddenDropCondition()));

            LeadingConditionRule normalOnly = new LeadingConditionRule(new Conditions.NotExpert());
            normalOnly.OnSuccess(ItemDropRule.Common(ModContent.ItemType<DimBearing>(), 1, 15, 25));
            //四件武器各 80% 掉率
            normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<VoidMK2>(), 5, 1, 1, 4));
            normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<MatterDissociationSpear>(), 5, 1, 1, 4));
            normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<VoidElectricField>(), 5, 1, 1, 4));
            normalOnly.OnSuccess(new CommonDrop(ModContent.ItemType<VoidDroneRemote>(), 5, 1, 1, 4));
            npcLoot.Add(normalOnly);

            npcLoot.Add(ItemDropRule.ByCondition(new Conditions.IsMasterMode(), ModContent.ItemType<VoidDestroyerRelic>()));
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<VoidDestroyerTrophy>(), 10));
        }

        //恒真但隐藏图鉴条目
        private class HiddenDropCondition : IItemDropRuleCondition, IProvideItemConditionDescription
        {
            public bool CanDrop(DropAttemptInfo info) => true;
            public bool CanShowItemDropInUI() => false;
            public string GetConditionDescription() => null;
        }

        public override void OnKill() {
            bool firstKill = !EDownedBosses.downedVoidDestroyer;
            NPC.SetEventFlagCleared(ref EDownedBosses.downedVoidDestroyer, -1);
            if (firstKill) {
                VDAftermath.Announce();
            }
        }
        #endregion

        #region 死亡与消失
        //锁血直到死亡过场结束,预留客户端计时容差防止击杀包误救活
        public override bool CheckDead() {
            EnsureContext();
            if (Context.DeathPerformanceFinished) {
                return true;
            }
            if (Context.Dying && stateMachine?.CurrentState is VDDeathState death
                && death.Counter >= VDDirector.DeathDuration - VDDirector.DeathKillTolerance) {
                return true;
            }
            if (!Context.Dying) {
                Context.Dying = true;
                Context.BlinkTimer = 0;
                if (!VaultUtils.isClient && stateMachine != null && stateMachine.CurrentState is not VDDeathState) {
                    stateMachine.ChangeState(new VDDeathState());
                }
                NPC.netUpdate = true;
            }
            NPC.life = 1;
            NPC.dontTakeDamage = true;
            NPC.damage = 0;
            NPC.active = true;
            return false;
        }

        public override bool CheckActive() => false;
        #endregion

        #region 状态机装配
        private void EnsureContext() {
            Context ??= new VDStateContext {
                Npc = NPC,
                Owner = this,
            };
        }

        private void InitializeStateMachine() {
            EnsureContext();
            stateMachine = new NpcStateMachine<VDStateContext>(Context);

            //换态后客户端立即沿用新状态同步计时
            stateMachine.OnStateChanged += (_, next, _) => {
                if (VaultUtils.isClient && next is VDStateBase entered
                    && netMotion.TryTakeTiming(entered.StateId, out int timer, out int counter)) {
                    entered.AdoptNetTiming(timer, counter);
                }
            };

            //中途加入客户端从 ai[3] 恢复状态
            IVaultState<VDStateContext> initial = null;
            if (VaultUtils.isClient) {
                initial = VaultStateRegistry<VDStateContext>.Create((int)NPC.ai[3]);
            }
            stateMachine.SetInitialState(initial ?? new VDEntranceState());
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
                //客户端位置纠偏并应用同态同步计时
                netMotion.BeginFrame(NPC);
                if (stateMachine.CurrentState is VDStateBase adopting
                    && netMotion.TryTakeTiming(adopting.StateId, out int timer, out int counter)) {
                    adopting.AdoptNetTiming(timer, counter);
                }
            }

            NPC.damage = 0;
            FindTarget();
            UpdateContextFacts();
            EvaluateGlobalTransitions();

            if (Context.NoContactTimer > 0) {
                Context.NoContactTimer--;
            }
            Context.BeginFrameDefaults();
            stateMachine.Update();

            //闪现期间保留上一帧深度声明
            if (Context.BlinkTimer > 0 && stateMachine.CurrentState is VDStateBase cur && !cur.RunsDuringBlink) {
                Context.Depth = heldDepth;
            }
            else {
                heldDepth = Context.Depth;
            }

            if (Context.BlinkTimer > 0) {
                UpdateBlink();
            }
            else {
                ApplyDeclaredMovement();
            }
            ApplyTilt();

            NPC.damage = ContactDamageActive() ? NPC.defDamage : 0;
            //带外免伤且不可追击,避免视觉投影位置与判定脱节
            bool onPlane = OnPlane;
            NPC.dontTakeDamage = Context.Dying || !onPlane || InCinematic && CurrentStateIndex != VDStateIndex.ShieldUp && CurrentStateIndex != VDStateIndex.Despawn;
            NPC.chaseable = onPlane && !Context.Dying;

            UpdateArena();
            UpdateVisualState();
            FocusCamera();

            if (client) {
                netMotion.EndFrame(NPC);
            }
            else if (Main.GameUpdateCount % CEBossNetMotion.HeartbeatFrames == 0) {
                //慢频保底心跳同步
                NPC.netUpdate = true;
            }
        }

        private void FindTarget() {
            if (NPC.target < 0 || NPC.target >= Main.maxPlayers || !Main.player[NPC.target].active || Main.player[NPC.target].dead) {
                NPC.TargetClosest(false);
            }
            targetPlayer = Main.player[NPC.target];
        }

        private void UpdateContextFacts() {
            Context.Npc = NPC;
            Context.Owner = this;
            Context.Target = targetPlayer;
            Context.TargetValid = NPC.HasValidTarget && targetPlayer != null && targetPlayer.active && !targetPlayer.dead
                && NPC.Distance(targetPlayer.Center) <= VDDirector.MaxFindDistance;
        }

        //服务端全局转态:死亡/脱战/转阶段,过场中不打断
        private void EvaluateGlobalTransitions() {
            if (VaultUtils.isClient || stateMachine?.CurrentState == null) {
                return;
            }
            if (Context.Dying) {
                if (stateMachine.CurrentState is not VDDeathState) {
                    stateMachine.ChangeState(new VDDeathState());
                }
                return;
            }
            IVaultState<VDStateContext> current = stateMachine.CurrentState;
            if (current is VDEntranceState or VDTransformState or VDShieldUpState or VDDespawnState or VDDeathState) {
                return;
            }

            if (!Context.TargetValid) {
                stateMachine.ChangeState(new VDDespawnState());
                return;
            }

            //75%:变形展翼
            if (Context.Phase == 1 && NPC.life <= NPC.lifeMax * VDDirector.Phase2LifeRatio) {
                stateMachine.ChangeState(new VDTransformState());
                return;
            }
            //30%:护盾展开连接段
            if (Context.Phase == 2 && NPC.life <= NPC.lifeMax * VDDirector.Phase3LifeRatio) {
                stateMachine.ChangeState(new VDShieldUpState());
            }
        }
        #endregion

        #region 运动落地
        private void ApplyDeclaredMovement() {
            switch (Context.Mode) {
                case VDMoveMode.HoverTo:
                    HoverTo(Context.MoveTarget, Context.MoveSpeed, Context.Accel, Context.SlowRadius);
                    break;
                case VDMoveMode.HoldRelative:
                    if (Context.TargetValid) {
                        HoldRelative(Context.HoldOffset, Context.Stiffness, Context.Accel, Context.MoveSpeed);
                    }
                    else {
                        NPC.velocity *= 0.9f;
                    }
                    break;
                case VDMoveMode.Direct:
                    break;
                default:
                    NPC.velocity *= 0.9f;
                    if (NPC.velocity.LengthSquared() < 0.01f) {
                        NPC.velocity = Vector2.Zero;
                    }
                    break;
            }
        }

        private void HoverTo(Vector2 dest, float maxSpeed, float accel, float slowRadius) {
            Vector2 diff = dest - NPC.Center;
            float dist = diff.Length();
            Vector2 desired = Vector2.Zero;
            if (dist > 1f) {
                desired = diff / dist * Math.Min(maxSpeed, dist / slowRadius * maxSpeed);
            }
            NPC.velocity = Vector2.Lerp(NPC.velocity, desired, accel);
        }

        private void HoldRelative(Vector2 offset, float stiffness, float lerp, float maxSpeed) {
            Vector2 desiredPos = targetPlayer.Center + offset;
            Vector2 want = targetPlayer.velocity + (desiredPos - NPC.Center) * stiffness;
            if (want.Length() > maxSpeed) {
                want = want.SafeNormalize(Vector2.Zero) * maxSpeed;
            }
            NPC.velocity = Vector2.Lerp(NPC.velocity, want, lerp);
        }

        private void ApplyTilt() {
            float target = float.IsNaN(Context.TiltOverride)
                ? MathHelper.Clamp(NPC.velocity.X * 0.012f, -0.25f, 0.25f)
                : Context.TiltOverride;
            NPC.rotation = MathHelper.Lerp(NPC.rotation, target, 0.1f);
        }
        #endregion

        #region 切技闪现
        /// <summary>闪现到 destination:前半淡出、过半换位、后半淡入并附带无接触宽限</summary>
        public void StartBlink(Vector2 destination) {
            Context.AnchorPos = destination;
            Context.BlinkTimer = VDDirector.BlinkDuration;
            Context.NoContactTimer = VDDirector.PostTeleportGrace + VDDirector.BlinkDuration;
            NPC.velocity = Vector2.Zero;
            if (!Main.dedServ) {
                Vector2 shown = ProjectedCenter;
                VDVfx.Sound("vbdisapear", 1f, shown, 3);
                VDVfx.BlinkBurst(shown);
            }
            if (!VaultUtils.isClient) {
                NPC.netUpdate = true;
            }
        }

        /// <summary>立即把深度对齐到 z</summary>
        public void SnapDepth(float z) {
            Depth = z;
            heldDepth = z;
            if (Context != null) {
                Context.Depth = z;
            }
        }

        private void UpdateBlink() {
            Context.BlinkTimer--;
            NPC.velocity = Vector2.Zero;
            int half = VDDirector.BlinkDuration / 2;
            if (Context.BlinkTimer <= half) {
                //后半段幂等对齐锚点,防收包晚一帧漏换位
                if (Context.BlinkTimer == half && !Main.dedServ) {
                    Vector2 shown = VDDepth.Project(Context.AnchorPos, Depth);
                    VDVfx.Sound("vbapear", 1f, shown, 3);
                    VDVfx.BlinkBurst(shown);
                }
                if (NPC.Center != Context.AnchorPos) {
                    NPC.Center = Context.AnchorPos;
                    netMotion.ForgetPrediction();
                }
                Alpha = 1f - Context.BlinkTimer / (float)half;
            }
            else {
                Alpha = (Context.BlinkTimer - half) / (float)half;
            }
            DrawScale = 0.7f + 0.3f * Alpha;
        }
        #endregion

        #region 限制圈
        //80 格限制圈仅在判定带内跟随本体,各客户端只拉本地玩家
        private void UpdateArena() {
            if (!arenaCenterSet) {
                arenaCenter = NPC.Center;
                arenaCenterSet = true;
            }
            else if (OnPlane) {
                arenaCenter = Vector2.Lerp(arenaCenter, NPC.Center, 0.2f);
            }
            if (Main.dedServ || !Context.ArenaActive || Context.Dying) {
                return;
            }
            Player player = Main.LocalPlayer;
            if (!player.active || player.dead) {
                return;
            }
            Vector2 toCenter = arenaCenter - player.Center;
            float dist = toCenter.Length();
            if (dist <= VDDirector.ArenaRadius) {
                return;
            }
            Vector2 dir = toCenter / dist;
            float excess = dist - VDDirector.ArenaRadius;
            float pull = MathHelper.Clamp(VDDirector.ArenaPullBase + excess / 400f * VDDirector.ArenaPullPer400, VDDirector.ArenaPullBase, VDDirector.ArenaPullMax);
            player.velocity += dir * pull;
            float along = Vector2.Dot(player.velocity, dir);
            if (along > VDDirector.ArenaInwardSpeedCap) {
                player.velocity -= dir * (along - VDDirector.ArenaInwardSpeedCap);
            }
            player.AddBuff(ModContent.BuffType<VoidTouch>(), 5);
        }
        #endregion

        #region 视觉推导
        private void UpdateVisualState() {
            if (Context.BlinkTimer <= 0) {
                if (!float.IsNaN(Context.AlphaDeclared)) {
                    Alpha = Context.AlphaDeclared;
                    DrawScale = Context.DrawScaleDeclared;
                }
                else {
                    Alpha = MathHelper.Lerp(Alpha, 1f, 0.15f);
                    DrawScale = MathHelper.Lerp(DrawScale, 1f, 0.15f);
                }
            }
            Depth = MathHelper.Lerp(Depth, Context.Depth, VDDirector.DepthTrack);
            if (Math.Abs(Depth) < 0.004f) {
                Depth = 0f;
            }
            WingAlpha = MathHelper.Lerp(WingAlpha, Context.WingsVisible ? 1f : 0f, 0.05f);
            WingExpand = Math.Max(WingExpand * 0.94f, Context.WingPulse);
            WingRotation += 0.018f + WingExpand * 0.02f;
            ShieldAlpha = MathHelper.Lerp(ShieldAlpha, Context.ShieldVisible ? 1f : 0f, 0.04f);
            CoreColor = Color.Lerp(CoreColor, Context.CoreColorTarget, 0.06f);
            CoreGlow = Context.CoreGlow;

            float active = MathHelper.Clamp(Math.Max(Context.RimCharge, CoreGlow * VDDirector.RimFromCoreGlow), 0f, 1f);
            RimActive = MathHelper.Lerp(RimActive, active, VDDirector.RimTrack);
            float breath = 1f + VDDirector.RimBreathAmp * MathF.Sin(Main.GlobalTimeWrappedHourly * VDDirector.RimBreathSpeed + NPC.whoAmI);
            float rimTarget = Math.Max(VDDirector.RimIdle(Context.Phase) * breath, active);
            RimGlow = MathHelper.Lerp(RimGlow, MathHelper.Clamp(rimTarget, 0f, 1f), VDDirector.RimTrack);
            RimFlash = Math.Max(RimFlash * VDDirector.RimFlashFall, Context.RimFlash);
            if (RimFlash < 0.02f) {
                RimFlash = 0f;
            }
            RimSuppress = MathHelper.Lerp(RimSuppress, Context.RimSuppress, VDDirector.RimSuppressTrack);
            RimColor = Color.Lerp(RimColor, Context.RimColorTarget, VDDirector.RimColorTrack);
            RimHotColor = Color.Lerp(RimHotColor, VDDirector.RimHeatColorFor(CurrentStateIndex), VDDirector.RimColorTrack);

            if (Main.dedServ) {
                return;
            }

            //描边噪声按风格累加并折回 [0,1),保持换风格时图样连续
            VDRimStyle rimStyle = VDDirector.RimStyleFor(CurrentStateIndex);
            float radialStep = rimStyle == VDRimStyle.Collapse ? -VDDirector.RimCollapseInSpeed : VDDirector.RimRadialSpeed;
            RimRadialScroll = Wrap01(RimRadialScroll + radialStep / 60f);
            Vector2 dirStep = VDDirector.RimNoiseScroll;
            if (rimStyle == VDRimStyle.Streak && NPC.velocity.LengthSquared() > 1f) {
                dirStep += (-NPC.velocity).SafeNormalize(Vector2.Zero).RotatedBy(-NPC.rotation) * VDDirector.RimStreakScrollSpeed;
            }
            RimDirScroll = new Vector2(Wrap01(RimDirScroll.X + dirStep.X / 60f), Wrap01(RimDirScroll.Y + dirStep.Y / 60f));

            VDSkyDrive.Report(SkyIntensity(), Context.Phase, VDDepth.Project(NPC.Center, Depth), CoreGlow);

            //绘制层抖动
            if (Context.ShakeStrength > 0.02f) {
                CEBossNetMotion.DrawShake(NPC, new Vector2(
                    MathF.Sin(Main.GlobalTimeWrappedHourly * 61f + NPC.whoAmI),
                    MathF.Cos(Main.GlobalTimeWrappedHourly * 47f + NPC.whoAmI * 1.7f)) * (5f * Context.ShakeStrength));
            }

            //二阶段底部火焰粒子
            if (WingAlpha > 0.5f && Alpha > 0.5f && Main.GameUpdateCount % 2 == 0) {
                Vector2 pos = NPC.Center + new Vector2(Main.rand.NextFloat(-28f, 28f), 34f) * DrawScale;
                Vector2 vel = new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), Main.rand.NextFloat(2.5f, 5.5f)) + NPC.velocity * 0.3f;
                VDVfx.VoidPuff(pos, vel, Main.rand.NextFloat(0.9f, 1.5f), 0.65f);
                if (Main.rand.NextBool(3)) {
                    VDVfx.SparkBurst(pos, new Color(230, 120, 255), 1, 2f, 4f, 16, 0.4f, 0.7f);
                }
            }
        }

        private static float Wrap01(float v) => v - MathF.Floor(v);

        //天幕强度:出场 90 帧渐入,死亡/撤离渐出,其余满值
        private float SkyIntensity() {
            if (stateMachine?.CurrentState is not VDStateBase state) {
                return 1f;
            }
            switch (CurrentStateIndex) {
                case VDStateIndex.Entrance:
                    return MathHelper.Clamp(state.Timer / (float)VDDirector.SkyEntranceFadeFrames, 0f, 1f);
                case VDStateIndex.Death:
                    return 1f - MathHelper.Clamp((state.Timer - VDDirector.SkyDeathFadeStart) / (float)(VDDirector.SkyDeathFadeEnd - VDDirector.SkyDeathFadeStart), 0f, 1f);
                case VDStateIndex.Despawn:
                    return 1f - MathHelper.Clamp(state.Timer / (float)VDDirector.SkyDespawnFadeFrames, 0f, 1f);
                default:
                    return 1f;
            }
        }

        private void FocusCamera() {
            if (Main.dedServ || float.IsNaN(Context.CameraFocus.X) || Context.CameraShift <= 0f) {
                return;
            }
            Player lp = Main.LocalPlayer;
            if (!lp.active || lp.dead || lp.Distance(Context.CameraFocus) > 2400f) {
                return;
            }
            var ep = lp.Entropy();
            ep.screenShift = Context.CameraShift;
            ep.screenPos = Context.CameraFocus;
        }
        #endregion

        #region 同步
        public override void SendExtraAI(BinaryWriter writer) {
            EnsureContext();
            int stateId = (int)NPC.ai[3];
            int timer = 0;
            int counter = 0;
            if (stateMachine?.CurrentState is VDStateBase state) {
                stateId = state.StateId;
                timer = state.Timer;
                counter = state.Counter;
            }
            CEBossNetMotion.WriteTiming(writer, stateId, timer, counter);

            writer.WriteVector2(Context.AnchorPos);
            writer.Write((byte)Context.CornerIndex);
            writer.Write((sbyte)Context.SideDir);
            writer.Write(Context.RandCount);
            for (int i = 0; i < Context.RolledAngles.Length; i++) {
                writer.Write(Context.RolledAngles[i]);
            }
            for (int i = 0; i < Context.RolledPoints.Length; i++) {
                writer.WriteVector2(Context.RolledPoints[i]);
            }
            writer.Write(Context.BlinkTimer);
            writer.Write(Context.NoContactTimer);
            writer.Write(Context.AttackIndex);
            writer.Write(Context.ForcedNextState);
            writer.Write(Context.PendingState);
            for (int i = 0; i < Context.RecentHistory.Length; i++) {
                writer.Write((sbyte)Context.RecentHistory[i]);
            }
            writer.Write((byte)Context.LastFamily);
            writer.Write(Context.DamageReduction);
            writer.Write(Context.Dying);
            writer.Write(Context.DeathPerformanceFinished);
            writer.Write(Context.ImpactFrameUsed);
            writer.Write(NPC.dontTakeDamage);
        }

        public override void ReceiveExtraAI(BinaryReader reader) {
            EnsureContext();
            int localStateId = -1;
            int localTimer = 0;
            if (stateMachine?.CurrentState is VDStateBase state) {
                localStateId = state.StateId;
                localTimer = state.Timer;
            }
            netMotion.ReceiveTiming(reader, NPC, localStateId, localTimer);

            Context.AnchorPos = reader.ReadVector2();
            Context.CornerIndex = reader.ReadByte();
            Context.SideDir = reader.ReadSByte();
            Context.RandCount = reader.ReadInt32();
            for (int i = 0; i < Context.RolledAngles.Length; i++) {
                Context.RolledAngles[i] = reader.ReadSingle();
            }
            for (int i = 0; i < Context.RolledPoints.Length; i++) {
                Context.RolledPoints[i] = reader.ReadVector2();
            }
            int packetBlink = reader.ReadInt32();
            Context.NoContactTimer = reader.ReadInt32();
            Context.AttackIndex = reader.ReadInt32();
            Context.ForcedNextState = reader.ReadInt32();
            Context.PendingState = reader.ReadInt32();
            for (int i = 0; i < Context.RecentHistory.Length; i++) {
                Context.RecentHistory[i] = reader.ReadSByte();
            }
            Context.LastFamily = (VDAttackFamily)reader.ReadByte();
            Context.DamageReduction = reader.ReadSingle();
            Context.Dying = reader.ReadBoolean();
            Context.DeathPerformanceFinished = reader.ReadBoolean();
            Context.ImpactFrameUsed = reader.ReadBoolean();
            NPC.dontTakeDamage = reader.ReadBoolean();

            //闪现计时带容差同步,防跳过或重放换位帧
            int prev = Context.BlinkTimer;
            Context.BlinkTimer = CEBossNetMotion.AdoptTimer(Context.BlinkTimer, packetBlink);
            //客户端补放旧位置消失特效
            if (prev <= 0 && Context.BlinkTimer > VDDirector.BlinkDuration / 2 && !Main.dedServ) {
                Vector2 shown = ProjectedCenter;
                VDVfx.Sound("vbdisapear", 1f, shown, 3);
                VDVfx.BlinkBurst(shown);
            }
            NPC.netOffset = Vector2.Zero;
        }
        #endregion
    }
}
