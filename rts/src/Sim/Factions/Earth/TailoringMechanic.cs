// rts/src/Sim/Factions/Earth/TailoringMechanic.cs
// Earth signature mechanic: Tailoring (spec: rts/docs/specs/earth_faction.md section 2). This is the E1 shell: the mechanic is registered under
// its ID so Earth data loads and a match with an Earth player starts, but Attunement (E2), Recasting (E3) and raised ground (E5) are not built yet,
// so OnMatchStart and OnTick do nothing and WriteHash writes the four counts of the final layout as zero. Part of Rts.Sim.Factions.Earth.
// Tailoring unit: a unit whose owner's faction has mechanic_id equal to <see cref="MechanicId"/>; the core never names Earth, it compares IDs.
// Determinism: no state, no random numbers, no clock; later packages keep their state in sorted collections written in the order of 2.6.
using Rts.Sim.Core;

namespace Rts.Sim.Factions.Earth
{
    /// <summary>The Earth faction's Tailoring mechanic plug-in (shell: no behaviour yet).</summary>
    public sealed class TailoringMechanic : IFactionMechanic
    {
        /// <summary>The mechanic ID that faction data names in mechanic_id. Range: fixed text "tailoring".</summary>
        public const string MechanicId = "tailoring";

        /// <summary>Stable mechanic ID, equal to <see cref="MechanicId"/>.</summary>
        public string Id => MechanicId;

        /// <summary>Does nothing in E1 (E2 registers the incoming-hit hook here, E5 the speed modifier).</summary>
        /// <param name="sim">The simulation being started.</param>
        public void OnMatchStart(Simulation sim)
        {
        }

        /// <summary>Does nothing in E1 (E2 to E5 add their per-tick steps here, in the order of earth_faction.md 2.1).</summary>
        /// <param name="sim">The running simulation.</param>
        public void OnTick(Simulation sim)
        {
        }

        /// <summary>
        /// Writes the four counts of the hash layout of earth_faction.md 2.6, all zero until later packages fill them: Attunement entries, hit-buffer
        /// victims (always 0 at hash time), raised tiles and raise cooldown entries.
        /// </summary>
        /// <param name="hasher">The state hasher of the running hash.</param>
        public void WriteHash(StateHasher hasher)
        {
            hasher.Write(0);
            hasher.Write(0);
            hasher.Write(0);
            hasher.Write(0);
        }
    }
}
