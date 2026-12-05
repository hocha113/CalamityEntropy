using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Potions.Stellar
{
    public class SpacewalkerPotion : StellarPotion
    {
        public const int FallenStarCost = 10;

        protected override int BuffType => ModContent.BuffType<SpaceParkourMaster>();
        protected override Color[] DrinkColors => [new Color(180, 176, 255), new Color(92, 84, 214), new Color(34, 24, 96)];

        protected override void AddIngredients(Recipe recipe) {
            recipe.AddIngredient(ItemID.FragmentVortex)
                .AddIngredient(ItemID.FallenStar, FallenStarCost);
        }
    }

    /// <summary>太空跑酷大师,效果在 StellarPotionPlayer:翅膀空中水平速度、翅膀飞行时间、抵消太空低重力</summary>
    public class SpaceParkourMaster : StellarPotionBuff
    {
        public override void Update(Player player, ref int buffIndex) {
            player.GetModPlayer<StellarPotionPlayer>().SpaceParkour = true;
        }
    }
}
