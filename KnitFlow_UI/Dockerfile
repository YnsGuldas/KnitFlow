# 1. Aşama: Derleme
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY KnitFlow_UI/KnitFlow_UI.csproj KnitFlow_UI/
RUN dotnet restore KnitFlow_UI/KnitFlow_UI.csproj

COPY KnitFlow_UI/ KnitFlow_UI/
RUN dotnet publish KnitFlow_UI/KnitFlow_UI.csproj -c Release -o /app/publish --no-restore

# 2. Aşama: Çalıştırma (hafif imaj)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "KnitFlow_UI.dll"]