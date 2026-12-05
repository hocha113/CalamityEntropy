using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Potions.Stellar
{
    public class SniperPotion : StellarPotion
    {
        public const int DoubleCodCost = 5;
        public const int CactusCost = 5;

        protected override int BuffType => ModContent.BuffType<Unerring>();
        protected override Color[] DrinkColors => [new Color(150, 236, 150), new Color(46, 166, 72), new Color(12, 70, 40)];

        protected override void AddIngredients(Recipe recipe) {
            recipe.AddIngredient(ItemID.FragmentVortex)
                .AddIngredient(ItemID.DoubleCod, DoubleCodCost)
                .AddIngredient(ItemID.Cactus, CactusCost);
        }
    }

    /// <summary>百发百中,枪械增伤在 StellarPotionPlayer.ModifyWeaponDamage</summary>
    public class Unerring : StellarPotionBuff
    {
        public override void Update(Player player, ref int buffIndex) {
            player.GetModPlayer<StellarPotionPlayer>().Unerring = true;
        }
    }
}
