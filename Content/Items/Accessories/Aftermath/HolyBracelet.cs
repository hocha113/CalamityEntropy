using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Accessories.Aftermath
{
    /// <summary>圣洁手环:虚空驱逐舰被击败后,神圣之地的妖灵 2.5% 掉落(掉落表在 VDAftermathGlobalNPC)</summary>
    public class HolyBracelet : ModItem
    {
        public const int MinionSlots = 2;
        public const float SummonDamage = 0.08f;

        public override void SetDefaults() {
            Item.width = 32;
            Item.height = 34;
            Item.accessory = true;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: 20);
        }

        public override void UpdateAccessory(Player player, bool hideVisual) {
            player.maxMinions += MinionSlots;
            player.GetDamage(DamageClass.Summon) += SummonDamage;
        }
    }
}
