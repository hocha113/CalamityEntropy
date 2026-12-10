using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.Particles;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.PhoenixBreath
{
    /// <summary>凤凰之息持握弹幕,蓄力喷射热射线后释放金乌并进共享冷却</summary>
    //localAI[0]计时,全端推进姿态特效,开火与冷却仅主人端裁决
    public class PhoenixBreathHeld : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Content/Items/Weapons/VoidSlime/PhoenixBreath/PhoenixBreath";

        private const int KeepAliveFrames = 3;
        private const int ItemLockFrames = 3;
        private const int FireAt = PhoenixBreath.ChargeFrames;
        private const int EndAt = FireAt + PhoenixBreath.BeamFrames;
        private const float FlameShake = 2f;            //喷射抖动(px)
        private const float FireRecoil = 12f;           //点火后坐(px)
        private const float RecoilDecay = 0.85f;
        private const float HoldForward = 8f;
        private const float HoldDropY = 2f;
        //PhoenixBreath.png(104x34,+X)相对握把像素坐标
        private const float GripX = 44f;
        private const float GripY = 24f;
        private const float MuzzleX = 58f;
        private const float MuzzleY = -8f;
        private const float WindowX = 12f;
        private const float WindowY = -8f;
        private const float ForegripX = 24f;
        private const float ForegripY = -2f;
        private const float BackShoulderX = 6f;
        private const float FrontShoulderX = -4f;
        private const float ShoulderY = -2f;
        //蓄力吸尘与光晕(px)
        private const float ChargeDustFar = 90f;
        private const float ChargeDustNear = 16f;
        private const float ChargeDustPull = 0.12f;
        private const float ChargeGlowMin = 8f;
        private const float ChargeGlowMax = 96f;
        private const float WindowGlowSize = 18f;
        private const float FlashGlowSize = 140f;
        private const float FlashDecay = 0.85f;
        private const float CrowSpeed = 10f;
        private const float FireShake = 10f;
        private static readonly Color HotColor = new(255, 170, 40);
        private static readonly Color GoldColor = new(255, 225, 120);
        private static readonly Color WindowColor = new(252, 102, 25);

        private float recoil;
        private float flash;
        private bool beamFired;
        private ref float Timer => ref Projectile.localAI[0];
        private float Charge => Math.Min(Timer / FireAt, 1f);

        /// <summary>喷口世界坐标</summary>
        public Vector2 Muzzle => PartPosition(MuzzleX, MuzzleY);

        public override void SetDefaults() {
            Projectile.HeldProjSetDefaults(DamageClass.Ranged);
            Projectile.netImportant = true;
            Projectile.hide = true;
            Projectile.noEnchantmentVisuals = true;
            Projectile.timeLeft = KeepAliveFrames;
        }

        public override void AI() {
            Projectile.timeLeft = KeepAliveFrames;
            if (!Projectile.FinalExtraUpdate()) {
                return;
            }
            Player player = Main.player[Projectile.owner];
            bool owner = Projectile.owner == Main.myPlayer;
            if (owner && ShouldDrop(player)) {
                Projectile.Kill();
                return;
            }
            Vector2 center = player.GetDrawCenter();
            Vector2 aim = (player.mouseWorld() - center).SafeNormalize(Vector2.UnitX * player.direction);
            int dir = aim.X < 0f ? -1 : 1;
            Projectile.rotation = aim.ToRotation();
            Projectile.velocity = aim;
            Projectile.direction = dir;
            Projectile.spriteDirection = dir;
            recoil *= RecoilDecay;
            flash *= FlashDecay;
            if (Timer > FireAt) {
                recoil = Math.Max(recoil, Main.rand.NextFloat(FlameShake));
            }
            player.itemTime = ItemLockFrames;
            player.itemAnimation = ItemLockFrames;
            player.ChangeDir(dir);
            player.heldProj = Projectile.whoAmI;
            Hold(player, center, aim);
            Lighting.AddLight(Muzzle, HotColor.ToVector3() * (0.4f + 1.2f * Charge));

            if (Timer < FireAt) {
                ChargeCues();
            }
            if (Timer == FireAt) {
                Fire(owner);
            }
            if (Timer >= EndAt) {
                if (owner) {
                    ReleaseCrows(player);
                    Projectile.Kill();
                }
                return;
            }
            Timer++;
        }

        private static bool ShouldDrop(Player player)
            => !player.active || player.dead || player.CCed || player.noItems || player.HeldItem.type != ModContent.ItemType<PhoenixBreath>();

        /// <summary>蓄力吸尘、点火音效与末段枪身颤动</summary>
        private void ChargeCues() {
            if (Main.dedServ) {
                return;
            }
            if (Timer == 0f) {
                CEUtils.PlaySound("flamethrower start", 0.8f, Projectile.Center, 2, 0.7f);
                SoundEngine.PlaySound(SoundID.Item34 with { Pitch = -0.6f, Volume = 0.6f }, Projectile.Center);
            }
            Vector2 muzzle = Muzzle;
            float c = Charge;
            float reach = MathHelper.Lerp(ChargeDustFar, ChargeDustNear, c);
            int count = 1 + (int)(c * 3f);
            for (int i = 0; i < count; i++) {
                Vector2 offset = Main.rand.NextVector2CircularEdge(reach, reach);
                Dust dust = Dust.NewDustPerfect(muzzle + offset, Main.rand.NextBool() ? DustID.SolarFlare : DustID.GoldFlame, -offset * ChargeDustPull);
                dust.noGravity = true;
                dust.scale = Main.rand.NextFloat(1.1f, 1.7f);
            }
            if (Timer > FireAt - 20) {
                recoil = Math.Max(recoil, Main.rand.NextFloat(1.5f));
            }
        }

        private void Fire(bool owner) {
            beamFired = true;
            flash = 1f;
            recoil = FireRecoil;
            if (!Main.dedServ) {
                CEUtils.PlaySound("flamethrower start", 0.5f, Muzzle, 2, 1f);
                SoundEngine.PlaySound(SoundID.Item122 with { Pitch = 0.2f, Volume = 0.9f }, Muzzle);
                CEUtils.SetShake(Muzzle, FireShake);
                CalamityEntropy.FlashEffectStrength = Math.Max(CalamityEntropy.FlashEffectStrength, 0.25f);
            }
            if (owner) {
                int damage = (int)(Projectile.damage * PhoenixBreath.BeamDamageMult);
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), Muzzle, Projectile.velocity, ModContent.ProjectileType<PhoenixBreathBeam>(), damage, Projectile.knockBack, Projectile.owner, Projectile.identity);
            }
        }

        /// <summary>释放8只金乌并启动20秒共享冷却</summary>
        private void ReleaseCrows(Player player) {
            int crow = ModContent.ProjectileType<PhoenixBreathCrow>();
            float start = Main.rand.NextFloat(MathHelper.TwoPi);
            for (int i = 0; i < PhoenixBreath.CrowCount; i++) {
                Vector2 dir = (start + MathHelper.TwoPi * i / PhoenixBreath.CrowCount).ToRotationVector2();
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), player.Center + dir * 24f, dir * CrowSpeed, crow, Projectile.damage, Projectile.knockBack, Projectile.owner);
            }
            player.GetModPlayer<PhoenixBreathPlayer>().StartCooldown();
            beamFired = false;
        }

        private Vector2 PartPosition(float x, float y) {
            Vector2 aim = Projectile.rotation.ToRotationVector2();
            return Projectile.Center + (aim * x + aim.RotatedBy(MathHelper.PiOver2) * (y * Projectile.direction)) * Projectile.scale;
        }

        private void Hold(Player player, Vector2 center, Vector2 aim) {
            float gravDir = player.gravDir;
            Projectile.Center = center + new Vector2(0f, HoldDropY * gravDir) + aim * (HoldForward - recoil);
            int dir = Projectile.direction;
            Vector2 toGrip = Projectile.Center - (center + new Vector2(FrontShoulderX * dir, ShoulderY * gravDir));
            player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, ArmRotation(toGrip, gravDir));
            Vector2 toForegrip = PartPosition(ForegripX, ForegripY) - (center + new Vector2(BackShoulderX * dir, ShoulderY * gravDir));
            player.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full, ArmRotation(toForegrip, gravDir));
        }

        //反重力时翻转纵轴抵消原版取反
        private static float ArmRotation(Vector2 direction, float gravDir)
            => new Vector2(direction.X, direction.Y * gravDir).ToRotation() - MathHelper.PiOver2;

        public override void OnKill(int timeLeft) {
            Player player = Main.player[Projectile.owner];
            player.itemTime = 0;
            player.itemAnimation = 0;
            //射线已放出但提前中断时仍进冷却
            if (Projectile.owner == Main.myPlayer && beamFired) {
                player.GetModPlayer<PhoenixBreathPlayer>().StartCooldown();
            }
        }

        public override bool? CanDamage() => false;

        public override bool ShouldUpdatePosition() => false;

        public override bool PreDraw(ref Color lightColor) {
            Texture2D texture = TextureAssets.Projectile[Type].Value;
            bool flip = Projectile.direction < 0;
            Vector2 origin = new Vector2(GripX, flip ? texture.Height - GripY : GripY);
            SpriteEffects effects = flip ? SpriteEffects.FlipVertically : SpriteEffects.None;
            Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, null, lightColor, Projectile.rotation, origin, Projectile.scale, effects);

            //A=0默认批次叠加火光
            Texture2D glow = CEExtraAssets.Glow;
            float time = Main.GlobalTimeWrappedHourly;
            float c = Charge;
            DrawSoftGlow(glow, PartPosition(WindowX, WindowY), WindowColor, WindowGlowSize * (1f + 0.15f * MathF.Sin(time * 5f) + c), 0.6f);
            float flicker = Timer > FireAt ? 1f + 0.12f * MathF.Sin(time * 40f) : 1f;
            DrawSoftGlow(glow, Muzzle, HotColor, MathHelper.Lerp(ChargeGlowMin, ChargeGlowMax, c * c) * flicker, 0.85f * c);
            DrawSoftGlow(glow, Muzzle, GoldColor, MathHelper.Lerp(ChargeGlowMin, ChargeGlowMax, c) * 0.45f, c);
            DrawSoftGlow(glow, Muzzle, Color.White, FlashGlowSize, flash);
            return false;
        }

        private void DrawSoftGlow(Texture2D glow, Vector2 position, Color color, float size, float opacity) {
            if (opacity < 0.01f) {
                return;
            }
            Main.EntitySpriteDraw(glow, position - Main.screenPosition, null, color with { A = 0 } * opacity, 0f, glow.Size() * 0.5f, size * Projectile.scale / glow.Width, SpriteEffects.None);
        }
    }
}
