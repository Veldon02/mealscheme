# Frontend image for the local system only (OPS-2): production uses static hosting. Build context: frontend/.
FROM node:26 AS build
WORKDIR /source

# Install first, so code changes don't invalidate the package layer.
COPY package.json package-lock.json ./
RUN --mount=type=cache,target=/root/.npm npm ci

COPY . .
# One value for both the bundle and the Content-Security-Policy, so they can't differ (SEC-7).
ARG VITE_API_ORIGIN
RUN npm run build && sed -i "s|__VITE_API_ORIGIN__|$VITE_API_ORIGIN|" nginx/default.conf

FROM nginxinc/nginx-unprivileged:1.31-alpine
COPY --from=build /source/nginx/default.conf /etc/nginx/conf.d/default.conf
COPY --from=build /source/dist /usr/share/nginx/html
EXPOSE 8080
