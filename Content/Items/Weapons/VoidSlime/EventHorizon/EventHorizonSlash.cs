using CalamityEntropy.Content.Items.Weapons.Aftermath;
using Terraria;
using Terraria.GameContent.Drawing;
using Terraria.Graphics.Renderers;
using Terraria.ID;

namespace CalamityEntropy.Content.Items.Weapons.VoidSlime.EventHorizon
{
    /// <summary>破碎星河的挥剑刀光:紫色永夜刃972弧体(日上三竿同款规格)配紫色换色泰拉刃命中斩光</summary>
    public class EventHorizonSlash : AftermathVanillaSlash
    {
        private const float TerraLife = 30f; //帧
        private const uint FxDedupeFrames = 4; //同帧剑身与刀光去重
        private static readonly Vector2 TerraScale = new(3f, 0.5f);
        private static readonly Color TerraOuter = new(0.62f, 0.3f, 1f, 0.5f);
        private static readonly Color TerraSweep = new(0.78f, 0.46f, 1f, 0.5f);
        private static readonly Color TerraCore = new(0.7f, 0.36f, 1f, 1f);
        private static readonly uint[] lastFxFrame = new uint[Main.maxNPCs + 1];

        protected override int VanillaType => ProjectileID.NightsEdge;
        protected override float SizeMult => 1.8f;
        protected override float ScaleGrowth => 0.2f;
        protected override Color BodyColor => new(90, 32, 155);
        protected override Color MistColor => new(185, 105, 255);
        protected override Color EdgeColor => new(226, 168, 255);
        protected override Color ShineColor => new(245, 225, 255, 0);
        protected override Color SparkleTint => new(195, 115, 255);
        protected override Color SparkColor => new(230, 175, 255);
        protected override int DustType => DustID.PurpleTorch;

        protected override void HitFx(NPC target) {
            if (Main.dedServ) {
                return;
            }
            Vector2 sweep = (Projectile.rotation + Dir * MathHelper.PiOver2).ToRotationVector2();
            SpawnPurpleTerraHit(target, sweep);
        }

        /// <summary>紫色换色原版泰拉刃 Spawn_TerraBlade 三层十字斩光</summary>
        internal static void SpawnPurpleTerraHit(NPC target, Vector2 forward) {
            if (Main.dedServ || target == null || target.whoAmI < 0 || target.whoAmI >= lastFxFrame.Length) {
                return;
            }
            if (Main.GameUpdateCount - lastFxFrame[target.whoAmI] < FxDedupeFrames) {
                return;
            }
            lastFxFrame[target.whoAmI] = Main.GameUpdateCount;

            Vector2 at = target.Center;
            float axis = forward.ToRotation() + MathHelper.PiOver2;
            for (int i = 0; i < 4; i++) {
                Vector2 arm = (MathHelper.PiOver2 * i + axis).ToRotationVector2() * 4f;
                bool major = i % 2 == 1;
                AddSparkle(at, arm.ToRotation(), TerraScale * 1.1f * (major ? 1.5f : 1f), -arm * 0.2f * (major ? 2f : 1f), TerraOuter, 0.35f);
            }
            for (int s = -1; s <= 1; s += 2) {
                Vector2 arm = (MathHelper.PiOver2 * s + axis).ToRotationVector2() * 2f;
                AddSparkle(at, arm.ToRotation(), TerraScale * 1.1f, arm.RotatedBy(MathHelper.PiOver2) * 0.5f, TerraSweep, 0.35f);
            }
            for (int i = 0; i < 4; i++) {
                Vector2 arm = (MathHelper.PiOver2 * i + axis).ToRotationVector2() * 4f;
                bool major = i % 2 == 1;
                AddSparkle(at, arm.ToRotation(), TerraScale * 0.7f * (major ? 1.5f : 1f), arm * 0.2f * (major ? 2f : 1f), TerraCore, 0f);
                Dust small = Dust.NewDustPerfect(at, DustID.PurpleTorch, arm.RotatedBy(Main.rand.NextFloatDirection() * MathHelper.TwoPi * 0.025f) * Main.rand.NextFloat());
                small.noGravity = true;
                small.scale = 0.8f;
                Dust large = Dust.NewDustPerfect(at, DustID.PurpleTorch, -arm.RotatedBy(Main.rand.NextFloatDirection() * MathHelper.TwoPi * 0.025f) * Main.rand.NextFloat());
                large.noGravity = true;
                large.scale = 1.4f;
            }
        }

        private static void AddSparkle(Vector2 at, float rotation, Vector2 scale, Vector2 velocity, Color tint, float additive) {
            PrettySparkleParticle sparkle = new();
            sparkle.ColorTint = tint;
            sparkle.LocalPosition = at;
            sparkle.Rotation = rotation;
            sparkle.Scale = scale;
            sparkle.FadeInNormalizedTime = 5E-06f;
            sparkle.FadeOutNormalizedTime = 0.95f;
            sparkle.TimeToLive = TerraLife;
            sparkle.FadeOutEnd = TerraLife;
            sparkle.FadeInEnd = TerraLife / 2f;
            sparkle.FadeOutStart = TerraLife / 2f;
            sparkle.AdditiveAmount = additive;
            sparkle.Velocity = velocity;
            sparkle.DrawVerticalAxis = false;
            Main.ParticleSystem_World_OverPlayers.Add(sparkle);
        }
    }
}
