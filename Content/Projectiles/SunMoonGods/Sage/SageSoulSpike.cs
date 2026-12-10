using CalamityEntropy.Content.NPCs.SunMoonGods.Sage;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using Terraria;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Sage
{
    /// <summary>
    /// 尖刺回旋的灵魂尖刺:符文飞剑的深蓝版换一套飞法,出生后顺着朝圆心的方向减速蓄势 18 帧(不判定),再以 48 直射,是先知飞剑的两倍
    /// 拖尾、剑身与灵魂紊乱继承 SageRuneSword;ai[0] 存活帧,ai[1] 射向的角度
    /// </summary>
    public class SageSoulSpike : SageRuneSword
    {
        private float Age => Projectile.ai[0];

        public override void SetDefaults() {
            base.SetDefaults();
            Projectile.timeLeft = SageDirector.SoulSpikeDelay + SageDirector.SoulSpikeLife;
        }

        public override void AI() {
            Projectile.ai[0]++;
            float aim = Projectile.ai[1];
            if (Age < SageDirector.SoulSpikeDelay) {
                Projectile.velocity *= 0.9f;
                Projectile.rotation = Age <= 1f ? aim : Projectile.rotation.AngleLerp(aim, 0.3f);
                if (!Main.dedServ && Main.rand.NextBool(3)) {
                    SageVfx.Converge(Projectile.Center, 20f, 60f);
                }
                return;
            }
            if (Age == SageDirector.SoulSpikeDelay) {
                Projectile.rotation = aim;
                Projectile.velocity = aim.ToRotationVector2() * SageDirector.SoulSpikeSpeed;
                SageVfx.Cue("crystalsound" + Main.rand.Next(1, 4), Projectile.Center, 1.4f, 0.45f, 6);
            }
        }

        public override bool CanHitPlayer(Player target) => Age > SageDirector.SoulSpikeDelay;
    }
}
