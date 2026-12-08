FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
# Copy central package management + project files first for a cache-friendly restore.
COPY ["Directory.Packages.props", "./"]
COPY ["TeamSplit.Api/TeamSplit.Api.csproj", "TeamSplit.Api/"]
COPY ["TeamSplit/TeamSplit.csproj", "TeamSplit/"]
COPY ["TeamSplit.ServiceDefaults/TeamSplit.ServiceDefaults.csproj", "TeamSplit.ServiceDefaults/"]
RUN dotnet restore "./TeamSplit.Api/TeamSplit.Api.csproj"
COPY . .
WORKDIR "/src/TeamSplit.Api"
RUN dotnet build "./TeamSplit.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./TeamSplit.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "TeamSplit.Api.dll"]