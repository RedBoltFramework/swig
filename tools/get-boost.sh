#!/bin/sh
# Downloads the Boost headers for the e2e tests. Usage: tools/get-boost.sh [new directory]
# The default directory is .boost/ in the repository.
set -eu
root=$(cd "$(dirname "$0")/.." && pwd)
dest=${1:-$root/.boost}
v=1_90_0
# From https://archives.boost.io/release/1.90.0/source/boost_1_90_0.tar.bz2.json
sha=49551aff3b22cbc5c5a9ed3dbc92f0e23ea50a0f7325b0d198b705e8ee3fc305
[ ! -e "$dest" ] || { echo "$dest exists. Delete it first." >&2; exit 1; }
tmp=$(mktemp -d "$dest.XXXXXX")
trap 'rm -rf "$tmp"' EXIT
curl -fL -o "$tmp/boost.tar.bz2" "https://archives.boost.io/release/1.90.0/source/boost_$v.tar.bz2"
echo "$sha  $tmp/boost.tar.bz2" | sha256sum -c -
mkdir "$tmp/out"
tar -xjf "$tmp/boost.tar.bz2" -C "$tmp/out" "boost_$v/boost"
mv "$tmp/out" "$dest"
