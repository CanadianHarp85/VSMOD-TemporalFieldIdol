using System.Collections.Generic;

namespace TemporalField
{
    public class IdolSettings
    {
        /// <summary>Horizontal push radius in blocks.</summary>
        public double Radius;
        /// <summary>Reach above and below the idol in blocks.</summary>
        public double VerticalRadius;
        /// <summary>Block natural spawns inside the push radius.</summary>
        public bool PreventSpawns = true;
    }

    /// <summary>
    /// Saved to ModConfig/temporalfield.json on first run. Edit, then restart the world/server.
    /// </summary>
    public class TemporalFieldConfig
    {
        // ---------- Idols ----------
        public IdolSettings WoodIdol = new IdolSettings { Radius = 6, VerticalRadius = 4 };
        public IdolSettings MetalIdol = new IdolSettings { Radius = 11, VerticalRadius = 6 };

        /// <summary>Push added per tick at the edge of an idol's field.</summary>
        public double MinPush = 0.03;
        /// <summary>Push added per tick right next to an idol.</summary>
        public double MaxPush = 0.12;

        // ---------- Metal Block ----------
        /// <summary>Barrier radius in blocks (15 = 30 across). Creatures outside cannot cross in (no push).</summary>
        public double BlockBarrierRadius = 15;
        public double BlockBarrierVerticalRadius = 16;
        /// <summary>Temporal gears per stage. Stage 1 activates, 2 widens, 3 (full) widens again and lights it.</summary>
        public int GearsPerStage = 12;
        /// <summary>Spawn-blocking chunk radius at stage 1 (1 = 3x3 chunks). +1 per stage up to stage 3 (7x7).</summary>
        public int BaseChunkRadius = 1;
        public bool BlockDeflectsProjectiles = true;
        /// <summary>Outward speed given to creatures caught inside when the barrier is up.</summary>
        public double BarrierThrowStrength = 0.45;
        /// <summary>Hammers that count for charging the Metal Block (iron or better).</summary>
        public List<string> HammerCodes;

        // ---------- Shared ----------
        public int TickIntervalMs = 100;
        /// <summary>Projectiles flying inward leave with this fraction of their speed.</summary>
        public double ProjectileBounce = 0.6;
        /// <summary>"All" = every creature except IgnoreEntityCodes. "List" = only RepelEntityCodes.</summary>
        public string Mode = "All";
        public List<string> RepelEntityCodes;
        public List<string> IgnoreEntityCodes;
        /// <summary>
        /// Only these creatures are stopped from spawning (rift creatures by default).
        /// Wolves, foxes, bears and other animals still spawn normally. Wildcards (*) allowed.
        /// </summary>
        public List<string> SpawnBlockEntityCodes;
        public bool RepelPlayers = false;
        public bool RepelProjectiles = true;

        // Lists default to null so a saved config never gets defaults appended twice on load.
        public void ApplyDefaults()
        {
            HammerCodes ??= new List<string> { "game:hammer-iron", "game:hammer-meteoriciron", "game:hammer-steel" };
            RepelEntityCodes ??= new List<string>
            {
                "game:drifter-*", "game:locust-*", "game:bowtorn-*", "game:shiver-*", "game:bell-*",
                "game:wolf-*", "game:bear-*", "game:hyena-*"
            };
            SpawnBlockEntityCodes ??= new List<string>
            {
                "game:drifter-*", "game:locust-*", "game:bowtorn-*", "game:shiver-*", "game:bell-*"
            };
            IgnoreEntityCodes ??= new List<string>
            {
                "game:eidolon*", "game:erel*", "game:armorstand*", "game:strawdummy*", "game:mannequin*"
            };
            WoodIdol ??= new IdolSettings { Radius = 6, VerticalRadius = 4 };
            MetalIdol ??= new IdolSettings { Radius = 11, VerticalRadius = 6 };
            if (GearsPerStage < 1) GearsPerStage = 12;
        }
    }
}
