using CalamityEntropy.Content.Buffs.VoidSlime;
using CalamityEntropy.Content.NPCs.SunMoonGods.Common;
using CalamityEntropy.Content.NPCs.VoidSlime.Core;
using System;
using Terraria;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.NPCs.VoidSlime
{
    /// <summary>
    /// 限制圈:圈心每秒约 30 格追向本体,半径朝状态声明的目标平滑靠拢,各端同算,圈心和半径随包校正
    /// 对玩家的效果只作用在本地玩家身上,每个客户端管自己:圈外的吸力与衰变,二阶段起的宇宙空间
    /// 圈常态隐形,本地玩家离圈边 16 格以内才在他附近显出一段
    /// </summary>
    public partial class VoidSlime
    {
        /// <summary>圈心离本体这么近就不再追,省得原地抖</summary>
        private const float ArenaDeadzone = 24f;
        /// <summary>显现那一段的半张角上限与带宽</summary>
        private const float RevealHalfArc = 0.42f;
        private const float RevealBandWidth = 70f;
        private const int RevealSegments = 40;

        private void UpdateArena() {
            if (!Context.ArenaActive) {
                return;
            }
            Context.ArenaRadius = MoveToward(Context.ArenaRadius, Context.ArenaRadiusTarget, VSlimeDirector.ArenaRadiusStep);
            if (Context.ArenaFollow) {
                Vector2 diff = NPC.Center - Context.ArenaCenter;
                float dist = diff.Length();
                if (dist > ArenaDeadzone) {
                    Context.ArenaCenter += diff / dist * Math.Min(VSlimeDirector.ArenaFollowSpeed, dist - ArenaDeadzone);
                }
            }
            if (!Main.dedServ) {
                ApplyLocalPlayerEffects();
            }
        }

        private void ApplyLocalPlayerEffects() {
            Player player = Main.LocalPlayer;
            if (!player.active || player.dead || player.ghost || player.Distance(NPC.Center) > VSlimeDirector.MaxFindDistance) {
                return;
            }
            //二阶段起参战玩家一直有宇宙空间,Boss 消失后半秒内自然消失
            if (Phase >= VSlimeForm.Singularity) {
                player.AddBuff(ModContent.BuffType<CosmicSpace>(), VSlimeDirector.CosmicRefreshFrames);
            }

            //黑洞的吸力:按距离衰减到四成,直接挪位置,正常飞行顶得住
            if (Context.PullStrength > 0f && Context.PullRange > 0f) {
                Vector2 toHole = NPC.Center - player.Center;
                float holeDist = toHole.Length();
                if (holeDist > 40f && holeDist < Context.PullRange) {
                    float falloff = 1f - 0.6f * holeDist / Context.PullRange;
                    PushPlayer(player, toHole / holeDist * (Context.PullStrength * falloff));
                }
            }

            Vector2 toCenter = Context.ArenaCenter - player.Center;
            float dist = toCenter.Length();
            float over = dist - Context.ArenaRadius;
            if (over > 0f && dist > 1f) {
                Vector2 inward = toCenter / dist;
                //尾杀里圈外只吸不给衰变,打完的人不会被圈耗死
                if (!Context.Dying) {
                    player.AddBuff(ModContent.BuffType<CosmicDecay>(), VSlimeDirector.DecayRefreshFrames);
                }
                float pull = VSlimeDirector.ArenaPullSpeed * MathHelper.Clamp(over / VSlimeDirector.ArenaPullFullDepth, 0.2f, 1f);
                PushPlayer(player, inward * pull);
                //往外冲的速度分量逐帧削掉一半
                float outward = Vector2.Dot(player.velocity, -inward);
                if (outward > 0f) {
                    player.velocity += inward * (outward * 0.5f);
                }
            }
        }

        /// <summary>直接挪位置而不是加速度,吸力不会越积越大;走一遍物块碰撞,不把人塞进墙里</summary>
        public static void PushPlayer(Player player, Vector2 delta) {
            Vector2 allowed = Collision.TileCollision(player.position, delta, player.width, player.height, true, true, (int)player.gravDir);
            player.position += allowed;
        }

        /// <summary>
        /// 显现一段:以本地玩家方位为中心的一段弧,离圈边越近越亮越长,两端淡出;玩家在圈外时整段压到最亮
        /// 淡紫半透明:外沿一道柔光带加内侧一层很淡的雾,不画整圈
        /// </summary>
        private void DrawArenaReveal(VSlimeStateContext c) {
            if (!c.ArenaActive || Main.dedServ) {
                return;
            }
            Player player = Main.LocalPlayer;
            Vector2 rel = player.Center - c.ArenaCenter;
            float dist = rel.Length();
            float gap = c.ArenaRadius - dist;
            float near = 1f - MathHelper.Clamp(gap / VSlimeDirector.ArenaRevealDistance, 0f, 1f);
            if (near <= 0.01f || c.ArenaRadius < 100f) {
                return;
            }
            float facing = rel.ToRotation();
            float half = RevealHalfArc * (0.45f + 0.55f * near);
            float strength = near * near;
            float pulse = 0.85f + 0.15f * MathF.Sin(drawClock * 0.08f);
            GodDraw.BeginAdditive();
            for (int band = 0; band < 3; band++) {
                //三层同心带:外沿柔光、主线、内侧薄雾
                float radius = c.ArenaRadius + (band == 0 ? 10f : band == 1 ? 0f : -RevealBandWidth * 0.8f);
                float width = band == 0 ? RevealBandWidth * 0.5f : band == 1 ? 3f : RevealBandWidth;
                Color color = band == 1 ? VSlimeVfx.Lavender : VSlimeVfx.VoidBright;
                float alpha = (band == 1 ? 0.55f : band == 0 ? 0.22f : 0.08f) * strength * pulse;
                DrawArc(c.ArenaCenter, radius, width, facing - half, half * 2f, color, alpha);
            }
            GodDraw.End();
        }

        private static readonly Vector2[] arcPoints = new Vector2[RevealSegments + 1];

        /// <summary>两端渐隐的弧带,一条三角条画完,亮度按离弧中点的距离衰减</summary>
        private static void DrawArc(Vector2 center, float radius, float halfWidth, float start, float arc, Color color, float alpha) {
            for (int i = 0; i <= RevealSegments; i++) {
                arcPoints[i] = center + (start + arc * i / RevealSegments).ToRotationVector2() * radius;
            }
            GodDraw.Strip(GodDraw.SoftLine, arcPoints, _ => halfWidth, t => {
                float fade = MathF.Sin(t * MathHelper.Pi);
                return GodDraw.Add(color, alpha * fade * fade);
            });
        }
    }
}
