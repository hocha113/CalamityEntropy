using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Accessories.Aftermath
{
    /// <summary>全能徽章:虚空驱逐舰宝藏袋 50%。按手持武器的伤害类型给对应职业加伤害,没有手持武器时不加</summary>
    public class OmniEmblem : ModItem
    {
        public const float DamageBonus = 0.2f;

        //派生类型(近战无攻速、鞭子等)归到它所属的原版职业;不属于任何原版职业的模组伤害类型直接加在它自己身上
        private static readonly DamageClass[] BaseClasses = { DamageClass.Melee, DamageClass.Ranged, DamageClass.Magic, DamageClass.Summon, DamageClass.Throwing };

        public override void SetDefaults() {
            Item.width = 36;
            Item.height = 36;
            Item.accessory = true;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: 20);
        }

        public override void UpdateAccessory(Player player, bool hideVisual) {
            DamageClass target = HeldClass(player.HeldItem);
            if (target != null) {
                player.GetDamage(target) += DamageBonus;
            }
        }

        public static DamageClass HeldClass(Item held) {
            if (held == null || held.IsAir || held.damage <= 0) {
                return null;
            }
            DamageClass type = held.DamageType;
            if (type == null || type == DamageClass.Default || type == DamageClass.Generic) {
                return null;
            }
            foreach (DamageClass baseClass in BaseClasses) {
                if (type.CountsAsClass(baseClass)) {
                    return baseClass;
                }
            }
            return type;
        }
    }
}
