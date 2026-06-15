FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["src/PosTransactions.Api/PosTransactions.Api.csproj", "src/PosTransactions.Api/"]
COPY ["src/PosTransactions.Application/PosTransactions.Application.csproj", "src/PosTransactions.Application/"]
COPY ["src/PosTransactions.Domain/PosTransactions.Domain.csproj", "src/PosTransactions.Domain/"]
COPY ["src/PosTransactions.Infrastructure/PosTransactions.Infrastructure.csproj", "src/PosTransactions.Infrastructure/"]
RUN dotnet restore "src/PosTransactions.Api/PosTransactions.Api.csproj"
COPY . .
WORKDIR "/src/src/PosTransactions.Api"
RUN dotnet publish "PosTransactions.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "PosTransactions.Api.dll"]
