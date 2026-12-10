using CalamityEntropy.Content.Buffs.PortsDoT;
using CalamityEntropy.Core.CalamityRef;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Core
{
    /// <summary>PortsDoT 减益结算参数(LostRegen 每 2 点 = 1 点/秒)</summary>
    public class CEDoTEntry
    {
        public int LostRegen;          //lifeRegen 扣减量
        public int MinTick = 1;        //跳字下限
        public float TickMult = 0.25f; //跳字 = max(LostRegen * TickMult, MinTick)
        public bool ElectricMoving;    //横向移动中 DoT ×4
        public bool WetBoost;          //浸湿或水系减益时 ×1.5
        public bool ScaleWithMaxLife;  //lifeMax>=100万时改用 lifeMax/500
    }

    /// <summary>FullName 晚于 EGlobalNPC,由本类自乘 DebuffDamageMult</summary>
    public class CEDoTGlobalNPC : GlobalNPC
    {
        public static readonly Dictionary<int, CEDoTEntry> Registry = new Dictionary<int, CEDoTEntry>();

        public static void Register(int buffType, CEDoTEntry entry) {
            Registry[buffType] = entry;
        }

        /// <summary>未装灾厄时补注册原版带电(静止 15/s,横向移动 ×4)</summary>
        public override void SetStaticDefaults() {
            if (!CERef.Has) {
                Register(BuffID.Electrified, new CEDoTEntry { LostRegen = 30, ElectricMoving = true });
            }
        }

        public override void Unload() {
            Registry.Clear();
        }

        public override void DrawEffects(NPC npc, ref Color drawColor) {
            if (!CERef.Has && npc.HasBuff(BuffID.Electrified) && Main.rand.NextBool(2)) {
                Dust d = Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.Electric, Main.rand.NextFloat(-2f, 2f), Main.rand.NextFloat(-2f, 2f), 0, default, 0.35f);
                d.noGravity = true;
            }
        }

        public override void UpdateLifeRegen(NPC npc, ref int damage) {
            float dotMult = 0f;
            for (int i = 0; i < NPC.maxBuffs; i++) {
                if (npc.buffTime[i] <= 0 || !Registry.TryGetValue(npc.buffType[i], out var entry))
                    continue;

                if (dotMult == 0f)
                    dotMult = npc.Entropy().DebuffDamageMult();

                int regen = entry.LostRegen;
                if (entry.ScaleWithMaxLife && npc.lifeMax >= 1000000)
                    regen = npc.lifeMax / 500;
                if (entry.ElectricMoving && npc.velocity.X != 0f)
                    regen *= 4;
                if (entry.WetBoost && IsWetTarget(npc))
                    regen = (int)(regen * 1.5f);
                if (dotMult != 1f)
                    regen = (int)(regen * dotMult);

                if (npc.lifeRegen > 0)
                    npc.lifeRegen = 0;
                npc.lifeRegen -= regen;

                int tick = Math.Max((int)(regen * entry.TickMult), entry.MinTick);
                if (damage < tick)
                    damage = tick;
            }
        }

        private static bool IsWetTarget(NPC npc) {
            return npc.wet || npc.honeyWet || npc.dripping
                || npc.HasBuff<CrushDepth>() || npc.HasBuff<HadopelagicPressure>();
        }

        public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers) {
            if (npc.HasBuff<ArmorCrunch>())
                modifiers.Defense.Flat -= ArmorCrunch.DefenseReduction;
            if (npc.HasBuff<Crumbling>())
                modifiers.Defense.Flat -= Crumbling.DefenseReduction;
            if (npc.HasBuff<MarkedforDeath>())
                modifiers.SourceDamage *= MarkedforDeath.DamageTakenMult;
        }

        public override void PostAI(NPC npc) {
            float slow = 1f;
            if (npc.HasBuff<TemporalSadness>())
                slow += 0.2f;
            if (npc.HasBuff<GalvanicCorrosion>())
                slow += 0.05f;
            if (slow > 1f)
                npc.velocity /= slow;

            if (npc.HasBuff<VulnerabilityHex>() || npc.HasBuff<TrueVulnerabilityHex>())
                npc.velocity = Vector2.Clamp(npc.velocity, new Vector2(-5f, -5f), new Vector2(5f, 10f));
        }
    }
}
