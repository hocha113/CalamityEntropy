using CalamityEntropy.Content.Buffs;
using CalamityEntropy.Content.Buffs.PortsDoT;
using CalamityEntropy.Content.Items.Donator;
using CalamityEntropy.Content.Items.VoidSlime;
using CalamityEntropy.Content.Rarities;
using CalamityEntropy.Content.Tiles;
using CalamityEntropy.Core.CalamityRef;
using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace CalamityEntropy.Content.Items.Accessories
{
    public class CelestialChronometer : ModItem, IDonatorItem
    {
        public string DonatorName => "丰川祥子";
        public const float DamagingDebuffReduce = 0.33f;

        /// <summary>持续扣血的减益:原版玩家 DoT 减益、本模组 DotBuff、生命压制与两个虚空 Boss 减益</summary>
        public static bool IsDamagingDebuff(int buffType) {
            switch (buffType) {
                case BuffID.Poisoned:
                case BuffID.Venom:
                case BuffID.OnFire:
                case BuffID.OnFire3:
                case BuffID.Frostburn:
                case BuffID.Frostburn2:
                case BuffID.CursedInferno:
                case BuffID.Burning:
                case BuffID.Suffocation:
                case BuffID.Electrified:
                case BuffID.TheTongue:
                    return true;
            }
            ModBuff buff = BuffLoader.GetBuff(buffType);
            return buff is LifeOppress || buff is VoidTouch || buff is VoidVirus || (buff is DotBuff dot && dot.DamagePlayerPerSec > 0);
        }
        public override void SetDefaults() {
            Item.width = 40;
            Item.height = 40;
            Item.value = Item.buyPrice(platinum: 1, gold: 50);
            Item.rare = ModContent.RarityType<NihilityBlue>();
            Item.accessory = true;
            //装灾厄时同步灾厄分支防御(28防),无灾厄8防
            Item.defense = CERef.Has ? 28 : 8;
        }
        public override void UpdateAccessory(Player player, bool hideVisual) {
            Vector2 c = (player.Center + new Vector2(0, player.height / 2 - 2)) / 16;
            if (herbPlanting && Main.rand.NextBool(10)) {
                if (Main.netMode != NetmodeID.MultiplayerClient && TileLoader.CanPlace((int)c.X, (int)c.Y, 84) && Main.tile[(int)c.X, (int)c.Y + 1].HasTile) {
                    List<int> CanPlace = new();
                    int t = Main.tile[(int)c.X, (int)c.Y + 1].TileType;
                    bool cpls = (!((Main.tile[(int)c.X, (int)c.Y + 1]).Get<TileWallWireStateData>().Slope != SlopeType.Solid || (Main.tile[(int)c.X, (int)c.Y + 1]).Get<TileWallWireStateData>().IsHalfBlock));
                    if (cpls) {
                        if (t == 0 || t == 59) {
                            CanPlace.Add(2);
                        }
                        if (t == 2 || t == 109 || t == 477 || t == 492) {
                            CanPlace.Add(0);
                        }
                        if (t == 23 || t == 661 || t == 199 || t == 662 || t == 15 || t == 203) {
                            CanPlace.Add(3);
                        }
                        if (t == 57 || t == 633) {
                            CanPlace.Add(5);
                        }
                        if (t == 53 || t == 234) {
                            CanPlace.Add(4);
                        }
                        if (t == 60) {
                            CanPlace.Add(1);
                        }
                        if (t == 147 || t == 161 || t == 163 || t == 164 || t == 200) {
                            CanPlace.Add(7);
                        }
                        if (CanPlace.Count > 0) {
                            short fx = (short)(18 * CanPlace[Main.rand.Next(CanPlace.Count)]);
                            var tl = CEUtils.PlaceTile((int)c.X, (int)c.Y, 83);
                            tl.Get<TileWallWireStateData>().TileFrameX = fx;
                            tl.Get<TileWallWireStateData>().TileFrameY = 0;
                        }
                    }
                }
            }
            //装灾厄与无灾厄分走独立分支,不叠加;装灾厄时继承配方三件灾厄饰品效果
            if (CERef.Has) {
                ApplyCalamityEraEffects(player, hideVisual, c);
                return;
            }
            player.statLifeMax2 += 75;
            //神话护身符:治疗药水冷却-25%
            player.pStone = true;
            //只缩短伤害性减益,由 AddBuff 钩子结算
            player.GetModPlayer<CelestialChronometerPlayer>().damagingDebuffTime -= DamagingDebuffReduce;
            //自然再生+6/s(lifeRegen 单位为0.5/s),直接回血+1/s
            player.lifeRegen += 12;
            player.Entropy().lifeRegenPerSec += 1;
            //站在草药上时+20防御
            if (CEUtils.inWorld((int)c.X, (int)c.Y) && Main.tile[(int)c.X, (int)c.Y].HasTile) {
                int type = Main.tile[(int)c.X, (int)c.Y].TileType;
                if (type >= 82 && type <= 84) {
                    player.statDefense += 20;
                }
            }
        }

        /// <summary>
        /// 装灾厄模式效果:经 CECal 写入血神圣杯/阴阳吸星石/辐辉旗标(灾厄每帧 ResetEffects 重置)
        /// 不直接转调灾厄饰品 UpdateAccessory,避免引用灾厄类型
        /// </summary>
        private static void ApplyCalamityEraEffects(Player player, bool hideVisual, Vector2 c) {
            //本体直接回血与草药站立减伤
            player.Entropy().lifeRegenPerSec += 4;
            if (CEUtils.inWorld((int)c.X, (int)c.Y) && Main.tile[(int)c.X, (int)c.Y].HasTile) {
                int type = Main.tile[(int)c.X, (int)c.Y].TileType;
                if (type >= 82 && type <= 84) {
                    player.endurance += 0.2f;
                }
            }
            //血神圣杯:神话护身符、+4生命再生、出血免疫、+25%生命上限与伤害延迟结算
            player.pStone = true;
            player.lifeRegen += 4;
            player.buffImmune[BuffID.Bleeding] = true;
            SetBuffImmune(player, ModContent.BuffType<BurningBlood>());
            SetBuffImmune(player, ModContent.BuffType<HeavyBleeding>());
            SetBuffImmune(player, ModContent.BuffType<Laceration>());
            //自有移植版与灾厄本体为独立减益类型,需同时免疫
            SetBuffImmune(player, CEID.Buff_BurningBlood);
            SetBuffImmune(player, CEID.Buff_HeavyBleeding);
            SetBuffImmune(player, CEID.Buff_Laceration);
            CECal.GrantChaliceOfTheBloodGod(player, !hideVisual);
            //阴阳吸星石:免击退、受击光环、机动、荆棘与命中回血
            player.noKnockback = true;
            CECal.GrantAbsorber(player);
            //辐辉:按缺失生命动态再生与 DoT 削减
            CECal.GrantRadiance(player);
            if (!hideVisual) {
                Lighting.AddLight(player.Center, new Vector3(1.32f, 1.32f, 1.82f));
            }
        }

        private static void SetBuffImmune(Player player, int buffType) {
            if (buffType > 0 && buffType < player.buffImmune.Length) {
                player.buffImmune[buffType] = true;
            }
        }

        #region 草药种植开关(shift右键)
        private bool herbPlanting = true;
        public override bool CanRightClick() => Main.keyState.PressingShift();
        public override void RightClick(Player player) {
            herbPlanting = !herbPlanting;
            Item.NetStateChanged();
        }
        public override bool ConsumeItem(Player player) => false;
        public override void SaveData(TagCompound tag) {
            tag.Add("herb", herbPlanting);
        }
        public override void LoadData(TagCompound tag) {
            herbPlanting = !tag.ContainsKey("herb") || tag.GetBool("herb");
        }
        public override void NetSend(BinaryWriter writer) {
            writer.Write(herbPlanting);
        }
        public override void NetReceive(BinaryReader reader) {
            herbPlanting = reader.ReadBoolean();
        }
        public override void PostDrawInInventory(Microsoft.Xna.Framework.Graphics.SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale) {
            CEUtils.DrawInventoryDot(spriteBatch, position, new Vector2(16, 16) * Main.inventoryScale, herbPlanting);
        }
        #endregion

        public override void AddRecipes() {
            if (CECal.CalChainReady(CEID.Item_ChaliceOfTheBloodGod, CEID.Item_TheAbsorber, CEID.Item_Radiance)) {
                CreateRecipe().
                    AddIngredient(CEID.Item_ChaliceOfTheBloodGod).
                    AddIngredient(CEID.Item_TheAbsorber).
                    AddIngredient(CEID.Item_Radiance).
                    AddIngredient(5295).
                    AddIngredient<FadingRunestone>(3).
                    AddTile<VoidWellTile>().
                    Register();
                return;
            }
            CreateRecipe().
                    AddIngredient(ItemID.ShinyStone).
                    AddIngredient(ModContent.ItemType<SilvasCrown>()).
                    AddIngredient(ItemID.CharmofMyths).
                    AddIngredient(ItemID.AcornAxe).
                    AddIngredient(ModContent.ItemType<SupernovaGel>(), 5).
                    AddTile<GalaxySolidifierTile>().
                    Register();
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips) {
            //装灾厄时替换为灾厄模式文本,无灾厄保持默认 Tooltip
            if (CERef.Has) {
                ReplaceTooltipWithCalEra(tooltips);
            }
            foreach (var t in tooltips) {
                //灾厄分支插入行不属原版 Mod 名,仅按 $ 标记染色
                if (t.Text.Contains("$")) {
                    t.OverrideColor = Color.Lerp(Color.White, Main.DiscoColor, (float)(Math.Sin(Main.GlobalTimeWrappedHourly * 10) * 0.5f + 0.5f));
                }
            }
        }

        private void ReplaceTooltipWithCalEra(List<TooltipLine> tooltips) {
            string cal = Mod.GetLocalization("CelestialChronometerCal").Value;
            int insertAt = -1;
            for (int i = 0; i < tooltips.Count; i++) {
                if (tooltips[i].Name.StartsWith("Tooltip")) {
                    insertAt = i;
                    break;
                }
            }
            for (int i = tooltips.Count - 1; i >= 0; i--) {
                if (tooltips[i].Name.StartsWith("Tooltip"))
                    tooltips.RemoveAt(i);
            }
            if (insertAt < 0)
                insertAt = tooltips.Count;
            string[] lines = cal.Replace("\r\n", "\n").Split('\n');
            int offset = 0;
            for (int i = 0; i < lines.Length; i++) {
                string line = lines[i].Trim();
                if (line.Length == 0)
                    continue;
                tooltips.Insert(insertAt + offset, new TooltipLine(Mod, "TooltipCal" + offset, line));
                offset++;
            }
        }
    }

    /// <summary>伤害性减益的时长倍率,由 CEPlayerHooks.AddBuffHook 读取</summary>
    public class CelestialChronometerPlayer : ModPlayer
    {
        public float damagingDebuffTime = 1f;

        public override void ResetEffects() {
            damagingDebuffTime = 1f;
        }
    }
}
