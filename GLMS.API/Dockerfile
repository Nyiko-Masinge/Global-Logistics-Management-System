FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy csproj and restore
COPY ["GLMS.API/GLMS.API.csproj", "GLMS.API/"]
RUN dotnet restore "GLMS.API/GLMS.API.csproj"

# Copy remaining source code and build
COPY . .
WORKDIR "/src/GLMS.API"
RUN dotnet build "GLMS.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "GLMS.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
# Ensure Kestrel listens on the expected port inside container
ENV ASPNETCORE_URLS="http://+:8080"
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "GLMS.API.dll"]
