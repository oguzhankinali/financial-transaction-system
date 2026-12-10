FROM node:26-alpine AS build
WORKDIR /source
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
# Vite writes the API address into the bundle at build time.
ARG VITE_API_URL
RUN npm run build

FROM nginx:1.29-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /source/dist/ /usr/share/nginx/html/
EXPOSE 80
