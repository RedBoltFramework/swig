#!/bin/bash
# Compares a run with -jobs N against the serial run for each interface file in tests/jobs. Build swig.slnx first.
# The results stay in a new temporary directory.
root=$(cd "$(dirname "$0")/.." && pwd)
work=$(mktemp -d)
export SWIG_LIB=$root/Lib
unset SWIG_JOBS_LOG
failed=0
count=0
run() { # directory, file, options
  local dir=$1 file=$2; shift 2
  local lang=-c++
  [[ $file == */c1.i ]] && lang=  # A C module
  mkdir -p "$dir"
  (cd "$dir" && dotnet "$root/src/Swig/bin/Release/net10.0/Swig.dll" "$@" -csharp $lang -I"$root/tests/jobs" -o wrap.cxx "$file" >stdout.txt 2>stderr.txt
   echo $? >exit.txt)
}
for file in "$root"/tests/jobs/*.i; do
  for options in "" "-Wall" "-Werror" "-noproxy" "-namespace X.Y -directors" "-MMD" "-outfile all.cs" "-outdir none/"; do
    count=$((count + 1))
    run "$work/$count/serial" "$file" $options
    for n in 2 5; do
      run "$work/$count/$n" "$file" $options -jobs $n
      diff -r "$work/$count/serial" "$work/$count/$n" >/dev/null || { echo "FAIL $(basename "$file") -jobs $n $options"; failed=1; }
    done
  done
done

# A file that only one process can read. `$1` is the name of the case.
special() {
  count=$((count + 1))
  for n in 1 2 5; do
    case $1 in
      options) run "$work/$1/$n" "$root/tests/jobs/extra.i" @<(echo -DEXTRA) -jobs $n ;;
      input) run "$work/$1/$n" <(cat "$root/tests/jobs/extra.i") -DEXTRA -module extra -jobs $n ;;
      include) mkdir -p "$work/$1/$n"; mkfifo "$work/$1/fifo$n"; ln -s "../fifo$n" "$work/$1/$n/part.i"
        echo '%module extra
%include "part.i"
int g(int a);' >"$work/$1/$n/top.i"
        cat "$root/tests/jobs/extra.i" >"$work/$1/fifo$n" &
        run "$work/$1/$n" top.i -DEXTRA -jobs $n
        kill $! 2>/dev/null; rm "$work/$1/$n/part.i" ;;
      features) SWIG_FEATURES="-DEXTRA -jobs $n" run "$work/$1/$n" "$root/tests/jobs/extra.i" ;;
    esac
    diff -r "$work/$1/1" "$work/$1/$n" >/dev/null || { echo "FAIL $1 -jobs $n"; failed=1; }
  done
}
for name in options input include features; do special $name; done

# Each read of ns_last_pid can give a different text. The run must find this and use the serial generation.
if [ -r /proc/sys/kernel/ns_last_pid ]; then
  count=$((count + 1))
  printf '%%module change\nint f1(int a); int f2(int a);\nint x =\n%%include "/proc/sys/kernel/ns_last_pid"\n;\n' >"$work/change.i"
  SWIG_JOBS_LOG=$work/change.log run "$work/change" "$work/change.i" -jobs 4
  grep -q "fallback: the input is different" "$work/change.log" || { echo "FAIL change"; failed=1; }
fi

[ $failed = 0 ] && echo "pass $count"
echo "results: $work"
exit $failed
