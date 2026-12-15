#!/bin/bash
# rts/docs/reports/water_strength_2/scripts/run_m.sh
# Helper of the P-013 options A and C re-measure; see README.md in this folder. Part of rts/docs/reports/water_strength_2.
# Runs the P-013 re-measure cells. Usage: run_m.sh <arm: new|ctl|rxdd> <profile> <data dir> <cell:games>...  (cwd = worktree root)
S=/tmp/claude-0/-home-user-RTSGame/939578b4-ce89-5084-a935-f29030da5d28/scratchpad/p13
arm=$1; prof=$2; data=$3; shift 3
for cf in "$@"; do
  c=${cf%%:*}; n=${cf##*:}
  [ -f $S/m/$arm/$c/balance.jsonl ] && grep -q . $S/m/$arm/$c/balance.md 2>/dev/null && continue
  mkdir -p $S/m/$arm
  RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=$S/m/cache_$arm dotnet $S/H/Rts.Tools.BalanceHarness.dll --data $data --balance --profile $prof --maps prototype_1v1 --matchups $c --games $n --seed 6428197350846 --jobs 2 --out $S/m/$arm/$c > $S/m/$arm/log_$c.txt 2>&1
  echo "$arm $c done $(date +%s)" >> $S/m/progress.txt
done
