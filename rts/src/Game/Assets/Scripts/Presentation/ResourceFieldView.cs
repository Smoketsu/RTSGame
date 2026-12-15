// rts/src/Game/Assets/Scripts/Presentation/ResourceFieldView.cs
// Resource fields on the ground: a ring and three crystal shards on every field tile of sim.Resources, mint for Common and amber for
// Rare (the colours of the skirmish map preview), the shards shrinking with Remaining / Initial and the marker gone once the field
// is depleted. Before this view the plain-ground maps showed no fields at all, so a player (and tutorial_01's "right-click a crystal
// field") had nothing to aim at. Fields are map features the setup screen already shows, so they are drawn whatever the fog.
// Placeholder until crystal models exist. Lives on the SimulationHost object, added by AutoBootstrap. Part of Rts.Game
// (presentation only: it reads ResourceFieldState and never changes it).
using Rts.Game.Bootstrap;
using Rts.Sim;
using Rts.Sim.Data;
using Rts.Sim.Economy;
using UnityEngine;

namespace Rts.Game.Presentation
{
    /// <summary>Draws a marker on each resource field that still holds resources.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SimulationHost))]
    public sealed class ResourceFieldView : MonoBehaviour
    {
        /// <summary>Common field colour. Unit: RGBA, each channel 0 to 1.</summary>
        private static readonly Color CommonColor = new Color(0.40f, 0.91f, 0.82f, 1f);

        /// <summary>Rare field colour. Unit: RGBA, each channel 0 to 1.</summary>
        private static readonly Color RareColor = new Color(1f, 0.80f, 0.41f, 1f);

        /// <summary>Radius of the ground ring around a field. Unit: tiles (world units). Range: below 0.5 so it stays inside its tile.</summary>
        private const float RingRadius = 0.42f;

        /// <summary>Width of the ground ring. Unit: world units.</summary>
        private const float RingWidth = 0.06f;

        /// <summary>Height of the tallest shard on a full field. Unit: world units.</summary>
        private const float ShardHeight = 0.9f;

        /// <summary>Height of a shard on an almost empty field, so it never vanishes before depletion. Unit: fraction of ShardHeight.</summary>
        private const float MinShardFraction = 0.25f;

        /// <summary>Width of a shard. Unit: world units.</summary>
        private const float ShardWidth = 0.16f;

        /// <summary>Height of the ring above the ground. Unit: world units.</summary>
        private const float Lift = 0.05f;

        /// <summary>Shard offsets from the tile centre and their relative heights: x, z (world units), height (fraction).</summary>
        private static readonly Vector3[] Shards =
        {
            new Vector3(0f, 0f, 1f),
            new Vector3(-0.18f, 0.12f, 0.65f),
            new Vector3(0.17f, -0.1f, 0.55f),
        };

        /// <summary>Lines drawn this frame. Presentation only.</summary>
        private readonly LinePool _pool = new LinePool("Resource Field Line");

        /// <summary>The host on the same object. Range: non-null after Awake.</summary>
        private SimulationHost _host;

        /// <summary>Finds the host.</summary>
        private void Awake()
        {
            _host = GetComponent<SimulationHost>();
        }

        /// <summary>Destroys the lines.</summary>
        private void OnDestroy()
        {
            _pool.Dispose();
        }

        /// <summary>Draws every field that is not depleted.</summary>
        private void LateUpdate()
        {
            _pool.Begin();
            Simulation sim = _host.Match;
            if (sim != null)
            {
                foreach (ResourceFieldState field in sim.Resources.All)
                {
                    if (field.IsDepleted)
                    {
                        continue;
                    }
                    // Ground height of the field's tile. Unit: world units.
                    float ground = sim.Terrain[sim.Terrain.IndexOf(field.X, field.Y)].Height * _host.LayerHeightWorldUnits;
                    // Tile centre on the ground. Unit: world units.
                    Vector3 centre = new Vector3(field.X + 0.5f, ground + Lift, field.Y + 0.5f);
                    Color color = field.Kind == ResourceKind.Rare ? RareColor : CommonColor;
                    // Share of the field left. Unit: fraction, 0 to 1.
                    float left = field.Initial > 0 ? Mathf.Clamp01((float)field.Remaining / field.Initial) : 1f;
                    float height = ShardHeight * Mathf.Lerp(MinShardFraction, 1f, left);
                    _pool.Circle(centre, RingRadius, color, RingWidth);
                    foreach (Vector3 shard in Shards)
                    {
                        Vector3 foot = centre + new Vector3(shard.x, 0f, shard.y);
                        _pool.Line(foot, foot + Vector3.up * height * shard.z, color, ShardWidth);
                    }
                }
            }
            _pool.End();
        }
    }
}
