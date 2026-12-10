using CalamityEntropy.Content.Items.VoidSlime;
using CalamityEntropy.Content.Tiles;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.EventHorizon
{
    /// <summary>破碎星河,挥剑降下6颗三色火流星(橙灼烧/蓝冰蚀/粉追踪)</summary>
    public class EventHorizon : ModItem
    {
        public const int BaseDamage = 150;
        public const int UseFrames = 20;                //帧
        public const float Knockback = 6f;
        public const int SellGold = 32;
        public const int MeteorCount = 6;
        public const float MeteorHeight = 900f;         //流星生成高度(px)
        public const float MeteorHeightJitter = 140f;   //px
        public const float MeteorSpreadX = 520f;        //横向铺开(px)
        public const float MeteorAimSpread = 90f;       //落点散布(px)
        public const float MeteorSpeed = 22f;           //px/帧
        public const int GelCost = 10;
        public const int EssenceCost = 8;

        public override void SetDefaults() {
            Item.width = 64;
            Item.height = 64;
            Item.damage = BaseDamage;
            Item.DamageType = DamageClass.Melee;
            Item.useTime = UseFrames;
            Item.useAnimation = UseFrames;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = Knockback;
            Item.UseSound = SoundID.Item1;
            Item.autoReuse = true;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: SellGold);
            Item.shoot = ModContent.ProjectileType<EventHorizonSlash>();
            Item.shootSpeed = 1f;
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            //断钢剑刀光:ai0挥向,ai1总帧数,ai2缩放
            Projectile.NewProjectile(source, player.MountedCenter, new Vector2(player.direction, 0f), type, damage, knockback, player.whoAmI,
                player.direction * player.gravDir, player.itemAnimationMax, player.GetAdjustedItemScale(Item));
            Vector2 mouse = Main.MouseWorld;
            int meteor = ModContent.ProjectileType<EventHorizonMeteor>();
            for (int i = 0; i < MeteorCount; i++) {
                float lane = MeteorCount > 1 ? i / (float)(MeteorCount - 1) - 0.5f : 0f;
                Vector2 from = mouse + new Vector2(lane * MeteorSpreadX + Main.rand.NextFloat(-30f, 30f), -MeteorHeight - Main.rand.NextFloat(MeteorHeightJitter));
                Vector2 to = mouse + Main.rand.NextVector2Circular(MeteorAimSpread, MeteorAimSpread);
                Vector2 vel = (to - from).SafeNormalize(Vector2.UnitY) * MeteorSpeed;
                Projectile.NewProjectile(source, from, vel, meteor, damage, knockback, player.whoAmI, i % 3);
            }
            //同步朝向
            NetMessage.SendData(MessageID.PlayerControls, -1, -1, null, player.whoAmI);
            return false;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient<SupernovaGel>(GelCost)
                .AddIngredient<WraithSoulEssence>(EssenceCost)
                .AddTile<GalaxySolidifierTile>()
                .Register();
        }
    }
}
