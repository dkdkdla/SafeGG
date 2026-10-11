using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SafeGG.Data;
using SafeGG.Models;
using System.Security.Claims;

namespace SafeGG.Controllers
{
    [Authorize]
    public class AuctionParticipationController : Controller
    {
        private readonly SafeGGDbContext _context;

        public AuctionParticipationController(
            SafeGGDbContext context)
        {
            _context = context;
        }

        // =====================================================
        // 경매 참가 및 보증금 동결
        // =====================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Join(long auctionId)
        {
            // 현재 로그인한 회원 확인
            var userIdText =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!long.TryParse(userIdText, out long userId))
            {
                return RedirectToAction("Login", "Account");
            }

            // 경매 조회
            var auction = await _context.Auctions
                .Include(a => a.Item)
                .FirstOrDefaultAsync(a => a.AuctionId == auctionId);

            if (auction == null)
            {
                return NotFound();
            }

            var now = DateTime.Now;

            // 진행 중인 경매인지 확인
            if (auction.AuctionStatus != "Active" ||
                now < auction.StartAt ||
                now > auction.EndAt)
            {
                TempData["AuctionError"] =
                    "현재 참가할 수 없는 경매입니다.";

                return RedirectToAction("Index", "Auctions");
            }

            // 자신의 경매에는 참가할 수 없음
            if (auction.Item.SellerId == userId)
            {
                TempData["AuctionError"] =
                    "자신이 등록한 경매에는 참가할 수 없습니다.";

                return RedirectToAction("Index", "Auctions");
            }

            // 이미 참가한 경매인지 확인
            bool alreadyJoined =
                await _context.AuctionParticipants.AnyAsync(p =>
                    p.AuctionId == auctionId &&
                    p.UserId == userId);

            if (alreadyJoined)
            {
                return RedirectToAction(
                    "Bid",
                    "Auctions",
                    new { id = auction.AuctionId }
                );
            }

            // 회원 조회
            var user = await _context.Users
                .SingleOrDefaultAsync(u => u.UserId == userId);

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // 해당 경매에서 필요한 보증금
            long depositAmount = auction.DepositAmount;

            if (depositAmount <= 0)
            {
                TempData["AuctionError"] =
                    "경매 보증금 정보가 올바르지 않습니다.";

                return RedirectToAction("Index", "Auctions");
            }

            // 사용 가능한 포인트가 충분한지 확인
            if (user.AvailablePointBalance < depositAmount)
            {
                TempData["AuctionError"] =
                    $"보증금 {depositAmount:N0}P가 필요합니다. 포인트가 부족합니다.";

                return RedirectToAction("Index", "Auctions");
            }

            // 보증금 동결 + 참가 기록 + 포인트 내역을 하나의 작업으로 처리
            await using var dbTransaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // 사용 가능 포인트 감소
                user.AvailablePointBalance -= depositAmount;

                // 동결 포인트 증가
                user.FrozenPointBalance += depositAmount;

                user.UpdatedAt = now;


                // 경매 참가 기록 생성
                var participant = new AuctionParticipant
                {
                    AuctionId = auction.AuctionId,
                    UserId = userId,

                    DepositAmount = depositAmount,
                    DepositStatus = "Frozen",

                    JoinedAt = now
                };

                _context.AuctionParticipants.Add(participant);

                // ParticipationId를 받기 위해 먼저 저장
                await _context.SaveChangesAsync();


                // 포인트 변동 내역 저장
                var pointTransaction = new PointTransaction
                {
                    UserId = userId,

                    PointChargeOrderId = null,
                    ParticipationId = participant.ParticipationId,

                    TransactionType = "Freeze",

                    AvailablePointChange = -depositAmount,
                    FrozenPointChange = depositAmount,

                    AvailableBalanceAfter =
                        user.AvailablePointBalance,

                    FrozenBalanceAfter =
                        user.FrozenPointBalance,

                    Description =
                        $"경매 #{auction.AuctionId} 참가 보증금 동결",

                    CreatedAt = now
                };

                _context.PointTransactions.Add(pointTransaction);

                await _context.SaveChangesAsync();

                // 전체 작업 확정
                await dbTransaction.CommitAsync();
            }
            catch
            {
                // 중간에 오류가 발생하면 전부 원상복구
                await dbTransaction.RollbackAsync();
                throw;
            }

            TempData["AuctionNotice"] =
                $"{depositAmount:N0}P가 경매 참가 보증금으로 동결되었습니다.";

            return RedirectToAction(
                "Bid",
                "Auctions",
                new { id = auction.AuctionId }
            );
        }
    }
}