FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY src/CustomerApi/CustomerApi.csproj src/CustomerApi/
RUN dotnet restore src/CustomerApi/CustomerApi.csproj
COPY src/CustomerApi/ src/CustomerApi/
RUN dotnet publish src/CustomerApi/CustomerApi.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "CustomerApi.dll"]
