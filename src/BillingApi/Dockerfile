FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY src/BillingApi/BillingApi.csproj src/BillingApi/
RUN dotnet restore src/BillingApi/BillingApi.csproj
COPY src/BillingApi/ src/BillingApi/
RUN dotnet publish src/BillingApi/BillingApi.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "BillingApi.dll"]
