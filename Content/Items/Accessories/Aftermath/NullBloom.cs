using CalamityEntropy.Content.Items.VoidSlime;
using CalamityEntropy.Content.Tiles;
using InnoVault;
using InnoVault.Vectors;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Accessories.Aftermath
{
    /// <summary>空无花,仅生效自身属性,不继承合成材料效果</summary>
    public class NullBloom : ModItem
    {
        public const float MagicDamage = 0.1f;
        public const float MagicCrit = 10f;
        public const int ManaBonus = 80;
        public const int ManaStarGrab = 20 * 16;        //像素
        public const float MarkedDamageMult = 1.1f;

        public override void SetDefaults() {
            Item.width = 58;
            Item.height = 42;
            Item.accessory = true;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: 36);
        }

        public override void UpdateAccessory(Player player, bool hideVisual) {
            player.GetDamage(DamageClass.Magic) += MagicDamage;
            player.GetCritChance(DamageClass.Magic) += MagicCrit;
            player.statManaMax2 += ManaBonus;
            player.GetModPlayer<NullBloomPlayer>().Equipped = true;
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient(ItemID.CelestialEmblem)
                .AddIngredient(ItemID.MagicCuffs)
                .AddIngredient<SupernovaGel>(8)
                .AddIngredient<WraithSoulEssence>(5)
                .AddTile<GalaxySolidifierTile>()
                .Register();
        }
    }

    /// <summary>
    /// 虚空标记:每 3 秒锁定离玩家最近的至多 4 个敌人(蠕虫按节计),这个玩家的魔法伤害对它们 ×1.1
    /// 标记只存在于拥有者端:锁定、增伤都在拥有者端结算,也只画给拥有者看。仍被锁定的目标保留原槽位
    /// </summary>
    public class NullBloomPlayer : ModPlayer
    {
        public const int MaxMarks = 4;
        public const int RelockFrames = 180;
        public const float SearchRange = 1600f;         //像素
        public const int SwitchFrames = 14;             //换目标时紫色细丝掠过的帧数

        public bool Equipped;
        public readonly int[] Marked = [-1, -1, -1, -1];
        public readonly Vector2[] SwitchFrom = new Vector2[MaxMarks];
        public readonly int[] SwitchTimer = new int[MaxMarks];
        private readonly int[] nearest = new int[MaxMarks];
        private readonly float[] nearestDist = new float[MaxMarks];
        private int relock;

        public override void ResetEffects() {
            Equipped = false;
        }

        public override void PostUpdate() {
            if (Player.whoAmI != Main.myPlayer) {
                return;
            }
            for (int i = 0; i < MaxMarks; i++) {
                if (SwitchTimer[i] > 0) {
                    SwitchTimer[i]--;
                }
            }
            if (!Equipped) {
                Array.Fill(Marked, -1);
                return;
            }
            bool lost = false;
            for (int i = 0; i < MaxMarks; i++) {
                lost |= !Valid(Marked[i]);
            }
            if (--relock > 0 && !lost) {
                return;
            }
            relock = RelockFrames;
            Relock();
        }

        private void Relock() {
            int count = FindNearest();
            Span<bool> used = stackalloc bool[MaxMarks];
            for (int i = 0; i < MaxMarks; i++) {
                int keep = Array.IndexOf(nearest, Marked[i], 0, count);
                if (Marked[i] >= 0 && keep >= 0) {
                    used[keep] = true;
                }
            }
            int cursor = 0;
            for (int i = 0; i < MaxMarks; i++) {
                if (Marked[i] >= 0 && Array.IndexOf(nearest, Marked[i], 0, count) >= 0) {
                    continue;
                }
                while (cursor < count && used[cursor]) {
                    cursor++;
                }
                int next = cursor < count ? nearest[cursor++] : -1;
                if (Valid(Marked[i]) && next >= 0) {
                    SwitchFrom[i] = MarkPosition(Main.npc[Marked[i]]);
                    SwitchTimer[i] = SwitchFrames;
                }
                Marked[i] = next;
            }
        }

        private static bool Valid(int index) => index >= 0 && index < Main.maxNPCs && Main.npc[index].active && Main.npc[index].CanBeChasedBy();

        //按距离升序插入,返回找到的个数
        private int FindNearest() {
            int count = 0;
            foreach (NPC npc in Main.ActiveNPCs) {
                if (!npc.CanBeChasedBy()) {
                    continue;
                }
                float d = Vector2.Distance(npc.Center, Player.Center);
                if (d >= SearchRange || (count == MaxMarks && d >= nearestDist[MaxMarks - 1])) {
                    continue;
                }
                int at = count < MaxMarks ? count++ : MaxMarks - 1;
                while (at > 0 && nearestDist[at - 1] > d) {
                    nearest[at] = nearest[at - 1];
                    nearestDist[at] = nearestDist[at - 1];
                    at--;
                }
                nearest[at] = npc.whoAmI;
                nearestDist[at] = d;
            }
            return count;
        }

        public int SlotOf(int npcIndex) => Equipped ? Array.IndexOf(Marked, npcIndex) : -1;

        public static Vector2 MarkPosition(NPC npc) => new(npc.Center.X, npc.Top.Y - 30f + npc.gfxOffY);

        public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers) => Amplify(target, ref modifiers);

        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers) => Amplify(target, ref modifiers);

        private void Amplify(NPC target, ref NPC.HitModifiers modifiers) {
            if (SlotOf(target.whoAmI) >= 0 && modifiers.DamageType.CountsAsClass(DamageClass.Magic)) {
                modifiers.FinalDamage *= NullBloom.MarkedDamageMult;
            }
        }
    }

    public class NullBloomGlobalItem : GlobalItem
    {
        public override void GrabRange(Item item, Player player, ref int grabRange) {
            if ((item.type == ItemID.Star || item.type == ItemID.SoulCake || item.type == ItemID.SugarPlum || item.type == ItemID.ManaCloakStar)
                && player.GetModPlayer<NullBloomPlayer>().Equipped) {
                grabRange += NullBloom.ManaStarGrab;
            }
        }
    }

    /// <summary>标记:模组图标里的符号,外面一圈虚空符文慢转,再外一圈符文带反向转;换目标时从旧标记掠过一道紫色细丝</summary>
    public class NullBloomMarkGlobalNPC : GlobalNPC
    {
        [VaultLoaden("CalamityEntropy/Content/Items/Accessories/Aftermath/NullBloomMark")]
        private static Asset<Texture2D> markTex;
        [VaultLoaden("CalamityEntropy/Assets/Extra/VoidRunes/rune", 0, 10, AssetMode = AssetMode.TextureValueArray)]
        private static Texture2D[] runeTex;
        [VaultLoaden("CalamityEntropy/Assets/Extra/RuneRibbon2")]
        private static Asset<Texture2D> ribbonTex;
        [VaultLoaden("CalamityEntropy/Assets/Extra/Glow")]
        private static Asset<Texture2D> glowTex;
        [VaultLoaden("CalamityEntropy/Assets/Extra/Streak1w")]
        private static Asset<Texture2D> streakTex;

        public const int RuneCount = 6;
        public const float RuneRadius = 21f;            //像素
        public const float RuneSpin = 0.5f;             //弧度每秒
        public const float RibbonRadius = 29f;
        public const float RibbonWidth = 9f;
        public const int RibbonSegments = 40;
        public const int RibbonRepeats = 3;             //整圈正好放几段符文带,首尾才接得上
        public const float RibbonSpin = 0.35f;          //按 u 每秒
        public static readonly Color Void = new(170, 90, 255);
        public static readonly Color Filament = new(196, 120, 255);

        private static readonly Vector2[] ring = new Vector2[RibbonSegments];
        private static StrokeStyle ribbonStyle;
        private static StrokeStyle filamentStyle;
        private static float filamentHead;

        public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
            NullBloomPlayer bloom = Main.LocalPlayer.GetModPlayer<NullBloomPlayer>();
            int slot = bloom.SlotOf(npc.whoAmI);
            if (slot < 0) {
                return;
            }
            float time = Main.GlobalTimeWrappedHourly;
            Vector2 world = NullBloomPlayer.MarkPosition(npc) + new Vector2(0f, MathF.Sin(time * 3f + slot * 1.7f) * 3f);
            Vector2 pos = world - screenPos;
            if (bloom.SwitchTimer[slot] > 0) {
                DrawFilament(spriteBatch, bloom.SwitchFrom[slot], world, 1f - bloom.SwitchTimer[slot] / (float)NullBloomPlayer.SwitchFrames);
            }
            DrawRibbon(spriteBatch, world, time);
            Texture2D glow = glowTex?.Value;
            if (glow != null) {
                spriteBatch.Draw(glow, pos, null, (Void with { A = 0 }) * 0.45f, 0f, glow.Size() / 2f, 0.34f, SpriteEffects.None, 0f);
            }
            if (runeTex != null) {
                for (int i = 0; i < RuneCount; i++) {
                    float a = time * RuneSpin + MathHelper.TwoPi * i / RuneCount;
                    Texture2D rune = runeTex[i % runeTex.Length];
                    if (rune == null) {
                        continue;
                    }
                    Vector2 p = pos + a.ToRotationVector2() * RuneRadius;
                    spriteBatch.Draw(rune, p, null, Color.White * 0.9f, a + MathHelper.PiOver2, rune.Size() / 2f, 0.75f, SpriteEffects.None, 0f);
                }
            }
            Texture2D mark = markTex?.Value;
            if (mark != null) {
                spriteBatch.Draw(mark, pos, null, Color.White, 0f, mark.Size() / 2f, 0.8f, SpriteEffects.None, 0f);
            }
        }

        //符文带是黑底白字,只能加色画
        private static void DrawRibbon(SpriteBatch sb, Vector2 center, float time) {
            Texture2D tex = ribbonTex?.Value;
            if (tex == null) {
                return;
            }
            for (int i = 0; i < RibbonSegments; i++) {
                ring[i] = center + (MathHelper.TwoPi * i / RibbonSegments).ToRotationVector2() * RibbonRadius;
            }
            ribbonStyle ??= new StrokeStyle {
                Width = RibbonWidth,
                Color = Void * 0.8f,
                UvMode = StrokeUvMode.Tile,
                TileLength = MathHelper.TwoPi * RibbonRadius / RibbonRepeats,
                Join = LineJoin.Averaged,
            };
            ribbonStyle.UvOffset = -time * RibbonSpin;
            VectorRenderer.DrawStroke(ring, ribbonStyle, new VectorDrawOptions(VectorSpace.World, null, tex) {
                Blend = BlendState.Additive,
                Sampler = SamplerState.LinearWrap,
                SpriteBatch = sb,
            }, true);
        }

        //细丝头从旧标记冲到新标记,尾巴拖在后面一起收拢
        private static void DrawFilament(SpriteBatch sb, Vector2 from, Vector2 to, float progress) {
            Texture2D tex = streakTex?.Value;
            if (tex == null) {
                return;
            }
            float head = 1f - MathF.Pow(1f - progress, 2f);
            float tail = MathF.Max(0f, head - 0.45f) / 0.55f;
            Vector2 bend = (to - from).RotatedBy(MathHelper.PiOver2).SafeNormalize(Vector2.UnitY) * MathF.Min(Vector2.Distance(from, to) * 0.15f, 60f);
            Span<Vector2> pts = stackalloc Vector2[12];
            for (int i = 0; i < pts.Length; i++) {
                float t = MathHelper.Lerp(tail, head, i / (float)(pts.Length - 1));
                pts[i] = Vector2.Lerp(from, to, t) + bend * 4f * t * (1f - t);
            }
            filamentHead = 1f - progress;
            filamentStyle ??= new StrokeStyle {
                Parameterization = StrokeParameterization.PointIndex,
                WidthFunction = t => 8f * t,
                ColorFunction = (t, _) => Filament with { A = (byte)(255 * t * Math.Clamp(filamentHead * 2f, 0f, 1f)) },
                Join = LineJoin.Round,
                EndCap = LineCap.Round,
            };
            VectorRenderer.DrawStroke(pts, filamentStyle, new VectorDrawOptions(VectorSpace.World, null, tex) {
                Blend = BlendState.Additive,
                Sampler = SamplerState.LinearClamp,
                SpriteBatch = sb,
            });
        }
    }
}
