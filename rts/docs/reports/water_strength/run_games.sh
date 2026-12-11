# rts/docs/reports/water_strength/run_games.sh
# Runs --balance cells for one P-013 variant exactly as remeasure_p009_p011/run_cells.sh (aggressive_s5 both slots, prototype_1v1), on the
# P-012 re-measure's base seed 9317408256421, with --data the scratch copy data_<variant> made by make_variants.py. Game g of a cell has
# the same derived seed and seat order in every variant, so variants compare game by game. Part of rts/docs/reports/water_strength.
# Usage, from anywhere: bash run_games.sh <scratch dir> <variant> <cell:games> ...
S=$1; V=$2; shift 2
cd /home/user/RTSGame
mkdir -p $S/games/$V $S/cache/$V
for cf in "$@"; do
  c=${cf%%:*}; n=${cf##*:}
  RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=$S/cache/$V /usr/bin/dotnet run --no-build -c Release --project rts/tools/BalanceHarness -- --data $S/data_$V --balance --profile aggressive_s5 --maps prototype_1v1 --matchups $c --games $n --seed 9317408256421 --jobs 4 --out $S/games/$V/${c}_$n > $S/games/$V/log_${c}_$n.txt 2>&1
  echo "$V $c $n exit $? done $(date +%s)" >> $S/games/progress.txt
done
