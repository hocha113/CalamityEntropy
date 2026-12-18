using CalamityEntropy.Core.Weapons;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.Aftermath.SunAloft
{
    //左键照原版永夜刃挥剑并甩出金色新月刀光,命中蓄势满后右键突刺;白天命中炸日耀,夜晚命中从高空落下原版月耀;蓄势走 ICEChargeWeapon,计数跟着物品走
    public class SunAloft : ModItem, ICEChargeWeapon
    {
        public const int ChargeHits = 20;
        public const float ThrustDamageMult = 8f;
        public const float ThrustKnockbackMult = 1.5f;
        public const float InventoryGlowOffset = 2f;
        //命中:1 是刀光命中,2 是这一挥的第一下(另加震屏)
        public const float BladeHit = 1f;
        public const float FirstBladeHit = 2f;
        public const float HitShake = 3.5f;
        public const float ShakeRange = 1600f;
        public const int FlareBurnFrames = 180;
        public const float BlastDamageMult = 0.5f;
        public const float LunarFlareDamageMult = 0.5f;
        /// <summary>月耀从目标上方这么高、左右这么宽的范围里落下</summary>
        public const float LunarFlareHeight = 900f;
        public const float LunarFlareSpread = 240f;
        public const float LunarFlareSpeed = 16f;
        //突刺沿用的剑身尺寸与握点
        public const float SwingScale = 1.15f;
        public const float BladeLength = 92f;
        public static readonly Vector2 HoldPoint = new(25f, 67f);

        public static readonly Color DayGlow = new(255, 200, 90);
        public static readonly Color NightGlow = new(150, 200, 255);

        public CEChargeProfile ChargeProfile => CEChargeProfile.HitCount(ChargeHits);
        public bool CreditOncePerProjectile => true;

        public override void SetDefaults() {
            Item.width = 92;
            Item.height = 92;
            Item.damage = 440;
            Item.DamageType = DamageClass.Melee;
            Item.useTime = 18;
            Item.useAnimation = 18;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 7f;
            Item.noMelee = true;
            Item.autoReuse = true;
            Item.UseSound = SoundID.Item1;
            Item.shoot = ModContent.ProjectileType<SunAloftSlash>();
            Item.shootSpeed = 10f;
            Item.shootsEveryUse = true;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: 25);
        }

        public override bool AltFunctionUse(Player player) => true;

        /// <summary>左键是原版挥剑动画;右键突刺由持有弹幕画剑,物品本身不画</summary>
        public override bool CanUseItem(Player player) {
            bool thrust = player.altFunctionUse == 2;
            if (thrust && !CEChargeWeapon.IsReady(Item)) {
                return false;
            }
            Item.useStyle = thrust ? ItemUseStyleID.Shoot : ItemUseStyleID.Swing;
            Item.noUseGraphic = thrust;
            Item.UseSound = thrust ? null : SoundID.Item1;
            return true;
        }

        public override bool MeleePrefix() => true;

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            if (player.altFunctionUse == 2) {
                if (!CEChargeWeapon.TryConsume(player, Item)) {
                    return false;
                }
                float night = Main.dayTime ? 0f : 1f;
                Projectile.NewProjectile(source, player.MountedCenter, velocity, ModContent.ProjectileType<SunAloftThrust>(), (int)(damage * ThrustDamageMult),
                    knockback * ThrustKnockbackMult, player.whoAmI, night);
                return false;
            }
            Projectile.NewProjectile(source, player.MountedCenter, new Vector2(player.direction, 0f), type, damage, knockback, player.whoAmI,
                player.direction * player.gravDir, player.itemAnimationMax, player.GetAdjustedItemScale(Item));
            return false;
        }

        public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale) {
            if (!CEChargeWeapon.IsReady(Item)) {
                return true;
            }
            Texture2D tex = TextureAssets.Item[Type].Value;
            float pulse = 0.65f + 0.35f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 5f);
            Color glow = (Main.dayTime ? DayGlow : NightGlow) with { A = 0 };
            for (int i = 0; i < 4; i++) {
                Vector2 offset = (MathHelper.PiOver2 * i).ToRotationVector2() * InventoryGlowOffset;
                spriteBatch.Draw(tex, position + offset, frame, glow * pulse, 0f, origin, scale, SpriteEffects.None, 0f);
            }
            return true;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient<BlazingSunlight>(5)
                .AddIngredient<WraithSoulEssence>(5)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}
