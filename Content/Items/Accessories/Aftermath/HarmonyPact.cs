using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Accessories.Aftermath
{
    public class HarmonyPact : ModItem
    {
        public const float MagicDamageMult = 0.75f;

        public override void SetDefaults() {
            Item.width = 34;
            Item.height = 36;
            Item.accessory = true;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: 25);
        }

        public override void UpdateAccessory(Player player, bool hideVisual) {
            player.GetDamage(DamageClass.Magic) *= MagicDamageMult;
            //魔力病减伤与剩余时长成正比,时长减半即减伤减半
            player.Entropy().halfManaSick = true;
            player.GetModPlayer<HarmonyPactPlayer>().Pact = Item;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient(ItemID.FragmentNebula, 5)
                .AddIngredient<WraithSoulEssence>(15)
                .AddIngredient<BlazingSunlight>(15)
                .AddTile(TileID.TinkerersWorkbench)
                .Register();
        }
    }

    /// <summary>
    /// 魔法命中回魔,魔法暴击治疗队内生命最低者。都在拥有者端结算
    /// 治疗队友走原版 SpiritHeal(66) 包,服务端加血并转发给被治疗者
    /// </summary>
    public class HarmonyPactPlayer : ModPlayer
    {
        public const int HealAmount = 10;
        public const int HealCooldown = 75; //帧
        public const int ManaPerTick = 1;
        public const int ManaInterval = 3;              //帧
        public const int ManaPopupInterval = 60;        //回魔飘字合并间隔,帧

        public Item Pact;
        private int healTimer;
        private int manaTimer;
        private int manaPending;
        private int popupTimer;

        public override void ResetEffects() {
            Pact = null;
        }

        public override void PostUpdate() {
            if (healTimer > 0) {
                healTimer--;
            }
            if (manaTimer > 0) {
                manaTimer--;
            }
            if (manaPending > 0 && ++popupTimer >= ManaPopupInterval) {
                Player.ManaEffect(manaPending);
                manaPending = 0;
                popupTimer = 0;
            }
        }

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) => OnMagicHit(hit);

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone) => OnMagicHit(hit);

        private void OnMagicHit(NPC.HitInfo hit) {
            if (Pact == null || Player.whoAmI != Main.myPlayer || !hit.DamageType.CountsAsClass(DamageClass.Magic)) {
                return;
            }
            if (manaTimer <= 0 && Player.statMana < Player.statManaMax2) {
                manaTimer = ManaInterval;
                Player.statMana = Math.Min(Player.statMana + ManaPerTick, Player.statManaMax2);
                manaPending += ManaPerTick;
            }
            //月噬禁用触发治疗,同幽魂套
            if (hit.Crit && healTimer <= 0 && !Player.moonLeech) {
                Player ally = FindLowestAlly();
                if (ally != null) {
                    healTimer = HealCooldown;
                    HealAlly(ally);
                }
            }
        }

        //无队伍时只看自己,满血或身中月噬者不计
        private Player FindLowestAlly() {
            Player best = null;
            foreach (Player p in Main.ActivePlayers) {
                if (p.dead || p.moonLeech || p.statLife >= p.statLifeMax2) {
                    continue;
                }
                if (p.whoAmI != Player.whoAmI && (Player.team == 0 || p.team != Player.team)) {
                    continue;
                }
                if (best == null || p.statLife < best.statLife) {
                    best = p;
                }
            }
            return best;
        }

        private void HealAlly(Player ally) {
            if (ally.whoAmI == Player.whoAmI) {
                Player.Heal(HealAmount);
                return;
            }
            ally.statLife = Math.Min(ally.statLife + HealAmount, ally.statLifeMax2);
            ally.HealEffect(HealAmount, broadcast: false);
            if (Main.netMode == NetmodeID.MultiplayerClient) {
                NetMessage.SendData(MessageID.SpiritHeal, -1, -1, null, ally.whoAmI, HealAmount);
            }
        }
    }
}
