using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace CalamityEntropy.Content.Items.Potions.Stellar
{
    /// <summary>星辰炼药锅,太空药水的制作站,同时算作炼药桌(含三分之一不耗材料)、瓶子、桌子与灌注站</summary>
    public class StellarCauldron : ModItem
    {
        public override void SetDefaults() {
            Item.DefaultToPlaceableTile(ModContent.TileType<StellarCauldronTile>());
            Item.width = 30;
            Item.height = 38;
            Item.maxStack = Item.CommonMaxStack;
            Item.value = Item.sellPrice(gold: 15);
            Item.rare = ItemRarityID.Red;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient(ItemID.AlchemyTable)
                .AddIngredient(ItemID.ImbuingStation)
                .AddIngredient(ItemID.LunarBar, 10)
                .AddTile(TileID.LunarCraftingStation)
                .Register();
        }
    }

    /// <summary>2x3 落地制作站,贴图由物品图按 16+2 插缝得来</summary>
    public class StellarCauldronTile : ModTile
    {
        //锅心星芒在 32x48 画布里的位置,像素(物品图底对齐,上方空 10)
        private static readonly Vector2 StarOffset = new(15f, 31f);
        public const int SparkleChance = 9;

        public override void SetStaticDefaults() {
            Main.tileFrameImportant[Type] = true;
            Main.tileNoAttach[Type] = true;
            Main.tileLighted[Type] = true;
            Main.tileLavaDeath[Type] = false;
            TileObjectData.newTile.CopyFrom(TileObjectData.Style2xX);
            TileObjectData.newTile.LavaDeath = false;
            TileObjectData.addTile(Type);
            TileID.Sets.DisableSmartCursor[Type] = true;
            AdjTiles = new int[] { TileID.AlchemyTable, TileID.Bottles, TileID.Tables, TileID.ImbuingStation };
            AddMapEntry(new Color(96, 104, 214), CreateMapEntryName());
            DustType = DustID.BlueTorch;
        }

        public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b) {
            r = 0.22f;
            g = 0.26f;
            b = 0.52f;
        }

        public override void DrawEffects(int i, int j, SpriteBatch spriteBatch, ref TileDrawInfo drawData) {
            if (Main.gamePaused || !Main.instance.IsActive || Lighting.UpdateEveryFrame && !Main.rand.NextBool(4)) {
                return;
            }
            Tile tile = Main.tile[i, j];
            //只在左上格出一次,不然六格各冒一份
            if (tile.TileFrameX % 36 != 0 || tile.TileFrameY != 0 || !Main.rand.NextBool(SparkleChance)) {
                return;
            }
            Vector2 pos = new Vector2(i * 16, j * 16) + StarOffset + Main.rand.NextVector2Circular(9f, 6f);
            Dust d = Dust.NewDustPerfect(pos, DustID.DungeonSpirit, new Vector2(0f, -Main.rand.NextFloat(0.4f, 1.1f)), 100, default, Main.rand.NextFloat(0.6f, 0.9f));
            d.noGravity = true;
            d.fadeIn = 1.1f;
        }
    }

    /// <summary>原版只在炼药桌本体旁置 alchemyTable,锅旁边要自己补;AdjTiles 在 Update 中段刷新,PostUpdate 之后合成界面才读它</summary>
    public class StellarCauldronPlayer : ModPlayer
    {
        public override void PostUpdate() {
            if (Player.whoAmI == Main.myPlayer && Player.adjTile[ModContent.TileType<StellarCauldronTile>()]) {
                Player.alchemyTable = true;
            }
        }
    }
}
