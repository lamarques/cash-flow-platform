# Um só arquivo para os dois serviços: docker build --build-arg SERVICO=Lancamentos.Api .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG SERVICO
WORKDIR /fonte
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src ./src
RUN dotnet publish src/$SERVICO/$SERVICO.csproj -c Release -o /app

# Usado só por "docker compose --profile teste run --rm testes".
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS testes
WORKDIR /fonte
COPY . .
RUN dotnet build
ENTRYPOINT ["dotnet", "test", "--no-build"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0
ARG SERVICO
ENV SERVICO=$SERVICO
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["sh", "-c", "exec dotnet $SERVICO.dll \"$@\"", "--"]
