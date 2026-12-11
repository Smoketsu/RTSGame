# rts/docs/reports/water_strength/run_split.sh
# Runs the split-profile arms of P-013 with the scratch runner built from splitplay_Program.cs.txt: wcm (Water's plan from data_cmoff,
# counter-mix off; the opponent shipped) and ocm (Water shipped; the opponent from data_cmoff), base seed 9317408256421, simulation data the
# shipped copy data_ctl. Two processes per cell (games 0-11 and 12-23), and the wcm fire_vs_water extension (games 24-71). Records go to
# <scratch>/split/<arm>/<cell>_<n>/ and are merged into <scratch>/games/<arm>/<cell>_<n>/balance.jsonl for analyze_variants.py.
# Part of rts/docs/reports/water_strength. Usage: bash run_split.sh <scratch dir>
S=$1
P="dotnet $S/splitplay/bin/Release/net8.0/splitplay.dll $S/data_ctl"
arm() { # arm <tag> <water data> <opponent data> <cell> <first> <count> <file>
  mkdir -p $S/split/$1/$4_$8; $P $S/data_$2 $S/data_$3 9317408256421 $4 $5 $6 > $S/split/$1/$4_$8/$7.jsonl; }
for c in fire_vs_water earth_vs_water skai_vs_water; do arm wcm cmoff ctl $c 0 12 part0 24 & arm wcm cmoff ctl $c 12 12 part1 24; wait; done
for c in fire_vs_water earth_vs_water; do arm ocm ctl cmoff $c 0 12 part0 24 & arm ocm ctl cmoff $c 12 12 part1 24; wait; done
arm wcm cmoff ctl fire_vs_water 24 24 ext_24 72 & arm wcm cmoff ctl fire_vs_water 48 24 ext_48 72; wait
for d in $S/split/*/*_*; do t=$(basename $(dirname $d)); c=$(basename $d); mkdir -p $S/games/$t/$c; cat $d/*.jsonl > $S/games/$t/$c/balance.jsonl; done
