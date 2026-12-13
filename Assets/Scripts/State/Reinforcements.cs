#nullable enable
using HackedDesign.UI.DamageNumbers;
using UnityEngine;

namespace HackedDesign
{
    /// <summary>
    /// Sends guards through the nearest off-screen ReinforcementDoor and shows the +GUARDS tag.
    /// Shared by the Alarm (sightings) and the server hold.
    /// </summary>
    public static class Reinforcements
    {
        private static readonly Color TagColour = new(1f, 0.25f, 0.35f);

        public static int Call(IGame game, int count, Vector3 lastKnownPosition, string reason)
        {
            count = Capped(game, count);
            if (count <= 0)
            {
                Debug.Log($"Reinforcements ({reason}) held back by guard caps");
                return 0;
            }

            var camera = Camera.main;
            var door = game.Level.GetReinforcementDoor(game.Player.Transform.position, camera);
            if (door == null) return 0;

            var spawned = game.EnemyManager.SpawnReinforcements(door, count, lastKnownPosition);
            game.Raid.GuardsSpawned += spawned;
            Debug.Log($"Reinforcements ({reason}): {spawned} guards from {door.name}", door);

            if (spawned > 0 && camera != null && DamageNumberPool.Instance != null)
            {
                DamageNumberPool.Instance.SpawnTag("+GUARDS", TagColour, ScreenEdgePosition(camera, door.transform.position));
            }

            return spawned;
        }

        /// <summary>Trims a wave to the active-guard and per-level caps (0 in either setting means no cap).</summary>
        private static int Capped(IGame game, int count)
        {
            var settings = game.GameSettings;
            if (settings.MaxActiveGuards > 0)
            {
                count = Mathf.Min(count, settings.MaxActiveGuards - game.EnemyManager.ActiveCount());
            }
            if (settings.MaxGuardsPerLevel > 0)
            {
                count = Mathf.Min(count, settings.MaxGuardsPerLevel - game.Raid.GuardsSpawned);
            }
            return count;
        }

        /// <summary>The door's position pulled just inside the screen edge, so the tag shows which side they came from.</summary>
        private static Vector3 ScreenEdgePosition(Camera camera, Vector3 world)
        {
            var v = camera.WorldToViewportPoint(world);
            v.x = Mathf.Clamp(v.x, 0.08f, 0.92f);
            v.y = Mathf.Clamp(v.y, 0.15f, 0.85f);
            var p = camera.ViewportToWorldPoint(v);
            p.z = world.z;
            return p;
        }
    }
}
