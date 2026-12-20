FROM node:24-alpine AS builder

WORKDIR /app

COPY package*.json ./
RUN npm ci --ignore-scripts

COPY . .
RUN npm run build

FROM nginx/nginx-unprivileged:alpine AS production

USER root
RUN apk add --no-cache openssl
RUN mkdir -p /etc/nginx/ssl && chown -R nginx:nginx /etc/nginx/ssl

COPY --from=builder /app/dist /usr/share/nginx/html
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY generate-cert.sh /usr/local/bin/generate-cert.sh
RUN chmod +x /usr/local/bin/generate-cert.sh

USER nginx
EXPOSE 8080 8443

ENTRYPOINT ["/usr/local/bin/generate-cert.sh"]
