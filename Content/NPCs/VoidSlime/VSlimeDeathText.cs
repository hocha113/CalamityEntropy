using CalamityEntropy.Content.Buffs.VoidSlime;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using Terraria;
using Terraria.Chat;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.VoidSlime
{
    /// <summary>终极黑洞与最终闪光的弹幕挂这个标记,死于它们的玩家用「中微子」那条死亡文本</summary>
    public interface IVSlimeAnnihilator
    {
    }

    /// <summary>
    /// 虚空史莱姆的特殊死亡文本与战后公告
    /// 死亡原因在死者自己的端上改写(PreKill 先于死亡包广播),文本是 NetworkText,各端按自己的语言显示
    /// </summary>
    public class VSlimeDeathText : ModPlayer
    {
        private const string Root = "Mods.CalamityEntropy.VSlimeDeath.";

        /// <summary>原版持续掉血致死用的 ByOther 编号:8 通用、9 中毒、10 带电、23 叶绿孢子,身上同时有别的减益时编号会换</summary>
        private static bool IsLifeRegenDeath(int other) => other == 8 || other == 9 || other == 10 || other == 23;

        public override bool PreKill(double damage, int hitDirection, bool pvp, ref bool playSound, ref bool genDust, ref PlayerDeathReason damageSource) {
            string key = PickKey(damageSource);
            if (key != null) {
                damageSource = PlayerDeathReason.ByCustomReason(NetworkText.FromKey(Root + key, Player.name));
            }
            return true;
        }

        private string PickKey(PlayerDeathReason reason) {
            int type = reason.SourceProjectileType;
            if (type > 0 && ModContent.GetModProjectile(type) is ModProjectile modProj) {
                if (modProj is IVSlimeAnnihilator) {
                    return "Neutrino";
                }
                if (modProj is VSlimeHostileProjectile) {
                    return ByBoss();
                }
            }
            int npc = reason.SourceNPCIndex;
            if (npc >= 0 && npc < Main.maxNPCs && Main.npc[npc].active && Main.npc[npc].ModNPC is VoidSlime boss) {
                //终极黑洞就是本体自己,按它当下的招认
                return boss.CurrentStateIndex == Core.VSlimeStateIndex.UltimateHole ? "Neutrino" : ByBoss();
            }
            if (IsLifeRegenDeath(reason.SourceOtherIndex) && Player.HasBuff<CosmicDecay>()) {
                return "Decay";
            }
            return null;
        }

        /// <summary>被本体或它的弹幕杀死时两条随机取一条</summary>
        private static string ByBoss() => Main.rand.NextBool() ? "Star" : "Paper";

        /// <summary>首次击败时在聊天栏发一条公告,单人走 NewText,服务器走广播</summary>
        public static void AnnounceBlessing() {
            Color color = new Color(50, 255, 130);
            string key = Root + "Blessing";
            if (Main.netMode == NetmodeID.SinglePlayer) {
                Main.NewText(Language.GetTextValue(key), color);
            }
            else if (Main.netMode == NetmodeID.Server) {
                ChatHelper.BroadcastChatMessage(NetworkText.FromKey(key), color);
            }
        }
    }
}
