using CalamityEntropy.Assets.Register;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Weapons.BossLoot.NoontideRapier
{
    //火球冷却挂玩家身上(松手不重置),仅本人端有效
    public class NoontideRapierPlayer : ModPlayer
    {
        public const int BoltInterval = 10;   //帧(约0.17秒,生成速率翻倍,不吃攻速)

        private int boltCooldown;

        public override void PostUpdate() {
            if (boltCooldown > 0)
                boltCooldown--;
        }

        public bool TryFireBolt() {
            if (boltCooldown > 0)
                return false;
            boltCooldown = BoltInterval;
            return true;
        }
    }

    /// <summary>手持亭午刺剑时以玩家头部为中心的太阳光环层,排在SafemanSun前全端绘制</summary>
    public class NoontideRapierSunLayer : PlayerDrawLayer
    {
        private const string TotemPath = "CalamityEntropy/Content/Items/Weapons/VoidSlime/CelestialSlimeStaff/CelestialSlimeStaffTotem";
        public const float HeadOffsetY = -14f;          //像素,相对玩家中心上移至头部中心
        public const float TotemScale = 1.45f;          //58x58放大至约84px
        public const float SpinSpeed = 0.45f;           //rad/秒,缓慢自转
        public const float PulseSpeed = 2.2f;           //rad/秒
        //tML打包不预乘PNG,AlphaBlend下A=0加法必须用自带RGB衰减的Glow,禁用平白RGB的Glow2
        public const float GlowScale = 0.68f;
        public const float GlowScalePulse = 0.08f;
        public const float GlowAlphaMin = 0.48f;
        public const float GlowAlphaMax = 0.66f;
        public const float CoreGlowScale = 0.38f;
        public const float CoreGlowAlphaMin = 0.45f;
        public const float CoreGlowAlphaMax = 0.65f;
        public const float BloomAlphaMin = 0.22f;
        public const float BloomAlphaMax = 0.38f;
        public const float HaloOffsetMin = 1.5f;        //像素,四向脉动泛光偏移
        public const float HaloOffsetMax = 3.5f;
        public static readonly Color GlowGold = new(255, 180, 52, 0);
        public static readonly Color BloomGold = new(255, 190, 60, 0);
        public static readonly Color CoreWhiteGold = new(255, 248, 200, 0);

        public override Position GetDefaultPosition() => new BeforeParent(PlayerDrawLayers.SafemanSun);

        public override bool GetDefaultVisibility(PlayerDrawSet drawInfo) {
            Player p = drawInfo.drawPlayer;
            return !p.dead && !p.ghost && !p.invis && !drawInfo.hideEntirePlayer && drawInfo.shadow == 0f && !drawInfo.headOnlyRender && p.HeldItem != null && p.HeldItem.type == ModContent.ItemType<NoontideRapier>();
        }

        protected override void Draw(ref PlayerDrawSet drawInfo) {
            Player p = drawInfo.drawPlayer;
            Vector2 center = (drawInfo.Center + new Vector2(0f, HeadOffsetY * p.gravDir) - Main.screenPosition).Floor();
            float time = Main.GlobalTimeWrappedHourly;
            float wave = 0.5f + 0.5f * MathF.Sin(time * PulseSpeed);
            float rot = time * SpinSpeed * p.gravDir;
            float fade = 1f - drawInfo.shadow;
            Texture2D glow = CEExtraAssets.Glow;
            Texture2D totem = ModContent.Request<Texture2D>(TotemPath, AssetRequestMode.ImmediateLoad).Value;
            Vector2 totemOrigin = totem.Size() / 2f;

            if (glow != null) {
                Vector2 glowOrigin = glow.Size() / 2f;
                float glowScale = GlowScale * (1f + GlowScalePulse * wave);
                float glowAlpha = MathHelper.Lerp(GlowAlphaMin, GlowAlphaMax, wave) * fade;
                drawInfo.DrawDataCache.Add(new DrawData(glow, center, null, GlowGold * glowAlpha, 0f, glowOrigin, glowScale, SpriteEffects.None));
                float coreAlpha = MathHelper.Lerp(CoreGlowAlphaMin, CoreGlowAlphaMax, wave) * fade;
                drawInfo.DrawDataCache.Add(new DrawData(glow, center, null, CoreWhiteGold * coreAlpha, 0f, glowOrigin, CoreGlowScale * (1f + GlowScalePulse * 0.5f * wave), SpriteEffects.None));
            }

            Color bloomColor = BloomGold * (MathHelper.Lerp(BloomAlphaMin, BloomAlphaMax, wave) * fade);
            float haloOffset = MathHelper.Lerp(HaloOffsetMin, HaloOffsetMax, wave);
            for (int i = 0; i < 4; i++) {
                Vector2 off = (MathHelper.PiOver2 * i).ToRotationVector2() * haloOffset;
                drawInfo.DrawDataCache.Add(new DrawData(totem, center + off, null, bloomColor, rot, totemOrigin, TotemScale, SpriteEffects.None));
            }
            drawInfo.DrawDataCache.Add(new DrawData(totem, center, null, Color.White * fade, rot, totemOrigin, TotemScale, SpriteEffects.None));
            drawInfo.DrawDataCache.Add(new DrawData(totem, center, null, bloomColor, rot, totemOrigin, TotemScale * 1.08f, SpriteEffects.None));
            drawInfo.DrawDataCache.Add(new DrawData(totem, center, null, CoreWhiteGold * ((0.25f + 0.15f * wave) * fade), rot, totemOrigin, TotemScale, SpriteEffects.None));
        }
    }
}
