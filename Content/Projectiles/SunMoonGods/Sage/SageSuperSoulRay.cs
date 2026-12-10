using CalamityEntropy.Content.Buffs;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using CalamityEntropy.Content.Projectiles.VoidDestroyer;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Projectiles.SunMoonGods.Sage
{
    /// <summary>
    /// 三阶段超级灵魂射线:从本体嘴部沿 LockedAngle 水平射出 3200,可见宽 260、判定宽 170,持续 150 帧再用 15 帧收束
    /// 画法:深蓝直通道暗鞘 → 三层加法梯形光束(电蓝、冰蓝、白芯),炮口压一团星光;根部稍细,往前张开
    /// ai[0] 本体下标;localAI[0] 存活帧
    /// </summary>
    public class SageSuperSoulRay : ModProjectile, ISageProjectile
    {
        public override string Texture => "CalamityEntropy/Assets/Extra/Glow";

        private const float StartWidthMult = 0.6f;

        private float Age => Projectile.localAI[0];

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = (int)SageDirector.RayLength + 400;
        }

        public override void SetDefaults() {
            Projectile.width = 40;
            Projectile.height = 40;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.aiStyle = -1;
            Projectile.timeLeft = SageDirector.RayFireFrames + SageDirector.RayEndFrames;
            CooldownSlot = ImmunityCooldownID.Bosses;
        }

        public override void AI() {
            int index = (int)Projectile.ai[0];
            NPC owner = index >= 0 && index < Main.maxNPCs ? Main.npc[index] : null;
            if (owner == null || !owner.active || owner.ModNPC is not StarmoonSage sage || sage.Context == null || sage.Context.Dying) {
                Projectile.Kill();
                return;
            }
            Projectile.localAI[0]++;
            Projectile.rotation = sage.Context.LockedAngle;
            Projectile.Center = owner.Center + Projectile.rotation.ToRotationVector2() * SageDirector.MuzzleDistance;
            Projectile.velocity = Vector2.Zero;
            float env = Envelope();
            if (Main.dedServ || env <= 0.01f) {
                return;
            }
            Vector2 dir = Projectile.rotation.ToRotationVector2();
            for (float d = 0f; d < SageDirector.RayLength; d += 96f) {
                Lighting.AddLight(Projectile.Center + dir * d, 0.4f * env, 0.6f * env, 1.4f * env);
            }
            for (int i = 0; i < 3; i++) {
                float along = Main.rand.NextFloat(SageDirector.RayLength * 0.6f);
                int sideSign = Main.rand.NextBool() ? 1 : -1;
                Vector2 pos = Projectile.Center + dir * along + dir.RotatedBy(MathHelper.PiOver2) * sideSign * SageDirector.RayWidth * 0.45f * env;
                Dust d = Dust.NewDustPerfect(pos, DustID.MagicMirror, dir * Main.rand.NextFloat(6f, 14f), 0, default, Main.rand.NextFloat(1f, 1.6f));
                d.noGravity = true;
            }
        }

        /// <summary>宽度包络:开头 10 帧长满,末 15 帧收束</summary>
        private float Envelope() {
            float grow = MathHelper.Clamp(Age / SageDirector.RayGrowFrames, 0f, 1f);
            float end = MathHelper.Clamp(Projectile.timeLeft / (float)SageDirector.RayEndFrames, 0f, 1f);
            return (1f - (1f - grow) * (1f - grow)) * end;
        }

        public override bool? CanDamage() => Age >= SageDirector.RayGrowFrames && Projectile.timeLeft > SageDirector.RayEndFrames ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            Vector2 end = Projectile.Center + Projectile.rotation.ToRotationVector2() * SageDirector.RayLength;
            float point = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center, end, SageDirector.RayHitWidth, ref point);
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo info) {
            target.AddDebuffFixed(ModContent.BuffType<SoulDisorder>(), SageDirector.SoulDisorderFrames);
        }

        public override bool PreDraw(ref Color lightColor) {
            float env = Envelope();
            if (env <= 0.01f) {
                return false;
            }
            Vector2 start = Projectile.Center;
            Vector2 end = start + Projectile.rotation.ToRotationVector2() * SageDirector.RayLength;
            float width = SageDirector.RayWidth;
            float w0 = width * StartWidthMult;

            if (VDBeamDraw.BeginTapered(SageVfx.RuneDeep, new Color(30, 50, 140), 0.55f * env, 0f, BlendState.AlphaBlend)) {
                VDBeamDraw.TaperedQuad(start, end, w0 * 1.3f, width * 1.3f, env, 0f, 0f, 0.01f, 0.04f);
                VDBeamDraw.EndTapered();
            }
            DrawLayer(start, end, w0, width, SageVfx.RuneBlue, SageVfx.RuneLight, env, 2.3f);
            DrawLayer(start, end, w0 * 0.6f, width * 0.6f, SageVfx.RuneLight, SageVfx.RuneCore, env, 5.9f);
            DrawLayer(start, end, w0 * 0.25f, width * 0.25f, SageVfx.RuneCore, Color.White, env, 9.1f);

            Main.spriteBatch.UseAdditive();
            float time = Main.GlobalTimeWrappedHourly;
            float pulse = 0.85f + 0.15f * MathF.Sin(time * 14f);
            Texture2D glow = CEUtils.getExtraTex("Glow");
            Texture2D star = CEUtils.getExtraTex("StarTexture_White");
            Vector2 pos = start - Main.screenPosition;
            Main.spriteBatch.Draw(glow, pos, null, SageVfx.RuneBlue * env, 0f, glow.Size() / 2f, 3.2f * pulse * env, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(glow, pos, null, SageVfx.RuneCore * env, 0f, glow.Size() / 2f, 1.4f * pulse * env, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(star, pos, null, Color.White * env, time * 2f, star.Size() / 2f, 0.9f * pulse * env, SpriteEffects.None, 0f);
            CEUtils.ReSetToEndShader();
            return false;
        }

        private static void DrawLayer(Vector2 start, Vector2 end, float wStart, float wEnd, Color color, Color core, float env, float seed) {
            if (VDBeamDraw.BeginTapered(color, core, env, seed)) {
                VDBeamDraw.TaperedQuad(start, end, wStart, wEnd, env, 0f, 0f, 0.01f, 0.04f);
                VDBeamDraw.EndTapered();
            }
            else {
                VDBeamDraw.DrawTapered(start, end, wStart, wEnd, color, core, env, 1f, seed, false, 0f, 0f, 0.01f, 0.04f);
            }
        }
    }
}
