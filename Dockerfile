# Trin 1 (Build): Bruger .NET 9 SDK til at bygge koden
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Kopiér projektfil og hent NuGet-pakker først (udnytter Docker cache)
COPY ["Activity.Api/Activity.Api.csproj", "Activity.Api/"]
RUN dotnet restore "Activity.Api/Activity.Api.csproj"

# Kopiér resten af koden og byg en færdig Release-udgave (.dll)
COPY . .
RUN dotnet publish "Activity.Api/Activity.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Trin 2 (Runtime): Letvægts image der kun kører den færdige .dll-fil
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Activity.Api.dll"]