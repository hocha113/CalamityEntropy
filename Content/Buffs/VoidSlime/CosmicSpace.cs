using CalamityEntropy.Core.CalamityRef;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Buffs.VoidSlime
{
    /// <summary>宇宙空间:无限飞行,虚空史莱姆二阶段起每帧给本地玩家续上,Boss 消失后半秒内移除</summary>
    public class CosmicSpace : ModBuff
    {
        public override void SetStaticDefaults() {
            //归类为减益,防止右键取消
            Main.debuff[Type] = true;
            Main.buffNoSave[Type] = true;
            Main.buffNoTimeDisplay[Type] = true;
            BuffID.Sets.NurseCannotRemoveDebuff[Type] = true;
        }

        /// <summary>供 CEPlayerHooks 调用,当前直接返回原值</summary>
        public static int ScaleHeal(Player player, int amount) => amount;
    }

    /// <summary>宇宙空间飞行补给,需在装备结算后的飞行结算前补满翼力</summary>
    public class CosmicSpacePlayer : ModPlayer
    {
        public override void PostUpdateRunSpeeds() {
            if (!Player.HasBuff<CosmicSpace>()) {
                return;
            }
            //火箭靴折进来的超额翼力留着,只补不削
            if (Player.wingTime < Player.wingTimeMax) {
                Player.wingTime = Player.wingTimeMax;
            }
            Player.rocketTime = Player.rocketTimeMax;
            if (Player.mount.Active) {
                Player.mount.ResetFlightTime(Player.velocity.X);
            }
            //灾厄的飞行条只画本地玩家
            if (Player.whoAmI == Main.myPlayer) {
                CECal.GrantInfiniteFlight(Player);
            }
        }
    }
}
