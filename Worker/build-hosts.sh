#!/bin/sh
set -eu
cd "$(dirname "$0")"
mkdir -p bin
zig cc -target x86_64-linux-gnu.2.17 -Os -rdynamic -o bin/host-linux host.c -ldl
zig cc -target x86_64-macos.10.15 -Os -rdynamic -o bin/host-mac host.c
