using CalamityEntropy.Content.Projectiles;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.Aftermath.AncientPaladinWhip
{
    //不设配方,掉落挂在VDAftermathGlobalNPC的圣骑士分支(25%)
    public class AncientPaladinWhip : BaseWhipItem
    {
        //鞭伤与用时(帧)
        private const int BaseDamage = 240;
        private const int UseFrames = 30;
        private const float Knockback = 3f;
        //出鞭速度(px/帧),配合弹幕长度倍率决定鞭长
        private const float ShootSpeed = 4f;
        //8%召唤物标记暴击
        private const float TagCrit = 0.08f;
        private const int SellGold = 25;

        public override int TagDamage => 0;
        public override float TagCritChance => TagCrit;

        public override void SetDefaults() {
            Item.DefaultToWhip(ModContent.ProjectileType<AncientPaladinWhipProj>(), BaseDamage, Knockback, ShootSpeed, UseFrames);
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: SellGold);
            Item.autoReuse = true;
        }
    }
}
