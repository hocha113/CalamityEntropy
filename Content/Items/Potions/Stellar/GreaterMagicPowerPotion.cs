using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Potions.Stellar
{
    public class GreaterMagicPowerPotion : StellarPotion
    {
        public const int FireblossomCost = 5;

        protected override int BuffType => ModContent.BuffType<NebulaCaress>();
        protected override Color[] DrinkColors => [new Color(244, 168, 255), new Color(178, 70, 214), new Color(88, 24, 120)];

        protected override void AddIngredients(Recipe recipe) {
            recipe.AddIngredient(ItemID.FragmentNebula)
                .AddIngredient(ItemID.Fireblossom, FireblossomCost);
        }
    }

    /// <summary>星云爱抚</summary>
    public class NebulaCaress : StellarPotionBuff
    {
        public const float ManaCostReduction = 0.12f;
        public const int MaxManaBonus = 100;

        public override void Update(Player player, ref int buffIndex) {
            player.manaCost -= ManaCostReduction;
            player.statManaMax2 += MaxManaBonus;
        }
    }
}
