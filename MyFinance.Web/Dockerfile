# Estágio 1: Build
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["MyFinance.Web/MyFinance.Web.csproj", "MyFinance.Web/"]
RUN dotnet restore "MyFinance.Web/MyFinance.Web.csproj"
COPY . .
WORKDIR "/src/MyFinance.Web"
RUN dotnet publish "MyFinance.Web.csproj" -c Release -o /app/publish

# Estágio 2: Servidor Web Nginx
FROM nginx:alpine AS final
WORKDIR /usr/share/nginx/html

# Limpa a página padrão do Nginx
RUN rm -rf ./*

# Copia os arquivos do Blazor
COPY --from=build /app/publish/wwwroot .

# Configuração do Nginx (roteamento SPA + headers de cache que fazem o PWA
# enxergar a versão nova a cada deploy sem limpeza manual de cache).
# O arquivo vive versionado em MyFinance.Web/nginx.conf.
COPY ["MyFinance.Web/nginx.conf", "/etc/nginx/conf.d/default.conf"]

EXPOSE 80