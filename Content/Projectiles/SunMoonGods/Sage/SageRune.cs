using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Projectiles.Prophet;
using System;
using Terraria;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Sage
{
    /// <summary>
    /// 先知环身符文的深蓝版:绕本体转 100 帧后锁向射出,绘制由 SageKitRenderer 集中做
    /// 射出段改写:推力比先知慢 20%,锁向时按到玩家的距离除以终速外推玩家位置(上限 40 帧),先知只外推 6 帧
    /// </summary>
    public class SageRune : ProphetRune, ISageProjectile
    {
        public override string Texture => "CalamityEntropy/Content/Projectiles/Prophet/ProphetRune";

        /// <summary>绕身帧数、半径与转速,与先知一致</summary>
        private const int OrbitFrames = 100;
        private const float OrbitRadius = 86f;
        private const float OrbitSpin = 0.12f;
        private const float SearchRange = 4000f;

        public override void AI() {
            NPC owner = ((int)Projectile.ai[0]).ToNPC();
            counter++;
            if (counter < OrbitFrames) {
                Projectile.Center = owner.Center + Projectile.ai[1].ToRotationVector2().RotatedBy(Main.GameUpdateCount * OrbitSpin) * OrbitRadius;
            }
            if (counter == OrbitFrames) {
                Projectile.velocity = (Projectile.Center - lastPos) * 2;
                byte plr = Player.FindClosest(Projectile.Center, (int)SearchRange, (int)SearchRange);
                if (plr >= 0) {
                    Player player = Main.player[plr];
                    float lead = Math.Min(Projectile.Distance(player.Center) / SageDirector.OrbRuneCruise, SageDirector.OrbRuneLeadMax);
                    Projectile.rotation = (player.Center + player.velocity * lead - Projectile.Center).ToRotation();
                }
            }
            if (counter > OrbitFrames) {
                Projectile.velocity *= SageDirector.OrbRuneDrag;
                Projectile.velocity += Projectile.rotation.ToRotationVector2() * SageDirector.OrbRuneThrust;
            }
            lastPos = Projectile.Center;
        }

        public override bool PreDraw(ref Color lightColor) => false;
    }

    /// <summary>先知异形符文的深蓝版:贴身转 150 帧后螺旋外扩,行为继承先知,绘制由 SageKitRenderer 集中做</summary>
    public class SageRuneAlt : ProphetRuneAlt, ISageProjectile
    {
        public override string Texture => "CalamityEntropy/Content/Projectiles/Prophet/ProphetRuneAlt";

        public override bool PreDraw(ref Color lightColor) => false;
    }
}
