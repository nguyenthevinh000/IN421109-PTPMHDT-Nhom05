# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

COPY Directory.Build.props .
COPY src/CourseReg.Domain/CourseReg.Domain.csproj src/CourseReg.Domain/
COPY src/CourseReg.Application/CourseReg.Application.csproj src/CourseReg.Application/
COPY src/CourseReg.Infrastructure/CourseReg.Infrastructure.csproj src/CourseReg.Infrastructure/
COPY src/CourseReg.API/CourseReg.API.csproj src/CourseReg.API/
RUN dotnet restore src/CourseReg.API/CourseReg.API.csproj

COPY src/ src/
RUN dotnet publish src/CourseReg.API/CourseReg.API.csproj -c Release -o /app/publish --no-restore

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "CourseReg.API.dll"]
