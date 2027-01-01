# Máy chủ PawAI. Dựng từ GỐC repo (cần cả code luật game trong Assets/PawAI/Scripts):
#     docker build -f Server/Dockerfile -t pawai-server .
# Thường không gọi tay: docker-compose.yml trong thư mục này tự dựng.
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Assets/PawAI/Scripts/Core ./Assets/PawAI/Scripts/Core
COPY Assets/PawAI/Scripts/Pet ./Assets/PawAI/Scripts/Pet
COPY Assets/PawAI/Scripts/Battle ./Assets/PawAI/Scripts/Battle
COPY Assets/PawAI/Scripts/Garden ./Assets/PawAI/Scripts/Garden
COPY Assets/PawAI/Scripts/Economy ./Assets/PawAI/Scripts/Economy
COPY Assets/PawAI/Scripts/Online ./Assets/PawAI/Scripts/Online
COPY Server/PawAI.Server ./Server/PawAI.Server
RUN dotnet publish Server/PawAI.Server -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
# dữ liệu (SQLite) nằm trong volume /data: cập nhật / dựng lại máy chủ không mất tài khoản
ENV PawAI__DbPath=/data/pawai.db \
    ASPNETCORE_URLS=http://0.0.0.0:5080
VOLUME /data
EXPOSE 5080
ENTRYPOINT ["dotnet", "PawAI.Server.dll"]
