using CalamityEntropy.Content.Buffs;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Terraria;
using Terraria.ID;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.EventHorizon
{
    /// <summary>深空冰蚀:敌怪每秒 300、玩家每秒 30,由 EDamageOverTimeNPC / Player 结算;挂着时身上泛起淡蓝色的朦胧雾气</summary>
    public class DeepSpaceFrostbite : DotBuff
    {
        private const int MistOdds = 4;
        private const float MistOpacity = 0.35f;
        private const int MistLife = 40;
        private static readonly Color MistColor = new(170, 215, 255);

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
            if (Main.dedServ || !Main.rand.NextBool(MistOdds)) {
                return;
            }
            Vector2 at = position + new Vector2(Main.rand.NextFloat(width), Main.rand.NextFloat(height));
            PRTLoader.NewParticle<PRT_HeavySmokeCal>(at, new Vector2(Main.rand.NextFloat(-0.4f, 0.4f), -Main.rand.NextFloat(0.3f, 1f)), MistColor, Main.rand.NextFloat(0.4f, 0.7f))
                .Configure(MistOpacity, MistLife, Main.rand.NextFloat(-0.02f, 0.02f));
            if (Main.rand.NextBool(3)) {
                Dust d = Dust.NewDustPerfect(at, DustID.IceTorch, new Vector2(0f, -0.6f), 120, default, 0.9f);
                d.noGravity = true;
            }
        }
    }
}
