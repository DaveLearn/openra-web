# openra-web

[OpenRA](https://www.openra.net) in the browser, with its Red Alert, Tiberian Dawn and
Dune 2000 games: the real engine compiled to WebAssembly, with peer-to-peer
multiplayer joined by an invite link.

**Play:** <https://davelearn.github.io/openra-web/>

An unofficial build, not affiliated with the OpenRA developers or Electronic Arts.

`?game=ra`, `?game=cnc` or `?game=d2k` opens a game directly; otherwise the page asks.

The original games' files aren't included. The first time, the page asks for the zip
that OpenRA itself installs for that game. Guests get it from the host, directly over
WebRTC, and the page checks it against OpenRA's checksum.

## Music

It is only on the original CDs. **Manage Content** in the main menu takes the disc
image (Tiberian Dawn or Red Alert) and reads just `scores.mix` from it. Guests get
the music from the host in the background, slowly while a match is running, and it
plays from their next match. There is no source for Dune 2000's yet.

## Playing together

**Multiplayer** in the main menu opens OpenRA's lobby and shows an invite link. Guests
land in the lobby. Afterwards everyone stays connected: when the host opens another
lobby, guests get a button to join it.

Edge, Chrome and Firefox can play together. Everyone needs the same build, which is
checked on joining.

Not working yet: campaign missions (they need Lua).

## Build

Everything runs through [pixi](https://pixi.sh).

    git submodule update --init
    pixi run dotnet workload install wasm-tools   # once
    pixi run build          # about 5 minutes; build-dev is quick to build, slow to run
    pixi run serve          # http://localhost:8120
    pixi run publish-site   # builds, then pushes build/site to gh-pages

With a game's zip in `build/content/`, <http://localhost:8120/?dev&game=ra> uses it
without asking. These are never published.

Page options: `lan` (no STUN), `via=torrent` or `via=nostr` (find each other
over only BitTorrent trackers or only Nostr relays, instead of both), `arg=Section.Key=value` (any OpenRA setting). F8 shows or
hides the frame rate.

## How it fits together

- `engine/`: OpenRA, with changes behind `Platform.IsWeb`. A browser page has one thread
  and no sockets, so the page calls `Game.RunFrame` for each frame, and the server runs
  inside it (`Server.Step`).
- `IByteLink`: what OpenRA's network protocol travels over instead of TCP. The host's
  own player uses `LocalLink`; everyone else comes through `web/WebLink.cs` and
  `web/wwwroot/net.js`, over WebRTC.
- `web/OpenGL.cs`, `web/webgl.c`: OpenRA's renderer is used as it is, linked straight to
  WebGL 2. These replace its OpenGL bindings, and answer anything that would otherwise
  make the page wait for the graphics process.
- `web/wwwroot/main.js`: loading, invite link, settings. A Worker keeps the game going
  while the tab is hidden, so a host in the background doesn't hold everyone up.
- `web/wwwroot/disc.js`: finds one file in a CD image without reading the rest.
- `web/wwwroot/p2p.js`: finds the host and connects, trying again until it works. The other
  Netfest games use the same file.
- `web/wwwroot/loading.js`, `loading.css`: the loading screens. They animate only transform and
  opacity, which browsers keep going while the engine blocks the page.
- `pack.py`: puts the site together, and gives each build its own version.

Every player's computer runs the whole battle and must get exactly the same result;
OpenRA compares fingerprints as it goes. Edge against Firefox has been tested through a
26-minute game with eight players.

## Credits

OpenRA is by [its developers and contributors](licenses/openra-authors.txt), GPL-3.0-or-later,
and so is everything here. Sound, key table and font code are adapted from
[Redline Wars](https://github.com/Randynamic/redlinewars). Other licences are listed in
[licenses/README.txt](licenses/README.txt).
