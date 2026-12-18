using CalamityEntropy.Content.Buffs;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.EventHorizon
{
    /// <summary>深空冰蚀:敌怪每秒 300、玩家每秒 30,由 EDamageOverTimeNPC / Player 结算;挂着时身上泛起淡蓝冰晶微尘</summary>
    public class DeepSpaceFrostbite : DotBuff
    {
        private const int MistOdds = 4;

        public override int DamagePlayerPerSec => 30;
        public override int DamageEnemiesPerSec => 300;

        public override void SetStaticDefaults() {
            base.SetStaticDefaults();
            Main.buffNoSave[Type] = true;
            BuffID.Sets.LongerExpertDebuff[Type] = false;
        }

        public override void Update(NPC npc, ref int buffIndex) => Mist(npc.position, npc.width, npc.height);

        public override void Update(Player player, ref int buffIndex) => Mist(player.position, player.width, player.height);

        private static void Mist(Vector2 position, int width, int height) {
            if (Main.dedServ || !Main.rand.NextBool(MistOdds) || !Main.rand.NextBool(3)) {
                return;
            }
            Vector2 at = position + new Vector2(Main.rand.NextFloat(width), Main.rand.NextFloat(height));
            Dust d = Dust.NewDustPerfect(at, DustID.IceTorch, new Vector2(0f, -0.6f), 120, default, 0.9f);
            d.noGravity = true;
        }
    }
}
