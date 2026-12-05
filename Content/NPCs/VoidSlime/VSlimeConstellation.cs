using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.VoidSlime
{
    /// <summary>
    /// 归墟法阵边上的十二星座,由服务器生成;ai[0] 星座序号(白羊到双鱼),ai[1] 虚空史莱姆的下标
    /// 位置每帧按本体的法阵角度推出,各端一致;血量 1.5 万 / 2 万 / 2.5 万,没有防御,不碰人
    /// 每座按黄道十二宫的星点与连线绘制;受击闪烁、连线随血量碎开,被击碎时放出白色雾气
    /// </summary>
    public class VSlimeConstellation : ModNPC
    {
        /// <summary>星图在世界里的半径,单位方框 [-1, 1] 乘它</summary>
        private const float ChartRadius = 110f;
        private const int HitFlashFrames = 12;

        /// <summary>星点:位置与亮度(1 为一等星)</summary>
        private readonly struct ChartStar
        {
            public readonly Vector2 Pos;
            public readonly float Mag;

            public ChartStar(float x, float y, float mag) {
                Pos = new Vector2(x, y);
                Mag = mag;
            }
        }

        private sealed class Chart
        {
            public ChartStar[] Stars;
            /// <summary>连线是星点下标对</summary>
            public int[] Lines;
        }

        //星点按实际星图的相对位置简化,y 朝下;每座一张拓扑,不是同一个光环加几颗小星
        private static readonly Chart[] Charts = {
            //白羊:娄宿三、娄宿一、娄宿二、天囷附近的 41 Ari 弯成一条折线
            new() { Stars = new[] { S(-0.8f, 0.35f, 0.6f), S(-0.52f, 0.18f, 0.8f), S(0.1f, -0.15f, 1f), S(0.75f, -0.45f, 0.6f) }, Lines = new[] { 0, 1, 1, 2, 2, 3 } },
            //金牛:毕宿五与毕星团的 V,两只牛角,昴星团一小簇
            new() { Stars = new[] { S(0.35f, 0.25f, 0.6f), S(0.05f, 0.12f, 1f), S(-0.4f, 0.1f, 0.6f), S(-0.82f, 0.02f, 0.7f), S(0.05f, -0.15f, 0.6f), S(-0.85f, -0.7f, 0.8f), S(0.72f, -0.48f, 0.5f), S(0.82f, -0.4f, 0.45f), S(0.76f, -0.36f, 0.45f), S(0.86f, -0.5f, 0.4f) },
                Lines = new[] { 0, 1, 1, 2, 2, 3, 0, 4, 4, 5 } },
            //双子:北河二北河三两颗头,两条平行的身体,中间一道手
            new() { Stars = new[] { S(-0.55f, -0.8f, 0.9f), S(-0.6f, -0.2f, 0.5f), S(-0.7f, 0.4f, 0.55f), S(-0.78f, 0.85f, 0.6f), S(-0.18f, -0.85f, 1f), S(-0.05f, -0.25f, 0.55f), S(0.15f, 0.35f, 0.6f), S(0.32f, 0.85f, 0.65f) },
                Lines = new[] { 0, 1, 1, 2, 2, 3, 4, 5, 5, 6, 6, 7, 1, 5, 0, 4 } },
            //巨蟹:倒 Y,鬼宿在中心
            new() { Stars = new[] { S(-0.15f, -0.8f, 0.55f), S(0f, -0.2f, 0.5f), S(0.05f, 0.3f, 0.6f), S(-0.55f, 0.75f, 0.6f), S(0.62f, 0.8f, 0.7f) }, Lines = new[] { 0, 1, 1, 2, 2, 3, 2, 4 } },
            //狮子:轩辕十四起的镰刀,接一个三角的身体与尾巴上的五帝座一
            new() { Stars = new[] { S(0.5f, 0.45f, 1f), S(0.45f, 0.05f, 0.55f), S(0.55f, -0.3f, 0.8f), S(0.78f, -0.52f, 0.55f), S(0.95f, -0.32f, 0.5f), S(-0.3f, -0.15f, 0.65f), S(-0.35f, 0.32f, 0.6f), S(-0.95f, 0.1f, 0.8f) },
                Lines = new[] { 0, 1, 1, 2, 2, 3, 3, 4, 2, 5, 5, 7, 7, 6, 6, 0, 5, 6 } },
            //处女:角宿一在下,身体斜着伸出两只手
            new() { Stars = new[] { S(-0.8f, -0.6f, 0.6f), S(-0.4f, -0.2f, 0.55f), S(-0.05f, 0f, 0.7f), S(0.3f, -0.35f, 0.6f), S(0.62f, -0.72f, 0.65f), S(0.2f, 0.85f, 1f), S(0.55f, 0.3f, 0.55f), S(0.9f, 0.5f, 0.5f) },
                Lines = new[] { 0, 1, 1, 2, 2, 3, 3, 4, 2, 5, 3, 6, 6, 5, 6, 7 } },
            //天秤:氐宿一、氐宿四、氐宿三围成的秤盘,下挂一颗
            new() { Stars = new[] { S(-0.5f, 0.3f, 0.8f), S(0.1f, -0.6f, 0.85f), S(0.62f, -0.15f, 0.6f), S(-0.62f, 0.8f, 0.6f), S(0.5f, 0.62f, 0.5f) }, Lines = new[] { 3, 0, 0, 1, 1, 2, 2, 0, 2, 4 } },
            //天蝎:头上一道弧,心宿二,身体拖成卷尾,尾针翘起
            new() { Stars = new[] { S(-0.9f, -0.72f, 0.55f), S(-0.86f, -0.42f, 0.7f), S(-0.76f, -0.16f, 0.6f), S(-0.42f, -0.05f, 1f), S(-0.2f, 0.15f, 0.55f), S(0f, 0.35f, 0.55f), S(0.1f, 0.6f, 0.6f), S(0.32f, 0.82f, 0.6f), S(0.58f, 0.86f, 0.65f), S(0.82f, 0.7f, 0.7f), S(0.86f, 0.44f, 0.85f) },
                Lines = new[] { 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10 } },
            //射手:南斗的茶壶,壶嘴朝左,壶盖在上
            new() { Stars = new[] { S(-0.5f, 0.4f, 0.75f), S(-0.18f, 0.52f, 0.7f), S(0.25f, 0.45f, 0.8f), S(0.32f, 0.05f, 0.65f), S(-0.08f, -0.08f, 0.6f), S(-0.45f, 0f, 0.75f), S(0f, -0.48f, 0.6f), S(-0.88f, 0.2f, 0.6f), S(0.72f, 0.1f, 0.55f), S(0.7f, 0.5f, 0.55f) },
                Lines = new[] { 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 0, 4, 6, 6, 3, 5, 7, 7, 0, 3, 8, 8, 9, 9, 2 } },
            //摩羯:一条首尾相接的船形
            new() { Stars = new[] { S(-0.85f, -0.35f, 0.75f), S(-0.6f, 0f, 0.55f), S(-0.2f, 0.45f, 0.6f), S(0.3f, 0.55f, 0.55f), S(0.8f, 0.2f, 0.65f), S(0.86f, -0.22f, 0.8f), S(0.3f, -0.15f, 0.5f), S(-0.2f, -0.28f, 0.5f) },
                Lines = new[] { 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 0 } },
            //水瓶:水罐与一道折下来的水流
            new() { Stars = new[] { S(-0.8f, -0.6f, 0.6f), S(-0.4f, -0.45f, 0.75f), S(-0.05f, -0.55f, 0.75f), S(0.2f, -0.25f, 0.55f), S(0.05f, 0.15f, 0.55f), S(0.4f, 0.4f, 0.55f), S(0.72f, 0.85f, 0.65f), S(-0.3f, 0.3f, 0.5f), S(-0.62f, 0.66f, 0.55f) },
                Lines = new[] { 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 4, 7, 7, 8 } },
            //双鱼:外屏七的结,两条细线各拖一条鱼,西边那条带一圈环
            new() { Stars = new[] { S(0f, 0.85f, 0.7f), S(-0.3f, 0.4f, 0.5f), S(-0.55f, 0f, 0.5f), S(-0.75f, -0.45f, 0.55f), S(-0.88f, -0.72f, 0.5f), S(-0.64f, -0.88f, 0.5f), S(-0.52f, -0.66f, 0.5f), S(0.36f, 0.55f, 0.5f), S(0.7f, 0.3f, 0.55f), S(0.9f, 0.1f, 0.6f), S(0.95f, -0.2f, 0.5f), S(0.72f, -0.26f, 0.5f) },
                Lines = new[] { 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 3, 0, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11, 8 } },
        };

        private static ChartStar S(float x, float y, float mag) => new(x, y, mag);

        private int Sign => Math.Clamp((int)NPC.ai[0], 0, Charts.Length - 1);
        private int hitFlash;

        public override string Texture => CEUtils.WhiteTexPath;

        public override void SetStaticDefaults() {
            NPCID.Sets.NPCBestiaryDrawOffset[Type] = new NPCID.Sets.NPCBestiaryDrawModifiers() { Hide = true };
            NPCID.Sets.ImmuneToRegularBuffs[Type] = true;
            NPCID.Sets.CantTakeLunchMoney[Type] = true;
            //位置各端按法阵角度直接写,原版 netOffset 平滑只会叠出抖动
            NPCID.Sets.NoMultiplayerSmoothingByType[Type] = true;
        }

        public override void SetDefaults() {
            NPC.width = 200;
            NPC.height = 200;
            NPC.lifeMax = VSlimeDirector.ConstellationLifeNormal;
            NPC.damage = 0;
            NPC.defense = 0;
            NPC.knockBackResist = 0f;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.aiStyle = -1;
            NPC.npcSlots = 0f;
            NPC.netAlways = true;
            NPC.value = 0f;
            NPC.HitSound = SoundID.NPCHit5;
            NPC.DeathSound = SoundID.Shatter;
        }

        public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment) {
            if (Main.GameModeInfo.IsJourneyMode) {
                return;
            }
            int life = Main.masterMode ? VSlimeDirector.ConstellationLifeMaster : Main.expertMode ? VSlimeDirector.ConstellationLifeExpert : VSlimeDirector.ConstellationLifeNormal;
            NPC.lifeMax = (int)Math.Round(life * balance * bossAdjustment);
        }

        public override bool CheckActive() => false;

        public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;

        public override void AI() {
            NPC boss = Owner();
            if (boss == null || boss.ModNPC is not VoidSlime slime || slime.Context == null || slime.Phase != VSlimeForm.Maelstrom) {
                if (!Main.dedServ) {
                    Mist(18);
                }
                NPC.active = false;
                return;
            }
            //位置由本体的法阵角度推出,各端一致;直接写位置,速度只给绘制拖尾用
            Vector2 at = VoidSlime.CirclePoint(boss.Center, slime.Context.CircleAngle, Sign, VSlimeDirector.CircleRadius);
            NPC.velocity = Vector2.Zero;
            NPC.Center = at;
            NPC.timeLeft = 2;
            if (hitFlash > 0) {
                hitFlash--;
            }
            Lighting.AddLight(NPC.Center, 0.5f, 0.45f, 0.8f);
        }

        private NPC Owner() {
            int index = (int)NPC.ai[1];
            if (index < 0 || index >= Main.maxNPCs) {
                return null;
            }
            NPC npc = Main.npc[index];
            return npc.active ? npc : null;
        }

        public override void HitEffect(NPC.HitInfo hit) {
            if (Main.dedServ) {
                return;
            }
            hitFlash = HitFlashFrames;
            for (int i = 0; i < 3; i++) {
                Dust d = Dust.NewDustPerfect(NPC.Center + Main.rand.NextVector2Circular(ChartRadius, ChartRadius), DustID.GemDiamond, Main.rand.NextVector2Circular(3f, 3f), 0, default, 1.1f);
                d.noGravity = true;
            }
            if (NPC.life <= 0) {
                Mist(36);
                VSlimeVfx.Burst(NPC.Center, 2.5f, Color.White, VSlimeVfx.StarCore);
                SoundEngine.PlaySound(SoundID.Item9 with { Volume = 0.8f, Pitch = -0.3f, MaxInstances = 4 }, NPC.Center);
            }
        }

        /// <summary>白色雾气:真 alpha 的白烟向四周翻开,带几点亮星屑</summary>
        private void Mist(int count) {
            for (int i = 0; i < count; i++) {
                Vector2 pos = NPC.Center + Main.rand.NextVector2Circular(ChartRadius * 0.8f, ChartRadius * 0.8f);
                Vector2 vel = (pos - NPC.Center) * 0.03f + Main.rand.NextVector2Circular(1.6f, 1.6f);
                PRTLoader.NewParticle<PRT_HeavySmokeCal>(pos, vel, new Color(236, 238, 250), Main.rand.NextFloat(1.1f, 1.9f))
                    .Configure(0.55f, Main.rand.Next(50, 80), Main.rand.NextFloat(-0.03f, 0.03f));
            }
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
            if (NPC.IsABestiaryIconDummy) {
                return false;
            }
            Chart chart = Charts[Sign];
            Vector2 center = NPC.Center;
            float time = Main.GlobalTimeWrappedHourly;
            float life = NPC.life / (float)Math.Max(1, NPC.lifeMax);
            float flash = hitFlash / (float)HitFlashFrames;
            //受击时整张星图抖一下
            Vector2 jitter = flash > 0f ? Main.rand.NextVector2Circular(3f, 3f) * flash : Vector2.Zero;

            GodDraw.BeginAdditive();
            GodDraw.Centered(GodDraw.Glow, center, GodDraw.Add(VSlimeVfx.VoidPurple, 0.35f), 0f, ChartRadius * 3.2f / GodDraw.Glow.Width);
            GodDraw.RingStrip(GodDraw.SoftLine, center, ChartRadius * 1.08f, 1.5f, GodDraw.Add(VSlimeVfx.Lavender, 0.4f + 0.4f * flash), time * 0.2f, MathHelper.TwoPi, 48);
            //连线:血量越低,线越短越碎,从中间断开
            for (int i = 0; i + 1 < chart.Lines.Length; i += 2) {
                Vector2 a = center + jitter + chart.Stars[chart.Lines[i]].Pos * ChartRadius;
                Vector2 b = center + jitter + chart.Stars[chart.Lines[i + 1]].Pos * ChartRadius;
                float keep = MathHelper.Clamp(life * 1.2f - 0.1f * (i % 3), 0.15f, 1f);
                Vector2 mid = (a + b) * 0.5f;
                Color line = GodDraw.Add(Color.Lerp(VSlimeVfx.Lavender, Color.White, flash), 0.65f + 0.35f * flash);
                GodDraw.Line(a, Vector2.Lerp(a, mid, keep), 2.2f, line, 0.05f);
                GodDraw.Line(b, Vector2.Lerp(b, mid, keep), 2.2f, line, 0.05f);
            }
            //星点:一等星大而带十字芒,随时间各自闪烁
            for (int i = 0; i < chart.Stars.Length; i++) {
                ChartStar star = chart.Stars[i];
                Vector2 pos = center + jitter + star.Pos * ChartRadius;
                float twinkle = 0.75f + 0.25f * MathF.Sin(time * 3f + i * 1.9f + Sign);
                float size = 0.12f + 0.2f * star.Mag;
                GodDraw.Centered(GodDraw.Glow, pos, GodDraw.Add(VSlimeVfx.StarGold, 0.45f * star.Mag * twinkle), 0f, size * 0.9f);
                GodDraw.Centered(GodDraw.ThinStar, pos, GodDraw.Add(Color.White, (0.8f + flash) * twinkle), 0f, size);
            }
            GodDraw.End();
            return false;
        }
    }
}
