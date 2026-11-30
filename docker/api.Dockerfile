FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish StockFlow.WebAPI/StockFlow.WebAPI.csproj -c Release -o /app
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
# Report storage is owned by the non-root app user so a fresh named volume inherits it.
RUN mkdir -p /app/reports && chown "$APP_UID" /app/reports
USER $APP_UID
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet","StockFlow.WebAPI.dll"]
