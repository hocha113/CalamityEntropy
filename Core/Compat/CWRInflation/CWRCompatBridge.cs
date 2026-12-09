using System;
using System.Collections.Generic;
using System.Reflection;
using Terraria.ModLoader;

namespace CalamityEntropy.Core.Compat.CWRInflation
{
    /// <summary>
    /// 异界复苏（CalamityOverhaul）运行时零硬依赖桥接层。
    /// 检测到 CalamityOverhaul 加载即自动激活整套联动数值膨胀，无额外配置开关；
    /// 独立运行（未装 CWR）时所有 Global* 均由 IsLoadingEnabled 跳过加载，零内存、零帧耗。
    /// </summary>
    internal sealed class CWRCompatBridge : ModSystem
    {
        public const string CWRModName = "CalamityOverhaul";

        /// <summary>可在任意加载阶段安全调用（含 IsLoadingEnabled / SetDefaults / BossChecklist 登记）。</summary>
        public static bool Active => ModLoader.HasMod(CWRModName);

        /// <summary>CWR 模组实例缓存（未装时为 null）。</summary>
        public static Mod CWRMod { get; private set; }

        /// <summary>当前生效的 CWR 游戏模式档位：0 普通 / 1 残酷 / 2 修罗 / 3 毁灭。</summary>
        public static int CurrentModeTier { get; private set; }

        /// <summary>
        /// 对应 CWR GameModeTuning.StatMult：0→1.0×，1(残酷)→1.5×，2(修罗)→2.0×，3(毁灭)→3.0×。
        /// 用于给覆写了 ApplyDifficultyAndPlayerScaling（或 dontTakeDamage）的实体补齐残酷/修罗倍率。
        /// </summary>
        public static float GameModeStatMult => CurrentModeTier switch {
            1 => 1.5f,
            2 => 2.0f,
            >= 3 => 3.0f,
            _ => 1.0f,
        };

        /// <summary>
        /// 硬编码伤害型敌对弹幕（Architecture B，不经 NPC.damage 推导）随 CWR 难度档位的弹幕追平倍率：
        /// 普通 1.0× / 残酷 1.25× / 修罗 1.50× / 毁灭 2.00×。
        /// </summary>
        public static float ProjModeMult => CurrentModeTier switch {
            1 => 1.25f,
            2 => 1.50f,
            >= 3 => 2.00f,
            _ => 1.0f,
        };

        private static Func<int> effectiveTierGetter;

        // CWR 联动下 BossChecklist 进度重排表（锚点：巡游者 23.1 略前于烛龙 23.5）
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

        /// <summary>从 BossChecklist 登记入口调用；未装 CWR 或条目无需重排时原样返回 defaultDifficulty。</summary>
        public static float OverrideBossDifficulty(string entryName, float defaultDifficulty) {
            if (!Active || string.IsNullOrEmpty(entryName)) {
                return defaultDifficulty;
            }
            return BossDifficultyOverrides.TryGetValue(entryName, out float mapped) ? mapped : defaultDifficulty;
        }

        /// <summary>按内部名运行时查找 CWR 物品类型，失败返回 false，不抛异常。</summary>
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

        /// <summary>按内部名运行时查找 CWR 物块类型，失败返回 false，不抛异常。</summary>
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

        /// <summary>按需立即刷新（如 SetDefaults / ApplyDifficultyAndPlayerScaling 发生在首帧前）。</summary>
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
