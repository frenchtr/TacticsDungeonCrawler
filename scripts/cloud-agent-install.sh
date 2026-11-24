#!/usr/bin/env bash
# Idempotent Cloud Agent install for Unity CLI + Editor + license + MCP.
# Secrets used (never printed): UNITY_LICENSE, UNITY_EMAIL, UNITY_PASSWORD
set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$REPO_ROOT"

UNITY_VERSION="6000.6.7f1"
EDITOR_BIN="$HOME/Unity/Hub/Editor/${UNITY_VERSION}/Editor/Unity"
LIC_DIR="$HOME/.local/share/unity3d/Unity"
export PATH="$HOME/.local/bin:/usr/local/bin:$PATH"
export UNITY_NON_INTERACTIVE=1

need_cmd() {
  command -v "$1" >/dev/null 2>&1
}

ensure_cli() {
  if need_cmd unity; then
    echo "unity_cli=$(unity --version)"
  else
    curl -fsSL https://unity.com/install.sh | bash
  fi
  # Login shells on Ubuntu may skip ~/.bashrc PATH; keep /usr/local/bin wired.
  if [ -x "$HOME/.local/bin/unity" ]; then
    sudo ln -sf "$HOME/.local/bin/unity" /usr/local/bin/unity
  fi
  need_cmd unity
  echo "unity_cli=$(unity --version)"
}

ensure_linux_deps() {
  # Best-effort; skip when apt is unavailable.
  if ! need_cmd apt-get; then
    return 0
  fi
  local pkgs=()
  for p in libgtk-3-0 libglu1-mesa xvfb libnss3 libgbm1 libasound2t64; do
    if ! dpkg -s "$p" >/dev/null 2>&1; then
      pkgs+=("$p")
    fi
  done
  if [ "${#pkgs[@]}" -gt 0 ]; then
    sudo apt-get update -qq
    sudo DEBIAN_FRONTEND=noninteractive apt-get install -y -qq "${pkgs[@]}"
  fi
}

ensure_editor() {
  if [ -x "$EDITOR_BIN" ]; then
    echo "editor_installed=${UNITY_VERSION}"
    return 0
  fi
  unity install "${UNITY_VERSION}" --non-interactive --yes --accept-eula
  [ -x "$EDITOR_BIN" ]
  echo "editor_installed=${UNITY_VERSION}"
}

extract_serial() {
  python3 - <<'PY'
import base64, os, re, sys
lic = os.environ.get("UNITY_LICENSE", "")
if not lic.strip():
    sys.stderr.write("ERROR: UNITY_LICENSE is empty\n")
    sys.exit(1)
m = re.search(r'DeveloperData Value="([^"]+)"', lic)
if not m:
    sys.stderr.write("ERROR: DeveloperData not found in UNITY_LICENSE\n")
    sys.exit(1)
serial = base64.b64decode(m.group(1))[4:].decode("utf-8", errors="ignore").strip()
if not serial:
    sys.stderr.write("ERROR: extracted serial empty\n")
    sys.exit(1)
sys.stdout.write(serial)
PY
}

ensure_license() {
  if [ -z "${UNITY_EMAIL:-}" ] || [ -z "${UNITY_PASSWORD:-}" ] || [ -z "${UNITY_LICENSE:-}" ]; then
    echo "ERROR: UNITY_EMAIL, UNITY_PASSWORD, and UNITY_LICENSE must be set" >&2
    exit 1
  fi

  mkdir -p "$LIC_DIR"
  # Online activation binds a fresh ULF to this machine. Do not force-write a
  # foreign UNITY_LICENSE over an already-valid local ULF.
  if unity license status --format json 2>/dev/null | python3 -c 'import sys,json; d=json.load(sys.stdin); sys.exit(0 if (d.get("data") or {}).get("active") else 1)'; then
    echo "license_active=yes"
    return 0
  fi

  export UNITY_SERIAL
  UNITY_SERIAL="$(extract_serial)"
  mkdir -p /tmp/BlankProject/Assets
  local log=/tmp/unity-cloud-activate.log
  set +e
  "$EDITOR_BIN" -batchmode -nographics -quit \
    -logFile "$log" \
    -serial "$UNITY_SERIAL" \
    -username "$UNITY_EMAIL" \
    -password "$UNITY_PASSWORD" \
    -projectPath /tmp/BlankProject
  local exit_code=$?
  set -e
  unset UNITY_SERIAL

  if unity license status --format json 2>/dev/null | python3 -c 'import sys,json; d=json.load(sys.stdin); sys.exit(0 if (d.get("data") or {}).get("active") else 1)'; then
    echo "license_active=yes activate_exit=${exit_code}"
    return 0
  fi

  echo "ERROR: Unity license activation failed (exit=${exit_code})" >&2
  # Print sanitized activation clues only
  if [ -f "$log" ]; then
    grep -E 'Licens|Error|error|No valid|activated|Activated|Machine bindings' "$log" \
      | sed -E 's/(password|Password|serial|Serial|username)[=: ].*/\1=***/Ig' \
      | sed -E 's/[A-Z0-9]{2}-[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}/**SERIAL**/g' \
      | tail -40 >&2 || true
  fi
  exit 1
}

ensure_pipeline() {
  if ! grep -q '"com.unity.pipeline"' Packages/manifest.json; then
    echo "ERROR: com.unity.pipeline missing from Packages/manifest.json" >&2
    exit 1
  fi
  echo "pipeline_manifest=yes"
}

ensure_mcp() {
  mkdir -p .cursor
  if [ ! -f .cursor/mcp.json ]; then
    unity mcp configure cursor --local --non-interactive >/dev/null
  fi
  echo "mcp_config=.cursor/mcp.json"
}

verify_basics() {
  unity --version >/dev/null
  unity editors --format json | python3 -c '
import sys, json
wanted = "'"${UNITY_VERSION}"'"
items = (json.load(sys.stdin).get("data") or {}).get("items") or []
ok = any(i.get("version") == wanted and i.get("location") for i in items)
print("editor_listed=" + ("yes" if ok else "no"))
sys.exit(0 if ok else 1)
'
  unity license status --format json | python3 -c '
import sys, json
d = json.load(sys.stdin)
active = bool((d.get("data") or {}).get("active"))
print("license_active=" + ("yes" if active else "no"))
sys.exit(0 if active else 1)
'
}

ensure_cli
ensure_linux_deps
ensure_editor
ensure_license
ensure_pipeline
ensure_mcp
verify_basics
echo "cloud-agent-install: ok"
