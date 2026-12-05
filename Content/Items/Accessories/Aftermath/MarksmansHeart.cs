using CalamityEntropy.Content.Items.VoidSlime;
using CalamityEntropy.Content.Tiles;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Accessories.Aftermath
{
    /// <summary>神射手之心(射手):只做策划列出的效果,不继承星灵箭袋与侦察镜</summary>
    public class MarksmansHeart : ModItem
    {
        public const float RangedDamage = 0.18f;
        public const float RangedCrit = 12f;
        public const float ShotSpeedMult = 1.5f;
        public const float AmmoSaveChance = 0.2f;
        public const int Aggro = -400;

        public override void SetDefaults() {
            Item.width = 60;
            Item.height = 60;
            Item.accessory = true;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: 36);
        }

        public override void UpdateAccessory(Player player, bool hideVisual) {
            player.GetDamage(DamageClass.Ranged) += RangedDamage;
            player.GetCritChance(DamageClass.Ranged) += RangedCrit;
            player.aggro += Aggro;
            player.GetModPlayer<MarksmansHeartPlayer>().Equipped = true;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient<StarspiritQuiver>()
                .AddIngredient(ItemID.ReconScope)
                .AddIngredient<SupernovaGel>(8)
                .AddIngredient<WraithSoulEssence>(5)
                .AddTile<GalaxySolidifierTile>()
                .Register();
        }
    }

    /// <summary>射速、省弹、爆炸物不伤自己;箭矢不下坠在 <see cref="MarksmansHeartArrowGlobal"/></summary>
    public class MarksmansHeartPlayer : ModPlayer
    {
        public bool Equipped;

        public override void ResetEffects() {
            Equipped = false;
        }

        //只乘出膛速度;靠 AI 自己定速的弹幕不受影响
        public override void ModifyShootStats(Item item, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback) {
            if (Equipped && item.CountsAsClass(DamageClass.Ranged)) {
                velocity *= MarksmansHeart.ShotSpeedMult;
            }
        }

        public override bool CanConsumeAmmo(Item weapon, Item ammo) {
            return !(Equipped && Main.rand.NextFloat() < MarksmansHeart.AmmoSaveChance);
        }

        //自己射出的远程爆炸物(火箭、榴弹、地雷)炸到自己时免疫,写法同星月射手套
        public override bool ImmuneTo(PlayerDeathReason damageSource, int cooldownCounter, bool dodgeable) {
            if (!Equipped || damageSource.SourcePlayerIndex != Player.whoAmI) {
                return false;
            }
            int index = damageSource.SourceProjectileLocalIndex;
            if (index < 0 || index >= Main.maxProjectiles) {
                return false;
            }
            Projectile proj = Main.projectile[index];
            return proj.active && proj.owner == Player.whoAmI && proj.DamageType.CountsAsClass(DamageClass.Ranged)
                && (proj.aiStyle == ProjAIStyleID.Explosive || ProjectileID.Sets.Explosive[proj.type]);
        }
    }

    /// <summary>原版箭矢 ai[0] 是重力计时,到 15 开始下坠;各端按拥有者的装备状态各自压住</summary>
    public class MarksmansHeartArrowGlobal : GlobalProjectile
    {
        public override bool PreAI(Projectile projectile) {
            if (projectile.arrow && projectile.friendly && projectile.aiStyle == ProjAIStyleID.Arrow && projectile.ai[0] > 1f
                && projectile.owner >= 0 && projectile.owner < Main.maxPlayers) {
                Player owner = Main.player[projectile.owner];
                if (owner.active && owner.GetModPlayer<MarksmansHeartPlayer>().Equipped) {
                    projectile.ai[0] = 1f;
                }
            }
            return true;
        }
    }
}
