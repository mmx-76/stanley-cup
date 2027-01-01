# run.sh <script> [args]: Blender without a window, with our own add-ons
export BLENDER_USER_RESOURCES="$(cygpath -w $PWD/blender_user)" PYTHONPATH="$(cygpath -w $PWD)"; S=$1; shift
../../blender/blender.exe -b --python-use-system-env --python-exit-code 1 -P $S -- "$@" 2>&1 | grep -v "INFO\|Saved:\|OBJ import\|^$\|Texture "
