using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.Requiem
{
    /// <summary>
    /// 安魂曲的白色脉冲弹:原版脉冲弓那样的纯白细长光束弹,很快,能穿透 2 个敌人;首帧在枪口放火光与抛壳
    /// 命中时若使用者的治疗冷却已好,从命中点向使用者送回一道绿色治疗脉冲
    /// </summary>
    public class RequiemPulseBolt : ModProjectile
    {
        public const int HitboxSize = 8;
        public const int ExtraUpdates = 3;
        public const int LifeUpdates = 240;
        public const int Pierce = 2;
        public const int TrailLength = 12;
        private static readonly Color Pale = new(220, 235, 255);

        public override string Texture => CEUtils.WhiteTexPath;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
        }

        public override void SetDefaults() {
            Projectile.width = HitboxSize;
            Projectile.height = HitboxSize;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.penetrate = Pierce;
            Projectile.extraUpdates = ExtraUpdates;
            Projectile.timeLeft = LifeUpdates;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
        }

        public override void AI() {
            Projectile.rotation = Projectile.velocity.ToRotation();
            if (Projectile.localAI[0] == 0f) {
                Projectile.localAI[0] = 1f;
                Vector2 aim = Projectile.velocity.SafeNormalize(Vector2.UnitX);
                Player owner = Main.player[Projectile.owner];
                RequiemVfx.MuzzleFlash(Projectile.Center, aim, RequiemVfx.Ember, owner.velocity);
                RequiemVfx.Shell(owner, Projectile.Center, aim);
            }
            Lighting.AddLight(Projectile.Center, 0.7f, 0.75f, 0.85f);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            if (Projectile.owner != Main.myPlayer) {
                return;
            }
            Player owner = Main.player[Projectile.owner];
            if (owner.GetModPlayer<RequiemPlayer>().TryStartHealCooldown()) {
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), target.Center, Main.rand.NextVector2CircularEdge(6f, 6f), ModContent.ProjectileType<RequiemHealPulse>(), 0, 0f, Projectile.owner);
            }
            RequiemVfx.Sparks(target.Center, Projectile.velocity.SafeNormalize(Vector2.UnitX), 5, 0.6f, 3f, 8f, Pale, Color.White, 12);
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D spindle = GodDraw.Spindle;
            float rot = Projectile.rotation + MathHelper.PiOver2;
            GodDraw.BeginAdditive();
            for (int i = Projectile.oldPos.Length - 1; i >= 0; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = 1f - i / (float)Projectile.oldPos.Length;
                GodDraw.Centered(spindle, Projectile.oldPos[i] + Projectile.Size / 2f, GodDraw.Add(Pale, 0.35f * t), rot, new Vector2(0.3f, 1.2f) * t);
            }
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(Pale, 0.6f), 0f, 0.18f);
            GodDraw.Centered(spindle, Projectile.Center, GodDraw.Add(Color.White, 1f), rot, new Vector2(0.4f, 1.8f));
            GodDraw.End();
            return false;
        }
    }
}
