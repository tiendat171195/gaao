using Microsoft.AspNetCore.Builder;
using PawAI.Server;

// Máy chủ PawAI: cấu hình ở appsettings.json / biến môi trường (PawAI__DbPath, PawAI__BehindProxy, ...).
// "notice ..." = gửi / xem / gỡ thư trong hòm thư của người chơi rồi thoát (README mục 7), không mở máy chủ thứ hai.
if (args.Length > 0 && args[0] == "notice") return NoticeBoard.Run(args, ServerApp.DbPath(), System.Console.Out);
// "season ..." = xem / đổi / hẹn mùa của trời đất trong game (README mục 10).
if (args.Length > 0 && args[0] == "season") return SeasonBoard.Run(args, ServerApp.DbPath(), System.Console.Out);
// "audit ..." = xem máy chủ đã chỉnh gì của ai, tin 1 người chơi, lấy lại bản lưu (README mục 8).
if (args.Length > 0 && args[0] == "audit") return AuditTool.Run(args, ServerApp.DbPath(), System.Console.Out);

WebApplication app = ServerApp.Build(args);
app.Run();
return 0;
