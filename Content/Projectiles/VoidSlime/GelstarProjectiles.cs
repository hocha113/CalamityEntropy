using CalamityEntropy.Assets.Register;
using CalamityEntropy.Common;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.Particles;
using CalamityEntropy.Core.Graphics;
using InnoVault;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.Drawing;
using Terraria.ID;
using Terraria.ModLoader;
using VoidSlimeNPC = CalamityEntropy.Content.NPCs.VoidSlime.VoidSlime;

namespace CalamityEntropy.Content.Projectiles.VoidSlime
{
    /// <summary>寰宇折跃配色常量</summary>
    internal static class CosmicWarpColors
    {
        public static readonly Color Gold = new(255, 214, 96);
        public static readonly Color PaleGold = new(255, 246, 200);
        public static readonly Color DeepGold = new(224, 138, 32);

        public static readonly Color BlueMain = new(32, 108, 255);
        public static readonly Color BlueHot = new(146, 224, 255);
        public static readonly Color BlueDeep = new(14, 42, 165);

        public static readonly Color RedMain = new(255, 52, 26);
        public static readonly Color RedHot = new(255, 186, 84);
        public static readonly Color RedDeep = new(175, 20, 14);

        public static readonly Color SlashCore = new(16, 4, 10);
    }

    /// <summary>
    /// 寰宇折跃投掷本体(类名沿用GelstarBoomerang):金色轮廓与尾迹,飞满45格或命中目标后急速减速分裂
    /// 垂直于飞行方向分裂为哈勃蓝移(深蓝)与哈勃红移(火红)两个黑洞;不触发命中特效
    /// ai[0]: 0飞行/1减速待分裂; ai[1]: 减速计时; localAI[0]: 已飞距离; localAI[1]: 分裂法向角
    /// </summary>
    public class GelstarBoomerang : ModProjectile
    {
        public override string Texture => "CalamityEntropy/Content/Items/VoidSlime/GelstarBlade";

        public const float OutSpeed = 24f;
        public const float SplitRange = 45f * 16f; //45格
        public const int DecelFrames = 8;
        public const float DecelDrag = 0.72f;
        public const float SpinSpeed = 0.48f;
        private const int TrailLength = 24;

        private static readonly Vector2[] trailPts = new Vector2[TrailLength + 1];

        private bool Decelerating => Projectile.ai[0] >= 1f;
        private int spinSign;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 2;
        }

        public override void SetDefaults() {
            Projectile.width = 44;
            Projectile.height = 44;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = 180;
        }

        public override void AI() {
            if (spinSign == 0) {
                spinSign = Projectile.velocity.X < 0f ? -1 : 1;
                Projectile.localAI[1] = Projectile.velocity.SafeNormalize(Vector2.UnitX).ToRotation() + MathHelper.PiOver2;
            }
            Projectile.rotation += SpinSpeed * spinSign * (Decelerating ? 1.5f : 1f);

            if (!Decelerating) {
                if (Projectile.velocity.LengthSquared() > 1f) {
                    Projectile.localAI[1] = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
                }
                Projectile.localAI[0] += Projectile.velocity.Length();
                if (Projectile.localAI[0] >= SplitRange && Projectile.owner == Main.myPlayer) {
                    BeginDecel();
                }
            }
            else {
                Projectile.velocity *= DecelDrag;
                Projectile.ai[1]++;
                if (Projectile.ai[1] >= DecelFrames) {
                    Split();
                    return;
                }
            }

            Lighting.AddLight(Projectile.Center, CosmicWarpColors.Gold.ToVector3() * 0.75f);
            if (!Main.dedServ && Main.rand.NextBool(2)) {
                Dust d = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(16f, 16f), DustID.GoldFlame, -Projectile.velocity * 0.1f, 0, default, 1.15f);
                d.noGravity = true;
            }
        }

        private void BeginDecel() {
            if (Decelerating) {
                return;
            }
            Projectile.ai[0] = 1f;
            Projectile.ai[1] = 0f;
            Projectile.netUpdate = true;
        }

        private void Split() {
            if (!Main.dedServ) {
                SoundEngine.PlaySound(SoundID.DD2_BetsysWrathShot with { Volume = 0.75f, Pitch = 0.08f, MaxInstances = 4 }, Projectile.Center);
            }
            if (Projectile.owner == Main.myPlayer) {
                Vector2 center = Projectile.Center;
                float perpAngle = Projectile.localAI[1];
                int dmg = Projectile.damage;
                float kb = Projectile.knockBack;
                //垂直飞行方向两侧生成哈勃蓝移与哈勃红移,中心生成NPC下层视觉黑洞
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), center, Vector2.Zero, ModContent.ProjectileType<CosmicWarpCenterHole>(),
                    0, 0f, Projectile.owner);
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), center, Vector2.Zero, ModContent.ProjectileType<HubbleBlueshift>(),
                    dmg, kb, Projectile.owner, center.X, center.Y, perpAngle);
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), center, Vector2.Zero, ModContent.ProjectileType<HubbleRedshift>(),
                    dmg, kb, Projectile.owner, center.X, center.Y, perpAngle + MathHelper.Pi);
            }
            Projectile.Kill();
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            //本体命中后不播额外命中特效,立刻减速分裂
            if (Projectile.owner == Main.myPlayer && !Decelerating) {
                BeginDecel();
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Vector2 origin = tex.Size() / 2f;
            Vector2 half = Projectile.Size / 2f;
            Vector2 centerScreen = Projectile.Center - Main.screenPosition;

            //金色丝带尾迹与残影
            int n = 0;
            trailPts[n++] = Projectile.Center;
            for (int i = 0; i < Projectile.oldPos.Length && n < trailPts.Length; i++) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    break;
                }
                trailPts[n++] = Projectile.oldPos[i] + half;
            }

            GodDraw.BeginAdditive();
            if (n >= 3) {
                ArraySegment<Vector2> seg = new(trailPts, 0, n);
                GodDraw.Strip(GodDraw.SoftLine, seg, t => 26f * (1f - t), t => GodDraw.Add(Color.Lerp(CosmicWarpColors.RedMain, CosmicWarpColors.BlueMain, t), 0.36f * (1f - t)));
                GodDraw.Strip(GodDraw.SoftLine, seg, t => 22f * (1f - t), t => GodDraw.Add(Color.Lerp(CosmicWarpColors.Gold, CosmicWarpColors.DeepGold, t), 0.82f * (1f - t)));
                GodDraw.Strip(GodDraw.SoftLine, seg, t => 9f * (1f - t), t => GodDraw.Add(Color.Lerp(CosmicWarpColors.PaleGold, CosmicWarpColors.Gold, t), 0.92f * (1f - t)));
            }
            int ghostCount = Math.Min(14, Projectile.oldPos.Length);
            for (int i = ghostCount - 1; i >= 1; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = 1f - i / (float)ghostCount;
                Color ghostCol = Color.Lerp(CosmicWarpColors.BlueMain, CosmicWarpColors.RedMain, i % 2 == 0 ? 0.2f : 0.85f);
                Main.spriteBatch.Draw(tex, Projectile.oldPos[i] + half - Main.screenPosition, null, GodDraw.Add(ghostCol, 0.42f * t), Projectile.oldRot[i], origin,
                    Projectile.scale * (0.76f + 0.14f * t), SpriteEffects.None, 0f);
            }
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(CosmicWarpColors.Gold, 0.5f), 0f, 0.58f);
            GodDraw.End();

            //8向轻量化轮廓描边,保留新贴图红蓝刃面细节
            Effect rimShader = CEEffectAssets.VDRimHalo?.Value;
            if (rimShader != null) {
                GraphicsDevice gd = Main.instance.GraphicsDevice;
                Main.spriteBatch.EnterShaderRegion(BlendState.Additive, rimShader);
                gd.Textures[1] = CEExtraAssets.TurbulentNoise ?? CEUtils.getExtraTex("TurbulentNoise");
                gd.SamplerStates[1] = SamplerState.LinearWrap;
                rimShader.Parameters["uTime"]?.SetValue(Main.GlobalTimeWrappedHourly);
                rimShader.Parameters["uOpacity"]?.SetValue(0.62f);
                rimShader.Parameters["uColor"]?.SetValue(CosmicWarpColors.Gold.ToVector3());
                rimShader.Parameters["uHotColor"]?.SetValue(CosmicWarpColors.PaleGold.ToVector3());
                rimShader.Parameters["uHeat"]?.SetValue(0.22f);
                rimShader.Parameters["uFlash"]?.SetValue(0.08f);
                rimShader.Parameters["uErode"]?.SetValue(0f);
                rimShader.Parameters["uNoiseScroll"]?.SetValue(Vector2.Zero);
                rimShader.Parameters["uRadialScroll"]?.SetValue(0f);
                rimShader.Parameters["uRadialMix"]?.SetValue(0f);
                rimShader.Parameters["uFrameCenter"]?.SetValue(new Vector2(0.5f));
                rimShader.Parameters["uImageSize"]?.SetValue(tex.Size());
                rimShader.CurrentTechnique.Passes[0].Apply();
                for (int i = 0; i < 8; i++) {
                    Vector2 off = (MathHelper.TwoPi * i / 8f).ToRotationVector2() * 2.1f;
                    Main.spriteBatch.Draw(tex, centerScreen + off, null, Color.White, Projectile.rotation, origin, Projectile.scale * 1.02f, SpriteEffects.None, 0f);
                }
                Main.spriteBatch.ExitShaderRegion();
                gd.Textures[1] = null;
            }
            else {
                GodDraw.BeginAdditive();
                for (int i = 0; i < 8; i++) {
                    Vector2 off = (MathHelper.TwoPi * i / 8f).ToRotationVector2() * 2f;
                    Main.spriteBatch.Draw(tex, centerScreen + off, null, GodDraw.Add(CosmicWarpColors.PaleGold, 0.62f), Projectile.rotation, origin, Projectile.scale * 1.03f, SpriteEffects.None, 0f);
                }
                GodDraw.End();
            }

            Main.spriteBatch.Draw(tex, centerScreen, null, Color.White, Projectile.rotation, origin, Projectile.scale, SpriteEffects.None, 0f);
            return false;
        }
    }

    /// <summary>分裂中心纯视觉边界波动黑洞,位于NPC图层之下,不造成伤害</summary>
    public class CosmicWarpCenterHole : ModProjectile
    {
        public override string Texture => CEUtils.WhiteTexPath;

        private const int Life = HubbleBlackHole.TotalUpdates / 2 + 6; //与双黑洞分裂聚合周期同步
        private const int OpenFrames = 10;
        private const int CloseFrames = 12;
        private const float MaxRadius = 118f; //px
        private const float QuadScale = 2.15f; //预留外扩涟漪淡出区

        private ref float Age => ref Projectile.localAI[0];

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 600;
        }

        public override void SetDefaults() {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = false;
            Projectile.hostile = false;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.hide = true;
            Projectile.timeLeft = Life;
        }

        public override bool ShouldUpdatePosition() => false;
        public override bool? CanDamage() => false;
        public override bool? CanCutTiles() => false;

        public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) {
            behindNPCs.Add(index);
        }

        public override void AI() {
            Age++;
        }

        public override bool PreDraw(ref Color lightColor) {
            float openIn = GodDraw.EaseOut(MathHelper.Clamp(Age / OpenFrames, 0f, 1f));
            float closeOut = MathHelper.Clamp((Life - Age) / CloseFrames, 0f, 1f);
            float open = openIn * closeOut;
            if (open <= 0.01f) {
                return false;
            }
            float opacity = MathHelper.Clamp(openIn * 1.15f, 0f, 1f) * closeOut;
            float time = Main.GlobalTimeWrappedHourly + Projectile.whoAmI * 0.37f;
            Effect shader = CEEffectAssets.CosmicWarpHorizon?.Value;
            if (shader != null) {
                Texture2D quad = CEExtraAssets.white ?? CEUtils.getExtraTex("white");
                Texture2D noise = CEExtraAssets.TurbulentNoise ?? CEUtils.getExtraTex("TurbulentNoise");
                GraphicsDevice gd = Main.instance.GraphicsDevice;
                Main.spriteBatch.EnterShaderRegion(BlendState.AlphaBlend, shader);
                gd.Textures[1] = noise;
                gd.SamplerStates[1] = SamplerState.LinearWrap;
                shader.Parameters["uLook"]?.SetValue(new Vector4(time, open, 0.075f, opacity));
                shader.Parameters["uRed"]?.SetValue(CosmicWarpColors.RedMain.ToVector3());
                shader.Parameters["uBlue"]?.SetValue(new Color(28, 86, 240).ToVector3());
                shader.Parameters["uCoreTint"]?.SetValue(new Vector3(0.08f, 0.02f, 0.14f));
                shader.CurrentTechnique.Passes[0].Apply();
                float size = MaxRadius * 2f * QuadScale;
                Main.spriteBatch.Draw(quad, Projectile.Center - Main.screenPosition, null, Color.White, 0f, quad.Size() / 2f, size / quad.Width, SpriteEffects.None, 0f);
                Main.spriteBatch.ExitShaderRegion();
                gd.Textures[1] = null;
                return false;
            }
            //着色器不可用时退回暗核与淡红蓝环
            Texture2D disc = GodDraw.Disc;
            float r = MaxRadius * open;
            Main.spriteBatch.Draw(disc, Projectile.Center - Main.screenPosition, null, Color.Black * (0.9f * opacity), 0f, disc.Size() / 2f, r * 2f / disc.Width, SpriteEffects.None, 0f);
            GodDraw.BeginAdditive();
            GodDraw.RingStrip(GodDraw.SoftLine, Projectile.Center, r, 4f, GodDraw.Add(CosmicWarpColors.BlueMain, 0.7f * opacity), 0f, MathHelper.TwoPi, 48);
            GodDraw.End();
            return false;
        }
    }

    /// <summary>
    /// 哈勃黑洞基类(哈勃蓝移/哈勃红移共用):箱子大小(36px),带同色太阳图腾边框与飞行尾迹
    /// 沿垂直方向旋出至半径24格轨道,疾速旋转180°后快速旋回分裂点聚合并消失,造成100%伤害/-1局部无敌帧,无命中特效
    /// 轨道旋转期间均匀向中心释放3颗彩虹辉星弹(60%);ai[0..1]=分裂中心,ai[2]=初始轨道角
    /// </summary>
    public abstract class HubbleBlackHole : ModProjectile
    {
        public override string Texture => CEUtils.WhiteTexPath;

        public const int BodySize = 36;                 //与原版箱子(32x32)相近
        public const float OrbitRadius = 24f * 16f;     //半径24格(384px)
        public const int OutUpdates = 28;               //2倍更新下14帧旋出至轨道
        public const int OrbitUpdates = 72;             //2倍更新下36帧疾速绕轨180°(弧轨无折角防穿模)
        public const int MergeUpdates = 28;             //2倍更新下14帧快速旋回聚合
        public const int TotalUpdates = OutUpdates + OrbitUpdates + MergeUpdates;
        public const float OutSweepRad = 0.55f;
        public const float MergeSweepRad = 0.75f;
        public const float SlashDamageMult = 0.75f;
        public const float RainbowStarDamageMult = 0.6f;
        public const int SpaceSlashCount = 10;
        private const int TrailLength = 60;

        private static readonly Vector2[] trailPts = new Vector2[TrailLength + 1];
        private static readonly int[] StarReleaseTicks = { 12, 36, 60 };

        protected abstract Color MainColor { get; }
        protected abstract Color HotColor { get; }
        protected abstract Color DeepColor { get; }
        protected abstract bool DrivesCenterSlashes { get; }

        private Vector2 SplitCenter => new(Projectile.ai[0], Projectile.ai[1]);
        private float StartAngle => Projectile.ai[2];
        private ref float Age => ref Projectile.localAI[0];

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 0;
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 900;
        }

        public override void SetDefaults() {
            Projectile.width = BodySize;
            Projectile.height = BodySize;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.extraUpdates = 1;
            Projectile.timeLeft = TotalUpdates + 12;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            int tick = (int)Age;
            Age++;

            float r;
            float angle;
            if (tick < OutUpdates) {
                float t = tick / (float)OutUpdates;
                r = OrbitRadius * GodDraw.EaseOut(t);
                angle = StartAngle + OutSweepRad * t;
            }
            else if (tick < OutUpdates + OrbitUpdates) {
                int ot = tick - OutUpdates;
                float t = ot / (float)OrbitUpdates;
                r = OrbitRadius;
                angle = StartAngle + OutSweepRad + MathHelper.Pi * t;
                //轨道期间均匀向中心释放3颗彩虹辉星弹
                if (Projectile.owner == Main.myPlayer) {
                    for (int i = 0; i < StarReleaseTicks.Length; i++) {
                        if (ot == StarReleaseTicks[i]) {
                            Vector2 toCenter = (SplitCenter - Projectile.Center).SafeNormalize(Vector2.UnitX);
                            float hue = ((DrivesCenterSlashes ? 0f : 0.5f) + i / 3f) % 1f;
                            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, toCenter * CosmicWarpRainbowStar.DriftLaunchSpeed,
                                ModContent.ProjectileType<CosmicWarpRainbowStar>(), (int)(Projectile.damage * RainbowStarDamageMult), Projectile.knockBack * 0.4f,
                                Projectile.owner, 0f, hue);
                        }
                    }
                }
            }
            else if (tick < TotalUpdates) {
                float t = (tick - OutUpdates - OrbitUpdates) / (float)MergeUpdates;
                r = OrbitRadius * (1f - t * t);
                angle = StartAngle + OutSweepRad + MathHelper.Pi + MergeSweepRad * t;
            }
            else {
                //聚合结束:由蓝移统一播一次双足翼龙怒气聚合音效
                if (DrivesCenterSlashes && !Main.dedServ) {
                    SoundEngine.PlaySound(SoundID.DD2_BetsysWrathShot with { Volume = 0.78f, Pitch = -0.18f, MaxInstances = 4 }, SplitCenter);
                }
                Projectile.Kill();
                return;
            }

            //分裂期间由蓝移均匀衍生10道随机红/深蓝边框空间斩切(每8次更新=每4帧一道)
            if (DrivesCenterSlashes && Projectile.owner == Main.myPlayer) {
                int slashIdx = (tick - 12) / 8;
                if (tick >= 12 && (tick - 12) % 8 == 0 && slashIdx >= 0 && slashIdx < SpaceSlashCount) {
                    float slashRot = Main.rand.NextFloat(MathHelper.TwoPi);
                    float chordOff = Main.rand.NextFloat(-CosmicWarpSpaceSlash.HitRadius * 0.35f, CosmicWarpSpaceSlash.HitRadius * 0.35f);
                    float borderBlue = Main.rand.NextBool() ? 1f : 0f;
                    Projectile.NewProjectile(Projectile.GetSource_FromThis(), SplitCenter, Vector2.Zero, ModContent.ProjectileType<CosmicWarpSpaceSlash>(),
                        (int)(Projectile.damage * SlashDamageMult), Projectile.knockBack * 0.5f, Projectile.owner, slashRot, chordOff, borderBlue);
                }
            }

            Vector2 nextPos = SplitCenter + angle.ToRotationVector2() * r;
            Projectile.velocity = nextPos - Projectile.Center;
            Projectile.Center = nextPos;
            Projectile.rotation += 0.07f;
            if (Projectile.FinalExtraUpdate()) {
                Lighting.AddLight(Projectile.Center, MainColor.ToVector3() * 1.25f);
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            float appear = MathHelper.Clamp(Age / 12f, 0f, 1f) * MathHelper.Clamp((TotalUpdates - Age) / 10f, 0f, 1f);
            if (appear <= 0.01f) {
                return false;
            }
            Vector2 half = Projectile.Size / 2f;
            int n = 0;
            trailPts[n++] = Projectile.Center;
            for (int i = 0; i < Projectile.oldPos.Length && n < trailPts.Length; i++) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    break;
                }
                trailPts[n++] = Projectile.oldPos[i] + half;
            }

            float time = Main.GlobalTimeWrappedHourly;
            //扩大后的三层弧轨尾迹与外光晕
            GodDraw.BeginAdditive();
            if (n >= 3) {
                ArraySegment<Vector2> seg = new(trailPts, 0, n);
                float scroll = time * 5.2f;
                GodDraw.Strip(GodDraw.SoftLine, seg, t => 22f * appear * (1f - t), t => GodDraw.Add(Color.Lerp(MainColor, DeepColor, t), 0.78f * appear * (1f - t)));
                GodDraw.Strip(GodDraw.FireStreak, seg, t => 22f * appear * (1f - t), t => GodDraw.Add(Color.Lerp(HotColor, MainColor, t), 0.72f * appear * (1f - t)), -scroll, 2.8f - scroll);
                GodDraw.Strip(GodDraw.SoftLine, seg, t => 8f * appear * (1f - t), t => GodDraw.Add(HotColor, 0.9f * appear * (1f - t)));
            }
            GodDraw.Centered(GodDraw.Glow, Projectile.Center, GodDraw.Add(MainColor, 0.78f * appear), 0f, 152f * appear / GodDraw.Glow.Width);
            GodDraw.Centered(GodDraw.Corona, Projectile.Center, GodDraw.Add(HotColor, 0.5f * appear), -Projectile.rotation * 0.9f, 102f * appear / GodDraw.Corona.Width);
            GodDraw.End();

            //高对比奇点吸积旋流,取代旧太阳图腾贴纸
            VoidSlimeNPC.DrawSwirl(Projectile.Center, 54f * appear, 0.36f, MainColor, HotColor, DrivesCenterSlashes ? 2.6f : -2.6f, appear);

            //纯黑事件视界核与锐利光子环/透镜环
            Texture2D disc = GodDraw.Disc;
            float coreDiam = 36f * appear;
            Main.spriteBatch.Draw(disc, Projectile.Center - Main.screenPosition, null, Color.Black * appear, 0f, disc.Size() / 2f, coreDiam / disc.Width, SpriteEffects.None, 0f);
            GodDraw.BeginAdditive();
            GodDraw.Centered(GodDraw.BloomRing, Projectile.Center, GodDraw.Add(MainColor, 0.85f * appear), Projectile.rotation, GodDraw.RingScale(31f * appear));
            GodDraw.RingStrip(GodDraw.SoftLine, Projectile.Center, 20f * appear, 3.6f * appear, GodDraw.Add(HotColor, 0.95f * appear), 0f, MathHelper.TwoPi, 36);
            GodDraw.RingStrip(GodDraw.SoftLine, Projectile.Center, 18.2f * appear, 1.5f * appear, GodDraw.Add(Color.White, 0.85f * appear), 0f, MathHelper.TwoPi, 36);
            GodDraw.Centered(GodDraw.ThinStar, Projectile.Center, GodDraw.Add(HotColor, 0.65f * appear), Projectile.rotation * 0.5f, new Vector2(0.85f, 0.22f) * appear);
            GodDraw.End();
            return false;
        }
    }

    /// <summary>哈勃蓝移:深蓝色轨道黑洞,兼负责在分裂中心衍生10道空间斩切与聚合音效</summary>
    public class HubbleBlueshift : HubbleBlackHole
    {
        protected override Color MainColor => CosmicWarpColors.BlueMain;
        protected override Color HotColor => CosmicWarpColors.BlueHot;
        protected override Color DeepColor => CosmicWarpColors.BlueDeep;
        protected override bool DrivesCenterSlashes => true;
    }

    /// <summary>哈勃红移:火红色轨道黑洞</summary>
    public class HubbleRedshift : HubbleBlackHole
    {
        protected override Color MainColor => CosmicWarpColors.RedMain;
        protected override Color HotColor => CosmicWarpColors.RedHot;
        protected override Color DeepColor => CosmicWarpColors.RedDeep;
        protected override bool DrivesCenterSlashes => false;
    }

    /// <summary>
    /// 寰宇折跃空间斩切:复用赐死神旨(PRT_DOracleSlash)同款斩击结构,外层金色边框+火红斩体+黑芯
    /// 75%面板伤害、-1局部无敌帧,伤害距分裂中心15格(240px)圆形范围内所有目标,无命中特效
    /// ai[0]=斩切倾角,ai[1]=垂向弦偏移
    /// </summary>
    public class CosmicWarpSpaceSlash : ModProjectile
    {
        public override string Texture => CEUtils.WhiteTexPath;

        public const float HitRadius = 15f * 16f;       //15格圆形伤害半径(240px)
        public const int Life = 10;
        public const int DamageFrames = 4;

        private float slashA = -1f;
        private float slashB = -1f;
        private float slashVel = 0.48f;
        private float slashScale;

        private ref float Age => ref Projectile.localAI[0];

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 640;
        }

        public override void SetDefaults() {
            Projectile.width = (int)(HitRadius * 2f);
            Projectile.height = (int)(HitRadius * 2f);
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.timeLeft = Life;
        }

        public override bool ShouldUpdatePosition() => false;

        public override void AI() {
            if (Age == 0f) {
                slashScale = Main.rand.NextFloat(206f, 256f);
            }
            Age++;
            //沿用 PRT_DOracleSlash 展开曲线
            slashA += slashVel;
            slashVel *= 0.88f;
            slashB = MathHelper.Lerp(slashB, slashA, 0.02f);
            Color lightCol = Projectile.ai[2] >= 0.5f ? CosmicWarpColors.BlueMain : CosmicWarpColors.RedMain;
            Lighting.AddLight(Projectile.Center, lightCol.ToVector3() * (0.85f * (1f - Age / Life)));
        }

        public override bool? CanDamage() => Age <= DamageFrames ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            return EGlobalProjectile.CircleIntersectsRectangle(Projectile.Center, HitRadius, targetHitbox);
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = PRTSharedAssets.LargeSpark?.Value;
            if (tex == null) {
                return false;
            }
            float rot = Projectile.ai[0];
            float chordOffset = Projectile.ai[1];
            Vector2 dir = rot.ToRotationVector2();
            Vector2 perp = new(-dir.Y, dir.X);
            float remaining = Life - Age;
            float widthFade = MathF.Min(1f, remaining / 6f);
            float s = slashScale <= 0f ? 231f : slashScale;
            Vector2 baseSize = new(widthFade * s / 720f * 0.34f, (slashA - slashB) * s / 720f);
            Vector2 origin = tex.Size() / 2f;
            Vector2 drawPos = Projectile.Center + perp * chordOffset + dir * (s * ((slashA + slashB) * 0.5f)) - Main.screenPosition;

            bool isBlue = Projectile.ai[2] >= 0.5f;
            Color borderColor = isBlue ? new Color(24, 68, 220) : CosmicWarpColors.RedMain;
            Color glowColor = isBlue ? CosmicWarpColors.BlueHot : CosmicWarpColors.RedHot;
            Color bodyColor = isBlue ? CosmicWarpColors.BlueDeep : CosmicWarpColors.RedDeep;

            //外层随机红/深蓝光晕边框
            GodDraw.BeginAdditive();
            Main.spriteBatch.Draw(tex, drawPos, null, GodDraw.Add(glowColor, 0.78f * widthFade), rot + MathHelper.PiOver2, origin, baseSize * new Vector2(1.52f, 1.06f), SpriteEffects.None, 0f);
            GodDraw.End();

            //实体边框(红或深蓝) + 深色斩体 + 暗芯
            Main.spriteBatch.UseBlendState(BlendState.NonPremultiplied, SamplerState.LinearClamp);
            Main.spriteBatch.Draw(tex, drawPos, null, borderColor * widthFade, rot + MathHelper.PiOver2, origin, baseSize * new Vector2(1.32f, 1.04f), SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(tex, drawPos, null, bodyColor * widthFade, rot + MathHelper.PiOver2, origin, baseSize, SpriteEffects.None, 0f);
            Main.spriteBatch.Draw(tex, drawPos, null, CosmicWarpColors.SlashCore * widthFade, rot + MathHelper.PiOver2, origin, baseSize * 0.55f, SpriteEffects.None, 0f);
            Main.spriteBatch.ExitShaderRegion();
            return false;
        }
    }

    /// <summary>
    /// 彩虹辉星弹:群星之祝星簇射弹的彩虹色换色版;无目标时极其缓慢漂移,索敌75格内目标并划出彩虹尾迹追踪
    /// 造成60%面板伤害并消失,唯一带原版星星吉他命中特效的射弹
    /// ai[0]=目标序号+1(主人端同步),ai[1]=初始色相(0..1)
    /// </summary>
    public class CosmicWarpRainbowStar : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.FairyQueenMagicItemShot;

        public const float DriftLaunchSpeed = 3.2f;
        public const float IdleDriftSpeed = 1.15f;      //无目标时极缓漂移(px/更新)
        public const float HomingSpeed = 24f;           //追踪速度(px/更新,2倍更新=48px/帧)
        public const float HomingLerp = 0.095f;
        public const float SeekRange = 75f * 16f;       //75格(1200px)
        public const int Life = 340;                    //更新数(约2.8秒)
        public const int DriftWarmup = 16;              //刚释放先向内缓漂8帧
        public const int Size = 28;
        private const int TrailLength = 22;
        private static readonly Vector2 FlareLong = new(0.22f, 2.1f);
        private static readonly Vector2 FlareShort = new(0.22f, 0.85f);
        private static readonly Vector2[] ribbonPts = new Vector2[TrailLength + 1];

        private NPC Target {
            get {
                int idx = (int)Projectile.ai[0] - 1;
                if (idx < 0 || idx >= Main.maxNPCs) {
                    return null;
                }
                NPC npc = Main.npc[idx];
                return npc.active && npc.CanBeChasedBy(Projectile) && Projectile.Distance(npc.Center) <= SeekRange ? npc : null;
            }
        }

        private float CurrentHue => (Projectile.ai[1] + Main.GlobalTimeWrappedHourly * 0.75f) % 1f;
        private Color CurrentColor => Main.hslToRgb(CurrentHue, 1f, 0.62f);

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = TrailLength;
            ProjectileID.Sets.TrailingMode[Type] = 2;
        }

        public override void SetDefaults() {
            Projectile.width = Size;
            Projectile.height = Size;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = 1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.extraUpdates = 1;
            Projectile.timeLeft = Life;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 20;
        }

        public override void AI() {
            Projectile.localAI[0]++;
            float age = Projectile.localAI[0];

            if (Projectile.owner == Main.myPlayer) {
                Retarget();
            }

            NPC target = Target;
            if (age <= DriftWarmup) {
                Projectile.velocity *= 0.94f;
            }
            else if (target != null) {
                Vector2 desired = Projectile.DirectionTo(target.Center) * HomingSpeed;
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, HomingLerp);
            }
            else {
                //附近无目标时极缓慢漂移
                Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitY).RotatedBy(MathF.Sin(age * 0.06f + Projectile.ai[1] * MathHelper.TwoPi) * 0.015f);
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, dir * IdleDriftSpeed, 0.08f);
            }

            Projectile.Opacity = Utils.GetLerpValue(0f, 16f, age, true) * Utils.GetLerpValue(0f, 24f, Projectile.timeLeft, true);
            if (Projectile.velocity.LengthSquared() > 0.01f) {
                Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
            }
            Lighting.AddLight(Projectile.Center, CurrentColor.ToVector3() * (0.65f * Projectile.Opacity));
        }

        private void Retarget() {
            NPC current = Target;
            if (current != null) {
                return;
            }
            NPC found = CEUtils.FindTarget_HomingProj(Projectile, Projectile.Center, SeekRange);
            float next = found == null ? 0f : found.whoAmI + 1;
            if (next != Projectile.ai[0]) {
                Projectile.ai[0] = next;
                Projectile.netUpdate = true;
            }
        }

        //高速追踪时按步长线段扫防跳过小体型目标
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) {
            if (projHitbox.Intersects(targetHitbox)) {
                return true;
            }
            float point = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center - Projectile.velocity, Projectile.Center, Size, ref point);
        }

        public override void OnKill(int timeLeft) {
            if (Main.dedServ || timeLeft <= 0) {
                return;
            }
            //仅彩虹辉星弹使用原版星星吉他命中特效
            ParticleOrchestrator.RequestParticleSpawn(clientOnly: true, ParticleOrchestraType.StellarTune, new ParticleOrchestraSettings {
                PositionInWorld = Projectile.Center,
            });
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Vector2 origin = tex.Size() / 2f;
            float fade = Projectile.Opacity;
            if (fade <= 0.01f) {
                return false;
            }
            float baseHue = CurrentHue;
            Color tint = Main.hslToRgb(baseHue, 1f, 0.62f);
            Vector2 half = Projectile.Size * 0.5f;

            //彩虹色流光尾迹
            int n = 0;
            ribbonPts[n++] = Projectile.Center;
            for (int i = 0; i < TrailLength && n < ribbonPts.Length; i++) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    break;
                }
                ribbonPts[n++] = Projectile.oldPos[i] + half;
            }
            if (n >= 3) {
                ArraySegment<Vector2> seg = new(ribbonPts, 0, n);
                GodDraw.BeginAdditive();
                GodDraw.Strip(GodDraw.SoftLine, seg, t => 14f * (1f - t) * fade,
                    t => GodDraw.Add(Main.hslToRgb((baseHue + t * 0.65f) % 1f, 1f, 0.58f), 0.85f * (1f - t) * fade));
                GodDraw.Strip(GodDraw.SoftLine, seg, t => 5f * (1f - t) * fade,
                    t => GodDraw.Add(Color.Lerp(Color.White, Main.hslToRgb((baseHue + t * 0.65f) % 1f, 1f, 0.72f), t), 0.9f * (1f - t) * fade));
                GodDraw.End();
            }

            Vector2 offset = half - Main.screenPosition + new Vector2(0f, Projectile.gfxOffY);
            for (int i = TrailLength - 1; i >= 1; i -= 2) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = i / (float)TrailLength;
                Color c = Main.hslToRgb((baseHue + t * 0.65f) % 1f, 1f, 0.65f) * ((1f - t) * 0.7f * fade);
                c.A /= 2;
                Main.EntitySpriteDraw(tex, Projectile.oldPos[i] + offset, null, c, Projectile.oldRot[i], origin, Projectile.scale * MathHelper.Lerp(0.95f, 0.55f, t), SpriteEffects.None);
            }

            Vector2 head = Projectile.Center - Main.screenPosition + new Vector2(0f, Projectile.gfxOffY);
            Main.EntitySpriteDraw(tex, head, null, tint * fade, Projectile.rotation, origin, Projectile.scale * 0.95f, SpriteEffects.None);
            Color core = Color.White with { A = 0 };
            Main.EntitySpriteDraw(tex, head, null, core * (0.7f * fade), Projectile.rotation, origin, Projectile.scale * 0.52f, SpriteEffects.None);

            Texture2D flare = TextureAssets.Extra[ExtrasID.SharpTears].Value;
            Vector2 flareOrigin = flare.Size() / 2f;
            float pulse = fade * (0.85f + 0.18f * MathF.Cos(Main.GlobalTimeWrappedHourly * 18f + Projectile.whoAmI));
            Color glow = tint with { A = 0 };
            Main.EntitySpriteDraw(flare, head, null, glow * pulse, MathHelper.PiOver2, flareOrigin, FlareLong * pulse, SpriteEffects.None);
            Main.EntitySpriteDraw(flare, head, null, glow * pulse, 0f, flareOrigin, FlareShort * pulse, SpriteEffects.None);
            Main.EntitySpriteDraw(flare, head, null, core * (0.55f * pulse), MathHelper.PiOver2, flareOrigin, FlareLong * (0.55f * pulse), SpriteEffects.None);
            Main.EntitySpriteDraw(flare, head, null, core * (0.55f * pulse), 0f, flareOrigin, FlareShort * (0.55f * pulse), SpriteEffects.None);
            return false;
        }
    }
}
