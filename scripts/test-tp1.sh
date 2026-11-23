#!/usr/bin/env bash
#
# Smoke tests for TP1 (routing, actions, ViewModel and views).
#
# Runs the app on a dedicated port, checks HTTP status codes and a few
# response fragments, then shuts the app down.
#
# Usage: ./scripts/test-tp1.sh
#        PORT=5123 ./scripts/test-tp1.sh
#
set -uo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
PROJECT_FILE="$PROJECT_DIR/ASPCoreFirstApp.csproj"
APP_DLL="$PROJECT_DIR/bin/Debug/net10.0/ASPCoreFirstApp.dll"
PORT="${PORT:-5099}"
BASE_URL="http://127.0.0.1:$PORT"
LOG_FILE="$PROJECT_DIR/obj/test-tp1.log"

PASS=0
FAIL=0
APP_PID=""

cleanup() {
    if [[ -n "$APP_PID" ]] && kill -0 "$APP_PID" 2>/dev/null; then
        kill "$APP_PID" 2>/dev/null || true
        wait "$APP_PID" 2>/dev/null || true
    fi
}
trap cleanup EXIT

command -v curl >/dev/null 2>&1 || {
    echo "ERROR: curl is required to run the tests."
    exit 1
}

command -v dotnet >/dev/null 2>&1 || {
    echo "ERROR: dotnet is required to run the tests."
    exit 1
}

echo "== Build =="
if ! dotnet build "$PROJECT_FILE" --nologo -v quiet; then
    echo "ERROR: build failed."
    exit 1
fi

[[ -f "$APP_DLL" ]] || {
    echo "ERROR: $APP_DLL not found after build."
    exit 1
}

echo
echo "== Start app on $BASE_URL =="
(
    cd "$PROJECT_DIR" || exit 1
    ASPNETCORE_ENVIRONMENT=Development \
    ASPNETCORE_URLS="$BASE_URL" \
    exec dotnet "$APP_DLL"
) >"$LOG_FILE" 2>&1 &
APP_PID=$!

STARTED=0
for _ in $(seq 1 60); do
    if curl -sS -o /dev/null "$BASE_URL/" 2>/dev/null; then
        STARTED=1
        break
    fi
    if ! kill -0 "$APP_PID" 2>/dev/null; then
        break
    fi
    sleep 0.5
done

if [[ "$STARTED" -ne 1 ]]; then
    echo "ERROR: the application did not start."
    echo "--- $LOG_FILE ---"
    tail -n 40 "$LOG_FILE" 2>/dev/null || true
    exit 1
fi

echo "App started (pid $APP_PID)."
echo
echo "== Tests =="

# check <label> <url> <expected status> [expected text]
check() {
    local label="$1"
    local url="$2"
    local expected_status="$3"
    local expected_text="${4:-}"
    local body_file status ok=1

    body_file="$(mktemp)"
    status="$(curl -sS -o "$body_file" -w '%{http_code}' "$url" 2>/dev/null || echo "000")"

    [[ "$status" == "$expected_status" ]] || ok=0
    if [[ -n "$expected_text" ]] && ! grep -qF -- "$expected_text" "$body_file"; then
        ok=0
    fi

    if [[ "$ok" -eq 1 ]]; then
        printf 'PASS  %-55s [%s]\n' "$label" "$status"
        PASS=$((PASS + 1))
    else
        printf 'FAIL  %-55s [got %s, expected %s]\n' "$label" "$status" "$expected_status"
        if [[ -n "$expected_text" ]]; then
            printf '      missing text: %s\n' "$expected_text"
        fi
        FAIL=$((FAIL + 1))
    fi

    rm -f "$body_file"
}

# Home (conventional route still works)
check "GET /" "$BASE_URL/" 200 "Welcome"

# Movie list: /Movie and /Movie/Index via attribute routing
check "GET /Movie" "$BASE_URL/Movie" 200 "Liste des films"
check "GET /Movie/Index" "$BASE_URL/Movie/Index" 200 "Liste des films"
check "GET /Movie contains Inception" "$BASE_URL/Movie" 200 "Inception"

# Details
check "GET /Movie/Details/1" "$BASE_URL/Movie/Details/1" 200 "The Lion of the Desert"
check "GET /Movie/Details/999 (unknown movie)" "$BASE_URL/Movie/Details/999" 404

# Edit: parameter from the URL
check "GET /Movie/Edit/1" "$BASE_URL/Movie/Edit/1" 200 "Test Id 1"

# ByRelease: full URL, optional month, constraints
check "GET /Movie/released/2020/03" "$BASE_URL/Movie/released/2020/03" 200 "month 03"
check "GET /Movie/released/2020 (month defaults to 1)" "$BASE_URL/Movie/released/2020" 200 "month 01"
check "GET /Movie/released/2020/13 (range constraint)" "$BASE_URL/Movie/released/2020/13" 404
check "GET /Movie/released/20/03 (length constraint)" "$BASE_URL/Movie/released/20/03" 404
check "GET /Movie/released/abcd/03 (int constraint)" "$BASE_URL/Movie/released/abcd/03" 404

# ViewModel: one page, a movie + its customers
check "GET /Movie/MovieCustomers/1 (customer list)" "$BASE_URL/Movie/MovieCustomers/1" 200 "Amal Ben Salah"
check "GET /Movie/MovieCustomers/1 (movie name)" "$BASE_URL/Movie/MovieCustomers/1" 200 "The Lion of the Desert"
check "GET /Movie/MovieCustomers/999 (unknown movie)" "$BASE_URL/Movie/MovieCustomers/999" 404

# CustomerDetails: static lookup by Id
check "GET /Customer/Details/2" "$BASE_URL/Customer/Details/2" 200 "Youssef Trabelsi"
check "GET /Customer/Details/99 (unknown customer)" "$BASE_URL/Customer/Details/99" 200 "Client introuvable"

# Static assets used by the views
check "GET /images/inception.svg" "$BASE_URL/images/inception.svg" 200 "INCEPTION"
check "GET /css/site.css" "$BASE_URL/css/site.css" 200 ".movie-table"

echo
echo "== Summary =="
echo "Passed: $PASS"
echo "Failed: $FAIL"
echo "Log:    $LOG_FILE"

if [[ "$FAIL" -ne 0 ]]; then
    exit 1
fi

echo "All TP1 tests passed."
