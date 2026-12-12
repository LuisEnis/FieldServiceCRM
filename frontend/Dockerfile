# ---- Stage 1: build the Angular app ----
FROM node:24-alpine AS build
WORKDIR /app

# Install the libraries first. Docker remembers this step until package.json changes.
COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npm run build

# ---- Stage 2: serve it with Caddy ----
FROM caddy:2-alpine
COPY Caddyfile /etc/caddy/Caddyfile
COPY --from=build /app/dist/field-service-web/browser /srv