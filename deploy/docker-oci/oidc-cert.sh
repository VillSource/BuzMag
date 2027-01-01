mkdir -p ./certs
openssl req -x509 -newkey rsa:2048 -nodes \
  -keyout ./certs/oidc.key -out ./certs/oidc.crt \
  -days 365 -subj "/CN=buzmag-oidc"
openssl pkcs12 -export \
  -out ./certs/oidc-signing.pfx \
  -inkey ./certs/oidc.key -in ./certs/oidc.crt \
  -passout pass:YOUR_CERT_PASSWORD