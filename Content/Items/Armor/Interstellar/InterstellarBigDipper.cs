using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault;
using InnoVault.PRT;
using InnoVault.Vectors;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Armor.Interstellar
{
    /// <summary>召唤师套的北斗星域增益:拥有者端没有星座就召出一个;星座与领域在 <see cref="InterstellarBigDipper"/></summary>
    public class BigDipperDomain : ModBuff
    {
        public override void SetStaticDefaults() {
            Main.buffNoTimeDisplay[Type] = true;
            Main.buffNoSave[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex) {
            int type = ModContent.ProjectileType<InterstellarBigDipper>();
            if (player.whoAmI == Main.myPlayer && player.ownedProjectileCounts[type] <= 0) {
                Projectile.NewProjectile(player.GetSource_Buff(buffIndex), player.Center, Vector2.Zero, type, 0, 0f, player.whoAmI);
            }
        }
    }

    /// <summary>
    /// 北斗星座与北斗星域:星座竖在拥有者身后;拥有者造成召唤伤害后以他为中心展开半径 40 格的领域,每秒一跳打领域里生命上限超过 20 的敌人
    /// ai[0] 是领域剩余帧数,拥有者每帧从 <see cref="InterstellarArmorPlayer.DomainTimer"/> 写入,开启或别的端估值落后 <see cref="SyncSlack"/> 帧才补发,别的端在两次同步之间自己倒数
    /// 伤害只在跳点那一帧打开(localAI[0] 为 1),本地无敌 <see cref="HitCooldown"/> 帧挡住同一跳里的重复判定
    /// </summary>
    public class InterstellarBigDipper : ModProjectile
    {
        [VaultLoaden("CalamityEntropy/Assets/Effects/InterstellarDomain", AssetMode.Effects, "DomainPass")]
        private static Asset<Effect> domainFx;
        [VaultLoaden("CalamityEntropy/Assets/Extra/GradientNoise")]
        private static Asset<Texture2D> cloudTex;
        [VaultLoaden("CalamityEntropy/Assets/Extra/Noise_10")]
        private static Asset<Texture2D> wispTex;
        [VaultLoaden("CalamityEntropy/Assets/Extra/Glow")]
        private static Asset<Texture2D> glowTex;
        [VaultLoaden("CalamityEntropy/Assets/Extra/StarTexture_White")]
        private static Asset<Texture2D> flareTex;

        #region 调参旋钮
        public const float DomainRadius = 40 * 16f;
        public const int TickInterval = 60;
        public const int ExpandFrames = 24;
        public const int CollapseFrames = 22;
        public const int BaseDamage = 300;
        public const float SummonShare = 0.5f;          //召唤加成只吃一半
        public const int MinLifeMax = 20;               //生命上限超过这个才打
        public const int HitCooldown = 55;
        public const int SyncSlack = 60;
        public const float QuadScale = 1.1f;            //四边形半宽除以领域半径,与 InterstellarDomain.fx 的外缘余量对应
        public const float RingSpin = 0.05f;            //刻度环,弧度每秒
        public const int WaveFrames = 34;
        public const float WaveAlpha = 0.5f;
        public const int MaxStrikes = 18;               //每跳最多画这么多条连线,伤害不受限
        public const int StrikeLife = 18;
        public const int StrikeReach = 3;               //连线射到目标用的帧数
        public const float StrikeWidth = 10f;           //像素
        public const float StrikeCoreWidth = 3.2f;
        //星座
        public const float FigureHeight = 132f;
        public const float BehindOffset = 46f;
        public const float LiftOffset = 60f;
        public const float FollowLerp = 0.22f;
        public const float MaxLag = 120f;
        public const float FlipLerp = 0.16f;
        public const int AppearFrames = 4;              //逐颗亮起的间隔
        public const int AppearFade = 8;
        public const float LinkGap = 6f;                //连线离星星留的空,像素
        public static readonly Color FieldColor = new(140, 205, 255);
        public static readonly Color RimColor = new(200, 235, 255);
        public static readonly Color StarColor = new(240, 248, 255);
        public static readonly Color HaloColor = new(118, 172, 255);
        public static readonly Color LinkColor = new(150, 200, 255);
        #endregion

        //竖立的北斗七星,总高归一为 1,勺口朝上;依次为天枢 天璇 天玑 天权 玉衡 开阳 摇光
        private static readonly Vector2[] Figure = {
            new(0.0322f, -0.4540f), new(0.2334f, -0.3816f), new(0.1888f, -0.0714f), new(0.0130f, -0.0491f),
            new(-0.0939f, 0.1343f), new(-0.1931f, 0.2758f), new(-0.1803f, 0.5460f),
        };
        //按视星等折算的大小
        private static readonly float[] Brightness = { 0.99f, 0.81f, 0.79f, 0.51f, 1f, 0.86f, 0.97f };
        private static readonly int[] Links = { 0, 1, 1, 2, 2, 3, 3, 0, 3, 4, 4, 5, 5, 6 };
        private static readonly List<(float Distance, int Index)> scratch = new();

        private struct Strike
        {
            public int Npc;
            public int NpcType;
            public int Star;
            public Vector2 End;
            public int Age;
        }

        private readonly List<Strike> strikes = new();
        private readonly Vector2[] stars = new Vector2[7];
        private readonly Vector2[] segment = new Vector2[2];
        private VectorMesh mesh;
        private StrokeStyle linkStyle;
        private StrokeStyle strikeBody;
        private StrokeStyle strikeCore;
        private Vector2 anchor;
        private float flip;
        private int life;
        private int activeFrames;
        private int collapse;
        private int waveAge = -1;
        private int ticks;
        private int sentFrames;
        private uint sentAt;

        private bool Active => Projectile.ai[0] > 0f;

        public override string Texture => CEUtils.WhiteTexPath;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = (int)(DomainRadius * 2.4f);
        }

        public override void SetDefaults() {
            Projectile.width = Projectile.height = 16;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Generic;
            Projectile.penetrate = -1;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = HitCooldown;
            Projectile.netImportant = true;
            Projectile.hide = true;
            Projectile.timeLeft = 2;
        }

        public override bool ShouldUpdatePosition() => false;

        public override bool? CanCutTiles() => false;

        public override void AI() {
            Player owner = Main.player[Projectile.owner];
            if (!owner.active || owner.dead || owner.GetModPlayer<InterstellarArmorPlayer>().Set != InterstellarSetKind.Summon) {
                Projectile.Kill();
                return;
            }
            life++;
            if (life == 1 && Projectile.owner == Main.myPlayer && HasTwin()) {
                Projectile.Kill();
                return;
            }
            Projectile.timeLeft = 2;
            Projectile.Center = owner.Center;
            if (Projectile.owner == Main.myPlayer) {
                OwnerUpdate(owner);
            }
            else if (Projectile.ai[0] > 0f) {
                Projectile.ai[0]--;
            }
            bool tick = false;
            if (Active) {
                if (activeFrames == 0 && !Main.dedServ) {
                    OpenFX();
                }
                activeFrames++;
                collapse = 0;
                tick = activeFrames >= ExpandFrames && (activeFrames - ExpandFrames) % TickInterval == 0;
            }
            else if (activeFrames > 0) {
                activeFrames = 0;
                collapse = 1;
            }
            else if (collapse > 0 && collapse <= CollapseFrames) {
                collapse++;
            }
            Projectile.localAI[0] = tick ? 1f : 0f;
            if (tick) {
                waveAge = 0;
            }
            else if (waveAge >= 0 && ++waveAge > WaveFrames) {
                waveAge = -1;
            }
            if (Main.dedServ) {
                return;
            }
            UpdateFigure(owner);
            if (tick) {
                TickFX(owner);
            }
            UpdateStrikes();
            Lighting.AddLight(anchor, HaloColor.ToVector3() * (Active ? 0.45f : 0.28f));
        }

        private bool HasTwin() {
            foreach (Projectile p in Main.ActiveProjectiles) {
                if (p.type == Type && p.owner == Projectile.owner && p.whoAmI != Projectile.whoAmI) {
                    return true;
                }
            }
            return false;
        }

        private void OwnerUpdate(Player owner) {
            float before = Projectile.ai[0];
            int frames = owner.GetModPlayer<InterstellarArmorPlayer>().DomainTimer;
            Projectile.ai[0] = frames;
            float full = owner.GetTotalDamage(DamageClass.Summon).ApplyTo(BaseDamage);
            Projectile.damage = Math.Max(1, (int)(BaseDamage + (full - BaseDamage) * SummonShare));
            //别的端按上次同步的值自己倒数,开启或者差出 SyncSlack 帧才补发
            int estimate = Math.Max(0, sentFrames - (int)(Main.GameUpdateCount - sentAt));
            if (frames > 0 && (before <= 0f || frames - estimate > SyncSlack)) {
                Projectile.netUpdate = true;
                sentFrames = frames;
                sentAt = Main.GameUpdateCount;
            }
        }

        public override bool? CanDamage() => Projectile.localAI[0] == 1f ? null : false;

        //明确返回 true,别的弹幕留在目标身上的全局无敌帧就吞不掉这一跳;返回 true 也会绕过原版的友好 NPC 检查,所以这里自己排除
        public override bool? CanHitNPC(NPC target) {
            if (target.friendly || target.lifeMax <= MinLifeMax || !Main.player[Projectile.owner].CanNPCBeHitByPlayerOrPlayerProjectile(target, Projectile)) {
                return false;
            }
            return true;
        }

        //40 格的常驻光环,PvP 里不打玩家
        public override bool CanHitPvp(Player target) => false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => targetHitbox.Distance(Projectile.Center) <= DomainRadius;

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) {
            modifiers.DisableCrit();
            modifiers.Knockback *= 0f;
        }

        #region 表现
        private static float EaseOut(float t) => 1f - MathF.Pow(1f - t, 3f);

        private float Appear(int index) => Math.Clamp((life - index * AppearFrames) / (float)AppearFade, 0f, 1f);

        //领域开着时星座更亮,跳点那几帧再闪一下
        private float Power() {
            float power = Active || collapse > 0 ? 1f - 0.45f * Math.Clamp(collapse / (float)CollapseFrames, 0f, 1f) : 0.55f;
            if (waveAge >= 0) {
                power += 0.35f * Math.Max(0f, 1f - waveAge / 10f);
            }
            return power;
        }

        private void UpdateFigure(Player owner) {
            float facing = owner.direction;
            float grav = owner.gravDir;
            flip = life <= 1 ? facing : MathHelper.Lerp(flip, facing, FlipLerp);
            float bob = MathF.Sin(Main.GlobalTimeWrappedHourly * 1.6f) * 3f;
            Vector2 target = owner.Center + new Vector2(-flip * BehindOffset, (-LiftOffset + bob) * grav);
            anchor = life <= 1 ? target : Vector2.Lerp(anchor, target, FollowLerp);
            Vector2 lag = anchor - target;
            if (lag.Length() > MaxLag) {
                anchor = target + lag.SafeNormalize(Vector2.Zero) * MaxLag;
            }
            for (int k = 0; k < stars.Length; k++) {
                Vector2 local = Figure[k] * FigureHeight;
                stars[k] = anchor + new Vector2(local.X * flip, local.Y * grav);
            }
        }

        private void OpenFX() {
            CEUtils.PlaySound("soulshine", 0.75f, Projectile.Center, 2, 0.5f);
            for (int k = 0; k < stars.Length; k++) {
                PRTLoader.NewParticle<PRT_SparkleCal>(stars[k], Vector2.Zero, Color.White, 0.55f * Brightness[k]).Configure(FieldColor, 16, 0f, 2f);
            }
        }

        private void TickFX(Player owner) {
            ticks++;
            Vector2 center = owner.Center;
            scratch.Clear();
            foreach (NPC npc in Main.ActiveNPCs) {
                if (npc.friendly || npc.dontTakeDamage || npc.lifeMax <= MinLifeMax) {
                    continue;
                }
                float d = npc.Hitbox.Distance(center);
                if (d <= DomainRadius) {
                    scratch.Add((d, npc.whoAmI));
                }
            }
            if (scratch.Count == 0) {
                return;
            }
            scratch.Sort((a, b) => a.Distance.CompareTo(b.Distance));
            int count = Math.Min(MaxStrikes, scratch.Count);
            for (int i = 0; i < count; i++) {
                NPC npc = Main.npc[scratch[i].Index];
                strikes.Add(new Strike { Npc = npc.whoAmI, NpcType = npc.type, Star = (npc.whoAmI + ticks) % stars.Length, End = npc.Center });
                PRTLoader.NewParticle<PRT_SparkleCal>(npc.Center, Vector2.Zero, Color.White, 0.5f).Configure(FieldColor, 14, 0f, 2f);
                for (int j = 0; j < 3; j++) {
                    PRTLoader.NewParticle<PRT_GlowSparkCal>(npc.Center, Main.rand.NextVector2Unit() * Main.rand.NextFloat(2f, 5f), j == 0 ? Color.White : RimColor, Main.rand.NextFloat(0.012f, 0.018f))
                        .Configure(false, Main.rand.Next(10, 16), new Vector2(0.3f, 1.4f));
                }
            }
            CEUtils.PlaySound("LightHit", 1.45f, center, 2, 0.3f);
        }

        private void UpdateStrikes() {
            for (int i = strikes.Count - 1; i >= 0; i--) {
                Strike s = strikes[i];
                if (++s.Age > StrikeLife) {
                    strikes.RemoveAt(i);
                    continue;
                }
                NPC npc = Main.npc[s.Npc];
                if (npc.active && npc.type == s.NpcType) {
                    s.End = npc.Center;
                }
                strikes[i] = s;
            }
        }

        public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) {
            behindNPCs.Add(index);
        }

        public override bool PreDraw(ref Color lightColor) {
            if (life <= 0) {
                return false;
            }
            SpriteBatch sb = Main.spriteBatch;
            SpriteBatchState state = sb.Capture();
            if (!state.IsValid) {
                return false;
            }
            sb.End();
            try {
                DrawDomain(sb);
                DrawLines();
                DrawStars(sb);
            }
            finally {
                sb.Begin(in state);
            }
            return false;
        }

        //展开时从 15% 半径长到满;关掉时外扩 4% 并淡出
        private bool DomainShape(out float radius, out float alpha) {
            radius = 0f;
            alpha = 0f;
            if (activeFrames > 0) {
                float e = EaseOut(Math.Min(1f, activeFrames / (float)ExpandFrames));
                radius = DomainRadius * (0.15f + 0.85f * e);
                alpha = MathF.Pow(e, 0.7f);
            }
            else if (collapse > 0 && collapse <= CollapseFrames) {
                float c = collapse / (float)CollapseFrames;
                radius = DomainRadius * (1f + 0.04f * c);
                alpha = (1f - c) * (1f - c);
            }
            return alpha > 0.005f && radius > 8f;
        }

        private void DrawDomain(SpriteBatch sb) {
            Effect fx = domainFx?.Value;
            Texture2D cloud = cloudTex?.Value;
            Texture2D wisp = wispTex?.Value;
            if (fx == null || cloud == null || wisp == null || !DomainShape(out float radius, out float alpha)) {
                return;
            }
            float time = Main.GlobalTimeWrappedHourly;
            float wave = waveAge >= 0 ? waveAge / (float)WaveFrames : 0f;
            EffectParameterCollection p = fx.Parameters;
            p["uScale"]?.SetValue(QuadScale);
            p["uPixel"]?.SetValue(1f / (radius * Main.GameViewMatrix.Zoom.X));
            p["uTime"]?.SetValue(time);
            p["uSpin"]?.SetValue(new Vector2(MathF.Cos(time * RingSpin), MathF.Sin(time * RingSpin)));
            p["uWave"]?.SetValue(EaseOut(wave));
            p["uWaveAlpha"]?.SetValue(waveAge >= 0 ? WaveAlpha * MathF.Pow(1f - wave, 1.5f) : 0f);
            p["uGlow"]?.SetValue(waveAge >= 0 ? Math.Max(0f, 1f - waveAge / 10f) : 0f);
            p["uFieldColor"]?.SetValue(FieldColor.ToVector3());
            p["uRimColor"]?.SetValue(RimColor.ToVector3());
            p["uStarColor"]?.SetValue(StarColor.ToVector3());
            GraphicsDevice gd = Main.instance.GraphicsDevice;
            sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, fx, Main.GameViewMatrix.TransformationMatrix);
            try {
                gd.Textures[1] = cloud;
                gd.SamplerStates[1] = SamplerState.LinearWrap;
                gd.Textures[2] = wisp;
                gd.SamplerStates[2] = SamplerState.LinearWrap;
                sb.Draw(CEUtils.pixelTex, Projectile.Center - Main.screenPosition, null, Color.White * alpha, 0f, new Vector2(0.5f), radius * QuadScale * 2f, SpriteEffects.None, 0f);
            }
            finally {
                sb.End();
                gd.Textures[1] = null;
                gd.Textures[2] = null;
            }
        }

        //连线射到目标之前保持全亮,之后淡出
        private static float StrikeAlpha(int age) {
            if (age <= StrikeReach) {
                return 1f;
            }
            return MathF.Pow(Math.Max(0f, 1f - (age - StrikeReach) / (float)(StrikeLife - StrikeReach)), 1.4f);
        }

        //预乘颜色:keep 是保留的 alpha 比例,0 为纯加色
        private static Color Premul(Color c, float intensity, float keep) {
            Color r = c * intensity;
            return r with { A = (byte)(r.A * keep) };
        }

        //星座连线与跳点连线共用一张网格,SDF 软边,一次提交
        private void DrawLines() {
            mesh ??= new VectorMesh(128, 384);
            linkStyle ??= new StrokeStyle { Width = 2.2f, StartCap = LineCap.Round, EndCap = LineCap.Round };
            strikeBody ??= new StrokeStyle { StartCap = LineCap.Round, EndCap = LineCap.Round };
            strikeCore ??= strikeBody.Clone();
            mesh.Clear();
            float power = Power();
            float time = Main.GlobalTimeWrappedHourly;
            for (int i = 0; i < Links.Length; i += 2) {
                int a = Links[i];
                int b = Links[i + 1];
                float grow = Appear(Math.Max(a, b));
                Vector2 delta = stars[b] - stars[a];
                float len = delta.Length();
                if (grow <= 0f || len < LinkGap * 2.5f) {
                    continue;
                }
                Vector2 dir = delta / len;
                Vector2 from = stars[a] + dir * LinkGap;
                segment[0] = from;
                segment[1] = Vector2.Lerp(from, stars[b] - dir * LinkGap, grow);
                float shimmer = 0.85f + 0.15f * MathF.Sin(time * 1.3f + i * 0.9f);
                linkStyle.Color = Premul(LinkColor, 0.62f * power * shimmer, 0.45f);
                mesh.AppendStroke(segment, linkStyle);
            }
            foreach (Strike s in strikes) {
                float t = s.Age / (float)StrikeLife;
                float a = StrikeAlpha(s.Age);
                Vector2 from = stars[s.Star];
                segment[0] = from;
                segment[1] = Vector2.Lerp(from, s.End, Math.Min(1f, s.Age / (float)StrikeReach));
                strikeBody.Width = StrikeWidth * (1f - 0.6f * t);
                strikeBody.Color = Premul(FieldColor, 0.8f * a, 0.45f);
                mesh.AppendStroke(segment, strikeBody);
                strikeCore.Width = StrikeCoreWidth * (1f - 0.5f * t);
                strikeCore.Color = Premul(StarColor, a, 0f);
                mesh.AppendStroke(segment, strikeCore);
            }
            VectorRenderer.Draw(mesh, new VectorDrawOptions(VectorSpace.World) { Blend = BlendState.AlphaBlend, Antialias = 1.2f, Glow = 0.5f });
        }

        //星点:外晕与十字星芒 A = 0 加色,白芯保留 alpha,亮背景上也看得见
        private void DrawStars(SpriteBatch sb) {
            Texture2D glow = glowTex?.Value;
            Texture2D flare = flareTex?.Value;
            if (glow == null || flare == null) {
                return;
            }
            float power = Power();
            float time = Main.GlobalTimeWrappedHourly;
            Vector2 glowOrigin = glow.Size() / 2f;
            Vector2 flareOrigin = flare.Size() / 2f;
            sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, null, Main.GameViewMatrix.TransformationMatrix);
            try {
                for (int k = 0; k < stars.Length; k++) {
                    float appear = Appear(k);
                    if (appear <= 0f) {
                        continue;
                    }
                    float size = Brightness[k];
                    float twinkle = 0.84f + 0.16f * MathF.Sin(time * (2.1f + k * 0.37f) + k * 1.7f);
                    float a = appear * power * twinkle;
                    Vector2 pos = stars[k] - Main.screenPosition;
                    sb.Draw(glow, pos, null, Premul(HaloColor, 0.6f * a, 0f), 0f, glowOrigin, 0.17f * size * (0.8f + 0.2f * power), SpriteEffects.None, 0f);
                    sb.Draw(flare, pos, null, Premul(StarColor, 0.9f * a, 0f), 0f, flareOrigin, new Vector2(0.1f, 0.13f) * size * (0.7f + 0.3f * power) * twinkle, SpriteEffects.None, 0f);
                    sb.Draw(glow, pos, null, Premul(StarColor, 0.95f * appear, 0.8f), 0f, glowOrigin, 0.045f * size, SpriteEffects.None, 0f);
                }
                //连线打到的那一头亮一下,连线还没射到时不画
                foreach (Strike s in strikes) {
                    if (s.Age < StrikeReach) {
                        continue;
                    }
                    float a = StrikeAlpha(s.Age);
                    Vector2 pos = s.End - Main.screenPosition;
                    sb.Draw(glow, pos, null, Premul(HaloColor, 0.7f * a, 0f), 0f, glowOrigin, 0.2f, SpriteEffects.None, 0f);
                    sb.Draw(flare, pos, null, Premul(StarColor, a, 0f), 0f, flareOrigin, new Vector2(0.1f, 0.14f) * (0.6f + 0.4f * a), SpriteEffects.None, 0f);
                }
            }
            finally {
                sb.End();
            }
        }
        #endregion
    }
}
