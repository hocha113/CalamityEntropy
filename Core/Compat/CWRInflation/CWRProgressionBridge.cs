using CalamityEntropy.Content.Items;
using CalamityEntropy.Content.Tiles;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Core.Compat.CWRInflation
{
    /// <summary>
    /// 异界复苏终局材料桥接：检测到 CWR 加载时，为褪色符石（FadingRunestone）追加帝江/鲲鹏材料配方，
    /// 让渊洋神迹套与 20 件终局武器自然衔接 CWR 的 T10–T11 帝江/鲲鹏终局舞台，不破坏原有配方。
    /// </summary>
    internal sealed class CWRProgressionBridge : ModSystem
    {
        public override bool IsLoadingEnabled(Mod mod) => CWRCompatBridge.Active;

        public override void AddRecipes() {
            int runestone = ModContent.ItemType<FadingRunestone>();
            int voidBar = ModContent.ItemType<VoidBar>();
            int voidWell = ModContent.TileType<VoidWellTile>();

            bool hasDijiangDust = CWRCompatBridge.TryFindCWRItem("DijiangDust", out int dijiangDust);
            bool hasPengFeather = CWRCompatBridge.TryFindCWRItem("PengFeather", out int pengFeather);
            bool hasGuixuBar = CWRCompatBridge.TryFindCWRItem("GuixuBar", out int guixuBar);

            // 首选：虚空锭 × 5 + 混沌黄尘 × 8 + 鹏羽 × 8（帝江 + 鲲鹏双终局材料）
            if (hasDijiangDust && hasPengFeather) {
                Recipe.Create(runestone)
                    .AddIngredient(voidBar, 5)
                    .AddIngredient(dijiangDust, 8)
                    .AddIngredient(pengFeather, 8)
                    .AddTile(voidWell)
                    .Register();
                return;
            }

            // 兜底：若某端仅开启帝江掉落物门，则使用混沌黄尘 + 归墟锭桥接
            if (hasDijiangDust && hasGuixuBar) {
                Recipe.Create(runestone)
                    .AddIngredient(voidBar, 5)
                    .AddIngredient(dijiangDust, 10)
                    .AddIngredient(guixuBar, 5)
                    .AddTile(voidWell)
                    .Register();
            }
        }
    }
}
