using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Potions.Stellar
{
    /// <summary>强效兴奋药水(保留类名兼容存档)</summary>
    public class YharimsStimulants : StellarPotion
    {
        protected override int BuffType => ModContent.BuffType<YharimPower>();
        protected override Color[] DrinkColors => [new Color(255, 214, 96), new Color(236, 68, 48), new Color(126, 18, 34)];

        protected override void AddIngredients(Recipe recipe) {
            recipe.AddIngredient(ItemID.FragmentSolar)
                .AddRecipeGroup(StellarRecipeGroups.HemopiranhaOrEbonkoi, 2);
        }
    }
}
