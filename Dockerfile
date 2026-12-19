# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj and restore as distinct layers
COPY ["BlazorAI/BlazorAI.csproj", "BlazorAI/"]
RUN dotnet restore "BlazorAI/BlazorAI.csproj"

# Copy everything else and publish
COPY . .
WORKDIR "/src/BlazorAI"
RUN dotnet publish "BlazorAI.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .
COPY --from=build /src/BlazorAI/markdown-files ./markdown-files
ENTRYPOINT ["dotnet", "BlazorAI.dll"]