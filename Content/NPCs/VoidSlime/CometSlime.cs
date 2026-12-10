using CalamityEntropy.Common;
using CalamityEntropy.Content.Buffs;
using CalamityEntropy.Content.Items.Armor.Sunblaze;
using CalamityEntropy.Content.Items.VoidSlime;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.Projectiles.VoidSlime;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Achievements;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.VoidSlime
{
    /// <summary>
    /// 太空层稀有敌怪,受击后追击并每4秒齐射3发白色圣剑,命中附3秒烈阳灼烧
    /// ai[1]为攻击计时,各端同算,服务端开火时同步校正
    /// </summary>
    public class CometSlime : ModNPC
    {
        public const float SpawnWeight = 0.05f; //太空刷怪权重
        public const int LifeBase = 20000; //2万/4万/6万
        public const int ContactBase = 180; //180/360/540
        public const int SwordBase = 65; //弹幕基础伤害,实际130/260/390
        public const int BurnFrames = 180; //烈阳灼烧时长(帧)
        public const int FireInterval = 240; //开火间隔(帧)
        public const int FireTell = 30; //开火前发光预警(帧)
        public const int SwordCount = 3;
        public const float SwordSpread = 0.2f; //弧度
        public const float SwordSpeed = 6f; //px/帧
        private const float DriftSpeed = 1.5f;
        private const float ChaseSpeed = 2.6f;
        private const float BobSpeed = 0.6f;
        private const float BobRate = 0.045f;
        private const float Turn = 0.05f;

        private float Timer {
            get => NPC.ai[1];
            set => NPC.ai[1] = value;
        }
        private bool Provoked => NPC.life < NPC.lifeMax;

        public override void SetStaticDefaults() {
            Main.npcFrameCount[Type] = 2;
            NPCID.Sets.TrailCacheLength[Type] = 8;
            NPCID.Sets.TrailingMode[Type] = 1;
            int[] immune = {
                BuffID.OnFire, BuffID.OnFire3, BuffID.Frostburn, BuffID.Frostburn2, BuffID.CursedInferno, BuffID.ShadowFlame, BuffID.Poisoned,
                BuffID.Venom, BuffID.Daybreak, BuffID.DryadsWardDebuff, BuffID.BloodButcherer, BuffID.TentacleSpike, BuffID.BoneJavelin,
                BuffID.StardustMinionBleed, ModContent.BuffType<VoidFire>(), ModContent.BuffType<SunblazeBurn>(),
            };
            foreach (int buff in immune) {
                NPCID.Sets.SpecificDebuffImmunity[Type][buff] = true;
            }
        }

        public override void SetDefaults() {
            NPC.width = 36;
            NPC.height = 26;
            NPC.damage = ContactBase;
            NPC.defense = 0;
            NPC.lifeMax = LifeBase;
            NPC.knockBackResist = 0f;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.value = Item.buyPrice(gold: 2);
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
            NPC.aiStyle = -1;
        }

        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry) {
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[] {
                BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Biomes.Sky,
                new FlavorTextBestiaryInfoElement("Mods.CalamityEntropy.CometSlimeBestiary"),
            });
        }

        public override float SpawnChance(NPCSpawnInfo spawnInfo) {
            bool unlocked = EDownedBosses.downedVoidDestroyer && EDownedBosses.downedSunGoddess && EDownedBosses.downedStarmoonSage;
            return unlocked && spawnInfo.Player.ZoneSkyHeight ? SpawnWeight : 0f;
        }

        public override void ModifyNPCLoot(NPCLoot npcLoot) {
            int crown = ModContent.ItemType<StarCrown>();
            npcLoot.Add(ItemDropRule.ByCondition(new CometSlimeBeforeVoidSlime(), crown, 2));
            npcLoot.Add(ItemDropRule.ByCondition(new CometSlimeAfterVoidSlime(), crown, 10));
            npcLoot.Add(ItemDropRule.ByCondition(new CometSlimeAfterVoidSlime(), ModContent.ItemType<SupernovaGel>(), 1, 4, 6));
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo) {
            target.AddDebuffFixed(ModContent.BuffType<SunblazeBurn>(), BurnFrames);
        }

        public override void AI() {
            if (NPC.target < 0 || NPC.target >= Main.maxPlayers || !Main.player[NPC.target].active || Main.player[NPC.target].dead || Main.GameUpdateCount % 60 == 0) {
                NPC.TargetClosest(false);
            }
            Player target = Main.player[NPC.target];
            bool valid = target.active && !target.dead;
            float bob = MathF.Sin(Main.GameUpdateCount * BobRate + NPC.whoAmI * 1.7f) * BobSpeed;

            Vector2 want;
            if (Provoked && valid) {
                want = (target.Center - NPC.Center).SafeNormalize(Vector2.Zero) * ChaseSpeed + new Vector2(0f, bob);
                Timer++;
                if (Timer >= FireInterval) {
                    Timer = 0f;
                    Fire(target);
                }
            }
            else {
                float side = valid ? Math.Sign(target.Center.X - NPC.Center.X) : NPC.direction;
                if (side == 0f) {
                    side = NPC.direction == 0 ? 1 : NPC.direction;
                }
                NPC.direction = (int)side;
                want = new Vector2(side * DriftSpeed, bob);
                Timer = 0f;
            }
            NPC.velocity = Vector2.Lerp(NPC.velocity, want, Turn);
            NPC.spriteDirection = NPC.velocity.X >= 0f ? 1 : -1;
            NPC.rotation = NPC.velocity.X * 0.05f;
            Lighting.AddLight(NPC.Center, 0.35f, 0.5f, 0.8f);
        }

        /// <summary>扇形齐射三发圣剑(仅服务端生成,音效由弹幕出生时各端播放)</summary>
        private void Fire(Player target) {
            if (Main.netMode == NetmodeID.MultiplayerClient) {
                return;
            }
            float aim = (target.Center - NPC.Center).ToRotation();
            int type = ModContent.ProjectileType<CometSlimeSword>();
            for (int i = 0; i < SwordCount; i++) {
                float angle = aim + (i - (SwordCount - 1) * 0.5f) * SwordSpread;
                Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, angle.ToRotationVector2() * SwordSpeed, type, SwordBase, 0f, Main.myPlayer);
            }
            NPC.netUpdate = true;
        }

        public override void FindFrame(int frameHeight) {
            NPC.frameCounter++;
            if (NPC.frameCounter >= 10) {
                NPC.frameCounter = 0;
                NPC.frame.Y = (NPC.frame.Y + frameHeight) % (frameHeight * Main.npcFrameCount[Type]);
            }
        }

        /// <summary>绘制蓝白彗尾、柔光、本体与开火前30帧渐亮预警</summary>
        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
            Texture2D tex = TextureAssets.Npc[Type].Value;
            Rectangle frame = NPC.frame;
            Vector2 origin = frame.Size() / 2f;
            SpriteEffects flip = NPC.spriteDirection < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            float tell = Provoked ? GodDraw.Span(Timer, FireInterval - FireTell, FireInterval) : 0f;
            if (NPC.IsABestiaryIconDummy) {
                spriteBatch.Draw(tex, NPC.Center - screenPos, frame, Color.White, 0f, origin, NPC.scale, flip, 0f);
                return false;
            }
            GodDraw.BeginAdditive();
            for (int i = NPC.oldPos.Length - 1; i > 0; i--) {
                if (NPC.oldPos[i] == Vector2.Zero) {
                    continue;
                }
                float t = 1f - i / (float)NPC.oldPos.Length;
                spriteBatch.Draw(tex, NPC.oldPos[i] + NPC.Size / 2f - screenPos, frame, GodDraw.Add(new Color(140, 190, 255), 0.4f * t), NPC.rotation, origin, NPC.scale * (0.7f + 0.3f * t), flip, 0f);
            }
            GodDraw.Centered(GodDraw.Glow, NPC.Center, GodDraw.Add(new Color(120, 180, 255), 0.45f + 0.4f * tell), 0f, 0.35f + 0.15f * tell);
            GodDraw.End();
            Color body = Color.Lerp(drawColor, Color.White, 0.75f);
            spriteBatch.Draw(tex, NPC.Center - screenPos, frame, body, NPC.rotation, origin, NPC.scale, flip, 0f);
            if (tell > 0.01f) {
                GodDraw.BeginAdditive();
                spriteBatch.Draw(tex, NPC.Center - screenPos, frame, GodDraw.Add(Color.White, 0.6f * tell), NPC.rotation, origin, NPC.scale, flip, 0f);
                GodDraw.Centered(GodDraw.ThinStar, NPC.Center, GodDraw.Add(Color.White, tell), Main.GlobalTimeWrappedHourly * 2f, 0.25f + 0.2f * tell);
                GodDraw.End();
            }
            return false;
        }

        public override void HitEffect(NPC.HitInfo hit) {
            int count = NPC.life <= 0 ? 24 : 5;
            for (int i = 0; i < count; i++) {
                Dust dust = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.IceTorch, hit.HitDirection * 1.5f, -1f, 0, default, 1.3f);
                dust.noGravity = true;
            }
            if (NPC.life <= 0) {
                SoundEngine.PlaySound(SoundID.Item9 with { Volume = 0.7f, Pitch = 0.3f }, NPC.Center);
            }
        }

        /// <summary>虚空史莱姆还没被击败过</summary>
        private class CometSlimeBeforeVoidSlime : IItemDropRuleCondition, IProvideItemConditionDescription
        {
            public bool CanDrop(DropAttemptInfo info) => !EDownedBosses.downedVoidSlime;
            public bool CanShowItemDropInUI() => true;
            public string GetConditionDescription() => null;
        }

        /// <summary>虚空史莱姆已被击败过</summary>
        private class CometSlimeAfterVoidSlime : IItemDropRuleCondition, IProvideItemConditionDescription
        {
            public bool CanDrop(DropAttemptInfo info) => EDownedBosses.downedVoidSlime;
            public bool CanShowItemDropInUI() => true;
            public string GetConditionDescription() => null;
        }
    }

    /// <summary>摘星者:击败虚空史莱姆</summary>
    public class StarPickerAchievement : ModAchievement
    {
        public override string TextureName => "CalamityEntropy/Content/Items/VoidSlime/StarPickerAchievement";

        public override void SetStaticDefaults() {
            Achievement.SetCategory(AchievementCategory.Slayer);
            AddNPCKilledCondition(ModContent.NPCType<VoidSlime>());
        }
    }
}
