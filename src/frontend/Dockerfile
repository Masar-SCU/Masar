# Build Stage
FROM node:24-slim AS build
WORKDIR /app


COPY package*.json ./
RUN npm ci --fetch-retries=5 --fetch-retry-mintimeout=20000 --fetch-retry-maxtimeout=120000


COPY . .
ARG VITE_API_URL=http://localhost:5080
ARG VITE_USE_MOCK_DATA=false
ARG VITE_ENABLE_DESIGN_SYSTEM=false
ENV VITE_API_URL=${VITE_API_URL}
ENV VITE_USE_MOCK_DATA=${VITE_USE_MOCK_DATA}
ENV VITE_ENABLE_DESIGN_SYSTEM=${VITE_ENABLE_DESIGN_SYSTEM}
RUN npm run build

# Production Stage
FROM nginx:1-alpine AS final
WORKDIR /usr/share/nginx/html

# Remove default nginx static assets
RUN rm -rf ./*

# Copy built app
COPY --from=build /app/dist .

# Copy custom nginx configuration
COPY nginx.conf /etc/nginx/conf.d/default.conf

EXPOSE 5173

CMD ["nginx", "-g", "daemon off;"]
