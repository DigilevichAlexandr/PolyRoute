FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY PolyRoute.sln ./
COPY src/PolyRoute.Domain/PolyRoute.Domain.csproj src/PolyRoute.Domain/
COPY src/PolyRoute.Application/PolyRoute.Application.csproj src/PolyRoute.Application/
COPY src/PolyRoute.Infrastructure/PolyRoute.Infrastructure.csproj src/PolyRoute.Infrastructure/
COPY src/PolyRoute.Api/PolyRoute.Api.csproj src/PolyRoute.Api/
RUN dotnet restore src/PolyRoute.Api/PolyRoute.Api.csproj
COPY src/ ./src/
RUN dotnet publish src/PolyRoute.Api/PolyRoute.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "PolyRoute.Api.dll"]
