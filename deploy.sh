#!/usr/bin/env bash
# Build the game and deploy it to GitHub Pages (the gh-pages branch).
#
# Usage: ./deploy.sh
#
# The published bundle is staged in a temporary directory, the <base href>
# is patched to the project-page path, a .nojekyll marker is added (otherwise
# Jekyll deletes the _framework folder and the app cannot boot), and the
# result is force-pushed to the gh-pages branch. The main branch is untouched.
set -euo pipefail
cd "$(dirname "$0")"

REMOTE="origin"
BRANCH="gh-pages"
BASE_PATH="/connect4/"   # project page: /<repo name>/ — keep in sync with the repo name
PUBLISH_DIR="src/Connect4.Web/bin/Release/net11.0/publish/wwwroot"

export PATH="$HOME/.dotnet:$PATH"
dotnet publish src/Connect4.Web -c Release --nologo -v q

[ -f "$PUBLISH_DIR/index.html" ] || { echo "publish output missing: $PUBLISH_DIR" >&2; exit 1; }

STAGE="$(mktemp -d)"
trap 'rm -rf "$STAGE"' EXIT
cp -a "$PUBLISH_DIR/." "$STAGE/"

# GitHub Pages compresses on the fly; the pre-compressed duplicates would
# just bloat the branch.
find "$STAGE" -name '*.gz' -delete
find "$STAGE" -name '*.br' -delete

# Point the app at the project-page path (the repo keeps href="/" for local dev).
sed -i "s|<base href=\"/\" />|<base href=\"$BASE_PATH\" />|" "$STAGE/index.html"
grep -q "<base href=\"$BASE_PATH\" />" "$STAGE/index.html" || { echo "base href patch failed" >&2; exit 1; }

touch "$STAGE/.nojekyll"

REMOTE_URL="$(git remote get-url "$REMOTE")"
git -C "$STAGE" init -q -b "$BRANCH"
git -C "$STAGE" add -A
git -C "$STAGE" -c user.name="$(git config user.name)" \
                -c user.email="$(git config user.email)" \
    commit -q -m "Deploy $(date -u +%Y-%m-%dT%H:%MZ)"
git -C "$STAGE" push -q --force "$REMOTE_URL" "$BRANCH"

echo "Deployed to $BRANCH; GitHub Pages refreshes within a minute."