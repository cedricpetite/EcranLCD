#!/bin/sh
# Builds both programs and the installer into release/. Run from Git Bash: sh installer/build.sh
# Needs Rust (x86_64-pc-windows-gnu), MinGW's windres and NSIS (set MAKENSIS if it is somewhere else).
set -e
cd "$(dirname "$0")/.."
cargo test
# keep this computer's folder names out of the programs
home="${CARGO_HOME:-$HOME/.cargo}"
RUSTFLAGS="--remap-path-prefix=$(cygpath -w "$home")=cargo" cargo build --release --bins
mkdir -p release
version=$(sed -n 's/^version = "\(.*\)"/\1/p' Cargo.toml | head -1)
"${MAKENSIS:-$LOCALAPPDATA/tauri/NSIS-3.13/makensis.exe}" -V2 "-DVERSION=$version" installer/glide.nsi
ls -l release
