using CalamityEntropy.Common;
using CalamityEntropy.Content.Buffs;
using CalamityEntropy.Content.Items.Potions;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.NPCs.VoidSlime.States;
using CalamityEntropy.Core.AI;
using InnoVault;
using InnoVault.StateMachines;
using System;
using System.IO;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.VoidSlime
{
    /// <summary>
    /// 虚空史莱姆,星冕召出的深空史莱姆,InnoVault 状态机宿主;一个 NPC 走完虚空史莱姆、史莱姆归墟、奇点史莱姆、死兆星四种形态
    /// 状态号写 ai[3],形态写 ai[2];状态只写声明,宿主统一落地运动、判定、限制圈和表现
    /// 转移、弹幕、锁向只在权威端,计时和事实随 SendExtraAI 过线;它不受重力也不碰物块,"站在空气上"就是停在声明的高度
    /// </summary>
    [AutoloadBossHead]
    public partial class VoidSlime : ModNPC
    {
        private const string LocalizationRoot = "Mods.CalamityEntropy.NPCs.VoidSlime.";

        private NpcStateMachine<VSlimeStateContext> stateMachine;
        public VSlimeStateContext Context { get; private set; }
        private readonly CEBossNetMotion netMotion = new();
        private Player targetPlayer;
        private int musicSlot;
        /// <summary>开打时各端记下的时刻,存活期间每帧钉回去</summary>
        private double frozenTime = -1;
        private bool frozenDay;
        private static int headSingularity = -1;
        private static int headDeathStar = -1;

        public VSlimeStateIndex CurrentStateIndex => (VSlimeStateIndex)(int)NPC.ai[3];
        public int Phase => Context?.Phase ?? Math.Max(1, (int)NPC.ai[2]);
        /// <summary>当前状态的 Timer,绘制按它算环绕物的相位,和权威端生成弹幕用的是同一个钟</summary>
        public int StateTimer => stateMachine?.CurrentState is VSlimeStateBase state ? state.Timer : 0;
        /// <summary>ftw 里整体缩到彩虹史莱姆那么大</summary>
        public static float SizeScale => Main.getGoodWorld ? VSlimeDirector.FtwScale : 1f;

        #region 定义
        public override void Load() {
            string path = "CalamityEntropy/Content/NPCs/VoidSlime/VoidSlime_Head_";
            headSingularity = Mod.AddBossHeadTexture(path + "Singularity");
            headDeathStar = Mod.AddBossHeadTexture(path + "DeathStar");
        }

        public override void SetStaticDefaults() {
            Main.npcFrameCount[NPC.type] = 1;
            NPCID.Sets.MustAlwaysDraw[NPC.type] = true;
            NPCID.Sets.BossBestiaryPriority.Add(Type);
            NPCID.Sets.MPAllowedEnemies[Type] = true;
            //下砸、传送和对撞都在 30px/f 以上,原版 netOffset 平滑会叠成锯齿
            NPCID.Sets.NoMultiplayerSmoothingByType[Type] = true;
            NPCID.Sets.TrailCacheLength[Type] = 10;
            NPCID.Sets.TrailingMode[Type] = 3;
            NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.Confused] = true;
            NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.Poisoned] = true;
            NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.Venom] = true;
            NPCID.Sets.SpecificDebuffImmunity[Type][ModContent.BuffType<VoidFire>()] = true;
            NPCID.Sets.NPCBestiaryDrawOffset[Type] = new NPCID.Sets.NPCBestiaryDrawModifiers() {
                CustomTexturePath = "CalamityEntropy/Assets/BCL/VoidSlime",
                Scale = 0.6f,
                PortraitScale = 0.8f,
                PortraitPositionXOverride = 0,
                PortraitPositionYOverride = 0
            };
        }

        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[]
            {
                BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Biomes.Sky,
                new FlavorTextBestiaryInfoElement("Mods.CalamityEntropy.VoidSlimeBestiary")
            });
        }

        public override void SetDefaults() {
            NPC.boss = true;
            NPC.aiStyle = -1;
            Vector2 size = VSlimeDirector.BodySize * SizeScale;
            NPC.width = (int)size.X;
            NPC.height = (int)size.Y;
            NPC.damage = VSlimeDirector.ContactNormal;
            NPC.defense = VSlimeDirector.Defense;
            NPC.lifeMax = VSlimeDirector.LifeNormal;
            NPC.knockBackResist = 0f;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.netAlways = true;
            NPC.npcSlots = 15f;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = null;
            NPC.value = 0f;
            if (!Main.dedServ) {
                //专属曲还没入库时先借巡游者的曲子,文件放进 Assets/Sounds/Music/VoidSlimeBoss 就自动切过去
                musicSlot = MusicLoader.MusicExists(Mod, "Assets/Sounds/Music/VoidSlimeBoss")
                    ? MusicLoader.GetMusicSlot(Mod, "Assets/Sounds/Music/VoidSlimeBoss")
                    : MusicLoader.GetMusicSlot(Mod, "Assets/Sounds/Music/CruiserBoss");
                Music = musicSlot;
            }
        }

        /// <summary>血量与接触伤害三档都不是 1 / 2 / 3 倍,按难度覆写;多人加成照原版的 balance 与 bossAdjustment 另乘</summary>
        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) {
            if (Main.GameModeInfo.IsJourneyMode) {
                return;
            }
            int life = Main.masterMode ? VSlimeDirector.LifeMaster : Main.expertMode ? VSlimeDirector.LifeExpert : VSlimeDirector.LifeNormal;
            NPC.lifeMax = (int)Math.Round(life * balance * bossAdjustment);
            NPC.damage = ScaledContact();
        }

        /// <summary>本体三档接触伤害,ftw 另乘原版对敌人伤害的加成比例</summary>
        private static int ScaledContact() {
            int contact = Main.masterMode ? VSlimeDirector.ContactMaster : Main.expertMode ? VSlimeDirector.ContactExpert : VSlimeDirector.ContactNormal;
            return (int)Math.Round(contact * FtwFactor());
        }

        private static float FtwFactor() {
            if (!Main.getGoodWorld || Main.GameModeInfo.IsJourneyMode) {
                return 1f;
            }
            float m = Main.GameModeInfo.EnemyDamageMultiplier;
            return (m + 1f) / m;
        }

        public override void OnSpawn(IEntitySource source) {
            EnsureContext();
            //召唤物走 SpawnOnPlayer,把流星的起点挪到召唤者斜上方的高空
            if (source is EntitySource_BossSpawn bossSpawn && bossSpawn.Target is Player summoner) {
                NPC.target = summoner.whoAmI;
                Context.SideDir = Main.rand.NextBool() ? 1 : -1;
                NPC.Center = summoner.Center + new Vector2(Context.SideDir * VSlimeDirector.EntranceMeteorSide, -VSlimeDirector.EntranceMeteorHeight);
                Context.LockedPoint = summoner.Center + new Vector2(-Context.SideDir * VSlimeDirector.EntranceLandSide, 0f);
            }
            else {
                NPC.TargetClosest(false);
                Context.LockedPoint = NPC.Center + new Vector2(0f, VSlimeDirector.EntranceMeteorHeight);
            }
            Context.LeapFrom = NPC.Center;
            NPC.velocity = Vector2.Zero;
            NPC.ai[3] = (int)VSlimeStateIndex.Entrance;
            NPC.ai[2] = VSlimeForm.Void;
            NPC.dontTakeDamage = true;
            NPC.damage = 0;
            NPC.netUpdate = true;
        }

        public override bool CheckActive() => false;

        /// <summary>归墟、奇点、死兆星各有自己的名字,ftw 的死兆星叫宇宙之卵;尾杀结算时换回本名,击败公告报的是虚空史莱姆</summary>
        public override void ModifyTypeName(ref string typeName) {
            if (Context != null && Context.DeathFinished) {
                return;
            }
            switch ((int)NPC.ai[2]) {
                case VSlimeForm.Maelstrom:
                    typeName = Language.GetTextValue(LocalizationRoot + "FormNames.Maelstrom");
                    break;
                case VSlimeForm.Singularity:
                    typeName = Language.GetTextValue(LocalizationRoot + "FormNames.Singularity");
                    break;
                case VSlimeForm.DeathStar:
                    typeName = Language.GetTextValue(LocalizationRoot + (Main.getGoodWorld ? "FormNames.CosmicEgg" : "FormNames.DeathStar"));
                    break;
            }
        }

        public override void BossHeadSlot(ref int index) {
            if (Alpha * blinkAlpha < 0.2f) {
                index = -1;
                return;
            }
            switch ((int)NPC.ai[2]) {
                case VSlimeForm.Maelstrom:
                case VSlimeForm.Singularity:
                    index = headSingularity;
                    break;
                case VSlimeForm.DeathStar:
                    index = headDeathStar;
                    break;
            }
        }
        #endregion

        #region 承伤与判定
        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers) {
            modifiers.FinalDamage *= 1f - VSlimeDirector.DamageReduction;
        }

        /// <summary>死兆星的受击判定是半径 6 格的圆,弹幕按判定框与圆相交来认;判定框本身是外接方框,近战照方框算</summary>
        public override bool? CanBeHitByProjectile(Projectile projectile) {
            if (Phase >= VSlimeForm.DeathStar && !CircleHits(NPC.Center, VSlimeDirector.DeathStarHitRadius * SizeScale, projectile.Hitbox)) {
                return false;
            }
            return null;
        }

        public override bool CanHitPlayer(Player target, ref int cooldownSlot) {
            cooldownSlot = ImmunityCooldownID.Bosses;
            return ContactDamageActive();
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo) {
            target.AddDebuffFixed(ModContent.BuffType<VoidFire>(), VSlimeDirector.VoidFireFrames);
        }

        /// <summary>演出、传送、落地宽限和状态声明 NoContact 期间一律没有接触伤害</summary>
        public bool ContactDamageActive() {
            if (Context == null || Context.Dying || Context.NoContact || Context.BlinkTimer > 0 || Context.NoContactTimer > 0) {
                return false;
            }
            if (Context.Invulnerable && Context.ContactBase <= 0) {
                return false;
            }
            return Alpha * blinkAlpha > 0.5f;
        }

        /// <summary>
        /// 接触判定的形状和倍率:状态声明了圆形判定就按圆算,否则用略收窄的本体框
        /// 声明了 ContactBase 的(归墟漩涡等)按弹幕倍率换算:基础伤害 × 2 × 难度倍率,再除以本体当前的接触伤害得到乘数
        /// </summary>
        public override bool ModifyCollisionData(Rectangle victimHitbox, ref int immunityCooldownSlot, ref MultipliableFloat damageMultiplier, ref Rectangle npcHitbox) {
            if (Context == null) {
                return true;
            }
            if (Context.ContactBase > 0 && NPC.damage > 0) {
                float mode = Main.masterMode ? 3f : Main.expertMode ? 2f : 1f;
                damageMultiplier *= Context.ContactBase * 2f * mode * FtwFactor() / NPC.damage;
            }
            if (Context.HazardRadius > 0f) {
                npcHitbox = CircleHits(NPC.Center, Context.HazardRadius, victimHitbox) ? victimHitbox : Rectangle.Empty;
            }
            else {
                //史莱姆贴图四角是圆的,判定框左右各收 14,上沿收 12
                int sx = (int)(14 * SizeScale);
                int sy = (int)(12 * SizeScale);
                npcHitbox = new Rectangle(npcHitbox.X + sx, npcHitbox.Y + sy, Math.Max(2, npcHitbox.Width - sx * 2), Math.Max(2, npcHitbox.Height - sy));
            }
            return true;
        }

        public static bool CircleHits(Vector2 center, float radius, Rectangle target) {
            Vector2 nearest = new Vector2(
                MathHelper.Clamp(center.X, target.Left, target.Right),
                MathHelper.Clamp(center.Y, target.Top, target.Bottom));
            return Vector2.DistanceSquared(center, nearest) <= radius * radius;
        }

        /// <summary>
        /// 基础伤害转成弹幕 damage 字段,难度倍率由原版命中结算乘
        /// ftw 世界本体接触伤害多乘 (倍率 + 1) / 倍率,弹幕补同一比例
        /// </summary>
        public static int ProjDamage(int baseDamage) => Math.Max(1, (int)Math.Round(baseDamage * FtwFactor()));

        public override void HitEffect(NPC.HitInfo hit) {
            if (Main.dedServ) {
                return;
            }
            //受击时果冻抖一下,强度按伤害占比,纯表现
            KickSpring(MathHelper.Clamp(hit.Damage / (float)Math.Max(1, NPC.lifeMax) * 900f, 0.05f, 0.28f));
        }
        #endregion

        #region 死亡
        /// <summary>
        /// 尾杀没放完一律锁在 1 血:一阶段与二阶段的转阶段线在血量归零之前就会触发;死兆星归零时进尾杀
        /// 客户端计时可能落后几帧,留容差免得收到击杀包时把自己救活
        /// </summary>
        public override bool CheckDead() {
            EnsureContext();
            if (Context.DeathFinished) {
                return true;
            }
            if (Phase >= VSlimeForm.DeathStar && !Context.Dying) {
                Context.Dying = true;
                if (!VaultUtils.isClient && stateMachine != null && stateMachine.CurrentState is not VSlimeFinaleState) {
                    stateMachine.ChangeState(new VSlimeFinaleState());
                }
            }
            NPC.life = 1;
            NPC.dontTakeDamage = true;
            NPC.active = true;
            if (!VaultUtils.isClient) {
                NPC.netUpdate = true;
            }
            return false;
        }

        public override void BossLoot(ref int potionType) {
            potionType = ModContent.ItemType<VoidHealingPotion>();
        }

        public override void OnKill() {
            bool first = !EDownedBosses.downedVoidSlime;
            NPC.SetEventFlagCleared(ref EDownedBosses.downedVoidSlime, -1);
            if (first) {
                VSlimeDeathText.AnnounceBlessing();
            }
        }
        #endregion

        #region 状态机装配
        private void EnsureContext() {
            Context ??= new VSlimeStateContext();
            Context.Npc = NPC;
            Context.Owner = this;
        }

        private void InitializeStateMachine() {
            EnsureContext();
            if (NPC.ai[2] < 1f) {
                NPC.ai[2] = VSlimeForm.Void;
            }
            stateMachine = new NpcStateMachine<VSlimeStateContext>(Context);
            CEBossHost.HookStateSwapAdoption(netMotion, stateMachine);

            //中途加入的客户端从 ai[3] 恢复当前状态
            IVaultState<VSlimeStateContext> initial = null;
            if (VaultUtils.isClient) {
                initial = VaultStateRegistry<VSlimeStateContext>.Create((int)NPC.ai[3]);
            }
            stateMachine.SetInitialState(initial ?? new VSlimeEntranceState());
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

            FreezeTime();
            FindTarget();
            Context.Target = targetPlayer;
            Context.TargetValid = NPC.HasValidTarget && targetPlayer != null && targetPlayer.active && !targetPlayer.dead
                && NPC.Distance(targetPlayer.Center) <= VSlimeDirector.MaxFindDistance;
            EvaluateGlobalTransitions();

            if (Context.NoContactTimer > 0) {
                Context.NoContactTimer--;
            }
            Context.BeginFrameDefaults();
            stateMachine.Update();

            if (Context.BlinkTimer > 0) {
                UpdateBlink();
            }
            else {
                blinkAlpha = MathHelper.Lerp(blinkAlpha, 1f, 0.3f);
                ApplyDeclaredMovement();
            }
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            UpdateHitbox();
            UpdateArena();

            NPC.damage = ContactDamageActive() ? ScaledContact() : 0;
            NPC.dontTakeDamage = Context.Dying || Context.Invulnerable;
            NPC.defense = VSlimeDirector.Defense;
            UpdateVisualState();

            if (client) {
                netMotion.EndFrame(NPC);
            }
            else {
                CEBossHost.Heartbeat(NPC);
            }
        }

        /// <summary>存活期间时间静止:各端记下开打时的时刻,每帧钉回去</summary>
        private void FreezeTime() {
            if (frozenTime < 0) {
                frozenTime = Main.time;
                frozenDay = Main.dayTime;
            }
            Main.time = frozenTime;
            Main.dayTime = frozenDay;
        }

        private void FindTarget() {
            if (NPC.target < 0 || NPC.target >= Main.maxPlayers || !Main.player[NPC.target].active || Main.player[NPC.target].dead) {
                NPC.TargetClosest(false);
            }
            targetPlayer = Main.player[NPC.target];
        }

        /// <summary>全局转移只在权威端:尾杀、脱战、两次转阶段,演出态不打断</summary>
        private void EvaluateGlobalTransitions() {
            if (VaultUtils.isClient || stateMachine?.CurrentState == null) {
                return;
            }
            IVaultState<VSlimeStateContext> current = stateMachine.CurrentState;
            if (Context.Dying) {
                if (current is not VSlimeFinaleState) {
                    stateMachine.ChangeState(new VSlimeFinaleState());
                }
                return;
            }
            if (current is VSlimeEntranceState or VSlimeMaelstromShiftState or VSlimeCollapseShiftState or VSlimeDespawnState or VSlimeFinaleState) {
                return;
            }
            if (!Context.TargetValid) {
                stateMachine.ChangeState(new VSlimeDespawnState());
                return;
            }
            if (Context.Phase == VSlimeForm.Void && NPC.life <= NPC.lifeMax * VSlimeDirector.MaelstromLifeRatio) {
                stateMachine.ChangeState(new VSlimeMaelstromShiftState());
            }
            else if (Context.Phase == VSlimeForm.Singularity && NPC.life <= NPC.lifeMax * VSlimeDirector.CollapseLifeRatio) {
                stateMachine.ChangeState(new VSlimeCollapseShiftState());
            }
        }
        #endregion

        #region 运动落地
        /// <summary>把状态声明的运动模式落到速度上,未声明一律指数刹停</summary>
        private void ApplyDeclaredMovement() {
            switch (Context.Mode) {
                case VSlimeMoveMode.HoverTo: {
                    Vector2 diff = Context.MoveTarget - NPC.Center;
                    float dist = diff.Length();
                    Vector2 desired = Vector2.Zero;
                    if (dist > 1f) {
                        desired = diff / dist * Math.Min(Context.MoveSpeed, dist / Context.SlowRadius * Context.MoveSpeed);
                    }
                    NPC.velocity = Vector2.Lerp(NPC.velocity, desired, Context.Accel);
                    break;
                }
                case VSlimeMoveMode.Orbit:
                    ApplyOrbit();
                    break;
                case VSlimeMoveMode.Direct:
                    break;
                default:
                    NPC.velocity *= 0.9f;
                    if (NPC.velocity.LengthSquared() < 0.01f) {
                        NPC.velocity = Vector2.Zero;
                    }
                    break;
            }
        }

        /// <summary>
        /// 绕玩家画弧:以玩家为圆心,本体的方位角每帧最多朝目标方位转 OrbitTurn,半径朝目标半径收拢
        /// 由此得到这一帧想去的点,速度朝它带惯性地追;玩家无效时退回直飞
        /// </summary>
        private void ApplyOrbit() {
            Vector2 dest = Context.MoveTarget;
            if (!Context.TargetValid) {
                Vector2 straight = dest - NPC.Center;
                NPC.velocity = Vector2.Lerp(NPC.velocity, straight.SafeNormalize(Vector2.Zero) * Math.Min(Context.MoveSpeed, straight.Length() * 0.1f), 0.1f);
                return;
            }
            Vector2 pivot = targetPlayer.Center;
            Vector2 from = NPC.Center - pivot;
            Vector2 to = dest - pivot;
            float fromAngle = from.ToRotation();
            float turn = MathHelper.Clamp(MathHelper.WrapAngle(to.ToRotation() - fromAngle), -VSlimeDirector.OrbitTurn, VSlimeDirector.OrbitTurn);
            float radius = MathHelper.Lerp(from.Length(), to.Length(), 0.08f);
            Vector2 step = pivot + (fromAngle + turn).ToRotationVector2() * radius;
            //离目标近了就直接收进去,不在终点附近来回绕
            if (Vector2.Distance(NPC.Center, dest) < 90f) {
                step = Vector2.Lerp(step, dest, 0.5f);
            }
            Vector2 want = step - NPC.Center + targetPlayer.velocity;
            if (want.Length() > Context.MoveSpeed) {
                want = want.SafeNormalize(Vector2.Zero) * Context.MoveSpeed;
            }
            NPC.velocity = Vector2.Lerp(NPC.velocity, want, 0.16f);
        }

        /// <summary>受击判定框朝状态声明的边长逐帧靠近,中心不动;死兆星换成半径 6 格圆的外接方框</summary>
        private void UpdateHitbox() {
            Vector2 target = Context.HitboxTarget;
            if (target == Vector2.Zero) {
                target = Phase >= VSlimeForm.DeathStar ? new Vector2(VSlimeDirector.DeathStarHitRadius * 2f) : VSlimeDirector.BodySize;
            }
            target *= SizeScale;
            int width = (int)MoveToward(NPC.width, target.X, VSlimeDirector.HitboxStep);
            int height = (int)MoveToward(NPC.height, target.Y, VSlimeDirector.HitboxStep);
            if (width == NPC.width && height == NPC.height) {
                return;
            }
            Vector2 center = NPC.Center;
            NPC.width = width;
            NPC.height = height;
            NPC.Center = center;
        }

        private static float MoveToward(float current, float target, float maxStep) {
            float diff = target - current;
            return Math.Abs(diff) <= maxStep ? target : current + Math.Sign(diff) * maxStep;
        }
        #endregion

        #region 传送
        /// <summary>只权威端调:落点先亮星门,本体缩进虚空;过半换位,从星门里吐出来;落地后一段时间没有接触伤害</summary>
        public void StartBlink(Vector2 destination) {
            Context.AnchorPos = destination;
            Context.BlinkTimer = VSlimeDirector.TeleportOut + VSlimeDirector.TeleportIn;
            Context.NoContactTimer = Context.BlinkTimer + 20;
            NPC.velocity = Vector2.Zero;
            BlinkCue(NPC.Center, false);
            if (!VaultUtils.isClient) {
                NPC.netUpdate = true;
            }
        }

        private void UpdateBlink() {
            Context.BlinkTimer--;
            NPC.velocity = Vector2.Zero;
            int inFrames = VSlimeDirector.TeleportIn;
            if (Context.BlinkTimer <= inFrames) {
                //后半段幂等地钉在落点上,收包晚一帧也不会漏掉换位
                if (NPC.Center != Context.AnchorPos) {
                    NPC.Center = Context.AnchorPos;
                    netMotion.ForgetPrediction();
                    BlinkCue(NPC.Center, true);
                }
                blinkAlpha = 1f - Context.BlinkTimer / (float)inFrames;
            }
            else {
                blinkAlpha = (Context.BlinkTimer - inFrames) / (float)VSlimeDirector.TeleportOut;
            }
        }

        /// <summary>本体不可见时的直接换位,只在权威端调,位置随包过线</summary>
        public void Teleport(Vector2 center) {
            CEBossHost.PlaceEntity(NPC, center, netMotion);
            NPC.velocity = Vector2.Zero;
            NPC.netUpdate = true;
        }

        private void BlinkCue(Vector2 at, bool arrive) {
            VSlimeVfx.VoidBurst(at, arrive ? 1.4f : 1f);
            VSlimeVfx.Stardust(at, 14, 2f, 7f);
            VSlimeVfx.Cue(arrive ? "soulshine" : "BlackholeSpawn", at, arrive ? 1.3f : 1.5f, 0.55f, 3);
            if (arrive) {
                KickSpring(-0.3f);
            }
        }
        #endregion

        #region 同步
        /// <summary>包是定长的,不按条件省略字段</summary>
        public override void SendExtraAI(BinaryWriter writer) {
            EnsureContext();
            int stateId = (int)NPC.ai[3];
            int timer = 0;
            int counter = 0;
            if (stateMachine?.CurrentState is VSlimeStateBase state) {
                stateId = state.StateId;
                timer = state.Timer;
                counter = state.Counter;
            }
            CEBossNetMotion.WriteTiming(writer, stateId, timer, counter);

            writer.Write(Context.AttackIndex);
            writer.Write(Context.PendingState);
            writer.Write((sbyte)Context.SideDir);
            writer.WriteVector2(Context.AnchorPos);
            writer.WriteVector2(Context.LeapFrom);
            writer.WriteVector2(Context.LockedPoint);
            writer.WriteVector2(Context.LockedPoint2);
            writer.Write(Context.LockedAngle);
            writer.Write(Context.RollSeed);
            writer.Write(Context.Combo);
            writer.Write(Context.BlinkTimer);
            writer.Write(Context.NoContactTimer);
            writer.Write(Context.ArenaActive);
            writer.WriteVector2(Context.ArenaCenter);
            writer.Write(Context.ArenaRadius);
            writer.Write(Context.Dying);
            writer.Write(Context.DeathFinished);
        }

        public override void ReceiveExtraAI(BinaryReader reader) {
            EnsureContext();
            int localStateId = -1;
            int localTimer = 0;
            if (stateMachine?.CurrentState is VSlimeStateBase state) {
                localStateId = state.StateId;
                localTimer = state.Timer;
            }
            netMotion.ReceiveTiming(reader, NPC, localStateId, localTimer);

            Context.AttackIndex = reader.ReadInt32();
            Context.PendingState = reader.ReadInt32();
            Context.SideDir = reader.ReadSByte();
            Context.AnchorPos = reader.ReadVector2();
            Context.LeapFrom = reader.ReadVector2();
            Context.LockedPoint = reader.ReadVector2();
            Context.LockedPoint2 = reader.ReadVector2();
            Context.LockedAngle = reader.ReadSingle();
            Context.RollSeed = reader.ReadInt32();
            Context.Combo = reader.ReadInt32();
            int packetBlink = reader.ReadInt32();
            Context.NoContactTimer = reader.ReadInt32();
            Context.ArenaActive = reader.ReadBoolean();
            Context.ArenaCenter = reader.ReadVector2();
            Context.ArenaRadius = reader.ReadSingle();
            Context.Dying = reader.ReadBoolean();
            Context.DeathFinished = reader.ReadBoolean();

            //传送计时带容差收养,硬对齐会让换位拍被跳过或重放
            int previous = Context.BlinkTimer;
            Context.BlinkTimer = CEBossNetMotion.AdoptTimer(Context.BlinkTimer, packetBlink);
            if (previous <= 0 && Context.BlinkTimer > VSlimeDirector.TeleportIn) {
                BlinkCue(NPC.Center, false);
            }
            NPC.netOffset = Vector2.Zero;
        }
        #endregion
    }
}
