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
        public const int BaseDamage = 250;
        public const int UseFrames = 16; //帧
        public const float Knockback = 6f;
        public const int SellGold = 32;
        public const int MeteorCount = 6;
        public const float MeteorHeight = 900f;         //流星生成高度(px)
        public const float MeteorHeightJitter = 140f;   //px
        public const float MeteorSpreadX = 520f;        //横向铺开(px)
        public const float MeteorAimSpread = 90f;       //落点散布(px)
        public const float MeteorSpeed = 22f;           //px/帧
        public const int GelCost = 8;
        public const int EssenceCost = 8;
        public const int SunlightCost = 8;
        //144x130贴图握柄中点与剑刃静止倾角(超出原版92px宽帽会导致itemLocation水平跳变)
        private const float GripX = 18f;
        private const float GripY = 110f;
        private const float BladeRestAngle = 0.7216f;

        public override void SetDefaults() {
            Item.width = 144;
            Item.height = 130;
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
            Item.shootsEveryUse = true;
        }

        /// <summary>按握柄锚点贴合前手,避免大尺寸贴图在原版挥砍中脱手跳变</summary>
        public override void UseStyle(Player player, Rectangle heldItemFrame) {
            float rot = player.itemRotation;
            int dir = player.direction;
            float grav = player.gravDir;
            float bladeAngle = rot + (dir == 1 ? -BladeRestAngle : MathHelper.Pi + BladeRestAngle) * grav;
            Vector2 bladeDir = bladeAngle.ToRotationVector2();
            float armRot = new Vector2(bladeDir.X, bladeDir.Y * grav).ToRotation() - MathHelper.PiOver2;
            player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, armRot);
            Vector2 hand = player.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full, armRot);
            if (grav < 0f) {
                hand.Y = player.position.Y + player.height - (hand.Y - player.position.Y);
            }
            Vector2 gripFromOrigin = new Vector2(GripX * dir, (GripY - heldItemFrame.Height) * grav) * player.GetAdjustedItemScale(Item);
            player.itemLocation = hand - gripFromOrigin.RotatedBy(rot);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            //永夜刃刀光:ai0挥向,ai1总帧数,ai2缩放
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

        public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone) {
            if (!Main.dedServ) {
                Vector2 forward = (target.Center - player.Center).SafeNormalize(new Vector2(player.direction, 0f));
                EventHorizonSlash.SpawnPurpleTerraHit(target, forward);
            }
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient<BlazingSunlight>(SunlightCost)
                .AddIngredient<WraithSoulEssence>(EssenceCost)
                .AddIngredient<SupernovaGel>(GelCost)
                .AddTile<GalaxySolidifierTile>()
                .Register();
        }
    }
}
