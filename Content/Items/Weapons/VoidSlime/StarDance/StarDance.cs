using CalamityEntropy.Content.Items.VoidSlime;
using CalamityEntropy.Content.Tiles;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.StarDance
{
    /// <summary>
    /// 三体问题:按住持续施法,每 12 帧扣 10 点魔力,魔力不够就收手;身边 12 格内花 75 帧凝出 3 颗混乱互绕的金色小恒星,成形后每颗每 18 帧朝光标射一发黑洞星
    /// 施法体与三星轨迹见 StarDanceHeld,黑洞星见 StarDanceDarkStar
    /// </summary>
    public class StarDance : ModItem
    {
        #region 调参旋钮
        //0a684846 面板 195 时单体约每秒 2160;三颗星每秒共 10 发黑洞星,单体按每发约 1.2 次命中算每秒 12 倍,反推面板约 180
        public const int BaseDamage = 180;
        /// <summary>魔力结算间隔(帧)与每次扣的魔力</summary>
        public const int ManaTick = 12;
        public const int ManaCost = 10;
        public const float Knockback = 3f;
        public const int SellGold = 36;
        public const int GelCount = 8;
        public const int EssenceCount = 20;
        #endregion

        public override void SetDefaults() {
            Item.width = 34;
            Item.height = 38;
            Item.damage = BaseDamage;
            Item.DamageType = DamageClass.Magic;
            Item.mana = ManaCost;
            Item.useTime = Item.useAnimation = ManaTick;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.channel = true;
            Item.noMelee = true;
            Item.knockBack = Knockback;
            Item.UseSound = SoundID.Item9 with { Volume = 0.8f, PitchVariance = 0.15f, MaxInstances = 3 };
            Item.shoot = ModContent.ProjectileType<StarDanceHeld>();
            Item.shootSpeed = 1f;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: SellGold);
        }

        public override bool CanUseItem(Player player) => player.ownedProjectileCounts[ModContent.ProjectileType<StarDanceHeld>()] <= 0;

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, damage, knockback, player.whoAmI, Main.rand.Next(1, 1 << 20));
            return false;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient(ItemID.SpellTome)
                .AddIngredient<SupernovaGel>(GelCount)
                .AddIngredient<WraithSoulEssence>(EssenceCount)
                .AddTile(ModContent.TileType<GalaxySolidifierTile>())
                .Register();
        }
    }
}
