# rts/docs/reports/skirmish_cpu/water_wave/wave_eval.py
# Analysis of the water_wave evaluation (rts/docs/specs/ai_water_wave.md 5.3 and 5.6). Run with
#   python3 -I wave_eval.py <R1>/behaviour.jsonl <R2>/behaviour.jsonl [<pairs.csv>] > wave_eval_out.txt
# R1 is Standard (aggressive_s5_rxdd) against step 1 (aggressive_s5_rxdd_tc), R2 Standard against step 2 (aggressive_s5_rxdd_tcw), both with --candidate-faction water --paired-faction water --wave-observe.
# It prints the integrity checks I-2 to I-4, the BEHAVIOUR_PAIRED lines of won, income_by and army_supply_ratio_at in the harness's own format (so they can be diffed against the harness output: the check of
# this script), every item of the decision rule (T-1 to T-5, W-1 to W-6) with its numbers, the verdict of each step and the reported-not-judged measures. The sign test is exact (math.comb, ties left out, alpha 0.05,
# two-sided) as in PairedStats.SignTest. Nothing here is tuned: every threshold is the one fixed in PREDECLARED.md.
import csv
import json
import math
import sys
from fractions import Fraction

# Ticks per second of the match (rts/data/tuning/match.json ticks_per_second).
TPS = 20
# Seconds per income bucket (ai_eval.json summary_bucket_seconds).
BUCKET_SECONDS = 30
# Index of the 300 s sample in summary_sample_seconds [180, 300, 450].
SAMPLE_300 = 1
# Sign test level, parts per 10 000 (ai_eval.json effect_alpha 0.05).
ALPHA_PT = 500
# Integer Z of the stated power: round(10000 x (1.96 + 0.8416)) (ai_eval.json effect_z_alpha, effect_z_power).
Z = 28016
# wave_valid_min_supply of ai_eval.json (supply).
VALID_MIN = 4
# The decision rule's placeholders (spec 5.6).
T1_MIN, T2_MIN, T3_MEDIAN, W1_MIN, W3_RATIO = Fraction(8, 10), Fraction(6, 10), Fraction(95, 100), Fraction(5, 10), Fraction(95, 100)
# Faction of the water-only test seat.
FACTION = "water"
# Profile IDs.
BASE = "aggressive_s5_rxdd"
CELLS = ("skai_vs_water", "fire_vs_water", "earth_vs_water", "water_vs_water")


def load(path):
    """The records of a behaviour.jsonl, one JSON object per line."""
    with open(path) as handle:
        return [json.loads(line) for line in handle if line.strip()]


def p4(p_pt):
    """PairedStats.P4: parts per 10 000 as 0.0000."""
    return "%d.%04d" % (p_pt // 10000, p_pt % 10000)


def sign_test(w, l):
    """PairedStats.SignTest: (p in parts per 10 000 rounded half up and capped, significant at ALPHA_PT)."""
    d = w + l
    denominator = 2 ** d
    twice = 2 * sum(math.comb(d, k) for k in range(min(w, l) + 1))
    rounded = (twice * 20000 + denominator) // (denominator * 2)
    return min(rounded, 10000), twice * 10000 <= ALPHA_PT * denominator


def mde(d):
    """PairedStats.MdeSharePermille: 500 + smallest k with 400 x max(d, d_min) x k^2 at least Z^2."""
    d_min = 0
    while 20000 > ALPHA_PT * 2 ** d_min:
        d_min += 1
    coefficient = 400 * max(d, d_min)
    k = 0
    while coefficient * k * k < Z * Z:
        k += 1
    return 500 + k


def slot_games(records, which):
    """(summary, other summary, record, slot) of the candidate's (which='C') or the baseline's (which='S') water slot-games, as --paired-faction water selects them."""
    out = []
    for r in records:
        if r.get("pair", -1) < 0:
            continue
        slot = r["candidate_slot"] if which == "C" else 1 - r["candidate_slot"]
        if r["slot%d" % slot] == FACTION:
            out.append((r["summary%d" % slot], r["summary%d" % (1 - slot)], r, slot))
    return out


def reached(record, seconds):
    """True when the game lasted at least the given seconds."""
    return record["end_tick"] + 1 >= seconds * TPS


# ---- metrics: (own summary, other summary, record, slot) -> Fraction or None (Unjudged) ----

def m_won(own, other, record, slot):
    return Fraction(1 if record["result"] == "slot%d" % slot else 0)


def m_income_by(own, other, record, slot):
    at_ticks = 300 * TPS
    buckets = at_ticks // (BUCKET_SECONDS * TPS)
    if record["end_tick"] + 1 < at_ticks or len(own["income"]) < buckets:
        return None
    return Fraction(sum(c * 10000 + r * 10000 for c, r in own["income"][:buckets]), 10000)


def m_army_ratio(own, other, record, slot):
    a, b = own.get("army_supply"), other.get("army_supply")
    if a is None or b is None or a[SAMPLE_300] is None or b[SAMPLE_300] is None:
        return None
    return Fraction(a[SAMPLE_300], max(1, b[SAMPLE_300]))


def m_margin(own, other, record, slot):
    return Fraction(other["wave"]["army_value_lost_window"] - own["wave"]["army_value_lost_window"])


CHECKS = (("won", m_won), ("income_by", m_income_by), ("army_supply_ratio_at", m_army_ratio))


def paired(records, metric, candidate, baseline):
    """PairedTest of the harness for faction water: counts, p, mde and verdict over the pairs of one run."""
    pairs = {}
    for r in records:
        if r.get("pair", -1) >= 0:
            pairs.setdefault((r["map"], r["matchup"], r["pair"]), []).append(r)
    better = worse = ties = unjudged = skipped = 0
    for key in sorted(pairs):
        games = pairs[key]
        left = len(games) != 2
        x_sum, y_sum, x_n, y_n = Fraction(0), Fraction(0), 0, 0
        for g in games:
            if left:
                break
            cs = g["candidate_slot"]
            own, other = g["summary%d" % cs], g["summary%d" % (1 - cs)]
            if g["slot%d" % cs] == FACTION:
                x = metric(own, other, g, cs)
                if x is None:
                    left = True
                    break
                x_sum, x_n = x_sum + x, x_n + 1
            if g["slot%d" % (1 - cs)] == FACTION:
                y = metric(other, own, g, 1 - cs)
                if y is None:
                    left = True
                    break
                y_sum, y_n = y_sum + y, y_n + 1
        if left:
            unjudged += 1
            continue
        if x_n == 0 or y_n == 0:
            skipped += 1
            continue
        if x_sum == y_sum:
            ties += 1
        elif x_sum > y_sum:
            better += 1
        else:
            worse += 1
    return paired_result(better, worse, ties, unjudged, skipped, candidate, baseline)


def paired_between(records_x, records_y, metric):
    """The same test between two runs: X is the candidate water slot-games of a pair in records_x (R2), Y those in records_y (R1); pairs missing either side are left out."""
    def sums(records):
        out = {}
        for own, other, r, slot in slot_games(records, "C"):
            v = metric(own, other, r, slot)
            key = (r["map"], r["matchup"], r["pair"])
            if v is None:
                out[key] = None
            elif key in out and out[key] is None:
                continue
            else:
                total, n = out.get(key, (Fraction(0), 0))
                out[key] = (total + v, n + 1)
        return out
    xs, ys = sums(records_x), sums(records_y)
    better = worse = ties = unjudged = skipped = 0
    for key in sorted(set(xs) | set(ys)):
        if key not in xs or key not in ys:
            skipped += 1
        elif xs[key] is None or ys[key] is None or xs[key][1] != ys[key][1]:
            unjudged += 1
        elif xs[key][0] == ys[key][0]:
            ties += 1
        elif xs[key][0] > ys[key][0]:
            better += 1
        else:
            worse += 1
    return paired_result(better, worse, ties, unjudged, skipped, "step2", "step1")


def paired_result(better, worse, ties, unjudged, skipped, candidate, baseline):
    p_pt, significant = sign_test(better, worse)
    verdict = ("BETTER" if better > worse else "WORSE") if significant else "NO_MEASURABLE_EFFECT"
    return {"better": better, "worse": worse, "ties": ties, "unjudged": unjudged, "skipped": skipped, "p_pt": p_pt, "mde": mde(better + worse), "verdict": verdict,
            "candidate": candidate, "baseline": baseline, "pairs": better + worse + ties}


def paired_line(check, row):
    """The BEHAVIOUR_PAIRED line in the harness's format (faction water)."""
    return ("BEHAVIOUR_PAIRED check=%s candidate=%s baseline=%s pairs=%d unjudged_pairs=%d better=%d worse=%d ties=%d p=%s mde_permille=%d verdict=%s faction=%s skipped_pairs=%d"
            % (check, row["candidate"], row["baseline"], row["pairs"], row["unjudged"], row["better"], row["worse"], row["ties"], p4(row["p_pt"]), row["mde"], row["verdict"], FACTION, row["skipped"]))


def not_worse(row):
    return row["verdict"] != "WORSE"


def wilson(k, n):
    """Wilson 95 percent interval of k of n (floats; reported only)."""
    if n == 0:
        return "-"
    z = 1.96
    p = k / n
    centre = (p + z * z / (2 * n)) / (1 + z * z / n)
    half = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / (1 + z * z / n)
    return "%.2f [%.2f, %.2f]" % (p, centre - half, centre + half)


def median(values):
    values = sorted(values)
    if not values:
        return Fraction(0)
    n = len(values)
    return Fraction(values[n // 2]) if n % 2 else Fraction(values[n // 2 - 1] + values[n // 2], 2)


def deposited_600(summary):
    """Common plus rare deposited in the buckets that start before 600 s (games ended earlier count their total)."""
    return sum(c + r for c, r in summary["income"][: 600 // BUCKET_SECONDS])


def tidecallers(summary):
    return summary["trained"].get("water.tidecaller", 0)


def trade_ratio(games):
    """Sum of the opponent's army value lost in the window over the sum of the own, over the slot-games (None when the own sum is 0)."""
    theirs = sum(o["wave"]["army_value_lost_window"] for _, o, _, _ in games)
    mine = sum(s["wave"]["army_value_lost_window"] for s, _, _, _ in games)
    return (Fraction(theirs, mine) if mine else None), theirs, mine


def t3(records, c_games, s_games, name, lines):
    """T-3 / W-6: income_by and army_supply_ratio_at not worse, and the median deposit by 600 s at least 0.95 of Standard's."""
    ok = True
    for check, metric in CHECKS[1:]:
        row = paired(records, metric, name, BASE)
        lines.append("  " + paired_line(check, row))
        ok &= not_worse(row)
    mc, ms = median([deposited_600(s) for s, _, _, _ in c_games]), median([deposited_600(s) for s, _, _, _ in s_games])
    ratio_ok = ms == 0 or mc >= T3_MEDIAN * ms
    lines.append("  median deposited by 600 s: candidate %.1f, Standard %.1f, ratio %.3f (at least 0.95: %s)" % (float(mc), float(ms), float(mc / ms) if ms else 0.0, ratio_ok))
    return ok and ratio_ok


def main():
    r1, r2 = load(sys.argv[1]), load(sys.argv[2])
    out = []
    say = out.append
    # ---------------- integrity
    say("== Integrity (spec 5.5)")
    say("records: R1 %d, R2 %d (192 expected each)" % (len(r1), len(r2)))
    i2_bad, i2_n = 0, 0
    by1 = {(r["map"], r["matchup"], r["game"]): r for r in r1}
    for r in r2:
        if r["matchup"] != "water_vs_water" and r["profile_slot0"] == BASE and r["profile_slot1"] == BASE:
            i2_n += 1
            o = by1.get((r["map"], r["matchup"], r["game"]))
            if o is None or o["state_hash"] != r["state_hash"] or o["play_signature"] != r["play_signature"]:
                i2_bad += 1
    say("I-2 Standard-against-Standard games with the same state_hash and play_signature in R1 and R2: %d of %d differ (0 required)" % (i2_bad, i2_n))
    s1, s2 = slot_games(r1, "S"), slot_games(r2, "S")
    i3 = sum(1 for g in s1 + s2 if tidecallers(g[0]) or g[0]["wave"]["casts"] or g[0]["wave"]["rejected_casts"])
    say("I-3 Standard Water slot-games with a Tidecaller trained, a cast or a rejected cast: %d of %d (0 required)" % (i3, len(s1) + len(s2)))
    c1, c2 = slot_games(r1, "C"), slot_games(r2, "C")
    i4 = sum(1 for g in c1 if g[0]["wave"]["casts"])
    say("I-4 R1 candidate slot-games with a cast: %d of %d (0 required)" % (i4, len(c1)))
    integrity = i2_bad == 0 and i3 == 0 and i4 == 0 and len(r1) == 192 and len(r2) == 192
    say("integrity: %s" % ("OK" if integrity else "INVALID"))
    # ---------------- step 1
    say("")
    say("== Step 1 (R1, aggressive_s5_rxdd_tc against %s)" % BASE)
    failed1 = []
    for check, metric in CHECKS:
        say(paired_line(check, paired(r1, metric, "aggressive_s5_rxdd_tc", BASE)))
    reach = [g for g in c1 if reached(g[2], 300)]
    trained = [g for g in reach if tidecallers(g[0]) >= 1]
    t1 = Fraction(len(trained), len(reach)) if reach else Fraction(0)
    say("T-1 caster trained: %d of %d candidate slot-games that reached 300 s = %.3f (at least 0.80)  %s" % (len(trained), len(reach), float(t1), "PASS" if t1 >= T1_MIN else "FAIL"))
    if t1 < T1_MIN:
        failed1.append("T-1")
    t_all = [g for g in c1 if tidecallers(g[0]) >= 1]
    fights = [g for g in t_all if g[0]["wave"]["contested_seconds"] >= 1]
    t2 = Fraction(len(fights), len(t_all)) if t_all else Fraction(0)
    say("T-2 reaches a fight: %d of %d candidate slot-games that trained a Tidecaller have contested_seconds >= 1 = %.3f (at least 0.60)  %s" % (len(fights), len(t_all), float(t2), "PASS" if t2 >= T2_MIN else "FAIL"))
    if t2 < T2_MIN:
        failed1.append("T-2")
    lines = []
    ok3 = t3(r1, c1, s1, "aggressive_s5_rxdd_tc", lines)
    say("T-3 production not held:  %s" % ("PASS" if ok3 else "FAIL"))
    out.extend(lines)
    if not ok3:
        failed1.append("T-3")
    margin1 = paired(r1, m_margin, "aggressive_s5_rxdd_tc", BASE)
    say("T-4 trades (margin, candidate against Standard): " + paired_line("margin", margin1) + "  %s" % ("PASS" if not_worse(margin1) else "FAIL"))
    if not not_worse(margin1):
        failed1.append("T-4")
    won1 = paired(r1, m_won, "aggressive_s5_rxdd_tc", BASE)
    say("T-5 wins: verdict %s  %s" % (won1["verdict"], "PASS" if not_worse(won1) else "FAIL"))
    if not not_worse(won1):
        failed1.append("T-5")
    say("STEP 1 VERDICT: %s%s" % ("PASS (confirm on B2)" if not failed1 and integrity else "FAIL", "" if not failed1 else " (failed: " + ", ".join(failed1) + ")"))
    # ---------------- step 2
    say("")
    say("== Step 2 (R2, aggressive_s5_rxdd_tcw against %s, and against step 1)" % BASE)
    failed2 = []
    for check, metric in CHECKS:
        say(paired_line(check, paired(r2, metric, "aggressive_s5_rxdd_tcw", BASE)))
    contested = [g for g in c2 if g[0]["wave"]["contested_seconds"] >= 1]
    cast_in = [g for g in contested if g[0]["wave"]["casts"]]
    w1 = Fraction(len(cast_in), len(contested)) if contested else Fraction(0)
    say("W-1 casts at fights: %d of %d candidate slot-games with contested_seconds >= 1 have a cast = %.3f (at least 0.50)  %s" % (len(cast_in), len(contested), float(w1), "PASS" if w1 >= W1_MIN else "FAIL"))
    if w1 < W1_MIN:
        failed2.append("W-1")
    w2_ok = True
    for label, wet in (("wet", 1), ("dry", 0)):
        casts = [c for g in c2 for c in g[0]["wave"]["casts"] if c[1] == wet]
        low_visible = sum(1 for c in casts if c[3] < VALID_MIN)
        empty = sum(1 for c in casts if c[2] == 0)
        say("W-2 %s casts: %d, with strip_visible_supply below %d: %d, with strip_supply 0 (empty lane): %d" % (label, len(casts), VALID_MIN, low_visible, empty))
        w2_ok &= low_visible == 0 and empty == 0
    rejected = sum(g[0]["wave"]["rejected_casts"] for g in c2)
    say("W-2 rejected casts in candidate slot-games: %d (0 required)" % rejected)
    w2_ok &= rejected == 0
    say("W-2 valid targets:  %s" % ("PASS" if w2_ok else "FAIL"))
    if not w2_ok:
        failed2.append("W-2")
    margin_vs1 = paired_between(r2, r1, m_margin)
    ratio2, th2, mi2 = trade_ratio(c2)
    ratio1, th1, mi1 = trade_ratio(c1)
    ratio_ok = ratio1 is None or (ratio2 is not None and ratio2 >= W3_RATIO * ratio1) or (ratio2 is None and mi2 == 0)
    say("W-3 against step 1 on matched slot-games: " + paired_line("margin", margin_vs1))
    say("   trade ratio step 2 %s (%d/%d), step 1 %s (%d/%d), step 2 at least 0.95 of step 1: %s" % (ratio2 if ratio2 is None else "%.3f" % float(ratio2), th2, mi2, ratio1 if ratio1 is None else "%.3f" % float(ratio1), th1, mi1, ratio_ok))
    w3_ok = not_worse(margin_vs1) and ratio_ok
    say("W-3 no more casting with worse trades:  %s" % ("PASS" if w3_ok else "FAIL"))
    if not w3_ok:
        failed2.append("W-3")
    margin2 = paired(r2, m_margin, "aggressive_s5_rxdd_tcw", BASE)
    say("W-4 trades against Standard: " + paired_line("margin", margin2) + "  %s" % ("PASS" if not_worse(margin2) else "FAIL"))
    if not not_worse(margin2):
        failed2.append("W-4")
    won2 = paired(r2, m_won, "aggressive_s5_rxdd_tcw", BASE)
    won_vs1 = paired_between(r2, r1, m_won)
    say("W-5 wins against Standard: verdict %s; against step 1 on matched slot-games: %s" % (won2["verdict"], paired_line("won", won_vs1)))
    if not (not_worse(won2) and not_worse(won_vs1)):
        failed2.append("W-5")
    lines = []
    ok6 = t3(r2, c2, s2, "aggressive_s5_rxdd_tcw", lines)
    say("W-6 economy (T-3 on R2):  %s" % ("PASS" if ok6 else "FAIL"))
    out.extend(lines)
    if not ok6:
        failed2.append("W-6")
    say("STEP 2 VERDICT: %s%s" % ("PASS (confirm on B2: R1 and R2)" if not failed2 and integrity else "FAIL", "" if not failed2 else " (failed: " + ", ".join(failed2) + ")"))
    # ---------------- reported, not judged
    say("")
    say("== Reported, not judged (per arm, per cell and pooled)")
    arms = (("Standard(R1)", s1, r1), ("step1(R1)", c1, r1), ("Standard(R2)", s2, r2), ("step2(R2)", c2, r2))
    for label, games_all, _ in arms:
        for cell in CELLS + ("pooled",):
            games = [g for g in games_all if cell == "pooled" or g[2]["matchup"] == cell]
            n = len(games)
            if n == 0:
                continue
            waves = [g[0]["wave"] for g in games]
            casts = [c for w in waves for c in w["casts"]]
            wet_casts = [c for c in casts if c[1] == 1]
            judged = [c for c in casts if c[5] != -1]
            surv = lambda cs: "%d/%d" % (sum(1 for c in cs if c[5] == 1), len([c for c in cs if c[5] != -1]))
            dealt_own, dealt_dry = sum(w["damage_own_water"] for w in waves), sum(w["damage_dry"] for w in waves)
            taken_own, taken_dry = sum(w["damage_taken_own_water"] for w in waves), sum(w["damage_taken_dry"] for w in waves)
            wins = sum(1 for g in games if g[2]["result"] == "slot%d" % g[3])
            first = [g[0]["first_tick"]["water.tidecaller"] / TPS for g in games if "first_tick" in g[0] and "water.tidecaller" in g[0]["first_tick"]]
            wl = [g[0]["worker_losses_pre_overrun"] for g in games if g[0].get("worker_losses_pre_overrun") is not None]
            episodes = sum(w["opportunity_episodes"] for w in waves)
            say("%s | %s | slot-games %d | wins %s | Tidecallers/game %.2f first at %s s | opp. seconds %d (wet %d) episodes %d converted %d (%s) | casts/game %.2f wet share %s | strip supply %s pushed %s | 10 s survival %s (wet %s, dry %s) | swing/cast %s | damage dealt own-water share %s taken %s | game length %.0f s | worker losses pre-overrun %s"
                % (label, cell, n, wilson(wins, n), sum(tidecallers(g[0]) for g in games) / n, ("%.0f" % (sum(first) / len(first))) if first else "-",
                   sum(w["opportunity_seconds"] for w in waves), sum(w["opportunity_seconds_wet"] for w in waves), episodes, sum(w["episodes_with_cast"] for w in waves),
                   ("%.2f" % (sum(w["episodes_with_cast"] for w in waves) / episodes)) if episodes else "-", len(casts) / n,
                   ("%.2f" % (len(wet_casts) / len(casts))) if casts else "-", ("%.1f" % (sum(c[2] for c in casts) / len(casts))) if casts else "-",
                   ("%.1f" % (sum(c[4] for c in casts) / len(casts))) if casts else "-", surv(casts), surv(wet_casts), surv([c for c in casts if c[1] == 0]),
                   ("%.1f" % (sum(c[7] - c[6] for c in judged) / len(judged))) if judged else "-",
                   ("%.2f" % (dealt_own / (dealt_own + dealt_dry))) if dealt_own + dealt_dry else "-", ("%.2f" % (taken_own / (taken_own + taken_dry))) if taken_own + taken_dry else "-",
                   sum(g[2]["end_tick"] for g in games) / n / TPS, ("%.2f" % (sum(wl) / len(wl))) if wl else "-"))
    # ---------------- per-pair CSV
    if len(sys.argv) > 3:
        with open(sys.argv[3], "w", newline="") as handle:
            writer = csv.writer(handle)
            writer.writerow(["run", "map", "matchup", "pair", "arm", "game", "slot", "won", "income_300", "army_ratio_300", "margin_window", "deposited_600", "tidecallers", "casts", "contested_seconds", "opportunity_seconds", "end_tick"])
            for run, records in (("R1", r1), ("R2", r2)):
                for which, arm in (("C", "candidate"), ("S", "standard")):
                    for own, other, r, slot in sorted(slot_games(records, which), key=lambda g: (g[2]["matchup"], g[2]["game"])):
                        income, ratio = m_income_by(own, other, r, slot), m_army_ratio(own, other, r, slot)
                        writer.writerow([run, r["map"], r["matchup"], r["pair"], arm, r["game"], slot, int(m_won(own, other, r, slot)), "" if income is None else float(income), "" if ratio is None else "%.4f" % float(ratio),
                                         int(m_margin(own, other, r, slot)), deposited_600(own), tidecallers(own), len(own["wave"]["casts"]), own["wave"]["contested_seconds"], own["wave"]["opportunity_seconds"], r["end_tick"]])
    print("\n".join(out))


main()
