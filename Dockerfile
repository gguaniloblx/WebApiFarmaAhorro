FROM mcr.microsoft.com/dotnet/sdk:7.0 AS build
WORKDIR /src

COPY ["src/WebApiFarmaAhorro.Api/WebApiFarmaAhorro.Api.csproj", "src/WebApiFarmaAhorro.Api/"]
RUN dotnet restore "src/WebApiFarmaAhorro.Api/WebApiFarmaAhorro.Api.csproj"

COPY . .
WORKDIR /src/src/WebApiFarmaAhorro.Api
RUN dotnet publish "WebApiFarmaAhorro.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:7.0 AS runtime
WORKDIR /app

RUN mkdir -p /app/data

ENV ASPNETCORE_URLS=http://+:8080
ENV ConnectionStrings__DefaultConnection="Data Source=/app/data/appointments.db"
ENV Database__DataDirectory=/app/data

EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "WebApiFarmaAhorro.Api.dll"]
