using CalamityEntropy.Content.Buffs.SunMoonGods;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.SunMoonGods.Sage
{
    /// <summary>
    /// 尾杀白雾的判定:每个玩家在自己的端上按位置判定,圆心读 NPC 上同步的 FinaleCenter
    /// 雾浓度过半且玩家中心在可见区外时,每帧把认知错乱续到 30 帧;生命流失由减益自己结算并随生命同步
    /// </summary>
    public class SageFinalePlayer : ModPlayer
    {
        public override void PreUpdateBuffs() {
            if (Player.whoAmI != Main.myPlayer || Player.dead || !Player.active) {
                return;
            }
            float radiusSq = SageDirector.FogRadius * SageDirector.FogRadius;
            foreach (NPC npc in Main.ActiveNPCs) {
                if (npc.ModNPC is not StarmoonSage sage || sage.Context is not { InFinale: true } ctx) {
                    continue;
                }
                if (ctx.FogStrength < SageDirector.DisarrayFogThreshold) {
                    continue;
                }
                if (Vector2.DistanceSquared(Player.Center, ctx.FinaleCenter) > radiusSq) {
                    Player.AddBuff(ModContent.BuffType<CognitiveDisarray>(), SageDirector.DisarrayRefreshFrames);
                }
                return;
            }
        }
    }
}
