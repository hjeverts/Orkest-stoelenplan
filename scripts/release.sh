#!/usr/bin/env bash
# Starts a release: puts the tag v<version> on main, with the version in pyproject.toml. GitHub
# Actions then tests and builds the app for every system and makes a draft release with the
# downloads. That becomes public when you publish it on GitHub.
#
#   scripts/release.sh           check, ask and push the tag
#   scripts/release.sh --check   only check
#
# Set the version first, in a pull request: `uv version 2.1.0` (a test version: 2.1.0b1).
set -euo pipefail

cd "$(dirname "$0")/.."

fail() { echo "Error: $*" >&2; exit 1; }

check_only=false
case "${1:-}" in
    "") ;;
    --check) check_only=true ;;
    -h|--help) sed -n '2,9p' "$0" | sed 's/^# \{0,1\}//'; exit 0 ;;
    *) fail "unknown argument $1" ;;
esac

version=$(sed -n 's/^version = "\(.*\)"$/\1/p' pyproject.toml)
tag=v$version
[[ "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+((a|b|rc)[0-9]+)?$ ]] ||
    fail "$version in pyproject.toml is not a version to release; set one with 'uv version'"
[[ -z "$(git status --porcelain)" ]] || fail "there are changes that are not committed"
[[ "$(git branch --show-current)" == main ]] || fail "releases are made from main"
git fetch --quiet --tags origin
[[ "$(git rev-parse HEAD)" == "$(git rev-parse origin/main)" ]] || fail "main is not the same as on GitHub"
! git rev-parse -q --verify "refs/tags/$tag" >/dev/null || fail "tag $tag already exists"
echo "Ready to release $tag: $(git log -1 --format='%h %s')"
if $check_only; then exit 0; fi

read -r -p "Push tag $tag to GitHub? [y/N] " answer
[[ "$answer" =~ ^[yYjJ]$ ]] || { echo "Stopped; nothing was done."; exit 1; }
git tag "$tag"
git push --quiet origin "refs/tags/$tag" || { git tag -d "$tag" >/dev/null; fail "the tag could not be pushed"; }
echo "GitHub is building the release now. The draft appears in about ten minutes at"
echo "https://github.com/hjeverts/orchestra-seating-plan/releases"
