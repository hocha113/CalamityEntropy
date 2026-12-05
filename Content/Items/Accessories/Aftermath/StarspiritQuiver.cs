using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Accessories.Aftermath
{
    /// <summary>
    /// 星灵箭袋:弓弩与尖桩发射器伤害 ×1.12;箭速、击退与 20% 不耗箭沿用原版魔法箭袋的 magicQuiver 标记
    /// 不再叠魔法箭袋的 +10% 箭伤,乘算的 12% 取代它
    /// </summary>
    public class StarspiritQuiver : ModItem
    {
        public const float BowDamageMult = 1.12f;

        public override void SetDefaults() {
            Item.width = 38;
            Item.height = 38;
            Item.accessory = true;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: 20);
        }

        public override void UpdateAccessory(Player player, bool hideVisual) {
            player.magicQuiver = true;
            player.GetModPlayer<StarspiritQuiverPlayer>().Equipped = true;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient(ItemID.MagicQuiver)
                .AddIngredient<WraithSoulEssence>(15)
                .AddTile(TileID.TinkerersWorkbench)
                .Register();
        }
    }

    public class StarspiritQuiverPlayer : ModPlayer
    {
        public bool Equipped;

        public override void ResetEffects() {
            Equipped = false;
        }

        public override void ModifyWeaponDamage(Item item, ref StatModifier damage) {
            if (Equipped && (item.useAmmo == AmmoID.Arrow || item.useAmmo == AmmoID.Stake)) {
                damage *= StarspiritQuiver.BowDamageMult;
            }
        }
    }
}
