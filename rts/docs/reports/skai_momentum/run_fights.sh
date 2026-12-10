# rts/docs/reports/skai_momentum/run_fights.sh
# Runs the fight sweep kite-off (fire_faction.json) and kite-on (fire_faction_kite.json) for each Momentum variant's scratch data copy.
S=$1; shift
cd /home/user/RTSGame
for v in "$@"; do for k in off on; do
  f=fire_faction.json; [ $k = on ] && f=fire_faction_kite.json
  [ -f $S/fights/${v}_$k/fights.jsonl ] && continue
  /usr/bin/dotnet run --no-build -c Release --project rts/tools/BalanceHarness -- --data $S/data_$v --fights --fight-settings $S/data_$v/scripts/fights/$f --out $S/fights/${v}_$k > $S/fights/log_${v}_$k.txt 2>&1
done; done
