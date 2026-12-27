using CalamityEntropy.Common;
using CalamityEntropy.Content.Buffs;
using CalamityEntropy.Content.Items.Potions;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.NPCs.VoidSlime.States;
using CalamityEntropy.Core.AI;
using InnoVault;
using InnoVault.StateMachines;
using System;
using System.Collections.Concurrent;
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
    /// 虚空史莱姆宿主(虚空/归墟/奇点/死兆星四形态,ai[3]状态号,ai[2]形态号)
    /// 转移/弹幕/锁向仅服务端执行,计时与同步字段随SendExtraAI同步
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
        private double frozenTime = -1; //开打时刻,存活期间每帧锁回
        private bool frozenDay;
        private static int headSingularity = -1;
        private static int headDeathStar = -1;

        public VSlimeStateIndex CurrentStateIndex => (VSlimeStateIndex)(int)NPC.ai[3];
        public int Phase => Context?.Phase ?? Math.Max(1, (int)NPC.ai[2]);
        /// <summary>当前状态Timer(与服务端出弹共用时钟)</summary>
        public int StateTimer => stateMachine?.CurrentState is VSlimeStateBase state ? state.Timer : 0;
        /// <summary>ftw缩放(约彩虹史莱姆大小)</summary>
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
            //高速下砸/传送/对撞下禁用原版netOffset防抖动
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
                musicSlot = MusicLoader.GetMusicSlot(Mod, "Assets/Sounds/Music/VoidSlimeBoss");
                Music = musicSlot;
            }
        }

        /// <summary>按难度覆写血量与接触伤(多人另乘原版倍率)</summary>
        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) {
            if (Main.GameModeInfo.IsJourneyMode) {
                return;
            }
            int life = Main.masterMode ? VSlimeDirector.LifeMaster : Main.expertMode ? VSlimeDirector.LifeExpert : VSlimeDirector.LifeNormal;
            //LifeMaster已按大师1:2:3给出精确值,不再乘原版0.85的bossAdjustment
            NPC.lifeMax = (int)Math.Round(life * balance);
            NPC.damage = ScaledContact();
        }

        /// <summary>三档接触伤(ftw另乘原版敌怪伤害倍率)</summary>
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
            //SpawnOnPlayer召唤时将流星起点移至召唤者斜上方高空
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

        /// <summary>按形态切名(ftw死兆星为宇宙之卵,结算恢复本名)</summary>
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
        /// <summary>常态22.5%减伤(末日恐惧/最终闪光期间50%)</summary>
        public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers) {
            float reduction = Context?.DamageReduction ?? VSlimeDirector.DamageReduction;
            modifiers.FinalDamage *= 1f - reduction;
        }

        private static readonly ConcurrentDictionary<Type, bool> customCollidingCache = new();
        private static readonly Type[] collidingSig = { typeof(Rectangle), typeof(Rectangle) };

        /// <summary>自定义Colliding弹幕(刺剑/鞭/刀光/射线等)的Hitbox不代表真实判定形状</summary>
        private static bool HasCustomColliding(Projectile projectile) {
            if (projectile.ModProjectile is ModProjectile mp) {
                return customCollidingCache.GetOrAdd(mp.GetType(), static t =>
                    t.GetMethod(nameof(ModProjectile.Colliding), collidingSig)?.DeclaringType != typeof(ModProjectile));
            }
            if (ProjectileID.Sets.IsAWhip[projectile.type]) {
                return true;
            }
            return projectile.type is ProjectileID.PiercingStarlight
                or ProjectileID.LastPrismLaser
                or ProjectileID.SolarWhipSword
                or ProjectileID.FinalFractal
                or ProjectileID.Arkhalis
                or ProjectileID.Terragrim
                or ProjectileID.JoustingLance
                or ProjectileID.HallowJoustingLance
                or ProjectileID.ShadowJoustingLance
                or ProjectileID.Excalibur
                or ProjectileID.TrueExcalibur
                or ProjectileID.NightsEdge
                or ProjectileID.TrueNightsEdge
                or ProjectileID.LightsBane
                or ProjectileID.Muramasa
                or ProjectileID.TheHorsemansBlade
                or ProjectileID.TerraBlade2
                or ProjectileID.TerraBlade2Shot;
        }

        /// <summary>死兆星标准AABB弹幕受击按半径6格圆裁角,自定义碰撞弹幕交由自身Colliding判定</summary>
        public override bool? CanBeHitByProjectile(Projectile projectile) {
            if (Phase >= VSlimeForm.DeathStar
                && !HasCustomColliding(projectile)
                && projectile.Hitbox.Intersects(NPC.Hitbox)
                && !CircleHits(NPC.Center, VSlimeDirector.DeathStarHitRadius * SizeScale, projectile.Hitbox)) {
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

        /// <summary>过场/传送/宽限与NoContact期间无接触伤害</summary>
        public bool ContactDamageActive() {
            if (Context == null || Context.Dying || Context.NoContact || Context.BlinkTimer > 0 || Context.NoContactTimer > 0) {
                return false;
            }
            if (Context.Invulnerable && Context.ContactBase <= 0) {
                return false;
            }
            return Alpha * blinkAlpha > 0.5f;
        }

        /// <summary>接触形状(圆形或收窄本体框)与ContactBase弹幕倍率换算</summary>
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
                //圆角贴图内收(左右14px,上沿12px)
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

        /// <summary>基础伤害转弹幕damage(ftw补齐同比例加成)</summary>
        public static int ProjDamage(int baseDamage) => Math.Max(1, (int)Math.Round(baseDamage * FtwFactor()));

        public override void HitEffect(NPC.HitInfo hit) {
            RecordHitSquash(hit);
        }
        #endregion

        #region 死亡
        /// <summary>尾杀结束前锁1血(死兆星归零转入尾杀)</summary>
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

            //中途加入客户端按ai[3]恢复状态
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

        /// <summary>存活期间各端锁住开打时刻</summary>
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

        /// <summary>仅服务端全局转移(尾杀/脱战/转阶段,过场不打断)</summary>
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
        /// <summary>执行状态声明的运动模式(默认指数刹停)</summary>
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

        /// <summary>绕玩家画弧飞向MoveTarget(玩家无效时直飞)</summary>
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
            //近目标直接收拢
            if (Vector2.Distance(NPC.Center, dest) < 90f) {
                step = Vector2.Lerp(step, dest, 0.5f);
            }
            Vector2 want = step - NPC.Center + targetPlayer.velocity;
            if (want.Length() > Context.MoveSpeed) {
                want = want.SafeNormalize(Vector2.Zero) * Context.MoveSpeed;
            }
            NPC.velocity = Vector2.Lerp(NPC.velocity, want, 0.16f);
        }

        /// <summary>逐帧逼近目标判定框(死兆星为6格圆外接框)</summary>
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
        /// <summary>仅服务端调用:缩进星门,过半换位吐出(落地短时无接触伤)</summary>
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
                //后半段幂等定位,防晚包漏换位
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

        /// <summary>仅服务端调用:本体隐身时直接换位并同步</summary>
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
        /// <summary>定长同步包,不按条件省略字段</summary>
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

            //带容差收养传送计时,防换位帧跳过或重放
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
