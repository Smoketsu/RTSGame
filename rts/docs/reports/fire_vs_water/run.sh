# rts/docs/reports/fire_vs_water/run.sh
# Runs one fire_vs_water --balance variant on a scratch data copy: run.sh <variant> <games> [profile]
S=/tmp/claude-0/-home-user-RTSGame/939578b4-ce89-5084-a935-f29030da5d28/scratchpad/firewater
v=$1; n=$2; p=${3:-aggressive_s5}
mkdir -p $S/cache_$v $S/out/$v
cd /home/user/RTSGame
start=$(date +%s)
RTS_CHUNK_GAMES=1 RTS_WORKER_CACHE=$S/cache_$v dotnet run --no-build -c Release --project rts/tools/BalanceHarness -- --data $S/data_$v --balance --profile $p --maps prototype_1v1 --matchups fire_vs_water --games $n --seed 7701042219 --jobs 4 --out $S/out/$v > $S/out/log_$v.txt 2>&1
echo "$v $n done $(( $(date +%s) - start )) s" >> $S/progress.txt
