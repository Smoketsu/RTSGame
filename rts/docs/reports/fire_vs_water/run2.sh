# rts/docs/reports/fire_vs_water/run2.sh
# Runs one --balance cell on a scratch data copy: run2.sh <variant> <matchup> <games>; output out/<variant>_<matchup>
S=/tmp/claude-0/-home-user-RTSGame/939578b4-ce89-5084-a935-f29030da5d28/scratchpad/firewater
v=$1; m=$2; n=$3
mkdir -p $S/cache_$v $S/out/${v}_$m
cd /home/user/RTSGame
start=$(date +%s)
RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=$S/cache_$v dotnet run --no-build -c Release --project rts/tools/BalanceHarness -- --data $S/data_$v --balance --profile aggressive_s5 --maps prototype_1v1 --matchups $m --games $n --seed 7701042219 --jobs 4 --out $S/out/${v}_$m > $S/out/log_${v}_$m.txt 2>&1
echo "${v}_$m $n done $(( $(date +%s) - start )) s" >> $S/progress.txt
