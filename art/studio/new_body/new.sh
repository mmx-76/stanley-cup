# new.sh <who> <plan>: film the new model. Writes film_<plan>/
powershell -NoProfile -ExecutionPolicy Bypass -File film_new.ps1 $1 $2 2>&1 | grep -i "error\|triangles\|frames\|warn" | head -12
