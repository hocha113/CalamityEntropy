using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.BossLoot.ManmadeCalamity
{
    public class ManmadeCalamity : ModItem
    {
        public const float HeadDamageMult = 3f;        //锤头300%面板
        public const float SpinDamageMult = 1f;        //右键甩动100%面板,掷出后300%
        public const float CellDamageMult = 1f;        //小细胞100%面板
        public const float CellKnockbackMult = 0.25f;  //小细胞击退倍率
        public const int VirusFrames = 600;            //虚空病变(帧,10秒)
        public const int HealAmount = 2;
        public const int HealCooldownFrames = 30;      //回血冷却(帧,0.5秒)
        private const int BaseDamage = 285;
        private const float BaseKnockback = 7f;
        private const int UseFrames = 20;              //帧,飞行中由锤头续上
        private const float ThrowSpeed = 20f;          //出手速度(px/帧)
        private const int SpriteSize = 68;             //px
        private const int SellGold = 30;

        public override void SetDefaults() {
            Item.width = SpriteSize;
            Item.height = SpriteSize;
            Item.damage = BaseDamage;
            Item.DamageType = DamageClass.MeleeNoSpeed;
            Item.useTime = UseFrames;
            Item.useAnimation = UseFrames;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.knockBack = BaseKnockback;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.autoReuse = true;
            Item.shoot = ModContent.ProjectileType<ManmadeCalamityHead>();
            Item.shootSpeed = ThrowSpeed;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: SellGold);
        }

        public override bool AltFunctionUse(Player player) => true;

        public override bool CanUseItem(Player player) => !ManmadeCalamityHead.HasFlyingHead(player);

        //右键以甩动态出生,ai[0]随生成包同步
        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            ManmadeCalamityHead.ClearResting(player);
            float state = player.altFunctionUse == 2 ? ManmadeCalamityHead.SpinState : 0f;
            Projectile.NewProjectile(source, player.MountedCenter, velocity, type, damage, knockback, player.whoAmI, state);
            return false;
        }
    }

    public class ManmadeCalamityPlayer : ModPlayer
    {
        private int healCooldown;

        public bool TryStartHealCooldown() {
            if (healCooldown > 0)
                return false;
            healCooldown = ManmadeCalamity.HealCooldownFrames;
            return true;
        }

        public override void PostUpdate() {
            if (healCooldown > 0)
                healCooldown--;
        }
    }
}
