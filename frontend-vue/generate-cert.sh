#!/bin/sh
set -e

CERT_DIR=/etc/nginx/ssl
CERT_FILE="$CERT_DIR/cert.pem"
KEY_FILE="$CERT_DIR/key.pem"

mkdir -p "$CERT_DIR"

if [ ! -f "$KEY_FILE" ] || [ ! -f "$CERT_FILE" ] || \
   ! openssl x509 -in "$CERT_FILE" -noout -checkend 0 >/dev/null 2>&1 || \
   ! openssl x509 -in "$CERT_FILE" -noout -ext subjectAltName 2>/dev/null | grep -q 'DNS:localhost'; then
    openssl req -x509 -newkey rsa:2048 -keyout "$KEY_FILE" -out "$CERT_FILE" -days 365 -nodes -subj "/CN=localhost" -addext "subjectAltName=DNS:localhost"
    chmod 644 "$CERT_FILE"
    chmod 600 "$KEY_FILE"
fi

exec nginx -g 'daemon off;'
