using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Potions.Stellar
{
    /// <summary>日耀暴怒,类名沿用旧的亚利姆之力</summary>
    public class YharimPower : StellarPotionBuff
    {
        public const float DamageBonus = 0.05f;
        public const int CritBonus = 5;                 //百分点
        public const int DefenseBonus = 5;

        public override void Update(Player player, ref int buffIndex) {
            player.GetDamage(DamageClass.Generic) += DamageBonus;
            player.GetCritChance(DamageClass.Generic) += CritBonus;
            player.statDefense += DefenseBonus;
        }
    }
}
