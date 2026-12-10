using CalamityEntropy.Content.Buffs.PortsDoT;
using CalamityEntropy.Content.Items.VoidSlime;
using CalamityEntropy.Content.Rarities;
using CalamityEntropy.Content.Tiles;
using CalamityEntropy.Core.CalamityRef;
using CalamityEntropy.Core.Dash;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Accessories
{
    [AutoloadEquip(EquipType.Shield)]
    public class OdinsRefuge : ModItem
    {
        //无灾厄分支团队最终减伤光环倍率(不可叠加);装灾厄走 ApplyCalamityEraEffects
        public const float TeamWardDR = 0.15f;

        //装灾厄分支盾击与壁垒参数
        public const int ShieldSlamDamage = 1000;
        public const float ShieldSlamKnockback = 15f;
        public const int ShieldSlamIFrames = 12;
        public const int RamExplosionDamage = 300;
        public const int DashDuration = 20;
        public const float DashDistance = 16 * 20f;
        public const int DashCooldown = 30;
        /// <summary>按缺失血量给的无敌帧上限(满血0帧,25%血及以下拿满)</summary>
        public const int MaxBonusIFrames = 30;
        public const int BigHitDamageThreshold = 200;
        public const int BigHitBonusIFrames = 30;
        public const int RetaliationStarDamage = 130;
        public const int RetaliationStarCount = 12;

        public override void SetDefaults() {
            Item.width = 86;
            Item.height = 86;
            Item.value = Item.buyPrice(platinum: 1, gold: 50);
            Item.rare = ModContent.RarityType<VoidPurple>();
            Item.accessory = true;
            //装灾厄24防,无灾厄18防
            Item.defense = CERef.Has ? 24 : 18;

        }

        public override void UpdateAccessory(Player player, bool hideVisual) {
            //装灾厄与无灾厄走独立分支,不叠加
            if (CERef.Has) {
                ApplyCalamityEraEffects(player);
                return;
            }
            player.Entropy().holyMantle = true;
            //团队最终减伤光环,在 EPHurtModifier 结算,不可叠加
            player.Entropy().odinAura = true;
            player.noKnockback = true;
            player.fireWalk = true;
            ApplyAnkhCharmImmune(player);
            player.aggro += 600;
        }

        public override void ModifyTooltips(List<TooltipLine> tooltips) {
            //装灾厄时替换为灾厄分支文本,无灾厄保持默认 Tooltip
            if (!CERef.Has)
                return;
            string cal = Mod.GetLocalization("OdinsRefugeCal").Value;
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

        /// <summary>装灾厄分支效果,不转调灾厄盾 UpdateAccessory 以免 DashID 与 Core/Dash 抢双击</summary>
        private static void ApplyCalamityEraEffects(Player player) {
            player.Entropy().holyMantle = true;
            //阿斯加德之庇护效果
            player.noKnockback = true;
            player.GetModPlayer<CEDashPlayer>().Offer(CEDashRegistry.Get<OdinShieldSlamDash>());
            //神之壁垒原版字段(每帧重算,无需同步)
            player.longInvince = true;
            player.panic = true;
            player.hasPaladinShield = true;
            //受击递增无敌帧、坠星反击与冰霜屏障在 EModPlayer(odinRefugeCalEra) 结算
            player.Entropy().odinRefugeCalEra = true;
        }

        /// <summary>十字章护身符同组减益免疫</summary>
        public static void ApplyAnkhCharmImmune(Player player) {
            player.buffImmune[BuffID.Weak] = true;
            player.buffImmune[BuffID.BrokenArmor] = true;
            player.buffImmune[BuffID.Bleeding] = true;
            player.buffImmune[BuffID.Poisoned] = true;
            player.buffImmune[BuffID.Slow] = true;
            player.buffImmune[BuffID.Confused] = true;
            player.buffImmune[BuffID.Silenced] = true;
            player.buffImmune[BuffID.Cursed] = true;
            player.buffImmune[BuffID.Darkness] = true;
            player.buffImmune[BuffID.Stoned] = true;
        }

        public override void AddRecipes() {
            if (CECal.CalChainReady(CEID.Item_AsgardianAegis, CEID.Item_RampartofDeities)) {
                CreateRecipe().
                AddIngredient(CEID.Item_AsgardianAegis, 1).
                AddIngredient(CEID.Item_RampartofDeities, 1).
                AddIngredient(ModContent.ItemType<HolyMantle>(), 1).
                AddIngredient(ModContent.ItemType<VoidBar>(), 10).
                AddTile(ModContent.TileType<VoidWellTile>()).
                Register();
                return;
            }
            CreateRecipe().
                AddIngredient(ItemID.AnkhShield, 1).
                AddIngredient(ItemID.HeroShield, 1).
                AddIngredient(ModContent.ItemType<HolyMantle>(), 1).
                AddIngredient(ModContent.ItemType<SupernovaGel>(), 5).
                AddTile(ModContent.TileType<GalaxySolidifierTile>()).
                Register();
        }
    }

    /// <summary>奥丁盾击冲刺,仅装灾厄分支启用</summary>
    public class OdinShieldSlamDash : CEDashEffect
    {
        public override string ID => "OdinShieldSlam";
        /// <summary>高优先级,覆盖阿扎弗盾冲(10)等低阶冲刺</summary>
        public override int Priority => 20;
        public override bool HitsEnemies => true;
        public override int Duration => OdinsRefuge.DashDuration;
        public override float Distance => OdinsRefuge.DashDistance;
        public override int Cooldown => OdinsRefuge.DashCooldown;
        /// <summary>冲刺速度曲线,同阿扎弗盾冲</summary>
        public override float Curve => 1.6f;

        public override void OnStart(Player player, CEDashState state) {
            CEUtils.PlaySound("Dash2", Main.rand.NextFloat(0.85f, 1.05f), player.Center, 6, 0.55f);
            Vector2 back = -state.Direction;
            for (int i = 0; i < 12; i++) {
                Dust dust = Dust.NewDustPerfect(player.Center + CEUtils.randomPointInCircle(14), DustID.FrostStaff,
                    back.RotatedByRandom(0.5f) * Main.rand.NextFloat(3f, 9f), 0, default, Main.rand.NextFloat(1.1f, 1.6f));
                dust.noGravity = true;
            }
        }

        public override void OnVisuals(Player player, CEDashState state) {
            //霜金双色残迹,随冲刺进度减弱
            float intensity = 1f - state.Progress;
            Vector2 axis = state.Direction;
            Vector2 side = axis.RotatedBy(MathHelper.PiOver2);
            int dustCount = 1 + (int)(2 * intensity);
            for (int i = 0; i < dustCount; i++) {
                Dust frost = Dust.NewDustPerfect(player.Center + side * Main.rand.NextFloat(-16f, 16f) - axis * 20f,
                    DustID.FrostStaff, -player.velocity * Main.rand.NextFloat(0.1f, 0.5f), 0, default, Main.rand.NextFloat(1.2f, 1.8f));
                frost.noGravity = true;
                Dust holy = Dust.NewDustPerfect(player.Center + side * Main.rand.NextFloat(-12f, 12f),
                    DustID.GoldFlame, -player.velocity * Main.rand.NextFloat(0.05f, 0.3f), 0, default, Main.rand.NextFloat(1f, 1.5f));
                holy.noGravity = true;
                holy.alpha = 120;
            }
        }

        public override void OnHit(Player player, NPC npc, CEDashState state, ref CEDashHit hit) {
            if (state.HitCount == 1)
                ScreenShaker.AddShake(new ScreenShaker.ScreenShake(Vector2.Zero, 5));
            CEUtils.PlaySound("metalhit", Main.rand.NextFloat(0.8f, 1.1f), npc.Center);

            hit.Damage = OdinsRefuge.ShieldSlamDamage;
            hit.Knockback = OdinsRefuge.ShieldSlamKnockback;
            hit.PlayerImmuneFrames = OdinsRefuge.ShieldSlamIFrames;
            hit.DamageClass = DamageClass.Melee;

            //撞击爆炸(SpawnExplotionFriendly 无击退参数)
            int explosionDamage = (int)player.GetBestClassDamage().ApplyTo(OdinsRefuge.RamExplosionDamage);
            CEUtils.SpawnExplotionFriendly(player.GetSource_FromThis(), player, npc.Center, explosionDamage, 90f, DamageClass.Generic);
            npc.AddBuff(ModContent.BuffType<GodSlayerInferno>(), 300);
        }
    }
}
