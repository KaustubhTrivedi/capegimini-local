#!/usr/bin/env bash
set -euo pipefail

root=$(cd "$(dirname "$0")/.." && pwd)
remote=${WIKI_REMOTE:-https://github.com/KaustubhTrivedi/capegimini-local.wiki.git}
shopt -s nullglob
pages=("$root"/docs/wiki/*.md)
if (( ${#pages[@]} == 0 )); then
  echo "No Markdown pages in docs/wiki. Leaving the wiki unchanged." >&2
  exit 1
fi

sha=$(git -C "$root" rev-parse --short HEAD)
tmp=$(mktemp -d)
trap 'rm -rf -- "$tmp"' EXIT
wiki="$tmp/wiki"
if ! git clone -- "$remote" "$wiki"; then
  echo "Wiki clone failed. In GitHub, open Wiki and create and save the first page in the web UI once. Then check WIKI_REMOTE and Git access and retry." >&2
  exit 1
fi

# Only root Markdown pages are managed here. Keep attachments and subdirectories.
for page in "$wiki"/*.md; do
  if [[ ! -f "$root/docs/wiki/${page##*/}" || -L "$page" ]]; then
    rm -f -- "$page"
  fi
done
cp "${pages[@]}" "$wiki/"
cd "$wiki"
git add -A -- '*.md'
if git diff --cached --quiet; then
  echo "Wiki already matches $sha."
  exit 0
fi
git commit -m "Publish ALMS wiki from $sha" -m "Co-Authored-By: GPT-6.3 Astra <noreply@openai.com>"
git push origin HEAD
