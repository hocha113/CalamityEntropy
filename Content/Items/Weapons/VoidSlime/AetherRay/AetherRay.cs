using CalamityEntropy.Content.Items.VoidSlime;
using CalamityEntropy.Content.Tiles;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.AetherRay
{
    /// <summary>以太射线,双伽玛射线无缝衔接并带浮游炮,右键过载转彩虹增伤</summary>
    public class AetherRay : ModItem
    {
        #region 调参旋钮
        public const int BaseDamage = 440;
        public const int UseTime = 36;              //帧,与射线判伤寿命一致
        public const int ManaCost = 10;
        public const float Knockback = 2f;
        public const float ShootSpeed = 1f;         //射线不位移,仅取方向
        public const int SellGold = 32;
        public const int SpriteWidth = 76;          //px
        public const int SpriteHeight = 34;         //px
        public const int GelCost = 8;
        public const int NebulaCost = 8;
        #endregion

        public override void SetDefaults() {
            Item.width = SpriteWidth;
            Item.height = SpriteHeight;
            Item.damage = BaseDamage;
            Item.DamageType = DamageClass.Magic;
            Item.mana = ManaCost;
            Item.useTime = Item.useAnimation = UseTime;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.noUseGraphic = true;
            Item.autoReuse = true;
            Item.knockBack = Knockback;
            Item.shoot = ModContent.ProjectileType<AetherRayBeam>();
            Item.shootSpeed = ShootSpeed;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: SellGold);
        }

        //HoldItem早于Shoot,首帧即有浮游炮接开火请求
        public override void HoldItem(Player player) {
            if (player.itemAnimation <= 0) {
                return;
            }
            player.CheckAndSpawnHeldProj(ModContent.ProjectileType<AetherRayHeld>());
            player.CheckAndSpawnHeldProj(ModContent.ProjectileType<AetherRayDrone>());
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            //twinSpawnIndex区分本体与朋友盒双子,各自衔接
            int twin = player.Entropy().twinSpawnIndex;
            foreach (int side in AetherRayBeam.Sides) {
                float chained = AetherRayBeam.CanChain(player.whoAmI, side, twin) ? 1f : 0f;
                Projectile.NewProjectile(source, position, velocity, type, damage, knockback, player.whoAmI, side, chained);
            }
            if (twin == AetherRayBeam.NoTwin) {
                AetherRayDrone.RequestShot(player.whoAmI);
            }
            return false;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient(ItemID.ChargedBlasterCannon)
                .AddIngredient(ItemID.LaserMachinegun)
                .AddIngredient<SupernovaGel>(GelCost)
                .AddIngredient(ItemID.FragmentNebula, NebulaCost)
                .AddTile(ModContent.TileType<GalaxySolidifierTile>())
                .Register();
        }
    }
}
