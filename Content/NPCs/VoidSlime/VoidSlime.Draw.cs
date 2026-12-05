using CalamityEntropy.Assets.Register;
using CalamityEntropy.Common;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Skies;
using CalamityEntropy.Core.Graphics;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.VoidSlime
{
    /// <summary>
    /// 绘制:限制圈的显现段 → 形态本体(果冻 / 星门 / 漩涡 / 恒星 / 流星)→ 挂件(十字星环、环身彗星、爆闪)
    /// 果冻的形变走一个各端同算的弹簧:状态声明目标形变,拍点给冲量,受击另给一点本地冲量
    /// </summary>
    public partial class VoidSlime
    {
        private const string SingularityTexturePath = "CalamityEntropy/Content/NPCs/VoidSlime/VoidSlime_Singularity";
        private const string PaleTexturePath = "CalamityEntropy/Content/NPCs/VoidSlime/VoidSlime_Pale";
        private const string CometTexturePath = "CalamityEntropy/Content/NPCs/VoidSlime/CometSlime";
        /// <summary>视界占着色器方块半边长的比例,黑盘边缘就是判定边缘</summary>
        private const float HoleCoreFraction = 0.5f;
        private const float StarShellFraction = 0.62f;
        private const float ShapeBlendStep = 0.1f;

        /// <summary>死兆星躯体的源矩形四周外扩的像素,外圈光最远取到 6 个贴图像素</summary>
        private const int DeathStarPad = 8;
        /// <summary>躯体常带的白光,状态的 BodyGlow 叠在上面</summary>
        private const float DeathStarBaseGlow = 0.35f;
        /// <summary>内侧轮廓取样 2 个贴图像素、星点网格 12 列、外圈光取样 6 个贴图像素、虹彩每秒绕轮廓 0.25 圈</summary>
        private static readonly Vector4 DeathStarLook = new Vector4(2f, 12f, 6f, 0.25f);

        private static Asset<Texture2D> singularityTexture;
        private static Asset<Texture2D> paleTexture;
        private static Asset<Texture2D> cometTexture;
        private static Asset<Effect> deathStarEffect;
        private static Asset<Texture2D> deathStarNoise;

        private static Effect DeathStarFx => Main.dedServ ? null
            : (deathStarEffect ??= ModContent.Request<Effect>("CalamityEntropy/Assets/Effects/VSlimeDeathStar", AssetRequestMode.ImmediateLoad)).Value;
        private static Texture2D DeathStarNoise
            => (deathStarNoise ??= ModContent.Request<Texture2D>("CalamityEntropy/Content/NPCs/SunMoonGods/Sage/Fx/SageFogNoise", AssetRequestMode.ImmediateLoad)).Value;

        #region 本地视觉字段(由声明逐帧推导,不过线)
        public float Alpha = 1f;
        /// <summary>传送缩进吐出的透明度,乘在 Alpha 上</summary>
        private float blinkAlpha = 1f;
        private float wSlime = 1f;
        private float wPortal;
        private float wVortex;
        private float wStar;
        private float wMeteor;
        private float wHole;
        /// <summary>弹簧形变量与速度</summary>
        private float spring;
        private float springVel;
        private float visSwell;
        private float visRim;
        private float visGlow;
        private float visHalo;
        private float visPortal;
        private float visRadius;
        private int drawClock;
        #endregion

        private static Texture2D SingularityTex => (singularityTexture ??= ModContent.Request<Texture2D>(SingularityTexturePath, AssetRequestMode.ImmediateLoad)).Value;
        private static Texture2D PaleTex => (paleTexture ??= ModContent.Request<Texture2D>(PaleTexturePath, AssetRequestMode.ImmediateLoad)).Value;
        internal static Texture2D CometTex => (cometTexture ??= ModContent.Request<Texture2D>(CometTexturePath, AssetRequestMode.ImmediateLoad)).Value;

        /// <summary>给弹簧一个冲量,正值压扁,负值拉长;各端在同一拍上调就一致</summary>
        public void KickSpring(float impulse) {
            springVel += impulse;
        }

        private void UpdateVisualState() {
            VSlimeStateContext c = Context;
            Alpha = float.IsNaN(c.AlphaDeclared) ? MathHelper.Lerp(Alpha, 1f, 0.2f) : c.AlphaDeclared;
            //弹簧各端都跑,输入只有状态声明和拍点冲量
            springVel += (c.Squash - spring) * VSlimeDirector.SpringStiffness;
            springVel *= 1f - VSlimeDirector.SpringDamping;
            spring = MathHelper.Clamp(spring + springVel, -0.6f, 0.7f);
            if (Main.dedServ) {
                return;
            }
            drawClock++;
            Blend(ref wSlime, c.Shape == VSlimeShape.Slime);
            Blend(ref wPortal, c.Shape == VSlimeShape.Portal);
            Blend(ref wVortex, c.Shape == VSlimeShape.Vortex);
            Blend(ref wStar, c.Shape == VSlimeShape.Star);
            Blend(ref wMeteor, c.Shape == VSlimeShape.Meteor);
            Blend(ref wHole, c.Shape == VSlimeShape.Hole);
            visSwell = MathHelper.Lerp(visSwell, c.Swell, 0.3f);
            visRim = MathHelper.Lerp(visRim, c.RimGlow, 0.2f);
            visGlow = MathHelper.Lerp(visGlow, c.BodyGlow, 0.25f);
            visHalo = MathHelper.Lerp(visHalo, c.Halo, 0.08f);
            visPortal = MathHelper.Lerp(visPortal, c.PortalOpen, 0.2f);
            if (c.FormRadius > 0f) {
                visRadius = c.FormRadius;
            }

            Music = musicSlot;
            if (c.SkyIntensity > 0f) {
                VSlimeSkyDrive.Report(c.SkyIntensity, c.SkyDarkness, NPC.Center);
            }
            //开场镜头只接管落点附近的玩家,地图另一头的人不受影响
            if (c.CameraWeight > 0f && Main.LocalPlayer.active && Main.LocalPlayer.Distance(c.LockedPoint) < VSlimeDirector.MaxFindDistance) {
                EModPlayer cam = Main.LocalPlayer.Entropy();
                cam.screenPos = c.CameraFocus;
                cam.screenShift = Math.Max(cam.screenShift, c.CameraWeight);
            }
            Vector3 light = Phase >= VSlimeForm.DeathStar ? new Vector3(1.1f, 1.1f, 1.2f) : new Vector3(0.6f, 0.34f, 0.92f);
            Lighting.AddLight(NPC.Center, light * (Alpha * blinkAlpha));
        }

        private static void Blend(ref float weight, bool on) {
            weight = MathHelper.Clamp(weight + (on ? ShapeBlendStep : -ShapeBlendStep), 0f, 1f);
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
            if (NPC.IsABestiaryIconDummy || Context == null) {
                return true;
            }
            VSlimeStateContext c = Context;
            DrawArenaReveal(c);
            if (c.CircleStrength > 0.01f) {
                DrawMaelstromCircle(c);
            }
            //尾杀的十字闪光与残核在本体隐去后照样画,放在透明度判断之前
            if (c.CrossFlash > 0.01f || c.CoreGlow > 0.01f) {
                DrawFinaleCore(c, NPC.Center);
            }
            float alpha = Alpha * blinkAlpha;
            //传送期间星门仍在原地或落点,本体透明也要画门
            float portalAlpha = Math.Max(alpha, c.BlinkTimer > 0 ? 1f - blinkAlpha : 0f);
            Vector2 shake = new Vector2(MathF.Sin(drawClock * 1.7f), MathF.Cos(drawClock * 2.3f)) * (5f * c.ShakeStrength);
            Vector2 center = NPC.Center + shake;
            if (c.BlinkTimer > 0) {
                DrawPortal(center, 0.55f + 0.45f * (1f - blinkAlpha), portalAlpha);
            }
            if (alpha <= 0.01f) {
                return false;
            }
            if (wMeteor > 0.01f) {
                DrawMeteor(center, wMeteor * alpha);
            }
            if (wVortex > 0.01f) {
                DrawVortex(center, visRadius, wVortex * alpha);
            }
            if (wHole > 0.01f) {
                DrawUltimateHole(center, visRadius, wHole * alpha);
            }
            if (wStar > 0.01f) {
                //三体运动的主星偏金,两颗伴星一冷一暖
                DrawStar(center, visRadius, 0.55f, wStar * alpha);
            }
            if (wPortal > 0.01f) {
                DrawPortal(center, visPortal, wPortal * alpha);
            }
            if (wSlime > 0.01f) {
                if (Phase >= VSlimeForm.DeathStar) {
                    DrawDeathStar(spriteBatch, center, drawColor, wSlime * alpha);
                }
                else {
                    DrawJelly(spriteBatch, center, drawColor, wSlime * alpha);
                }
            }
            DrawAttachments(c, center, alpha);
            return false;
        }

        #region 果冻本体
        /// <summary>
        /// 虚空与奇点形态:贴图按弹簧形变横向撑开纵向压扁(面积大致守恒),站姿以判定框底边为地面
        /// 描边与白热叠层走加法,奇点形态周身常带一层白光
        /// </summary>
        private void DrawJelly(SpriteBatch sb, Vector2 center, Color light, float opacity) {
            //归墟收尾时就换成奇点的贴图,漩涡收回来的已经是奇点史莱姆
            bool singularity = Phase >= VSlimeForm.Singularity || (Phase == VSlimeForm.Maelstrom && Context.Combo > 0);
            Texture2D tex = singularity ? SingularityTex : TextureAssets.Npc[Type].Value;
            float size = VSlimeDirector.BodyDrawScale * SizeScale * (1f + visSwell);
            Vector2 scale = new Vector2(1f + spring * 0.55f, 1f - spring) * size;
            Vector2 origin = new Vector2(tex.Width / 2f, tex.Height);
            Vector2 foot = new Vector2(center.X, NPC.Bottom.Y + 2f);
            Vector2 mid = foot - new Vector2(0f, tex.Height * scale.Y * 0.5f);
            Vector2 extent = new Vector2(tex.Width * scale.X, tex.Height * scale.Y);
            Texture2D glow = GodDraw.Glow;

            float aura = Math.Max(visRim, singularity ? 0.35f + 0.4f * visHalo : 0.15f);
            GodDraw.BeginAdditive();
            GodDraw.Centered(glow, mid, GodDraw.Add(singularity ? VSlimeVfx.Lavender : VSlimeVfx.VoidBright, 0.55f * aura * opacity), 0f, extent * 1.9f / glow.Size());
            if (visHalo > 0.01f) {
                GodDraw.Centered(glow, mid, GodDraw.Add(Color.White, 0.35f * visHalo * opacity), 0f, extent * 2.4f / glow.Size());
            }
            GodDraw.End();

            Color body = Color.Lerp(light, Color.White, 0.65f);
            sb.Draw(tex, foot - Main.screenPosition, null, body * opacity, 0f, origin, scale, SpriteEffects.None, 0f);

            if (visGlow > 0.01f) {
                GodDraw.BeginAdditive();
                Color hot = GodDraw.Add(Color.White, visGlow * opacity);
                sb.Draw(tex, foot - Main.screenPosition, null, hot, 0f, origin, scale, SpriteEffects.None, 0f);
                GodDraw.Centered(glow, mid, GodDraw.Add(VSlimeVfx.Lavender, 0.8f * visGlow * opacity), 0f, extent * 1.5f / glow.Size());
                GodDraw.End();
            }
        }

        /// <summary>
        /// 死兆星:VSlimeDeathStar 着色器画躯体,珍珠白底映出星海、内侧流动的彩虹边、外圈柔和的彩虹光,白光提亮躯体但让开轮廓
        /// 源矩形四周外扩 DeathStarPad 像素,给外圈光留地方;三层白色星环带倾斜透视,环的后半在本体之前画,前半在之后
        /// </summary>
        private void DrawDeathStar(SpriteBatch sb, Vector2 center, Color light, float opacity) {
            Texture2D tex = PaleTex;
            float size = VSlimeDirector.DeathStarDrawScale * SizeScale * (1f + visSwell);
            Vector2 scale = new Vector2(1f + spring * 0.4f, 1f - spring * 0.7f) * size;
            Texture2D glow = GodDraw.Glow;
            float time = drawClock / 60f;

            DrawRainbowWake(opacity, time);
            DrawRings(center, opacity, false, time);
            GodDraw.BeginAdditive();
            GodDraw.Centered(glow, center, GodDraw.Add(Color.White, (0.55f + 0.15f * MathF.Sin(time * 3f)) * opacity), 0f, tex.Width * size * 3.4f / glow.Width);
            GodDraw.End();
            Effect fx = DeathStarFx;
            if (fx != null) {
                GraphicsDevice gd = Main.instance.GraphicsDevice;
                sb.EnterShaderRegion(BlendState.AlphaBlend, fx);
                gd.Textures[1] = DeathStarNoise;
                gd.SamplerStates[1] = SamplerState.LinearWrap;
                fx.Parameters["uBody"]?.SetValue(new Vector4(time, MathHelper.Clamp(DeathStarBaseGlow + visGlow, 0f, 1f), 1f / tex.Width, 1f / tex.Height));
                fx.Parameters["uLook"]?.SetValue(DeathStarLook);
                fx.CurrentTechnique.Passes[0].Apply();
                Rectangle src = new Rectangle(-DeathStarPad, -DeathStarPad, tex.Width + DeathStarPad * 2, tex.Height + DeathStarPad * 2);
                sb.Draw(tex, center - Main.screenPosition, src, Color.White * opacity, 0f, src.Size() / 2f, scale, SpriteEffects.None, 0f);
                sb.ExitShaderRegion();
                gd.Textures[1] = null;
            }
            else {
                //着色器缺失时退回贴图加白光
                Vector2 origin = tex.Size() / 2f;
                sb.Draw(tex, center - Main.screenPosition, null, Color.Lerp(light, Color.White, 0.9f) * opacity, 0f, origin, scale, SpriteEffects.None, 0f);
                GodDraw.BeginAdditive();
                sb.Draw(tex, center - Main.screenPosition, null, GodDraw.Add(Color.White, (DeathStarBaseGlow + visGlow) * opacity), 0f, origin, scale, SpriteEffects.None, 0f);
                GodDraw.End();
            }
            DrawRings(center, opacity, true, time);
        }

        private static readonly Vector2[] wakePoints = new Vector2[12];

        /// <summary>死兆星移动时光环留下的彩虹尾迹:沿旧位置的宽缎带,色相沿尾巴扫过,速度越快越浓,停下就散</summary>
        private void DrawRainbowWake(float opacity, float time) {
            float k = MathHelper.Clamp((NPC.velocity.Length() - 2f) / 10f, 0f, 1f) * opacity;
            if (k <= 0.01f) {
                return;
            }
            int n = 0;
            wakePoints[n++] = NPC.Center;
            for (int i = 0; i < NPC.oldPos.Length && n < wakePoints.Length; i++) {
                if (NPC.oldPos[i] == Vector2.Zero) {
                    break;
                }
                wakePoints[n++] = NPC.oldPos[i] + NPC.Size / 2f;
            }
            if (n < 3) {
                return;
            }
            ArraySegment<Vector2> points = new ArraySegment<Vector2>(wakePoints, 0, n);
            float width = VSlimeDirector.RingRadii[1] * SizeScale * 0.45f;
            GodDraw.BeginAdditive();
            GodDraw.Strip(GodDraw.SoftLine, points, t => width * (1f - t), t => GodDraw.Add(Main.hslToRgb((t * 0.8f + time * 0.3f) % 1f, 1f, 0.62f), 0.8f * k * (1f - t)));
            GodDraw.Strip(GodDraw.SoftLine, points, t => width * 0.35f * (1f - t), t => GodDraw.Add(Color.White, 0.6f * k * (1f - t)));
            GodDraw.End();
        }

        private const int RingHalfSegments = 24;
        private static readonly Vector2[] ringPoints = new Vector2[RingHalfSegments + 1];

        /// <summary>白色星环:三层倾斜的椭圆环,环上撒星点;front 为真时只画朝向镜头的下半圈,半圈一条三角条</summary>
        private void DrawRings(Vector2 center, float opacity, bool front, float time) {
            float[] radii = VSlimeDirector.RingRadii;
            GodDraw.BeginAdditive();
            for (int r = 0; r < radii.Length; r++) {
                float radius = radii[r] * SizeScale;
                float tilt = 0.32f + 0.12f * r;
                float lean = -0.35f + 0.35f * r + 0.1f * MathF.Sin(time * 0.4f + r);
                float spin = time * (0.5f - 0.18f * r) * (r % 2 == 0 ? 1f : -1f);
                //下半圈 sin > 0 在本体前面
                float from = front ? 0f : MathHelper.Pi;
                for (int i = 0; i <= RingHalfSegments; i++) {
                    ringPoints[i] = center + RingPoint(from + MathHelper.Pi * i / RingHalfSegments, radius, tilt, lean);
                }
                Color line = GodDraw.Add(Color.White, (front ? 0.8f : 0.45f) * opacity);
                GodDraw.Strip(GodDraw.SoftLine, ringPoints, _ => 2.4f, _ => line);
                for (int s = 0; s < 6; s++) {
                    float a = spin + MathHelper.TwoPi * s / 6f + r;
                    if (MathF.Sin(a) > 0f != front) {
                        continue;
                    }
                    Vector2 p = center + RingPoint(a, radius, tilt, lean);
                    GodDraw.Centered(GodDraw.ThinStar, p, GodDraw.Add(Color.White, opacity), time, 0.16f + 0.05f * MathF.Sin(time * 4f + s));
                }
            }
            GodDraw.End();
        }

        private static Vector2 RingPoint(float angle, float radius, float tilt, float lean) {
            Vector2 p = new Vector2(MathF.Cos(angle) * radius, MathF.Sin(angle) * radius * tilt);
            return p.RotatedBy(lean);
        }
        #endregion

        #region 星门、漩涡、恒星与流星
        /// <summary>传送门走 VSlimePortal 着色器;open 是开度 0..1,门的半径比史莱姆略大</summary>
        private void DrawPortal(Vector2 center, float open, float opacity) {
            if (open <= 0.01f || opacity <= 0.01f) {
                return;
            }
            float radius = VSlimePortalDraw.Radius * SizeScale * open;
            VSlimePortalDraw.Draw(center, radius, opacity, drawClock / 60f);
        }

        /// <summary>归墟:黑色吸积盘旋流,视界是真遮挡;外圈压一层暗紫的雾,透镜交给屏幕扭曲</summary>
        private static void DrawVortex(Vector2 center, float radius, float opacity) {
            if (radius <= 1f) {
                return;
            }
            Texture2D glow = GodDraw.Glow;
            GodDraw.BeginAdditive();
            GodDraw.Centered(glow, center, GodDraw.Add(VSlimeVfx.VoidPurple, 0.6f * opacity), 0f, radius * 5f / glow.Width);
            GodDraw.End();
            DrawSwirl(center, radius / HoleCoreFraction, 0.32f, new Color(70, 30, 120), VSlimeVfx.Lavender, -1.6f, opacity);
        }

        private const int RippleCount = 4;
        private const int RipplePeriod = 54;
        private const int RippleSegments = 72;
        private static readonly Vector2[] ripplePoints = new Vector2[RippleSegments + 1];

        /// <summary>
        /// 终极黑洞:白色吸积盘旋流、视界亮线,视界外一圈圈像水一样往外溢的波纹;死兆星缩成视界中心的一点白光
        /// 波纹的半径沿圆周按两层正弦起伏,向外推开时变淡;透镜扭曲由状态上报给屏幕滤镜
        /// </summary>
        private void DrawUltimateHole(Vector2 center, float radius, float opacity) {
            if (radius <= 2f) {
                return;
            }
            DrawHole(center, radius, 1f, opacity);
            float time = drawClock;
            GodDraw.BeginAdditive();
            for (int k = 0; k < RippleCount; k++) {
                float phase = (time + k * RipplePeriod / (float)RippleCount) % RipplePeriod / RipplePeriod;
                float r = radius * (1.02f + 0.55f * phase);
                float fade = (1f - phase) * (1f - phase) * VSlimeDirector.Progress((int)(phase * 100f), 0, 8);
                float wobble = radius * 0.025f * (1f + phase);
                for (int i = 0; i <= RippleSegments; i++) {
                    float a = MathHelper.TwoPi * i / RippleSegments;
                    float rr = r + wobble * (MathF.Sin(a * 5f + time * 0.05f + k) + 0.6f * MathF.Sin(a * 9f - time * 0.07f));
                    ripplePoints[i] = center + a.ToRotationVector2() * rr;
                }
                Color ring = GodDraw.Add(Color.Lerp(Color.White, VSlimeVfx.Lavender, phase), 0.75f * fade * opacity);
                float half = 3f + 5f * (1f - phase);
                GodDraw.Strip(GodDraw.SoftLine, ripplePoints, _ => half, _ => ring);
            }
            GodDraw.Centered(GodDraw.Glow, center, GodDraw.Add(Color.White, 0.6f * opacity), 0f, 0.35f);
            GodDraw.Centered(GodDraw.ThinStar, center, GodDraw.Add(Color.White, opacity), time * 0.02f, 0.5f);
            GodDraw.End();
        }

        /// <summary>开场的流星:白热的彗头拖一条紫到白的长尾,尾巴沿旧位置画</summary>
        private void DrawMeteor(Vector2 center, float opacity) {
            Texture2D glow = GodDraw.Glow;
            GodDraw.BeginAdditive();
            for (int i = NPC.oldPos.Length - 1; i > 0; i--) {
                if (NPC.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = 1f - i / (float)NPC.oldPos.Length;
                Vector2 a = NPC.oldPos[i] + NPC.Size / 2f;
                Vector2 b = NPC.oldPos[i - 1] + NPC.Size / 2f;
                GodDraw.Line(a, b, 30f * t + 4f, GodDraw.Add(Color.Lerp(VSlimeVfx.VoidPurple, VSlimeVfx.Lavender, t), 0.8f * t * opacity), 0f);
                GodDraw.Line(a, b, 9f * t + 2f, GodDraw.Add(Color.White, t * opacity), 0f);
            }
            GodDraw.Centered(glow, center, GodDraw.Add(VSlimeVfx.VoidBright, 0.9f * opacity), 0f, 1.4f);
            GodDraw.Centered(GodDraw.Star, center, GodDraw.Add(Color.White, opacity), drawClock * 0.05f, 0.6f);
            GodDraw.End();
        }

        /// <summary>旋流盘走 VDSingularity,预乘输出配 AlphaBlend,黑盘是真遮挡;着色器缺失时退回环加黑盘</summary>
        internal static void DrawSwirl(Vector2 center, float half, float coreFraction, Color disk, Color hot, float spin, float opacity) {
            Effect shader = CEEffectAssets.VDSingularity?.Value;
            if (shader == null) {
                Texture2D disc = GodDraw.Disc;
                GodDraw.BeginAdditive();
                GodDraw.Centered(GodDraw.BloomRing, center, GodDraw.Add(disk, opacity), 0f, GodDraw.RingScale(half * 0.75f));
                GodDraw.End();
                Main.spriteBatch.Draw(disc, center - Main.screenPosition, null, Color.Black * opacity, 0f, disc.Size() / 2f, half * coreFraction * 2f / disc.Width, SpriteEffects.None, 0f);
                return;
            }
            Texture2D quad = CEUtils.getExtraTex("white");
            GraphicsDevice gd = Main.instance.GraphicsDevice;
            Main.spriteBatch.EnterShaderRegion(BlendState.AlphaBlend, shader);
            gd.Textures[1] = CEUtils.getExtraTex("TurbulentNoise");
            gd.SamplerStates[1] = SamplerState.LinearWrap;
            shader.Parameters["uTime"]?.SetValue(Main.GlobalTimeWrappedHourly);
            shader.Parameters["uColor"]?.SetValue(disk.ToVector3());
            shader.Parameters["uColor2"]?.SetValue(hot.ToVector3());
            shader.Parameters["uCoreRadius"]?.SetValue(coreFraction);
            shader.Parameters["uOpacity"]?.SetValue(opacity);
            shader.Parameters["uSpin"]?.SetValue(spin);
            shader.CurrentTechnique.Passes[0].Apply();
            Main.spriteBatch.Draw(quad, center - Main.screenPosition, null, Color.White, 0f, quad.Size() / 2f, half * 2f / quad.Width, SpriteEffects.None, 0f);
            Main.spriteBatch.ExitShaderRegion();
            gd.Textures[1] = null;
        }

        /// <summary>黑洞:暗色外晕、旋流盘与视界亮线;tint 0 紫 1 白</summary>
        internal static void DrawHole(Vector2 center, float radius, float tint, float opacity) {
            if (radius <= 1f) {
                return;
            }
            Color disk = Color.Lerp(VSlimeVfx.VoidBright, new Color(230, 236, 255), tint);
            Color hot = Color.Lerp(VSlimeVfx.Lavender, Color.White, tint);
            Texture2D glow = GodDraw.Glow;
            GodDraw.BeginAdditive();
            GodDraw.Centered(glow, center, GodDraw.Add(VSlimeVfx.VoidDeep, 0.8f * opacity), 0f, radius * 5.4f / glow.Width);
            GodDraw.End();
            DrawSwirl(center, radius / HoleCoreFraction, HoleCoreFraction, disk, hot, 1.4f, opacity);
            //视界边缘再描一圈亮线,判定边界一眼可读
            GodDraw.BeginAdditive();
            GodDraw.RingStrip(GodDraw.SoftLine, center, radius, Math.Max(3f, radius * 0.035f), GodDraw.Add(hot, 0.85f * opacity), 0f, MathHelper.TwoPi, 64);
            GodDraw.End();
        }

        /// <summary>恒星走 VDPlasmaOrb,色温 0 蓝白 1 金</summary>
        internal void DrawStar(Vector2 center, float radius, float heat, float opacity) {
            DrawStarBody(center, radius, heat, opacity, drawClock);
        }

        internal static void DrawStarBody(Vector2 center, float radius, float heat, float opacity, int clock) {
            if (radius <= 1f) {
                return;
            }
            float warm = MathHelper.Clamp(heat, 0f, 1f);
            Color main = Color.Lerp(new Color(200, 220, 255), new Color(255, 200, 90), warm);
            Color core = Color.Lerp(Color.White, new Color(255, 246, 214), warm);
            Color deep = Color.Lerp(VSlimeVfx.StarDeepBlue, new Color(150, 70, 20), warm);
            float beat = 0.9f + 0.1f * MathF.Sin(clock * 0.07f);
            Texture2D glow = GodDraw.Glow;
            Texture2D flare = GodDraw.Star;

            GodDraw.BeginAdditive();
            GodDraw.Centered(glow, center, GodDraw.Add(main, 0.75f * opacity * beat), 0f, radius * 4.8f / glow.Width);
            GodDraw.Centered(flare, center, GodDraw.Add(core, 0.6f * opacity), clock * 0.004f, radius * 5.2f / flare.Width);
            GodDraw.End();

            Effect shader = CEEffectAssets.VDPlasmaOrb?.Value;
            if (shader == null) {
                Texture2D disc = GodDraw.Disc;
                Main.spriteBatch.Draw(disc, center - Main.screenPosition, null, main * opacity, 0f, disc.Size() / 2f, radius * 2f / disc.Width, SpriteEffects.None, 0f);
                return;
            }
            Texture2D quad = CEUtils.getExtraTex("white");
            GraphicsDevice gd = Main.instance.GraphicsDevice;
            Main.spriteBatch.EnterShaderRegion(BlendState.AlphaBlend, shader);
            gd.Textures[1] = CEUtils.getExtraTex("SwirlNoise");
            gd.SamplerStates[1] = SamplerState.LinearWrap;
            gd.Textures[2] = CEUtils.getExtraTex("GradientNoise");
            gd.SamplerStates[2] = SamplerState.LinearWrap;
            shader.Parameters["uTime"]?.SetValue(Main.GlobalTimeWrappedHourly);
            shader.Parameters["uCharge"]?.SetValue(0.75f);
            shader.Parameters["uOpacity"]?.SetValue(opacity);
            shader.Parameters["uRadius"]?.SetValue(StarShellFraction);
            shader.Parameters["uSeed"]?.SetValue(0.37f);
            shader.Parameters["uColorMain"]?.SetValue(main.ToVector3());
            shader.Parameters["uColorCore"]?.SetValue(core.ToVector3());
            shader.Parameters["uColorDeep"]?.SetValue(deep.ToVector3());
            shader.CurrentTechnique.Passes[0].Apply();
            Main.spriteBatch.Draw(quad, center - Main.screenPosition, null, Color.White, 0f, quad.Size() / 2f, radius / StarShellFraction * 2f / quad.Width, SpriteEffects.None, 0f);
            Main.spriteBatch.ExitShaderRegion();
            gd.Textures[1] = null;
            gd.Textures[2] = null;
        }
        #endregion

        #region 挂件
        /// <summary>奇点形态头顶的白色十字星环、环身的彗星史莱姆、拍点爆闪</summary>
        private void DrawAttachments(VSlimeStateContext c, Vector2 center, float alpha) {
            bool halo = visHalo > 0.01f && Phase < VSlimeForm.DeathStar && wSlime > 0.3f;
            if (!halo && c.OrbitComets <= 0 && c.Pulse <= 0.01f && c.Prism <= 0.01f && c.MarkerStrength <= 0.01f) {
                return;
            }
            float time = drawClock / 60f;
            if (c.Prism > 0.01f || c.MarkerStrength > 0.01f) {
                GodDraw.BeginAdditive();
                if (c.Prism > 0.01f) {
                    DrawPrism(center, c.Prism * alpha, time);
                }
                if (c.MarkerStrength > 0.01f) {
                    DrawMarker(c.MarkerPos, c.MarkerStrength, time);
                }
                GodDraw.End();
            }
            if (c.OrbitComets > 0) {
                Texture2D comet = CometTex;
                Rectangle frame = comet.Frame(1, 2, 0, 0);
                GodDraw.BeginAdditive();
                for (int i = VSlimeDirector.CometCount - c.OrbitComets; i < VSlimeDirector.CometCount; i++) {
                    Vector2 pos = center + CometOrbitOffset(i, StateTimer);
                    GodDraw.Centered(GodDraw.Glow, pos, GodDraw.Add(VSlimeVfx.StarBlue, 0.55f * alpha), 0f, 0.42f);
                }
                GodDraw.End();
                for (int i = VSlimeDirector.CometCount - c.OrbitComets; i < VSlimeDirector.CometCount; i++) {
                    Vector2 pos = center + CometOrbitOffset(i, StateTimer);
                    Main.spriteBatch.Draw(comet, pos - Main.screenPosition, frame, Color.White * alpha, time * 4f + i, frame.Size() / 2f, 1.3f * SizeScale, SpriteEffects.None, 0f);
                }
            }
            GodDraw.BeginAdditive();
            if (halo) {
                //白色十字星环:头顶一圈扁环,环上一枚十字星,周身一层白光
                float k = visHalo * alpha;
                Vector2 top = new Vector2(center.X, NPC.Top.Y - 54f * SizeScale + 4f * MathF.Sin(time * 3f));
                float ring = GodDraw.RingScale(70f * SizeScale);
                GodDraw.Centered(GodDraw.BloomRing, top, GodDraw.Add(Color.White, 0.9f * k), 0f, new Vector2(ring, ring * 0.3f));
                GodDraw.Centered(GodDraw.Star, top, GodDraw.Add(Color.White, k), 0f, new Vector2(0.55f, 0.85f) * SizeScale);
                GodDraw.Centered(GodDraw.ThinStar, top, GodDraw.Add(VSlimeVfx.Lavender, 0.8f * k), time * 0.8f, 0.5f * SizeScale);
            }
            if (c.Pulse > 0.01f) {
                Texture2D flash = GodDraw.Flash;
                GodDraw.Centered(flash, center, GodDraw.Add(Phase >= VSlimeForm.DeathStar ? Color.White : VSlimeVfx.Lavender, c.Pulse), 0f, (240f + 360f * c.Pulse) / flash.Width);
            }
            GodDraw.End();
        }

        /// <summary>彩虹激光起点的棱镜星环:一圈八枚色相各异的星芒绕着转,外面一道亮环,调用前须在加法批次里</summary>
        private static void DrawPrism(Vector2 center, float k, float time) {
            const int points = 8;
            float radius = 70f * SizeScale;
            for (int i = 0; i < points; i++) {
                float a = time * 1.6f + MathHelper.TwoPi * i / points;
                Color hue = Main.hslToRgb((i / (float)points + time * 0.2f) % 1f, 1f, 0.62f);
                Vector2 pos = center + a.ToRotationVector2() * radius;
                GodDraw.Centered(GodDraw.Glow, pos, GodDraw.Add(hue, 0.5f * k), 0f, 0.16f);
                GodDraw.Centered(GodDraw.ThinStar, pos, GodDraw.Add(hue, k), a, 0.26f);
            }
            GodDraw.Centered(GodDraw.BloomRing, center, GodDraw.Add(Color.White, 0.6f * k), time, GodDraw.RingScale(radius));
            GodDraw.Centered(GodDraw.Glow, center, GodDraw.Add(Color.White, 0.5f * k), 0f, 0.6f * SizeScale);
        }

        /// <summary>重力大跳的落点:一圈向内收的环加一枚十字星,调用前须在加法批次里</summary>
        private static void DrawMarker(Vector2 at, float k, float time) {
            float shrink = 1f - 0.4f * k;
            float blink = 0.75f + 0.25f * MathF.Sin(time * 18f);
            GodDraw.RingStrip(GodDraw.SoftLine, at, 90f * shrink * SizeScale, 4f, GodDraw.Add(VSlimeVfx.Lavender, k * blink), time * 2f, MathHelper.TwoPi, 40);
            GodDraw.RingStrip(GodDraw.SoftLine, at, 54f * shrink * SizeScale, 2.5f, GodDraw.Add(Color.White, 0.7f * k), -time * 3f, MathHelper.TwoPi, 32);
            GodDraw.Centered(GodDraw.ThinStar, at, GodDraw.Add(Color.White, k), 0f, 0.4f * SizeScale);
        }

        /// <summary>十字闪光一臂的最长长度与最粗半宽,像素</summary>
        private const float CrossReach = 1800f;
        private const float CrossHalfWidth = 38f;

        /// <summary>
        /// 尾杀:白色十字闪光(一横一竖两道细长的光,先猛地张开再变细褪去,中心一枚大十字星)与残核(白芯、淡紫外晕、慢转的星芒)
        /// 残核收缩成微芒时 CoreGlow 越过 1,多出来的部分把中心那枚细长十字星拉亮拉长
        /// </summary>
        private void DrawFinaleCore(VSlimeStateContext c, Vector2 center) {
            float time = drawClock / 60f;
            GodDraw.BeginAdditive();
            if (c.CrossFlash > 0.01f) {
                float k = c.CrossFlash;
                float open = GodDraw.EaseOut(Math.Min(1f, (1f - k) * 4f + 0.25f));
                float reach = CrossReach * open;
                for (int arm = 0; arm < 2; arm++) {
                    Vector2 dir = arm == 0 ? Vector2.UnitX : Vector2.UnitY;
                    GodDraw.Line(center - dir * reach, center + dir * reach, CrossHalfWidth * k, GodDraw.Add(Color.White, 0.8f * k), 0.45f);
                    GodDraw.Line(center - dir * reach * 0.8f, center + dir * reach * 0.8f, CrossHalfWidth * 0.3f * k, GodDraw.Add(Color.White, k), 0.45f);
                }
                GodDraw.Centered(GodDraw.ThinStar, center, GodDraw.Add(Color.White, k), 0f, 4.5f * k);
                GodDraw.Centered(GodDraw.Glow, center, GodDraw.Add(Color.White, 0.9f * k), 0f, 3.5f * k);
            }
            if (c.CoreGlow > 0.01f) {
                float g = Math.Min(c.CoreGlow, 1f);
                float glint = MathHelper.Clamp(c.CoreGlow - 1f, 0f, 1f);
                float s = c.CoreSize;
                float beat = 1f + 0.08f * MathF.Sin(time * 9f);
                GodDraw.Centered(GodDraw.Glow, center, GodDraw.Add(VSlimeVfx.Lavender, 0.35f * g), 0f, 2.2f * s);
                GodDraw.Centered(GodDraw.Glow, center, GodDraw.Add(Color.White, 0.65f * g), 0f, 1.1f * s * beat);
                GodDraw.Centered(GodDraw.Star, center, GodDraw.Add(Color.White, g), time * 0.4f, 0.9f * s * beat);
                GodDraw.Centered(GodDraw.ThinStar, center, GodDraw.Add(Color.White, Math.Min(1f, 0.55f + glint)), 0f, new Vector2(0.7f, 1.5f) * (0.45f + 1.3f * glint));
                if (c.Pulse > 0.01f) {
                    Texture2D flash = GodDraw.Flash;
                    GodDraw.Centered(flash, center, GodDraw.Add(Color.White, c.Pulse * g), 0f, (160f + 260f * c.Pulse) * s / flash.Width);
                }
            }
            GodDraw.End();
        }

        /// <summary>环身第 i 只彗星的相对位置,按状态 Timer 转,权威端扔出时用同一个算式定出生点</summary>
        public static Vector2 CometOrbitOffset(int index, int timer) {
            float angle = MathHelper.TwoPi * index / VSlimeDirector.CometCount + timer * 0.06f;
            float wobble = 1f + 0.08f * MathF.Sin(timer * 0.1f + index);
            return angle.ToRotationVector2() * (VSlimeDirector.CometOrbitRadius * SizeScale * wobble);
        }
        #endregion
    }
}
