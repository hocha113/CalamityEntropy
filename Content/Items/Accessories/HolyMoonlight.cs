using CalamityEntropy.Content.Rarities;
using CalamityEntropy.Content.Tiles;
using CalamityEntropy.Core.CalamityRef;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Accessories
{
    public class HolyMoonlight : ModItem
    {

        public override void SetDefaults() {
            Item.width = 86;
            Item.height = 86;
            Item.value = Item.buyPrice(platinum: 1, gold: 50);
            Item.rare = ModContent.RarityType<VoidPurple>();
            Item.accessory = true;

        }

        //魔力护盾每30秒刷新(最大魔力50%,上限250),存续期魔力病减半,接触伤害并耗尽爆炸
        //护盾冷却期间按魔力吸血(100:1,45帧CD,单次上限5),均在 EModPlayer 结算
        public override void UpdateAccessory(Player player, bool hideVisual) {
            player.statManaMax2 += 40;
            player.GetDamage(DamageClass.Magic) += 0.10f;
            player.Entropy().holyMoonlight = true;
            player.Entropy().visualMagiShield = !hideVisual;
        }

        public override void AddRecipes() {
            if (CECal.CalChainReady(CEID.Item_RoverDrive, CEID.Item_ManaPolarizer, CEID.Item_CryoStone, CEID.Item_AscendantSpiritEssence)) {
                CreateRecipe().
                AddIngredient(CEID.Item_RoverDrive, 1).
                AddIngredient(CEID.Item_ManaPolarizer, 1).
                AddIngredient(CEID.Item_CryoStone, 1).
                AddIngredient(ModContent.ItemType<VoidBar>(), 5).
                AddIngredient(CEID.Item_AscendantSpiritEssence, 4).
                AddTile(ModContent.TileType<VoidWellTile>()).
                Register();
                return;
            }
            CreateRecipe().
                AddIngredient(ItemID.MoonStone, 1).
                AddIngredient(ItemID.ManaFlower, 1).
                AddIngredient(ModContent.ItemType<VoidBar>(), 5).
                AddTile(ModContent.TileType<VoidWellTile>()).
                Register();
        }
    }
}
