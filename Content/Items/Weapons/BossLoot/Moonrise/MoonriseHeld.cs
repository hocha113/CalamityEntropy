using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.Particles;
using InnoVault;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.BossLoot.Moonrise
{
    /// <summary>月上梢头持握弹幕,按月相喷焰/发火球,开火与收起仅主人端裁决</summary>
    //ai[0]月相模式(0新/1弦/2满),localAI[0]举枪帧数
    public class MoonriseHeld : ModProjectile
    {
        public const int AmmoCheckFrames = 30;          //扣凝胶间隔(帧)
        private const int KeepAliveFrames = 3;          //每帧续命(帧),消失由主人端裁决
        private const int ItemLockFrames = 3;
        private const int SheetFrames = 3;              //竖排帧数(帧号=模式)
        private const int FlameInterval = 6;            //喷火间隔(帧)
        private const int NewStickyInterval = 23;       //新月黏附火焰间隔(帧)
        private const int HalfBallInterval = 20;        //弦月火球间隔(帧)
        private const float ReachMult = 1.33f;          //射程倍率
        private const float WhiteReach = 38f * 16f * ReachMult;     //白焰射程(px,约50.5格)
        private const float BlueReach = 50f * 16f * ReachMult;      //蓝焰射程(px,约66.5格)
        private const float FlameSpread = 0.04f;        //rad
        private const float FlameSpeedJitter = 0.04f;
        private const float BallSpread = 0.1f;          //rad
        private const float FlameRecoil = 1.2f;         //px
        private const float BallRecoil = 2.5f;          //px
        private const float RecoilDecay = 0.7f;
        private const float HoldForward = 8f;           //握把前移(px)
        private const float HoldDropY = 2f;             //握把下沉(px)
        //单帧(102x58,枪口+X)像素坐标,除Grip外均相对握把顶端
        private const float GripX = 35f;                //握把原点
        private const float GripY = 42f;
        private const float MuzzleX = 63f;              //狼口出口
        private const float MuzzleY = -8f;
        private const float PilotX = 53f;               //膛口
        private const float PilotY = -8f;
        private const float OrbX = 39f;                 //储月球中心
        private const float OrbY = -34f;
        private const float ForegripX = 23f;            //前托
        private const float ForegripY = 2f;
        //肩部相对绘制中心偏移(px)
        private const float BackShoulderX = 6f;
        private const float FrontShoulderX = -4f;
        private const float ShoulderY = -2f;
        //特效与音效
        private const float OrbGlowSize = 40f;          //px
        private const float OrbPulse = 0.08f;
        private const float OrbPulseSpeed = 3f;         //rad/秒
        private const float PilotGlowSize = 12f;        //px
        private const float PilotGlowOpacity = 0.7f;
        private const float PilotFlicker = 0.25f;
        private const float PilotFlickerSpeed = 54f;    //rad/秒
        private const float MuzzleGlowSize = 34f;       //px
        private const float MuzzleFlashDecay = 0.75f;
        private const float MinVisibleOpacity = 0.01f;
        private const int EndPuffs = 3;
        private const float EndPuffSpeed = 1.5f;        //px/帧
        private const float EndPuffScaleMin = 0.3f;
        private const float EndPuffScaleMax = 0.5f;
        private const int EndPuffLifetime = 36;         //帧
        private const float EndPuffOpacity = 0.8f;
        private const int SoundInstances = 2;
        private const float NormalPitch = 1f;
        private const float StartVolume = 0.55f;
        private const float EndVolume = 0.55f;
        private static readonly float[] OrbGlowOpacity = { 0.2f, 0.4f, 0.6f };  //各月相储月球亮度
        private static readonly Color OrbColor = new Color(170, 204, 255);
        private static readonly Color[] ModeColor = { new Color(170, 204, 255), new Color(223, 248, 255), new Color(88, 104, 238) };   //各模式火光色
        private static readonly Color EndSmokeColor = new Color(150, 160, 185);

        [VaultLoaden("CalamityEntropy/Content/Items/Weapons/BossLoot/Moonrise/MoonriseHeld_Glow")]
        internal static Asset<Texture2D> GlowTex;       //储月球月相发光层

        private float recoil;                           //px
        private float muzzleFlash;                      //0-1
        private int flames;                             //仅主人端,供火焰控制喷射声间隔

        private int Mode => Utils.Clamp((int)Projectile.ai[0], Moonrise.ModeNew, Moonrise.ModeFull);
        private bool SpraysFlame => Mode != Moonrise.ModeNew;
        private ref float Timer => ref Projectile.localAI[0];

        public override void SetDefaults() {
            Projectile.HeldProjSetDefaults(DamageClass.Ranged);
            Projectile.netImportant = true;
            Projectile.hide = true;
            Projectile.noEnchantmentVisuals = true;
            Projectile.timeLeft = KeepAliveFrames;
        }

        public override void AI() {
            Projectile.timeLeft = KeepAliveFrames;
            //额外更新时仍按帧推进
            if (!Projectile.FinalExtraUpdate()) {
                return;
            }
            Player player = Main.player[Projectile.owner];
            bool owner = Projectile.owner == Main.myPlayer;
            if (owner && (ShouldDrop(player) || !player.channel)) {
                Projectile.Kill();
                return;
            }
            player.itemTime = ItemLockFrames;
            player.itemAnimation = ItemLockFrames;

            Vector2 center = player.GetDrawCenter();
            Vector2 aim = (player.mouseWorld() - center).SafeNormalize(Vector2.UnitX * player.direction);
            int dir = aim.X < 0f ? -1 : 1;
            Projectile.rotation = aim.ToRotation();
            Projectile.velocity = aim;
            Projectile.direction = dir;
            Projectile.spriteDirection = dir;
            player.ChangeDir(dir);
            player.heldProj = Projectile.whoAmI;

            recoil *= RecoilDecay;
            muzzleFlash *= MuzzleFlashDecay;
            Hold(player, center, aim);
            if (Timer == 0f && SpraysFlame) {
                CEUtils.PlaySound("flamethrower start", NormalPitch, Projectile.Center, SoundInstances, StartVolume);
            }
            if (owner) {
                if (!Fire(player, aim)) {
                    Projectile.Kill();
                    return;
                }
            }
            else {
                MirrorShots();
            }
            Timer++;
        }

        private static bool ShouldDrop(Player player) {
            return !player.active || player.dead || player.CCed || player.noItems || player.HeldItem.type != ModContent.ItemType<Moonrise>();
        }

        /// <summary>按冷却喷焰/发火球,无凝胶返回false</summary>
        private bool Fire(Player player, Vector2 aim) {
            MoonrisePlayer modPlayer = player.GetModPlayer<MoonrisePlayer>();
            bool flame = SpraysFlame && modPlayer.FlameCooldown <= 0;
            bool ball = Mode != Moonrise.ModeFull && modPlayer.BallCooldown <= 0;
            if (!flame && !ball) {
                return true;
            }
            bool consume = modPlayer.AmmoCooldown <= 0;
            if (!player.PickAmmo(player.HeldItem, out _, out _, out int damage, out float knockback, out _, !consume)) {
                return false;
            }
            if (consume) {
                modPlayer.AmmoCooldown = AmmoCheckFrames;
            }
            Vector2 muzzle = PartPosition(MuzzleX, MuzzleY);
            //枪口卡墙时退回玩家中心
            Vector2 origin = Collision.CanHitLine(player.MountedCenter, 0, 0, muzzle, 0, 0) ? muzzle : player.MountedCenter;
            if (flame) {
                modPlayer.FlameCooldown = FlameInterval;
                FireFlame(player, origin, aim, damage, knockback);
            }
            if (ball) {
                if (Mode == Moonrise.ModeNew) {
                    modPlayer.BallCooldown = NewStickyInterval;
                    FireStickyFlame(origin, aim, damage, knockback);
                }
                else {
                    modPlayer.BallCooldown = HalfBallInterval;
                    FireBall(origin, aim, damage, knockback);
                }
            }
            return true;
        }

        private void FireFlame(Player player, Vector2 origin, Vector2 aim, int damage, float knockback) {
            bool blue = Mode == Moonrise.ModeFull;
            //射程自玩家中心计,扣除枪口偏置反推初速
            float reach = (blue ? BlueReach : WhiteReach) - Vector2.Distance(player.Center, origin);
            float speed = MoonriseFlame.SpeedForReach(reach) * (1f + Main.rand.NextFloat(-FlameSpeedJitter, FlameSpeedJitter));
            int variant = blue ? MoonriseFlame.VariantBlue : MoonriseFlame.VariantWhite;
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), origin, aim.RotatedByRandom(FlameSpread) * speed, ModContent.ProjectileType<MoonriseFlame>(), damage, knockback, Projectile.owner, variant, flames);
            flames++;
            recoil += FlameRecoil;
            muzzleFlash = 1f;
        }

        private void FireStickyFlame(Vector2 origin, Vector2 aim, int damage, float knockback) {
            int stickyDmg = (int)(damage * MoonriseStickyFlame.DamageMult);
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), origin, aim.RotatedByRandom(BallSpread) * MoonriseStickyFlame.LaunchSpeed,
                ModContent.ProjectileType<MoonriseStickyFlame>(), stickyDmg, knockback, Projectile.owner, -1f);
            recoil += BallRecoil;
            muzzleFlash = 1f;
        }

        private void FireBall(Vector2 origin, Vector2 aim, int damage, float knockback) {
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), origin, aim.RotatedByRandom(BallSpread) * MoonriseFireball.LaunchSpeed, ModContent.ProjectileType<MoonriseFireball>(), damage, knockback, Projectile.owner, MoonriseFireball.NoTarget, 1f);
            recoil += BallRecoil;
            muzzleFlash = 1f;
        }

        //远端按同间隔补枪口火光与后坐
        private void MirrorShots() {
            int interval = SpraysFlame ? FlameInterval : NewStickyInterval;
            if (Timer % interval == 0f) {
                recoil += SpraysFlame ? FlameRecoil : BallRecoil;
                muzzleFlash = 1f;
            }
        }

        //局部贴图点转世界坐标(朝左时Y反号)
        private Vector2 PartPosition(float x, float y) {
            Vector2 aim = Projectile.rotation.ToRotationVector2();
            return Projectile.Center + aim * x + aim.RotatedBy(MathHelper.PiOver2) * (y * Projectile.direction);
        }

        private void Hold(Player player, Vector2 center, Vector2 aim) {
            float gravDir = player.gravDir;
            Projectile.Center = center + new Vector2(0f, HoldDropY * gravDir) + aim * (HoldForward - recoil);
            //前手握把、后手托前托
            int dir = Projectile.direction;
            Vector2 toGrip = Projectile.Center - (center + new Vector2(FrontShoulderX * dir, ShoulderY * gravDir));
            player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, ArmRotation(toGrip, gravDir));
            Vector2 toForegrip = PartPosition(ForegripX, ForegripY) - (center + new Vector2(BackShoulderX * dir, ShoulderY * gravDir));
            player.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full, ArmRotation(toForegrip, gravDir));
        }

        //反重力时翻转纵轴以抵消原版取反
        private static float ArmRotation(Vector2 direction, float gravDir) {
            return new Vector2(direction.X, direction.Y * gravDir).ToRotation() - MathHelper.PiOver2;
        }

        public override void OnKill(int timeLeft) {
            Player player = Main.player[Projectile.owner];
            player.itemTime = 0;
            player.itemAnimation = 0;
            if (!SpraysFlame || Main.dedServ) {
                return;
            }
            CEUtils.PlaySound("flamethrower end", NormalPitch, Projectile.Center, SoundInstances, EndVolume);
            Vector2 muzzle = PartPosition(MuzzleX, MuzzleY);
            for (int i = 0; i < EndPuffs; i++) {
                Vector2 velocity = Projectile.velocity * Main.rand.NextFloat(EndPuffSpeed) - Vector2.UnitY * Main.rand.NextFloat(EndPuffSpeed);
                PRTLoader.NewParticle<PRT_EMediumSmoke>(muzzle, velocity, EndSmokeColor, Main.rand.NextFloat(EndPuffScaleMin, EndPuffScaleMax)).Configure(EndPuffOpacity, false, PRTDrawModeEnum.AlphaBlend, CEUtils.randomRot(), EndPuffLifetime);
            }
        }

        public override bool? CanDamage() {
            return false;
        }

        public override bool ShouldUpdatePosition() {
            return false;
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D texture = TextureAssets.Projectile[Type].Value;
            Rectangle frame = texture.Frame(1, SheetFrames, 0, Mode);
            bool flip = Projectile.direction < 0;
            Vector2 origin = new Vector2(GripX, flip ? frame.Height - GripY : GripY);
            Vector2 position = Projectile.Center - Main.screenPosition;
            SpriteEffects effects = flip ? SpriteEffects.FlipVertically : SpriteEffects.None;
            Main.EntitySpriteDraw(texture, position, frame, lightColor, Projectile.rotation, origin, Projectile.scale, effects);
            Main.EntitySpriteDraw(GlowTex.Value, position, frame, Color.White, Projectile.rotation, origin, Projectile.scale, effects);

            //A=0默认批次叠加火光
            Texture2D glow = CEExtraAssets.Glow;
            float time = Main.GlobalTimeWrappedHourly;
            float pulse = 1f + OrbPulse * MathF.Sin(time * OrbPulseSpeed);
            float flicker = 1f + PilotFlicker * MathF.Sin(time * PilotFlickerSpeed);
            Color modeColor = ModeColor[Mode];
            DrawSoftGlow(glow, PartPosition(OrbX, OrbY), OrbColor, OrbGlowSize * pulse, OrbGlowOpacity[Mode]);
            DrawSoftGlow(glow, PartPosition(PilotX, PilotY), modeColor, PilotGlowSize * flicker, PilotGlowOpacity);
            DrawSoftGlow(glow, PartPosition(MuzzleX, MuzzleY), modeColor, MuzzleGlowSize, muzzleFlash);
            return false;
        }

        private static void DrawSoftGlow(Texture2D glow, Vector2 position, Color color, float size, float opacity) {
            if (opacity < MinVisibleOpacity) {
                return;
            }
            Main.EntitySpriteDraw(glow, position - Main.screenPosition, null, color with { A = 0 } * opacity, 0f, glow.Size() * 0.5f, size / glow.Width, SpriteEffects.None);
        }
    }
}
