FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["OmniReserve.Api/OmniReserve.Api.csproj", "OmniReserve.Api/"]
RUN dotnet restore "OmniReserve.Api/OmniReserve.Api.csproj"
COPY . .
WORKDIR "/src/OmniReserve.Api"
RUN dotnet build "OmniReserve.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "OmniReserve.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "OmniReserve.Api.dll"]