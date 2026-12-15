#!/bin/bash
# Puts the built page, the engine's data and (for local testing only) Red Alert's files in build/site.
set -e
cd "$(dirname "$0")"
mkdir -p build/site
rsync -a --delete --exclude dev build/publish/wwwroot/ build/site/
python3 pack.py build/site/openra.zip
mkdir -p build/site/dev && ln -sf ../../content/ra-quickinstall.zip build/site/dev/ra-quickinstall.zip
