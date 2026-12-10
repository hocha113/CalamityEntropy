using CalamityEntropy.Core.Hooks;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess
{
    /// <summary>
    /// FTW 世界里太阳女神的接触伤害照原版白天光女不能被闪避,其余世界和全部弹幕照常可以闪避
    /// 原版把这条写死在 NPC.IsDamageDodgeable 的类型分支里,玩家撞怪结算时读它,模组 NPC 只能挂钩
    /// </summary>
    internal sealed class SunGoddessDodgeRule : ICELoader
    {
        void ICELoader.LoadData() {
            CEDetourRegistry.Add(() => On_NPC.IsDamageDodgeable += NoDodgeForGoddess, () => On_NPC.IsDamageDodgeable -= NoDodgeForGoddess);
        }

        private static bool NoDodgeForGoddess(On_NPC.orig_IsDamageDodgeable orig, NPC self) {
            if (Main.getGoodWorld && self.type == ModContent.NPCType<SunGoddess>()) {
                return false;
            }
            return orig(self);
        }
    }
}
