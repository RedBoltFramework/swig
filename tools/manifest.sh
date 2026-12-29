#!/bin/sh
# Writes tests/manifest.tsv from the upstream makefiles. @UP@ stands for the SWIG source root.
set -eu
root=$(cd "$(dirname "$0")/.." && pwd)
up=${1:-/home/rk/src/projects/swig/upstream}
make --no-print-directory -s -r -f "$root/tests/manifest.mk" check UP="$up" \
  srcdir="$up/Examples/test-suite/csharp" top_srcdir="$up" top_builddir="$up" CSHARPCONVERTPATH=echo \
  HAVE_CXX11=1 HAVE_CXX14=1 HAVE_CXX17=1 HAVE_CXX20=1 HAVE_CXX23=1 HAVE_CXX26=0 |
  grep -E '^(c|cpp|multicpp)test	' | sed "s|$up|@UP@|g" | LC_ALL=C sort -k2,2 > "$root/tests/manifest.tsv"
