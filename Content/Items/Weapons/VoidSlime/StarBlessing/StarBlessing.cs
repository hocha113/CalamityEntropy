using CalamityEntropy.Content.Items.VoidSlime;
using CalamityEntropy.Content.Projectiles;
using CalamityEntropy.Content.Tiles;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.StarBlessing
{
    public class StarBlessing : BaseWhipItem
    {
        #region 调参旋钮
        public const int BaseDamage = 250;
        public const int UseFrames = 30;  //帧
        public const float Knockback = 3f;
        public const float WhipSpeed = 4f;  //出鞭速度(px/帧),决定鞭长
        public const int Tag = 20;  //标记伤害
        public const float TagCrit = 0.15f;  //标记暴击
        public const int SellGold = 32;
        public const int GelCount = 8;
        public const int EssenceCount = 20;
        #endregion

        public override int TagDamage => Tag;
        public override float TagCritChance => TagCrit;

        public override void SetDefaults() {
            Item.DefaultToWhip(ModContent.ProjectileType<StarBlessingProj>(), BaseDamage, Knockback, WhipSpeed, UseFrames);
            Item.width = 52;
            Item.height = 48;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: SellGold);
            Item.autoReuse = true;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient<SupernovaGel>(GelCount)
                .AddIngredient<WraithSoulEssence>(EssenceCount)
                .AddTile(ModContent.TileType<GalaxySolidifierTile>())
                .Register();
        }
    }
}
