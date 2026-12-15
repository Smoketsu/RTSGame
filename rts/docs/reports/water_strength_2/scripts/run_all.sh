#!/bin/bash
# rts/docs/reports/water_strength_2/scripts/run_all.sh
# Helper of the P-013 options A and C re-measure; see README.md in this folder. Part of rts/docs/reports/water_strength_2.
S=/tmp/claude-0/-home-user-RTSGame/939578b4-ce89-5084-a935-f29030da5d28/scratchpad/p13
cd /home/user/RTSGame/.claude/worktrees/agent-a4251c4edffed8c97
bash $S/run_m.sh new aggressive_s5 rts/data fire_vs_water:72 earth_vs_water:72 skai_vs_water:72 water_vs_water:24 fire_vs_skai:24 earth_vs_skai:24 earth_vs_fire:24 fire_vs_fire:24 earth_vs_earth:24 skai_vs_skai:24
bash $S/run_m.sh ctl aggressive_s5 $S/ctl/rts/data fire_vs_water:72 skai_vs_water:72 earth_vs_water:72 fire_vs_skai:24 earth_vs_skai:24 earth_vs_fire:24 fire_vs_fire:24 earth_vs_earth:24 skai_vs_skai:24
bash $S/run_m.sh rxdd aggressive_s5_rxdd rts/data fire_vs_water:24 earth_vs_water:24 skai_vs_water:24
echo all > $S/m/all_done
