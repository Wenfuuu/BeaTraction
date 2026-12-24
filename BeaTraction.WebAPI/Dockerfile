FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY BeaTraction.WebAPI/BeaTraction.WebAPI.csproj BeaTraction.WebAPI/
COPY BeaTraction.Application/BeaTraction.Application.csproj BeaTraction.Application/
COPY BeaTraction.Domain/BeaTraction.Domain.csproj BeaTraction.Domain/
COPY BeaTraction.Infrastructure/BeaTraction.Infrastructure.csproj BeaTraction.Infrastructure/

RUN dotnet restore BeaTraction.WebAPI/BeaTraction.WebAPI.csproj

COPY . .

RUN dotnet publish BeaTraction.WebAPI/BeaTraction.WebAPI.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=5271
EXPOSE 5271

ENTRYPOINT ["dotnet", "BeaTraction.WebAPI.dll"]
