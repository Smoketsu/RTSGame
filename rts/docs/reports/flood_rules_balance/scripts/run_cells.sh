#!/bin/bash
# rts/docs/reports/flood_rules_balance/scripts/run_cells.sh
# Plays the flood-rules A/B cells of one arm. Part of rts/docs/reports/flood_rules_balance; see PREDECLARED.md.
# Usage: run_cells.sh <arm: ctl|new> <cell:games>...   (arm folders hold H = built BalanceHarness, data = rts/data)
W=/tmp/claude-0/-home-user-RTSGame/939578b4-ce89-5084-a935-f29030da5d28/scratchpad/flood_balance   # scratch root. Unit: path.
arm=$1; shift
for cf in "$@"; do
  c=${cf%%:*}; n=${cf##*:}   # cell name (matchup id) and its game count. Unit: text; games 1 to 72.
  [ -s $W/out/$arm/$c/balance.jsonl ] && continue
  mkdir -p $W/out/$arm
  RTS_CHUNK_GAMES=1 dotnet $W/fixed/$arm/H/Rts.Tools.BalanceHarness.dll --data $W/fixed/$arm/data --balance --profile aggressive_s5_rxdd --maps prototype_1v1 --matchups $c --games $n --seed 5738206419273 --jobs 2 --out $W/out/$arm/$c > $W/out/$arm/log_$c.txt 2>&1
  echo "$arm $c done $(date +%s)" >> $W/out/progress.txt
done
