using CalamityEntropy.Content.Projectiles;
using CalamityEntropy.Core.CalamityRef;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Accessories
{
    public class WorshipRelic : ModItem
    {
        public static int ArrowDamage = 150;
        //内置冷却(帧,0.5秒)
        public const int ArrowCooldown = 30;
        public const float BonusDamage = 0.05f;
        public const int BonusCrit = 5;
        public override void SetDefaults() {
            Item.width = 42;
            Item.height = 42;
            Item.value = Item.buyPrice(platinum: 1);
            Item.rare = ItemRarityID.Yellow;
            Item.accessory = true;
        }
        public override void UpdateAccessory(Player player, bool hideVisual) {
            player.GetModPlayer<WorshipRelicPlayer>().equipped = true;
            player.GetDamage(DamageClass.Generic) += BonusDamage;
            player.GetCritChance(DamageClass.Generic) += BonusCrit;
            player.Entropy().MaxBaitCharge += 1;
        }
        public override void AddRecipes() {
            if (CECal.CalChainReady(CEID.Item_ScoriaBar, CEID.Item_SolarVeil)) {
                CreateRecipe()
                .AddIngredient<ShadowPact>(1)
                .AddIngredient(CEID.Item_ScoriaBar, 6)
                .AddIngredient(CEID.Item_SolarVeil, 4)
                .AddTile(TileID.MythrilAnvil)
                .Register();
                return;
            }
            CreateRecipe()
                .AddIngredient<ShadowPact>()
                .AddIngredient(ItemID.SunStone)
                .AddTile(TileID.MythrilAnvil)
                .Register();
        }
    }

    /// <summary>崇拜圣物触发器,命中50%概率天降圣光箭(0.5秒内置CD)</summary>
    public class WorshipRelicPlayer : ModPlayer
    {
        public bool equipped;
        private int arrowCooldown;

        public override void ResetEffects() {
            equipped = false;
            if (arrowCooldown > 0)
                arrowCooldown--;
        }

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) {
            TryCallArrow(target);
        }

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone) {
            //圣光箭自身命中不再触发,防连锁
            if (proj.ModProjectile is SolarArrow)
                return;
            TryCallArrow(target);
        }

        private void TryCallArrow(NPC target) {
            if (!equipped || arrowCooldown > 0 || Player.whoAmI != Main.myPlayer)
                return;
            if (!Main.rand.NextBool(2))
                return;
            arrowCooldown = WorshipRelic.ArrowCooldown;
            int damage = (int)Player.GetTotalDamage(DamageClass.Generic).ApplyTo(WorshipRelic.ArrowDamage);
            Vector2 spawnPos = target.Center + new Vector2(Main.rand.NextFloat(-120, 120), -360);
            Vector2 vel = (target.Center - spawnPos).normalize() * 14f;
            Projectile.NewProjectile(Player.GetSource_FromThis(), spawnPos, vel, ModContent.ProjectileType<SolarArrow>(), damage, 1f, Player.whoAmI);
        }
    }
}
