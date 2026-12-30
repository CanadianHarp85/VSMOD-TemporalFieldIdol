using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace TemporalField
{
    public static class FieldUtil
    {
        private static readonly Dictionary<string, Regex> regexCache = new Dictionary<string, Regex>();

        /// <summary>Entities a field cares about: creatures (per mode/ignore rules), optionally players and projectiles.</summary>
        public static bool IsTarget(Entity e)
        {
            var cfg = TemporalFieldModSystem.Config;
            if (e == null) return false;
            if (IsProjectile(e)) return cfg.RepelProjectiles;
            if (!e.Alive) return false;
            if (e is EntityPlayer) return cfg.RepelPlayers;
            if (!(e is EntityAgent)) return false; // items, boats, falling blocks, etc.
            return ShouldAffectCode(e.Code);
        }

        // Name check avoids a hard dependency on the survival mod assembly
        // (covers EntityProjectile, EntityThrownStone, EntityThrownBeenade, ...).
        public static bool IsProjectile(Entity e)
        {
            for (Type t = e.GetType(); t != null && t != typeof(Entity); t = t.BaseType)
            {
                string n = t.Name;
                if (n.Contains("Projectile") || n.Contains("Thrown")) return true;
            }
            return false;
        }

        /// <summary>Horizontal outward unit vector from center to entity, plus distance.</summary>
        public static void Outward(Entity e, Vec3d center, Random rand, out double nx, out double nz, out double dist)
        {
            double dx = e.Pos.X - center.X;
            double dz = e.Pos.Z - center.Z;
            dist = Math.Sqrt(dx * dx + dz * dz);
            if (dist < 0.05)
            {
                double a = rand.NextDouble() * Math.PI * 2;
                nx = Math.Cos(a); nz = Math.Sin(a);
                return;
            }
            nx = dx / dist; nz = dz / dist;
        }

        /// <summary>How fast a creature is trying to walk, swim or fly towards the center (0 if it isn't).</summary>
        public static double InwardWalk(Entity e, double nx, double nz)
        {
            var c = (e as EntityAgent)?.Controls;
            if (c == null) return 0;
            double walk = -(c.WalkVector.X * nx + c.WalkVector.Z * nz);
            double fly = -(c.FlyVector.X * nx + c.FlyVector.Z * nz);
            return Math.Max(0, Math.Max(walk, fly));
        }

        /// <summary>Turn an inward-flying projectile back outward.</summary>
        public static void Deflect(Entity e, double nx, double nz)
        {
            var m = e.Pos.Motion;
            double inward = -(m.X * nx + m.Z * nz);
            if (inward <= 0) return;
            double speed = Math.Sqrt(m.X * m.X + m.Z * m.Z) * TemporalFieldModSystem.Config.ProjectileBounce;
            m.X = nx * speed;
            m.Z = nz * speed;
            m.Y = Math.Max(m.Y, 0.02);
        }

        public static bool ShouldAffectCode(AssetLocation code)
        {
            if (code == null) return false;
            var cfg = TemporalFieldModSystem.Config;
            string c = code.ToString();
            if (MatchesAny(c, cfg.IgnoreEntityCodes)) return false;
            if (string.Equals(cfg.Mode, "List", StringComparison.OrdinalIgnoreCase))
                return MatchesAny(c, cfg.RepelEntityCodes);
            return true;
        }

        public static bool MatchesAny(string code, List<string> patterns)
        {
            if (patterns == null || code == null) return false;
            foreach (var p in patterns)
            {
                if (string.IsNullOrWhiteSpace(p)) continue;
                string pat = p.Contains(':') ? p : "game:" + p;
                Regex rx;
                lock (regexCache)
                {
                    if (!regexCache.TryGetValue(pat, out rx))
                    {
                        rx = new Regex("^" + Regex.Escape(pat).Replace("\\*", ".*") + "$",
                            RegexOptions.IgnoreCase | RegexOptions.Compiled);
                        regexCache[pat] = rx;
                    }
                }
                if (rx.IsMatch(code)) return true;
            }
            return false;
        }
    }
}
