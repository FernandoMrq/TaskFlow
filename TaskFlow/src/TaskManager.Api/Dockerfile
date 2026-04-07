FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY TaskFlow.sln ./
COPY src/TaskManager.Domain/ src/TaskManager.Domain/
COPY src/TaskManager.Application/ src/TaskManager.Application/
COPY src/TaskManager.Infrastructure/ src/TaskManager.Infrastructure/
COPY src/TaskManager.Api/ src/TaskManager.Api/
RUN dotnet restore src/TaskManager.Api/TaskManager.Api.csproj
RUN dotnet publish src/TaskManager.Api/TaskManager.Api.csproj -c Release -o /app -p:UseAppHost=false --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "TaskManager.Api.dll"]
