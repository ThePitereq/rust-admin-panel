FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY RustAdminPanel.sln ./
COPY RustAdminPanel.Domain/RustAdminPanel.Domain.csproj RustAdminPanel.Domain/
COPY RustAdminPanel.Application/RustAdminPanel.Application.csproj RustAdminPanel.Application/
COPY RustAdminPanel.Infrastructure/RustAdminPanel.Infrastructure.csproj RustAdminPanel.Infrastructure/
COPY RustAdminPanel.Api/RustAdminPanel.Api.csproj RustAdminPanel.Api/
RUN dotnet restore RustAdminPanel.Api/RustAdminPanel.Api.csproj

COPY RustAdminPanel.Domain/ RustAdminPanel.Domain/
COPY RustAdminPanel.Application/ RustAdminPanel.Application/
COPY RustAdminPanel.Infrastructure/ RustAdminPanel.Infrastructure/
COPY RustAdminPanel.Api/ RustAdminPanel.Api/
RUN dotnet publish RustAdminPanel.Api/RustAdminPanel.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .
RUN mkdir -p /app/data && chown app:app /app/data
USER app
EXPOSE 8080
ENV ASPNETCORE_ENVIRONMENT=Production
ENTRYPOINT ["dotnet", "RustAdminPanel.Api.dll"]