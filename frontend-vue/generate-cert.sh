#!/bin/sh
set -e

CERT_DIR=/etc/nginx/ssl
CERT_FILE="$CERT_DIR/cert.pem"
KEY_FILE="$CERT_DIR/key.pem"

mkdir -p "$CERT_DIR"

if [ ! -f "$KEY_FILE" ] || [ ! -f "$CERT_FILE" ]; then
    openssl req -x509 -newkey rsa:2048 -keyout "$KEY_FILE" -out "$CERT_FILE" -days 365 -nodes -subj "/CN=localhost"
    chmod 644 "$CERT_FILE"
    chmod 600 "$KEY_FILE"
fi

exec nginx -g 'daemon off;'
