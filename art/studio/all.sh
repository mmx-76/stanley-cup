# all.sh <people>: build, animate and look (c_<person>.png), two at a time
for w in "$@"; do (bash run.sh build.py $w > log_$w.txt; bash run.sh anim.py $w >> log_$w.txt) & done; wait
for w in "$@"; do echo "== $w"; grep -A12 "Traceback" log_$w.txt | cut -c1-300; grep "gameface\|lip top\|size MB" log_$w.txt; grep "through\|inside" log_$w.txt | grep -v "after *0.0" ; done; bash look.sh "$@"
