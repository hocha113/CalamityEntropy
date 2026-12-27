using CalamityEntropy.Content.Items.VoidSlime;
using CalamityEntropy.Content.Tiles;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.DimNova
{
    /// <summary>黯淡新星,左键掷手榴弹,右键在UseItem令闲置残骸追敌(不经Shoot)</summary>
    public class DimNova : ModItem
    {
        public const int BaseDamage = 350;
        public const int BonusCrit = 11;                //显示15%,游戏自带4%
        private const float BaseKnockback = 6f;
        private const int UseFrames = 30;               //帧
        private const float CommandSpeedMult = 2f;      //右键指令动作倍率
        private const float ThrowSpeed = 11f;           //px/帧
        private const int SellGold = 32;
        private const int GrenadeCount = 100;
        private const int GelCount = 8;

        public override void SetDefaults() {
            Item.width = 24;
            Item.height = 32;
            Item.damage = BaseDamage;
            Item.crit = BonusCrit;
            Item.knockBack = BaseKnockback;
            Item.DamageType = DamageClass.Ranged;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.useTime = UseFrames;
            Item.useAnimation = UseFrames;
            Item.autoReuse = true;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.UseSound = SoundID.Item1;
            Item.shoot = ModContent.ProjectileType<DimNovaGrenade>();
            Item.shootSpeed = ThrowSpeed;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: SellGold);
        }

        public override bool AltFunctionUse(Player player) => true;

        public override float UseSpeedMultiplier(Player player) => player.altFunctionUse == 2 ? CommandSpeedMult : 1f;

        public override bool CanUseItem(Player player) {
            if (player.altFunctionUse == 2)
                return DimNovaRemnant.CountIdle(player.whoAmI) > 0;
            return true;
        }

        public override bool CanShoot(Player player) => player.altFunctionUse != 2;

        public override bool? UseItem(Player player) {
            if (player.altFunctionUse != 2)
                return null;
            if (player.whoAmI == Main.myPlayer)
                DimNovaRemnant.CommandAll(player);
            return true;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient(ItemID.BouncyGrenade, GrenadeCount)
                .AddIngredient<SupernovaGel>(GelCount)
                .AddTile<GalaxySolidifierTile>()
                .Register();
        }
    }
}
