using Microsoft.AspNetCore.Builder;
using PawAI.Server;

// Máy chủ PawAI: cấu hình ở appsettings.json / biến môi trường (PawAI__DbPath, PawAI__BehindProxy, ...).
WebApplication app = ServerApp.Build(args);
app.Run();
