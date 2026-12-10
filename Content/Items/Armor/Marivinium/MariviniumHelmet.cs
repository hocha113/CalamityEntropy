using CalamityEntropy.Content.Rarities;
using CalamityEntropy.Content.Tiles;
using CalamityEntropy.Core.CalamityRef;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Armor.Marivinium
{
    [AutoloadEquip(EquipType.Head)]
    public class MariviniumHelmet : ModItem
    {
        public static int ShieldCd = 36 * 60;
        public static int MaxShield = 2;
        public static int MinionSlotsOwn = 5;
        public static int MinionSlotsCal = 8;
        public override void SetDefaults() {
            Item.width = 48;
            Item.height = 48;
            Item.value = Item.buyPrice(platinum: 2, gold: 80);
            Item.defense = 50;
            Item.rare = ModContent.RarityType<AbyssalBlue>();
        }

        public override bool IsArmorSet(Item head, Item body, Item legs) {
            return body.type == ModContent.ItemType<MariviniumBodyArmor>() && legs.type == ModContent.ItemType<MariviniumLeggings>();
        }


        //水中畅行与无限飞行见 MariviniumSet 的 WaterCollision 钩子
        //渊海护盾(2层/36秒/次层减半/破盾给深渊狂怒)见 EModPlayer
        public override void UpdateArmorSet(Player player) {
            player.setBonus = Mod.GetLocalization("MariviniumSet").Value
                .Replace("[MINION]", (CERef.Has ? MinionSlotsCal : MinionSlotsOwn).ToString());
            player.Entropy().MariviniumSet = true;
            //降低20%敌怪接触伤害
            player.Entropy().meleeDamageReduce += 0.20f;
            //自然生命再生+4/s
            player.lifeRegen += 8;
            //装灾厄+8仆从栏,无灾厄+5
            player.maxMinions += CERef.Has ? MinionSlotsCal : MinionSlotsOwn;
            player.GetAttackSpeed(DamageClass.Melee) += 0.20f;
        }
        public override void UpdateEquip(Player player) {
            player.GetDamage(DamageClass.Generic) += 0.2f;
            player.GetCritChance(DamageClass.Generic) += 10;
            player.statLifeMax2 += 100;
            player.statManaMax2 += 100;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddCalOrOwn(CEID.Item_OmegaBlueHelmet, ItemID.HallowedMask)
                .AddIngredient<WyrmTooth>(4)
                .AddIngredient<FadingRunestone>()
                .AddTile<AbyssalAltarTile>()
                .Register();
        }
    }
}
