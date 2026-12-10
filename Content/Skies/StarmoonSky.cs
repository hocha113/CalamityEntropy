using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage;
using CalamityEntropy.Content.NPCs.SunMoonGods.Sage.Core;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace CalamityEntropy.Content.Skies
{
    public class StarmoonSkyScene : ModSceneEffect
    {
        public override SceneEffectPriority Priority => SceneEffectPriority.BossMedium;

        public override bool IsSceneEffectActive(Player player) => NPC.AnyNPCs(ModContent.NPCType<StarmoonSage>()) || GodSkyDrive.Moon.Active;

        public override void SpecialVisuals(Player player, bool isActive) {
            player.ManageSpecialBiomeVisuals(StarmoonSky.Key, isActive);
        }
    }

    /// <summary>
    /// 星月贤者的天幕:深海军蓝渐变底、缓慢漂移的星云、闪烁的星点,上方一轮月全食
    /// 月亮由 SageEclipse 着色器画:暗铜红月面带临边昏暗与月海,一侧边缘透出橙光,盘外一圈长短不一的细日冕丝
    /// 跨 0 切片,画在调用方背景矩阵空间;可见强度 = opacity × GodSkyDrive.Moon.Intensity
    /// 三阶段在天幕最上层铺一层朦胧白雾:整屏淡白底加几团慢漂的大雾团,星空随之渐隐;只在背景里,不挡角色与弹幕
    /// </summary>
    public class StarmoonSky : CESkyBase
    {
        public const string Key = "CalamityEntropy:StarmoonSky";

        private const int GradientBands = 40;
        private const int StarCount = 90;
        private const float TileTintAmount = 0.25f;
        /// <summary>月半径按屏高折算</summary>
        private const float MoonRadius = 0.085f;
        /// <summary>垫在月亮后面的暗红大气晕</summary>
        private static readonly Color EclipseGlow = new(120, 32, 20);
        /// <summary>三阶段白雾:底色、底层不透明度、雾团数与雾团直径(按屏宽折算)</summary>
        private static readonly Color MistColor = new(206, 214, 232);
        private const float MistVeil = 0.42f;
        private const int MistPuffs = 9;
        private const float MistPuffSize = 0.9f;

        private struct Star
        {
            public Vector2 Pos;
            public float Size;
            public float Seed;
            public bool Cross;
        }

        private Star[] stars;
        private int counter;
        private Asset<Effect> eclipse;
        private Asset<Texture2D> noise;

        private static GodSkyDrive Drive => GodSkyDrive.Moon;
        private float Visible => opacity * Drive.Intensity;

        protected override float FadeInStep => SageDirector.SkyFadePerTick;

        protected override bool KeepActive() => NPC.AnyNPCs(ModContent.NPCType<StarmoonSage>()) || Drive.Active;

        public override Color OnTileColor(Color inColor) => Color.Lerp(inColor, SageVfx.SkyTileTint, TileTintAmount * Visible);

        public override float GetCloudAlpha() => 1f - Visible;

        protected override void UpdatePayload(GameTime gameTime) {
            counter++;
        }

        /// <summary>星点布局用固定种子,每次进场都是同一片星空</summary>
        private void EnsureStars() {
            if (stars != null) {
                return;
            }
            UnifiedRandom random = new UnifiedRandom(20261110);
            stars = new Star[StarCount];
            for (int i = 0; i < stars.Length; i++) {
                stars[i] = new Star {
                    Pos = new Vector2(random.NextFloat(), MathF.Pow(random.NextFloat(), 1.4f)),
                    Size = random.NextFloat(0.4f, 1.2f),
                    Seed = random.NextFloat(MathHelper.TwoPi),
                    Cross = random.NextBool(5),
                };
            }
        }

        protected override void DrawFront(SpriteBatch sb) {
            float vis = Visible;
            if (vis <= 0.004f) {
                return;
            }
            EnsureStars();
            float w = Main.screenWidth;
            float h = Main.screenHeight;
            float late = MathHelper.Clamp(Drive.Phase - 1f, 0f, 1f);
            float flash = Drive.Flash;
            float time = counter / 60f;
            float fog = MathHelper.Clamp(Drive.Phase - 2f, 0f, 1f);
            Vector2 camera = CESkyDrawing.RealScreenPosition - Drive.OriginWorldPos;

            CESkyDrawing.BeginCallerSpace(sb, BlendState.AlphaBlend, SamplerState.LinearClamp);
            Color horizon = Color.Lerp(SageVfx.SkyHorizon, SageVfx.SkyHorizonLate, late);
            int bandHeight = (int)MathF.Ceiling(h / GradientBands);
            for (int i = 0; i < GradientBands; i++) {
                float t = i / (float)(GradientBands - 1);
                Color band = Color.Lerp(SageVfx.SkyTop, horizon, t * t);
                sb.Draw(CEUtils.pixelTex, new Rectangle(0, i * bandHeight, (int)w + 1, bandHeight), band * vis);
            }

            CESkyDrawing.BeginCallerSpace(sb, BlendState.Additive, SamplerState.LinearWrap);
            DrawNebula(sb, w, h, vis * (1f - 0.6f * fog), late, time, camera);
            DrawStars(sb, w, h, vis * (1f - fog), time, camera);

            //月亮位置只给一点视差
            Vector2 drift = camera * -0.012f;
            drift.X = MathHelper.Clamp(drift.X, -w * 0.12f, w * 0.12f);
            drift.Y = MathHelper.Clamp(drift.Y, -h * 0.05f, h * 0.05f);
            Vector2 moon = new Vector2(w * 0.5f, h * 0.18f) + drift;
            float radius = h * MoonRadius * (1f + 0.04f * flash);
            Blit(sb, GodDraw.Glow, moon, GodDraw.Add(EclipseGlow, (0.18f + 0.08f * late + 0.25f * flash) * vis), 0f, new Vector2(radius * 7f));
            DrawEclipse(sb, moon, radius, vis, late, flash, time);

            if (fog > 0.004f) {
                DrawMist(sb, w, h, vis * fog, time, camera);
            }
            if (flash > 0.01f) {
                CESkyDrawing.BeginCallerSpace(sb, BlendState.Additive, SamplerState.LinearClamp);
                sb.Draw(CEUtils.pixelTex, CESkyDrawing.CallerFullscreen, GodDraw.Add(SageVfx.StarBlue, 0.1f * flash * vis));
            }
            CESkyDrawing.RestoreCallerBatch(sb);
        }

        /// <summary>
        /// 三阶段白雾:直通道批次里先铺整屏淡白,再叠几团随时间慢漂、随相机微微视差的大雾团;雾团位置用固定的黄金角相位,每次进场一样
        /// </summary>
        private static void DrawMist(SpriteBatch sb, float w, float h, float amount, float time, Vector2 camera) {
            CESkyDrawing.BeginCallerSpace(sb, BlendState.NonPremultiplied, SamplerState.LinearClamp);
            sb.Draw(CEUtils.pixelTex, CESkyDrawing.CallerFullscreen, GodDraw.Straight(MistColor, MistVeil * amount));
            Texture2D puff = GodDraw.Glow;
            Vector2 shift = camera * 0.01f;
            for (int i = 0; i < MistPuffs; i++) {
                float seed = i * 2.39996f;
                float x = ((0.5f + 0.5f * MathF.Sin(seed) + time * 0.006f * (1f + i % 3)) % 1.2f - 0.1f) * w - shift.X;
                float y = (0.2f + 0.6f * (0.5f + 0.5f * MathF.Cos(seed * 1.7f)) + 0.03f * MathF.Sin(time * 0.2f + seed)) * h - shift.Y * 0.5f;
                float breathe = 0.8f + 0.2f * MathF.Sin(time * 0.35f + seed);
                Blit(sb, puff, new Vector2(x, y), GodDraw.Straight(Color.White, 0.22f * amount * breathe), 0f, new Vector2(w * MistPuffSize * breathe, h * MistPuffSize * 0.55f));
            }
        }

        /// <summary>
        /// 月全食一笔画完:方块边长是 5 个月半径,噪声绑 s1,画完把槽位还回去再重开调用方批次
        /// 调用方空间被 Zoom 预除过,月半径的真实像素要乘回背景矩阵的缩放,抗锯齿宽度按它算
        /// </summary>
        private void DrawEclipse(SpriteBatch sb, Vector2 moon, float radius, float vis, float late, float flash, float time) {
            eclipse ??= ModContent.Request<Effect>("CalamityEntropy/Assets/Effects/SageEclipse", AssetRequestMode.ImmediateLoad);
            noise ??= ModContent.Request<Texture2D>("CalamityEntropy/Content/NPCs/SunMoonGods/Sage/Fx/SageFogNoise", AssetRequestMode.ImmediateLoad);
            Effect fx = eclipse.Value;
            if (fx == null || !noise.IsLoaded) {
                return;
            }
            float pixels = radius * Main.BackgroundViewMatrix.Zoom.Y;
            float spin = time * 0.012f;
            fx.Parameters["uSpin"]?.SetValue(new Vector4(MathF.Cos(spin), MathF.Sin(spin), Frac(time * 0.0035f), Frac(time * 0.0021f)));
            fx.Parameters["uLook"]?.SetValue(new Vector4(Math.Max(1f, pixels / 1.5f), 0.85f + 0.35f * late, flash, 1f + 0.2f * flash));

            GraphicsDevice gd = Main.instance.GraphicsDevice;
            sb.End();
            gd.Textures[1] = noise.Value;
            gd.SamplerStates[1] = SamplerState.LinearWrap;
            sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, Main.Rasterizer, fx, CESkyDrawing.BackgroundMatrix());
            fx.CurrentTechnique.Passes[0].Apply();
            sb.Draw(CEUtils.pixelTex, moon, null, Color.White * vis, 0f, new Vector2(0.5f), radius * 5f, SpriteEffects.None, 0f);
            sb.End();
            gd.Textures[1] = null;
            CESkyDrawing.OpenCallerBatch(sb);
        }

        private static float Frac(float v) => v - MathF.Floor(v);

        /// <summary>星云铺满屏并按相机做慢视差,采样器是 Wrap,源矩形越界自动续接</summary>
        private static void DrawNebula(SpriteBatch sb, float w, float h, float vis, float late, float time, Vector2 camera) {
            Texture2D nebula = CEUtils.getExtraTex("planetarium_blue_base");
            float scale = Math.Max(w / nebula.Width, h / nebula.Height) * 1.15f;
            Vector2 scroll = camera * 0.02f + new Vector2(time * 3f, 0f);
            Rectangle source = new Rectangle((int)(scroll.X / scale), (int)(scroll.Y / scale), (int)(w / scale) + 2, (int)(h / scale) + 2);
            sb.Draw(nebula, Vector2.Zero, source, GodDraw.Add(Color.White, (0.3f + 0.15f * late) * vis), 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        }

        private void DrawStars(SpriteBatch sb, float w, float h, float vis, float time, Vector2 camera) {
            if (vis <= 0.004f) {
                return;
            }
            Texture2D dot = GodDraw.SoftLight;
            Texture2D cross = GodDraw.Star;
            //整片星点按相机慢漂,越界绕回另一侧
            Vector2 shift = camera * 0.008f;
            for (int i = 0; i < stars.Length; i++) {
                Star s = stars[i];
                float x = ((s.Pos.X * w - shift.X) % w + w) % w;
                float y = s.Pos.Y * h * 0.9f - MathHelper.Clamp(shift.Y, -h * 0.05f, h * 0.05f);
                float twinkle = 0.6f + 0.4f * MathF.Sin(time * (1.2f + s.Size) + s.Seed);
                Color color = Color.Lerp(SageVfx.StarBlue, SageVfx.StarWhite, s.Size - 0.2f);
                if (s.Cross) {
                    Blit(sb, cross, new Vector2(x, y), GodDraw.Add(color, 0.9f * twinkle * vis), 0f, new Vector2(h * 0.05f * s.Size));
                }
                Blit(sb, dot, new Vector2(x, y), GodDraw.Add(color, 0.8f * twinkle * vis), 0f, new Vector2(h * 0.009f * s.Size));
            }
        }

        /// <summary>按目标像素尺寸居中画一张贴图,尺寸都按屏高折算</summary>
        private static void Blit(SpriteBatch sb, Texture2D tex, Vector2 pos, Color color, float rotation, Vector2 size) {
            sb.Draw(tex, pos, null, color, rotation, tex.Size() / 2f, size / tex.Size(), SpriteEffects.None, 0f);
        }
    }
}
