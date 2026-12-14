using CalamityEntropy.Content.Items.VoidSlime;
using CalamityEntropy.Content.Tiles;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Armor.Interstellar
{
    public enum InterstellarSetKind
    {
        None,
        Melee,
        Ranged,
        Magic,
        Summon
    }

    [AutoloadEquip(EquipType.Body)]
    public class InterstellarVoyagerBreastplate : ModItem
    {
        public const int Defense = 46;
        public const int LifeBonus = 75;
        public const float AllDamage = 0.1f;
        public const float AllCrit = 10f;
        public const int GelCost = 18;

        //成品帧图是全身甲,躯干与臂的皮肤从甲缝里会漏出来
        public override void SetStaticDefaults() {
            ArmorIDs.Body.Sets.HidesTopSkin[Item.bodySlot] = true;
            ArmorIDs.Body.Sets.HidesArms[Item.bodySlot] = true;
        }

        public override void SetDefaults() {
            Item.width = 34;
            Item.height = 20;
            Item.defense = Defense;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: 25);
        }

        public override void UpdateEquip(Player player) {
            player.statLifeMax2 += LifeBonus;
            player.GetDamage(DamageClass.Generic) += AllDamage;
            player.GetCritChance(DamageClass.Generic) += AllCrit;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient<SupernovaGel>(GelCost)
                .AddTile<GalaxySolidifierTile>()
                .Register();
        }
    }

    [AutoloadEquip(EquipType.Legs)]
    public class InterstellarVoyagerLeggings : ModItem
    {
        public const int Defense = 40;
        public const float MoveSpeed = 0.2f;
        public const float AllDamage = 0.08f;
        public const float AllCrit = 8f;
        public const int GelCost = 12;

        public override void SetStaticDefaults() {
            ArmorIDs.Legs.Sets.HidesBottomSkin[Item.legSlot] = true;
        }

        public override void SetDefaults() {
            Item.width = 26;
            Item.height = 12;
            Item.defense = Defense;
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: 25);
        }

        public override void UpdateEquip(Player player) {
            player.moveSpeed += MoveSpeed;
            player.GetDamage(DamageClass.Generic) += AllDamage;
            player.GetCritChance(DamageClass.Generic) += AllCrit;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient<SupernovaGel>(GelCost)
                .AddTile<GalaxySolidifierTile>()
                .Register();
        }
    }

    /// <summary>四顶头盔:胸甲加护腿加任一顶即成套,套装种类由头盔决定</summary>
    public abstract class InterstellarHelm : ModItem
    {
        public const int GelCost = 15;

        public abstract InterstellarSetKind Kind { get; }

        public override void SetDefaults() {
            Item.rare = ItemRarityID.Cyan;
            Item.value = Item.sellPrice(gold: 25);
        }

        public override bool IsArmorSet(Item head, Item body, Item legs) {
            return body.type == ModContent.ItemType<InterstellarVoyagerBreastplate>() && legs.type == ModContent.ItemType<InterstellarVoyagerLeggings>();
        }

        public override void UpdateArmorSet(Player player) {
            player.setBonus = Mod.GetLocalization("Interstellar" + Kind + "SetBonus").Value.Replace("[KEY]", InterstellarFlashStepSystem.KeyText());
            player.GetModPlayer<InterstellarArmorPlayer>().ApplySet(Kind);
        }

        public override void ArmorSetShadows(Player player) {
            player.armorEffectDrawOutlines = true;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient<SupernovaGel>(GelCost)
                .AddTile<GalaxySolidifierTile>()
                .Register();
        }
    }

    [AutoloadEquip(EquipType.Head)]
    public class InterstellarWarriorHelm : InterstellarHelm
    {
        public const int Defense = 48;
        public const float MeleeDamage = 0.19f;
        public const float MeleeCrit = 10f;
        public const float MeleeSpeed = 0.2f;
        public const int Aggro = 1000;

        public override InterstellarSetKind Kind => InterstellarSetKind.Melee;

        public override void SetStaticDefaults() {
            ArmorIDs.Head.Sets.DrawHead[Item.headSlot] = false;
        }

        public override void SetDefaults() {
            base.SetDefaults();
            Item.width = 28;
            Item.height = 30;
            Item.defense = Defense;
        }

        public override void UpdateEquip(Player player) {
            player.GetDamage(DamageClass.Melee) += MeleeDamage;
            player.GetCritChance(DamageClass.Melee) += MeleeCrit;
            player.GetAttackSpeed(DamageClass.Melee) += MeleeSpeed;
            player.aggro += Aggro;
        }
    }

    [AutoloadEquip(EquipType.Head)]
    public class InterstellarAnnihilatorHelmet : InterstellarHelm
    {
        public const int Defense = 38;
        public const float RangedDamage = 0.26f;
        public const float RangedCrit = 20f;
        public const int Aggro = -900;

        public override InterstellarSetKind Kind => InterstellarSetKind.Ranged;

        public override void SetStaticDefaults() {
            ArmorIDs.Head.Sets.DrawHead[Item.headSlot] = false;
        }

        public override void SetDefaults() {
            base.SetDefaults();
            Item.width = 28;
            Item.height = 34;
            Item.defense = Defense;
        }

        public override void UpdateEquip(Player player) {
            player.GetDamage(DamageClass.Ranged) += RangedDamage;
            player.GetCritChance(DamageClass.Ranged) += RangedCrit;
            //原版的 25% 不耗弹药
            player.ammoCost75 = true;
            player.aggro += Aggro;
        }
    }

    [AutoloadEquip(EquipType.Head)]
    public class InterstellarBardHat : InterstellarHelm
    {
        public const int Defense = 28;
        public const float MagicDamage = 0.2f;
        public const float MagicCrit = 12f;
        public const float ManaCost = 0.27f;
        public const int ManaBonus = 100;

        public override InterstellarSetKind Kind => InterstellarSetKind.Magic;

        public override void SetStaticDefaults() {
            ArmorIDs.Head.Sets.DrawHead[Item.headSlot] = false;
        }

        public override void SetDefaults() {
            base.SetDefaults();
            Item.width = 20;
            Item.height = 28;
            Item.defense = Defense;
        }

        public override void UpdateEquip(Player player) {
            player.GetDamage(DamageClass.Magic) += MagicDamage;
            player.GetCritChance(DamageClass.Magic) += MagicCrit;
            player.manaCost -= ManaCost;
            player.statManaMax2 += ManaBonus;
        }
    }

    [AutoloadEquip(EquipType.Head)]
    public class InterstellarSeerMask : InterstellarHelm
    {
        public const int Defense = 26;
        public const float SummonDamage = 0.3f;
        public const int MinionSlots = 2;
        public const float WhipRange = 0.2f;

        public override InterstellarSetKind Kind => InterstellarSetKind.Summon;

        public override void SetStaticDefaults() {
            ArmorIDs.Head.Sets.DrawHead[Item.headSlot] = false;
        }

        public override void SetDefaults() {
            base.SetDefaults();
            Item.width = 30;
            Item.height = 20;
            Item.defense = Defense;
        }

        public override void UpdateEquip(Player player) {
            player.GetDamage(DamageClass.Summon) += SummonDamage;
            player.maxMinions += MinionSlots;
            player.whipRangeMultiplier += WhipRange;
        }
    }
}
