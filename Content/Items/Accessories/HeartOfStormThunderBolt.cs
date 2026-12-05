using CalamityEntropy.Common;
using CalamityEntropy.Content.Projectiles;
using System;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Accessories
{
    /// <summary>风暴之心命中触发的落雷,沿途碰到的敌人各吃一次;不由它自己的命中再触发</summary>
    public class HeartOfStormThunderBolt : SkyThunderBolt
    {
        public const int BaseDamage = 800;              //按通用伤害加成缩放
        public const int ProcCooldown = 60;             //帧
        public const float SkyHeight = 640f;            //起点最高离落点,像素
        public const int ArmorPen = 256;                //旧电光同值
        public static readonly Color Deep = new(92, 190, 255);
        public static readonly Color Bright = new(206, 248, 255);

        public override float BaseSpeed => 17f;
        public override int LingerTime => 20;
        public override int FadeTime => 14;
        public override float BaseWidth => 40f;

        public override void SetBoltDefaults() {
            Projectile.DamageType = DamageClass.Generic;
            Projectile.ArmorPenetration = ArmorPen;
        }

        public override Color BoltColor(float factor) {
            float pulse = 0.9f + 0.1f * MathF.Sin(Main.GlobalTimeWrappedHourly * 22f + Projectile.identity);
            return Color.Lerp(Deep, Bright, 0.3f + 0.7f * factor) * pulse;
        }

        protected override void OnLand(Vector2 landPos) {
            CEUtils.PlaySound("ThunderStrike", Main.rand.NextFloat(1.2f, 1.45f), landPos, 4, 0.28f);
        }

        /// <summary>命中方客户端调用,冷却由 <see cref="CECooldowns"/> 记</summary>
        public static void TrySummon(Player player, NPC npc) {
            if (!CECooldowns.CheckBMProc("HeartOfStormBolt", ProcCooldown))
                return;
            int damage = (int)player.GetTotalDamage(DamageClass.Generic).ApplyTo(BaseDamage);
            Projectile.NewProjectile(player.GetSource_FromThis(), SkyOrigin(npc.Center, SkyHeight), Vector2.UnitY, ModContent.ProjectileType<HeartOfStormThunderBolt>(), damage, 0f, player.whoAmI, 0f, 0f, npc.whoAmI + 1);
        }
    }
}
