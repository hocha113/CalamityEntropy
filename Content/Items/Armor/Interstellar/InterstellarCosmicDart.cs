using CalamityEntropy.Content.Items.Ammo;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Graphics.Renderers;
using Terraria.ID;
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
        //命中斩光,原版泰拉刃的绿换成紫;A 是粒子自带的加色比例
        public const float SlashLife = 30f;             //帧
        public static readonly Vector2 SlashScale = new(3f, 0.5f);
        public static readonly Color SlashOuter = new(0.62f, 0.3f, 1f, 0.5f);
        public static readonly Color SlashSweep = new(0.78f, 0.46f, 1f, 0.5f);
        public static readonly Color SlashCore = new(0.7f, 0.36f, 1f, 1f);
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

        //命中斩光照原版泰拉刃 Spawn_TerraBlade:外层十字、两道横扫、内层十字加成对的光尘,换成星际紫
        protected override void ImpactFX(Vector2 at, Vector2 forward, bool onTile) {
            SoundEngine.PlaySound(HitSound, at);
            float axis = forward.ToRotation() + MathHelper.PiOver2;
            for (int i = 0; i < 4; i++) {
                Vector2 arm = (MathHelper.PiOver2 * i + axis).ToRotationVector2() * 4f;
                bool major = i % 2 == 1;
                AddSlash(at, arm.ToRotation(), SlashScale * 1.1f * (major ? 1.5f : 1f), -arm * 0.2f * (major ? 2f : 1f), SlashOuter, 0.35f);
            }
            for (int s = -1; s <= 1; s += 2) {
                Vector2 arm = (MathHelper.PiOver2 * s + axis).ToRotationVector2() * 2f;
                AddSlash(at, arm.ToRotation(), SlashScale * 1.1f, arm.RotatedBy(MathHelper.PiOver2) * 0.5f, SlashSweep, 0.35f);
            }
            for (int i = 0; i < 4; i++) {
                Vector2 arm = (MathHelper.PiOver2 * i + axis).ToRotationVector2() * 4f;
                bool major = i % 2 == 1;
                AddSlash(at, arm.ToRotation(), SlashScale * 0.7f * (major ? 1.5f : 1f), arm * 0.2f * (major ? 2f : 1f), SlashCore, 0f);
                Dust small = Dust.NewDustPerfect(at, DustID.PurpleTorch, arm.RotatedBy(Main.rand.NextFloatDirection() * MathHelper.TwoPi * 0.025f) * Main.rand.NextFloat());
                small.noGravity = true;
                small.scale = 0.8f;
                Dust large = Dust.NewDustPerfect(at, DustID.PurpleTorch, -arm.RotatedBy(Main.rand.NextFloatDirection() * MathHelper.TwoPi * 0.025f) * Main.rand.NextFloat());
                large.noGravity = true;
                large.scale = 1.4f;
            }
        }

        private static void AddSlash(Vector2 at, float rotation, Vector2 scale, Vector2 velocity, Color tint, float additive) {
            PrettySparkleParticle sparkle = new PrettySparkleParticle();
            sparkle.ColorTint = tint;
            sparkle.LocalPosition = at;
            sparkle.Rotation = rotation;
            sparkle.Scale = scale;
            sparkle.FadeInNormalizedTime = 5E-06f;
            sparkle.FadeOutNormalizedTime = 0.95f;
            sparkle.TimeToLive = SlashLife;
            sparkle.FadeOutEnd = SlashLife;
            sparkle.FadeInEnd = SlashLife / 2f;
            sparkle.FadeOutStart = SlashLife / 2f;
            sparkle.AdditiveAmount = additive;
            sparkle.Velocity = velocity;
            sparkle.DrawVerticalAxis = false;
            Main.ParticleSystem_World_OverPlayers.Add(sparkle);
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
