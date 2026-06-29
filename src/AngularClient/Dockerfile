FROM node:20-alpine AS build
WORKDIR /app
COPY src/AngularClient/package*.json ./
RUN npm install --no-audit --no-fund
COPY src/AngularClient/ ./
RUN npm run build

FROM nginx:1.27-alpine
COPY src/AngularClient/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/field-service-client/browser /usr/share/nginx/html
EXPOSE 80
