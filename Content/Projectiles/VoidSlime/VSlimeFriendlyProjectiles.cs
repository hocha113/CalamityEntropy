using CalamityEntropy.Content.Buffs.VoidSlime;
using System;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>虚空星辰史莱姆宠物:飘在玩家肩后,两帧呼吸</summary>
    public class VoidStarSlimePet : ModProjectile
    {
        public override void SetStaticDefaults() {
            Main.projFrames[Type] = 2;
            Main.projPet[Type] = true;
        }

        public override void SetDefaults() {
            Projectile.width = 28;
            Projectile.height = 22;
            Projectile.friendly = true;
            Projectile.penetrate = -1;
            Projectile.netImportant = true;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft *= 5;
        }

        public override bool? CanCutTiles() => false;

        public override bool MinionContactDamage() => false;

        public override void AI() {
            Player player = Main.player[Projectile.owner];
            if (!player.dead && player.HasBuff(ModContent.BuffType<VoidStarSlimeBuff>())) {
                Projectile.timeLeft = 2;
            }
            float bob = MathF.Sin(Main.GlobalTimeWrappedHourly * 2f + Projectile.whoAmI) * 6f;
            Vector2 diff = player.Center + new Vector2(-48f * player.direction, -54f + bob) - Projectile.Center;
            if (diff.Length() > 2000f) {
                Projectile.Center += diff;
                Projectile.velocity = Vector2.Zero;
                Projectile.netUpdate = true;
            }
            else {
                Vector2 want = diff * 0.12f;
                if (want.Length() > 18f) {
                    want *= 18f / want.Length();
                }
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, want, 0.15f);
            }
            Projectile.spriteDirection = Projectile.velocity.X > 0.5f ? 1 : Projectile.velocity.X < -0.5f ? -1 : player.direction;
            Projectile.rotation = Projectile.velocity.X * 0.03f;
            if (++Projectile.frameCounter >= 24) {
                Projectile.frameCounter = 0;
                Projectile.frame = (Projectile.frame + 1) % Main.projFrames[Type];
            }
            Lighting.AddLight(Projectile.Center, 0.3f, 0.16f, 0.48f);
        }

        public override Color? GetAlpha(Color lightColor) => Color.Lerp(lightColor, Color.White, 0.6f);
    }
}
