// rts/src/Sim/Data/DataLoader.cs
// Turns the text of the files under rts/data into a validated DataSet (ADR-002). Part of Rts.Sim.Data.
// The loader does no file IO: hosts pass DataSourceFile pairs. Files are processed in ordinal path order so the
// first error reported is the same on every machine. Every error is a DataValidationException that names the file
// (the first words of the message) and the field. Folder routing: tuning/, units/<faction>/, factions/, maps/, cycles/, ai/.
// The ai/ folder holds skirmish AI profiles (ai/<id>.json): the loader checks only the header and that "id" matches the file
// name, then hands the parsed tree to DataSet.AiProfiles; the Rts.Ai assembly validates the rest (AiProfile.Parse), because
// the simulation never reads AI profiles and must not depend on the AI. ai/walls/<map id>.json (authored wall lines, P4-0) goes
// the same way into DataSet.AiWallLines; the loader checks only header and id, never reads the contents, and neither the content
// digest nor the state hash covers it.
// Exception: the scripts/ folder is skipped. Scripted command streams (the headless harness, the Unity bootstrap and
// later campaign missions) live there and are parsed by CommandScript, not by this loader. Everything else is strict:
// unknown folders, unknown keys, missing keys, wrong types, out-of-range values, dangling references and a
// $schema_version other than 1 are all errors; nothing else is silently ignored.
// Line endings: every file's text is normalised first (CRLF and a lone CR become LF) and everything after that, including the
// tuning hash that goes into Simulation.ContentDigest, reads the normalised text. A Windows checkout that turned the data
// files into CRLF therefore loads, hashes and simulates exactly like the LF original.
using System;
using System.Collections.Generic;
using Rts.Sim.Core;
using Rts.Sim.Factions;
using Rts.Sim.Units;

namespace Rts.Sim.Data
{
    /// <summary>Static entry point of the data loader.</summary>
    public static class DataLoader
    {
        /// <summary>Key every data file carries to say which layout version it uses.</summary>
        public const string SchemaVersionKey = "$schema_version";

        /// <summary>Key every data file carries with a sentence saying what the file is for.</summary>
        public const string DocKey = "$doc";

        /// <summary>The only schema version this build reads. Range: exactly 1. Later phases add migrations (ADR-002).</summary>
        public const int SupportedSchemaVersion = 1;

        /// <summary>
        /// Name of the data folder holding scripted command streams. Files under it are ignored by <see cref="Load"/>;
        /// <see cref="CommandScript"/> parses them. Range: fixed folder name, "scripts".
        /// </summary>
        public const string ScriptsFolder = "scripts";

        /// <summary>
        /// Name of the data folder holding skirmish AI profiles (ai/&lt;id&gt;.json). The loader checks each file's header and id and
        /// stores the parsed tree in <see cref="DataSet.AiProfiles"/>; Rts.Ai.AiProfile.Parse validates the contents. Range: fixed folder name, "ai".
        /// </summary>
        public const string AiFolder = "ai";

        /// <summary>Name of the sub-folder of <see cref="AiFolder"/> holding authored AI wall lines (ai/walls/&lt;map id&gt;.json). Range: fixed folder name, "walls".</summary>
        public const string AiWallsFolder = "walls";

        /// <summary>Largest allowed value of a health, cost or similar unit field. Unit: points or resource units. Range: fixed validation bound, not a tuning value.</summary>
        private const string MaxStatText = "100000";

        /// <summary>
        /// Parses and validates every file and builds the data set. Throws <see cref="DataValidationException"/> on the first problem.
        /// </summary>
        /// <param name="files">Every data file, in any order. Paths are data-root-relative with forward slashes.</param>
        public static DataSet Load(IEnumerable<DataSourceFile> files)
        {
            if (files == null)
            {
                throw new ArgumentNullException(nameof(files));
            }
            // Files by path in ordinal order; also rejects duplicate paths.
            SortedDictionary<string, DataSourceFile> byPath = new SortedDictionary<string, DataSourceFile>(StringComparer.Ordinal);
            foreach (DataSourceFile file in files)
            {
                if (file == null)
                {
                    throw new ArgumentException("The file list contains a null entry.", nameof(files));
                }
                if (byPath.ContainsKey(file.Path))
                {
                    throw new DataValidationException(file.Path, string.Empty, "appears twice in the file list");
                }
                // The file with its text in LF form; the loader and the tuning hash only ever see this copy.
                byPath.Add(file.Path, new DataSourceFile(file.Path, NormaliseLineEndings(file.Text)));
            }

            // Parsed tuning roots by path.
            SortedDictionary<string, JsonValue> tuningRoots = new SortedDictionary<string, JsonValue>(StringComparer.Ordinal);
            // Unit, faction, map and cycle results by ID, plus the file each came from for cross-reference errors.
            ContentCatalog content = new ContentCatalog();
            // Map definitions by ID, in ordinal ID order.
            SortedDictionary<string, MapDefinition> maps = new SortedDictionary<string, MapDefinition>(StringComparer.Ordinal);
            // Cycle definitions by ID, in ordinal ID order.
            SortedDictionary<string, CycleDefinition> cycles = new SortedDictionary<string, CycleDefinition>(StringComparer.Ordinal);
            // Data file each cycle came from, by cycle ID, for the whole-folder play-style check.
            SortedDictionary<string, string> cycleFiles = new SortedDictionary<string, string>(StringComparer.Ordinal);
            // Unit ID mapped to the data file that defined it, for cross-reference errors.
            SortedDictionary<string, string> unitFiles = new SortedDictionary<string, string>(StringComparer.Ordinal);
            // File path per research ID, for error messages. Range: every research ID read.
            SortedDictionary<string, string> researchFiles = new SortedDictionary<string, string>(StringComparer.Ordinal);
            // Faction file roots by faction ID, kept for the unit-list reference check.
            SortedDictionary<string, JsonValue> factionRoots = new SortedDictionary<string, JsonValue>(StringComparer.Ordinal);
            // Authored AI wall-line trees by map ID (ai/walls/<map id>.json); never read by the simulation. Range: one entry per file.
            SortedDictionary<string, JsonValue> aiWallLines = new SortedDictionary<string, JsonValue>(StringComparer.Ordinal);
            // Skirmish AI profile roots by profile ID, in ordinal ID order; validated by Rts.Ai, not here.
            SortedDictionary<string, JsonValue> aiProfiles = new SortedDictionary<string, JsonValue>(StringComparer.Ordinal);

            // Combat tuning, parsed ahead of the main loop because unit files are validated against its armour and damage
            // types. Null when tuning/combat.json was not supplied (reported below as a missing tuning file).
            CombatTuning? combatTuning = null;
            if (byPath.TryGetValue(CombatTuning.FilePath, out DataSourceFile? combatFile))
            {
                // Parsed combat file; syntax and header errors name the file.
                JsonValue combatRoot = JsonReader.Parse(combatFile.Text, combatFile.Path);
                CheckHeader(combatRoot);
                combatTuning = new CombatTuning(combatRoot);
            }

            foreach (KeyValuePair<string, DataSourceFile> pair in byPath)
            {
                // Path of the file being processed.
                string path = pair.Key;
                // Path split into folders and file name.
                string[] parts = path.Split('/');
                if (!path.EndsWith(".json", StringComparison.Ordinal))
                {
                    throw new DataValidationException(path, string.Empty, "is not a .json data file");
                }
                if (parts[0] == ScriptsFolder)
                {
                    // Scripted command streams live here (harness default script, Unity bootstrap, later campaign missions).
                    // CommandScript parses them with its own schema; the loader neither reads nor validates them.
                    continue;
                }
                // Parsed document; syntax errors name the file, line and column.
                JsonValue root = JsonReader.Parse(pair.Value.Text, path);
                CheckHeader(root);
                switch (parts[0])
                {
                    case "tuning":
                        tuningRoots.Add(path, root);
                        break;
                    case "units":
                        {
                            // Unit definition read from this file. Range: validated by ReadUnit.
                            UnitDefinition unit = ReadUnit(root, path, parts,
                                combatTuning ?? throw new DataValidationException(CombatTuning.FilePath, string.Empty, "is missing; every tuning file is required"));
                            AddUnit(content, unit, path);
                            unitFiles.Add(unit.Id, path);
                            break;
                        }
                    case "research":
                        {
                            // Research definition read from this file. Range: validated by ReadResearch.
                            ResearchDefinition research = ReadResearch(root, path, parts);
                            if (content.Researches.ContainsKey(research.Id))
                            {
                                throw new DataValidationException(path, "id", "duplicates the research id '" + research.Id + "' defined elsewhere");
                            }
                            content.AddResearch(research);
                            researchFiles.Add(research.Id, path);
                            break;
                        }
                    case "factions":
                        {
                            // Faction definition read from this file. Range: validated by ReadFaction.
                            FactionDefinition faction = ReadFaction(root, path, parts);
                            content.AddFaction(faction);
                            factionRoots.Add(faction.Id, root);
                            break;
                        }
                    case "maps":
                        {
                            // Map definition read from this file. Range: validated by ReadMap.
                            MapDefinition map = ReadMap(root, path, parts);
                            maps.Add(map.Id, map);
                            break;
                        }
                    case "cycles":
                        {
                            // Cycle definition read from this file. Range: validated by ReadCycle.
                            CycleDefinition cycle = ReadCycle(root, path, parts);
                            cycles.Add(cycle.Id, cycle);
                            cycleFiles.Add(cycle.Id, path);
                            break;
                        }
                    case AiFolder:
                        {
                            if (parts.Length == 3 && parts[1] == AiWallsFolder)
                            {
                                // Map ID the lines belong to, equal to the file name. Range: lower-case letters, digits and underscores.
                                string wallMapId = ReadId(root, StemOf(parts), false);
                                aiWallLines.Add(wallMapId, root);
                                break;
                            }
                            CheckDepth(path, parts, 2, "ai/<id>.json");
                            // Profile ID, equal to the file name. Range: lower-case letters, digits and underscores.
                            string profileId = ReadId(root, StemOf(parts), false);
                            aiProfiles.Add(profileId, root);
                            break;
                        }
                    default:
                        throw new DataValidationException(path, string.Empty,
                            "is not under a known data folder (tuning/, units/, research/, factions/, maps/, cycles/, ai/ or scripts/)");
                }
            }

            CheckCycleSet(cycles, cycleFiles);
            // Typed tuning built from every tuning file together. Range: every tuning file present.
            Tuning tuning = BuildTuning(tuningRoots);
            // Digest of the tuning texts in ordinal path order, so any tuning edit changes the content digest, except tuning/harness_batch.json, which is left out below.
            StateHasher tuningHasher = new StateHasher();
            foreach (KeyValuePair<string, JsonValue> pair in tuningRoots)
            {
                if (pair.Key == HarnessBatchTuning.FilePath)
                {
                    // Read by the balance harness only, so it must not change the content digest (Tuning.SourceDigest). Nothing in Rts.Sim or Rts.Ai may read Tuning.HarnessBatch during a step: peers with different files would desync unnoticed.
                    continue;
                }
                tuningHasher.Write(pair.Key);
                tuningHasher.Write(byPath[pair.Key].Text);
            }
            tuning.SetSourceDigest(tuningHasher.Hash);
            CheckQuakePathsClearOfSpawns(maps, tuning.Economy.StartingWorkerSearchRadiusTiles);
            CheckReferences(content, unitFiles, researchFiles, factionRoots);
            // The Earth tuning lists (recast stations, raisers) name units; they can only be checked once the catalog is complete.
            tuning.Earth.CheckReferences(content, EarthTuning.FilePath);
            // The Fire tuning lists (scorching and Burnout units) name units, and the boil depth is bounded by the terrain tuning; checked once the catalog is complete.
            tuning.Fire.CheckReferences(content, tuning.Terrain, tuning.Combat, FireTuning.FilePath);
            CheckRequirementCycles(content, unitFiles);
            content.SetCombatRules(tuning.Combat.CreateRules());
            return new DataSet(content, tuning, maps, cycles, aiProfiles, aiWallLines);
        }

        // ---------------------------------------------------------------- shared checks

        /// <summary>
        /// Converts every CRLF pair and every lone CR to LF, so the same data gives the same text (and the same tuning hash) whether
        /// the checkout used Windows or Unix line endings. Text without a CR is returned as is.
        /// </summary>
        /// <param name="text">File text in any line-ending style. Not null.</param>
        internal static string NormaliseLineEndings(string text)
        {
            if (text.IndexOf('\r') < 0)
            {
                return text;
            }
            return text.Replace("\r\n", "\n").Replace('\r', '\n');
        }

        /// <summary>Checks the root is an object with a supported $schema_version and a non-empty $doc.</summary>
        private static void CheckHeader(JsonValue root)
        {
            if (root.Kind != JsonKind.Object)
            {
                throw root.Fail("the top level must be a JSON object (found " + root.Kind.ToString().ToLowerInvariant() + ")");
            }
            // Layout version declared by the file.
            int version = root.Require(SchemaVersionKey).AsInt();
            if (version != SupportedSchemaVersion)
            {
                throw root.Require(SchemaVersionKey).Fail("must be " + SupportedSchemaVersion
                    + " (this build only reads schema version " + SupportedSchemaVersion + "; found " + version + ")");
            }
            root.RequireNonEmptyString(DocKey);
        }

        /// <summary>
        /// Checks that <c>id</c> equals the value implied by the file path, and that it uses only lower-case letters,
        /// digits and underscores (plus dots for unit IDs).
        /// </summary>
        /// <param name="root">The file's root object.</param>
        /// <param name="expected">The ID the file path implies.</param>
        /// <param name="allowDot">True for unit IDs, which have the form faction.name.</param>
        private static string ReadId(JsonValue root, string expected, bool allowDot)
        {
            // The id as written in the file.
            string id = root.RequireNonEmptyString("id");
            // Index into the ID text. Unit: characters. Range: 0 to id length - 1.
            for (int i = 0; i < id.Length; i++)
            {
                // Character being checked.
                char c = id[i];
                // True when the character is allowed in an ID.
                bool ok = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || (allowDot && c == '.');
                if (!ok)
                {
                    throw root.Require("id").Fail("may only contain lower-case letters, digits and underscores"
                        + (allowDot ? " and dots" : string.Empty) + " (found '" + id + "')");
                }
            }
            if (!string.Equals(id, expected, StringComparison.Ordinal))
            {
                throw root.Require("id").Fail("must be '" + expected + "' to match the file path (found '" + id + "')");
            }
            return id;
        }

        /// <summary>Returns the file name without folders and without ".json".</summary>
        private static string StemOf(string[] parts)
        {
            // Last path segment, such as "windrunner.json".
            string name = parts[parts.Length - 1];
            return name.Substring(0, name.Length - ".json".Length);
        }

        /// <summary>Fails unless the path has exactly <paramref name="depth"/> segments, with a message telling the designer where the file belongs.</summary>
        private static void CheckDepth(string path, string[] parts, int depth, string shape)
        {
            if (parts.Length != depth || StemOf(parts).Length == 0)
            {
                throw new DataValidationException(path, string.Empty, "is in the wrong place; expected " + shape);
            }
        }

        // ---------------------------------------------------------------- tuning

        /// <summary>Builds the typed tuning classes, requiring every known file and rejecting unknown ones.</summary>
        private static Tuning BuildTuning(SortedDictionary<string, JsonValue> roots)
        {
            foreach (string path in roots.Keys)
            {
                if (path != MatchTuning.FilePath && path != HqTuning.FilePath && path != MomentumTuning.FilePath
                    && path != StatusTuning.FilePath && path != FloodTuning.FilePath && path != SupplyTuning.FilePath
                    && path != EarthTuning.FilePath && path != FireTuning.FilePath && path != OnlineTuning.FilePath && path != HarnessTuning.FilePath
                    && path != TerrainTuning.FilePath && path != CombatTuning.FilePath && path != EconomyTuning.FilePath
                    && path != HarnessBatchTuning.FilePath)
                {
                    throw new DataValidationException(path, string.Empty, "is not a known tuning file");
                }
            }
            return new Tuning(
                new MatchTuning(RequireTuningRoot(roots, MatchTuning.FilePath)),
                new HqTuning(RequireTuningRoot(roots, HqTuning.FilePath)),
                new MomentumTuning(RequireTuningRoot(roots, MomentumTuning.FilePath)),
                new StatusTuning(RequireTuningRoot(roots, StatusTuning.FilePath)),
                new FloodTuning(RequireTuningRoot(roots, FloodTuning.FilePath)),
                new SupplyTuning(RequireTuningRoot(roots, SupplyTuning.FilePath)),
                new EarthTuning(RequireTuningRoot(roots, EarthTuning.FilePath)),
                new FireTuning(RequireTuningRoot(roots, FireTuning.FilePath)),
                new OnlineTuning(RequireTuningRoot(roots, OnlineTuning.FilePath)),
                new HarnessTuning(RequireTuningRoot(roots, HarnessTuning.FilePath)),
                new TerrainTuning(RequireTuningRoot(roots, TerrainTuning.FilePath)),
                new CombatTuning(RequireTuningRoot(roots, CombatTuning.FilePath)),
                new EconomyTuning(RequireTuningRoot(roots, EconomyTuning.FilePath)),
                new HarnessBatchTuning(RequireTuningRoot(roots, HarnessBatchTuning.FilePath)));
        }

        /// <summary>Looks up a tuning file's parsed root, failing with a file-level error when the file was not supplied.</summary>
        private static JsonValue RequireTuningRoot(SortedDictionary<string, JsonValue> roots, string path)
        {
            if (!roots.TryGetValue(path, out JsonValue? root))
            {
                throw new DataValidationException(path, string.Empty, "is missing; every tuning file is required");
            }
            return root;
        }

        // ---------------------------------------------------------------- units

        /// <summary>Reads units/&lt;faction&gt;/&lt;name&gt;.json.</summary>
        private static UnitDefinition ReadUnit(JsonValue root, string path, string[] parts, CombatTuning combat)
        {
            CheckDepth(path, parts, 3, "units/<faction>/<name>.json");
            root.RejectUnknownKeys("id", "display_name", "faction_id", "kind", "layer", "max_health",
                "speed_tiles_per_second", "supply", "radius_tiles", "cost_common", "cost_rare", "armour_type", "sight_range_tiles", "airborne_sight_range_tiles", "weapon",
                "hq", "build_seconds", "can_gather", "is_drop_off", "trains", "requires", "researches", "is_static_defence", "is_wall", "is_gate", "footprint", "provides_supply",
                "flood_source_output_per_second", "flood_source_capacity", "can_cast_wave", "wave_display_name", "wave_description", "shield_dome", "grounding_ability");
            // ID implied by the path: the folder is the faction, the file name is the unit.
            string id = ReadId(root, parts[1] + "." + StemOf(parts), true);
            // Display name text. Range: non-empty string.
            string displayName = root.RequireNonEmptyString("display_name");
            // Owning faction ID; must equal the folder name checked below.
            string factionId = root.RequireNonEmptyString("faction_id");
            if (!string.Equals(factionId, parts[1], StringComparison.Ordinal))
            {
                throw root.Require("faction_id").Fail("must be '" + parts[1] + "' to match the folder the file is in (found '" + factionId + "')");
            }
            // Optional kind: Phase 0 validates it but UnitDefinition does not store it yet; buildings arrive in Phase 1.
            string kind = root.OptionalString("kind", "unit");
            if (kind != "unit" && kind != "building")
            {
                throw root.Require("kind").Fail("must be \"unit\" or \"building\" (found \"" + kind + "\")");
            }
            // Movement layer text and its enum value.
            string layerText = root.RequireString("layer");
            // Movement layer enum set by the switch below. Range: Ground, Water or Air.
            MovementLayer layer;
            switch (layerText)
            {
                case "ground": layer = MovementLayer.Ground; break;
                case "water": layer = MovementLayer.Water; break;
                case "air": layer = MovementLayer.Air; break;
                default:
                    throw root.Require("layer").Fail("must be \"ground\", \"water\" or \"air\" (found \"" + layerText + "\")");
            }
            // Smallest positive health and radius the loader accepts; the real ranges are in the unit schema comments.
            Fix64 maxHealth = root.RequireFix64("max_health", "1", MaxStatText);
            // Top speed. Unit: tiles per second (fixed-point). Range: 0 to 100.
            Fix64 speed = root.RequireFix64("speed_tiles_per_second", "0", "100");
            // Supply the unit uses. Unit: supply points. Range: 0 to 100.
            int supply = root.RequireInt("supply", 0, 100);
            // Collision radius. Unit: tiles (fixed-point). Range: 0.05 to 10.
            Fix64 radius = root.RequireFix64("radius_tiles", "0.05", "10");
            // Common-resource cost. Unit: resource points. Range: 0 to 100000.
            int costCommon = root.RequireInt("cost_common", 0, 100000);
            // Rare-resource cost. Unit: resource points. Range: 0 to 100000.
            int costRare = root.RequireInt("cost_rare", 0, 100000);
            // Armour type name (default from combat tuning), sight range and optional weapon; see UnitSchema.
            string armourType = UnitSchema.ReadArmourType(root, combat);
            Fix64 sightRange = UnitSchema.ReadSightRange(root);
            // Sight while airborne: required for air units, null otherwise (fog_of_war.md section 2).
            Fix64? airborneSightRange = UnitSchema.ReadAirborneSightRange(root, layer);
            WeaponDefinition? weapon = UnitSchema.ReadWeapon(root, combat);
            // Optional HQ rules and the economy keys (build time, worker, drop-off, trains, defence, footprint, supply provided).
            HqDefinition? hq = UnitSchema.ReadHq(root, combat);
            UnitEconomyDefinition economy = UnitSchema.ReadEconomy(root);
            if (economy.FootprintTiles > 0 && speed > Fix64.Zero)
            {
                // A footprint is a blocker written on the tile where the unit spawns and removed where it dies; a unit that walks would leave it behind.
                throw root.Require("footprint").Fail("must be 0 for a unit with speed_tiles_per_second above 0 (a footprint is fixed to the tile the unit spawns on)");
            }
            // Optional flooding keys: flood source output and capacity, wave casting (flooding.md section 2).
            UnitFloodDefinition flood = UnitSchema.ReadFlood(root);
            // Optional dome shield (P-003 row 6); null when absent.
            ShieldDomeDefinition? shieldDome = UnitSchema.ReadShieldDome(root);
            // Optional grounding ability (combat_mechanics.md package 4); null when absent.
            GroundingAbilityDefinition? groundingAbility = UnitSchema.ReadGroundingAbility(root);
            return new UnitDefinition(id, displayName, factionId, layer, maxHealth, speed, supply, radius, costCommon, costRare, armourType, sightRange, weapon, hq, economy, airborneSightRange, flood, shieldDome, groundingAbility);
        }

        /// <summary>Reads research/&lt;faction&gt;/&lt;name&gt;.json (research_and_unlocks.md R1.2). References are checked later in <see cref="CheckReferences"/>.</summary>
        private static ResearchDefinition ReadResearch(JsonValue root, string path, string[] parts)
        {
            CheckDepth(path, parts, 3, "research/<faction>/<name>.json");
            root.RejectUnknownKeys("id", "display_name", "faction_id", "cost_common", "cost_rare", "research_seconds");
            // ID implied by the path: the folder is the faction, the file name is the item.
            string id = ReadId(root, parts[1] + "." + StemOf(parts), true);
            // Display name text. Unit: text. Range: 1 to 40 characters.
            string displayName = root.RequireNonEmptyString("display_name");
            if (displayName.Length > 40)
            {
                throw root.Require("display_name").Fail("must be 1 to 40 characters (found " + displayName.Length + ")");
            }
            // Owning faction ID; must equal the folder name checked below.
            string factionId = root.RequireNonEmptyString("faction_id");
            if (!string.Equals(factionId, parts[1], StringComparison.Ordinal))
            {
                throw root.Require("faction_id").Fail("must be '" + parts[1] + "' to match the folder the file is in (found '" + factionId + "')");
            }
            // Common-resource cost, paid when queued. Unit: resource units. Range: 0 to 100000.
            int costCommon = root.Require("cost_common").AsInt(0, 100000);
            // Rare-resource cost, paid when queued. Unit: resource units. Range: 0 to 100000.
            int costRare = root.Require("cost_rare").AsInt(0, 100000);
            // Research time. Unit: seconds (fixed-point). Range: 0.05 to 3600.
            Fix64 seconds = root.Require("research_seconds").AsFix64(Fix64.Parse("0.05"), Fix64.FromInt(3600));
            return new ResearchDefinition(id, displayName, factionId, costCommon, costRare, seconds);
        }

        /// <summary>Adds a unit to the catalog, turning a duplicate ID into a file-named error.</summary>
        private static void AddUnit(ContentCatalog content, UnitDefinition unit, string path)
        {
            if (content.Units.ContainsKey(unit.Id))
            {
                throw new DataValidationException(path, "id", "duplicates the unit id '" + unit.Id + "' defined elsewhere");
            }
            content.AddUnit(unit);
        }

        // ---------------------------------------------------------------- factions

        /// <summary>Reads factions/&lt;id&gt;.json.</summary>
        private static FactionDefinition ReadFaction(JsonValue root, string path, string[] parts)
        {
            CheckDepth(path, parts, 2, "factions/<id>.json");
            root.RejectUnknownKeys("id", "display_name", "mechanic_id", "units", "hq_unit");
            // Faction ID taken from the file name. Range: lower-case letters, digits and underscores.
            string id = ReadId(root, StemOf(parts), false);
            // Faction display name. Range: non-empty string.
            string displayName = root.RequireNonEmptyString("display_name");
            // Mechanic ID as written in the file. Range: any non-empty string; checked at match start.
            string mechanicId = root.RequireNonEmptyString("mechanic_id");
            // Unit IDs in file order; duplicates are an error.
            List<string> unitIds = new List<string>();
            // Unit IDs already listed by this faction, to reject duplicates.
            SortedSet<string> seen = new SortedSet<string>(StringComparer.Ordinal);
            foreach (JsonValue item in root.RequireArray("units"))
            {
                // One listed unit ID.
                string unitId = item.AsString();
                if (!seen.Add(unitId))
                {
                    throw item.Fail("lists the unit '" + unitId + "' twice");
                }
                unitIds.Add(unitId);
            }
            // HQ unit ID: required for a faction that lists units, absent for one that lists none (neutral). Existence and HQ rules are checked in CheckReferences.
            string? hqUnit = null;
            if (unitIds.Count > 0)
            {
                hqUnit = root.RequireNonEmptyString("hq_unit");
            }
            else if (root.TryGetMember("hq_unit", out JsonValue? hqNode))
            {
                throw hqNode.Fail("must be absent for a faction that lists no units");
            }
            return new FactionDefinition(id, displayName, mechanicId, unitIds, hqUnit);
        }

        /// <summary>
        /// Rejects a cycle in the <c>requires</c> graph (walls_and_tech.md T.2): depth-first search with three colours, start nodes in ordinal ID
        /// order and neighbours in file order. The first back edge throws naming the file of the ordinally lowest unit ID on the cycle, with
        /// the path written from that unit ("requirement cycle: a -> b -> a").
        /// </summary>
        /// <param name="content">The loaded content; every requires reference already checked.</param>
        /// <param name="unitFiles">File path per unit ID.</param>
        private static void CheckRequirementCycles(ContentCatalog content, SortedDictionary<string, string> unitFiles)
        {
            // Colour per unit ID: absent = white (unvisited), false = grey (on the current path), true = black (done).
            SortedDictionary<string, bool> done = new SortedDictionary<string, bool>(StringComparer.Ordinal);
            // The current path from the start node. Range: 0 to the number of units.
            List<string> path = new List<string>();
            foreach (string start in content.Units.Keys)
            {
                VisitRequirement(content, unitFiles, start, done, path);
            }
        }

        /// <summary>One step of <see cref="CheckRequirementCycles"/>: visits <paramref name="id"/> and everything it requires.</summary>
        /// <param name="content">The loaded content, whose units' requires lists are followed.</param>
        /// <param name="unitFiles">Unit ID to its file path, for error messages. Range: every unit ID.</param>
        /// <param name="id">The unit ID to visit. Range: a key of content.Units.</param>
        /// <param name="done">Per visited ID: false while on the current path, true once fully explored.</param>
        /// <param name="path">The IDs from the start node to here. Range: 0 to the number of units.</param>
        private static void VisitRequirement(ContentCatalog content, SortedDictionary<string, string> unitFiles, string id, SortedDictionary<string, bool> done, List<string> path)
        {
            if (done.TryGetValue(id, out bool finished))
            {
                if (finished)
                {
                    return;
                }
                // Cycle: the path from the first occurrence of id to the end, rotated to start at its ordinally lowest ID.
                List<string> cycle = path.GetRange(path.IndexOf(id), path.Count - path.IndexOf(id));
                // The ordinally lowest ID in the cycle, where the printed cycle starts.
                string lowest = cycle[0];
                foreach (string member in cycle)
                {
                    lowest = string.CompareOrdinal(member, lowest) < 0 ? member : lowest;
                }
                // Index of lowest in cycle. Range: 0 to cycle.Count - 1.
                int at = cycle.IndexOf(lowest);
                // The cycle starting and ending at lowest (Count + 1 entries).
                List<string> rotated = new List<string>();
                // Position in the rotated list. Range: 0 to cycle.Count.
                for (int i = 0; i <= cycle.Count; i++)
                {
                    rotated.Add(cycle[(at + i) % cycle.Count]);
                }
                throw new DataValidationException(unitFiles[lowest], "requires", "requirement cycle: " + string.Join(" -> ", rotated));
            }
            done[id] = false;
            path.Add(id);
            foreach (string required in content.Units[id].Economy.Requires)
            {
                if (content.Researches.ContainsKey(required))
                {
                    // Research items are leaves: they have no requires.
                    continue;
                }
                VisitRequirement(content, unitFiles, required, done, path);
            }
            path.RemoveAt(path.Count - 1);
            done[id] = true;
        }

        /// <summary>Checks unit-to-faction and faction-to-unit references, naming the file and field of the dangling one.</summary>
        private static void CheckReferences(ContentCatalog content, SortedDictionary<string, string> unitFiles, SortedDictionary<string, string> researchFiles, SortedDictionary<string, JsonValue> factionRoots)
        {
            foreach (KeyValuePair<string, ResearchDefinition> pair in content.Researches)
            {
                if (!content.Factions.ContainsKey(pair.Value.FactionId))
                {
                    throw new DataValidationException(researchFiles[pair.Key], "faction_id",
                        "names the faction '" + pair.Value.FactionId + "', which has no file in factions/");
                }
                if (content.Units.ContainsKey(pair.Key))
                {
                    throw new DataValidationException(researchFiles[pair.Key], "id",
                        "duplicates the unit id '" + pair.Key + "'; research and unit IDs share one namespace");
                }
            }
            foreach (KeyValuePair<string, UnitDefinition> pair in content.Units)
            {
                if (!content.Factions.ContainsKey(pair.Value.FactionId))
                {
                    throw new DataValidationException(unitFiles[pair.Key], "faction_id",
                        "names the faction '" + pair.Value.FactionId + "', which has no file in factions/");
                }
            }
            foreach (KeyValuePair<string, UnitDefinition> pair in content.Units)
            {
                // Economy and HQ references of this unit: every trains entry and the HQ worker must be known units.
                foreach (string trained in pair.Value.Economy.Trains)
                {
                    if (!content.Units.ContainsKey(trained))
                    {
                        throw new DataValidationException(unitFiles[pair.Key], "trains", "names the unit '" + trained + "', which has no file in units/");
                    }
                }
                // Prerequisites: each must be a different, known building of the same faction.
                for (int i = 0; i < pair.Value.Economy.Requires.Count; i++)
                {
                    // The required building ID and its field name for messages.
                    string required = pair.Value.Economy.Requires[i];
                    string field = "requires[" + i + "]";
                    if (string.Equals(required, pair.Key, StringComparison.Ordinal))
                    {
                        throw new DataValidationException(unitFiles[pair.Key], field, "requires itself");
                    }
                    if (content.Researches.TryGetValue(required, out ResearchDefinition? requiredResearch))
                    {
                        if (!string.Equals(requiredResearch.FactionId, pair.Value.FactionId, StringComparison.Ordinal))
                        {
                            throw new DataValidationException(unitFiles[pair.Key], field, "names '" + required + "' of faction '" + requiredResearch.FactionId + "'; requirements must be of the same faction");
                        }
                        // True when some building of the same faction lists this research in researches. Range: true or false; starts false.
                        bool listedByBuilding = false;
                        foreach (UnitDefinition building in content.Units.Values)
                        {
                            listedByBuilding |= string.Equals(building.FactionId, pair.Value.FactionId, StringComparison.Ordinal) && System.Linq.Enumerable.Contains(building.Economy.Researches, required);
                        }
                        if (!listedByBuilding)
                        {
                            throw new DataValidationException(unitFiles[pair.Key], field, "names the research '" + required + "', which no building of faction '" + pair.Value.FactionId + "' lists in researches");
                        }
                        continue;
                    }
                    if (!content.Units.TryGetValue(required, out UnitDefinition? requiredDefinition))
                    {
                        throw new DataValidationException(unitFiles[pair.Key], field, "names the unit '" + required + "', which has no file in units/");
                    }
                    if (!string.Equals(requiredDefinition.FactionId, pair.Value.FactionId, StringComparison.Ordinal))
                    {
                        throw new DataValidationException(unitFiles[pair.Key], field, "names '" + required + "' of faction '" + requiredDefinition.FactionId + "'; requirements must be of the same faction");
                    }
                    if (requiredDefinition.Economy.FootprintTiles <= 0)
                    {
                        throw new DataValidationException(unitFiles[pair.Key], field, "names '" + required + "', which is not a building (footprint 1)");
                    }
                }
                if (pair.Value.Economy.Researches.Count > 0 && (pair.Value.Economy.FootprintTiles != 1 || pair.Value.Hq != null))
                {
                    throw new DataValidationException(unitFiles[pair.Key], "researches", "is only allowed on a building (footprint 1) that is not an HQ");
                }
                foreach (string researched in pair.Value.Economy.Researches)
                {
                    if (!content.Researches.TryGetValue(researched, out ResearchDefinition? researchDefinition))
                    {
                        throw new DataValidationException(unitFiles[pair.Key], "researches", "names the research '" + researched + "', which has no file in research/");
                    }
                    if (!string.Equals(researchDefinition.FactionId, pair.Value.FactionId, StringComparison.Ordinal))
                    {
                        throw new DataValidationException(unitFiles[pair.Key], "researches", "names '" + researched + "' of faction '" + researchDefinition.FactionId + "'; research must be of the same faction");
                    }
                }
                if (pair.Value.Hq != null)
                {
                    // The worker this HQ trains; must exist, belong to the same faction and be able to gather.
                    string workerId = pair.Value.Hq.WorkerUnitId;
                    if (!content.Units.TryGetValue(workerId, out UnitDefinition? worker))
                    {
                        throw new DataValidationException(unitFiles[pair.Key], "hq.worker_unit", "names the unit '" + workerId + "', which has no file in units/");
                    }
                    if (!string.Equals(worker.FactionId, pair.Value.FactionId, StringComparison.Ordinal) || !worker.Economy.CanGather)
                    {
                        throw new DataValidationException(unitFiles[pair.Key], "hq.worker_unit", "names the unit '" + workerId + "', which must be a worker (can_gather) of the same faction");
                    }
                }
            }
            foreach (KeyValuePair<string, FactionDefinition> pair in content.Factions)
            {
                if (pair.Value.HqUnitId != null)
                {
                    // The faction's HQ unit; must exist, belong to the faction and carry HQ rules.
                    string hqId = pair.Value.HqUnitId;
                    JsonValue hqNode = factionRoots[pair.Key].Require("hq_unit");
                    if (!content.Units.TryGetValue(hqId, out UnitDefinition? hqUnit))
                    {
                        throw hqNode.Fail("names the unit '" + hqId + "', which has no file in units/");
                    }
                    if (!string.Equals(hqUnit.FactionId, pair.Key, StringComparison.Ordinal))
                    {
                        throw hqNode.Fail("names the unit '" + hqId + "', which belongs to faction '" + hqUnit.FactionId + "'");
                    }
                    if (hqUnit.Hq == null)
                    {
                        throw hqNode.Fail("names the unit '" + hqId + "', which is not an HQ (its file has no hq object with is_hq true)");
                    }
                }
                // The faction file's items, to point the error at the exact array element.
                IReadOnlyList<JsonValue> items = factionRoots[pair.Key].RequireArray("units");
                // Index into the faction's unit list. Unit: list position. Range: 0 to Count - 1.
                for (int i = 0; i < items.Count; i++)
                {
                    // Unit ID listed at this position.
                    string unitId = pair.Value.UnitIds[i];
                    if (!content.Units.TryGetValue(unitId, out UnitDefinition? unit))
                    {
                        throw items[i].Fail("names the unit '" + unitId + "', which has no file in units/");
                    }
                    if (!string.Equals(unit.FactionId, pair.Key, StringComparison.Ordinal))
                    {
                        throw items[i].Fail("names the unit '" + unitId + "', which belongs to faction '" + unit.FactionId + "'");
                    }
                }
            }
        }

        // ---------------------------------------------------------------- maps

        /// <summary>Reads maps/&lt;id&gt;.json.</summary>
        private static MapDefinition ReadMap(JsonValue root, string path, string[] parts)
        {
            CheckDepth(path, parts, 2, "maps/<id>.json");
            root.RejectUnknownKeys("id", "display_name", "width_tiles", "height_tiles", "spawns", "height_rows", "ramp_rows", "resource_fields", "core", "quake_paths");
            // Map ID taken from the file name. Range: lower-case letters, digits and underscores.
            string id = ReadId(root, StemOf(parts), false);
            // Map display name. Range: non-empty string.
            string displayName = root.RequireNonEmptyString("display_name");
            // Map width. Unit: tiles (int). Range: 8 to 1024.
            int width = root.RequireInt("width_tiles", 8, 1024);
            // Map height. Unit: tiles (int). Range: 8 to 1024.
            int height = root.RequireInt("height_tiles", 8, 1024);
            // Spawn point objects in file order. Range: MinSpawns to MaxSpawns entries (2 to 16).
            IReadOnlyList<JsonValue> spawnNodes = root.RequireArray("spawns");
            if (spawnNodes.Count < MapDefinition.MinSpawns || spawnNodes.Count > MapDefinition.MaxSpawns)
            {
                throw root.Require("spawns").Fail("must list " + MapDefinition.MinSpawns + " to " + MapDefinition.MaxSpawns + " spawn points (found " + spawnNodes.Count + ")");
            }
            // Spawn points in slot order.
            List<FixVec2> spawns = new List<FixVec2>();
            foreach (JsonValue node in spawnNodes)
            {
                node.RejectUnknownKeys("x", "y");
                // Spawn X position. Unit: tiles (fixed-point). Range: 0 to the map width.
                Fix64 x = node.RequireFix64("x", "0", width.ToString(System.Globalization.CultureInfo.InvariantCulture));
                // Spawn Y position. Unit: tiles (fixed-point). Range: 0 to the map height.
                Fix64 y = node.RequireFix64("y", "0", height.ToString(System.Globalization.CultureInfo.InvariantCulture));
                // Spawn position as a point in tiles. Range: inside the map bounds.
                FixVec2 point = new FixVec2(x, y);
                if (spawns.Contains(point))
                {
                    throw node.Fail("repeats an earlier spawn point (" + x + ", " + y + ")");
                }
                spawns.Add(point);
            }
            // Elevation layer per tile from height_rows, or all zero when the key is absent (flat map).
            byte[]? heights = ReadHeightRows(root, width, height);
            // Ramp flag per tile from ramp_rows, or none when absent.
            bool[]? ramps = ReadRampRows(root, width, height);
            // Resource fields in file order; empty when absent.
            List<ResourceField> fields = ReadResourceFields(root, width, height);
            // The Core, or null when absent.
            CoreArea? core = ReadCore(root, width, height);
            // Quake paths in file order; empty when absent.
            List<QuakePath> quakePaths = ReadQuakePaths(root, path, width, height, fields);
            // Spawns and fields must sit on unblocked tiles: blockers are not authored in Phase 1, so only bounds apply.
            foreach (FixVec2 spawn in spawns)
            {
                if (spawn.X >= Fix64.FromInt(width) || spawn.Y >= Fix64.FromInt(height))
                {
                    throw root.Require("spawns").Fail("has a spawn on the far edge (" + spawn + "); spawns must be strictly inside the map");
                }
            }
            return new MapDefinition(id, displayName, width, height, spawns, heights, ramps, fields, core, quakePaths);
        }

        /// <summary>Reads height_rows: one string per row (row 0 is y = 0), one digit 0 to 7 per tile. Returns null when absent.</summary>
        private static byte[]? ReadHeightRows(JsonValue root, int width, int height)
        {
            if (!root.TryGetMember("height_rows", out JsonValue? rowsNode))
            {
                return null;
            }
            // Row strings in file order.
            IReadOnlyList<JsonValue> rows = rowsNode.Items;
            if (rows.Count != height)
            {
                throw rowsNode.Fail("must have exactly height_tiles (" + height + ") rows (found " + rows.Count + ")");
            }
            byte[] heights = new byte[width * height];
            for (int y = 0; y < height; y++)
            {
                // Digits of this row.
                string row = rows[y].AsString();
                if (row.Length != width)
                {
                    throw rows[y].Fail("must have exactly width_tiles (" + width + ") characters (found " + row.Length + ")");
                }
                for (int x = 0; x < width; x++)
                {
                    // The character for tile (x, y); must be a digit 0 to 7.
                    char c = row[x];
                    if (c < '0' || c > (char)('0' + Terrain.TerrainTile.MaxHeight))
                    {
                        throw rows[y].Fail("has '" + c + "' at column " + x + "; height digits must be 0 to " + Terrain.TerrainTile.MaxHeight);
                    }
                    heights[y * width + x] = (byte)(c - '0');
                }
            }
            return heights;
        }

        /// <summary>Reads ramp_rows: one string per row, '.' for no ramp and 'R' for a ramp tile. Returns null when absent.</summary>
        private static bool[]? ReadRampRows(JsonValue root, int width, int height)
        {
            if (!root.TryGetMember("ramp_rows", out JsonValue? rowsNode))
            {
                return null;
            }
            // Row strings in file order.
            IReadOnlyList<JsonValue> rows = rowsNode.Items;
            if (rows.Count != height)
            {
                throw rowsNode.Fail("must have exactly height_tiles (" + height + ") rows (found " + rows.Count + ")");
            }
            bool[] ramps = new bool[width * height];
            for (int y = 0; y < height; y++)
            {
                // Characters of this row.
                string row = rows[y].AsString();
                if (row.Length != width)
                {
                    throw rows[y].Fail("must have exactly width_tiles (" + width + ") characters (found " + row.Length + ")");
                }
                for (int x = 0; x < width; x++)
                {
                    // The character for tile (x, y); '.' or 'R'.
                    char c = row[x];
                    if (c != '.' && c != 'R')
                    {
                        throw rows[y].Fail("has '" + c + "' at column " + x + "; ramp rows use '.' and 'R' only");
                    }
                    ramps[y * width + x] = c == 'R';
                }
            }
            return ramps;
        }

        /// <summary>Reads resource_fields: objects with x, y (tile ints), kind ("common" or "rare") and amount. Empty when absent.</summary>
        private static List<ResourceField> ReadResourceFields(JsonValue root, int width, int height)
        {
            List<ResourceField> fields = new List<ResourceField>();
            if (!root.TryGetMember("resource_fields", out JsonValue? node))
            {
                return fields;
            }
            foreach (JsonValue item in node.Items)
            {
                item.RejectUnknownKeys("x", "y", "kind", "amount");
                // Tile X of the field. Unit: tiles. Range: 0 to width - 1.
                int x = item.RequireInt("x", 0, width - 1);
                // Tile Y of the field. Unit: tiles. Range: 0 to height - 1.
                int y = item.RequireInt("y", 0, height - 1);
                // "common" or "rare".
                string kindText = item.RequireNonEmptyString("kind");
                ResourceKind kind;
                if (kindText == "common")
                {
                    kind = ResourceKind.Common;
                }
                else if (kindText == "rare")
                {
                    kind = ResourceKind.Rare;
                }
                else
                {
                    throw item.Require("kind").Fail("must be \"common\" or \"rare\" (found " + kindText + ")");
                }
                // Starting amount. Unit: resource units. Range: 1 to 1 000 000.
                int amount = item.RequireInt("amount", 1, 1000000);
                fields.Add(new ResourceField(x, y, kind, amount));
            }
            return fields;
        }

        /// <summary>Reads core: x, y (tiles, decimal) and radius_tiles. Null when absent.</summary>
        private static CoreArea? ReadCore(JsonValue root, int width, int height)
        {
            if (!root.TryGetMember("core", out JsonValue? node))
            {
                return null;
            }
            node.RejectUnknownKeys("x", "y", "radius_tiles");
            // Core centre X. Unit: tiles. Range: 0 to width.
            Fix64 x = node.RequireFix64("x", "0", width.ToString(System.Globalization.CultureInfo.InvariantCulture));
            // Core centre Y. Unit: tiles. Range: 0 to height.
            Fix64 y = node.RequireFix64("y", "0", height.ToString(System.Globalization.CultureInfo.InvariantCulture));
            // Capture radius. Unit: tiles. Range: 1 to 32.
            Fix64 radius = node.RequireFix64("radius_tiles", "1", "32");
            return new CoreArea(new FixVec2(x, y), radius);
        }

        /// <summary>
        /// Reads quake_paths: up to 16 objects with a unique snake_case id, closed_outside_quake and 1 to 64 tiles. Tiles must lie
        /// on the map, appear once in the whole list and not sit on a resource field. Empty when the key is absent.
        /// </summary>
        /// <param name="root">The map file's root object.</param>
        /// <param name="mapPath">Data-root-relative path of the map file, for messages that name the map.</param>
        /// <param name="width">Map width. Unit: tiles. Range: 8 to 1024.</param>
        /// <param name="height">Map height. Unit: tiles. Range: 8 to 1024.</param>
        /// <param name="fields">Resource fields of the map, which no path tile may cover.</param>
        private static List<QuakePath> ReadQuakePaths(JsonValue root, string mapPath, int width, int height, List<ResourceField> fields)
        {
            List<QuakePath> paths = new List<QuakePath>();
            if (!root.TryGetMember("quake_paths", out JsonValue? node))
            {
                return paths;
            }
            // Path objects in file order. Range: 0 to QuakePath.MaxPaths entries.
            IReadOnlyList<JsonValue> items = node.Items;
            if (items.Count > QuakePath.MaxPaths)
            {
                throw node.Fail("must list at most " + QuakePath.MaxPaths + " paths (found " + items.Count + ")");
            }
            // Path IDs seen so far, to reject duplicates.
            SortedSet<string> ids = new SortedSet<string>(StringComparer.Ordinal);
            // Tile indexes already used by an earlier path or an earlier tile of this one.
            SortedSet<int> used = new SortedSet<int>();
            // Tile indexes of the resource fields, which no path may cover.
            SortedSet<int> fieldTiles = new SortedSet<int>();
            foreach (ResourceField field in fields)
            {
                fieldTiles.Add(field.Y * width + field.X);
            }
            foreach (JsonValue item in items)
            {
                item.RejectUnknownKeys("id", "closed_outside_quake", "tiles");
                // Path ID as written. Range: lower-case letters, numerals and underscores, unique in the map.
                string id = item.RequireNonEmptyString("id");
                // Character index while checking the ID. Unit: characters. Range: 0 to id length - 1.
                for (int i = 0; i < id.Length; i++)
                {
                    // Character being checked.
                    char c = id[i];
                    if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_'))
                    {
                        throw item.Require("id").Fail("may only contain lower-case letters, numerals and underscores (found '" + id + "')");
                    }
                }
                if (!ids.Add(id))
                {
                    throw item.Require("id").Fail("repeats the path id '" + id + "'");
                }
                // True when the path is walled outside a Quake and opens during one.
                bool closedOutside = item.RequireBool("closed_outside_quake");
                // Tile objects in file order. Range: 1 to QuakePath.MaxTiles entries.
                IReadOnlyList<JsonValue> tileNodes = item.RequireArray("tiles");
                if (tileNodes.Count < 1 || tileNodes.Count > QuakePath.MaxTiles)
                {
                    throw item.Require("tiles").Fail("must list 1 to " + QuakePath.MaxTiles + " tiles (found " + tileNodes.Count + ")");
                }
                // Tile indexes of this path in file order.
                List<int> tiles = new List<int>();
                foreach (JsonValue tileNode in tileNodes)
                {
                    tileNode.RejectUnknownKeys("x", "y");
                    // Tile column. Unit: tiles. Range: 0 to width - 1.
                    int x = tileNode.RequireInt("x", 0, width - 1);
                    // Tile row. Unit: tiles. Range: 0 to height - 1.
                    int y = tileNode.RequireInt("y", 0, height - 1);
                    // Row-major tile index. Unit: tile index. Range: 0 to width * height - 1.
                    int index = y * width + x;
                    if (!used.Add(index))
                    {
                        throw tileNode.Fail("repeats the tile (" + x + ", " + y + "), which is already in a quake path");
                    }
                    if (fieldTiles.Contains(index))
                    {
                        throw tileNode.Fail("covers the resource field at (" + x + ", " + y + "); " + mapPath + " may not wall off a field");
                    }
                    tiles.Add(index);
                }
                paths.Add(new QuakePath(id, closedOutside, tiles));
            }
            return paths;
        }

        /// <summary>
        /// Rejects a map whose quake path covers a spawn tile or any tile within <paramref name="workerRing"/> Chebyshev rings of one:
        /// a path closed outside a Quake would wall in the spawn or the starting workers at tick 0, and nothing relocates them then.
        /// The error names the map file, the path and the tile.
        /// </summary>
        /// <param name="maps">Loaded maps by ID.</param>
        /// <param name="workerRing">Outermost ring searched for starting workers (tuning/economy.json starting_worker_search_radius_tiles). Unit: tiles. Range: 1 to 8.</param>
        private static void CheckQuakePathsClearOfSpawns(SortedDictionary<string, MapDefinition> maps, int workerRing)
        {
            foreach (KeyValuePair<string, MapDefinition> pair in maps)
            {
                // Map being checked.
                MapDefinition map = pair.Value;
                foreach (QuakePath path in map.QuakePaths)
                {
                    foreach (int tile in path.TileIndexes)
                    {
                        // Column and row of the path tile. Unit: tiles. Range: inside the map.
                        int x = tile % map.WidthTiles;
                        int y = tile / map.WidthTiles;
                        // Spawn slot number. Unit: slot. Range: 0 to spawn count - 1.
                        for (int slot = 0; slot < map.Spawns.Count; slot++)
                        {
                            // Tile column and row of the spawn point. Unit: tiles.
                            int spawnX = map.Spawns[slot].X.FloorToInt();
                            int spawnY = map.Spawns[slot].Y.FloorToInt();
                            if (Math.Abs(x - spawnX) <= workerRing && Math.Abs(y - spawnY) <= workerRing)
                            {
                                throw new DataValidationException("maps/" + map.Id + ".json", "quake_paths",
                                    "path '" + path.Id + "' covers tile (" + x + ", " + y + "), within " + workerRing + " tiles of the spawn point of slot " + slot
                                    + " (" + spawnX + ", " + spawnY + "); a path closed outside a Quake would wall in the spawn or its starting workers");
                            }
                        }
                    }
                }
            }
        }

        // ---------------------------------------------------------------- cycles

        /// <summary>Reads cycles/&lt;id&gt;.json.</summary>
        private static CycleDefinition ReadCycle(JsonValue root, string path, string[] parts)
        {
            CheckDepth(path, parts, 2, "cycles/<id>.json");
            root.RejectUnknownKeys("id", "display_name", "favours", "description", "effects");
            // Cycle ID taken from the file name. Range: lower-case letters, digits and underscores.
            string id = ReadId(root, StemOf(parts), false);
            // Cycle display name. Range: non-empty string.
            string displayName = root.RequireNonEmptyString("display_name");
            // Raw text of the favours field, validated by the switch below.
            string favoursText = root.RequireString("favours");
            // Parsed favour enum. Range: Air, Attackers or Position.
            CycleFavour favours;
            switch (favoursText)
            {
                case "air": favours = CycleFavour.Air; break;
                case "attackers": favours = CycleFavour.Attackers; break;
                case "position": favours = CycleFavour.Position; break;
                default:
                    throw root.Require("favours").Fail("must be \"air\", \"attackers\" or \"position\" (found \"" + favoursText + "\")");
            }
            // Description text from the file. Range: non-empty string.
            string description = root.RequireNonEmptyString("description");
            return new CycleDefinition(id, displayName, favours, description, ReadCycleEffects(root.Require("effects")));
        }

        /// <summary>Reads the effects object of a cycle file; every key is required so a typo cannot hide behind a default.</summary>
        /// <param name="node">The effects object.</param>
        private static CycleEffects ReadCycleEffects(JsonValue node)
        {
            node.RejectUnknownKeys("air_speed_multiplier", "surface_ranged_range_bonus_tiles", "defence_damage_per_second_fraction",
                "defence_damage_min_health_fraction", "toggles_quake_paths", "core_damage_multiplier", "core_effect_radius_tiles");
            return new CycleEffects(
                node.RequireFix64("air_speed_multiplier", "0.5", "2"),
                node.RequireFix64("surface_ranged_range_bonus_tiles", "-4", "4"),
                node.RequireFix64("defence_damage_per_second_fraction", "0", "0.05"),
                node.RequireFix64("defence_damage_min_health_fraction", "0.01", "1"),
                node.RequireBool("toggles_quake_paths"),
                node.RequireFix64("core_damage_multiplier", "1", "3"),
                node.RequireFix64("core_effect_radius_tiles", "0", "32"));
        }

        /// <summary>
        /// Checks the cycles folder as a whole: when any cycle file exists, at least two distinct favoured play styles must exist,
        /// so the no-repeat rule can always pick a next cycle. The error names the first cycle file in ordinal path order.
        /// </summary>
        /// <param name="cycles">Loaded cycles by ID.</param>
        /// <param name="cycleFiles">Data file of each cycle, by cycle ID.</param>
        private static void CheckCycleSet(SortedDictionary<string, CycleDefinition> cycles, SortedDictionary<string, string> cycleFiles)
        {
            if (cycles.Count == 0)
            {
                return;
            }
            // Distinct favoured play styles found. Range: 1 to 3.
            SortedSet<CycleFavour> styles = new SortedSet<CycleFavour>();
            // Cycle file path that sorts first in ordinal order (file name equals ID, so IDs sort like paths).
            string firstFile = string.Empty;
            foreach (KeyValuePair<string, CycleDefinition> pair in cycles)
            {
                styles.Add(pair.Value.Favours);
                if (firstFile.Length == 0)
                {
                    firstFile = cycleFiles[pair.Key];
                }
            }
            if (styles.Count < 2)
            {
                throw new DataValidationException(firstFile, string.Empty, "cycles: at least two play styles are needed so the no-repeat rule can always pick");
            }
        }
    }
}
