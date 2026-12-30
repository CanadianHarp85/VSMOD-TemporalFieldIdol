using System;
using System.Collections.Generic;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace TemporalField
{
    public interface ISpawnBlocker
    {
        bool BlocksSpawnAt(Vec3d pos);
    }

    public class TemporalFieldModSystem : ModSystem
    {
        public static TemporalFieldConfig Config = NewDefault();

        private static readonly Dictionary<BlockPos, ISpawnBlocker> blockers = new Dictionary<BlockPos, ISpawnBlocker>();
        private static readonly object blockerLock = new object();

        private static TemporalFieldConfig NewDefault()
        {
            var c = new TemporalFieldConfig();
            c.ApplyDefaults();
            return c;
        }

        public override void Start(ICoreAPI api)
        {
            api.RegisterBlockClass("TemporalFieldMetalBlock", typeof(BlockTemporalFieldMetalBlock));
            api.RegisterBlockEntityClass("TemporalFieldIdol", typeof(BlockEntityTemporalIdol));
            api.RegisterBlockEntityClass("TemporalFieldMetalBlock", typeof(BlockEntityTemporalMetalBlock));
        }

        public override void StartServerSide(ICoreServerAPI sapi)
        {
            try
            {
                Config = sapi.LoadModConfig<TemporalFieldConfig>("temporalfield.json") ?? new TemporalFieldConfig();
            }
            catch (Exception e)
            {
                sapi.Logger.Error("[temporalfield] Bad config, using defaults: {0}", e.Message);
                Config = new TemporalFieldConfig();
            }
            Config.ApplyDefaults();
            sapi.StoreModConfig(Config, "temporalfield.json");

            // World config is sent to every client, so tooltips can show this server's numbers.
            var wc = sapi.World.Config;
            wc.SetInt("temporalfieldGearsPerStage", Config.GearsPerStage);
            wc.SetInt("temporalfieldBaseChunkRadius", Config.BaseChunkRadius);
            wc.SetInt("temporalfieldBarrierRadius", (int)Config.BlockBarrierRadius);

            sapi.Event.OnTrySpawnEntity += OnTrySpawnEntity;
        }

        /// <summary>The settings tooltips need, as shared by the server through the world config.</summary>
        public static (int GearsPerStage, int BaseChunkRadius, int BarrierRadius) SharedSettings(IWorldAccessor world)
        {
            var wc = world?.Config;
            int perStage = wc?.GetInt("temporalfieldGearsPerStage", Config.GearsPerStage) ?? Config.GearsPerStage;
            return (
                Math.Max(1, perStage),
                wc?.GetInt("temporalfieldBaseChunkRadius", Config.BaseChunkRadius) ?? Config.BaseChunkRadius,
                wc?.GetInt("temporalfieldBarrierRadius", (int)Config.BlockBarrierRadius) ?? (int)Config.BlockBarrierRadius
            );
        }

        public override void Dispose()
        {
            lock (blockerLock) blockers.Clear();
        }

        public static void Register(BlockPos pos, ISpawnBlocker b) { lock (blockerLock) blockers[pos.Copy()] = b; }
        public static void Unregister(BlockPos pos) { lock (blockerLock) blockers.Remove(pos); }

        private bool OnTrySpawnEntity(IBlockAccessor blockAccessor, ref EntityProperties properties, Vec3d spawnPosition, long herdId)
        {
            if (properties?.Code == null) return true;
            // Only rift creatures (SpawnBlockEntityCodes) are stopped; animals spawn normally.
            if (!FieldUtil.MatchesAny(properties.Code.ToString(), Config.SpawnBlockEntityCodes)) return true;
            lock (blockerLock)
            {
                foreach (var b in blockers.Values)
                {
                    if (b.BlocksSpawnAt(spawnPosition)) return false;
                }
            }
            return true;
        }
    }
}
