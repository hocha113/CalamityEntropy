using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Potions.Stellar
{
    /// <summary>
    /// 星辰炼药锅酿的太空药水:紫色稀有度、售价 1 金、不能微光拆解、一份配方出 5 瓶(5 水瓶打底)
    /// 配方补上原版炼药桌的三分之一不耗材料;子类只给增益、时长、饮用粒子色与其余材料
    /// </summary>
    public abstract class StellarPotion : ModItem
    {
        public const int CraftAmount = 5;
        public const int BottledWaterCost = 5;

        protected abstract int BuffType { get; }
        protected virtual int BuffMinutes => 10;
        /// <summary>饮用时溅出的三色粒子,亮到暗</summary>
        protected abstract Color[] DrinkColors { get; }
        protected abstract void AddIngredients(Recipe recipe);

        public override void SetStaticDefaults() {
            Item.ResearchUnlockCount = 20;
            ItemID.Sets.DrinkParticleColors[Type] = DrinkColors;
        }

        public override void SetDefaults() {
            Item.width = 20;
            Item.height = 30;
            Item.useStyle = ItemUseStyleID.DrinkLiquid;
            Item.useAnimation = 17;
            Item.useTime = 17;
            Item.useTurn = true;
            Item.UseSound = SoundID.Item3;
            Item.maxStack = Item.CommonMaxStack;
            Item.consumable = true;
            Item.buffType = BuffType;
            Item.buffTime = BuffMinutes * 60 * 60;
            Item.value = Item.sellPrice(gold: 1);
            Item.rare = ItemRarityID.Purple;
        }

        public override void AddRecipes() {
            Recipe recipe = CreateRecipe(CraftAmount).AddIngredient(ItemID.BottledWater, BottledWaterCost);
            AddIngredients(recipe);
            recipe.AddTile<StellarCauldronTile>()
                .AddConsumeIngredientCallback(Recipe.IngredientQuantityRules.Alchemy)
                .DisableDecraft()
                .Register();
        }
    }

    /// <summary>太空药水的增益:非减益,退出存档时保留剩余时长</summary>
    public abstract class StellarPotionBuff : ModBuff
    {
        public override void SetStaticDefaults() {
            Main.debuff[Type] = false;
            Main.buffNoSave[Type] = false;
        }
    }

    /// <summary>药剂类增益:和原版武器灌注互斥(meleeBuff)、死亡不丢(persistentBuff)、创意栏归入药剂</summary>
    public abstract class StellarFlaskBuff : StellarPotionBuff
    {
        public override void SetStaticDefaults() {
            base.SetStaticDefaults();
            Main.meleeBuff[Type] = true;
            Main.persistentBuff[Type] = true;
            BuffID.Sets.IsAFlaskBuff[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex) {
            player.MeleeEnchantActive = true;
            Imbue(player.GetModPlayer<StellarPotionPlayer>());
        }

        protected abstract void Imbue(StellarPotionPlayer modPlayer);
    }
}
