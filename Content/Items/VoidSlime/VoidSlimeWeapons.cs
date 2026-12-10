using CalamityEntropy.Content.Projectiles.VoidSlime;
using CalamityEntropy.Content.Rarities;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.VoidSlime
{
    /// <summary>
    /// 凝星刃,近战回旋镖:扔出高速宇宙镰刀,飞满 64 格疾速折返,同时只有一把
    /// 本次投掷第一次命中时在目标处劈一道黑色斩切(150%),每次命中向 8 个方向迸出幻影刀刃(60%)
    /// </summary>
    public class GelstarBlade : ModItem
    {
        public override void SetDefaults() {
            Item.width = 48;
            Item.height = 52;
            Item.damage = 480;
            Item.DamageType = DamageClass.Melee;
            Item.useTime = 14;
            Item.useAnimation = 14;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.noUseGraphic = true;
            Item.noMelee = true;
            Item.knockBack = 5f;
            Item.UseSound = SoundID.Item71;
            Item.autoReuse = true;
            Item.shoot = ModContent.ProjectileType<GelstarBoomerang>();
            Item.shootSpeed = GelstarBoomerang.OutSpeed;
            Item.value = Item.buyPrice(platinum: 1, gold: 80);
            Item.rare = ModContent.RarityType<VoidPurple>();
        }

        public override bool CanUseItem(Player player) => player.ownedProjectileCounts[Item.shoot] < 1;
    }

    /// <summary>辉光动能炮(类名沿用环轨弓),远程:任意火箭都换成辉光集束火箭,命中后分裂成 6 发沿花瓣弧线扎回目标的子火箭</summary>
    public class OrbitBow : ModItem
    {
        public override void SetDefaults() {
            Item.width = 26;
            Item.height = 80;
            Item.damage = 360;
            Item.DamageType = DamageClass.Ranged;
            Item.useTime = 28;
            Item.useAnimation = 28;
            Item.useStyle = ItemUseStyleID.Shoot;
            Item.noMelee = true;
            Item.knockBack = 4f;
            Item.UseSound = SoundID.Item11;
            Item.autoReuse = true;
            Item.shoot = ModContent.ProjectileType<OrbitCannonRocket>();
            Item.shootSpeed = OrbitCannonRocket.FullSpeed;
            Item.useAmmo = AmmoID.Rocket;
            Item.value = Item.buyPrice(platinum: 1, gold: 80);
            Item.rare = ModContent.RarityType<VoidPurple>();
        }

        public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback) {
            type = ModContent.ProjectileType<OrbitCannonRocket>();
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
            Item.damage = 200;
            Item.DamageType = DamageClass.Magic;
            Item.mana = 24;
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

    /// <summary>主序星(类名沿用奇点杖),召唤:使用时把时间快进到清晨,召出从背景太阳开火的哨兵,同时只有一个</summary>
    public class SingularityRod : ModItem
    {
        public override void SetDefaults() {
            Item.width = 36;
            Item.height = 40;
            Item.damage = 360;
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
            Projectile.NewProjectile(source, MainSeqSentry.SunWorldPosition(player), Vector2.Zero, type, damage, knockback, player.whoAmI);
            player.UpdateMaxTurrets();
            return false;
        }
    }
}
