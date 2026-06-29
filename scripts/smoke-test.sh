#!/usr/bin/env bash
set -euo pipefail

base_url="${CUSTOMER_API_BASE_URL:-http://localhost:8080}"

printf 'Checking health endpoint...\n'
curl --fail --silent --show-error "$base_url/health" | grep -q 'Healthy'

printf 'Checking active account...\n'
active_response="$(curl --fail --silent --show-error "$base_url/api/v1/customers/CUST-1001/account-status")"
printf '%s' "$active_response" | grep -q '"accountStatus":"Active"'
printf '%s' "$active_response" | grep -q '"canCreateServiceRequest":true'

printf 'Checking blocked account...\n'
suspended_response="$(curl --fail --silent --show-error "$base_url/api/v1/customers/CUST-1002/account-status")"
printf '%s' "$suspended_response" | grep -q '"canCreateServiceRequest":false'

printf 'Creating service request for active account...\n'
create_response="$(curl --fail --silent --show-error \
  -X POST "$base_url/api/v1/service-requests" \
  -H 'Content-Type: application/json' \
  -d '{"customerId":"CUST-1001","serviceType":"HVAC repair","description":"No cooling from upstairs unit"}')"
printf '%s' "$create_response" | grep -q '"status":"Created"'

printf 'Checking safe fallback on missing customer...\n'
status_code="$(curl --silent --output /dev/null --write-out '%{http_code}' "$base_url/api/v1/customers/CUST-404/account-status")"
test "$status_code" = "404"

printf 'Smoke test passed.\n'
