using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.Buffs.SunMoonGods
{
    /// <summary>
    /// 认知错乱:星月贤者尾杀时身处可见区外的白雾里持续获得,每秒失去 100 点生命
    /// 扣血在 EDamageOverTimePlayer 结算;施加与续时在 SageFinalePlayer,回到可见区后照常倒数消失,时长不随专家和大师延长
    /// </summary>
    public class CognitiveDisarray : DotBuff
    {
        public override int DamagePlayerPerSec => SageDirector.DisarrayLifePerSecond;
        public override int DamageEnemiesPerSec => SageDirector.DisarrayLifePerSecond;

        public override void SetStaticDefaults() {
            base.SetStaticDefaults();
            Main.buffNoSave[Type] = true;
            BuffID.Sets.LongerExpertDebuff[Type] = false;
            BuffID.Sets.NurseCannotRemoveDebuff[Type] = true;
        }
    }
}
