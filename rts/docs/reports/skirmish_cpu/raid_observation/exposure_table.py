# rts/docs/reports/skirmish_cpu/raid_observation/exposure_table.py
# Tabulates the first-contact exposure of the four worker-raid scenarios from observed --out files: per faction and profile, games, legacy passes, seconds from the wave-0 spawn (tick 2400) to the first exposure of any worker, workers in the
# earliest wave-0 record at first contact, workers exposed and killed over both waves. Usage: python3 -I exposure_table.py <dir with skai/water files> <dir with earth/fire files>. Tick rate 20 per second.
import json, os, statistics, sys

TPS = 20  # ticks per second. Unit: ticks per second.
SPAWN = 2400  # tick of the wave-0 spawn in all four scripts. Unit: ticks.
PROFILES = ["aggressive_s5", "aggressive_s5_rxdd", "aggressive_s5_rxdb"]

def main(dir_a, dir_b):
    print("faction profile games legacy_pass spawn_to_first_contact_s(median;min-max) workers_in_first_record(median) exposed_total killed_total")
    for faction, folder in (("skai", dir_a), ("water", dir_a), ("earth", dir_b), ("fire", dir_b)):
        for p in PROFILES:
            games = [json.loads(l) for l in open(os.path.join(folder, "%s-%s.json" % (p, faction))) if l.strip()]
            lead, first, exposed, killed = [], [], 0, 0
            for g in games:
                w0 = [r for r in g["raid_observation"]["raids"] if r["wave"] == 0]
                exposed += sum(r["workers"]["exposed"] for r in g["raid_observation"]["raids"])
                killed += sum(r["workers"]["killed"] for r in g["raid_observation"]["raids"])
                if w0:
                    earliest = min(w0, key=lambda r: r["first_exposure"]["tick"])
                    lead.append((earliest["first_exposure"]["tick"] - SPAWN) / TPS)
                    first.append(earliest["workers"]["exposed"])
            print(faction, p, len(games), sum(1 for g in games if g["passed"]), "%.1f (%.1f-%.1f)" % (statistics.median(lead), min(lead), max(lead)) if lead else "NA", statistics.median(first) if first else "NA", exposed, killed)

if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
