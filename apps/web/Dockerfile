FROM node:22-alpine AS web-build
WORKDIR /src
COPY apps/web/package.json apps/web/package-lock.json ./
RUN npm ci
COPY apps/web/ ./
RUN npm run build

FROM node:22-alpine AS admin-build
WORKDIR /src
COPY apps/admin/package.json apps/admin/package-lock.json ./
RUN npm ci
COPY apps/admin/ ./
# Serve under /admin/ on the public Fly host until Cloudflare Pages credentials are available.
RUN npm pkg set scripts.build="vue-tsc -b && vite build --base=/admin/" \
  && npm run build

FROM nginx:1.27-alpine
COPY apps/web/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=web-build /src/dist /usr/share/nginx/html
COPY --from=admin-build /src/dist /usr/share/nginx/html/admin
EXPOSE 8080
