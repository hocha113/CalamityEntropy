using CalamityEntropy.Content.Rarities;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Accessories
{
    public class HeartOfStorm : ModItem
    {
        public override void SetDefaults() {
            Item.width = 52;
            Item.height = 52;
            Item.value = Item.buyPrice(platinum: 1);
            Item.rare = ModContent.RarityType<GlowPurple>();
            Item.accessory = true;
        }

        public override void UpdateAccessory(Player player, bool hideVisual) {
            player.Entropy().heartOfStorm = true;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient(Terraria.ID.ItemID.FragmentVortex, 3)
                .AddIngredient(Terraria.ID.ItemID.LunarBar, 3)
                .AddTile(Terraria.ID.TileID.LunarCraftingStation)
                .Register();
        }
    }
}
