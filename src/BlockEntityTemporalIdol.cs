using System;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace TemporalField
{
    /// <summary>
    /// Wood Idol / Metal Idol. Server-side: pushes creatures outward (harder when closer),
    /// deflects incoming projectiles and blocks spawns inside its radius.
    /// Which settings it uses comes from the block's "fieldTier" attribute ("wood" or "metal").
    /// </summary>
    public class BlockEntityTemporalIdol : BlockEntity, ISpawnBlocker
    {
        private const double PhysicsStepMs = 1000.0 / 60;

        private long tickListenerId;
        private Vec3d center;
        private IdolSettings settings;

        public override void Initialize(ICoreAPI api)
        {
            base.Initialize(api);
            if (api.Side == EnumAppSide.Client)
            {
                StartGearAnimation();
                return;
            }

            var cfg = TemporalFieldModSystem.Config;
            string tier = Block?.Attributes?["fieldTier"].AsString("wood") ?? "wood";
            settings = tier == "metal" ? cfg.MetalIdol : cfg.WoodIdol;

            center = new Vec3d(Pos.X + 0.5, Pos.Y + 0.5, Pos.Z + 0.5);
            TemporalFieldModSystem.Register(Pos, this);
            tickListenerId = RegisterGameTickListener(OnServerTick, Math.Max(20, cfg.TickIntervalMs));
        }

        /// <summary>
        /// Metal Idol only: the two temporal gears in its top lurch against each other.
        /// Requires the block to have the "Animatable" entity behavior and a "twitch" animation in its shape.
        /// </summary>
        private void StartGearAnimation()
        {
            var animUtil = GetBehavior<BEBehaviorAnimatable>()?.animUtil;
            if (animUtil == null) return;

            try
            {
                animUtil.InitializeAnimator("temporalfield-" + Block.Code.Path);
                animUtil.StartAnimation(new AnimationMetaData
                {
                    Animation = "twitch",
                    Code = "twitch",
                    AnimationSpeed = 1f,
                    EaseInSpeed = 10f,
                    EaseOutSpeed = 10f
                });
            }
            catch (Exception e)
            {
                // A bad animation should never take the game down; the idol just stays still.
                Api.Logger.Error("[temporalfield] Could not start the idol gear animation: {0}", e.Message);
            }
        }

        private void OnServerTick(float dt)
        {
            var cfg = TemporalFieldModSystem.Config;
            double r = settings.Radius;
            // A walking creature gains its walk speed every physics step, and this only runs once per
            // TickIntervalMs. Cancel all of those steps plus half again, so a charging creature is turned
            // back instead of wading through the field.
            double walkCounter = 1.5 * Math.Max(1.0, Math.Max(20, cfg.TickIntervalMs) / PhysicsStepMs);

            Entity[] entities = Api.World.GetEntitiesAround(center, (float)r, (float)settings.VerticalRadius, FieldUtil.IsTarget);
            if (entities == null) return;

            foreach (Entity e in entities)
            {
                FieldUtil.Outward(e, center, Api.World.Rand, out double nx, out double nz, out double dist);
                if (dist > r) continue;

                if (FieldUtil.IsProjectile(e))
                {
                    FieldUtil.Deflect(e, nx, nz);
                    continue;
                }

                double t = 1.0 - dist / r;
                double push = cfg.MinPush + (cfg.MaxPush - cfg.MinPush) * t;
                push += FieldUtil.InwardWalk(e, nx, nz) * walkCounter;
                var m = e.Pos.Motion;
                m.X += nx * push;
                m.Z += nz * push;

                // Hop over a block if pressed against a wall
                if (e.CollidedHorizontally && e.OnGround) m.Y = Math.Max(m.Y, 0.12);
            }
        }

        public bool BlocksSpawnAt(Vec3d p)
        {
            if (settings == null || !settings.PreventSpawns) return false;
            double dx = p.X - center.X, dz = p.Z - center.Z, dy = p.Y - center.Y;
            return Math.Abs(dy) <= settings.VerticalRadius && dx * dx + dz * dz <= settings.Radius * settings.Radius;
        }

        public override void OnBlockRemoved() { base.OnBlockRemoved(); Cleanup(); }
        public override void OnBlockUnloaded() { base.OnBlockUnloaded(); Cleanup(); }

        private void Cleanup()
        {
            if (Api?.Side != EnumAppSide.Server) return;
            if (tickListenerId != 0) { UnregisterGameTickListener(tickListenerId); tickListenerId = 0; }
            TemporalFieldModSystem.Unregister(Pos);
        }
    }
}
