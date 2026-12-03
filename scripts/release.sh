#!/usr/bin/env bash
# Creates a new release of Orkest stoelenplan and publishes it on GitHub.
#
#   scripts/release.sh <version> [release-notes.md] [--dry-run] [-y]
#
#   <version>           e.g. 1.2.0 (without "v"); the tag becomes v<version>
#   release-notes.md    optional: text for the release; without a file GitHub generates
#                       a list of the changes since the previous release
#   --dry-run           only build and package (in publish/release/), publish nothing
#   -y                  do not ask for confirmation before publishing
#
# Steps: check (clean working tree, on main, tag does not exist yet, gh logged in),
# set the version in the project and commit it, build for Windows, Linux and macOS
# (Apple Silicon and Intel), package, push main and create the release with the files.

set -euo pipefail

cd "$(dirname "$0")/.."

PROJECT=src/OrchestraSeating.Desktop
CSPROJ=$PROJECT/OrchestraSeating.Desktop.csproj
NAME=OrkestStoelenplan               # AssemblyName: name of the program and the release files
PLATFORMS=(win-x64 linux-x64 osx-arm64 osx-x64)

fail() { echo "Error: $*" >&2; exit 1; }
step() { echo; echo "==> $*"; }

version=""
notes=""
dry_run=false
yes=false
for arg in "$@"; do
    case "$arg" in
        --dry-run) dry_run=true ;;
        -y) yes=true ;;
        -h|--help) sed -n '2,15p' "$0" | sed 's/^# \{0,1\}//'; exit 0 ;;
        -*) fail "unknown option $arg" ;;
        *)
            if [[ -z "$version" ]]; then version=$arg
            elif [[ -z "$notes" ]]; then notes=$arg
            else fail "too many arguments"
            fi ;;
    esac
done

[[ -n "$version" ]] || fail "give a version, e.g. scripts/release.sh 1.2.0"
version=${version#v}
[[ "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || fail "the version must look like 1.2.3, not '$version'"
tag=v$version
[[ -z "$notes" || -f "$notes" ]] || fail "release notes '$notes' not found"

# --- Checks -----------------------------------------------------------------------

step "Checking"
command -v dotnet >/dev/null || fail "dotnet (SDK 10) is not installed"
[[ -z "$(git status --porcelain)" ]] || fail "the working tree has uncommitted changes; commit or stash them first"
if ! $dry_run; then
    command -v gh >/dev/null || fail "GitHub CLI (gh) is not installed"
    gh auth status >/dev/null 2>&1 || fail "not logged in to GitHub; run 'gh auth login'"
    [[ "$(git branch --show-current)" == main ]] || fail "releases are made from main"
    git fetch --quiet origin
    [[ -z "$(git rev-list HEAD..origin/main)" ]] || fail "origin/main has commits that are not here yet; run 'git pull' first"
    ! git rev-parse -q --verify "refs/tags/$tag" >/dev/null || fail "tag $tag already exists"
    ! gh release view "$tag" >/dev/null 2>&1 || fail "release $tag already exists on GitHub"
fi
echo "Version $version, tag $tag$($dry_run && echo ' (dry run: nothing will be published)')"

# --- Test -------------------------------------------------------------------------
# Before anything changes, so a failing test stops the release with nothing done.

step "Testing"
dotnet test OrchestraSeating.slnx -nologo -v quiet || fail "tests failed; nothing was released"

# --- Set the version --------------------------------------------------------------

current=$(sed -n 's|.*<Version>\(.*\)</Version>.*|\1|p' "$CSPROJ")
if [[ "$current" != "$version" ]]; then
    if $dry_run; then
        echo "Project version is $current; a real release changes it to $version (dry run: not changed)"
    else
        step "Version $current → $version"
        sed -i.bak "s|<Version>$current</Version>|<Version>$version</Version>|" "$CSPROJ" && rm -f "$CSPROJ.bak"
        git commit --quiet -m "Set version to $version" -- "$CSPROJ"
        git log --oneline -1
    fi
else
    echo "Project version is already $version"
fi

# --- Build ------------------------------------------------------------------------

rm -rf publish
for rid in "${PLATFORMS[@]}"; do
    step "Building for $rid"
    dotnet publish "$PROJECT" -c Release -r "$rid" \
        --self-contained true -p:PublishSingleFile=true \
        -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true \
        -p:DebugType=none -o "publish/$rid" -v quiet -nologo

    # The translations (satellite assemblies) must be inside the single program file.
    program=$(find "publish/$rid" -maxdepth 1 -type f -name 'OrkestStoelenplan*' | head -1)
    for translation in "$PROJECT"/Localization/Strings.*.resx; do
        language=$(basename "$translation" .resx); language=${language#Strings.}
        grep -aq "$language/OrkestStoelenplan.resources.dll" "$program" \
            || fail "the $rid build does not contain the '$language' translation"
    done
done

# --- Package ----------------------------------------------------------------------
# Windows and Linux as a single file; macOS as .tar.gz, so the file stays executable
# after downloading.

step "Packaging"
out=publish/release
mkdir -p "$out"
files=()
for rid in "${PLATFORMS[@]}"; do
    case "$rid" in
        win-*)
            target=$out/$NAME-$version-$rid.exe
            cp "publish/$rid/$NAME.exe" "$target" ;;
        linux-*)
            target=$out/$NAME-$version-$rid
            cp "publish/$rid/$NAME" "$target"
            chmod +x "$target" ;;
        osx-*)
            target=$out/$NAME-$version-$rid.tar.gz
            chmod +x "publish/$rid/$NAME"
            tar -czf "$target" -C "publish/$rid" "$NAME" ;;
    esac
    files+=("$target")
done

# Checksums, so a download can be checked: sha256sum -c SHA256SUMS --ignore-missing
sums=$out/SHA256SUMS
(
    cd "$out"
    names=("${files[@]##*/}")
    if command -v sha256sum >/dev/null; then sha256sum "${names[@]}"; else shasum -a 256 "${names[@]}"; fi
) > "$sums"
files+=("$sums")
ls -lh "${files[@]}"

if $dry_run; then
    step "Dry run done; the files are in $out/"
    exit 0
fi

# --- Publish ----------------------------------------------------------------------

if ! $yes; then
    echo
    read -r -p "Push main and publish release $tag on GitHub? [y/N] " answer
    [[ "$answer" =~ ^[yYjJ]$ ]] || { echo "Stopped; nothing was published (the version commit is still there locally)."; exit 1; }
fi

step "Pushing main"
git push --quiet origin main

step "Creating release $tag"
notes_option=(--generate-notes)
[[ -n "$notes" ]] && notes_option=(--notes-file "$notes")
gh release create "$tag" "${files[@]}" \
    --target main \
    --title "Orkest stoelenplan $version" \
    "${notes_option[@]}"

git fetch --quiet --tags origin
step "Done: $(gh release view "$tag" --json url -q .url)"
