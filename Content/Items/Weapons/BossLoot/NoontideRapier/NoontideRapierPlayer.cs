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

    /// <summary>手持亭午刺剑身后的太阳符号层,排在SafemanSun前全端绘制</summary>
    public class NoontideRapierSunLayer : PlayerDrawLayer
    {
        private const string TotemPath = "CalamityEntropy/Content/Items/Weapons/VoidSlime/CelestialSlimeStaff/CelestialSlimeStaffTotem";
        //太阳符号图原尺寸58x58绘制,不放大
        public const float TotemScale = 1f;
        public const float PulseSpeed = 2.2f;           //rad/秒
        //tML打包不预乘PNG,AlphaBlend下A=0加法必须用自带RGB衰减的Glow,禁用平白RGB的Glow2
        public const float GlowScale = 0.42f;
        public const float GlowScalePulse = 0.06f;
        public const float GlowAlphaMin = 0.34f;
        public const float GlowAlphaMax = 0.44f;
        public const float BloomAlphaMin = 0.08f;
        public const float BloomAlphaMax = 0.2f;
        public static readonly Color GlowGold = new(255, 180, 52, 0);
        public static readonly Color BloomGold = new(255, 190, 60, 0);

        public override Position GetDefaultPosition() => new BeforeParent(PlayerDrawLayers.SafemanSun);

        public override bool GetDefaultVisibility(PlayerDrawSet drawInfo) {
            Player p = drawInfo.drawPlayer;
            return !p.dead && !p.ghost && !p.invis && !drawInfo.hideEntirePlayer && drawInfo.shadow == 0f && !drawInfo.headOnlyRender && p.HeldItem != null && p.HeldItem.type == ModContent.ItemType<NoontideRapier>();
        }

        protected override void Draw(ref PlayerDrawSet drawInfo) {
            Vector2 center = (drawInfo.Center - Main.screenPosition).Floor();
            float wave = 0.5f + 0.5f * MathF.Sin(Main.GlobalTimeWrappedHourly * PulseSpeed);
            float fade = 1f - drawInfo.shadow;
            Texture2D glow = CEExtraAssets.Glow;
            Texture2D totem = ModContent.Request<Texture2D>(TotemPath, AssetRequestMode.ImmediateLoad).Value;
            Vector2 totemOrigin = totem.Size() / 2f;

            if (glow != null) {
                float glowScale = GlowScale * (1f + GlowScalePulse * wave);
                float glowAlpha = MathHelper.Lerp(GlowAlphaMin, GlowAlphaMax, wave) * fade;
                drawInfo.DrawDataCache.Add(new DrawData(glow, center, null, GlowGold * glowAlpha, 0f, glow.Size() / 2f, glowScale, SpriteEffects.None));
            }

            drawInfo.DrawDataCache.Add(new DrawData(totem, center, null, Color.White * fade, 0f, totemOrigin, TotemScale, SpriteEffects.None));
            Color bloomColor = BloomGold * (MathHelper.Lerp(BloomAlphaMin, BloomAlphaMax, wave) * fade);
            drawInfo.DrawDataCache.Add(new DrawData(totem, center, null, bloomColor, 0f, totemOrigin, TotemScale, SpriteEffects.None));
        }
    }
}
