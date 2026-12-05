using CalamityEntropy.Content.Particles.CalamityPorts;
using InnoVault.PRT;
using Microsoft.Xna.Framework.Input;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Tools.Aftermath
{
    /// <summary>
    /// 电子通行证:虚空驱逐舰宝藏袋专家以上 100%,专家物品
    /// 放在背包、猪猪存钱罐或虚空袋里时,按「电子通行证传送」键(默认不绑定)照原版混沌传送杖传到光标处,之后挂混沌状态
    /// 左键使用回到上次死亡的地点,有首领存活时无效
    /// </summary>
    public class ElectronicPass : ModItem
    {
        public const int ChaosFrames = 5 * 60;
        public const int ChaosFramesBoss = 12 * 60;
        public const int DeathSearchTiles = 20;         //死亡点被物块占住时向上找空位的格数

        public override void SetDefaults() {
            Item.width = 26;
            Item.height = 36;
            Item.useStyle = ItemUseStyleID.HoldUp;
            Item.useTime = Item.useAnimation = 30;
            Item.UseSound = SoundID.Item6;
            Item.maxStack = 1;
            Item.expert = true;
            Item.rare = ItemRarityID.Expert;
            Item.value = Item.sellPrice(gold: 20);
        }

        public override bool CanUseItem(Player player) => !ElectronicPassPlayer.BossAlive() && player.showLastDeath;

        public override bool? UseItem(Player player) {
            if (player.whoAmI != Main.myPlayer) {
                return true;
            }
            Vector2 target = player.lastDeathPostion - player.Size / 2f;
            for (int i = 0; i <= DeathSearchTiles; i++) {
                Vector2 probe = target - Vector2.UnitY * (16f * i);
                if (!Collision.SolidCollision(probe, player.width, player.height)) {
                    ElectronicPassPlayer.TeleportTo(player, probe);
                    return true;
                }
            }
            return true;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips) {
            string key = ElectronicPassPlayer.KeyText();
            foreach (TooltipLine line in tooltips) {
                if (line.Mod == "Terraria" && line.Text.Contains("[KEY]")) {
                    line.Text = line.Text.Replace("[KEY]", key);
                }
            }
        }
    }

    public class ElectronicPassPlayer : ModPlayer
    {
        public static ModKeybind TeleportKey { get; private set; }
        private bool pending;

        public override void Load() {
            if (!Main.dedServ) {
                //tML 不收空的默认键,"None" 解析成 Keys.None,永远按不下,即未绑定
                TeleportKey = KeybindLoader.RegisterKeybind(Mod, "ElectronicPassTeleport", Keys.None);
            }
        }

        public override void Unload() {
            TeleportKey = null;
        }

        /// <summary>键位显示文本,只绑着 None 时按未绑定处理</summary>
        public static string KeyText() {
            List<string> keys = TeleportKey?.GetAssignedKeys();
            if (keys != null) {
                List<string> real = keys.FindAll(k => k != nameof(Keys.None));
                if (real.Count > 0) {
                    return string.Join(" / ", real);
                }
            }
            return Language.GetTextValue("Mods.CalamityEntropy.KeyNotBound");
        }

        public static bool BossAlive() {
            foreach (NPC npc in Main.ActiveNPCs) {
                if (npc.IsABoss()) {
                    return true;
                }
            }
            return false;
        }

        public override void ProcessTriggers(TriggersSet triggersSet) {
            if (TeleportKey != null && TeleportKey.JustPressed) {
                pending = true;
            }
        }

        public override void PostUpdate() {
            if (!pending || Player.whoAmI != Main.myPlayer) {
                return;
            }
            pending = false;
            if (Player.dead || Player.CCed || Player.HasBuff(BuffID.ChaosState) || !CarriesPass()) {
                return;
            }
            //落点检查照原版混沌传送杖 ItemCheck_UseTeleportRod
            Vector2 point = new(Main.mouseX + Main.screenPosition.X, 0f);
            point.Y = Player.gravDir == 1f ? Main.mouseY + Main.screenPosition.Y - Player.height : Main.screenPosition.Y + Main.screenHeight - Main.mouseY;
            point.X -= Player.width / 2;
            Player.LimitPointToPlayerReachableArea(ref point);
            if (!(point.X > 50f) || !(point.X < Main.maxTilesX * 16 - 50) || !(point.Y > 50f) || !(point.Y < Main.maxTilesY * 16 - 50)) {
                return;
            }
            int x = (int)(point.X / 16f);
            int y = (int)(point.Y / 16f);
            if ((Main.tile[x, y].WallType == WallID.LihzahrdBrickUnsafe && !NPC.downedPlantBoss && (Main.remixWorld || y > Main.worldSurface))
                || Collision.SolidCollision(point, Player.width, Player.height)
                || !CombinedHooks.CanBeTeleportedTo(Player, point, x, y, "TeleportRod")) {
                return;
            }
            TeleportTo(Player, point);
            Player.AddBuff(BuffID.ChaosState, BossAlive() ? ElectronicPass.ChaosFramesBoss : ElectronicPass.ChaosFrames);
        }

        private bool CarriesPass() {
            int type = ModContent.ItemType<ElectronicPass>();
            return Player.HasItem(type) || InChest(Player.bank, type) || InChest(Player.bank4, type);
        }

        private static bool InChest(Chest chest, int type) {
            foreach (Item item in chest.item) {
                if (item != null && !item.IsAir && item.type == type) {
                    return true;
                }
            }
            return false;
        }

        /// <summary>只在拥有者端调;原版传送特效 0 号是电线传送机</summary>
        public static void TeleportTo(Player player, Vector2 topLeft) {
            Vector2 from = player.Center;
            player.Teleport(topLeft, 0);
            if (Main.netMode == NetmodeID.MultiplayerClient) {
                NetMessage.SendData(MessageID.TeleportEntity, -1, -1, null, 0, player.whoAmI, topLeft.X, topLeft.Y, 0);
            }
            SoundEngine.PlaySound(SoundID.Item8 with { Volume = 0.6f, Pitch = 0.3f }, player.Center);
            Spark(from);
            Spark(player.Center);
        }

        private static void Spark(Vector2 at) {
            PRTLoader.NewParticle<PRT_SparkleCal>(at, Vector2.Zero, Color.White, 0.9f).Configure(new Color(255, 110, 220), 14, 0f, 2f);
            for (int i = 0; i < 8; i++) {
                PRTLoader.NewParticle<PRT_GlowSparkCal>(at, Main.rand.NextVector2Unit() * Main.rand.NextFloat(3f, 7f), i % 2 == 0 ? Color.White : new Color(255, 110, 220), Main.rand.NextFloat(0.012f, 0.018f))
                    .Configure(false, Main.rand.Next(10, 15), new Vector2(0.3f, 1.4f));
            }
        }
    }
}
