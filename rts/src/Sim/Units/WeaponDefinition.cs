// rts/src/Sim/Units/WeaponDefinition.cs
// Immutable description of a unit's one weapon, parsed from the "weapon" object of a unit file. Part of
// Rts.Sim.Units. The combat system (Rts.Sim.Combat) reads it every tick; every number comes from data (rule 3).
using System;
using Rts.Sim.Core;

namespace Rts.Sim.Units
{
    /// <summary>One weapon: damage per hit, damage type, range, cooldown and which movement layers it can hit. Never changes during a match.</summary>
    public sealed class WeaponDefinition
    {
        /// <summary>
        /// Largest range that counts as melee. Unit: tiles (edge to edge). Range: fixed schema constant, 1.5. A schema
        /// constant (it classifies a weapon for presentation and AI), not a tuning value.
        /// </summary>
        public static readonly Fix64 MeleeMaxRangeTiles = Fix64.Parse("1.5");

        /// <summary>Damage dealt by one hit before the damage table and modifiers. Unit: health points. Range: greater than 0.</summary>
        public Fix64 Damage { get; }

        /// <summary>Name of the damage type, a key of the combat damage table (tuning/combat.json). Range: non-empty text, checked by the loader against the table.</summary>
        public string DamageType { get; }

        /// <summary>Reach measured between the two units' edges (centre distance minus both radii). Unit: tiles (fixed-point). Range: greater than 0.</summary>
        public Fix64 RangeTiles { get; }

        /// <summary>Time between two hits. Unit: seconds (fixed-point). Range: greater than 0; converted to whole ticks (at least 1) by the combat system.</summary>
        public Fix64 CooldownSeconds { get; }

        /// <summary>True when the weapon may hit units on the ground layer.</summary>
        public bool CanTargetGround { get; }

        /// <summary>True when the weapon may hit units on the water layer.</summary>
        public bool CanTargetWater { get; }

        /// <summary>True when the weapon may hit units on the air layer.</summary>
        public bool CanTargetAir { get; }

        /// <summary>True when every landed hit counts as a drench hit on an air target (Spoutling): three hits ground it, each slows it. Range: true or false; false for every other weapon. Set by the optional applies_drench key of the weapon object.</summary>
        public bool AppliesDrench { get; }

        /// <summary>Largest hit delay the schema accepts. Unit: ticks. Range: fixed schema bound, 10.</summary>
        public const int MaxHitDelayTicks = 10;

        /// <summary>Ticks between firing and the hit landing; the hit is bound to its target at fire time. Unit: ticks. Range: 0 to <see cref="MaxHitDelayTicks"/>; 0 for a melee weapon.</summary>
        public int HitDelayTicks { get; }

        /// <summary>Largest blast radius the schema accepts. Unit: tiles. Range: fixed schema bound, 4.</summary>
        public const int MaxSplashRadiusTiles = 4;

        /// <summary>Radius of the blast around the point a hit lands; 0 means no blast (combat_mechanics.md 1.4). Unit: tiles (fixed-point). Range: 0 to <see cref="MaxSplashRadiusTiles"/>; 0 when absent.</summary>
        public Fix64 SplashRadiusTiles { get; }

        /// <summary>Smallest structure damage multiplier the schema accepts. Unit: multiplier of damage. Range: fixed schema bound, 0.1.</summary>
        public static readonly Fix64 MinStructureDamageMultiplier = Fix64.Parse("0.1");

        /// <summary>Largest structure damage multiplier the schema accepts. Unit: multiplier of damage. Range: fixed schema bound, 4.</summary>
        public static readonly Fix64 MaxStructureDamageMultiplier = Fix64.FromInt(4);

        /// <summary>Extra multiplier on this weapon's damage against structures (footprint buildings and Rooted HQs), applied after the damage table (combat_mechanics.md 2.1). Unit: multiplier of damage (fixed-point). Range: 0.1 to 4; 1 (no bonus) when absent.</summary>
        public Fix64 StructureDamageMultiplier { get; }

        /// <summary>
        /// True when the weapon may also hit units whose effective layer is Air, but only while the attacker stands on a flooded tile (combat_mechanics.md 3.1).
        /// <see cref="CanTarget"/> does not see it (it answers the static layer list); CombatSystem.CanHitLayer does. Unit: boolean. Range: true or false; false when absent; never true when <see cref="CanTargetAir"/> is true.
        /// </summary>
        public bool CanTargetAirOnWater { get; }

        /// <summary>Smallest air damage multiplier the schema accepts. Unit: multiplier of damage. Range: fixed schema bound, 0.1.</summary>
        public static readonly Fix64 MinAirDamageMultiplier = Fix64.Parse("0.1");

        /// <summary>Largest air damage multiplier the schema accepts. Unit: multiplier of damage. Range: fixed schema bound, 4.</summary>
        public static readonly Fix64 MaxAirDamageMultiplier = Fix64.FromInt(4);

        /// <summary>Extra multiplier on this weapon's damage against targets whose effective layer is Air, applied after the structure multiplier (earth_faction.md C3). Unit: multiplier of damage (fixed-point). Range: 0.1 to 4; 1 (no change) when absent.</summary>
        public Fix64 AirDamageMultiplier { get; }

        /// <summary>True when <see cref="RangeTiles"/> is at most <see cref="MeleeMaxRangeTiles"/>.</summary>
        public bool IsMelee => RangeTiles <= MeleeMaxRangeTiles;

        /// <summary>Builds a weapon, validating every range. The loader turns a failure into an error naming the file and field.</summary>
        /// <param name="damage">Damage per hit, greater than 0.</param>
        /// <param name="damageType">Damage type name, non-empty.</param>
        /// <param name="rangeTiles">Range in tiles, greater than 0.</param>
        /// <param name="cooldownSeconds">Seconds between hits, greater than 0.</param>
        /// <param name="canTargetGround">May hit the ground layer.</param>
        /// <param name="canTargetWater">May hit the water layer.</param>
        /// <param name="canTargetAir">May hit the air layer.</param>
        /// <param name="appliesDrench">True when each landed hit calls the status system's drench rule. Default false.</param>
        /// <param name="hitDelayTicks">Ticks between firing and landing. Unit: ticks. Range: 0 to 10; 0 for melee. Default 0.</param>
        /// <param name="splashRadiusTiles">Blast radius. Unit: tiles. Range: 0 to 4; 0 (the default) means no blast.</param>
        /// <param name="structureDamageMultiplier">Multiplier on damage against structures. Unit: multiplier. Range: 0.1 to 4; null (the default) means 1.</param>
        /// <param name="canTargetAirOnWater">True to let the weapon also hit flyers while the attacker stands on a flooded tile. Unit: boolean. Range: false when <paramref name="canTargetAir"/> is true.</param>
        /// <param name="airDamageMultiplier">Multiplier on damage against targets whose effective layer is Air. Unit: multiplier. Range: 0.1 to 4; null (the default) means 1.</param>
        public WeaponDefinition(Fix64 damage, string damageType, Fix64 rangeTiles, Fix64 cooldownSeconds,
            bool canTargetGround, bool canTargetWater, bool canTargetAir, bool appliesDrench = false, int hitDelayTicks = 0,
            Fix64 splashRadiusTiles = default, Fix64? structureDamageMultiplier = null, bool canTargetAirOnWater = false, Fix64? airDamageMultiplier = null)
        {
            if (damage <= Fix64.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(damage), "weapon damage must be greater than 0.");
            }
            if (string.IsNullOrEmpty(damageType))
            {
                throw new ArgumentException("weapon damage_type must not be empty.", nameof(damageType));
            }
            if (rangeTiles <= Fix64.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(rangeTiles), "weapon range_tiles must be greater than 0.");
            }
            if (cooldownSeconds <= Fix64.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(cooldownSeconds), "weapon cooldown_seconds must be greater than 0.");
            }
            if (!canTargetGround && !canTargetWater && !canTargetAir)
            {
                throw new ArgumentException("weapon can_target must allow at least one layer.", nameof(canTargetGround));
            }
            if (hitDelayTicks < 0 || hitDelayTicks > MaxHitDelayTicks)
            {
                throw new ArgumentOutOfRangeException(nameof(hitDelayTicks), "weapon hit_delay_ticks must be 0 to " + MaxHitDelayTicks + ".");
            }
            if (hitDelayTicks > 0 && rangeTiles <= MeleeMaxRangeTiles)
            {
                throw new ArgumentOutOfRangeException(nameof(hitDelayTicks), "must be 0 for a melee weapon (range_tiles 1.5 or less)");
            }
            if (splashRadiusTiles < Fix64.Zero || splashRadiusTiles > Fix64.FromInt(MaxSplashRadiusTiles))
            {
                throw new ArgumentOutOfRangeException(nameof(splashRadiusTiles), "weapon splash_radius_tiles must be 0 to " + MaxSplashRadiusTiles + ".");
            }
            // Structure multiplier to store. Unit: multiplier of damage. Range: 0.1 to 4.
            Fix64 structureMultiplier = structureDamageMultiplier ?? Fix64.One;
            if (structureMultiplier < MinStructureDamageMultiplier || structureMultiplier > MaxStructureDamageMultiplier)
            {
                throw new ArgumentOutOfRangeException(nameof(structureDamageMultiplier), "weapon structure_damage_multiplier must be 0.1 to 4.");
            }
            // Air multiplier to store. Unit: multiplier of damage. Range: 0.1 to 4.
            Fix64 airMultiplier = airDamageMultiplier ?? Fix64.One;
            if (airMultiplier < MinAirDamageMultiplier || airMultiplier > MaxAirDamageMultiplier)
            {
                throw new ArgumentOutOfRangeException(nameof(airDamageMultiplier), "weapon air_damage_multiplier must be 0.1 to 4.");
            }
            if (canTargetAirOnWater && canTargetAir)
            {
                throw new ArgumentException("weapon can_target_air_on_water is redundant: can_target already lists air.", nameof(canTargetAirOnWater));
            }
            Damage = damage;
            DamageType = damageType;
            RangeTiles = rangeTiles;
            CooldownSeconds = cooldownSeconds;
            CanTargetGround = canTargetGround;
            CanTargetWater = canTargetWater;
            CanTargetAir = canTargetAir;
            AppliesDrench = appliesDrench;
            HitDelayTicks = hitDelayTicks;
            SplashRadiusTiles = splashRadiusTiles;
            StructureDamageMultiplier = structureMultiplier;
            CanTargetAirOnWater = canTargetAirOnWater;
            AirDamageMultiplier = airMultiplier;
        }

        /// <summary>True when the weapon may hit a unit on <paramref name="layer"/>.</summary>
        /// <param name="layer">The target's movement layer.</param>
        public bool CanTarget(MovementLayer layer)
        {
            switch (layer)
            {
                case MovementLayer.Ground: return CanTargetGround;
                case MovementLayer.Water: return CanTargetWater;
                case MovementLayer.Air: return CanTargetAir;
                default: return false;
            }
        }

        /// <summary>Feeds every field into a hash in a fixed order (used by the content digest).</summary>
        public void WriteHash(StateHasher hasher)
        {
            hasher.Write(Damage);
            hasher.Write(DamageType);
            hasher.Write(RangeTiles);
            hasher.Write(CooldownSeconds);
            hasher.Write(CanTargetGround);
            hasher.Write(CanTargetWater);
            hasher.Write(CanTargetAir);
            hasher.Write(AppliesDrench);
            hasher.Write(HitDelayTicks);
            hasher.Write(SplashRadiusTiles);
            hasher.Write(StructureDamageMultiplier);
            hasher.Write(CanTargetAirOnWater);
            hasher.Write(AirDamageMultiplier);
        }
    }
}
