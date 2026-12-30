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
  mkdir -p "$dir"
  (cd "$dir" && dotnet "$root/src/Swig/bin/Release/net10.0/Swig.dll" "$@" -csharp -c++ -I"$root/tests/jobs" -o wrap.cxx "$file" >stdout.txt 2>stderr.txt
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
[ $failed = 0 ] && echo "pass $count"
echo "results: $work"
exit $failed
