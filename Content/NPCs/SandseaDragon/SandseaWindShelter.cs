using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.SandseaDragon
{
    /// <summary>
    /// 沙海冥龙在场时所有玩家免疫强风:三阶段会强制刮沙尘暴,原版每帧给露天的玩家挂强风
    /// 原版在 PreUpdateBuffs 之前挂这个减益、随后清空免疫表再结算减益,所以免疫在 PostUpdateBuffs 写:本帧已挂上的当场清掉并撤掉推力,下一帧挂不上
    /// 每个端都对每个玩家跑,单人与联机一致
    /// </summary>
    public class SandseaWindShelter : ModPlayer
    {
        public override void PostUpdateBuffs() {
            if (!NPC.AnyNPCs(ModContent.NPCType<SandseaDragonHead>())) {
                return;
            }
            Player.buffImmune[BuffID.WindPushed] = true;
            if (Player.HasBuff(BuffID.WindPushed)) {
                Player.ClearBuff(BuffID.WindPushed);
            }
            Player.windPushed = false;
        }
    }
}
