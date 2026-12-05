using CalamityEntropy.Content.NPCs.SandseaDragon;
using CalamityEntropy.Content.NPCs.SandseaDragon.Core;
using CalamityEntropy.Content.NPCs.VoidDestroyer;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;

namespace CalamityEntropy.Content.Projectiles.SandseaDragon
{
    /// <summary>
    /// 沙漠幽魂诅咒:原版沙漠精灵灯的神灯烈焰(SpiritFlame)贴图放大成紫焰,飞到预定点或碰到玩家时炸开 7 格半径的紫色爆炸
    /// ai[0] / ai[1] 定点模式的落点,ai[2] 模式(ModeAimed 飞向落点,ModeFree 能量球胀爆放出的不定点诅咒,飞到寿命尽头才炸)
    /// localAI[0] 存活帧,localAI[2] 爆炸后的帧数,0 为还在飞
    /// 诅咒本体没有伤害,伤害只在爆炸的第 4 到 12 帧;到点与到时各端同帧自判,碰到玩家只由权威端判,
    /// 判定后把爆点写回 ai[0] / ai[1]、ai[2] 写成 ModeBlast 同步,各端在同一个点炸开
    /// 全部图层都在默认批次里画:暗底用 A 大于 0 的颜色,发光用 A 为 0 的颜色,不切批次
    /// </summary>
    public class SandseaSpiritCurse : SandseaHostileProjectile
    {
        public const float ModeAimed = 0f;
        public const float ModeFree = 1f;
        public const float ModeBlast = 2f;

        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.SpiritFlame;

        /// <summary>原版神灯烈焰 4 帧,每 5 帧换一帧</summary>
        private const int FrameCount = 4;
        private const int FrameTicks = 5;
        /// <summary>原版贴图 20x30,放大到 1.7 倍才读得出是 Boss 的弹幕</summary>
        private const float DrawScale = 1.7f;
        /// <summary>离任何玩家的判定盒不到这个距离就引爆</summary>
        private const float ProximityRadius = 20f;
        /// <summary>定点模式的寿命上限,飞不到也按时炸</summary>
        private const int AimedLifeCap = 240;
        /// <summary>落点标记圈在诅咒飞完这么多帧前开始浮现</summary>
        private const float MarkerLead = 40f;

        private bool Free => Projectile.ai[2] == ModeFree;
        /// <summary>落点标记只给飞行中的定点诅咒画</summary>
        private bool Aimed => Projectile.ai[2] == ModeAimed;
        private Vector2 Destination => new Vector2(Projectile.ai[0], Projectile.ai[1]);
        private float Age => Projectile.localAI[0];
        private ref float Blast => ref Projectile.localAI[2];
        private bool Detonated => Blast > 0f;

        public override void SetStaticDefaults() {
            Main.projFrames[Type] = FrameCount;
            ProjectileID.Sets.TrailCacheLength[Type] = 10;
            ProjectileID.Sets.TrailingMode[Type] = 2;
            ProjectileID.Sets.DrawScreenCheckFluff[Type] = 400;
        }

        public override void SetExtraDefaults() {
            Projectile.width = 24;
            Projectile.height = 24;
        }

        public override bool ShouldUpdatePosition() => !Detonated;

        public override void AI() {
            if (Projectile.localAI[1] == 0f) {
                Projectile.localAI[1] = 1f;
                Projectile.timeLeft = (Free ? SandseaDirector.BurstCurseLife : AimedLifeCap) + SandseaDirector.CurseBlastLife;
                if (!Free) {
                    SandseaVfx.Sound(SoundID.Item117 with { Volume = 0.45f, Pitch = 0.2f, PitchVariance = 0.15f, MaxInstances = 4 }, Projectile.Center);
                }
            }
            if (Detonated) {
                Blast++;
                Projectile.velocity = Vector2.Zero;
                return;
            }
            //权威端判定引爆的包到了:挪到同步的爆点再炸
            if (Projectile.ai[2] == ModeBlast) {
                Projectile.Center = new Vector2(Projectile.ai[0], Projectile.ai[1]);
                Detonate();
                return;
            }
            Projectile.localAI[0]++;
            if (++Projectile.frameCounter >= FrameTicks) {
                Projectile.frameCounter = 0;
                Projectile.frame = (Projectile.frame + 1) % FrameCount;
            }
            Projectile.rotation = Projectile.velocity.ToRotation() - MathHelper.PiOver2;

            bool arrive = !Free && Vector2.Distance(Projectile.Center, Destination) <= Projectile.velocity.Length();
            bool expire = Projectile.timeLeft <= SandseaDirector.CurseBlastLife;
            bool touch = Main.netMode != NetmodeID.MultiplayerClient && NearAnyPlayer();
            if (arrive) {
                Projectile.Center = Destination;
            }
            if (arrive || expire || touch) {
                if (Main.netMode == NetmodeID.Server) {
                    Projectile.ai[0] = Projectile.Center.X;
                    Projectile.ai[1] = Projectile.Center.Y;
                    Projectile.ai[2] = ModeBlast;
                    Projectile.netUpdate = true;
                }
                Detonate();
                return;
            }

            Lighting.AddLight(Projectile.Center, 0.5f, 0.2f, 0.8f);
            if (!Main.dedServ && Main.rand.NextBool(2)) {
                Dust d = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(8f, 8f), DustID.PurpleTorch, -Projectile.velocity * 0.25f, 100, default, Main.rand.NextFloat(1f, 1.5f));
                d.noGravity = true;
            }
        }

        private bool NearAnyPlayer() {
            foreach (Player player in Main.ActivePlayers) {
                if (!player.dead && CircleHits(Projectile.Center, ProximityRadius, player.Hitbox)) {
                    return true;
                }
            }
            return false;
        }

        /// <summary>引爆:停住,换成爆炸的寿命;爆炸体与碎焰各端自己放</summary>
        private void Detonate() {
            Blast = 1f;
            Projectile.velocity = Vector2.Zero;
            Projectile.timeLeft = SandseaDirector.CurseBlastLife;
            if (Main.dedServ) {
                return;
            }
            float radius = SandseaDirector.CurseBlastRadius;
            PRTLoader.NewParticle<PRT_VDVoidBlast>(Projectile.Center, Vector2.Zero, Color.White, radius)
                .Configure(SandseaDirector.CurseBlastLife - 8, 0.55f, SandseaVfx.CurseHot, SandseaVfx.Curse, SandseaVfx.CurseDeep);
            for (int i = 0; i < 14; i++) {
                Vector2 v = Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(4f, 11f);
                PRTLoader.NewParticle<PRT_SparkCal>(Projectile.Center, v, Color.Lerp(SandseaVfx.Curse, Color.White, Main.rand.NextFloat(0.4f)), Main.rand.NextFloat(0.5f, 0.9f))
                    .Configure(false, Main.rand.Next(18, 30));
            }
            for (int i = 0; i < 18; i++) {
                Dust d = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(radius * 0.5f, radius * 0.5f), DustID.PurpleTorch,
                    Main.rand.NextVector2Circular(5f, 5f), 80, default, Main.rand.NextFloat(1.4f, 2.2f));
                d.noGravity = true;
            }
            SandseaVfx.Sound(SoundID.Item14 with { Volume = 0.45f, Pitch = 0.3f, PitchVariance = 0.15f, MaxInstances = 4 }, Projectile.Center);
            SandseaVfx.Sound(SoundID.DD2_LightningAuraZap with { Volume = 0.4f, Pitch = 0.1f, MaxInstances = 3 }, Projectile.Center);
            SandseaVfx.Shake(Projectile.Center, 2f, 1400f);
        }

        public override bool? CanDamage() => Blast >= SandseaDirector.CurseBlastHitStart && Blast < SandseaDirector.CurseBlastHitEnd ? null : false;

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => CircleHits(Projectile.Center, SandseaDirector.CurseBlastRadius, targetHitbox);

        public override bool PreDraw(ref Color lightColor) {
            if (Detonated) {
                return false;
            }
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            int frameHeight = tex.Height / FrameCount;
            Rectangle frame = new Rectangle(0, Projectile.frame * frameHeight, tex.Width, frameHeight);
            Vector2 origin = new Vector2(tex.Width / 2f, frameHeight * 0.62f);
            float fade = MathHelper.Clamp(Age / 6f, 0f, 1f);
            Texture2D glow = CEUtils.getExtraTex("Glow");
            Vector2 center = Projectile.Center - Main.screenPosition;

            if (Aimed) {
                DrawMarker();
            }
            //暗底:真 alpha 的深紫,亮沙地与白天的天上都托得住紫焰
            Color deep = SandseaVfx.CurseDeep * (0.55f * fade);
            Main.EntitySpriteDraw(glow, center, null, deep, 0f, glow.Size() / 2f, 0.3f, SpriteEffects.None, 0);
            //拖尾:同一帧的焰体沿旧位置退淡,A 为 0 走加色
            for (int i = Projectile.oldPos.Length - 1; i > 0; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = 1f - i / (float)Projectile.oldPos.Length;
                Color trail = SandseaVfx.Curse * (0.55f * t * fade);
                trail.A = 0;
                Main.EntitySpriteDraw(tex, Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition, frame, trail, Projectile.oldRot[i], origin,
                    DrawScale * (0.55f + 0.45f * t), SpriteEffects.None, 0);
            }
            //焰体照原版的半加色:RGB 满、A 半
            Color body = new Color(255, 255, 255, 128) * fade;
            Main.EntitySpriteDraw(tex, center, frame, body, Projectile.rotation, origin, DrawScale, SpriteEffects.None, 0);
            Color core = SandseaVfx.CurseHot * (0.7f * fade);
            core.A = 0;
            Main.EntitySpriteDraw(glow, center, null, core, 0f, glow.Size() / 2f, 0.16f, SpriteEffects.None, 0);
            return false;
        }

        /// <summary>落点的爆炸范围圈,诅咒越近越清楚,预告指哪炸哪</summary>
        private void DrawMarker() {
            float speed = Math.Max(1f, Projectile.velocity.Length());
            float framesLeft = Vector2.Distance(Projectile.Center, Destination) / speed;
            float k = 1f - MathHelper.Clamp(framesLeft / MarkerLead, 0f, 1f);
            if (k <= 0.01f) {
                return;
            }
            Texture2D ring = CEUtils.getExtraTex("BloomRing");
            float scale = SandseaDirector.CurseBlastRadius * 2f / (ring.Width * 0.85f);
            Color c = SandseaVfx.Curse * (0.45f * k);
            c.A = 0;
            Main.EntitySpriteDraw(ring, Destination - Main.screenPosition, null, c, Age * 0.03f, ring.Size() / 2f, scale * (1.15f - 0.15f * k), SpriteEffects.None, 0);
        }
    }
}
