#!/usr/bin/env bash
# Non-Unity lint: formatting, file/type names, .meta presence, and folder layout.
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$root"

failures=0

fail() {
  echo "lint: $*" >&2
  failures=$((failures + 1))
}

echo "Checking forbidden top-level Assets folders..."
for dir in Assets/Prefabs Assets/Scripts Assets/Materials; do
  if [[ -d "$dir" ]]; then
    fail "Remove top-level $dir. Organize by architectural layer, then feature."
  fi
done

echo "Checking Unity .meta files..."
while IFS= read -r -d '' path; do
  if [[ "$path" == *.meta ]]; then
    asset="${path%.meta}"
    if [[ ! -e "$asset" ]]; then
      fail "Orphan meta file: $path"
    fi
    continue
  fi

  if [[ ! -e "${path}.meta" ]]; then
    fail "Missing meta file: ${path}.meta"
  fi
done < <(find Assets -mindepth 1 -print0)

echo "Checking C# file names against the primary type..."
while IFS= read -r -d '' file; do
  filename="$(basename "$file" .cs)"
  type_name="$(
    grep -E -m1 '^[[:space:]]*(public|internal|file)?[[:space:]]*((sealed|abstract|static|partial|readonly)[[:space:]]+)*(class|struct|interface|enum|record)[[:space:]]+' "$file" \
      | sed -E 's/.*[[:space:]](class|struct|interface|enum|record)[[:space:]]+(class[[:space:]]+)?([A-Za-z_][A-Za-z0-9_]*).*/\3/' \
      || true
  )"

  if [[ -z "$type_name" ]]; then
    fail "No primary type found in $file"
    continue
  fi

  if [[ "$type_name" != "$filename" ]]; then
    fail "$file declares $type_name"
  fi
done < <(find Assets -name '*.cs' -print0)

run_format() {
  local project_root="$1"
  (
    cd "$project_root"
    dotnet restore Tools/Lint/Tactics.Lint.csproj --nologo
    if ! dotnet format Tools/Lint/Tactics.Lint.csproj whitespace --verify-no-changes --verbosity minimal --no-restore; then
      dotnet format Tools/Lint/Tactics.Lint.csproj whitespace --verify-no-changes --verbosity diagnostic --no-restore
      return 1
    fi
  )
}

echo "Checking C# whitespace with dotnet format..."
# Format LF copies so a Windows CRLF working tree matches the Linux CI checkout.
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
mkdir -p "$tmp/Tools/Lint"
cp .editorconfig "$tmp/.editorconfig"
cp Tools/Lint/Tactics.Lint.csproj "$tmp/Tools/Lint/Tactics.Lint.csproj"
while IFS= read -r -d '' file; do
  dest="$tmp/$file"
  mkdir -p "$(dirname "$dest")"
  sed 's/\r$//' "$file" > "$dest"
done < <(find Assets -name '*.cs' -print0)
run_format "$tmp"

if [[ "$failures" -ne 0 ]]; then
  echo "lint: $failures check(s) failed." >&2
  exit 1
fi

echo "lint: all checks passed."
