using CalamityEntropy.Core.CalamityRef;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Buffs.VoidSlime
{
    /// <summary>
    /// 宇宙空间:可以无限飞行。虚空史莱姆二阶段起由 Boss 在每个客户端给本地玩家逐帧续上,Boss 消失后半秒内消失
    /// 11.30 起不再有回血惩罚
    /// </summary>
    public class CosmicSpace : ModBuff
    {
        public override void SetStaticDefaults() {
            //策划把它归在减益里,右键取消不掉
            Main.debuff[Type] = true;
            Main.buffNoSave[Type] = true;
            Main.buffNoTimeDisplay[Type] = true;
            BuffID.Sets.NurseCannotRemoveDebuff[Type] = true;
        }

        /// <summary>旧版的吸血折半已取消,钩子 CEPlayerHooks 仍调这里,原样返回</summary>
        public static int ScaleHeal(Player player, int amount) => amount;
    }

    /// <summary>宇宙空间的飞行补给。增益的 Update 早于装备结算,那时翼力上限还是 0,回满只能放到飞行结算之前</summary>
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
