# ---- Stage 1: build (the big image with the .NET SDK) ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the project files first and restore packages. Docker remembers this step,
# so later builds skip it unless a project file changed.
COPY FieldService.Domain/FieldService.Domain.csproj FieldService.Domain/
COPY FieldService.Application/FieldService.Application.csproj FieldService.Application/
COPY FieldService.Infrastructure/FieldService.Infrastructure.csproj FieldService.Infrastructure/
COPY FieldService.Api/FieldService.Api.csproj FieldService.Api/
RUN dotnet restore FieldService.Api/FieldService.Api.csproj

# Now copy everything else and publish the finished app.
COPY . .
RUN dotnet publish FieldService.Api/FieldService.Api.csproj -c Release -o /app/publish --no-restore

# ---- Stage 2: run (the small image with only the .NET runtime) ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

# Don't run as the all-powerful root user.
USER $APP_UID

ENTRYPOINT ["dotnet", "FieldService.Api.dll"]