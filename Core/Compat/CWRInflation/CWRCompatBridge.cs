using System;
using System.Collections.Generic;
using System.Reflection;
using Terraria.ModLoader;

namespace CalamityEntropy.Core.Compat.CWRInflation
{
    /// <summary>CalamityOverhaul 运行时软联动桥接(未装 CWR 时由 IsLoadingEnabled 跳过加载)</summary>
    internal sealed class CWRCompatBridge : ModSystem
    {
        public const string CWRModName = "CalamityOverhaul";

        public static bool Active => ModLoader.HasMod(CWRModName);
        public static Mod CWRMod { get; private set; }
        public static int CurrentModeTier { get; private set; }  //0普通 1残酷 2修罗 3毁灭

        /// <summary>对应 CWR GameModeTuning.StatMult(1.0 / 1.5 / 2.0 / 3.0)</summary>
        public static float GameModeStatMult => CurrentModeTier switch {
            1 => 1.5f,
            2 => 2.0f,
            >= 3 => 3.0f,
            _ => 1.0f,
        };

        /// <summary>硬编码敌对弹幕难度倍率(1.0 / 1.25 / 1.5 / 2.0)</summary>
        public static float ProjModeMult => CurrentModeTier switch {
            1 => 1.25f,
            2 => 1.50f,
            >= 3 => 2.00f,
            _ => 1.0f,
        };

        private static Func<int> effectiveTierGetter;

        //BossChecklist 联动进度重排(巡游者 23.1 略前于烛龙 23.5)
        private static readonly Dictionary<string, float> BossDifficultyOverrides = new(StringComparer.Ordinal) {
            ["SunGoddess"] = 19.9f,
            ["StarmoonSage"] = 20.0f,
            ["NihilityTwin"] = 20.9f,
            ["VoidSlime"] = 22.0f,
            ["Cruiser"] = 23.1f,
        };

        public override bool IsLoadingEnabled(Mod mod) => Active;

        public override void Load() {
            if (ModLoader.TryGetMod(CWRModName, out Mod cwr)) {
                CWRMod = cwr;
            }
        }

        public override void PostSetupContent() {
            if (CWRMod == null && !ModLoader.TryGetMod(CWRModName, out Mod cwr)) {
                return;
            }
            else if (CWRMod == null) {
                ModLoader.TryGetMod(CWRModName, out Mod found);
                CWRMod = found;
            }

            ResolveGameModeGetter();
            RefreshModeTier();
        }

        public override void PreUpdateWorld() {
            RefreshModeTier();
        }

        public override void ClearWorld() {
            CurrentModeTier = 0;
        }

        public override void OnModUnload() {
            CWRMod = null;
            effectiveTierGetter = null;
            CurrentModeTier = 0;
            CWRInflationTable.ClearCaches();
        }

        /// <summary>BossChecklist 进度重排(未装 CWR 或无映射原样返回)</summary>
        public static float OverrideBossDifficulty(string entryName, float defaultDifficulty) {
            if (!Active || string.IsNullOrEmpty(entryName)) {
                return defaultDifficulty;
            }
            return BossDifficultyOverrides.TryGetValue(entryName, out float mapped) ? mapped : defaultDifficulty;
        }

        public static bool TryFindCWRItem(string internalName, out int itemType) {
            itemType = 0;
            Mod mod = CWRMod;
            if (mod == null && !ModLoader.TryGetMod(CWRModName, out mod)) {
                return false;
            }
            if (mod.TryFind<ModItem>(internalName, out ModItem item)) {
                itemType = item.Type;
                return itemType > 0;
            }
            return false;
        }

        public static bool TryFindCWRTile(string internalName, out int tileType) {
            tileType = 0;
            Mod mod = CWRMod;
            if (mod == null && !ModLoader.TryGetMod(CWRModName, out mod)) {
                return false;
            }
            if (mod.TryFind<ModTile>(internalName, out ModTile tile)) {
                tileType = tile.Type;
                return tileType > 0;
            }
            return false;
        }

        /// <summary>按需刷新难度档位(SetDefaults 早于首帧时调用)</summary>
        public static void RefreshModeTier() {
            if (effectiveTierGetter == null) {
                CurrentModeTier = 0;
                return;
            }
            try {
                CurrentModeTier = effectiveTierGetter();
            }
            catch {
                CurrentModeTier = 0;
            }
        }

        private static void ResolveGameModeGetter() {
            effectiveTierGetter = null;
            if (CWRMod == null) {
                return;
            }
            try {
                Assembly asm = CWRMod.Code;
                Type gmType = asm?.GetType("CalamityOverhaul.Content.GameModes.GameModeSystem", throwOnError: false);
                PropertyInfo prop = gmType?.GetProperty("EffectiveTier", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                MethodInfo getter = prop?.GetGetMethod(nonPublic: true);
                if (getter != null && getter.ReturnType == typeof(int)) {
                    effectiveTierGetter = (Func<int>)Delegate.CreateDelegate(typeof(Func<int>), getter);
                }
            }
            catch (Exception ex) {
                CalamityEntropy.Instance?.Logger.Warn($"[CWRInflation] Failed to resolve GameModeSystem.EffectiveTier: {ex.Message}");
                effectiveTierGetter = null;
            }
        }
    }
}
