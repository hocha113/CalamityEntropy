using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Potions.Stellar
{
    public class CowboyPotion : StellarPotion
    {
        public const int MoonglowCost = 5;

        protected override int BuffType => ModContent.BuffType<StardustLash>();
        protected override Color[] DrinkColors => [new Color(240, 190, 120), new Color(186, 112, 46), new Color(96, 52, 18)];

        protected override void AddIngredients(Recipe recipe) {
            recipe.AddIngredient(ItemID.FragmentStardust)
                .AddIngredient(ItemID.Moonglow, MoonglowCost);
        }
    }

    /// <summary>星尘鞭挞,标记延时在 StellarPotionPlayer 与 BaseWhip 里结算</summary>
    public class StardustLash : StellarPotionBuff
    {
        public const float SummonDamageBonus = 0.1f;
        public const float WhipRangeBonus = 0.08f;

        public override void Update(Player player, ref int buffIndex) {
            player.GetDamage(DamageClass.Summon) += SummonDamageBonus;
            player.whipRangeMultiplier += WhipRangeBonus;
            player.GetModPlayer<StellarPotionPlayer>().StardustLash = true;
        }
    }
}
