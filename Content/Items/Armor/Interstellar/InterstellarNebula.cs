using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Armor.Interstellar
{
    /// <summary>射手套的宇宙猎手:远程暴击伤害,加成在 <see cref="InterstellarArmorPlayer"/> 的 ModifyHit 里</summary>
    public class CosmicHunter : ModBuff
    {
        public override void SetStaticDefaults() {
            Main.buffNoSave[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex) {
            player.GetModPlayer<InterstellarArmorPlayer>().CosmicHunter = true;
        }
    }

    /// <summary>
    /// 一团星云的样子:照远古鲨噬法杖毒雾的雾瓣画法(外圈 5 瓣、内圈 3 瓣加正中一瓣,真透明),染成星际紫,再加一点内光与零星星点
    /// 前 <see cref="InterstellarArmorPlayer.CloudArmDelay"/> 帧淡入,和能被接触的时刻对齐
    /// </summary>
    public class PRT_InterstellarNebula : BasePRT
    {
        [VaultLoaden("CalamityEntropy/Content/Items/Weapons/SandseaDragon/Sharkbite/AncientSharkbiteMist")]
        private static Asset<Texture2D> mistTex;
        [VaultLoaden("CalamityEntropy/Assets/Extra/Glow")]
        private static Asset<Texture2D> glowTex;

        #region 调参旋钮
        public const float GlowVisible = 0.44f;
        public const int FadeOutFrames = 40;
        public const float Drag = 0.94f;
        public const int SparkleChance = 22;            //每帧 1/N 冒一颗星点
        public const int GrowFrames = 30;               //雾瓣从聚拢散到满的帧数
        //雾瓣几何照 AncientSharkbiteMist,按它末期判定半径 46 像素归一后乘本团半径
        public const float MistRadius = 46f;
        public const int FrameCount = 3;
        public const int OuterLobes = 5;
        public const int InnerLobes = 3;
        public const float OuterDistStart = 8f;
        public const float OuterDistEnd = 31f;
        public const float InnerDistStart = 3f;
        public const float InnerDistEnd = 14f;
        public const float LobeScaleStart = 0.8f;
        public const float LobeScaleEnd = 1.45f;
        public const float CoreScaleStart = 0.95f;
        public const float CoreScaleEnd = 1.6f;
        public const float InnerAngleOffset = 0.9f;     //弧度
        public const float InnerOpacity = 0.55f;
        public const float OuterOpacity = 0.46f;
        public const float HaloOpacity = 0.18f;
        public const float HaloScale = 1.3f;
        public const float SelfLight = 0.6f;            //自发光占比,暗处仍看得见
        private static readonly float[] LobeDistVar = { 1f, 0.84f, 1.12f, 0.92f, 1.06f };
        private static readonly float[] LobeAngleVar = { 0f, 0.22f, -0.18f, 0.3f, -0.26f };
        //乘在淡紫雾瓣上,压成星际紫
        public static readonly Color Tint = new(178, 118, 255);
        public static readonly Color Rose = new(204, 86, 236);
        public static readonly Color Inner = new(226, 176, 255);
        #endregion

        private float radius;
        private float spinA;
        private float spinB;
        private float rotB;
        private int seed;

        public override string Texture => CEUtils.WhiteTexPath;

        public static void Spawn(Vector2 position, Vector2 velocity, int lifetime, float radius) {
            var p = PRTLoader.NewParticle<PRT_InterstellarNebula>(position, velocity, Color.White, 1f);
            p.Lifetime = lifetime;
            p.radius = radius;
            p.Rotation = Main.rand.NextFloat(MathHelper.TwoPi);
            p.rotB = Main.rand.NextFloat(MathHelper.TwoPi);
            p.spinA = Main.rand.NextFloat(0.006f, 0.012f) * (Main.rand.NextBool() ? 1f : -1f);
            p.spinB = -p.spinA * 1.6f;
            p.seed = Main.rand.Next(OuterLobes * FrameCount);
        }

        public override void SetProperty() {
            ShouldKillWhenOffScreen = false;
            if (Lifetime <= 0) {
                Lifetime = InterstellarArmorPlayer.CloudLife;
            }
        }

        private float Alpha {
            get {
                float fadeIn = Math.Clamp(Time / (float)InterstellarArmorPlayer.CloudArmDelay, 0f, 1f);
                float fadeOut = Math.Clamp((Lifetime - Time) / (float)FadeOutFrames, 0f, 1f);
                return fadeIn * fadeOut;
            }
        }

        public override void AI() {
            Velocity *= Drag;
            Rotation += spinA;
            rotB += spinB;
            if (Main.rand.NextBool(SparkleChance) && Alpha > 0.5f) {
                Vector2 at = Position + Main.rand.NextVector2Circular(radius * 0.7f, radius * 0.7f);
                PRTLoader.NewParticle<PRT_SparkleCal>(at, Vector2.Zero, Color.White, Main.rand.NextFloat(0.14f, 0.24f))
                    .Configure(Rose, Main.rand.Next(16, 26), 0.03f, 1.4f);
            }
        }

        private static float Grow(float progress) => 1f - (1f - progress) * (1f - progress);

        public override bool PreDraw(SpriteBatch spriteBatch) {
            Texture2D mist = mistTex?.Value;
            Texture2D glow = glowTex?.Value;
            float a = Alpha;
            if (mist == null || glow == null || a <= 0f) {
                return false;
            }
            Vector2 pos = Position - Main.screenPosition;
            int frameHeight = mist.Height / FrameCount;
            Vector2 origin = new(mist.Width / 2f, frameHeight / 2f);
            float k = radius / MistRadius;
            float grow = Grow(Math.Clamp(Time / (float)GrowFrames, 0f, 1f));
            float outerDist = MathHelper.Lerp(OuterDistStart, OuterDistEnd, grow) * k;
            float innerDist = MathHelper.Lerp(InnerDistStart, InnerDistEnd, grow) * k;
            float lobeScale = MathHelper.Lerp(LobeScaleStart, LobeScaleEnd, grow) * k;
            Color light = Lighting.GetColor(Position.ToTileCoordinates());
            Color tint = Color.Lerp(light, Color.White, SelfLight).MultiplyRGB(Tint);
            //由外到里画,越靠里越实
            for (int pass = 0; pass < 2; pass++) {
                Color color = tint * ((pass == 0 ? HaloOpacity : OuterOpacity) * a);
                float passScale = pass == 0 ? HaloScale : 1f;
                for (int i = 0; i < OuterLobes; i++) {
                    int variant = (i + seed) % OuterLobes;
                    float angle = Rotation + i * MathHelper.TwoPi / OuterLobes + LobeAngleVar[variant];
                    float dist = outerDist * (1f + 0.07f * MathF.Sin(Time * 0.07f + i * 2.1f)) * LobeDistVar[variant];
                    float scale = lobeScale * (1f + 0.05f * MathF.Sin(Time * 0.05f + i * 1.3f));
                    DrawLobe(spriteBatch, mist, pos + angle.ToRotationVector2() * dist, (i + seed) % FrameCount, frameHeight, origin, color, scale * passScale);
                }
            }
            Color innerColor = tint * (InnerOpacity * a);
            for (int i = 0; i < InnerLobes; i++) {
                float angle = rotB + InnerAngleOffset + i * MathHelper.TwoPi / InnerLobes;
                DrawLobe(spriteBatch, mist, pos + angle.ToRotationVector2() * innerDist, (i + seed + 1) % FrameCount, frameHeight, origin, innerColor, lobeScale);
            }
            DrawLobe(spriteBatch, mist, pos, seed % FrameCount, frameHeight, origin, innerColor, MathHelper.Lerp(CoreScaleStart, CoreScaleEnd, grow) * k);
            //内光以 A = 0 叠加
            float g = radius * 1.1f / (glow.Width * GlowVisible);
            spriteBatch.Draw(glow, pos, null, (Inner with { A = 0 }) * (0.28f * a), 0f, glow.Size() / 2f, g, SpriteEffects.None, 0f);
            return false;
        }

        private static void DrawLobe(SpriteBatch sb, Texture2D tex, Vector2 position, int frame, int frameHeight, Vector2 origin, Color color, float scale) {
            Rectangle source = new(0, frame * frameHeight, tex.Width, frameHeight);
            sb.Draw(tex, position, source, color, 0f, origin, scale, SpriteEffects.None, 0f);
        }
    }
}
