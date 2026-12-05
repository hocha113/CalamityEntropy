using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Potions.Stellar
{
    public class StellarRecipeGroups : ModSystem
    {
        public const string HemopiranhaOrEbonkoi = "CalamityEntropy:HemopiranhaOrEbonkoi";

        public override void AddRecipeGroups() {
            RecipeGroup.RegisterGroup(HemopiranhaOrEbonkoi,
                new RecipeGroup(() => Mod.GetLocalization("HemopiranhaOrEbonkoi").Value, ItemID.Hemopiranha, ItemID.Ebonkoi));
        }
    }
}
