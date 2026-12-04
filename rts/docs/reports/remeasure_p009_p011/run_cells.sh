# rts/docs/reports/remeasure_p009_p011/run_cells.sh
# Runs the --balance cells of this report: usage from the repository root: bash <this file> <scratch cache folder> <cell:games> ... ; base seed 7701042219, aggressive_s5 both slots, prototype_1v1.
S=$1; shift
for cf in "$@"; do
  c=${cf%%:*}; n=${cf##*:}
  RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=$S dotnet run --no-build -c Release --project rts/tools/BalanceHarness -- --data rts/data --balance --profile aggressive_s5 --maps prototype_1v1 --matchups $c --games $n --seed 7701042219 --jobs 4 --out rts/docs/reports/remeasure_p009_p011/$c > rts/docs/reports/remeasure_p009_p011/log_$c.txt 2>&1
  echo "$c done $(date +%s)" >> rts/docs/reports/remeasure_p009_p011/progress.txt
done
