using CalamityEntropy.Content.Rarities;
using CalamityEntropy.Core.Weapons;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Armor.VoidFaquir
{
    [AutoloadEquip(EquipType.Head)]
    public class VoidFaquirLurkerMask : ModItem
    {
        public override void SetStaticDefaults() {
            ArmorIDs.Head.Sets.DrawHead[Item.headSlot] = false;
        }
        public override void SetDefaults() {
            Item.width = 18;
            Item.height = 18;
            Item.value = Item.buyPrice(platinum: 2, gold: 40);
            Item.defense = 30;
            Item.rare = ModContent.RarityType<VoidPurple>();
        }

        public override bool IsArmorSet(Item head, Item body, Item legs) {
            return body.type == ModContent.ItemType<VoidFaquirBodyArmor>() && legs.type == ModContent.ItemType<VoidFaquirCuises>();
        }

        public override void ArmorSetShadows(Player player) {
            player.armorEffectDrawOutlines = true;
        }

        public override void UpdateArmorSet(Player player) {
            player.setBonus = VoidFaquirSet.BonusText(Mod, "helmvfl");
            player.GetArmorPenetration(DamageClass.Generic) += 20;
            player.GetModPlayer<CEChargePlayer>().ChargeRateMult += 0.135f;
            player.Entropy().VFSet = true;
            player.Entropy().VFHelmRogue = true;
        }

        public override void UpdateEquip(Player player) {
            player.Entropy().rogueVF = true;
            //脱灾:使用通用伤害与暴击
            player.GetDamage(DamageClass.Generic) += 0.25f;
            player.GetCritChance(DamageClass.Generic) += 25;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips) {

        }

        public override void AddRecipes() {
            //暂不开放合成,保留物品
        }
    }
}
