using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace CalamityEntropy.Content.Items.Ammo
{
    /// <summary>
    /// 曳光弹药弹幕基类:飞行中每次更新记一个曳光点;最后一击命中或撞墙后进入收束态(ai[2] = 1),停在命中点,曳光缩回去再结束
    /// 命中收束只在拥有者端触发,远端靠同步包里的 ai[2] 补跑;撞墙每端各自判定。穿透被加成过时,中途的命中只放命中特效
    /// 子类可用 ai[0] / ai[1];外来武器塞进 ai 的值在生成时清零,本类型自己生成的除外
    /// </summary>
    public abstract class TracerAmmoProj : ModProjectile
    {
        public override string Texture => CEUtils.WhiteTexPath;

        /// <summary>每帧更新次数,策划的「射弹速度乘数」</summary>
        protected abstract int Updates { get; }
        /// <summary>收束用的帧数</summary>
        protected virtual int CollapseFrames => 10;
        /// <summary>飞行时间,按更新计</summary>
        protected virtual int Lifetime => 600;
        protected abstract AmmoTracer CreateTracer();
        protected virtual void SetAmmoDefaults() { }
        /// <summary>每次飞行更新,在记点之前;此时 <see cref="Forward"/> 还是上一次更新的方向</summary>
        protected virtual void FlightAI() { }
        /// <summary>每端都跑,专用服务器除外</summary>
        protected virtual void ImpactFX(Vector2 at, Vector2 forward, bool onTile) { }
        protected virtual void OnHitTarget(NPC target, NPC.HitInfo hit) { }
        /// <summary>弹头或箭身;opacity 在收束开头三帧内淡出</summary>
        protected virtual void DrawBody(Color lightColor, float opacity) { }

        protected AmmoTracer Tracer;
        protected Vector2 Forward = Vector2.UnitX;
        protected int DyingFrames;
        protected bool Dying => dying;
        private bool dying;
        private bool started;
        private uint lastFrame;

        public override void SetDefaults() {
            Projectile.width = Projectile.height = 4;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.aiStyle = -1;
            Projectile.extraUpdates = Updates - 1;
            Projectile.timeLeft = Lifetime;
            Projectile.penetrate = 1;
            Projectile.stopsDealingDamageAfterPenetrateHits = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.ignoreWater = true;
            SetAmmoDefaults();
        }

        public override void OnSpawn(IEntitySource source) {
            if (source is EntitySource_Parent { Entity: Projectile parent } && parent.type == Type) {
                return;
            }
            Projectile.ai[0] = Projectile.ai[1] = Projectile.ai[2] = 0f;
        }

        public sealed override void AI() {
            if (!started) {
                started = true;
                if (Projectile.velocity != Vector2.Zero) {
                    Forward = Vector2.Normalize(Projectile.velocity);
                }
            }
            if (Projectile.ai[2] != 0f && !dying) {
                BeginCollapse(Projectile.Center, false);
            }
            if (dying) {
                UpdateCollapse();
                return;
            }
            FlightAI();
            if (dying) {
                return;
            }
            if (Projectile.velocity != Vector2.Zero) {
                Forward = Vector2.Normalize(Projectile.velocity);
            }
            if (!Main.dedServ) {
                Tracer ??= CreateTracer();
                Tracer.Push(Projectile.Center);
            }
        }

        public override bool? CanDamage() => dying ? false : null;

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            OnHitTarget(target, hit);
            if (dying) {
                return;
            }
            //引擎在这之后才扣穿透,等于 1 就是最后一击
            if (Projectile.penetrate == 1) {
                BeginCollapse(Projectile.Center, false);
                Projectile.netUpdate = true;
            }
            else if (!Main.dedServ) {
                ImpactFX(Projectile.Center, Forward, false);
            }
        }

        public override bool OnTileCollide(Vector2 oldVelocity) {
            if (!dying) {
                if (oldVelocity != Vector2.Zero) {
                    Forward = Vector2.Normalize(oldVelocity);
                }
                if (!Main.dedServ) {
                    Collision.HitTiles(Projectile.position, oldVelocity, Projectile.width, Projectile.height);
                }
                //此时 velocity 已被裁到贴墙那一截
                BeginCollapse(Projectile.Center + Projectile.velocity, true);
                Projectile.netUpdate = true;
            }
            return false;
        }

        protected void BeginCollapse(Vector2 at, bool onTile) {
            dying = true;
            Projectile.ai[2] = 1f;
            Projectile.Center = at;
            Projectile.velocity = Vector2.Zero;
            Projectile.extraUpdates = 0;
            Projectile.tileCollide = false;
            Projectile.timeLeft = CollapseFrames + Updates + 2;
            //进入收束的这一帧剩下的更新不计数
            lastFrame = Main.GameUpdateCount;
            if (Main.dedServ) {
                return;
            }
            Tracer ??= CreateTracer();
            Tracer.Collapse(at, CollapseFrames, Forward);
            ImpactFX(at, Forward, onTile);
        }

        private void UpdateCollapse() {
            Projectile.velocity = Vector2.Zero;
            if (lastFrame == Main.GameUpdateCount) {
                return;
            }
            lastFrame = Main.GameUpdateCount;
            DyingFrames++;
            Tracer?.UpdateCollapse();
            if (DyingFrames > CollapseFrames) {
                Projectile.Kill();
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            Tracer?.Draw(dying ? (Vector2?)null : Projectile.Center);
            float opacity = dying ? MathHelper.Clamp(1f - DyingFrames / 3f, 0f, 1f) : 1f;
            DrawBody(lightColor, opacity);
            return false;
        }
    }
}
