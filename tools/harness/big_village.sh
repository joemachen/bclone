#!/usr/bin/env bash
# D1399 — the big village stress test (`specs/big-village.md §6`). Run from the repo's root.
#   pose  <out-folder> <people …>            headless: pose and run on, a summer and a winter save each (YEAR=20 unless set)
#   time  <folder-of-saves | save[;save…]>   headless: ticks, allocation, save and load (TICKS=960 unless set)
#   frame <save> <out.csv> [NAME=value …]    needs a window: one frame sample (`KITH_FRAME_SAMPLE_*`, the spec's table), and SECONDS (40 unless
#                                            set) and SCREEN (1 unless set; `none` is headless, a trial of the run and never a number)
# CONFIG=Debug|Release picks the sim's build for pose and time. frame plays the build run.bat plays: build the view first.
#                                            and SIZE=1920x1080 the window's (1280x800 unless set; the sample's first lines say what it got)
# CORES=<hex mask> holds time or frame to those logical processors: F0000 is an i7-12700KF's four slower cores. No Windows setting is changed.
# The harness is copied into the tests to run and taken out again, however this ends. Nothing is written but where you say.
set -u
root="$(pwd)"
[ -f "$root/Kith.sln" ] || { echo "run it from the repo's root"; exit 2; }
job="${1:-}"; shift || true
config="${CONFIG:-Release}"   # Debug is what run.bat plays
copy="$root/tests/Kith.Sim.Tests/ZzBigVillage.cs"

build() {
  cp "$root/tools/harness/ZzBigVillage.cs" "$copy"
  trap 'rm -f "$copy"' EXIT
  dotnet build tests/Kith.Sim.Tests -c "$config" --nologo -v q 2>&1 | grep -E "error|rror\(s\)" | sort -u | head -20
  [ "${PIPESTATUS[0]}" -eq 0 ] || { echo "it did not build"; exit 1; }
  # The harness is in the DLL now, not in the tree: the next suite run builds without it.
  rm -f "$copy"
}

run() { dotnet test tests/Kith.Sim.Tests -c "$config" --no-build --nologo --filter "FullyQualifiedName~ZzBigVillage.$1" --logger "console;verbosity=detailed" 2>&1 | grep -E "ZZ[A-Z] |Failed|Passed!|Error|rror Message|Exception |   at Kith" ; }

# This shell and everything it starts from here on, and nothing else on the PC.
hold() {
  [ -n "${CORES:-}" ] || return 0
  powershell -NoProfile -Command "\$p = Get-Process -Id $(cat /proc/$$/winpid); \$p.ProcessorAffinity = [IntPtr]0x$CORES; 'held to 0x{0:X}' -f [int64]\$p.ProcessorAffinity"
}

case "$job" in
  pose)
    out="$1"; shift
    mkdir -p "$out"
    build
    # Side by side: nothing here is timed, and each size is its own process.
    for people in "$@"; do ( rm -f "$out/pose-$people.txt"; ZZ_OUT="$out" ZZ_LOG="$out/pose-$people.txt" ZZ_PEOPLE="$people" ZZ_YEAR="${YEAR:-20}" run Pose ) & done
    wait ;;
  time)
    build
    hold
    ZZ_SAVES="$1" ZZ_TICKS="${TICKS:-960}" run Time ;;
  frame)
    save="$1"; csv="$2"; shift 2
    : "${GODOT:?set GODOT to the Godot executable}"
    : "${APPDATA_COPY:?set APPDATA_COPY to a private folder, never the real one}"
    export KITH_FRAME_SAMPLE=40 KITH_FRAME_SAMPLE_SAVE="$save" KITH_FRAME_SAMPLE_OUT="$csv" KITH_FRAME_SAMPLE_VSYNC=0
    where=(--screen 1)
    size=()
    for pair in "$@"; do
      case "$pair" in
        SECONDS=*) export KITH_FRAME_SAMPLE="${pair#*=}" ;;
        SIZE=*) size=(--resolution "${pair#*=}") ;;
        SCREEN=none) where=(--headless) ;;
        SCREEN=*) where=(--screen "${pair#*=}") ;;
        *) export "KITH_FRAME_SAMPLE_$pair" ;;
      esac
    done
    hold
    # A private copy of the player's data folder, and the working folder beside the CSV, so nothing lands in theirs or in the repo.
    cd "$(dirname "$csv")" && APPDATA="$APPDATA_COPY" "$GODOT" --path "$root/src/Kith.Game" "${where[@]}" "${size[@]}" 2>&1 | grep -E "^\[frame\]|^ERROR" ;;
  *) sed -n 2,11p "$0"; exit 2 ;;
esac
