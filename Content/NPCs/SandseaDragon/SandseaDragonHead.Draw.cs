using CalamityEntropy.Assets.Register;
using CalamityEntropy.Content.NPCs.SandseaDragon.Core;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Core.Graphics;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.SandseaDragon
{
    /// <summary>
    /// 表现层,纯本地:整条身体由头部按尾到头的顺序集中绘制,走物块之后的那一层,埋进沙里的部分被物块挡住
    /// 轮廓垫在身体下面,眼光与眩晕金星画在身体上面;抖动只是绘制偏移,判定盒不动
    /// </summary>
    public partial class SandseaDragonHead
    {
        private const string TexRoot = "CalamityEntropy/Content/NPCs/SandseaDragon/";
        private static readonly string[] PieceNames =
        {
            "SandseaDragonSkull", "SandseaDragonBody1", "SandseaDragonBody2", "SandseaDragonBody3", "SandseaDragonTail",
        };
        private static Asset<Texture2D>[] pieceTex;
        private static Asset<Texture2D>[] glowTex;
        private static Asset<Texture2D> jawTex;

        /// <summary>金星的颜色、个数由 Director 定;绕转椭圆的半轴与离头顶的高度</summary>
        private static readonly Color StunGold = new Color(255, 226, 96);
        private static readonly Vector2 StunOrbit = new Vector2(48f, 14f);
        private const float StunHeight = 64f;
        /// <summary>每颗金星身后的尾迹点数与角距</summary>
        private const int StunTrail = 3;
        private const float StunTrailStep = 0.2f;
        /// <summary>轮廓外环与内环的不透明度</summary>
        private const float OutlineOuterAlpha = 0.4f;
        private const float OutlineInnerAlpha = 0.85f;

        private bool tailWasBuried;
        private bool wasBuried;
        private bool buriedKnown;
        /// <summary>大喷溅的冷却帧,纯本地</summary>
        private int breachCooldown;

        private static void EnsureTextures() {
            if (pieceTex != null) {
                return;
            }
            Asset<Texture2D>[] pieces = new Asset<Texture2D>[PieceNames.Length];
            Asset<Texture2D>[] glows = new Asset<Texture2D>[PieceNames.Length];
            for (int i = 0; i < PieceNames.Length; i++) {
                pieces[i] = ModContent.Request<Texture2D>(TexRoot + PieceNames[i], AssetRequestMode.ImmediateLoad);
                glows[i] = ModContent.Request<Texture2D>(TexRoot + PieceNames[i] + "_Glow", AssetRequestMode.ImmediateLoad);
            }
            jawTex = ModContent.Request<Texture2D>(TexRoot + "SandseaDragonJaw", AssetRequestMode.ImmediateLoad);
            glowTex = glows;
            pieceTex = pieces;
        }

        public override void Unload() {
            pieceTex = null;
            glowTex = null;
            jawTex = null;
        }

        #region 本地特效
        private void UpdateLocalEffects() {
            if (!spineReady) {
                return;
            }
            if (Glow > 0.05f) {
                Lighting.AddLight(NPC.Center, SandseaVfx.FinGlow.ToVector3() * (0.7f * Glow * Alpha));
            }

            //头与尾尖穿过沙面时各溅一次
            bool buried = SandseaTerrain.Buried(NPC.Center);
            bool tailBuried = SandseaTerrain.Buried(Joints[SandseaDirector.SegmentCount]);
            if (breachCooldown > 0) {
                breachCooldown--;
            }
            if (buriedKnown && Alpha > 0.3f) {
                //贴着沙面游时头会在沙面上下反复穿,冷却内只放小沙花,不连环炸沙
                if (buried != wasBuried) {
                    if (breachCooldown <= 0) {
                        SandseaVfx.SandBurst(NPC.Center, 2.2f, NPC.velocity * 0.25f);
                        SandseaVfx.BreachSound(NPC.Center);
                        SandseaVfx.Shake(NPC.Center, 3f, 1600f);
                        breachCooldown = SandseaDirector.BreachCooldown;
                    }
                    else {
                        SandseaVfx.SandBurst(NPC.Center, 0.5f, NPC.velocity * 0.2f);
                    }
                }
                if (tailBuried != tailWasBuried) {
                    SandseaVfx.SandBurst(Joints[SandseaDirector.SegmentCount], 1.2f, NPC.velocity * 0.15f);
                }
            }
            wasBuried = buried;
            tailWasBuried = tailBuried;
            buriedKnown = true;

            //浅游时背鳍划开沙面
            if (buried && NPC.velocity.LengthSquared() > 9f) {
                float surface = SandseaTerrain.Surface(NPC.Center.X, NPC.Center.Y);
                if (NPC.Center.Y - surface < 170f) {
                    float dirX = Math.Sign(NPC.velocity.X);
                    SandseaVfx.Wake(new Vector2(NPC.Center.X, surface), dirX);
                    SandseaVfx.Wake(new Vector2(Joints[2].X, surface), dirX);
                }
            }

            if (Context.OmenStrength > 0.01f) {
                if (Main.rand.NextFloat() < 0.25f + 0.6f * Context.OmenStrength) {
                    SandseaVfx.SandBurst(Context.OmenPos, 0.35f + 0.8f * Context.OmenStrength);
                }
                if (Main.GameUpdateCount % 9 == 0) {
                    SandseaVfx.Shake(Context.OmenPos, 1.5f * Context.OmenStrength, 1400f);
                }
            }

            if (Context.WhiteBurst > 0.01f) {
                for (int k = 0; k <= SandseaDirector.SegmentCount; k++) {
                    //埋在沙里的关节不喷,粒子画在物块之上,会凭空从地里冒出来
                    if (!SandseaTerrain.Buried(Joints[k])) {
                        SandseaVfx.WhiteSpray(Joints[k], 1 + (int)(3f * Context.WhiteBurst));
                    }
                }
            }

            if (Glow > 0.4f && Alpha > 0.3f && Main.rand.NextBool(5)) {
                int seg = Main.rand.Next(SandseaDirector.SegmentCount);
                //火花画在物块之上,埋着的节不冒
                if (!SandseaTerrain.Buried(Joints[seg])) {
                    SandseaVfx.FinSparks(Joints[seg] + Main.rand.NextVector2Circular(40f, 40f), 1, 2f);
                }
            }
        }
        #endregion

        #region 本体绘制
        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
            if (NPC.IsABestiaryIconDummy) {
                return true;
            }
            if (!spineReady || Context == null) {
                return false;
            }
            EnsureTextures();
            Vector2 shake = Context.ShakeStrength > 0f ? Main.rand.NextVector2Circular(1f, 1f) * (7f * Context.ShakeStrength) : Vector2.Zero;
            int visible = SandseaDirector.SegmentCount - Context.SegmentsGone;
            if (Outline > 0.01f && visible > 0) {
                DrawOutline(spriteBatch, screenPos, shake, visible);
            }
            for (int seg = visible - 1; seg >= 0; seg--) {
                DrawSegment(spriteBatch, screenPos, seg, shake);
            }
            if (visible > 0) {
                DrawHeadLights(shake);
                if (StunShown > 0.02f) {
                    DrawStunStars(shake);
                }
            }
            return false;
        }

        /// <summary>
        /// 这一节露在物块外的程度:两个关节各占一半
        /// 没照亮的地下物块原版是不画的,埋着的节若还补亮或发光,身体会隔着沙子透出来
        /// </summary>
        private float SegmentExposed(int seg)
            => (SandseaTerrain.Buried(Joints[seg]) ? 0f : 0.5f) + (SandseaTerrain.Buried(Joints[seg + 1]) ? 0f : 0.5f);

        private Color SegmentLight(int seg, float exposed) {
            Vector2 mid = (Joints[seg] + Joints[seg + 1]) * 0.5f;
            Color light = Lighting.GetColor((int)(mid.X / 16f), (int)(mid.Y / 16f));
            //夜里跃到空中也要看得清轮廓,埋着的部分不补亮
            return Color.Lerp(light, Color.White, 0.18f * exposed) * Alpha;
        }

        /// <summary>一节贴图的落点、旋转、原点与翻转,本体与轮廓共用</summary>
        private void SegmentPose(int seg, Vector2 shake, Vector2 screenPos, out Vector2 pos, out float rotation, out Vector2 origin, out SpriteEffects effects) {
            Texture2D tex = pieceTex[seg].Value;
            rotation = SegmentDrawRotation(seg, out bool flip);
            Vector2 front = SandseaDirector.JointFront[seg];
            origin = flip ? new Vector2(tex.Width - front.X, front.Y) : front;
            effects = flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            pos = (seg == 0 ? HeadAnchor : Joints[seg]) + shake - screenPos;
        }

        /// <summary>下颌的落点,闭合时与原图逐像素一致</summary>
        private void JawPose(Vector2 shake, Vector2 screenPos, float rotation, SpriteEffects effects, out Vector2 pos, out float jawRotation, out Vector2 origin) {
            Texture2D jaw = jawTex.Value;
            Vector2 hinge = SandseaDirector.JawHinge;
            bool flip = effects == SpriteEffects.FlipHorizontally;
            origin = flip ? new Vector2(jaw.Width - hinge.X, hinge.Y) : hinge;
            jawRotation = rotation + JawOpen * SandseaDirector.JawMaxOpen * (flip ? 1f : -1f);
            pos = SegmentPoint(0, hinge) + shake - screenPos;
        }

        private void DrawSegment(SpriteBatch spriteBatch, Vector2 screenPos, int seg, Vector2 shake) {
            Texture2D tex = pieceTex[seg].Value;
            SegmentPose(seg, shake, screenPos, out Vector2 pos, out float rotation, out Vector2 origin, out SpriteEffects effects);
            float exposed = SegmentExposed(seg);
            Color color = SegmentLight(seg, exposed);

            if (seg == 0) {
                //下颌压在头骨下面,绕转轴张合
                JawPose(shake, screenPos, rotation, effects, out Vector2 jawPos, out float jawRotation, out Vector2 jawOrigin);
                spriteBatch.Draw(jawTex.Value, jawPos, null, color, jawRotation, jawOrigin, NPC.scale, effects, 0f);
            }

            spriteBatch.Draw(tex, pos, null, color, rotation, origin, NPC.scale, effects, 0f);

            if (Glow > 0.01f && exposed > 0f) {
                float pulse = 0.85f + 0.15f * MathF.Sin(Main.GlobalTimeWrappedHourly * 4f + seg * 0.9f);
                Color glow = SandseaVfx.FinGlow * (Glow * pulse * Alpha * exposed);
                glow.A = 0;
                spriteBatch.Draw(glowTex[seg].Value, pos, null, glow, rotation, origin, NPC.scale, effects, 0f);
            }

            //锁血喷白:整条身体跟着泛白,闪烁由强度乘一个快速正弦
            if (Context.WhiteBurst > 0.01f && exposed > 0f) {
                float flicker = 0.7f + 0.3f * MathF.Sin(Main.GlobalTimeWrappedHourly * 26f + seg);
                Color flash = Color.White * (0.5f * Context.WhiteBurst * flicker * Alpha * exposed);
                flash.A = 0;
                spriteBatch.Draw(tex, pos, null, flash, rotation, origin, NPC.scale, effects, 0f);
            }
        }

        /// <summary>
        /// 整条龙的柔和外描边:VDRimHalo 把每节贴图涂成描边色的实心剪影,在屏幕空间绕圈错开叠画,本体压在上面只留外圈
        /// 外环 OutlineTaps 抽、半径 OutlineRadius 淡,内环 OutlineInnerTaps 抽、半径 OutlineInnerRadius 实;着色器缺失就不画
        /// </summary>
        private void DrawOutline(SpriteBatch spriteBatch, Vector2 screenPos, Vector2 shake, int visible) {
            Effect halo = CEEffectAssets.VDRimHalo?.Value;
            if (halo == null) {
                return;
            }
            float strength = MathHelper.Clamp(Outline, 0f, 1f) * Alpha;
            float pulse = 0.9f + 0.1f * MathF.Sin(Main.GlobalTimeWrappedHourly * 5f);
            spriteBatch.EnterShaderRegion(BlendState.AlphaBlend, halo);
            GraphicsDevice gd = Main.instance.GraphicsDevice;
            gd.Textures[1] = CEExtraAssets.TurbulentNoise ?? CEUtils.getExtraTex("TurbulentNoise");
            gd.SamplerStates[1] = SamplerState.LinearWrap;
            for (int ring = 0; ring < 2; ring++) {
                bool outer = ring == 0;
                int taps = outer ? SandseaDirector.OutlineTaps : SandseaDirector.OutlineInnerTaps;
                float radius = outer ? SandseaDirector.OutlineRadius : SandseaDirector.OutlineInnerRadius;
                float opacity = (outer ? OutlineOuterAlpha : OutlineInnerAlpha) * strength * pulse;
                for (int seg = visible - 1; seg >= 0; seg--) {
                    if (SegmentExposed(seg) <= 0f) {
                        continue;
                    }
                    Texture2D tex = pieceTex[seg].Value;
                    SegmentPose(seg, shake, screenPos, out Vector2 pos, out float rotation, out Vector2 origin, out SpriteEffects effects);
                    ApplySilhouette(halo, tex, OutlineColor, opacity);
                    for (int i = 0; i < taps; i++) {
                        Vector2 off = (MathHelper.TwoPi * (i + (outer ? 0.5f : 0f)) / taps).ToRotationVector2() * radius;
                        spriteBatch.Draw(tex, pos + off, null, Color.White, rotation, origin, NPC.scale, effects, 0f);
                    }
                    if (seg == 0) {
                        JawPose(shake, screenPos, rotation, effects, out Vector2 jawPos, out float jawRotation, out Vector2 jawOrigin);
                        ApplySilhouette(halo, jawTex.Value, OutlineColor, opacity);
                        for (int i = 0; i < taps; i++) {
                            Vector2 off = (MathHelper.TwoPi * (i + (outer ? 0.5f : 0f)) / taps).ToRotationVector2() * radius;
                            spriteBatch.Draw(jawTex.Value, jawPos + off, null, Color.White, jawRotation, jawOrigin, NPC.scale, effects, 0f);
                        }
                    }
                }
            }
            spriteBatch.ExitShaderRegion();
            gd.Textures[1] = null;
        }

        /// <summary>VDRimHalo 当纯色剪影用:关掉侵蚀、热色与闪光,只留颜色乘 alpha</summary>
        private static void ApplySilhouette(Effect halo, Texture2D tex, Color color, float opacity) {
            halo.Parameters["uTime"]?.SetValue(Main.GlobalTimeWrappedHourly);
            halo.Parameters["uOpacity"]?.SetValue(opacity);
            halo.Parameters["uColor"]?.SetValue(color.ToVector3());
            halo.Parameters["uHotColor"]?.SetValue(color.ToVector3());
            halo.Parameters["uHeat"]?.SetValue(0f);
            halo.Parameters["uFlash"]?.SetValue(0f);
            halo.Parameters["uErode"]?.SetValue(0f);
            halo.Parameters["uNoiseScroll"]?.SetValue(Vector2.Zero);
            halo.Parameters["uRadialScroll"]?.SetValue(0f);
            halo.Parameters["uRadialMix"]?.SetValue(0f);
            halo.Parameters["uFrameCenter"]?.SetValue(new Vector2(0.5f));
            halo.Parameters["uImageSize"]?.SetValue(tex.Size());
            halo.CurrentTechnique.Passes[0].Apply();
        }

        /// <summary>眼部闪光,是光,进加法批次;头埋在物块里时不画</summary>
        private void DrawHeadLights(Vector2 shake) {
            float eye = Math.Max(Context.EyeFlash, Glow * 0.35f) * Alpha;
            if (eye <= 0.02f || SandseaTerrain.Buried(Joints[0])) {
                return;
            }
            Color tint = Context.EyeTint;
            GodDraw.BeginAdditive();
            Vector2 eyePos = EyeWorld + shake;
            GodDraw.Centered(GodDraw.Glow, eyePos, GodDraw.Add(tint, 0.9f * eye), 0f, 0.16f + 0.5f * Context.EyeFlash);
            if (Context.EyeFlash > 0.05f) {
                GodDraw.Centered(GodDraw.ThinStar, eyePos, GodDraw.Add(Color.White, Context.EyeFlash), 0f, new Vector2(1.6f, 0.5f) * (0.3f + 0.7f * Context.EyeFlash));
                GodDraw.Centered(GodDraw.ThinStar, eyePos, GodDraw.Add(tint, Context.EyeFlash), MathHelper.PiOver2, new Vector2(1.1f, 0.4f) * (0.3f + 0.7f * Context.EyeFlash));
            }
            GodDraw.End();
        }

        /// <summary>
        /// 眼冒金星:几颗金星在头顶的斜椭圆上绕转,转到前面的大而亮、转到后面的小而暗,各拖一条短尾迹
        /// 星体用真 alpha 的白星贴图染金,亮沙地上也读得出;外加一层很淡的加法辉光
        /// </summary>
        private void DrawStunStars(Vector2 shake) {
            Texture2D star = GodDraw.StarSolid;
            Texture2D glow = GodDraw.Glow;
            Vector2 crown = Joints[0] + shake + new Vector2(0f, -StunHeight);
            float shown = StunShown * Alpha;
            for (int k = 0; k < SandseaDirector.StunStars; k++) {
                float angle = StunPhase + k * MathHelper.TwoPi / SandseaDirector.StunStars;
                for (int j = StunTrail; j >= 0; j--) {
                    float a = angle - j * StunTrailStep;
                    float depth = MathF.Sin(a) * 0.5f + 0.5f;
                    Vector2 pos = crown + new Vector2(MathF.Cos(a) * StunOrbit.X, MathF.Sin(a) * StunOrbit.Y);
                    float fade = (1f - j / (float)(StunTrail + 1)) * shown * (0.45f + 0.55f * depth);
                    //白星贴图 326 像素,前面的星约 36 像素、后面的约 21 像素
                    float scale = (0.065f + 0.045f * depth) * (j == 0 ? 1f : 0.75f);
                    Main.EntitySpriteDraw(star, pos - Main.screenPosition, null, StunGold * fade, a * 1.5f, star.Size() / 2f, scale, SpriteEffects.None, 0);
                    if (j == 0) {
                        Color halo = StunGold * (0.4f * fade);
                        halo.A = 0;
                        Main.EntitySpriteDraw(glow, pos - Main.screenPosition, null, halo, 0f, glow.Size() / 2f, 0.12f + 0.06f * depth, SpriteEffects.None, 0);
                    }
                }
            }
        }
        #endregion
    }
}
