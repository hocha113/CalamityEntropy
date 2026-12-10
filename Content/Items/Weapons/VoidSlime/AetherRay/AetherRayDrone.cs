using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.Particles;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.AetherRay
{
    /// <summary>以太射线浮游炮,不占召唤栏且无接触伤,收起武器2秒后消失,过载时回身边供能</summary>
    //ai[0]目标NPC(-1无,主人端同步);每帧仅在最后一次更新执行逻辑
    public class AetherRayDrone : ModProjectile
    {
        #region 调参旋钮
        public const int NoTarget = -1;                 //ai[0]无目标
        public const float TargetRange = 1600f;         //索敌半径(px,100格,自玩家计)
        public const int RetargetInterval = 10;         //帧
        public const float HoverDistance = 180f;        //目标边缘悬停距(px)
        public const float HoverLift = 60f;             //悬停上抬(px)
        public const float IdleBack = 34f;              //待机肩后偏移(px)
        public const float IdleLift = 40f;
        public const float OverloadBack = 22f;          //过载贴身偏移(px)
        public const float OverloadLift = 54f;
        public const float FollowRate = 0.14f;
        public const float MaxStep = 30f;               //px/帧
        public const float SnapDistance = 2400f;        //闪回阈值(px)
        public const float BobAmplitude = 4f;           //悬浮起伏(px)
        public const float BobRate = 2.6f;              //rad/秒
        public const float TurnRate = 0.3f;             //rad/帧
        public const int LingerFrames = 120;            //收起留存(帧,2秒)
        public const int FadeFrames = 20;               //淡出(帧)
        public const int KeepAliveFrames = 3;
        public const int HitboxSize = 24;               //px
        public const float OverloadBlendRate = 0.15f;
        public const float MinVisible = 0.01f;
        //相对贴图中心(30x26,镜头+X)
        public const float MuzzleForward = 13f;         //镜头前缘
        public const float LensX = 7f;
        public const float LensY = 1f;
        public const float ThrusterX = -14f;
        public const float ThrusterY = 0f;
        //供能光带
        public const float RibbonHalfWidth = 5f;        //px
        public const float RibbonCoreRatio = 0.4f;
        public const float RibbonWave = 6f;             //摆幅(px)
        public const float RibbonWaveLength = 70f;      //px
        public const float RibbonFlow = 9f;             //rad/秒
        public const float RibbonSpacing = 8f;          //折线点距(px)
        public const float RibbonIntensity = 0.9f;
        public const float RibbonHueSpan = 1f;          //色相圈数
        //绘制与粒子
        public const float BodySelfLight = 0.35f;
        public const float LensGlowSize = 24f;          //px
        public const float LensGlowIdle = 0.5f;
        public const float FlashDecay = 0.8f;
        public const float FlashGrow = 0.8f;
        public const float ThrusterGlowSize = 18f;      //px
        public const float ThrusterGlowOpacity = 0.6f;
        public const float LightStrength = 0.4f;
        public const int ThrusterMoteInterval = 6;      //帧
        public const float ThrusterMoteSpeed = 1.5f;    //px/帧
        public const float ThrusterMoteMinScale = 0.15f;
        public const float ThrusterMoteMaxScale = 0.25f;
        public const int ThrusterMoteLife = 16;         //帧
        public const float SpawnVolume = 0.45f;
        public const int SoundInstances = 2;
        public static readonly Color LensColor = new(85, 138, 255);
        public static readonly Color ThrusterColor = new(136, 35, 159);
        public static readonly Color RibbonCore = new(223, 248, 255);
        #endregion

        private static readonly List<Vector2> ribbonPoints = new();

        private int age;
        private int linger;         //各端自数,未手持武器的帧数
        private int retargetTimer;  //仅拥有者
        private bool pendingShot;   //仅拥有者,Shoot 置位,下一次逻辑消费
        private float flash;
        private float overloadVisual;

        private bool Flipped => Math.Abs(MathHelper.WrapAngle(Projectile.rotation)) > MathHelper.PiOver2;

        public static AetherRayDrone Find(int owner) {
            int type = ModContent.ProjectileType<AetherRayDrone>();
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.owner == owner && p.type == type && p.ModProjectile is AetherRayDrone drone) {
                    return drone;
                }
            }
            return null;
        }

        /// <summary>由物品Shoot置位,同帧多调仅发一发</summary>
        public static void RequestShot(int owner) {
            AetherRayDrone drone = Find(owner);
            if (drone != null) {
                drone.pendingShot = true;
            }
        }

        /// <summary>激光弹各端首更新回调,驱动镜头闪光</summary>
        public static void OnBoltFired(int owner) {
            AetherRayDrone drone = Find(owner);
            if (drone != null) {
                drone.flash = 1f;
            }
        }

        public override void SetDefaults() {
            Projectile.width = Projectile.height = HitboxSize;
            Projectile.friendly = false;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.netImportant = true;
            Projectile.timeLeft = KeepAliveFrames;
        }

        public override void OnSpawn(IEntitySource source) {
            Projectile.ai[0] = NoTarget;
        }

        public override void AI() {
            Projectile.timeLeft = KeepAliveFrames;
            if (!Projectile.FinalExtraUpdate()) {
                return;
            }
            age++;
            Player player = Main.player[Projectile.owner];
            bool owner = Projectile.owner == Main.myPlayer;
            bool held = player.active && !player.dead && player.HeldItem.type == ModContent.ItemType<AetherRay>();
            linger = held ? 0 : linger + 1;
            if (!player.active || (owner && (player.dead || linger >= LingerFrames))) {
                Projectile.Kill();
                return;
            }
            AetherRayHeld gun = held ? AetherRayHeld.Find(Projectile.owner) : null;
            bool overloaded = gun != null && gun.Overloaded;
            overloadVisual = MathHelper.Lerp(overloadVisual, overloaded ? 1f : 0f, OverloadBlendRate);
            NPC target = FindTarget(player, owner);
            Vector2 goal = overloaded ? Anchor(player, OverloadBack, OverloadLift)
                : target != null ? HoverPoint(player, target)
                : Anchor(player, IdleBack, IdleLift);
            Move(goal);
            float heading = overloaded ? Projectile.AngleTo(gun.CorePoint)
                : target != null ? Projectile.AngleTo(target.Center)
                : player.direction > 0 ? 0f : MathHelper.Pi;
            Projectile.rotation = CEUtils.RotateTowardsAngle(Projectile.rotation, heading, TurnRate);
            if (owner && pendingShot) {
                pendingShot = false;
                if (!overloaded && target != null) {
                    Fire(player, target);
                }
            }
            flash *= FlashDecay;
            Projectile.Opacity = MathHelper.Clamp((LingerFrames - linger) / (float)FadeFrames, 0f, 1f);
            Lighting.AddLight(Projectile.Center, LensColor.ToVector3() * LightStrength * Projectile.Opacity);
            if (!Main.dedServ) {
                Visuals();
            }
        }

        private NPC FindTarget(Player player, bool owner) {
            NPC current = Valid((int)Projectile.ai[0], player);
            if (!owner) {
                return current;
            }
            retargetTimer++;
            if (current != null && retargetTimer < RetargetInterval) {
                return current;
            }
            retargetTimer = 0;
            NPC next = CEUtils.FindTarget_HomingProj(Projectile, player.Center, TargetRange);
            float index = next?.whoAmI ?? NoTarget;
            if (index != Projectile.ai[0]) {
                Projectile.ai[0] = index;
                Projectile.netUpdate = true;
            }
            return next;
        }

        private NPC Valid(int index, Player player) {
            if (index < 0 || index >= Main.maxNPCs) {
                return null;
            }
            NPC npc = Main.npc[index];
            return npc.CanBeChasedBy(Projectile) && player.DistanceSQ(npc.Center) <= TargetRange * TargetRange ? npc : null;
        }

        private static Vector2 HoverPoint(Player player, NPC target) {
            Vector2 away = (player.Center - target.Center).SafeNormalize(-Vector2.UnitY);
            float edge = Math.Max(target.width, target.height) * 0.5f;
            return target.Center + away * (HoverDistance + edge) - Vector2.UnitY * HoverLift;
        }

        private static Vector2 Anchor(Player player, float back, float lift) {
            return player.Center + new Vector2(-player.direction * back, -lift * player.gravDir);
        }

        private void Move(Vector2 goal) {
            goal.Y += MathF.Sin(Main.GlobalTimeWrappedHourly * BobRate + Projectile.identity) * BobAmplitude;
            Vector2 delta = goal - Projectile.Center;
            if (delta.LengthSquared() > SnapDistance * SnapDistance) {
                Projectile.Center = goal;
                Projectile.velocity = Vector2.Zero;
                return;
            }
            Vector2 step = delta * FollowRate;
            if (step.LengthSquared() > MaxStep * MaxStep) {
                step = step.SafeNormalize(Vector2.Zero) * MaxStep;
            }
            Projectile.velocity = step;
            Projectile.Center += step;
        }

        private void Fire(Player player, NPC target) {
            Item item = player.HeldItem;
            float travel = Projectile.Distance(target.Center) / (AetherRayBolt.Speed * AetherRayBolt.UpdatesPerFrame);
            Vector2 dir = (target.Center + target.velocity * travel - Projectile.Center).SafeNormalize(Vector2.UnitX * player.direction);
            //刷新当前武器暴击供激光弹继承
            Projectile.CritChance = player.GetWeaponCrit(item);
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center + dir * MuzzleForward, dir * AetherRayBolt.Speed,
                ModContent.ProjectileType<AetherRayBolt>(), player.GetWeaponDamage(item), player.GetWeaponKnockback(item), Projectile.owner);
            Projectile.rotation = dir.ToRotation();
        }

        private Vector2 Part(float x, float y) {
            Vector2 forward = Projectile.rotation.ToRotationVector2();
            float flip = Flipped ? -1f : 1f;
            return Projectile.Center + forward * x + forward.RotatedBy(MathHelper.PiOver2) * (y * flip);
        }

        private void Visuals() {
            if (age == 1) {
                CEUtils.PlaySound("CogflyActive", 1f, Projectile.Center, SoundInstances, SpawnVolume);
            }
            if (age % ThrusterMoteInterval == 0) {
                Vector2 back = -Projectile.rotation.ToRotationVector2();
                PRTLoader.NewParticle<PRT_Light>(Part(ThrusterX, ThrusterY), back * ThrusterMoteSpeed, ThrusterColor,
                    Main.rand.NextFloat(ThrusterMoteMinScale, ThrusterMoteMaxScale)).Configure(Projectile.Opacity, lifetime: ThrusterMoteLife);
            }
        }

        public override bool? CanDamage() {
            return false;
        }

        public override bool ShouldUpdatePosition() {
            return false;
        }

        public override bool PreDraw(ref Color lightColor) {
            float opacity = Projectile.Opacity;
            if (overloadVisual > MinVisible && AetherRayHeld.Find(Projectile.owner) is AetherRayHeld gun) {
                DrawRibbon(Part(LensX, LensY), gun.CorePoint, opacity * overloadVisual);
            }
            Texture2D texture = TextureAssets.Projectile[Type].Value;
            Color body = Color.Lerp(lightColor, Color.White, BodySelfLight) * opacity;
            Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, null, body, Projectile.rotation, texture.Size() * 0.5f, Projectile.scale, Flipped ? SpriteEffects.FlipVertically : SpriteEffects.None);

            Texture2D glow = GodDraw.Glow;
            Color lens = Color.Lerp(LensColor, AetherRayBeam.RainbowColor(0f), overloadVisual);
            GodDraw.BeginAdditive();
            GodDraw.Centered(glow, Part(LensX, LensY), GodDraw.Add(lens, (LensGlowIdle + flash) * opacity), 0f, LensGlowSize * (1f + FlashGrow * flash) / glow.Width);
            GodDraw.Centered(glow, Part(ThrusterX, ThrusterY), GodDraw.Add(ThrusterColor, ThrusterGlowOpacity * opacity), 0f, ThrusterGlowSize / glow.Width);
            GodDraw.End();
            return false;
        }

        //两端固定的摆动彩虹光带与白芯
        private static void DrawRibbon(Vector2 from, Vector2 to, float opacity) {
            Vector2 delta = to - from;
            float length = delta.Length();
            if (length < RibbonSpacing) {
                return;
            }
            Vector2 normal = (delta / length).RotatedBy(MathHelper.PiOver2);
            int count = (int)(length / RibbonSpacing) + 2;
            float time = Main.GlobalTimeWrappedHourly * RibbonFlow;
            ribbonPoints.Clear();
            for (int i = 0; i < count; i++) {
                float t = i / (float)(count - 1);
                float wave = MathF.Sin(t * length / RibbonWaveLength * MathHelper.TwoPi - time) * RibbonWave * MathF.Sin(t * MathHelper.Pi);
                ribbonPoints.Add(from + delta * t + normal * wave);
            }
            GodDraw.BeginAdditive();
            GodDraw.Strip(GodDraw.SoftLine, ribbonPoints, t => RibbonHalfWidth, t => GodDraw.Add(AetherRayBeam.RainbowColor(t * RibbonHueSpan), RibbonIntensity * opacity));
            GodDraw.Strip(GodDraw.SoftLine, ribbonPoints, t => RibbonHalfWidth * RibbonCoreRatio, t => GodDraw.Add(RibbonCore, RibbonIntensity * opacity));
            GodDraw.End();
        }
    }
}
