# go.sh <person>: build, animate, photograph
bash run.sh build.py $1 | grep "Error\|File\|line \|hair\|locks"; bash run.sh anim.py $1 | grep "Error\|File\|size\|mm\|trunk"
bash check.sh $1
