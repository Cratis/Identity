#!/usr/bin/env bash
# Copyright (c) Cratis. All rights reserved.
# Licensed under the MIT license. See LICENSE file in the project root for full license information.

# Starts the Cratis Identity image as access control only (products configured, no issuer) and checks what it must hold to before anything is deployed with it:
# it refuses to start without configuration and says what is missing, it answers its health route once configured, and a
# caller that only sends an identity header is not taken for that person. No Chronicle is needed for any of it.
#
#   scripts/smoke-access-control-image.sh <image>

set -euo pipefail

image="${1:?usage: smoke-access-control-image.sh <image>}"
name="identity-access-control-smoke-$$"
product="6b1c1a43-4a0e-4c8a-9d55-3a1d2b8e7f10"

cleanup() { docker rm -f "$name" >/dev/null 2>&1 || true; }
trap cleanup EXIT

fail() { echo "FAIL  $1" >&2; exit 1; }

set +e
output="$(docker run --rm -e ASPNETCORE_ENVIRONMENT=Production -e "Identity__AccessControl__Products__shop__Product=$product" -e Identity__AccessControl__Products__shop__EventStore=Shop "$image" 2>&1)"
status=$?
set -e
[ "$status" -ne 0 ] || fail "the image started without configuration"
echo "$output" | grep -q "Cratis:Chronicle:ConnectionString is required" || fail "the image did not say what is missing"
echo "ok    refuses to start without configuration"

docker run -d --name "$name" -p 127.0.0.1::8080 \
    -e ASPNETCORE_ENVIRONMENT=Production \
    -e Cratis__Chronicle__ConnectionString="chronicle://127.0.0.1:35999" \
    -e "Identity__AccessControl__Products__shop__Product=$product" \
    -e Identity__AccessControl__Products__shop__EventStore=Shop \
    -e Cratis__Arc__TrustForwardedIdentityHeaders=true \
    -e Cratis__Arc__ForwardedIdentity__Enabled=true \
    -e Cratis__Arc__ForwardedIdentity__Audience=identity \
    -e Cratis__Arc__ForwardedIdentity__Keys__0__KeyId=smoke \
    -e Cratis__Arc__ForwardedIdentity__Keys__0__SecretBase64="$(head -c 32 /dev/urandom | base64)" \
    "$image" >/dev/null
port="$(docker port "$name" 8080/tcp | head -1 | sed 's/.*://')"

for _ in $(seq 1 60); do
    if [ "$(curl -s -o /dev/null -w '%{http_code}' "http://127.0.0.1:$port/healthz" || true)" = "200" ]; then
        healthy=1
        break
    fi
    sleep 1
done
[ "${healthy:-0}" = "1" ] || { docker logs "$name" | tail -40 >&2; fail "the health route did not answer"; }
echo "ok    answers its health route"

answer="$(curl -s -H 'x-ms-client-principal-id: 1' -H 'x-ms-client-principal-name: somebody' "http://127.0.0.1:$port/.cratis/access/$product/me")"
echo "$answer" | grep -q '"isAuthenticated":false' || fail "an unsigned identity header was taken for a person: $answer"
echo "ok    does not take an unsigned identity header for a person"

code="$(curl -s -o /dev/null -w '%{http_code}' -X POST -H 'content-type: application/json' -d '{}' "http://127.0.0.1:$port/api/access-control/authoring/members/assign-role-to-member")"
[ "$code" = "403" ] || [ "$code" = "401" ] || fail "an authoring command from nobody answered $code"
echo "ok    refuses an authoring command from nobody"
