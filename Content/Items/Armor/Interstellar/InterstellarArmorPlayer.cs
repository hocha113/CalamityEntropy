using CalamityEntropy.Content.Particles.CalamityPorts;
using CalamityEntropy.Core.Cooldowns;
using CalamityEntropy.Core.Dash;
using InnoVault.PRT;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Armor.Interstellar
{
    /// <summary>
    /// 星际旅者四套共用的状态:闪星步、闪星步后 5 秒的职业加成、四套各自的触发
    /// 闪星步只在拥有者端运动与判定,别的客户端靠 <see cref="InterstellarFlashStepTrail"/> 看到残影;星云每端各自模拟,只给本机玩家判接触
    /// </summary>
    public class InterstellarArmorPlayer : ModPlayer
    {
        #region 调参旋钮
        public const int SetLifeRegen = 6;              //lifeRegen 单位是半点每秒,即 3 点每秒
        public const float SummonSetDamage = 0.36f;
        public const int SummonSetMinions = 4;
        //闪星步:0.5 秒、120 格
        public const int StepDuration = 30;
        public const float StepDistance = 120 * 16f;
        public const float StepCurve = 1.3f;
        public const float StepEndSpeed = 10f;          //像素每帧
        public const int StepCooldown = 40 * 60;
        public const float StepBlockedRatio = 0.25f;    //一帧沿冲刺方向走不到预期的这么多算撞墙,连续两帧停下
        public const float LiquidSubstep = 8f;          //水里原版不分段判碰撞,自己分段,像素
        //闪星步结束后的 5 秒
        public const int AfterStepFrames = 5 * 60;
        public const int AfterStepRegen = 20;           //10 点每秒
        public const int AfterStepArmorPen = 100;
        public const float AfterStepDamageTaken = 0.5f;
        //战士:宇宙光镖
        public const int DartCooldown = 3 * 60;
        public const int DartCount = 6;
        public const int DartDamage = 500;
        public const float DartKnockback = 3f;
        public const float DartSearchRange = 75 * 16f;
        public const float DartSpeed = 7f;              //像素每更新
        //射手:星云
        public const int CloudInterval = 8;             //帧
        public const int CloudLife = 2 * 60;
        public const int CloudArmDelay = 12;
        public const float CloudRadius = 40f;           //像素
        public const float CloudCrowd = 26f;            //这个距离内已有新雾就不再生,原地站着时不叠成一团
        public const int CloudCrowdAge = 40;
        public const int CosmicHunterFrames = 3 * 60;
        public const float CosmicHunterCritDamage = 0.2f;
        //法师:星力MAX
        public const int StarPowerCooldown = 4 * 60;
        public const int StarPowerFrames = 5 * 60;
        //召唤师:北斗星域
        public const int DomainLinger = 5 * 60;
        //冷却好时身后的紫色残影,外加一圈亮紫描边
        public const float ReadyShadeOffset = 4f;       //像素
        public const float ReadyShadeTrail = 0.6f;      //乘以速度
        public const float ReadyShadeMaxTrail = 10f;
        public const float ReadyShadeFar = 0.46f;       //远层不透明度
        public const float ReadyShadeNear = 0.78f;
        public const int ReadyEdgeCopies = 4;
        public const float ReadyEdgeWidth = 2f;         //像素
        public const float ReadyEdgeAlpha = 0.55f;
        public static readonly Color ReadyShade = new(170, 78, 255);
        //星力MAX 的彩色描边
        public const int OutlineCopies = 8;
        public const float OutlineWidth = 2f;
        public static readonly Color StepPurple = new(196, 120, 255);
        public static readonly Color StepLilac = new(238, 200, 255);
        public static readonly Vector3 SetLight = new(0.36f, 0.22f, 0.58f);
        #endregion

        public InterstellarSetKind Set;
        public bool CosmicHunter;
        /// <summary>召唤伤害之后北斗星域还剩的帧数,只在拥有者端维护</summary>
        public int DomainTimer;
        public int AfterStepTimer;
        public InterstellarSetKind AfterStepKind;
        /// <summary>别的客户端看不到冷却,按最后一次看到闪星步的时刻估</summary>
        public uint LastStepSeen;

        private bool stepPending;
        private int stepFrame = -1;
        private Vector2 stepDir;
        private float[] stepSpeeds;
        private Vector2 stepPrePosition;
        private int stepBlocked;
        private int stepTrail = -1;
        private int dartTimer;
        private int starPowerTimer;
        private int cloudTimer;
        private readonly List<InterstellarNebulaCloud> clouds = new();
        private static readonly List<DrawData> scratch = new();

        public bool Stepping => stepFrame >= 0;
        public IReadOnlyList<InterstellarNebulaCloud> Clouds => clouds;

        public override void ResetEffects() {
            Set = InterstellarSetKind.None;
            CosmicHunter = false;
        }

        /// <summary>头盔的 UpdateArmorSet 调,四套共有的部分在这里</summary>
        public void ApplySet(InterstellarSetKind kind) {
            Set = kind;
            Player.lifeRegen += SetLifeRegen;
            if (kind == InterstellarSetKind.Summon) {
                Player.GetDamage(DamageClass.Summon) += SummonSetDamage;
                Player.maxMinions += SummonSetMinions;
                //增益栏里的北斗星域;别的客户端靠增益同步看到
                if (Player.whoAmI == Main.myPlayer) {
                    Player.AddBuff(ModContent.BuffType<BigDipperDomain>(), 2);
                }
            }
        }

        public bool StepReady() {
            if (Player.whoAmI == Main.myPlayer) {
                return !Player.HasCooldown(InterstellarFlashStepCD.ID);
            }
            return LastStepSeen == 0 || Main.GameUpdateCount - LastStepSeen >= StepCooldown;
        }

        #region 闪星步
        public override void ProcessTriggers(TriggersSet triggersSet) {
            if (InterstellarFlashStepSystem.Key?.JustPressed == true) {
                stepPending = true;
            }
        }

        private bool BodyBlocked() => Player.dead || Player.CCed || Player.mount.Active || Player.tongued || Player.shimmering;

        private void TryStartStep() {
            if (Set == InterstellarSetKind.None || Stepping || BodyBlocked() || !StepReady()) {
                return;
            }
            if (Player.GetModPlayer<CEDashPlayer>().IsDashing) {
                return;
            }
            stepDir = (Main.MouseWorld - Player.Center).SafeNormalize(new Vector2(Player.direction, 0f));
            stepSpeeds = CEDashPlayer.BuildSpeeds(StepDuration, StepDistance, StepEndSpeed, StepCurve);
            stepFrame = 0;
            stepBlocked = 0;
            Player.RemoveAllGrapplingHooks();
            Player.pulley = false;
            if (stepDir.X != 0f) {
                Player.ChangeDir(Math.Sign(stepDir.X));
            }
            Player.AddCooldown(InterstellarFlashStepCD.ID, StepCooldown);
            stepTrail = Projectile.NewProjectile(Player.GetSource_FromThis(), Player.Center, stepDir, ModContent.ProjectileType<InterstellarFlashStepTrail>(), 0, 0f, Player.whoAmI);
        }

        private void EndStep(bool carry) {
            if (!Stepping) {
                return;
            }
            stepFrame = -1;
            if (carry) {
                Player.velocity = stepDir * StepEndSpeed;
            }
            AfterStepTimer = AfterStepFrames;
            AfterStepKind = Set;
            if (stepTrail >= 0 && stepTrail < Main.maxProjectiles) {
                Projectile trail = Main.projectile[stepTrail];
                if (trail.active && trail.owner == Player.whoAmI && trail.ModProjectile is InterstellarFlashStepTrail) {
                    trail.ai[1] = 1f;
                    trail.netUpdate = true;
                }
            }
            stepTrail = -1;
        }

        /// <summary>别的客户端由拖尾弹幕在闪星步结束时调,只给视觉用</summary>
        public void NoteRemoteStepEnd() {
            if (Player.whoAmI != Main.myPlayer) {
                AfterStepTimer = AfterStepFrames;
                AfterStepKind = Set;
            }
        }

        public override void PostUpdateEquips() {
            if (Stepping) {
                //冲刺途中不让原版冲刺起手
                Player.dashType = 0;
            }
            if (AfterStepTimer <= 0 || AfterStepKind != Set) {
                return;
            }
            switch (Set) {
                case InterstellarSetKind.Melee:
                    Player.lifeRegen += AfterStepRegen;
                    break;
                case InterstellarSetKind.Ranged:
                    Player.GetArmorPenetration(DamageClass.Ranged) += AfterStepArmorPen;
                    break;
            }
        }

        public override void PostUpdateMiscEffects() {
            if (Player.whoAmI != Main.myPlayer) {
                return;
            }
            if (stepPending) {
                stepPending = false;
                TryStartStep();
            }
            if (Stepping && (BodyBlocked() || Set == InterstellarSetKind.None)) {
                EndStep(false);
            }
        }

        public override void PostUpdateRunSpeeds() {
            if (!Stepping || Player.whoAmI != Main.myPlayer) {
                return;
            }
            Player.gravity = 0f;
            Player.maxFallSpeed = Math.Max(Player.maxFallSpeed, stepSpeeds[stepFrame] + 1f);
            //往下冲时穿过平台,原版在这之后按 controlDown 取 fallThrough
            if (stepDir.Y > 0.25f) {
                Player.controlDown = true;
            }
        }

        public override void PreUpdateMovement() {
            if (!Stepping || Player.whoAmI != Main.myPlayer) {
                return;
            }
            float speed = stepSpeeds[stepFrame];
            stepPrePosition = Player.position;
            Player.velocity = stepDir * speed;
            //干地上原版按 16 像素分段判碰撞;水、蜂蜜、微光里只判一次,高速会穿墙,改成自己分段
            if (Player.wet || Player.honeyWet || Player.shimmerWet) {
                MoveInLiquid(Player.velocity);
                Player.velocity = Vector2.Zero;
            }
        }

        private void MoveInLiquid(Vector2 delta) {
            float left = delta.Length();
            Vector2 dir = delta / Math.Max(left, 0.001f);
            while (left > 0f) {
                float step = Math.Min(left, LiquidSubstep);
                left -= step;
                Vector2 want = dir * step;
                Vector2 got = Collision.TileCollision(Player.position, want, Player.width, Player.height, true, true, (int)Player.gravDir);
                Player.position += got;
                if (got == Vector2.Zero) {
                    break;
                }
            }
        }

        private void UpdateStep() {
            if (Player.GetModPlayer<CEDashPlayer>().IsDashing) {
                EndStep(false);
                return;
            }
            float expected = stepSpeeds[stepFrame];
            Vector2 moved = Player.position - stepPrePosition;
            stepBlocked = Vector2.Dot(moved, stepDir) < expected * StepBlockedRatio ? stepBlocked + 1 : 0;
            //持续无敌:直接置位,不走受击,所以不触发别的受击饰品;结束后最多再留 2 帧
            Player.immune = true;
            Player.immuneNoBlink = true;
            Player.immuneTime = Math.Max(Player.immuneTime, 2);
            stepFrame++;
            if (stepBlocked >= 2) {
                EndStep(false);
            }
            else if (stepFrame >= StepDuration) {
                EndStep(true);
            }
        }

        public override bool CanBeHitByNPC(NPC npc, ref int cooldownSlot) => !Stepping;

        public override bool CanBeHitByProjectile(Projectile proj) => !Stepping;

        public override bool FreeDodge(Player.HurtInfo info) => Stepping;

        public override void UpdateDead() {
            stepFrame = -1;
            stepTrail = -1;
            stepPending = false;
            AfterStepTimer = 0;
            DomainTimer = 0;
            clouds.Clear();
        }
        #endregion

        #region 套装效果
        public override void PostUpdate() {
            if (Stepping && Player.whoAmI == Main.myPlayer) {
                UpdateStep();
            }
            if (AfterStepTimer > 0) {
                AfterStepTimer--;
                if (!Main.dedServ && AfterStepTimer % 6 == 0 && AfterStepKind == Set) {
                    Vector2 pos = Player.Center + Main.rand.NextVector2Circular(Player.width, Player.height * 0.6f);
                    PRTLoader.NewParticle<PRT_SparkleCal>(pos, -Vector2.UnitY * Main.rand.NextFloat(0.3f, 1f), Color.White, Main.rand.NextFloat(0.2f, 0.32f))
                        .Configure(StepPurple, Main.rand.Next(14, 22), 0.04f, 1.6f);
                }
            }
            if (dartTimer > 0) {
                dartTimer--;
            }
            if (starPowerTimer > 0) {
                starPowerTimer--;
            }
            if (DomainTimer > 0) {
                DomainTimer--;
            }
            if (Set != InterstellarSetKind.None && !Main.dedServ) {
                Lighting.AddLight(Player.Center, SetLight);
            }
            UpdateClouds();
        }

        private void UpdateClouds() {
            for (int i = clouds.Count - 1; i >= 0; i--) {
                InterstellarNebulaCloud c = clouds[i];
                c.Age++;
                if (c.Age > CloudLife) {
                    clouds.RemoveAt(i);
                    continue;
                }
                clouds[i] = c;
            }
            if (Set == InterstellarSetKind.Ranged && !Player.dead && ++cloudTimer >= CloudInterval) {
                cloudTimer = 0;
                Vector2 pos = Player.Center + Main.rand.NextVector2Circular(8f, 10f);
                if (!clouds.Exists(c => c.Age < CloudCrowdAge && Vector2.Distance(c.Position, pos) < CloudCrowd)) {
                    clouds.Add(new InterstellarNebulaCloud(pos));
                    if (!Main.dedServ) {
                        PRT_InterstellarNebula.Spawn(pos, Player.velocity * 0.15f, CloudLife, CloudRadius);
                    }
                }
            }
            //只给本机玩家判接触:自己的雾或同队队友的雾
            if (Player.whoAmI != Main.myPlayer || Player.dead) {
                return;
            }
            foreach (Player p in Main.ActivePlayers) {
                if (p.whoAmI != Player.whoAmI && (p.team == 0 || p.team != Player.team)) {
                    continue;
                }
                if (p.GetModPlayer<InterstellarArmorPlayer>().TouchesCloud(Player.Hitbox)) {
                    Player.AddBuff(ModContent.BuffType<CosmicHunter>(), CosmicHunterFrames);
                    break;
                }
            }
        }

        public bool TouchesCloud(Rectangle hitbox) {
            foreach (InterstellarNebulaCloud c in clouds) {
                if (c.Age >= CloudArmDelay && hitbox.Distance(c.Position) < CloudRadius) {
                    return true;
                }
            }
            return false;
        }

        public override void ModifyHurt(ref Player.HurtModifiers modifiers) {
            if (AfterStepTimer > 0 && AfterStepKind == InterstellarSetKind.Summon && Set == InterstellarSetKind.Summon) {
                modifiers.FinalDamage *= AfterStepDamageTaken;
            }
        }

        public override void ModifyManaCost(Item item, ref float reduce, ref float mult) {
            if (AfterStepTimer > 0 && AfterStepKind == InterstellarSetKind.Magic && Set == InterstellarSetKind.Magic && item.CountsAsClass(DamageClass.Magic)) {
                mult = 0f;
            }
        }

        public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers) => AddCritDamage(ref modifiers);

        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers) => AddCritDamage(ref modifiers);

        private void AddCritDamage(ref NPC.HitModifiers modifiers) {
            if (CosmicHunter && modifiers.DamageType.CountsAsClass(DamageClass.Ranged)) {
                modifiers.CritDamage += CosmicHunterCritDamage;
            }
        }

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) => OnSetHit(hit);

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone) {
            if (proj.ModProjectile is InterstellarCosmicDart or InterstellarBigDipper) {
                return;
            }
            OnSetHit(hit);
        }

        private void OnSetHit(NPC.HitInfo hit) {
            if (Player.whoAmI != Main.myPlayer) {
                return;
            }
            switch (Set) {
                case InterstellarSetKind.Melee:
                    if (dartTimer <= 0 && hit.DamageType.CountsAsClass(DamageClass.Melee)) {
                        dartTimer = DartCooldown;
                        ReleaseDarts();
                    }
                    break;
                case InterstellarSetKind.Magic:
                    if (starPowerTimer <= 0 && hit.Crit && hit.DamageType.CountsAsClass(DamageClass.Magic)) {
                        starPowerTimer = StarPowerCooldown;
                        Projectile.NewProjectile(Player.GetSource_FromThis(), Player.Center, Vector2.Zero, ModContent.ProjectileType<InterstellarStarPowerPulse>(), 0, 0f, Player.whoAmI);
                    }
                    break;
                case InterstellarSetKind.Summon:
                    if (hit.DamageType.CountsAsClass(DamageClass.Summon)) {
                        DomainTimer = DomainLinger;
                    }
                    break;
            }
        }

        private void ReleaseDarts() {
            bool homing = false;
            foreach (NPC npc in Main.ActiveNPCs) {
                if (npc.CanBeChasedBy() && npc.Distance(Player.Center) < DartSearchRange) {
                    homing = true;
                    break;
                }
            }
            int damage = (int)Player.GetTotalDamage(DamageClass.Melee).ApplyTo(DartDamage);
            int crit = (int)Math.Round(Player.GetTotalCritChance(DamageClass.Melee));
            int type = ModContent.ProjectileType<InterstellarCosmicDart>();
            float baseAngle = Main.rand.NextFloat(MathHelper.TwoPi);
            for (int i = 0; i < DartCount; i++) {
                Vector2 vel = (baseAngle + MathHelper.TwoPi * i / DartCount).ToRotationVector2() * DartSpeed;
                int index = Projectile.NewProjectile(Player.GetSource_FromThis(), Player.Center, vel, type, damage, DartKnockback, Player.whoAmI, homing ? 1f : 0f);
                if (index >= 0 && index < Main.maxProjectiles) {
                    Main.projectile[index].CritChance = crit;
                }
            }
            SoundEngine.PlaySound(SoundID.Item9 with { Volume = 0.55f, Pitch = 0.35f, PitchVariance = 0.15f, MaxInstances = 2 }, Player.Center);
        }
        #endregion

        #region 绘制
        public override void TransformDrawData(ref PlayerDrawSet drawInfo) {
            int colorOnly = ContentSamples.CommonlyUsedContentSamples.ColorOnlyShaderIndex;
            if (colorOnly <= 0) {
                return;
            }
            List<DrawData> cache = drawInfo.DrawDataCache;
            if (InterstellarClone.TryGetFlat(drawInfo.drawPlayer, out Color flat)) {
                for (int i = 0; i < cache.Count; i++) {
                    DrawData data = cache[i];
                    data.shader = colorOnly;
                    data.color = flat * (data.color.A / 255f);
                    cache[i] = data;
                }
                return;
            }
            Player p = drawInfo.drawPlayer;
            if (p != Player || drawInfo.shadow != 0f || drawInfo.headOnlyRender || p.isDisplayDollOrInanimate) {
                return;
            }
            bool ready = Set != InterstellarSetKind.None && !Stepping && StepReady();
            bool rainbow = p.HasBuff<StarPowerMax>();
            if (!ready && !rainbow) {
                return;
            }
            scratch.Clear();
            float time = Main.GlobalTimeWrappedHourly;
            if (ready) {
                //冷却好了:身后一深一浅两层紫影,跑起来往后拖
                Vector2 back = new(-p.direction * ReadyShadeOffset, 0f);
                Vector2 trail = -p.velocity * ReadyShadeTrail;
                if (trail.Length() > ReadyShadeMaxTrail) {
                    trail = trail.SafeNormalize(Vector2.Zero) * ReadyShadeMaxTrail;
                }
                float breathe = 0.85f + 0.15f * MathF.Sin(time * 3f);
                AddFlatClones(cache, Snap(back * 2f + trail * 1.4f), ReadyShade * (ReadyShadeFar * breathe), colorOnly, 0.6f);
                AddFlatClones(cache, Snap(back + trail), ReadyShade * (ReadyShadeNear * breathe), colorOnly, 0.6f);
                //描边垫在本体正下方,四向各偏一格,读成一圈亮紫边
                for (int k = 0; k < ReadyEdgeCopies; k++) {
                    Vector2 offset = Snap((MathHelper.TwoPi * k / ReadyEdgeCopies).ToRotationVector2() * ReadyEdgeWidth);
                    AddFlatClones(cache, offset, StepLilac * (ReadyEdgeAlpha * breathe), colorOnly, 0.35f);
                }
            }
            if (rainbow) {
                for (int k = 0; k < OutlineCopies; k++) {
                    float angle = MathHelper.TwoPi * k / OutlineCopies;
                    Vector2 offset = Snap(angle.ToRotationVector2() * OutlineWidth);
                    Color c = Main.hslToRgb((time * 0.35f + k / (float)OutlineCopies) % 1f, 1f, 0.68f);
                    AddFlatClones(cache, offset, c * 0.95f, colorOnly, 0.85f);
                }
            }
            cache.InsertRange(0, scratch);
            if (drawInfo.projectileDrawPosition >= 0) {
                drawInfo.projectileDrawPosition += scratch.Count;
            }
            scratch.Clear();
        }

        //剪影按 2 像素网格偏移,和贴图的二倍像素对齐
        private static Vector2 Snap(Vector2 v) => new(MathF.Round(v.X / 2f) * 2f, MathF.Round(v.Y / 2f) * 2f);

        private static void AddFlatClones(List<DrawData> source, Vector2 offset, Color color, int shader, float alphaKeep) {
            Color c = color with { A = (byte)(color.A * alphaKeep) };
            for (int i = 0; i < source.Count; i++) {
                DrawData data = source[i];
                if (data.texture == null) {
                    continue;
                }
                data.position += offset;
                data.shader = shader;
                data.color = c * (data.color.A / 255f);
                scratch.Add(data);
            }
        }
        #endregion
    }

    /// <summary>射手套的一团星云,位置与年龄;每端各自模拟</summary>
    public struct InterstellarNebulaCloud
    {
        public Vector2 Position;
        public int Age;

        public InterstellarNebulaCloud(Vector2 position) {
            Position = position;
            Age = 0;
        }
    }
}
