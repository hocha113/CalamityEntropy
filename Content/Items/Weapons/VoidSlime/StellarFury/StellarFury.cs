using CalamityEntropy.Content.Items.VoidSlime;
using CalamityEntropy.Content.Tiles;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.StellarFury
{
    /// <summary>
    /// 星之怒,持续施法的法杖:脚底亮起橙色法阵,法杖朝光标,杖前悬一颗小太阳,见 StellarFuryHeld
    /// 小太阳锁定玩家周围 66 格内最多 5 个敌人,向每个拉一道只打它自己的太阳射线;按住期间每 20 帧扣一次魔力,魔力不够就收手
    /// </summary>
    public class StellarFury : ModItem
    {
        #region 调参旋钮
        //0a684846 面板 520 时单体约每秒 4840(导弹 150% 每 20 帧,黑洞 80% 共享 10 帧冷却);射线单体每 9 帧 200%,反推面板约 360
        public const int BaseDamage = 360;
        public const int UseTime = 20;                  //帧,同时是魔力结算间隔
        public const int ManaCost = 12;
        public const float Knockback = 2f;
        public const int SellGold = 32;
        public const int SpriteSize = 56;               //物品图边长,像素
        public const int GelCost = 8;
        public const int SunlightCost = 8;
        #endregion

        public override void SetStaticDefaults() {
            Item.staff[Type] = true;
        }

        public override void SetDefaults() {
            Item.width = Item.height = SpriteSize;
            Item.damage = BaseDamage;
            Item.DamageType = DamageClass.Magic;
            Item.mana = ManaCost;
            Item.useTime = Item.useAnimation = UseTime;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.channel = true;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.knockBack = Knockback;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: SellGold);
            Item.shoot = ModContent.ProjectileType<StellarFuryHeld>();
            Item.shootSpeed = 1f;
        }

        public override bool CanUseItem(Player player) => player.ownedProjectileCounts[ModContent.ProjectileType<StellarFuryHeld>()] <= 0;

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            Projectile.NewProjectile(source, player.MountedCenter, velocity.SafeNormalize(Vector2.UnitX * player.direction), type, damage, knockback, player.whoAmI);
            return false;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient<VoidPathology>()
                .AddIngredient<SupernovaGel>(GelCost)
                .AddIngredient<BlazingSunlight>(SunlightCost)
                .AddTile(ModContent.TileType<GalaxySolidifierTile>())
                .Register();
        }
    }

    /// <summary>引导星之怒期间返还一半翅膀飞行时间消耗</summary>
    public class StellarFuryPlayer : ModPlayer
    {
        private float prevWingTime;

        public override void PreUpdateMovement() {
            prevWingTime = Player.wingTime;
        }

        public override void PostUpdate() {
            if (Player.ownedProjectileCounts[ModContent.ProjectileType<StellarFuryHeld>()] <= 0) {
                return;
            }
            float spent = prevWingTime - Player.wingTime;
            //忽略外部清零等大跳变,并在归零帧停止返还避免无限余尾
            if (Player.wingTime > 0f && spent > 0f && spent <= 4f) {
                Player.wingTime = Math.Min(Player.wingTimeMax, Player.wingTime + spent * 0.5f);
            }
        }
    }
}
