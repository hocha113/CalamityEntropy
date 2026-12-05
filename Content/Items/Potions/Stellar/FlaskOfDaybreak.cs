using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Potions.Stellar
{
    public class FlaskOfDaybreak : StellarPotion
    {
        protected override int BuffType => ModContent.BuffType<WeaponImbueSolar>();
        protected override int BuffMinutes => 20;
        protected override Color[] DrinkColors => [new Color(255, 226, 150), new Color(250, 132, 32), new Color(150, 40, 12)];

        protected override void AddIngredients(Recipe recipe) {
            recipe.AddIngredient(ItemID.FragmentSolar);
        }
    }

    /// <summary>武器灌注:日耀,近战与鞭子命中施加破晓</summary>
    public class WeaponImbueSolar : StellarFlaskBuff
    {
        protected override void Imbue(StellarPotionPlayer modPlayer) => modPlayer.ImbueSolar = true;
    }
}
