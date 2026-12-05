using CalamityEntropy.Common;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Core.Dash
{
    /// <summary>
    /// 全模组只有这里读冲刺输入、写速度、判撞击
    /// 顺序跟 Player.Update,先登记,再压 dashType,然后起手,接着写速度,最后判墙收尾
    /// 每帧按速度表写 velocity,不靠 dashDelay 记状态
    /// </summary>
    public class CEDashPlayer : ModPlayer
    {
        /// <summary>TapWindow 对齐原版 dashTime</summary>
        public const int TapWindow = 15;
        /// <summary>InputBuffer 盖住锁定尾部,解锁瞬间起手</summary>
        public const int InputBuffer = 8;
        /// <summary>WallFramesToStop 留一帧给门被撞开</summary>
        private const int WallFramesToStop = 2;
        private readonly List<CEDashEffect> offered = new();
        private CEDashEnhancer offeredEnhancer;

        /// <summary>State 为空就是闲置,远端玩家只做视觉</summary>
        public CEDashState State { get; private set; }
        /// <summary>CooldownMult 是锁定帧倍率,每帧归回 1</summary>
        public float CooldownMult = 1f;
        private int lockout;
        private int blockedFrames;
        private Vector2 preMovePosition;
        private bool hasPreMove;
        /// <summary>vanillaDashWasRunning 记下上一帧 dashDelay 为负,只在转正那一帧乘冷却</summary>
        private bool vanillaDashWasRunning;
        /// <summary>自管冲刺结束后别再乘 dashDelay</summary>
        private bool ceOwnedDashWasRunning;

        private bool heldLeft, heldRight, heldUp, heldDown;
        private bool justLeft, justRight, justUp, justDown;
        private int tapX, tapY;
        private bool hotkeyPending;
        private CEDashEffect hotkeyEffectPending;
        private Vector2 bufferedDirection;
        private int bufferTimer;

        public bool IsDashing => State != null && !State.Remote;
        public bool IgnoresPlatforms => IsDashing && State.Effect.IgnorePlatforms;
        public bool InvincibleNow => IsDashing && State.Invincible;
        /// <summary>BlocksContact 在穿敌或无敌时挡住接触伤害</summary>
        public bool BlocksContact => IsDashing && (State.Invincible || State.Effect.HitsEnemies);

        /// <summary>Offer 每帧登记效果,只在起手时读取</summary>
        public void Offer(CEDashEffect effect) {
            if (effect != null && !offered.Contains(effect))
                offered.Add(effect);
        }

        public void Offer(CEDashEnhancer enhancer) {
            if (enhancer != null)
                offeredEnhancer = enhancer;
        }

        public override void ResetEffects() {
            offered.Clear();
            offeredEnhancer = null;
            CooldownMult = 1f;
        }

        public override void PostUpdateEquips() {
            //dashType 在这之前由饰品写完,DashMovement 还没跑
            bool suppress = IsDashing && !State.Effect.ExternalMotion;
            if (!suppress) {
                foreach (CEDashEffect effect in offered) {
                    if (effect.UsesDoubleTap) {
                        suppress = true;
                        break;
                    }
                }
            }
            if (suppress)
                Player.dashType = 0;
        }

        public override void ProcessTriggers(TriggersSet triggersSet) {
            if (Player.dead)
                return;
            if ((EModPlayer.DashHotkey != null && EModPlayer.DashHotkey.JustPressed) || AnyGenericDashKeybindJustPressed())
                hotkeyPending = true;
            //上一帧登记,起手按本帧重验
            foreach (CEDashEffect effect in offered) {
                if (effect.Hotkey != null && effect.Hotkey.JustPressed)
                    hotkeyEffectPending = effect;
            }
        }

        public override void PostUpdateMiscEffects() {
            if (Player.whoAmI != Main.myPlayer)
                return;

            if (lockout > 0)
                lockout--;
            if (bufferTimer > 0)
                bufferTimer--;
            UpdateTapTracker();

            if (IsDashing) {
                if (ShouldAbort())
                    End();
                else
                    ApplyFrameFlags();
            }

            TryStartFromInput();
            hotkeyPending = false;
            hotkeyEffectPending = null;
        }

        public override void PostUpdateRunSpeeds() {
            if (!IsDashing || State.Effect.ExternalMotion)
                return;
            Player.gravity *= State.Effect.GravityMult;
            if (!State.Horizontal)
                Player.maxFallSpeed = Math.Max(Player.maxFallSpeed, State.CurrentSpeed + 1f);
        }

        public override void PreUpdateMovement() {
            if (!IsDashing) {
                hasPreMove = false;
                return;
            }
            if (!State.Effect.ExternalMotion) {
                ApplyVelocity();
                //dashDelay=-1 只给读原版字段的系统,下一帧原版归零;让路的冲刺不写,免得别的冲刺系统误判自己在冲
                if (!State.Effect.YieldsToOtherDashes)
                    Player.dashDelay = -1;
                if (State.Effect.HitsEnemies)
                    SweepHits();
            }
            preMovePosition = Player.position;
            hasPreMove = true;
        }

        public override void PostUpdate() {
            if (Player.whoAmI == Main.myPlayer) {
                TryScaleVanillaDashDelay();
            }
            if (State == null)
                return;

            if (!State.Remote) {
                if (ShouldAbort()) {
                    End();
                    return;
                }
                if (!State.Effect.ExternalMotion && hasPreMove && WallBlocked()) {
                    //撞墙也交出剩余动量,误判斜坡时不交会把人钉住
                    End(carryMomentum: true);
                    return;
                }
            }

            State.Effect.OnVisuals(Player, State);
            State.Enhancer?.OnVisuals(Player, State);
            State.Timer++;

            bool finished;
            if (State.Effect.ExternalMotion)
                finished = State.Remote ? State.Timer >= State.Duration : Player.dashDelay >= 0;
            else
                finished = State.Timer >= State.Duration;
            if (finished)
                End(carryMomentum: true);
        }

        public override void UpdateDead() {
            if (State != null)
                End(false);
            bufferTimer = 0;
        }

        public override bool CanBeHitByNPC(NPC npc, ref int cooldownSlot) {
            return !BlocksContact;
        }

        public override bool CanBeHitByProjectile(Projectile proj) {
            return !InvincibleNow;
        }

        // ---------------------------------------------------------------- 输入

        private void UpdateTapTracker() {
            justRight = Player.controlRight && !heldRight;
            justLeft = Player.controlLeft && !heldLeft;
            justUp = Player.controlUp && !heldUp;
            justDown = Player.controlDown && !heldDown;
            heldRight = Player.controlRight;
            heldLeft = Player.controlLeft;
            heldUp = Player.controlUp;
            heldDown = Player.controlDown;

            if (tapX > 0) tapX--;
            else if (tapX < 0) tapX++;
            if (tapY > 0) tapY--;
            else if (tapY < 0) tapY++;
        }

        /// <summary>TryResolveTapDirection 每帧维护双击窗口,不论这一帧起不了手</summary>
        private bool TryResolveTapDirection(bool allowVertical, out Vector2 direction) {
            direction = Vector2.Zero;
            if (hotkeyPending) {
                direction = new Vector2(ResolveHotkeyHorizontal(), 0f);
                tapX = 0;
                return true;
            }

            //热键已绑定就不再认双击
            if (DashHotkeyBound()) {
                tapX = 0;
                tapY = 0;
                return false;
            }

            if (justRight) {
                if (tapX > 0) {
                    direction = Vector2.UnitX;
                    tapX = 0;
                    return true;
                }
                tapX = TapWindow;
            }
            else if (justLeft) {
                if (tapX < 0) {
                    direction = -Vector2.UnitX;
                    tapX = 0;
                    return true;
                }
                tapX = -TapWindow;
            }

            if (!allowVertical)
                return false;

            if (justDown) {
                if (tapY > 0) {
                    direction = Vector2.UnitY;
                    tapY = 0;
                    return true;
                }
                tapY = TapWindow;
            }
            else if (justUp) {
                if (tapY < 0) {
                    direction = -Vector2.UnitY;
                    tapY = 0;
                    return true;
                }
                tapY = -TapWindow;
            }
            return false;
        }

        /// <summary>DashHotkeyBound 为真时冲刺键绑了按键,本模组的冲刺只认热键,不认双击</summary>
        public static bool DashHotkeyBound() {
            ModKeybind key = EModPlayer.DashHotkey;
            if (key == null || Main.dedServ)
                return false;
            try {
                InputMode mode = PlayerInput.CurrentInputMode;
                if (mode == InputMode.Mouse || mode == InputMode.KeyboardUI)
                    mode = InputMode.Keyboard;
                return key.GetAssignedKeys(mode).Count > 0;
            }
            catch {
                return false;
            }
        }

        private int ResolveHotkeyHorizontal() {
            if (Player.controlRight && !Player.controlLeft)
                return 1;
            if (Player.controlLeft && !Player.controlRight)
                return -1;
            if (MathF.Abs(Player.velocity.X) > 0.01f)
                return Math.Sign(Player.velocity.X);
            return Player.direction;
        }

        /// <summary>
        /// 这里认别的模组的 Dash、DashHotkey、DashDoubleTapOverride
        /// 它们挂在 DoCommonDashHandle 上,dashType 被压掉后那条路不跑
        /// </summary>
        private static bool AnyGenericDashKeybindJustPressed() {
            foreach (var pair in PlayerInput.Triggers.JustPressed.KeyStatus) {
                if (pair.Value && IsGenericDashKeybind(pair.Key))
                    return true;
            }
            return false;
        }

        private static bool IsGenericDashKeybind(string fullName) {
            int slash = fullName.LastIndexOf('/');
            string name = slash >= 0 ? fullName.Substring(slash + 1) : fullName;
            return name.Equals("Dash", StringComparison.OrdinalIgnoreCase)
                || name.Equals("DashHotkey", StringComparison.OrdinalIgnoreCase)
                || name.Equals("DashDoubleTapOverride", StringComparison.OrdinalIgnoreCase);
        }

        // ---------------------------------------------------------------- 起手

        private bool BodyBlocked()
            => Player.dead || Player.mount.Active || Player.CCed || Player.tongued || Player.shimmering;

        private void TryStartFromInput() {
            if (BodyBlocked()) {
                bufferTimer = 0;
                return;
            }

            //热键效果优先,可打断进行中的冲刺
            if (hotkeyEffectPending != null && offered.Contains(hotkeyEffectPending)) {
                CEDashEffect effect = hotkeyEffectPending;
                bool canInterrupt = State == null || (effect.CanInterrupt && State.Effect != effect);
                if (canInterrupt && effect.CanStart(Player)) {
                    Vector2? aim = effect.HotkeyDirection(Player);
                    if (aim.HasValue && aim.Value != Vector2.Zero) {
                        Start(effect, aim.Value.SafeNormalize(Vector2.UnitX));
                        return;
                    }
                }
            }

            bool anyVertical = false;
            foreach (CEDashEffect effect in offered) {
                if (effect.UsesDoubleTap && effect.Omnidirectional) {
                    anyVertical = true;
                    break;
                }
            }

            //双击窗口每帧都走,起不了手就进短缓冲
            if (TryResolveTapDirection(anyVertical, out Vector2 tapped)) {
                bufferedDirection = tapped;
                bufferTimer = InputBuffer;
            }

            if (State != null || lockout > 0 || bufferTimer <= 0)
                return;

            Vector2 direction = bufferedDirection;
            bufferTimer = 0;

            CEDashEffect best = null;
            foreach (CEDashEffect effect in offered) {
                if (!effect.UsesDoubleTap)
                    continue;
                if (direction.Y != 0f && !effect.Omnidirectional)
                    continue;
                if (!effect.CanStart(Player))
                    continue;
                if (best == null || effect.Priority >= best.Priority)
                    best = effect;
            }
            if (best != null)
                Start(best, direction);
        }

        private void Start(CEDashEffect effect, Vector2 direction) {
            if (State != null)
                End(false);

            var state = new CEDashState {
                Effect = effect,
                Direction = direction,
                Duration = Math.Max(1, effect.Duration),
                EntryVelocity = Player.velocity,
            };

            float distance = effect.Distance;
            float endSpeed = effect.EndSpeed(Player, direction);
            if (offeredEnhancer != null && effect.CanBeEnhanced && offeredEnhancer.TryConsume(Player)) {
                state.Enhancer = offeredEnhancer;
                distance *= offeredEnhancer.SpeedMult;
                endSpeed *= offeredEnhancer.SpeedMult;
            }
            state.Speeds = BuildSpeeds(state.Duration, distance, endSpeed, effect.Curve);
            State = state;
            blockedFrames = 0;
            hasPreMove = false;

            Player.RemoveAllGrapplingHooks();
            Player.pulley = false;
            Player.timeSinceLastDashStarted = 0;
            Player.doorHelper.AllowOpeningDoorsByVelocityAloneForATime(state.Duration * 3);
            Player.Entropy().LastUsedDashID = effect.ID;
            if (state.Horizontal)
                Player.ChangeDir(state.HorizontalSign(Player));

            ApplyVelocity();
            ApplyFrameFlags();
            effect.OnStart(Player, state);
            state.Enhancer?.OnStart(Player, state);
            SendStart(state);
        }

        /// <summary>原版起手帧只有这一拍,过了 dashDelay 不再是 -1</summary>
        private void TryEnhanceVanillaDash() {
            if (State != null || offeredEnhancer == null)
                return;
            if (Player.dash <= 0 || Player.dashDelay >= 0 || Player.timeSinceLastDashStarted != 0)
                return;
            CEDashEffect vanilla = CEDashRegistry.GetEffect("VanillaDash");
            if (vanilla == null || !offeredEnhancer.TryConsume(Player))
                return;

            var state = new CEDashState {
                Effect = vanilla,
                Enhancer = offeredEnhancer,
                Direction = new Vector2(Player.velocity.X >= 0f ? 1f : -1f, 0f),
                Duration = vanilla.Duration,
            };
            Player.velocity.X *= offeredEnhancer.SpeedMult;
            State = state;
            Player.Entropy().LastUsedDashID = state.Effect.ID;
            ApplyFrameFlags();
            state.Enhancer.OnStart(Player, state);
            SendStart(state);
        }

        private void End(bool startLockout = true, bool carryMomentum = false) {
            CEDashState state = State;
            if (state == null)
                return;
            State = null;
            hasPreMove = false;
            blockedFrames = 0;
            if (!state.Remote) {
                //死亡、上坐骑、被控或被新冲刺打断时不交出动量
                if (carryMomentum && !state.Effect.ExternalMotion)
                    ApplyExitMomentum(state);
                Player.eocDash = 0;
                if (startLockout)
                    lockout = Math.Max(lockout, ApplyCooldownMult(state.Effect.Cooldown));
            }
            state.Effect.OnEnd(Player, state);
            state.Enhancer?.OnEnd(Player, state);
        }

        /// <summary>ApplyCooldownMult 按原版 (int)(dashDelay * DashCD) 截断</summary>
        private int ApplyCooldownMult(int frames) {
            if (frames <= 0) {
                return frames;
            }
            return Math.Max(0, (int)(frames * CooldownMult));
        }

        /// <summary>TryScaleVanillaDashDelay 只在 dashDelay 从负变正时乘一次,自管冲刺不乘,免得和 lockout 叠</summary>
        private void TryScaleVanillaDashDelay() {
            bool ceOwned = State != null && !State.Remote && !State.Effect.ExternalMotion;
            if (Player.dashDelay < 0) {
                vanillaDashWasRunning = true;
            }
            else if (Player.dashDelay > 0 && vanillaDashWasRunning && !ceOwned && !ceOwnedDashWasRunning) {
                Player.dashDelay = ApplyCooldownMult(Player.dashDelay);
                vanillaDashWasRunning = false;
            }
            else if (Player.dashDelay <= 0) {
                vanillaDashWasRunning = false;
            }
            ceOwnedDashWasRunning = ceOwned;
        }

        private bool ShouldAbort()
            => Player.dead || Player.mount.Active || Player.CCed || Player.tongued;

        // ---------------------------------------------------------------- 运动

        /// <summary>BuildSpeeds 让总位移等于 distance,首帧最快,缓出到 endSpeed,不够就改成匀速</summary>
        public static float[] BuildSpeeds(int duration, float distance, float endSpeed, float curve) {
            duration = Math.Max(1, duration);
            var speeds = new float[duration];
            float extra = distance - endSpeed * duration;
            if (extra <= 0f) {
                float flat = distance / duration;
                for (int t = 0; t < duration; t++)
                    speeds[t] = flat;
                return speeds;
            }
            float sum = 0f;
            for (int t = 0; t < duration; t++) {
                float w = MathF.Pow(1f - t / (float)duration, Math.Max(0.01f, curve));
                speeds[t] = w;
                sum += w;
            }
            for (int t = 0; t < duration; t++)
                speeds[t] = endSpeed + extra * speeds[t] / sum;
            return speeds;
        }

        private void ApplyVelocity() {
            float speed = State.CurrentSpeed;
            if (State.Horizontal) {
                //让路的冲刺只往上补,别的冲刺或跑速已经更快就不压
                if (State.Effect.YieldsToOtherDashes)
                    speed = Math.Max(speed, Player.velocity.X * State.Direction.X);
                Player.velocity.X = State.Direction.X * speed;
                if (State.Effect.DampVertical && !Player.controlJump)
                    Player.velocity.Y *= VerticalDampingPerFrame();
                Player.ChangeDir(State.HorizontalSign(Player));
            }
            else {
                Player.velocity = State.Direction * speed;
                if (State.Direction.X != 0f)
                    Player.ChangeDir(State.HorizontalSign(Player));
            }
        }

        /// <summary>VerticalRetain 摊到每帧,别用固定 0.85</summary>
        private float VerticalDampingPerFrame() {
            float retain = MathHelper.Clamp(State.Effect.VerticalRetain, 0.01f, 1f);
            return MathF.Pow(retain, 1f / Math.Max(1, State.Duration));
        }

        /// <summary>ApplyExitMomentum 对齐克苏鲁护盾的收尾,横向吸到跑速,竖直还一部分起手动量</summary>
        private void ApplyExitMomentum(CEDashState state) {
            float floor = Math.Max(Player.accRunSpeed, Player.maxRunSpeed);
            float exit = Math.Max(state.Effect.EndSpeed(Player, state.Direction), floor);
            if (state.Horizontal) {
                int sign = Math.Sign(state.Direction.X);
                if (sign != 0 && Player.velocity.X * sign < exit)
                    Player.velocity.X = sign * exit;
                float carry = state.EntryVelocity.Y * state.Effect.ExitVerticalCarry;
                if (Math.Abs(carry) > Math.Abs(Player.velocity.Y))
                    Player.velocity.Y = carry;
            }
            else if (Player.velocity.LengthSquared() < exit * exit) {
                Player.velocity = state.Direction * exit;
            }
        }

        /// <summary>ApplyFrameFlags 赶在接触伤害结算之前打上无敌标记</summary>
        private void ApplyFrameFlags() {
            if (State.Invincible) {
                Player.immune = true;
                Player.immuneNoBlink = true;
                if (Player.immuneTime < 2)
                    Player.immuneTime = 2;
            }
            if (!State.Effect.ExternalMotion)
                Player.eocDash = 12;
        }

        private bool WallBlocked() {
            //水、蜂蜜、微光里位移减半,别当撞墙
            if (Player.wet || Player.honeyWet || Player.shimmerWet) {
                blockedFrames = 0;
                return false;
            }
            float expected = State.CurrentSpeed;
            if (expected < 2f)
                return false;
            float actual = Vector2.Dot(Player.position - preMovePosition, State.Direction);
            if (actual < expected * 0.25f)
                blockedFrames++;
            else
                blockedFrames = 0;
            return blockedFrames >= WallFramesToStop;
        }

        // ---------------------------------------------------------------- 撞击

        /// <summary>SweepHits 扫到本帧落点,每只怪只打一次</summary>
        private void SweepHits() {
            Vector2 from = Player.Center;
            Vector2 to = from + Player.velocity;
            int lineWidth = State.Horizontal ? Player.height : Player.width;
            Rectangle playerRect = Player.getRect();

            foreach (NPC npc in Main.ActiveNPCs) {
                // 不排除 immortal:训练假人靶要能撞出伤害数字
                if (npc.friendly || npc.dontTakeDamage)
                    continue;
                if (State.HitNPCs.Contains(npc.whoAmI))
                    continue;
                if (!Player.CanNPCBeHitByPlayerOrPlayerProjectile(npc))
                    continue;

                Rectangle npcRect = npc.getRect();
                npcRect.Inflate(10, 8);
                if (!npcRect.Intersects(playerRect) && !CEUtils.LineThroughRect(from, to, npcRect, lineWidth))
                    continue;

                State.HitNPCs.Add(npc.whoAmI);
                State.HitCount++;

                var hit = new CEDashHit {
                    DamageClass = DamageClass.Generic,
                    Knockback = 6f,
                    PlayerImmuneFrames = 12,
                };
                State.Effect.OnHit(Player, npc, State, ref hit);

                if (hit.Damage > 0) {
                    DamageClass damageClass = hit.DamageClass ?? DamageClass.Generic;
                    int damage = (int)Player.GetTotalDamage(damageClass).ApplyTo(hit.Damage);
                    bool crit = Main.rand.Next(100) < Player.GetTotalCritChance(damageClass);
                    Player.ApplyDamageToNPC(npc, damage, hit.Knockback, State.HorizontalSign(Player), crit, damageClass);
                }
                if (hit.PlayerImmuneFrames > 0)
                    GiveImmunity(hit.PlayerImmuneFrames);
            }
        }

        private void GiveImmunity(int frames) {
            if (!Player.immune || Player.immuneTime < frames) {
                Player.immune = true;
                Player.immuneNoBlink = true;
                Player.immuneTime = frames;
            }
            for (int i = 0; i < Player.hurtCooldowns.Length; i++) {
                if (Player.hurtCooldowns[i] < frames)
                    Player.hurtCooldowns[i] = frames;
            }
        }

        // ---------------------------------------------------------------- 联机

        /// <summary>SendStart 只发效果、方向和强化器,位置和速度走原版玩家同步</summary>
        private void SendStart(CEDashState state) {
            if (Main.netMode != NetmodeID.MultiplayerClient)
                return;
            ModPacket packet = Mod.GetPacket();
            packet.Write((byte)CEMessageType.SyncDashStart);
            packet.Write((byte)Player.whoAmI);
            packet.Write(state.Effect.ID);
            packet.WriteVector2(state.Direction);
            packet.Write(state.Enhancer?.ID ?? string.Empty);
            packet.Send();
        }

        /// <summary>BeginRemote 只做视觉,到时长就结束</summary>
        public void BeginRemote(string effectId, Vector2 direction, string enhancerId) {
            if (Player.whoAmI == Main.myPlayer || Main.dedServ)
                return;
            CEDashEffect effect = CEDashRegistry.GetEffect(effectId);
            if (effect == null)
                return;
            if (State != null)
                End(false);
            State = new CEDashState {
                Effect = effect,
                Enhancer = CEDashRegistry.GetEnhancer(enhancerId),
                Direction = direction == Vector2.Zero ? Vector2.UnitX : direction.SafeNormalize(Vector2.UnitX),
                Duration = Math.Max(1, effect.Duration),
                Remote = true,
            };
            State.Speeds = BuildSpeeds(State.Duration, effect.Distance, effect.EndSpeed(Player, State.Direction), effect.Curve);
            effect.OnStart(Player, State);
            State.Enhancer?.OnStart(Player, State);
        }

        /// <summary>
        /// ModPlayer 没有 DashMovement 与 Update_NPCCollision 之间的钩子,
        /// On_Player.Update_NPCCollision 在 orig 之前调用
        /// </summary>
        internal void PostMovementVanillaCheck() {
            if (Player.whoAmI == Main.myPlayer && !BodyBlocked())
                TryEnhanceVanillaDash();
        }
    }
}
