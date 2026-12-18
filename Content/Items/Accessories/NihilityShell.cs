using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Accessories
{
    /// <summary>噬虚魔壳:虚无双子宝藏袋 100%,专家物品</summary>
    public class NihilityShell : ModItem
    {
        public static int MaxCount = 3;
        public static float CirtDamageAddition = 0.15f;
        public static float HurtDamageReduce = 0.12f;
        public override void SetDefaults() {
            Item.width = 40;
            Item.height = 40;
            Item.value = Item.buyPrice(platinum: 1, gold: 50);
            Item.expert = true;
            Item.rare = ItemRarityID.Expert;
            Item.accessory = true;
            Item.defense = 4;
        }

        public override void UpdateAccessory(Player player, bool hideVisual) {
            player.Entropy().nihShell = true;
        }

        public override void AddRecipes() {
        }

        public static void checkDamage(Player player, NPC.HitInfo hitInfo) {
            if (hitInfo.Crit) {
                if (player.Entropy().nihShellCd <= 0) {
                    if (Main.rand.NextBool(9)) {
                        if (player.Entropy().nihShellCount < MaxCount) {
                            player.Entropy().nihShellCount++;
                            player.Entropy().nihShellCd = (10 * 60).ApplyCdDec(player);
                        }
                    }
                }
            }
        }
    }
}
