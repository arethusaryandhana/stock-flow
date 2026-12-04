FROM node:22-alpine AS build
WORKDIR /app
COPY package.json pnpm-lock.yaml ./
RUN corepack enable && pnpm install --frozen-lockfile
COPY . .
# API base URL as seen by the browser. Production serves the API on the same origin (/api).
ARG VITE_API_URL=http://localhost:42380/api
ENV VITE_API_URL=$VITE_API_URL
# Public demo build only: shows the demo accounts on the login page and a demo banner.
# Pass it explicitly here so a VITE_DEMO_MODE in a local .env never reaches other builds.
ARG VITE_DEMO_MODE=false
ENV VITE_DEMO_MODE=$VITE_DEMO_MODE
RUN pnpm build
FROM nginx:1.27-alpine
COPY --from=build /app/dist /usr/share/nginx/html
COPY nginx.conf /etc/nginx/conf.d/default.conf
