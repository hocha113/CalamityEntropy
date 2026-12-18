using CalamityEntropy.Content.Projectiles.VoidSlime;
using CalamityEntropy.Content.Rarities;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.VoidSlime
{
    /// <summary>
    /// 寰宇折跃(类名沿用凝星刃),近战:扔出带金色轮廓与尾迹的旋转利刃,飞满45格或命中后急停分裂为绕轨旋转的哈勃蓝移与哈勃红移黑洞
    /// 分裂中心爆发10道金边绯红空间斩切,两黑洞沿24格轨道旋转180°并依次向内释放3颗彩虹辉星弹后聚合消失;受近战攻速加成减半
    /// </summary>
    public class GelstarBlade : ModItem
    {
        public override void SetStaticDefaults() {
            //受近战攻速加成减半
            ItemID.Sets.BonusAttackSpeedMultiplier[Type] = 0.5f;
        }

        public override void SetDefaults() {
            Item.width = 52;
            Item.height = 52;
            Item.damage = 375;
            Item.DamageType = DamageClass.Melee;
            Item.useTime = 40;
            Item.useAnimation = 40;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.noUseGraphic = true;
            Item.noMelee = true;
            Item.knockBack = 5f;
            Item.UseSound = SoundID.DD2_BetsysWrathImpact with { Volume = 0.72f, Pitch = 0.08f, PitchVariance = 0.08f, MaxInstances = 4 };
            Item.autoReuse = true;
            Item.shoot = ModContent.ProjectileType<GelstarBoomerang>();
            Item.shootSpeed = GelstarBoomerang.OutSpeed;
            Item.value = Item.sellPrice(gold: 40);
            Item.rare = ModContent.RarityType<VoidPurple>();
        }
    }

    /// <summary>辉光动能炮(类名沿用环轨弓),远程:任意火箭都换成辉光集束火箭,命中后分裂成 6 发沿花瓣弧线扎回目标的子火箭</summary>
    public class OrbitBow : ModItem
    {
        private static readonly Vector2 Holdout = new(-24f, 0f);
        private const float MuzzleForward = 52f; //px
        private const float MuzzleOffsetY = -3f; //px

        public override void SetDefaults() {
            Item.width = 94;
            Item.height = 34;
            Item.damage = 440;
            Item.DamageType = DamageClass.Ranged;
            Item.useTime = 28;
            Item.useAnimation = 28;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.knockBack = 4f;
            Item.UseSound = new SoundStyle("CalamityEntropy/Assets/Sounds/shootMissileLarge") with { Volume = 0.85f, PitchVariance = 0.12f, MaxInstances = 4 };
            Item.autoReuse = true;
            Item.shoot = ModContent.ProjectileType<OrbitCannonRocket>();
            Item.shootSpeed = OrbitCannonRocket.FullSpeed;
            Item.useAmmo = AmmoID.Rocket;
            Item.value = Item.buyPrice(platinum: 1, gold: 80);
            Item.rare = ModContent.RarityType<VoidPurple>();
        }

        public override Vector2? HoldoutOffset() => Holdout;

        public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback) {
            type = ModContent.ProjectileType<OrbitCannonRocket>();
            Vector2 dir = velocity.SafeNormalize(Vector2.UnitX);
            float sign = dir.X >= 0f ? 1f : -1f;
            position += dir * MuzzleForward + new Vector2(-dir.Y, dir.X) * (MuzzleOffsetY * sign);
        }
    }

    /// <summary>
    /// 千星杖(类名沿用脉冲星杖),魔法:按住蓄力,蓄满自动射出一颗压缩恒星;直击 100%,命中引发恒星大爆炸并放出 5 个追踪火球
    /// 每两颗橙色恒星之后必出一颗蓝色恒星,计数在 ThousandStarPlayer
    /// </summary>
    public class PulsarStaff : ModItem
    {
        public override void SetStaticDefaults() {
            Item.staff[Type] = true;
        }

        public override void SetDefaults() {
            Item.width = 52;
            Item.height = 74;
            Item.damage = 330;
            Item.DamageType = DamageClass.Magic;
            Item.mana = 40;
            Item.crit = 20;
            Item.useTime = 20;
            Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.channel = true;
            Item.knockBack = 4f;
            Item.autoReuse = true;
            Item.shoot = ModContent.ProjectileType<ThousandStarHeld>();
            Item.shootSpeed = 1f;
            Item.value = Item.buyPrice(platinum: 1, gold: 80);
            Item.rare = ModContent.RarityType<VoidPurple>();
        }

        public override bool CanUseItem(Player player) => player.ownedProjectileCounts[Item.shoot] < 1;

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            bool blue = player.GetModPlayer<ThousandStarPlayer>().NextIsBlue;
            Projectile.NewProjectile(source, player.Center, velocity, type, damage, knockback, player.whoAmI, blue ? 1f : 0f);
            return false;
        }
    }

    /// <summary>千星杖的出星计数:每射出两颗橙色恒星,下一颗是蓝色</summary>
    public class ThousandStarPlayer : ModPlayer
    {
        public const int OrangeBeforeBlue = 2;

        public int OrangeShots;

        public bool NextIsBlue => OrangeShots >= OrangeBeforeBlue;

        public void Advance(bool blue) {
            OrangeShots = blue ? 0 : OrangeShots + 1;
        }
    }

    /// <summary>主序星(类名沿用奇点杖),召唤:不改变时间,白天将太阳化作哨兵,夜晚将月亮化作太阳哨兵,同时只有一个</summary>
    public class SingularityRod : ModItem
    {
        public override void SetDefaults() {
            Item.width = 36;
            Item.height = 40;
            Item.damage = 400;
            Item.DamageType = DamageClass.Summon;
            Item.sentry = true;
            Item.mana = 20;
            Item.useTime = 30;
            Item.useAnimation = 30;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.noMelee = true;
            Item.knockBack = 2f;
            Item.UseSound = SoundID.Item29;
            Item.shoot = ModContent.ProjectileType<MainSeqSentry>();
            Item.shootSpeed = 1f;
            Item.value = Item.buyPrice(platinum: 1, gold: 80);
            Item.rare = ModContent.RarityType<VoidPurple>();
        }

        public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
            //同时只留一个,重复召唤顶掉旧的,10 分钟计时随之重来
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.owner == player.whoAmI && p.type == type) {
                    p.Kill();
                }
            }
            bool moonMode = !Main.dayTime;
            Projectile.NewProjectile(source, MainSeqSentry.CelestialWorldPosition(player, moonMode), Vector2.Zero, type, damage, knockback, player.whoAmI, moonMode ? 1f : 0f);
            player.UpdateMaxTurrets();
            return false;
        }
    }
}
