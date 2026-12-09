using CalamityEntropy.Content.Items.Donator;
using System;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Core.Compat.CWRInflation
{
    /// <summary>
    /// 异界复苏联动——物品端统一通胀钩子：
    /// 1) 静态武器/弹药在 SetDefaults 缩放白值（自动惠及 Tooltip、重铸词缀、仆从 originalDamage、熵之书与持有弹幕）；
    /// 2) 6 件成长武器在 ModifyWeaponDamage 随当前成长等级动态缩放（防 UpdateInventory 覆写）；
    /// 3) 9 套肉后/月后护甲（单件补防/增伤/暴击 + 套装补 DR/血量）与 38+2 件战斗/成长饰品整体拉齐 CWR 同档。
    /// </summary>
    internal sealed class CWRItemInflation : GlobalItem
    {
        public override bool IsLoadingEnabled(Mod mod) => CWRCompatBridge.Active;

        public override void SetDefaults(Item item) {
            if (item.ModItem == null || item.ModItem.Mod != Mod) {
                return;
            }

            // 1. 静态武器白值缩放（不含 6 件成长武器与 FetalDream）
            if (item.damage > 0) {
                float wpnMult = CWRInflationTable.GetStaticWeaponMult(item);
                if (wpnMult != 1f) {
                    item.damage = Math.Max(1, (int)Math.Round(item.damage * wpnMult));
                }
                else {
                    float ammoMult = CWRInflationTable.GetAmmoMult(item);
                    if (ammoMult != 1f) {
                        item.damage = Math.Max(1, (int)Math.Round(item.damage * ammoMult));
                    }
                }
            }

            // 2. 护甲单件补防（原生体现在物品防御 Tooltip）
            if (CWRInflationTable.TryGetArmorPiece(item, out ArmorPieceRule armorRule) && armorRule.DefBonus != 0) {
                item.defense += armorRule.DefBonus;
            }

            // 3. 饰品补防（已按 CERef.Has 区分独立底/灾厄底，绝不双补）
            if (CWRInflationTable.TryGetAccessory(item, out AccessoryRule accRule)) {
                int defBonus = accRule.ResolveDefBonus();
                if (defBonus != 0) {
                    item.defense += defBonus;
                }
            }
        }

        public override void ModifyWeaponDamage(Item item, Player player, ref StatModifier damage) {
            GrowthWeaponKind growth = CWRInflationTable.GetGrowthKind(item);
            if (growth == GrowthWeaponKind.None) {
                return;
            }
            float mult = CWRInflationTable.GetGrowthWeaponMult(growth);
            if (mult != 1f) {
                damage *= mult;
            }
        }

        public override void UpdateEquip(Item item, Player player) {
            if (!CWRInflationTable.TryGetArmorPiece(item, out ArmorPieceRule rule)) {
                return;
            }
            ApplyBucketStats(player, rule.Bucket, rule.DamageBonus, rule.CritBonus);
        }

        public override string IsArmorSet(Item head, Item body, Item legs) {
            if (head?.ModItem == null || body?.ModItem == null || legs?.ModItem == null) {
                return "";
            }
            if (head.ModItem.Mod != Mod || body.ModItem.Mod != Mod || legs.ModItem.Mod != Mod) {
                return "";
            }
            return CWRInflationTable.MatchArmorSetKey(head.ModItem.Name, body.ModItem.Name, legs.ModItem.Name);
        }

        public override void UpdateArmorSet(Player player, string set) {
            if (!CWRInflationTable.TryGetArmorSet(set, out ArmorSetRule rule)) {
                return;
            }
            if (rule.DRBonus > 0f) {
                player.endurance += rule.DRBonus;
            }
            if (rule.LifeBonus > 0) {
                player.statLifeMax2 += rule.LifeBonus;
            }
            if (rule.ExtraDamage > 0f) {
                player.GetDamage(DamageClass.Generic) += rule.ExtraDamage;
            }
            if (rule.ExtraCrit > 0f) {
                player.GetCritChance(DamageClass.Generic) += rule.ExtraCrit;
            }
            if (rule.ExtraMinions > 0) {
                player.maxMinions += rule.ExtraMinions;
            }
        }

        public override void UpdateAccessory(Item item, Player player, bool hideVisual) {
            if (item.ModItem == null || item.ModItem.Mod != Mod) {
                return;
            }

            if (CWRInflationTable.TryGetAccessory(item, out AccessoryRule rule)) {
                ApplyBucketStats(player, rule.Bucket, rule.DamageBonus, rule.CritBonus);
                if (rule.LifeBonus > 0) {
                    player.statLifeMax2 += rule.LifeBonus;
                }
                if (rule.ArmorPenBonus > 0) {
                    player.GetArmorPenetration(DamageClass.Generic) += rule.ArmorPenBonus;
                }
                return;
            }

            // 2 件成长饰品（Leyla / Vast）：按当前成长等级补齐防御与增伤差值
            string name = item.ModItem.Name;
            if (name == nameof(Leyla)) {
                int lv = Leyla.Level();
                if (lv >= 5) {
                    int addDef = lv switch {
                        5 => 6,
                        6 => 12,
                        7 => 20,
                        8 => 30,
                        _ => 42,
                    };
                    player.statDefense += addDef;
                    player.statLifeMax2 += (lv - 4) * 20;
                }
            }
            else if (name == nameof(Vast)) {
                int lv = Vast.Level();
                if (lv >= 4) {
                    float addDmg = lv switch {
                        4 => 0.05f,
                        5 => 0.10f,
                        _ => 0.14f,
                    };
                    player.GetDamage(DamageClass.Magic) += addDmg;
                    player.GetCritChance(DamageClass.Magic) += (lv - 3) * 2f;
                }
            }
        }

        private static void ApplyBucketStats(Player player, DamageBucket bucket, float dmgBonus, float critBonus) {
            DamageClass dc = bucket switch {
                DamageBucket.Melee => DamageClass.Melee,
                DamageBucket.Ranged => DamageClass.Ranged,
                DamageBucket.Magic => DamageClass.Magic,
                DamageBucket.Summon => DamageClass.Summon,
                _ => DamageClass.Generic,
            };
            if (dmgBonus > 0f) {
                player.GetDamage(dc) += dmgBonus;
            }
            if (critBonus > 0f && bucket != DamageBucket.Summon) {
                player.GetCritChance(dc) += critBonus;
            }
        }
    }
}
