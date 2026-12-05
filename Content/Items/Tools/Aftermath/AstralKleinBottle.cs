using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Tools.Aftermath
{
    /// <summary>
    /// 星界克莱因瓶:星月贤者宝藏袋 100%,专家物品。算治疗药水(快捷治疗会用它、受药水疾病限制),不消耗
    /// 魔力在 UseItem 里手动补:healMana 会让原版顺带挂魔力病,策划只要药水疾病
    /// </summary>
    public class AstralKleinBottle : ModItem
    {
        public const int HealLife = 300;
        public const int HealMana = 400;

        public override void SetStaticDefaults() {
            Item.ResearchUnlockCount = 1;
        }

        public override void SetDefaults() {
            Item.width = 30;
            Item.height = 44;
            Item.useStyle = ItemUseStyleID.DrinkLiquid;
            Item.useTime = Item.useAnimation = 17;
            Item.useTurn = true;
            Item.UseSound = SoundID.Item3;
            Item.healLife = HealLife;
            Item.potion = true;
            Item.consumable = false;
            Item.maxStack = 1;
            Item.expert = true;
            Item.rare = ItemRarityID.Expert;
            Item.value = Item.sellPrice(gold: 30);
        }

        public override bool? UseItem(Player player) {
            if (player.whoAmI == Main.myPlayer) {
                int restored = Math.Min(HealMana, player.statManaMax2 - player.statMana);
                if (restored > 0) {
                    player.statMana += restored;
                    player.ManaEffect(restored);
                }
            }
            return null;
        }

        //原版的「恢复 300 生命值」与本地化首行重复
        public override void ModifyTooltips(List<TooltipLine> tooltips) {
            tooltips.RemoveAll(line => line.Mod == "Terraria" && line.Name == "HealLife");
        }
    }
}
