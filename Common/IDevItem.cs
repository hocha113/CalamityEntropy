using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Common
{
    public interface IDevItem
    {
        public string DevName { get; }
    }
    public class DevGItem : GlobalItem
    {

        public override void ModifyTooltips(Item entity, List<TooltipLine> tooltips) {
            if (entity.ModItem != null && entity.ModItem is IDevItem i) {
                TooltipLine tl = new TooltipLine(Mod, "EntropyDonorName", Mod.GetLocalization("Owner").Value + " " + i.DevName);
                tl.OverrideColor = Color.Yellow;
                tooltips.Add(tl);
            }
        }
    }
}
