using CalamityEntropy.Content.Items.Accessories.Hungry;
using CalamityEntropy.Content.Items.Armor.Sunblaze;
using CalamityEntropy.Content.Items.VoidSlime;
using CalamityEntropy.Content.Tiles;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Accessories.Aftermath
{
    /// <summary>暗夜骑士饰带,仅生效自身属性,不继承合成材料效果</summary>
    public class NightKnightSash : ModItem
    {
        public const int MinionSlots = 2;
        public const float SummonDamage = 0.15f;
        public const int LegionWillFrames = 5 * 60;
        public const int SunblazeBurnFrames = 3 * 60;

        public override void SetDefaults() {
            Item.width = 38;
            Item.height = 40;
            Item.accessory = true;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: 36);
        }

        public override void UpdateAccessory(Player player, bool hideVisual) {
            player.maxMinions += MinionSlots;
            player.GetDamage(DamageClass.Summon) += SummonDamage;
            player.GetModPlayer<NightKnightSashPlayer>().Equipped = true;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient<HolyBracelet>()
                .AddIngredient<HungryLantern>()
                .AddIngredient<AshesCore>()
                .AddIngredient<SupernovaGel>(8)
                .AddIngredient<BlazingSunlight>(5)
                .AddTile<GalaxySolidifierTile>()
                .Register();
        }
    }

    public class NightKnightSashPlayer : ModPlayer
    {
        public bool Equipped;

        public override void ResetEffects() {
            Equipped = false;
        }

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone) {
            if (!Equipped) {
                return;
            }
            if (ProjectileID.Sets.IsAWhip[proj.type]) {
                Player.AddBuff(ModContent.BuffType<LegionWill>(), NightKnightSash.LegionWillFrames);
            }
            else if (hit.DamageType.CountsAsClass(DamageClass.Summon)) {
                target.AddBuff(ModContent.BuffType<SunblazeBurn>(), NightKnightSash.SunblazeBurnFrames);
            }
        }

        //飞行时间在 UpdateEquips 里才由翅膀写进 wingTimeMax,增益的那份只能在这之后加
        public override void PostUpdateEquips() {
            if (Player.HasBuff<LegionWill>()) {
                Player.wingTimeMax += LegionWill.FlightBonus;
            }
        }

        //被鞭子标记的目标受到的召唤伤害 ×1.1
        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers) {
            if (Player.HasBuff<LegionWill>() && modifiers.DamageType.CountsAsClass(DamageClass.Summon) && Tagged(target)) {
                modifiers.FinalDamage *= LegionWill.TaggedDamageMult;
            }
        }

        private static bool Tagged(NPC npc) {
            for (int i = 0; i < NPC.maxBuffs; i++) {
                if (npc.buffTime[i] > 0 && BuffID.Sets.IsATagBuff[npc.buffType[i]]) {
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>军团的意志,鞭击命中获得;标记增伤与飞行时间见 <see cref="NightKnightSashPlayer"/></summary>
    public class LegionWill : ModBuff
    {
        public const float TaggedDamageMult = 1.1f;
        public const int Defense = 10;
        public const float SummonCrit = 5f;
        public const float MoveSpeed = 0.1f;
        public const float JumpSpeedBoost = 0.5f;       //原版基础跳速 5.01 的一成
        public const int LifeRegen = 4;                 //lifeRegen 单位是半点每秒,即 2 点每秒
        public const int FlightBonus = 2 * 60;          //帧
        public const float WhipSpeed = 0.15f;

        public override void SetStaticDefaults() {
            Main.buffNoSave[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex) {
            player.statDefense += Defense;
            player.GetCritChance(DamageClass.Summon) += SummonCrit;
            player.moveSpeed += MoveSpeed;
            player.jumpSpeedBoost += JumpSpeedBoost;
            player.lifeRegen += LifeRegen;
            player.GetAttackSpeed(DamageClass.SummonMeleeSpeed) += WhipSpeed;
        }
    }
}
