using CalamityEntropy.Content.Particles.CalamityPorts;
using CalamityEntropy.Core.Cooldowns;
using InnoVault;
using InnoVault.PRT;
using InnoVault.Vectors;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Armor.Interstellar
{
    public class InterstellarFlashStepSystem : ModSystem
    {
        public static ModKeybind Key { get; private set; }

        public override void Load() {
            if (!Main.dedServ) {
                Key = KeybindLoader.RegisterKeybind(Mod, "InterstellarFlashStep", "G");
            }
        }

        public override void Unload() {
            Key = null;
            InterstellarClone.Unload();
        }

        public static string KeyText() => Key.TooltipKeyHint();
    }

    public class InterstellarFlashStepCD : CECooldownHandler
    {
        public static new string ID => "InterstellarFlashStepCD";
        public override bool ShouldDisplay => true;
        public override LocalizedText DisplayName => Language.GetOrRegister("Mods.CalamityEntropy.InterstellarFlashStepCD");
        public override string Texture => "CalamityEntropy/Content/Items/Armor/Interstellar/InterstellarFlashStepCD";
        public override Color OutlineColor => new(214, 150, 255);
        public override Color CooldownStartColor => new(110, 60, 190);
        public override Color CooldownEndColor => new(226, 178, 255);
        //原版自己的「就绪」提示音
        public override SoundStyle? EndSound => SoundID.MaxMana;
    }

    /// <summary>
    /// 玩家纯色剪影:替身复制外观,按给定姿势画一遍,<see cref="InterstellarArmorPlayer.TransformDrawData"/> 把每个部件换成原版 ColorOnly 着色器
    /// 玩家绘制按调用那一刻的设备状态出图,外面的批必须是 Immediate
    /// </summary>
    internal static class InterstellarClone
    {
        private static Player dummy;
        private static bool flatActive;
        private static Color flatColor;

        public static void Unload() {
            dummy = null;
            flatActive = false;
        }

        public static void Prepare(Player owner) {
            dummy ??= new Player();
            dummy.isDisplayDollOrInanimate = true;
            dummy.CopyVisuals(owner);
            dummy.ResetEffects();
            dummy.ResetVisibleAccessories();
            //PlayerFrame 按盔甲物品算出 head / body / legs 槽位
            dummy.PlayerFrame();
        }

        public static void DrawFlat(Vector2 topLeft, Color color, int direction, float gravDir, Rectangle bodyFrame, Rectangle legFrame) {
            if (dummy == null) {
                return;
            }
            dummy.position = topLeft;
            dummy.velocity = Vector2.Zero;
            dummy.direction = direction >= 0 ? 1 : -1;
            dummy.gravDir = gravDir >= 0f ? 1f : -1f;
            dummy.bodyFrame = bodyFrame;
            dummy.legFrame = legFrame;
            dummy.fullRotation = 0f;
            dummy.fullRotationOrigin = Vector2.Zero;
            dummy.heldProj = -1;
            dummy.itemAnimation = 0;
            dummy.itemTime = 0;
            dummy.compositeFrontArm = default;
            dummy.compositeBackArm = default;
            flatActive = true;
            flatColor = color;
            try {
                Main.PlayerRenderer.DrawPlayer(Main.Camera, dummy, dummy.position, 0f, Vector2.Zero);
            }
            finally {
                flatActive = false;
            }
        }

        public static bool TryGetFlat(Player player, out Color color) {
            color = flatColor;
            return flatActive && ReferenceEquals(player, dummy);
        }
    }

    /// <summary>
    /// 闪星步的视觉载体:拥有者起手时生成,随生成包同步到别的客户端。每端都跟着拥有者画七色残影、紫色光带与粒子
    /// ai[1] 为 1 表示闪星步已结束(拥有者写入),之后残影与光带淡出
    /// </summary>
    public class InterstellarFlashStepTrail : ModProjectile
    {
        [VaultLoaden("CalamityEntropy/Assets/Extra/Streak1w")]
        private static Asset<Texture2D> streakTex;

        #region 调参旋钮
        public const int FadeFrames = 16;
        //每张残影是一次完整的玩家绘制,间距与寿命一起决定同屏张数(峰值约 24 张)
        public const float ImageSpacing = 44f;          //残影间距,像素
        public const int MaxImagesPerFrame = 2;
        public const int ImageLife = 12;                //帧
        public const float ImageAlpha = 0.62f;
        public const float ImageGlow = 0.45f;           //残影保留的 A 比例,越小越像发光
        public const int RibbonPoints = 26;
        public const float RibbonWidth = 30f;           //像素
        public const float SparkStep = 14f;             //每走这么远撒一粒火花
        public static readonly Color[] Spectrum = {
            new(255, 90, 116), new(255, 164, 72), new(255, 234, 100), new(116, 255, 146),
            new(96, 222, 255), new(108, 128, 255), new(204, 112, 255),
        };
        #endregion

        private struct Image
        {
            public Vector2 TopLeft;
            public int Direction;
            public float GravDir;
            public Rectangle Body;
            public Rectangle Legs;
            public int Hue;
            public int Age;
        }

        private readonly List<Image> images = new();
        private readonly List<Vector2> ribbon = new();
        private StrokeStyle ribbonBody;
        private StrokeStyle ribbonCore;
        private Vector2 lastCenter;
        private Vector2 direction;
        private float sinceImage;
        private float sinceSpark;
        private int hue;
        private int age;
        private bool ended;
        private int fade;
        private float ribbonAlpha = 1f;
        private static bool drawFailureLogged;

        public override string Texture => CEUtils.WhiteTexPath;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 2000;
        }

        public override void SetDefaults() {
            Projectile.width = Projectile.height = 8;
            Projectile.friendly = false;
            Projectile.hostile = false;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = InterstellarArmorPlayer.StepDuration + FadeFrames + ImageLife + 4;
        }

        public override bool ShouldUpdatePosition() => false;

        public override bool? CanDamage() => false;

        public override void AI() {
            Player owner = Main.player[Projectile.owner];
            if (!owner.active) {
                Projectile.Kill();
                return;
            }
            InterstellarArmorPlayer mp = owner.GetModPlayer<InterstellarArmorPlayer>();
            if (age == 0) {
                lastCenter = owner.Center;
                direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
                mp.LastStepSeen = Main.GameUpdateCount;
                if (!Main.dedServ) {
                    StartFX(owner);
                    AddImage(owner, owner.Center);
                }
            }
            age++;
            bool live = !ended && Projectile.ai[1] == 0f && age <= InterstellarArmorPlayer.StepDuration + 2;
            if (live) {
                Vector2 now = owner.Center;
                Projectile.Center = now;
                if (!Main.dedServ) {
                    FollowPath(owner, lastCenter, now);
                }
                lastCenter = now;
            }
            else if (!ended) {
                ended = true;
                mp.NoteRemoteStepEnd();
                if (!Main.dedServ) {
                    EndFX(owner);
                }
            }
            if (ended) {
                fade++;
                ribbonAlpha = Math.Max(0f, 1f - fade / (float)FadeFrames);
                if (ribbon.Count > 0) {
                    ribbon.RemoveAt(0);
                }
                if (fade > FadeFrames && images.Count == 0) {
                    Projectile.Kill();
                }
            }
            for (int i = images.Count - 1; i >= 0; i--) {
                Image img = images[i];
                img.Age++;
                if (img.Age > ImageLife) {
                    images.RemoveAt(i);
                    continue;
                }
                images[i] = img;
            }
            if (!ended) {
                Lighting.AddLight(owner.Center, InterstellarArmorPlayer.SetLight * 2.2f);
            }
        }

        private void FollowPath(Player owner, Vector2 from, Vector2 to) {
            Vector2 delta = to - from;
            float dist = delta.Length();
            if (dist < 0.5f) {
                return;
            }
            direction = delta / dist;
            ribbon.Add(to);
            while (ribbon.Count > RibbonPoints) {
                ribbon.RemoveAt(0);
            }
            float next = ImageSpacing - sinceImage;
            int placed = 0;
            while (next <= dist && placed < MaxImagesPerFrame) {
                AddImage(owner, Vector2.Lerp(from, to, next / dist));
                next += ImageSpacing;
                placed++;
            }
            sinceImage = Math.Min(dist - (next - ImageSpacing), ImageSpacing);
            Vector2 side = direction.RotatedBy(MathHelper.PiOver2);
            for (float d = SparkStep - sinceSpark; d <= dist; d += SparkStep) {
                Vector2 pos = Vector2.Lerp(from, to, d / dist) + side * Main.rand.NextFloat(-14f, 14f);
                Vector2 vel = -direction * Main.rand.NextFloat(0.5f, 2.5f) + side * Main.rand.NextFloat(-1.2f, 1.2f);
                Color c = Main.rand.NextBool(3) ? Color.White : Color.Lerp(InterstellarArmorPlayer.StepPurple, InterstellarArmorPlayer.StepLilac, Main.rand.NextFloat());
                PRTLoader.NewParticle<PRT_GlowSparkCal>(pos, vel, c, Main.rand.NextFloat(0.012f, 0.02f))
                    .Configure(false, Main.rand.Next(14, 24), new Vector2(0.35f, 1.3f));
                if (Main.rand.NextBool(3)) {
                    PRTLoader.NewParticle<PRT_SparkleCal>(pos, vel * 0.4f, Color.White, Main.rand.NextFloat(0.18f, 0.28f))
                        .Configure(InterstellarArmorPlayer.StepPurple, Main.rand.Next(16, 26), 0.05f, 1.5f);
                }
            }
            sinceSpark = (sinceSpark + dist) % SparkStep;
        }

        private void AddImage(Player owner, Vector2 center) {
            images.Add(new Image {
                TopLeft = center - owner.Size / 2f,
                Direction = owner.direction,
                GravDir = owner.gravDir,
                Body = owner.bodyFrame,
                Legs = owner.legFrame,
                Hue = hue++ % Spectrum.Length,
            });
        }

        private void StartFX(Player owner) {
            CEUtils.PlaySound("Dash2", Main.rand.NextFloat(1.15f, 1.25f), owner.Center, 4, 0.6f);
            CEUtils.PlaySound("LunarStar", Main.rand.NextFloat(1.35f, 1.5f), owner.Center, 2, 0.45f);
            PRTLoader.NewParticle<PRT_SparkleCal>(owner.Center, Vector2.Zero, Color.White, 1.2f).Configure(InterstellarArmorPlayer.StepPurple, 14, 0f, 2.4f);
            PRTLoader.NewParticle<PRT_DirectionalPulseRing>(owner.Center, Vector2.Zero, InterstellarArmorPlayer.StepPurple, 0.08f)
                .Configure(new Vector2(0.45f, 1f), direction.ToRotation(), 0.5f, 14);
            for (int i = 0; i < 10; i++) {
                Vector2 vel = (-direction).RotatedByRandom(0.9f) * Main.rand.NextFloat(3f, 9f);
                PRTLoader.NewParticle<PRT_GlowSparkCal>(owner.Center, vel, i % 3 == 0 ? Color.White : InterstellarArmorPlayer.StepLilac, Main.rand.NextFloat(0.018f, 0.026f))
                    .Configure(false, Main.rand.Next(12, 18), new Vector2(0.35f, 1.4f));
            }
        }

        private void EndFX(Player owner) {
            PRTLoader.NewParticle<PRT_SparkleCal>(owner.Center, Vector2.Zero, Color.White, 0.9f).Configure(InterstellarArmorPlayer.StepPurple, 12, 0f, 2f);
            for (int i = 0; i < 8; i++) {
                Vector2 vel = Main.rand.NextVector2Unit() * Main.rand.NextFloat(2f, 6f);
                PRTLoader.NewParticle<PRT_GlowSparkCal>(owner.Center, vel, i % 2 == 0 ? Color.White : InterstellarArmorPlayer.StepLilac, Main.rand.NextFloat(0.014f, 0.02f))
                    .Configure(false, Main.rand.Next(10, 16), new Vector2(0.35f, 1.4f));
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            DrawRibbon();
            if (images.Count > 0) {
                DrawImages();
            }
            return false;
        }

        //光带:真透明本体走 NonPremultiplied,窄白芯走 Additive,t 为 0 在尾端
        private void DrawRibbon() {
            Texture2D tex = streakTex?.Value;
            if (tex == null || ribbon.Count < 2 || ribbonAlpha <= 0f) {
                return;
            }
            if (ribbonBody == null) {
                ribbonBody = new StrokeStyle {
                    Parameterization = StrokeParameterization.PointIndex,
                    WidthFunction = t => RibbonWidth * MathF.Pow(t, 0.8f),
                    ColorFunction = (t, _) => Color.Lerp(new Color(96, 46, 176), InterstellarArmorPlayer.StepPurple, t) with { A = (byte)(255 * Math.Clamp(MathF.Pow(t, 1.3f) * 0.85f * ribbonAlpha, 0f, 1f)) },
                    UvMode = StrokeUvMode.Stretch,
                    Join = LineJoin.Round,
                    EndCap = LineCap.Round,
                };
                ribbonCore = ribbonBody.Clone();
                ribbonCore.WidthScale = 0.32f;
                ribbonCore.ColorFunction = (t, _) => InterstellarArmorPlayer.StepLilac with { A = (byte)(255 * Math.Clamp(t * t * ribbonAlpha, 0f, 1f)) };
            }
            ReadOnlySpan<Vector2> span = CollectionsMarshal.AsSpan(ribbon);
            VectorRenderer.DrawStroke(span, ribbonBody, new VectorDrawOptions(VectorSpace.World, null, tex) {
                Blend = BlendState.NonPremultiplied,
                Sampler = SamplerState.LinearClamp,
                SpriteBatch = Main.spriteBatch,
            });
            VectorRenderer.DrawStroke(span, ribbonCore, new VectorDrawOptions(VectorSpace.World, null, tex) {
                Blend = BlendState.Additive,
                Sampler = SamplerState.LinearClamp,
                SpriteBatch = Main.spriteBatch,
            });
        }

        private void DrawImages() {
            Player owner = Main.player[Projectile.owner];
            SpriteBatch sb = Main.spriteBatch;
            SpriteBatchState state = sb.Capture();
            if (!state.IsValid) {
                return;
            }
            sb.End();
            bool began = false;
            try {
                sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
                began = true;
                InterstellarClone.Prepare(owner);
                foreach (Image img in images) {
                    float a = ImageAlpha * MathF.Pow(1f - img.Age / (float)ImageLife, 1.2f);
                    Color c = Spectrum[img.Hue] * a;
                    c.A = (byte)(c.A * ImageGlow);
                    InterstellarClone.DrawFlat(img.TopLeft, c, img.Direction, img.GravDir, img.Body, img.Legs);
                }
            }
            catch (Exception e) {
                //玩家绘制里别的模组抛的异常不能让弹幕失效
                if (!drawFailureLogged) {
                    drawFailureLogged = true;
                    Mod.Logger.Warn("Interstellar flash step afterimage draw failed: " + e);
                }
            }
            finally {
                if (began) {
                    sb.End();
                }
                sb.Begin(in state);
            }
        }
    }
}
