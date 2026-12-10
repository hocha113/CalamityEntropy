using CalamityEntropy.Content.Items;
using CalamityEntropy.Content.Tiles;
using CalamityEntropy.Core.CalamityRef;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Core.Compat.CWRInflation
{
    /// <summary>
    /// 异界复苏终局材料桥接，为褪色符石追加帝江/鲲鹏材料配方
    /// 三模组同载时自动禁用 23.0 灾厄捷径，防提前合成 S12 终局套装跳关
    /// </summary>
    internal sealed class CWRProgressionBridge : ModSystem
    {
        private bool addedBridgeRecipe;

        public override bool IsLoadingEnabled(Mod mod) => CWRCompatBridge.Active;

        public override void AddRecipes() {
            addedBridgeRecipe = false;
            int runestone = ModContent.ItemType<FadingRunestone>();
            int voidBar = ModContent.ItemType<VoidBar>();
            int voidWell = ModContent.TileType<VoidWellTile>();

            bool hasDijiangDust = CWRCompatBridge.TryFindCWRItem("DijiangDust", out int dijiangDust);
            bool hasPengFeather = CWRCompatBridge.TryFindCWRItem("PengFeather", out int pengFeather);
            bool hasGuixuBar = CWRCompatBridge.TryFindCWRItem("GuixuBar", out int guixuBar);

            //首选，虚空锭×5 + 混沌黄尘×8 + 鹏羽×8
            if (hasDijiangDust && hasPengFeather) {
                Recipe.Create(runestone)
                    .AddIngredient(voidBar, 5)
                    .AddIngredient(dijiangDust, 8)
                    .AddIngredient(pengFeather, 8)
                    .AddTile(voidWell)
                    .Register();
                addedBridgeRecipe = true;
                return;
            }

            //兜底，单开帝江掉落门时用混沌黄尘 + 归墟锭桥接
            if (hasDijiangDust && hasGuixuBar) {
                Recipe.Create(runestone)
                    .AddIngredient(voidBar, 5)
                    .AddIngredient(dijiangDust, 10)
                    .AddIngredient(guixuBar, 5)
                    .AddTile(voidWell)
                    .Register();
                addedBridgeRecipe = true;
            }
        }

        public override void PostAddRecipes() {
            if (!addedBridgeRecipe || !CERef.Has) {
                return;
            }
            int runestone = ModContent.ItemType<FadingRunestone>();
            int exoPrism = CEID.Item_ExoPrism;
            int ashes = CEID.Item_AshesofAnnihilation;
            if (runestone <= 0 || (exoPrism <= 0 && ashes <= 0)) {
                return;
            }
            //三模组同载禁用 23.0 灾厄捷径，统一走帝江/鲲鹏终局桥接配方
            for (int i = 0; i < Recipe.numRecipes; i++) {
                Recipe recipe = Main.recipe[i];
                if (recipe == null || recipe.Disabled || recipe.createItem.type != runestone) {
                    continue;
                }
                bool isCalShortcut = (exoPrism > 0 && recipe.HasIngredient(exoPrism))
                    || (ashes > 0 && recipe.HasIngredient(ashes));
                if (isCalShortcut) {
                    recipe.DisableRecipe();
                }
            }
        }
    }
}
