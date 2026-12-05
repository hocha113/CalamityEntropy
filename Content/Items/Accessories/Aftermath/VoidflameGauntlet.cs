using CalamityEntropy.Content.Items.Armor.Sunblaze;
using CalamityEntropy.Content.Items.VoidSlime;
using CalamityEntropy.Content.Tiles;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Accessories.Aftermath
{
    /// <summary>虚炎手套(战士):只做策划列出的效果,不继承烈火手套、狂战士手套与毁灭者徽章</summary>
    public class VoidflameGauntlet : ModItem
    {
        public const float MeleeDamage = 0.16f;
        public const float MeleeSpeed = 0.16f;
        public const float MeleeCrit = 8f;
        public const int Aggro = 400;
        public const float MeleeKnockbackMult = 1.1f;
        public const int SunblazeFrames = 180;

        public override void SetDefaults() {
            Item.width = 56;
            Item.height = 46;
            Item.accessory = true;
            Item.defense = 8;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: 36);
        }

        public override void UpdateAccessory(Player player, bool hideVisual) {
            player.GetDamage(DamageClass.Melee) += MeleeDamage;
            player.GetAttackSpeed(DamageClass.Melee) += MeleeSpeed;
            player.GetCritChance(DamageClass.Melee) += MeleeCrit;
            player.GetKnockback(DamageClass.Melee) *= MeleeKnockbackMult;
            player.aggro += Aggro;
            //原版手套的两个标记:近战武器体型 ×1.1,近战武器与鞭子自动挥舞
            player.meleeScaleGlove = true;
            player.autoReuseGlove = true;
            player.GetModPlayer<VoidflameGauntletPlayer>().Equipped = true;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient(ItemID.FireGauntlet)
                .AddIngredient(ItemID.BerserkerGlove)
                .AddIngredient(ItemID.DestroyerEmblem)
                .AddIngredient<SupernovaGel>(8)
                .AddIngredient<BlazingSunlight>(5)
                .AddTile<GalaxySolidifierTile>()
                .Register();
        }
    }

    public class VoidflameGauntletPlayer : ModPlayer
    {
        public bool Equipped;

        public override void ResetEffects() {
            Equipped = false;
        }

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) => Burn(target, hit);

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone) => Burn(target, hit);

        private void Burn(NPC target, NPC.HitInfo hit) {
            if (Equipped && hit.DamageType.CountsAsClass(DamageClass.Melee)) {
                target.AddBuff(ModContent.BuffType<SunblazeBurn>(), VoidflameGauntlet.SunblazeFrames);
            }
        }
    }
}
