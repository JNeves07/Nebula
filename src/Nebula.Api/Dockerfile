FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["Nebula.Api/Nebula.Api.csproj", "Nebula.Api/"]
COPY ["Nebula.Application/Nebula.Application.csproj", "Nebula.Application/"]
COPY ["Nebula.Domain/Nebula.Domain.csproj", "Nebula.Domain/"]
COPY ["Nebula.Infrastructure/Nebula.Infrastructure.csproj", "Nebula.Infrastructure/"]
RUN dotnet restore "Nebula.Api/Nebula.Api.csproj"
COPY . .
WORKDIR "/src/Nebula.Api"
RUN dotnet build "Nebula.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "Nebula.Api.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Nebula.Api.dll"]
