using System;
using Terraria;
using Terraria.Utilities;

namespace CalamityEntropy.Content.NPCs.VoidSlime.Core
{
    /// <summary>
    /// 三体运动的轨迹表:三颗等质量恒星在质心系里的相对位置,逐帧一张
    /// 初值由种子掷出(近似等边三角形加扰动,切向初速取圆轨道速度再加扰动),之后用固定步长的蛙跳积分推,软化引力防止近距离飞出去
    /// 只依赖种子,各端算出的表逐位相同;本体和两颗伴星都按 质心 + 表[t][i] 摆位,质心由本体的同步位置倒推
    /// </summary>
    public static class VSlimeThreeBody
    {
        private const int SubSteps = 4;
        /// <summary>出界弹簧的劲度,越界越多拉得越狠</summary>
        private const float Leash = 0.02f;

        public static int Frames => VSlimeDirector.TriMorph * 2 + VSlimeDirector.TriDuration;

        private static int cachedSeed = int.MinValue;
        private static Vector2[][] cached;

        /// <summary>第 t 帧第 body 颗星相对质心的位置,前后 TriMorph 帧按缓动从质心张开、收回</summary>
        public static Vector2 Offset(int seed, int t, int body) {
            Vector2[][] table = Table(seed);
            int i = Math.Clamp(t, 0, table.Length - 1);
            float open = VSlimeDirector.EaseOut(VSlimeDirector.Progress(t, 0, VSlimeDirector.TriMorph));
            float close = VSlimeDirector.EaseIn(VSlimeDirector.Progress(t, VSlimeDirector.TriMorph + VSlimeDirector.TriDuration, VSlimeDirector.TriMorph));
            return table[i][Math.Clamp(body, 0, 2)] * (open * (1f - close));
        }

        private static Vector2[][] Table(int seed) {
            if (cached != null && cachedSeed == seed) {
                return cached;
            }
            cachedSeed = seed;
            cached = Integrate(seed);
            return cached;
        }

        private static Vector2[][] Integrate(int seed) {
            UnifiedRandom rng = new UnifiedRandom(seed);
            Vector2[] p = new Vector2[3];
            Vector2[] v = new Vector2[3];
            float spin = rng.NextBool() ? 1f : -1f;
            float baseAngle = rng.NextFloat(MathHelper.TwoPi);
            for (int i = 0; i < 3; i++) {
                float a = baseAngle + MathHelper.TwoPi * i / 3f + rng.NextFloat(-0.25f, 0.25f);
                float r = VSlimeDirector.TriSpread * rng.NextFloat(0.85f, 1.15f);
                p[i] = a.ToRotationVector2() * r;
                //三个等质量点排成等边三角形时的圆轨道速度 v² = G / (√3 R),再加一点扰动让轨迹乱起来
                float speed = MathF.Sqrt(VSlimeDirector.TriGravity / (1.7320508f * r)) * rng.NextFloat(0.88f, 1.12f);
                v[i] = (a + spin * MathHelper.PiOver2 + rng.NextFloat(-0.15f, 0.15f)).ToRotationVector2() * speed;
            }
            Recenter(p, v);

            int frames = Frames;
            Vector2[][] table = new Vector2[frames][];
            Vector2[] acc = new Vector2[3];
            float dt = 1f / SubSteps;
            Accelerate(p, acc);
            for (int f = 0; f < frames; f++) {
                table[f] = new[] { p[0], p[1], p[2] };
                for (int s = 0; s < SubSteps; s++) {
                    for (int i = 0; i < 3; i++) {
                        v[i] += acc[i] * (dt * 0.5f);
                        p[i] += v[i] * dt;
                    }
                    Accelerate(p, acc);
                    for (int i = 0; i < 3; i++) {
                        v[i] += acc[i] * (dt * 0.5f);
                    }
                }
                Recenter(p, v);
            }
            return table;
        }

        /// <summary>软化引力加出界弹簧</summary>
        private static void Accelerate(Vector2[] p, Vector2[] acc) {
            float eps2 = VSlimeDirector.TriSoftening * VSlimeDirector.TriSoftening;
            for (int i = 0; i < 3; i++) {
                Vector2 a = Vector2.Zero;
                for (int j = 0; j < 3; j++) {
                    if (i == j) {
                        continue;
                    }
                    Vector2 d = p[j] - p[i];
                    float r2 = d.LengthSquared() + eps2;
                    a += d * (VSlimeDirector.TriGravity / (r2 * MathF.Sqrt(r2)));
                }
                float len = p[i].Length();
                if (len > VSlimeDirector.TriMaxRadius) {
                    a -= p[i] / len * ((len - VSlimeDirector.TriMaxRadius) * Leash);
                }
                acc[i] = a;
            }
        }

        /// <summary>出界弹簧不对称,每帧把质心和总动量拉回零,表里永远是相对质心的位置</summary>
        private static void Recenter(Vector2[] p, Vector2[] v) {
            Vector2 cp = (p[0] + p[1] + p[2]) / 3f;
            Vector2 cv = (v[0] + v[1] + v[2]) / 3f;
            for (int i = 0; i < 3; i++) {
                p[i] -= cp;
                v[i] -= cv;
            }
        }
    }
}
