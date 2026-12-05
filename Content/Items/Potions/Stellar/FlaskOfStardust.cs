using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Potions.Stellar
{
    public class FlaskOfStardust : StellarPotion
    {
        protected override int BuffType => ModContent.BuffType<WeaponImbueStardust>();
        protected override int BuffMinutes => 20;
        protected override Color[] DrinkColors => [new Color(186, 232, 255), new Color(64, 156, 236), new Color(20, 52, 126)];

        protected override void AddIngredients(Recipe recipe) {
            recipe.AddIngredient(ItemID.FragmentStardust);
        }
    }

    /// <summary>武器灌注:星尘,近战与鞭子命中施加星细胞之噬</summary>
    public class WeaponImbueStardust : StellarFlaskBuff
    {
        protected override void Imbue(StellarPotionPlayer modPlayer) => modPlayer.ImbueStardust = true;
    }
}
