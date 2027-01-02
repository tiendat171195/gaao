using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Online;
using PawAI.Pet;

namespace PawAI.Server
{
    /// <summary>
    /// Bạn bè (G103), mọi đường dẫn cần đăng nhập. Lệnh nào đổi danh sách thì trả luôn FriendsReply mới:
    ///   GET    /v1/friends                danh sách bạn + lời mời + mã kết bạn của mình
    ///   POST   /v1/friends/add            mời bằng mã kết bạn (giới hạn theo IP)
    ///   POST   /v1/friends/{id}/accept    nhận lời mời
    ///   DELETE /v1/friends/{id}           hủy bạn / từ chối / rút lời mời (?block=1: chặn luôn)
    ///   GET    /v1/friends/{id}/chat      tin nhắn gần nhất (đánh dấu đã đọc)
    ///   POST   /v1/friends/{id}/chat      nhắn 1 tin
    ///   POST   /v1/friends/{id}/visit     vừa qua thăm về: cộng điểm thân, báo cho bạn
    ///   PUT    /v1/me/gate                đóng / mở cổng vườn (G116); đóng thì khách đang ở trong chơi nốt rồi về
    ///   POST   /v1/friends/{id}/knock     cổng đóng: xin qua chơi (hiệu lực 15 phút); DELETE = rút lời xin
    ///   POST   /v1/friends/{id}/knock/answer   trả lời người xin qua nhà mình
    ///   GET    /v1/push                   máy chủ gửi được thông báo đẩy tới loại máy nào (G117)
    ///   PUT    /v1/me/push                địa chỉ nhận thông báo của máy này; DELETE = tắt
    ///   PUT    /v1/me/pet                 bé của mình lúc này (bạn qua thăm / khiêu chiến lúc mình vắng thì gặp bé này)
    /// </summary>
    public static partial class Api
    {
        private static void MapPush(WebApplication app, GameStore store, ITimeProvider time)
        {
            PushSender sender = app.Services.GetRequiredService<PushSender>();
            app.MapGet("/v1/push", (HttpContext ctx) => Auth(ctx, store, time) == null ? Unauthorized() : Json(sender.Info));

            app.MapPut("/v1/me/push", async (HttpContext ctx) =>
            {
                PlayerRow p = Auth(ctx, store, time);
                if (p == null) return Unauthorized();
                PushTarget t = await ReadAsync<PushTarget>(ctx);
                if (!sender.Accepts(t)) return Err(400, "bad", "Máy chủ chưa gửi được thông báo tới máy này");
                t.OffsetMinutes = Math.Clamp(t.OffsetMinutes, -14 * 60, 14 * 60);
                store.SetPush(p.Id, t, time.UtcNow);
                return Json(sender.Info);
            });

            app.MapDelete("/v1/me/push", (HttpContext ctx) =>
            {
                PlayerRow p = Auth(ctx, store, time);
                if (p == null) return Unauthorized();
                store.ClearPush(p.Id);
                return Json(sender.Info);
            });
        }

        private static void MapFriends(WebApplication app, GameStore store, PvpHub hub, ITimeProvider time, ILogger log)
        {
            GameConfig cfg = app.Services.GetRequiredService<GameConfig>();
            PushService push = app.Services.GetRequiredService<PushService>();
            MapPush(app, store, time);

            IResult Everything(string me, int gained = 0)
            {
                FriendsReply r = store.FriendsOf(me, time.UtcNow);
                foreach (FriendInfo f in r.Friends) f.Online = hub.IsOnline(f.Id);
                r.Gained = gained;
                return Json(r);
            }

            void Poke(string id) => hub.Push(id, new FriendMsg { T = MsgType.Friend, What = FriendMsg.List });

            app.MapGet("/v1/friends", (HttpContext ctx) =>
            {
                PlayerRow p = Auth(ctx, store, time);
                if (p == null) return Unauthorized();
                if (ctx.Request.Query["gate"] == "1") return Everything(p.Id);
                FriendsReply old = store.FriendsOf(p.Id, time.UtcNow);   // bản game cũ chưa biết cổng vườn: nhà đóng cổng thì giấu thẻ bé, không thì máy đó tự mở vườn ra chơi
                foreach (FriendInfo f in old.Friends)
                {
                    f.Online = hub.IsOnline(f.Id);
                    if (!f.CanWalkIn()) f.Pet = null;
                }
                return Json(old);
            });

            app.MapPut("/v1/me/gate", async (HttpContext ctx) =>
            {
                PlayerRow p = Auth(ctx, store, time);
                if (p == null) return Unauthorized();
                GateRequest g = await ReadAsync<GateRequest>(ctx);
                if (g == null) return Err(400, "bad", "Thiếu đóng hay mở");
                foreach (string id in store.SetGate(p.Id, g.Open, time.UtcNow)) Poke(id);   // đang chờ trả lời mà cổng mở: vào được luôn
                if (!g.Open) hub.SendGuestsHome(p.Id);
                return Everything(p.Id);
            });

            app.MapPost("/v1/friends/{id}/knock", (HttpContext ctx, string id) =>
            {
                PlayerRow p = Auth(ctx, store, time);
                if (p == null) return Unauthorized();
                switch (store.Knock(p.Id, id, time.UtcNow))
                {
                    case KnockResult.NotFriends: return Err(403, "not_friends", "Hai bạn không còn là bạn");
                    case KnockResult.TooSoon: return Err(429, "soon", "Vừa xin rồi, lát nữa hãy xin lại nhé");
                    case KnockResult.TooManySent: return Err(409, "full", "Bạn đang chờ nhiều nhà trả lời quá, đợi một chút nhé");
                    case KnockResult.TooManyWaiting: return Err(409, "full", "Nhà này đang có nhiều người xin qua quá, lát nữa thử lại nhé");
                }
                Poke(id);
                push.Knocked(p.Id, id);   // không ở trong game thì báo về điện thoại (G117)
                return Everything(p.Id);
            });

            app.MapDelete("/v1/friends/{id}/knock", (HttpContext ctx, string id) =>
            {
                PlayerRow p = Auth(ctx, store, time);
                if (p == null) return Unauthorized();
                if (store.CancelKnock(p.Id, id, time.UtcNow)) Poke(id);
                return Everything(p.Id);
            });

            app.MapPost("/v1/friends/{id}/knock/answer", async (HttpContext ctx, string id) =>
            {
                PlayerRow p = Auth(ctx, store, time);
                if (p == null) return Unauthorized();
                KnockAnswer a = await ReadAsync<KnockAnswer>(ctx);
                if (a == null) return Err(400, "bad", "Thiếu câu trả lời");
                if (!store.AnswerKnock(p.Id, id, a.Yes, time.UtcNow)) return Err(410, "late", "Lời xin này đã hết hiệu lực");
                Poke(id);
                return Everything(p.Id);
            });

            app.MapPost("/v1/friends/add", async (HttpContext ctx) =>
            {
                PlayerRow p = Auth(ctx, store, time);
                if (p == null) return Unauthorized();
                string code = FriendRules.NormalizeCode((await ReadAsync<AddFriendRequest>(ctx))?.Code);
                if (code == null) return Err(400, "bad", "Mã kết bạn gồm " + FriendRules.CodeLength + " chữ / số");
                switch (store.AddFriend(p.Id, code, time.UtcNow, out string other, out _))
                {
                    case AddFriendResult.NotFound: return Err(404, "no_player", "Không có ai dùng mã này");
                    case AddFriendResult.Self: return Err(400, "self", "Đây là mã của chính bạn");
                    case AddFriendResult.AlreadyFriends: return Err(409, "already", "Hai bạn đã là bạn rồi");
                    case AddFriendResult.Full: return Err(409, "full", "Danh sách bạn đã đầy");
                    case AddFriendResult.TooManySent: return Err(409, "full", "Nhiều lời mời đang chờ quá, đợi bạn trả lời đã");
                }
                Poke(other);
                return Everything(p.Id);
            }).RequireRateLimiting("friend");

            app.MapPost("/v1/friends/{id}/accept", (HttpContext ctx, string id) =>
            {
                PlayerRow p = Auth(ctx, store, time);
                if (p == null) return Unauthorized();
                if (!store.AcceptFriend(p.Id, id, time.UtcNow, out bool full))
                    return full ? Err(409, "full", "Danh sách bạn đã đầy") : Err(404, "no_request", "Lời mời này không còn nữa");
                Poke(id);
                return Everything(p.Id);
            });

            app.MapDelete("/v1/friends/{id}", (HttpContext ctx, string id) =>
            {
                PlayerRow p = Auth(ctx, store, time);
                if (p == null) return Unauthorized();
                if (store.RemoveFriend(p.Id, id, ctx.Request.Query["block"] == "1")) Poke(id);
                return Everything(p.Id);
            });

            app.MapGet("/v1/friends/{id}/chat", (HttpContext ctx, string id) =>
            {
                PlayerRow p = Auth(ctx, store, time);
                if (p == null) return Unauthorized();
                return store.AreFriends(p.Id, id) ? Json(store.Chat(p.Id, id)) : Err(403, "not_friends", "Hai bạn không còn là bạn");
            });

            app.MapPost("/v1/friends/{id}/chat", async (HttpContext ctx, string id) =>
            {
                PlayerRow p = Auth(ctx, store, time);
                if (p == null) return Unauthorized();
                string text = FriendRules.CleanText((await ReadAsync<SayRequest>(ctx))?.Text);
                if (text == null) return Err(400, "bad", "Tin nhắn trống");
                if (store.RecentLines(p.Id, time.UtcNow) >= FriendRules.LinesPerMinute) return Err(429, "busy", "Nhắn nhanh quá, đợi một chút nhé");
                if (!Tell(p, id, FriendLineKind.Text, text)) return Err(403, "not_friends", "Hai bạn không còn là bạn");
                return Json(store.Chat(p.Id, id));
            });

            app.MapPost("/v1/friends/{id}/visit", async (HttpContext ctx, string id) =>
            {
                PlayerRow p = Auth(ctx, store, time);
                if (p == null) return Unauthorized();
                VisitReport visit = await ReadAsync<VisitReport>(ctx);
                if (visit == null) return Err(400, "bad", "Thiếu buổi chơi");
                if (store.AreFriends(p.Id, id) && !store.VisitCounts(p.Id, id, time.UtcNow)) return Err(403, "closed", "Cổng vườn nhà này đang đóng");
                int gained = store.AddBond(p.Id, id, visit, time.UtcNow);
                if (gained < 0) return Err(403, "not_friends", "Hai bạn không còn là bạn");
                if (gained > 0) Tell(p, id, FriendLineKind.Visit, p.Name + " dẫn bé qua chơi: " + FriendRules.Describe(visit) + ".");   // hết điểm thân trong ngày thì thôi nhắn, khỏi tràn khung chat
                return Everything(p.Id, gained);
            });

            app.MapPut("/v1/me/pet", async (HttpContext ctx) =>
            {
                PlayerRow p = Auth(ctx, store, time);
                if (p == null) return Unauthorized();
                FriendPet pet = await ReadAsync<FriendPet>(ctx);
                if (pet?.Ticket != null)
                {
                    if (!TicketRules.Validate(pet.Ticket, cfg, out _, out _, out string error)) return Err(400, "bad", error);
                    if (!DnaCodec.TryDecode(pet.Ticket.DnaCode, out _)) return Err(400, "bad", "Mã DNA không hợp lệ");
                    pet.Ticket.PetName = NetProto.CleanName(pet.Ticket.PetName) ?? "Thú";
                    pet.Decor &= 0xFFFF;
                    pet.Ticket.Ways = PetWays.Clean(pet.Ticket.Ways);   // G111: nét riêng, sai khuôn thì bỏ
                    pet.Ticket.Board = BoardMind.Clean(pet.Ticket.Board);   // G113: đầu óc chơi cờ
                }
                store.PutPet(p.Id, pet?.Ticket != null ? pet : null, time.UtcNow);
                return Json(new FriendChat());
            });

            bool Tell(PlayerRow from, string to, FriendLineKind kind, string text)
            {
                FriendLine line = store.AddLine(from.Id, to, kind, text, time.UtcNow);
                if (line == null) return false;
                hub.Push(to, new FriendMsg { T = MsgType.Friend, What = FriendMsg.Chat, Id = from.Id, Name = from.Name, Line = line });
                return true;
            }
        }
    }
}
