using CalamityEntropy.Content.Projectiles;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.Aftermath.EmbraceWhip
{
    public class EmbraceWhip : BaseWhipItem
    {
        //鞭伤与用时(帧)
        private const int BaseDamage = 200;
        private const int UseFrames = 30;
        private const float Knockback = 3f;
        //出鞭速度(px/帧),配合弹幕长度倍率决定鞭长
        private const float ShootSpeed = 4f;
        //20%召唤物标记暴击
        private const float TagCrit = 0.20f;
        private const int SellGold = 25;
        private const int SunlightCost = 14;

        public override int TagDamage => 0;
        public override float TagCritChance => TagCrit;

        public override void SetDefaults() {
            Item.DefaultToWhip(ModContent.ProjectileType<EmbraceWhipProj>(), BaseDamage, Knockback, ShootSpeed, UseFrames);
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: SellGold);
            Item.autoReuse = true;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient<BlazingSunlight>(SunlightCost)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }
}
