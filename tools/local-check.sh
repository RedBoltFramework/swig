#!/bin/bash
# Compares the output of each interface file in tests/local with tests/local/expected/<name>. Build swig.slnx first.
# The results stay in a new temporary directory. To accept a result, copy its directory to tests/local/expected.
root=$(cd "$(dirname "$0")/.." && pwd)
work=$(mktemp -d)
export SWIG_LIB=$root/Lib
unset SWIG_FEATURES
failed=0
count=0
cd "$root/tests/local" || exit 1 # The messages contain the relative name of the file
for file in *.i; do
  name=${file%.i}
  for n in 1 3; do
    count=$((count + 1))
    dir=$work/$n/$name
    extra=
    [ "$name" = format ] && extra="-msstyle -doxygen"
    [ "$name" = ownedresult_override ] && extra="-ownedresult global::My.Annotations.Owned"
    [ "$name" = ownedresult ] && extra=-doxygen
    mkdir -p "$dir"
    dotnet "$root/src/Swig/bin/Release/net10.0/Swig.dll" -csharp -c++ -DSWIG_CSHARP_NO_EXCEPTION_HELPER -DSWIG_CSHARP_NO_STRING_HELPER \
      -DSWIG_CSHARP_NO_STRING_WITH_LENGTH_HELPER -DSWIG_CSHARP_NO_IMCLASS_STATIC_CONSTRUCTOR -jobs $n $extra -outdir "$dir" -o "$dir/wrap.cxx" "$file" \
      >"$dir/stdout.txt" 2>"$dir/stderr.txt"
    echo $? >"$dir/exit.txt"
    diff -r "expected/$name" "$dir" || { echo "FAIL $name -jobs $n"; failed=1; }
  done
done

[ $failed = 0 ] && echo "pass $count"
echo "results: $work"
exit $failed
