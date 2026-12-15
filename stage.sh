#!/bin/bash
# Assembles build/site. For testing on this computer it also links Red Alert's
# files in build/site/dev (open /?dev); publish_site.sh removes them.
set -e
cd "$(dirname "$0")"
python3 pack.py
if [ -f build/content/ra-quickinstall.zip ]; then
  mkdir -p build/site/dev
  ln -sf ../../content/ra-quickinstall.zip build/site/dev/ra-quickinstall.zip
fi
