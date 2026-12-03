// rts/src/Sim/Factions/Fire/ScorchingMechanic.cs
// Fire signature mechanic shell: Scorching and Burnout (spec: rts/docs/specs/fire_faction.md section 2 and 2b). Part of Rts.Sim.Factions.Fire.
// Package F1 builds only the shell: the mechanic ID, an empty OnMatchStart (no modifier or hook registered yet), an empty OnTick, and a hash that writes the three counts
// the full layout will fill (scorched tiles, buffered scorch requests, Burnout entries; spec 2.5), all 0. Scorching behaviour is package F2 and Burnout behaviour is F3; both fill
// this layout without changing it.
// Fire unit: a unit whose owner's faction has mechanic_id equal to <see cref="MechanicId"/>; the core never names Fire, it compares IDs.
// Every number will come from rts/data/tuning/fire.json (<see cref="Rts.Sim.Data.FireTuning"/>). Determinism: nothing runs yet; later packages use SortedDictionary state, Fix64 only, no random numbers, no clock.
namespace Rts.Sim.Factions.Fire
{
    /// <summary>The Fire faction's Scorching mechanic plug-in (F1: shell only; F2 adds Scorching, F3 adds Burnout).</summary>
    public sealed class ScorchingMechanic : IFactionMechanic
    {
        /// <summary>The mechanic ID that faction data names in mechanic_id. Range: fixed text "scorching".</summary>
        public const string MechanicId = "scorching";

        /// <summary>Stable mechanic ID, equal to <see cref="MechanicId"/>.</summary>
        public string Id => MechanicId;

        /// <summary>Called once at match start. The shell registers no modifier and no hook.</summary>
        /// <param name="sim">The simulation being started. Not used by the shell.</param>
        public void OnMatchStart(Simulation sim)
        {
        }

        /// <summary>Called once per tick in step 8. The shell does nothing.</summary>
        /// <param name="sim">The running simulation. Not used by the shell.</param>
        public void OnTick(Simulation sim)
        {
        }

        /// <summary>Writes the three counts of spec 2.5, in order: scorched tiles, buffered scorch requests, Burnout entries. The shell holds none of them, so each is 0.</summary>
        /// <param name="hasher">The hasher to write to.</param>
        public void WriteHash(Core.StateHasher hasher)
        {
            // Number of scorched tiles held. Unit: tiles. Range: 0 in F1.
            hasher.Write(0);
            // Number of buffered scorch requests at hash time. Unit: requests. Range: always 0 at hash time.
            hasher.Write(0);
            // Number of Burnout entries held. Unit: entries. Range: 0 in F1.
            hasher.Write(0);
        }
    }
}
