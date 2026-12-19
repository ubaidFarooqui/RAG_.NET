# Stage 1: Build
# Change 8.0 to 9.0 or 10.0 if your .csproj targets a newer .NET version
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj and restore as distinct layers
COPY ["BlazorAI/BlazorAI.csproj", "BlazorAI/"]
RUN dotnet restore "BlazorAI/BlazorAI.csproj"

# Copy everything else and publish
COPY . .
WORKDIR "/src/BlazorAI"
RUN dotnet publish "BlazorAI.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Render routes traffic to the port your container listens on (8080 by default on .NET 8+)
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "BlazorAI.dll"]