# Makine geneli sira: al <ad> <azami>; birak. Kilitler proje klasorunde tutulur, olen surecin kilidi kendiliginden bosalir.
_K="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/.kilit"; mkdir -p "$_K"; _TUT=""
birak(){ [ -n "$_TUT" ] && rm -rf "$_TUT"; _TUT=""; }
al(){ local ad=$1 n=$2 i p; trap birak EXIT INT TERM; while true; do for i in $(seq 1 $n); do local d="$_K/$ad.$i"; if mkdir "$d" 2>/dev/null; then echo $$ > "$d/pid"; _TUT="$d"; return 0; fi; p=$(cat "$d/pid" 2>/dev/null); if [ -n "$p" ] && ! kill -0 "$p" 2>/dev/null; then rm -rf "$d"; fi; done; sleep $((2 + RANDOM % 3)); done; }
bellek(){ while true; do local m=$(awk '/MemFree/{print int($2/1024)}' /proc/meminfo); [ "$m" -ge "${1:-2500}" ] && return 0; sleep 5; done; }
