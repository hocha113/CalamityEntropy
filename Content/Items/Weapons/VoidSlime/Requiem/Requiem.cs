using CalamityEntropy.Content.Items.VoidSlime;
using CalamityEntropy.Content.Tiles;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.Requiem
{
    /// <summary>
    /// 安魂曲:左键一次散射 4 发龙息附魔子弹,正中夹 1 发白色脉冲弹;龙息弹命中引发 200% 的龙息爆炸,脉冲弹命中向玩家送回一道绿色治疗脉冲
    /// 右键照旧:消耗三成最大生命召出黑色大口径手枪,打出一发安息弹,并获得 10 分钟骨折
    /// </summary>
    public class Requiem : ModItem
    {
        //0a684846 面板 225、每 6 帧一发,单体约每秒 2250
        //现在每 20 帧一次:近距约 3 发龙息弹命中(各 100% + 爆炸 200%)加脉冲弹 100%,每次约 10 倍面板、每秒 30 倍;散射在远处会漏,取面板 90
        public const int BaseDamage = 90;
        public const int UseTime = 20;
        public const float AmmoSaveChance = 0.5f;
        public const int DragonRounds = 4;
        /// <summary>四发龙息弹的间隔角与随机抖动(度)</summary>
        public const float SpreadStepDegrees = 6f;
        public const float SpreadJitterDegrees = 1.5f;
        public const float DragonSpeed = 13f;
        public const float DragonSpeedJitter = 0.1f;
        public const float PulseSpeed = 16f;
        public const float Knockback = 2f;
        public const float LifeCostRatio = 0.3f;    //右键代价,占最大生命
        public const int FractureTime = 36000;      //帧,10 分钟
        public const float RecoilPixels = 7f;       //像素,按本次使用进度的平方衰减
        public static readonly Vector2 Holdout = new(-14f, -6f);         //像素,旋转点在贴图 (14, 31)
        public static readonly Vector2 MuzzleFromPivot = new(62f, -18f); //像素,枪口在贴图 (76, 13)
        public const int GelCost = 16;
        public const int SellGold = 36;

        public override void SetDefaults() {
            Item.width = 66;
            Item.height = 36;
            Item.damage = BaseDamage;
            Item.DamageType = DamageClass.Ranged;
            Item.useTime = UseTime;
            Item.useAnimation = UseTime;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.autoReuse = true;
            Item.knockBack = Knockback;
            Item.UseSound = SoundID.Item36 with { Volume = 0.75f, PitchVariance = 0.1f };
            Item.shoot = ProjectileID.Bullet;
            Item.shootSpeed = DragonSpeed;
            Item.useAmmo = AmmoID.Bullet;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: SellGold);
        }

        public override Vector2? HoldoutOffset() => Holdout;

        public override bool AltFunctionUse(Player player) => true;

        public static int LifeCost(Player player) => (int)(player.statLifeMax2 * LifeCostRatio);

        public override bool CanUseItem(Player player) {
            if (player.altFunctionUse != 2) {
                Item.UseSound = SoundID.Item36 with { Volume = 0.75f, PitchVariance = 0.1f };
                return true;
            }
            Item.UseSound = null;
            return !player.HasBuff(ModContent.BuffType<RequiemFracture>()) && player.statLife > LifeCost(player);
        }

        public override bool NeedsAmmo(Player player) => player.altFunctionUse != 2;

        //右键不进 Shoot,朋友盒的复制入口在 Shoot 链上,黑枪因此不会被复制
        public override bool CanShoot(Player player) => player.altFunctionUse != 2;

        public override bool CanConsumeAmmo(Item ammo, Player player) => Main.rand.NextFloat() >= AmmoSaveChance;

        public override bool? UseItem(Player player) {
            if (player.altFunctionUse != 2) {
                return null;
            }
            if (player.whoAmI == Main.myPlayer && player.ItemAnimationJustStarted) {
                Sacrifice(player);
            }
            return true;
        }

        private void Sacrifice(Player player) {
            int cost = LifeCost(player);
            player.statLife -= cost;
            CombatText.NewText(player.Hitbox, CombatText.DamagedFriendly, cost);
            player.Entropy().SyncLife();
            player.AddBuff(ModContent.BuffType<RequiemFracture>(), FractureTime);
            Projectile.NewProjectile(player.GetSource_ItemUse(Item), player.MountedCenter, Vector2.Zero, ModContent.ProjectileType<RequiemBlackGun>(), player.GetWeaponDamage(Item), player.GetWeaponKnockback(Item), player.whoAmI);
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            Vector2 aim = velocity.SafeNormalize(Vector2.UnitX * player.direction);
            Vector2 up = aim.RotatedBy(-MathHelper.PiOver2 * player.direction) * player.gravDir;
            Vector2 muzzle = position + aim * MuzzleFromPivot.X - up * MuzzleFromPivot.Y;
            if (!Collision.CanHit(position, 0, 0, muzzle, 0, 0)) {
                muzzle = position;
            }
            int dragon = ModContent.ProjectileType<RequiemDragonRound>();
            for (int i = 0; i < DragonRounds; i++) {
                float offset = (i - (DragonRounds - 1) * 0.5f) * SpreadStepDegrees + Main.rand.NextFloat(-SpreadJitterDegrees, SpreadJitterDegrees);
                Vector2 dir = aim.RotatedBy(MathHelper.ToRadians(offset));
                float speed = DragonSpeed * (1f + Main.rand.NextFloat(-DragonSpeedJitter, DragonSpeedJitter));
                Projectile.NewProjectile(source, muzzle, dir * speed, dragon, damage, knockback, player.whoAmI);
            }
            Projectile.NewProjectile(source, muzzle, aim * PulseSpeed, ModContent.ProjectileType<RequiemPulseBolt>(), damage, knockback, player.whoAmI);
            return false;
        }

        /// <summary>后坐跟着物品贴图走,各端都会执行;枪口火光由脉冲弹首帧生成</summary>
        public override void UseStyle(Player player, Rectangle heldItemFrame) {
            if (player.altFunctionUse == 2) {
                return;
            }
            Vector2 aim = player.itemRotation.ToRotationVector2() * player.direction;
            float k = player.itemAnimationMax > 0 ? player.itemAnimation / (float)player.itemAnimationMax : 0f;
            player.itemLocation -= aim * (RecoilPixels * k * k);
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient(ItemID.Handgun)
                .AddIngredient<SupernovaGel>(GelCost)
                .AddTile(ModContent.TileType<GalaxySolidifierTile>())
                .Register();
        }
    }
}
