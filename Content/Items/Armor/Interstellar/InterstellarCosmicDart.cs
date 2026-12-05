using CalamityEntropy.Content.Items.Ammo;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Armor.Interstellar
{
    /// <summary>
    /// 战士套的宇宙光镖:先向外迸开减速;生成时 75 格内有敌人(ai[0] 为 1)就转去快速追踪并活 4 秒,否则一路减速 2 秒后消失
    /// 星芒用光辉分形的星弹贴图换成亮紫色;收束态、同步、曳光沿用弹药基类
    /// </summary>
    public class InterstellarCosmicDart : TracerAmmoProj
    {
        public const string StarTexture = "CalamityEntropy/Content/Projectiles/FractalBlight";

        #region 调参旋钮
        public const int DriftLifetime = 2 * 60 * 2;    //按更新计,2 秒
        public const int HomingLifetime = 4 * 60 * 2;   //4 秒
        public const int BurstUpdates = 14;             //迸开阶段
        public const float Drag = 0.985f;               //每更新
        public const float HomingSpeed = 13f;           //像素每更新
        public const float HomingLerp = 0.09f;
        public const float SearchRange = InterstellarArmorPlayer.DartSearchRange;
        public const int RetargetInterval = 12;         //更新
        public const int FadeUpdates = 40;
        public static readonly Color Body = new(150, 70, 255);
        public static readonly Color Bright = new(212, 150, 255);
        public static readonly Color Core = new(246, 226, 255);
        private static readonly SoundStyle HitSound = new SoundStyle("CalamityEntropy/Assets/Sounds/crystalsound", 1, 3) with { Volume = 0.25f, Pitch = 0.6f, PitchVariance = 0.25f, MaxInstances = 3, SoundLimitBehavior = SoundLimitBehavior.IgnoreNew };
        #endregion

        private int updates;
        private int target = -1;
        private bool started;

        private bool Homing => Projectile.ai[0] != 0f;

        protected override int Updates => 2;
        protected override int Lifetime => DriftLifetime;

        protected override void SetAmmoDefaults() {
            Projectile.width = Projectile.height = 14;
            Projectile.DamageType = DamageClass.Generic;
            Projectile.tileCollide = false;
        }

        //追踪标记由生成方写进 ai[0],不清
        public override void OnSpawn(IEntitySource source) { }

        protected override AmmoTracer CreateTracer() => new(12, 11f, Body) { CoreColor = Core };

        protected override void FlightAI() {
            if (!started) {
                started = true;
                if (Homing) {
                    Projectile.timeLeft = HomingLifetime;
                }
            }
            updates++;
            if (!Homing || updates < BurstUpdates) {
                Projectile.velocity *= Drag;
            }
            else {
                if (updates % RetargetInterval == 0 || !Valid(target)) {
                    target = FindTarget();
                }
                if (Valid(target)) {
                    Vector2 want = (Main.npc[target].Center - Projectile.Center).SafeNormalize(Forward) * HomingSpeed;
                    Projectile.velocity = Vector2.Lerp(Projectile.velocity, want, HomingLerp);
                }
                else {
                    Projectile.velocity *= Drag;
                }
            }
            Projectile.rotation = Projectile.velocity.ToRotation();
            if (Tracer != null) {
                Tracer.Opacity = Fade;
            }
            Lighting.AddLight(Projectile.Center, Body.ToVector3() * 0.5f * Fade);
        }

        private float Fade => Math.Clamp(Projectile.timeLeft / (float)FadeUpdates, 0f, 1f);

        private static bool Valid(int index) => index >= 0 && index < Main.maxNPCs && Main.npc[index].active && Main.npc[index].CanBeChasedBy();

        private int FindTarget() {
            int best = -1;
            float bestDist = SearchRange;
            foreach (NPC npc in Main.ActiveNPCs) {
                if (!npc.CanBeChasedBy()) {
                    continue;
                }
                float d = Vector2.Distance(npc.Center, Projectile.Center);
                if (d < bestDist) {
                    bestDist = d;
                    best = npc.whoAmI;
                }
            }
            return best;
        }

        protected override void ImpactFX(Vector2 at, Vector2 forward, bool onTile) {
            SoundEngine.PlaySound(HitSound, at);
            PRTLoader.NewParticle<PRT_SparkleCal>(at, Vector2.Zero, Color.White, 0.7f).Configure(Bright, 12, 0f, 2.2f);
            for (int i = 0; i < 6; i++) {
                Vector2 dir = (-forward).RotatedBy(Main.rand.NextFloat(-1.2f, 1.2f));
                PRTLoader.NewParticle<PRT_GlowSparkCal>(at, dir * Main.rand.NextFloat(3f, 8f), i % 2 == 0 ? Color.White : Bright, Main.rand.NextFloat(0.012f, 0.018f))
                    .Configure(false, Main.rand.Next(9, 14), new Vector2(0.3f, 1.4f));
            }
        }

        protected override void DrawBody(Color lightColor, float opacity) {
            opacity *= Fade;
            if (opacity <= 0f) {
                return;
            }
            AmmoTracer.DrawHead(Projectile.Center, Projectile.rotation, Body, 22f, 9f, opacity);
            //十字星芒:光辉分形的星弹,黑底贴图只能加色画
            Texture2D star = ModContent.Request<Texture2D>(StarTexture).Value;
            Vector2 pos = Projectile.Center - Main.screenPosition;
            Vector2 origin = star.Size() / 2f;
            float pulse = 1f + 0.18f * MathF.Cos(Main.GlobalTimeWrappedHourly * 20f + Projectile.whoAmI);
            Color flare = (Bright with { A = 0 }) * (opacity * pulse);
            Main.spriteBatch.Draw(star, pos, null, flare, 0f, origin, new Vector2(0.16f, 0.44f) * pulse, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(star, pos, null, flare, MathHelper.PiOver2, origin, new Vector2(0.16f, 0.34f) * pulse, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(star, pos, null, (Core with { A = 0 }) * opacity, 0f, origin, 0.12f, SpriteEffects.None, 0f);
        }
    }
}
