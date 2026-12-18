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
        public const int BaseDamage = 220;
        public const int UseTime = 14;
        public const float HeldScale = 0.72f; //手持缩放对齐狱烬聚能枪或略小
        public const float AmmoSaveChance = 0.5f;
        public const int DragonRounds = 4;
        /// <summary>四发龙息弹的极窄间隔角与微小抖动(度)</summary>
        public const float SpreadStepDegrees = 1.2f;
        public const float SpreadJitterDegrees = 0.35f;
        public const float DragonSpeed = 19.5f; //弹速+50%
        public const float DragonSpeedJitter = 0.08f;
        public const float PulseSpeed = 24f; //弹速+50%
        public const float PulseDamageMult = 0.8f; //脉冲弹80%面板伤害
        public const float Knockback = 2f;
        public const float LifeCostRatio = 0.3f;    //右键代价,占最大生命
        public const int FractureTime = 36000;      //帧,10 分钟
        public const float RecoilPixels = 5.5f;     //像素,按本次使用进度的平方衰减
        public static readonly Vector2 Holdout = new(-10f, -4f);         //缩放后握把对齐手位
        public static readonly Vector2 MuzzleFromPivot = new(44f, -12f); //缩放后枪口偏移
        public const int GelCost = 16;
        public const int SellGold = 36;

        public override void SetDefaults() {
            Item.width = 56;
            Item.height = 36;
            Item.scale = HeldScale;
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
            //所有子弹起点改为玩家本身,消除贴脸漏打并极大幅收窄龙息夹角
            Vector2 origin = player.MountedCenter;
            int dragon = ModContent.ProjectileType<RequiemDragonRound>();
            for (int i = 0; i < DragonRounds; i++) {
                float offset = (i - (DragonRounds - 1) * 0.5f) * SpreadStepDegrees + Main.rand.NextFloat(-SpreadJitterDegrees, SpreadJitterDegrees);
                Vector2 dir = aim.RotatedBy(MathHelper.ToRadians(offset));
                float speed = DragonSpeed * (1f + Main.rand.NextFloat(-DragonSpeedJitter, DragonSpeedJitter));
                Projectile.NewProjectile(source, origin, dir * speed, dragon, damage, knockback, player.whoAmI);
            }
            int pulseDamage = (int)(damage * PulseDamageMult);
            Projectile.NewProjectile(source, origin, aim * PulseSpeed, ModContent.ProjectileType<RequiemPulseBolt>(), pulseDamage, knockback, player.whoAmI);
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
                .AddIngredient<CinderConvergencer>()
                .AddIngredient<SupernovaGel>(GelCost)
                .AddTile(ModContent.TileType<GalaxySolidifierTile>())
                .Register();
        }
    }
}
