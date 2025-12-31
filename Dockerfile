# Multi-stage build for .NET services
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["SampleMicroservices.sln", "./"]
COPY ["src/gateway/ApiGateway/ApiGateway.csproj", "src/gateway/ApiGateway/"]
COPY ["src/services/UserService/UserService.csproj", "src/services/UserService/"]
COPY ["src/services/ProductService/ProductService.csproj", "src/services/ProductService/"]
COPY ["src/services/OrderService/OrderService.csproj", "src/services/OrderService/"]
COPY ["src/shared/Shared.Common/Shared.Common.csproj", "src/shared/Shared.Common/"]
RUN dotnet restore "SampleMicroservices.sln"
COPY . .
WORKDIR "/src/src/gateway/ApiGateway"
RUN dotnet build "ApiGateway.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "ApiGateway.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ApiGateway.dll"]

