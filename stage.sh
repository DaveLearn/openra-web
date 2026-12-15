#!/bin/bash
# Assembles build/site. For testing on this computer it also links the original
# games' files in build/site/dev (open /?dev&game=cnc); publish_site.sh removes them.
set -e
cd "$(dirname "$0")"
python3 pack.py
for zip in build/content/*.zip; do
  [ -f "$zip" ] || continue
  mkdir -p build/site/dev
  ln -sf "../../content/$(basename "$zip")" build/site/dev/
done
