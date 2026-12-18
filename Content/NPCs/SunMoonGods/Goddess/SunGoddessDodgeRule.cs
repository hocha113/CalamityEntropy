using CalamityEntropy.Content.Projectiles.SunMoonGods;
using CalamityEntropy.Core.Hooks;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Goddess
{
    /// <summary>
    /// FTW 世界里太阳女神的接触伤害与全部弹幕均照原版白天光女禁止闪避(绕过神圣/暗影/黑腰带/混乱之脑及模组闪避钩子)
    /// 独立无敌帧槽 ImmunityCooldownID.Bosses 已在 SunGoddess.CanHitPlayer 与 GodHostileProjectile.SetDefaults 设置
    /// </summary>
    internal sealed class SunGoddessDodgeRule : ICELoader
    {
        void ICELoader.LoadData() {
            CEDetourRegistry.Add(() => On_NPC.IsDamageDodgeable += NoDodgeForGoddess, () => On_NPC.IsDamageDodgeable -= NoDodgeForGoddess);
            CEDetourRegistry.Add(() => On_Projectile.IsDamageDodgable += NoDodgeForGoddessProj, () => On_Projectile.IsDamageDodgable -= NoDodgeForGoddessProj);
        }

        private static bool NoDodgeForGoddess(On_NPC.orig_IsDamageDodgeable orig, NPC self) {
            if (Main.getGoodWorld && self.type == ModContent.NPCType<SunGoddess>()) {
                return false;
            }
            return orig(self);
        }

        private static bool NoDodgeForGoddessProj(On_Projectile.orig_IsDamageDodgable orig, Projectile self) {
            if (Main.getGoodWorld && self.ModProjectile is GodHostileProjectile { Kind: GodKind.Sun }) {
                return false;
            }
            return orig(self);
        }
    }
}
