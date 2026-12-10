using CalamityEntropy.Common;
using Microsoft.Xna.Framework.Input;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Lores
{
    /// <summary>
    /// 接替灾厄 LoreItem;无重力、满亮度,按住 Shift 显示 Lore 全文
    /// 挂了 LoreEffect 才能用,背包右键开关,开关在 LoreReworkSystem
    /// </summary>
    public abstract class CELoreItem : ModItem
    {
        //文案沿用 Items.Lore 分类,避免回落到默认 Items 导致本地化失配
        public override string LocalizationCategory => "Items.Lore";

        /// <summary>是否已注册 LoreEffect</summary>
        public bool HasLoreEffect => LoreReworkSystem.loreEffects != null && LoreReworkSystem.loreEffects.ContainsKey(Type);

        public override void SetStaticDefaults() {
            ItemID.Sets.ItemNoGravity[Type] = true;
        }

        public override Color? GetAlpha(Color lightColor) => Color.White;

        //开关切换由 LoreReworkItem.UseItem 处理
        public override bool CanUseItem(Player player) => LoreEffect.Enabled && HasLoreEffect;

        //背包右键开关,不消耗物品
        public override bool CanRightClick() => LoreEffect.Enabled && HasLoreEffect;

        public override bool ConsumeItem(Player player) => false;

        public override void RightClick(Player player) {
            // 与 LoreReworkItem.UseItem 保持同一条开关路径
            LoreReworkSystem.ToggleLore(Item);
            if (Main.netMode == NetmodeID.MultiplayerClient)
                Main.LocalPlayer.Entropy().SyncPlayer(-1, Main.myPlayer, false);

            LoreEffect effect = LoreReworkSystem.loreEffects[Type];
            if (effect.useSound.HasValue)
                SoundEngine.PlaySound(LoreReworkSystem.Enabled(Type) ? effect.useSound.Value : CEUtils.GetSound("AscendantOff"), player.Center);
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips) {
            if (Main.keyState.IsKeyDown(Keys.LeftShift)) {
                tooltips.RemoveAll(line => line.Mod == "Terraria" && line.Name.StartsWith("Tooltip"));
                tooltips.Add(new TooltipLine(Mod, "CalamityEntropy:Lore", this.GetLocalizedValue("Lore")));
            }
            else {
                tooltips.Add(new TooltipLine(Mod, "CalamityEntropy:LoreHint", Language.GetTextValue("Mods.CalamityEntropy.LoreHoldShift")));
            }
        }
    }
}
