# go.sh <person>: build, animate, photograph
bash run.sh build.py $1 | grep "Error\|File\|bag"; bash run.sh anim.py $1 | grep "Error\|File\|size"
bash check.sh $1
