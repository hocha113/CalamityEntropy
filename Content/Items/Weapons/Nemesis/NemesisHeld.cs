using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Content.Particles.CalamityPorts;
using CalamityEntropy.Core.Graphics;
using InnoVault;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.Nemesis
{
    /// <summary>
    /// ai[0]:0 普通挥砍,1 天罚,2 蓄力旋斩
    /// 模式0/1离散步进(每帧5次)推演刀路插值,刀光走 odr 与 SwordTrail2
    /// </summary>
    internal class NemesisHeld : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Content/Items/Weapons/Nemesis/Nemesis";

        #region 调参旋钮
        //每帧更新次数,决定采样密度与命中冷却基准
        public const int Updates = 16;
        //离散步进频率(次/帧)、基准臂长、绘制偏移与方盒边长(px)
        public const float LegacyUpdates = 5f;
        public const float LegacyLength = 124f;
        public const float LegacyCoreOffset = 11f;
        public const float LegacyBoxSize = 182f;
        public const float ChargeLength = 160f;
        //198x180贴图左下角原点,刀尖距266.9px,半对角133.5px
        public const float BladeReach = 268f;
        public const float HalfBladeDiag = 133.5f;
        public const float HitLineWidth = 56f;
        public const float CutTileWidth = 50f;
        //模式0两轮龙陨星与模式1天罚触发步进序号(不随攻速缩放)
        public const float MeteorVolley1Frac = 0.5f;
        public const int MeteorVolley2 = 50;
        public const int SmiteShotTick = 20;
        public const float SmiteMeleeSize = 1.24f;
        //模式2:蓄满帧、提示帧、旋转帧、发射间隔、角速度(度/帧)、举刀角(度)
        public const int ChargeFrames = 140;
        public const int ChargeCueFrame = 130;
        public const int SpinFrames = 60;
        public const int SpinShotInterval = 4;
        public const float SpinDegPerFrame = 45f;
        public const float ChargePoseDeg = 150f;
        //同目标命中冷却(帧)
        public const int HitCooldownFrames = 10;
        //刀光内外缘占比、历史帧数、环角(度)、淡出起点与白闪帧数
        public const float RibbonInnerFrac = 0.45f;
        public const float EdgeInnerFrac = 0.88f;
        public const int SwingRibbonFrames = 15;
        public const float SpinRibbonDeg = 350f;
        public const float RibbonFadeFrom = 0.7f;
        public const float EmberUntil = 0.6f;
        public const int EdgeFlashFrames = 2;
        public const int BladeFlashFrames = 2;
        public const float ShakeAmp = 8f;
        public const float SpinShakeAmp = 4f;
        //火焰与刃线配色
        public static readonly Color EmberColor1 = new Color(140, 30, 20);
        public static readonly Color EmberColor2 = new Color(255, 210, 120);
        public static readonly Color EdgeColor1 = new Color(255, 230, 170);
        public static readonly Color EdgeColor2 = new Color(255, 255, 240);
        public static readonly Color MarginColor = new Color(255, 50, 50);
        #endregion

        /// <summary>离散挥砍曲线参数(角度为度,速度为度/步,每帧5步)</summary>
        private readonly record struct LegacySwingData(float StarArg, float BaseSpeed, float UpLength, float UpSpeed, float UpSize,
            float DownLength, float DownSpeed, float DownSize, float MinLength, float MaxLength, int Ler1Time, int MaxSwingTime);

        //普通挥砍:Ler1Time/MaxSwingTime 为0时按 useTime 推算
        private static readonly LegacySwingData NormalSwing = new(60f, 4f, 0.08f, 0.1f, 0.012f, 0.01f, 0.1f, 0f, 148f, 173f, 0, 0);
        private static readonly LegacySwingData SmiteSwing = new(13f, 2f, 0.1f, 0.1f, 0.062f, 0.01f, 0.14f, 0f, 160f, 200f, 8, 20);

        private enum ChargePhase : byte
        {
            Charging = 0,
            Released = 1,
        }

        private Player Owner => Main.player[Projectile.owner];
        private int Mode => (int)Projectile.ai[0];
        //刀尖到刀柄可达距离(px)
        private float Reach => BladeReach * Projectile.scale * bladeScaleMul * reachMul;
        private Vector2 HiltPos => Projectile.Center + Projectile.rotation.ToRotationVector2() * hiltOffset;
        private Vector2 TipPos => HiltPos + Projectile.rotation.ToRotationVector2() * Reach;

        private bool initialized;
        private int facing = 1;
        private float aim;
        private float atkSpeed = 1f;
        private float counter;
        private bool healOrbsSpawned;
        private bool shookThisSwing;
        private int volley1Tick;
        private bool volley1;
        private bool volley2;
        private bool shotFired;
        private float bladeScaleMul = 1f;
        private float reachMul = 1f;
        private float hiltOffset;
        private float boxDistance;
        private float meleeSize = 1f;
        private int bladeFlashTicks;

        //预推演刀路缓存:相对角(弧度)、臂长、刀体缩放
        private float[] legacyRot;
        private float[] legacyLen;
        private float[] legacyScale;

        //模式2蓄力阶段,所有者经 SendExtraAI 同步
        private ChargePhase phase = ChargePhase.Charging;
        private int chargeTicks;
        private int spinTicks;
        private bool cuePlayed;

        //刀光旋转历史与包络
        private readonly List<float> odr = new List<float>();
        private int ribbonCap = SwingRibbonFrames * Updates;
        private float ribbonAlpha;
        private int edgeFlashTicks;
        private int ribbonSense = 1;

        public override void SetDefaults() {
            Projectile.DamageType = DamageClass.Melee;
            Projectile.width = 1;
            Projectile.height = 1;
            Projectile.friendly = true;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = HitCooldownFrames * Updates;
            Projectile.timeLeft = 100000;
            Projectile.MaxUpdates = Updates;
        }

        public override void SendExtraAI(BinaryWriter writer) {
            writer.Write((byte)phase);
            writer.Write(chargeTicks);
            writer.Write(spinTicks);
        }

        public override void ReceiveExtraAI(BinaryReader reader) {
            ChargePhase incoming = (ChargePhase)reader.ReadByte();
            chargeTicks = reader.ReadInt32();
            spinTicks = reader.ReadInt32();
            if (incoming == ChargePhase.Released && phase != ChargePhase.Released) {
                //远端释放时白闪并重置环形刀光
                bladeFlashTicks = BladeFlashFrames * Updates;
                odr.Clear();
            }
            phase = incoming;
        }

        private void Initialize(Player owner) {
            initialized = true;
            facing = Projectile.velocity.X != 0 ? Math.Sign(Projectile.velocity.X) : owner.direction;
            aim = Projectile.velocity.LengthSquared() > 0.01f ? Projectile.velocity.ToRotation() : (facing > 0 ? 0f : MathHelper.Pi);
            atkSpeed = MathHelper.Clamp(owner.GetWeaponAttackSpeed(owner.HeldItem), 0.2f, 5f);
            Projectile.scale = owner.GetAdjustedItemScale(owner.HeldItem);
            meleeSize = Projectile.scale * (Mode == 1 ? SmiteMeleeSize : 1f);
            switch (Mode) {
                case 1:
                    BuildLegacyTrajectory(SmiteSwing, 0);
                    break;
                case 2:
                    //按实际角速度算采样数,使刀环覆盖 SpinRibbonDeg 度
                    float degPerUpdate = SpinDegPerFrame * atkSpeed / Updates;
                    ribbonCap = Math.Max(8, (int)(SpinRibbonDeg / degPerUpdate));
                    SetArm(ChargeLength, 1f);
                    break;
                default:
                    int useTime = owner.HeldItem.useTime > 0 ? owner.HeldItem.useTime : 18;
                    volley1Tick = (int)(useTime * MeteorVolley1Frac);
                    BuildLegacyTrajectory(NormalSwing, useTime);
                    SoundEngine.PlaySound(SoundID.Item71, owner.position);
                    break;
            }
        }

        //预推演离散刀路:起速段加速放大,后段减速,每5步钳位臂长
        private void BuildLegacyTrajectory(in LegacySwingData d, int useTime) {
            int maxSwingTime = d.MaxSwingTime > 0 ? d.MaxSwingTime : useTime;
            int ler1Time = d.Ler1Time > 0 ? d.Ler1Time : (int)(maxSwingTime * 0.4f);
            float speedUp = 1f / atkSpeed;
            int total = Math.Max(2, (int)Math.Ceiling(maxSwingTime * LegacyUpdates * speedUp));
            legacyRot = new float[total];
            legacyLen = new float[total];
            legacyScale = new float[total];
            float rot = -MathHelper.ToRadians(d.StarArg);
            float speed = MathHelper.ToRadians(d.BaseSpeed) / speedUp;
            float length = LegacyLength;
            float scale = 1f;
            for (int t = 0; t < total; t++) {
                bool up = t < ler1Time * speedUp;
                length *= up ? 1f + d.UpLength / LegacyUpdates : 1f - d.DownLength / LegacyUpdates;
                rot += speed;
                speed *= up ? 1f + d.UpSpeed / LegacyUpdates : 1f - d.DownSpeed / LegacyUpdates / speedUp;
                scale += up ? d.UpSize : -d.DownSize;
                if (t % (int)LegacyUpdates == (int)LegacyUpdates - 1) {
                    length = MathHelper.Clamp(length, d.MinLength, d.MaxLength);
                }
                legacyRot[t] = rot;
                legacyLen[t] = length;
                legacyScale[t] = scale;
            }
        }

        //按近战缩放计算刀身中心距与刀柄偏移
        private void SetArm(float length, float legacyBladeScale) {
            bladeScaleMul = legacyBladeScale * (Mode == 1 ? SmiteMeleeSize : 1f);
            boxDistance = length * (1f + (meleeSize - 1f) / 2f);
            hiltOffset = boxDistance - LegacyCoreOffset - HalfBladeDiag * Projectile.scale * bladeScaleMul;
        }

        public override void AI() {
            Player owner = Owner;
            if (!owner.active || owner.dead || owner.HeldItem.type != ModContent.ItemType<Nemesis>()) {
                Projectile.Kill();
                return;
            }
            if (!initialized) {
                Initialize(owner);
            }

            Projectile.timeLeft = 3;
            Projectile.Center = owner.MountedCenter;
            owner.heldProj = Projectile.whoAmI;
            owner.itemTime = 2;
            owner.itemAnimation = 2;
            owner.direction = facing;

            bool alive = Mode switch {
                1 => UpdateLegacySwing(owner, true),
                2 => UpdateCharge(owner),
                _ => UpdateLegacySwing(owner, false),
            };
            if (!alive) {
                return;
            }

            owner.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, Projectile.rotation - MathHelper.PiOver2);
            if (counter % Updates == 0) {
                //刀光亮时满光,蓄力期仅刀尖微亮
                float glow = ribbonAlpha > 0.05f ? 1f : (Mode == 2 ? 0.35f : 0f);
                if (glow > 0f) {
                    Lighting.AddLight(TipPos, 1f * glow, 0.55f * glow, 0.2f * glow);
                }
            }

            counter++;
            if (edgeFlashTicks > 0) {
                edgeFlashTicks--;
            }
            if (bladeFlashTicks > 0) {
                bladeFlashTicks--;
            }
        }

        #region 模式 0 / 1:旧版挥砍与天罚
        private bool UpdateLegacySwing(Player owner, bool smite) {
            int last = legacyRot.Length - 1;
            float tau = counter * LegacyUpdates / Updates;
            if (tau >= last) {
                Finish(owner);
                return false;
            }
            int i = (int)tau;
            float f = tau - i;
            float rel = MathHelper.Lerp(legacyRot[i], legacyRot[i + 1], f);
            SetArm(MathHelper.Lerp(legacyLen[i], legacyLen[i + 1], f), MathHelper.Lerp(legacyScale[i], legacyScale[i + 1], f));
            ribbonSense = facing;
            //起始朝向相对瞄准回转90度,再叠加起手角与转角
            Projectile.rotation = aim + facing * (rel - MathHelper.PiOver2);
            float progress = tau / last;
            ribbonAlpha = 1f - MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((progress - RibbonFadeFrom) / (1f - RibbonFadeFrom), 0f, 1f));

            if (smite) {
                if (!shotFired && tau >= SmiteShotTick) {
                    shotFired = true;
                    bladeFlashTicks = BladeFlashFrames * Updates;
                    edgeFlashTicks = EdgeFlashFrames * Updates;
                    SoundEngine.PlaySound(SoundID.Item69, owner.position);
                    if (Main.myPlayer == Projectile.owner) {
                        FireSmite(owner);
                    }
                }
            }
            else {
                if (!volley1 && tau >= volley1Tick) {
                    volley1 = true;
                    if (Main.myPlayer == Projectile.owner) {
                        FireMeteors(owner);
                    }
                }
                if (!volley2 && tau >= MeteorVolley2) {
                    volley2 = true;
                    if (Main.myPlayer == Projectile.owner) {
                        FireMeteors(owner);
                    }
                }
            }
            if (!Main.dedServ && progress < EmberUntil && counter % 2 == 0) {
                SpawnTipEmber(facing);
            }
            RecordRibbon(facing);
            return true;
        }

        private void FireMeteors(Player owner) {
            Vector2 mouse = Main.MouseWorld;
            Vector2 aimUnit = (mouse - owner.MountedCenter).SafeNormalize(Vector2.UnitX * facing);
            Vector2 orig = owner.MountedCenter + aimUnit * 80f + new Vector2(0, -800);
            Vector2 toMouse = (mouse - orig).SafeNormalize(Vector2.UnitY);
            IEntitySource src = owner.GetSource_ItemUse(owner.HeldItem);
            int type = ModContent.ProjectileType<NemesisProj>();
            for (int i = 0; i < 3; i++) {
                Vector2 spawnPos = orig + toMouse * 600f;
                spawnPos.X += Main.rand.Next(-260, 260);
                spawnPos.Y -= 660;
                Vector2 vel = (mouse - spawnPos).SafeNormalize(Vector2.UnitY) * 26f;
                vel = vel.RotatedByRandom(0.2f) * Main.rand.NextFloat(0.6f, 1.33f);
                Projectile.NewProjectile(src, spawnPos, vel, type, Projectile.damage / 4, Projectile.knockBack, owner.whoAmI, 0f, 0f);
            }
        }

        private void FireSmite(Player owner) {
            Vector2 pos = Main.MouseWorld;
            pos.Y -= 800;
            pos.X -= facing * 320;
            Vector2 vel = new Vector2(facing * 2, 6);
            Projectile.NewProjectile(owner.GetSource_ItemUse(owner.HeldItem), pos, vel, ModContent.ProjectileType<EXNemesisProj>(),
                Projectile.damage * 5, Projectile.knockBack, owner.whoAmI, 0f, 0f);
        }
        #endregion

        #region 模式 2:蓄力旋斩
        private bool UpdateCharge(Player owner) {
            int sense = facing;
            ribbonSense = sense;
            if (phase == ChargePhase.Charging) {
                int chargeFrame = chargeTicks / Updates;
                float progress = MathHelper.Clamp(chargeFrame / (float)ChargeFrames, 0f, 1f);
                //举过头顶蓄力,临近蓄满时微颤
                float tremble = progress > 0.8f ? (float)Math.Sin(counter * 1.3f) * 0.8f * (progress - 0.8f) / 0.2f : 0f;
                Projectile.rotation = aim - facing * MathHelper.ToRadians(ChargePoseDeg + tremble);
                ribbonAlpha = 0f;
                if (!cuePlayed && chargeFrame >= ChargeCueFrame) {
                    cuePlayed = true;
                    edgeFlashTicks = EdgeFlashFrames * Updates;
                    SoundEngine.PlaySound(SoundID.Item4, Projectile.Center);
                }
                if (!Main.dedServ && chargeTicks % 2 == 0) {
                    SpawnChargeMote(progress);
                }
                if (Main.myPlayer == Projectile.owner && !Main.mouseRight) {
                    if (chargeFrame >= ChargeFrames) {
                        phase = ChargePhase.Released;
                        spinTicks = 0;
                        bladeFlashTicks = BladeFlashFrames * Updates;
                        odr.Clear();
                        Projectile.netUpdate = true;
                    }
                    else {
                        //未满松手直接取消
                        Finish(owner);
                        return false;
                    }
                }
                chargeTicks++;
                return true;
            }

            //释放:首帧半径骤增后高速旋转并定间隔发火焰斩
            float envelope = MathHelper.Clamp(1f - spinTicks / (10f * Updates), 0f, 1f);
            reachMul = 1.1f + 0.15f * envelope;
            SetArm(ChargeLength, 1f + 0.1f * envelope);
            Projectile.rotation += sense * MathHelper.ToRadians(SpinDegPerFrame * atkSpeed) / Updates;
            int fadeStart = (SpinFrames - 10) * Updates;
            ribbonAlpha = spinTicks > fadeStart ? 1f - (spinTicks - fadeStart) / (10f * Updates) : 1f;
            if (spinTicks % (SpinShotInterval * Updates) == 0) {
                SoundEngine.PlaySound(SoundID.Item71, owner.position);
                if (Main.myPlayer == Projectile.owner) {
                    FireCrescent(owner);
                }
            }
            if (!Main.dedServ && spinTicks % 4 == 0) {
                SpawnTipEmber(sense);
            }
            RecordRibbon(sense);
            spinTicks++;
            if (spinTicks >= SpinFrames * Updates) {
                Finish(owner);
                return false;
            }
            return true;
        }

        private void FireCrescent(Player owner) {
            Vector2 aimUnit = (Main.MouseWorld - owner.MountedCenter).SafeNormalize(Vector2.UnitX * facing);
            Vector2 spawnPos = owner.MountedCenter + aimUnit * 80f;
            Vector2 vel = (aimUnit * 20f * atkSpeed).RotatedByRandom(0.66f);
            Projectile.NewProjectile(owner.GetSource_ItemUse(owner.HeldItem), spawnPos, vel, ModContent.ProjectileType<NemesisAlt>(),
                Projectile.damage * 10, Projectile.knockBack, owner.whoAmI, 0f, 0f);
        }

        private void SpawnChargeMote(float progress) {
            //火星向刀尖汇聚
            float radius = 120f * (1f - progress) + 12f;
            Vector2 tip = TipPos;
            Vector2 pos = tip + CEUtils.randomRot().ToRotationVector2() * radius;
            Vector2 vel = (tip - pos) / 8f;
            Color color = Main.rand.NextBool() ? Color.OrangeRed : Color.Gold;
            PRTLoader.NewParticle<PRT_Light>(pos, vel, color, Main.rand.NextFloat(0.5f, 0.9f)).Configure(0.8f, lifetime: 12);
        }
        #endregion

        private void Finish(Player owner) {
            owner.itemTime = 1;
            owner.itemAnimation = 1;
            Projectile.Kill();
        }

        #region 刀光采样
        //刀光头钉在当前刀角:前进追加,回退裁掉超前采样
        private void RecordRibbon(int sense) {
            float rot = Projectile.rotation;
            if (odr.Count == 0) {
                odr.Add(rot);
                return;
            }
            float d = sense * MathHelper.WrapAngle(rot - odr[odr.Count - 1]);
            if (d > 0.0001f) {
                odr.Add(rot);
            }
            else if (d < -0.0001f) {
                while (odr.Count > 0 && sense * MathHelper.WrapAngle(odr[odr.Count - 1] - rot) > 0.0005f) {
                    odr.RemoveAt(odr.Count - 1);
                }
                odr.Add(rot);
            }
            while (odr.Count > ribbonCap) {
                odr.RemoveAt(0);
            }
        }

        private void SpawnTipEmber(int sense) {
            Vector2 tangent = (Projectile.rotation + sense * MathHelper.PiOver2).ToRotationVector2();
            Vector2 pos = HiltPos + Projectile.rotation.ToRotationVector2() * Reach * Main.rand.NextFloat(0.75f, 1f);
            Vector2 vel = tangent * Main.rand.NextFloat(2f, 5f) + CEUtils.randomPointInCircle(1.5f);
            PRTLoader.NewParticle<PRT_FlameCal>(pos, vel, Color.Gold, 0.05f).Configure(18, Main.rand.NextFloat(0.3f, 0.5f), Color.Firebrick);
        }
        #endregion

        #region 碰撞与命中
        public override bool? CanDamage() {
            if (Mode == 2 && phase != ChargePhase.Released) {
                return false;
            }
            return null;
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            //刀身线段外并入中心方盒判定
            if (CEUtils.LineThroughRect(HiltPos, TipPos, targetHitbox, (int)(HitLineWidth * Projectile.scale))) {
                return true;
            }
            int box = (int)(LegacyBoxSize * meleeSize);
            Vector2 boxCenter = Projectile.Center + Projectile.rotation.ToRotationVector2() * boxDistance;
            return Utils.CenteredRectangle(boxCenter, new Vector2(box)).Intersects(targetHitbox);
        }

        public override void CutTiles() {
            Utils.PlotTileLine(HiltPos, TipPos, CutTileWidth * Projectile.scale, DelegateMethods.CutTiles);
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) {
            int dir = Math.Sign(target.Center.X - Owner.Center.X);
            modifiers.HitDirectionOverride = dir == 0 ? facing : dir;
            //右键蓄力旋斩本体倍率减半
            if (Mode == 2) {
                modifiers.SourceDamage *= 0.5f;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            Player owner = Owner;
            if (!healOrbsSpawned) {
                healOrbsSpawned = true;
                if (Main.myPlayer == Projectile.owner) {
                    IEntitySource src = owner.GetSource_ItemUse(owner.HeldItem);
                    int type = ModContent.ProjectileType<NemesisProj>();
                    for (int i = 0; i < 6; i++) {
                        Projectile.NewProjectile(src, target.Center, CEUtils.randVr(3, 18), type, Projectile.damage
                            , Projectile.knockBack, owner.whoAmI, 1f, 0f);
                    }
                }
            }
            if (Main.dedServ) {
                return;
            }

            Vector2 tangent = (Projectile.rotation + ribbonSense * MathHelper.PiOver2).ToRotationVector2();
            //单次挥砍仅震屏一次
            if (!shookThisSwing) {
                shookThisSwing = true;
                ScreenShaker.AddShake(new ScreenShaker.ScreenShake(tangent, Mode == 2 ? SpinShakeAmp : ShakeAmp));
            }
            CEUtils.PlaySound("SwordHit" + Main.rand.Next(2), Main.rand.NextFloat(0.85f, 1.05f), target.Center, 6, 0.6f * CEUtils.WeapSound);

            for (int i = 0; i < 16; i++) {
                Vector2 vel = tangent.RotatedByRandom(0.46f) * Main.rand.NextFloat(16f, 30f);
                PRTLoader.NewParticle<PRT_GlowSparkCal>(target.Center, vel, Color.Gold * 1.5f, Projectile.scale * 0.06f)
                    .Configure(false, 14, new Vector2(0.3f, 1f));
            }
            for (int i = 0; i < 12; i++) {
                Vector2 vel = CEUtils.randomRot().ToRotationVector2() * Main.rand.NextFloat(8f, 14f);
                Color color = Main.rand.NextBool() ? Color.OrangeRed : Color.Gold;
                PRTLoader.NewParticle<PRT_GlowSparkCal>(target.Center, vel, color, 0.06f * Main.rand.NextFloat(0.65f, 1f))
                    .Configure(false, 11, new Vector2(3f, 0.4f), true);
            }
            PRTLoader.NewParticle<PRT_ShineParticle>(target.Center, Vector2.Zero, new Color(255, 200, 120), 2.2f)
                .Configure(1f, true, PRTDrawModeEnum.AdditiveBlend, 0f, 8);
            PRTLoader.NewParticle<PRT_ShineParticle>(target.Center, Vector2.Zero, Color.White, 1.2f)
                .Configure(1f, true, PRTDrawModeEnum.AdditiveBlend, 0f, 6);
        }
        #endregion

        #region 绘制
        public override bool ShouldUpdatePosition() => false;

        public override bool PreDraw(ref Color lightColor) {
            Player owner = Owner;
            //主刀光扫掠体,噪声随挥舞方向滚动
            DrawRibbon(RibbonInnerFrac, 1f, ribbonAlpha, CEExtraAssets.MotionTrail2, CEExtraAssets.TurbulentNoise, EmberColor1, EmberColor2, 12f * ribbonSense);
            //天罚与蓄满提示时的刃线白闪
            if (edgeFlashTicks > 0) {
                float edgeAlpha = edgeFlashTicks / (float)(EdgeFlashFrames * Updates);
                DrawRibbon(EdgeInnerFrac, 1.02f, edgeAlpha * Math.Max(ribbonAlpha, 0.35f), CEExtraAssets.MotionTrail2, CEExtraAssets.white, EdgeColor1, EdgeColor2, 0f);
            }

            Texture2D tex = Projectile.GetTexture();
            int drawDir = ribbonSense;
            Vector2 origin = drawDir > 0 ? new Vector2(0, tex.Height) : new Vector2(tex.Width, tex.Height);
            SpriteEffects effect = drawDir > 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
            float rot = drawDir > 0 ? Projectile.rotation + MathHelper.PiOver4 : Projectile.rotation + MathHelper.Pi * 0.75f;
            Vector2 drawPos = HiltPos + owner.gfxOffY * Vector2.UnitY - Main.screenPosition;
            float drawScale = Projectile.scale * bladeScaleMul;

            //模式1/2红色旋转描边,蓄力期随进度显现
            if (Mode != 0) {
                float marginMul = 1f;
                if (Mode == 2 && phase == ChargePhase.Charging) {
                    marginMul = 0.4f + 0.6f * MathHelper.Clamp(chargeTicks / (float)(ChargeFrames * Updates), 0f, 1f);
                }
                VaultUtils.DrawRotatingMarginEffect(Main.spriteBatch, tex, (int)counter, drawPos, null, MarginColor * marginMul, rot, origin, drawScale, effect);
            }

            if (bladeFlashTicks > 0) {
                //天罚与旋斩释放时的整刀白闪
                float strength = bladeFlashTicks / (float)(BladeFlashFrames * Updates);
                Effect white = CEEffectAssets.WhiteTrans;
                Main.spriteBatch.End();
                Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, white, Main.GameViewMatrix.TransformationMatrix);
                white.Parameters["strength"].SetValue(strength);
                white.CurrentTechnique.Passes[0].Apply();
                Main.EntitySpriteDraw(tex, drawPos, null, Color.White, rot, origin, drawScale, effect);
                Main.spriteBatch.ExitShaderRegion();
            }
            else {
                Main.EntitySpriteDraw(tex, drawPos, null, Color.White, rot, origin, drawScale, effect);
            }

            if (Mode == 2 && phase == ChargePhase.Charging) {
                int chargeFrame = chargeTicks / Updates;
                if (chargeFrame < ChargeFrames) {
                    CEUtils.DrawChargeBar(2f, owner.MountedCenter + new Vector2(0, 60) - Main.screenPosition, chargeFrame / (float)ChargeFrames, Color.OrangeRed);
                }
            }
            return false;
        }

        private void DrawRibbon(float innerFrac, float outerMul, float alpha, Texture2D shape, Texture2D noise, Color color1, Color color2, float scroll) {
            if (odr.Count < 2 || alpha <= 0.01f || shape == null || noise == null) {
                return;
            }
            float reach = hiltOffset + Reach;
            Vector2 center = Projectile.Center - Main.screenPosition;
            List<ColoredVertex> ve = new List<ColoredVertex>(odr.Count * 2);
            for (int i = 0; i < odr.Count; i++) {
                float u = i / (float)(odr.Count - 1);
                Vector2 dir = odr[i].ToRotationVector2();
                ve.Add(new ColoredVertex(center + dir * reach * outerMul, new Vector3(u, 1f, 1f), Color.White));
                ve.Add(new ColoredVertex(center + dir * reach * innerFrac, new Vector3(u, 0f, 1f), Color.White));
            }

            GraphicsDevice gd = Main.graphics.GraphicsDevice;
            SpriteBatch sb = Main.spriteBatch;
            Effect shader = CEEffectAssets.SwordTrail2;
            sb.End();
            sb.Begin(SpriteSortMode.Immediate, BlendState.Additive, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
            shader.Parameters["color1"].SetValue(color1.ToVector4());
            shader.Parameters["color2"].SetValue(color2.ToVector4());
            shader.Parameters["alpha"].SetValue(alpha);
            shader.Parameters["uTime"].SetValue(Main.GlobalTimeWrappedHourly * scroll);
            shader.CurrentTechnique.Passes["EffectPass"].Apply();
            gd.Textures[0] = shape;
            gd.Textures[1] = noise;
            gd.DrawUserPrimitives(PrimitiveType.TriangleStrip, ve.ToArray(), 0, ve.Count - 2);
            sb.ExitShaderRegion();
        }
        #endregion
    }
}
