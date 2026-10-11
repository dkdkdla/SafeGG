using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SafeGG.Data;
using SafeGG.ViewModels;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using SafeGG.Models;

namespace SafeGG.Controllers
{
    [Authorize]
    public class MyPageController : Controller
    {
        private readonly SafeGGDbContext _context;
        private readonly IPasswordHasher<User> _passwordHasher;

        public MyPageController(
            SafeGGDbContext context,
            IPasswordHasher<User> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        // 마이페이지
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // 현재 로그인한 회원의 UserId 가져오기
            var userIdValue =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!long.TryParse(userIdValue, out var userId))
            {
                return RedirectToAction("Login", "Account");
            }

            // 현재 로그인한 회원 정보 + 상인등급 조회
            var user = await _context.Users
                .Include(u => u.MerchantGrade)
                .SingleOrDefaultAsync(u => u.UserId == userId);

            if (user is null)
            {
                return RedirectToAction("Login", "Account");
            }

            // 현재 회원이 구매자 또는 판매자로 참여한 거래
            var trades = _context.Trades
                .Where(t => t.BuyerId == userId || t.SellerId == userId);

            // 진행 중 거래
            var inProgressTradeCount = await trades
                .CountAsync(t =>
                    t.CompletedAt == null &&
                    t.CancelledAt == null);

            // 완료 거래
            var completedTradeCount = await trades
                .CountAsync(t => t.CompletedAt != null);

            // 취소 거래
            var cancelledTradeCount = await trades
                .CountAsync(t => t.CancelledAt != null);

            // 이메일 인증 여부
            var isEmailVerified = await _context.UserVerifications
                .AnyAsync(v =>
                    v.UserId == userId &&
                    v.VerificationType == "Email" &&
                    v.IsVerified);

            // 마이페이지에서 사용할 데이터 구성
            var model = new MyPageViewModel
            {
                UserId = user.UserId,
                Nickname = user.Nickname,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,

                MerchantGradeName =
                    user.MerchantGrade?.GradeName ?? "등급 없음",

                TrustScore = user.TrustScore,

                AvailablePointBalance =
                    user.AvailablePointBalance,

                FrozenPointBalance =
                    user.FrozenPointBalance,

                InProgressTradeCount =
                    inProgressTradeCount,

                CompletedTradeCount =
                    completedTradeCount,

                CancelledTradeCount =
                    cancelledTradeCount,

                IsEmailVerified =
                    isEmailVerified,

                // 휴대폰 인증은 아직 구현 전
                IsPhoneVerified = false,

                // 판매대금 정산 기능은 추후 구현
                AvailableSettlementAmount = 0,
                PendingSettlementAmount = 0
            };

            return View(model);
        }

        // 회원정보 수정 전 비밀번호 확인 화면
        [HttpGet]
        public IActionResult ConfirmPassword()
        {
            return View(new PasswordConfirmViewModel());
        }

        // 회원정보 수정 전 비밀번호 확인 처리
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmPassword(
            PasswordConfirmViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // 현재 로그인한 회원의 UserId 가져오기
            var userIdValue =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!long.TryParse(userIdValue, out var userId))
            {
                return RedirectToAction("Login", "Account");
            }

            // 현재 로그인한 회원 조회
            var user = await _context.Users
                .SingleOrDefaultAsync(u => u.UserId == userId);

            if (user is null)
            {
                return RedirectToAction("Login", "Account");
            }

            // 저장된 비밀번호와 입력한 비밀번호 비교
            var passwordResult =
                _passwordHasher.VerifyHashedPassword(
                    user,
                    user.PasswordHash,
                    model.Password);

            if (passwordResult == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(
                    nameof(model.Password),
                    "비밀번호가 올바르지 않습니다.");

                return View(model);
            }

            // 비밀번호 확인 완료 표시
            TempData["ProfileEditVerified"] = true;

            // 회원정보 수정 화면으로 이동
            return RedirectToAction("EditProfile");
        }

        // 회원정보 수정 화면
        [HttpGet]
        public async Task<IActionResult> EditProfile()
        {
            // 비밀번호 확인을 거치지 않았으면 접근 제한
            if (TempData["ProfileEditVerified"] is not bool isVerified ||
                !isVerified)
            {
                return RedirectToAction(nameof(ConfirmPassword));
            }

            // 회원정보 수정 POST까지 인증 상태 유지
            TempData.Keep("ProfileEditVerified");

            // 현재 로그인한 회원의 UserId 가져오기
            var userIdValue =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!long.TryParse(userIdValue, out var userId))
            {
                return RedirectToAction("Login", "Account");
            }

            // 현재 회원 조회
            var user = await _context.Users
                .SingleOrDefaultAsync(u => u.UserId == userId);

            if (user is null)
            {
                return RedirectToAction("Login", "Account");
            }

            // 수정 화면에 기존 정보 전달
            var model = new EditProfileViewModel
            {
                UserId = user.UserId,
                Email = user.Email,
                Nickname = user.Nickname,
                PhoneNumber = user.PhoneNumber
            };

            return View(model);
        }


        // 회원정보 수정 처리
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(
            EditProfileViewModel model)
        {
            // 비밀번호 확인을 거치지 않았으면 접근 제한
            if (TempData["ProfileEditVerified"] is not bool isVerified ||
                !isVerified)
            {
                return RedirectToAction(nameof(ConfirmPassword));
            }

            // 현재 로그인한 회원의 UserId 가져오기
            var userIdValue =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!long.TryParse(userIdValue, out var userId))
            {
                return RedirectToAction("Login", "Account");
            }

            // 현재 회원 조회
            var user = await _context.Users
                .SingleOrDefaultAsync(u => u.UserId == userId);

            if (user is null)
            {
                return RedirectToAction("Login", "Account");
            }

            // 입력값 오류가 있으면 수정 화면 다시 표시
            if (!ModelState.IsValid)
            {
                model.Email = user.Email;

                TempData.Keep("ProfileEditVerified");

                return View(model);
            }

            string nickname = model.Nickname.Trim();

            string? phoneNumber =
                string.IsNullOrWhiteSpace(model.PhoneNumber)
                    ? null
                    : model.PhoneNumber.Trim();

            // 다른 회원이 같은 닉네임을 사용 중인지 확인
            bool nicknameExists = await _context.Users
                .AnyAsync(u =>
                    u.UserId != userId &&
                    u.Nickname == nickname);

            if (nicknameExists)
            {
                ModelState.AddModelError(
                    nameof(model.Nickname),
                    "이미 사용 중인 닉네임입니다.");

                model.Email = user.Email;

                TempData.Keep("ProfileEditVerified");

                return View(model);
            }

            // 회원정보 수정
            user.Nickname = nickname;
            user.PhoneNumber = phoneNumber;
            user.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            // 비밀번호 확인 상태 제거
            TempData.Remove("ProfileEditVerified");

            TempData["ProfileEditNotice"] =
                "회원정보가 수정되었습니다.";

            return RedirectToAction(nameof(Index));
        }

        // 비밀번호 변경 화면
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordViewModel());
        }


        // 비밀번호 변경 처리
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(
            ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // 현재 로그인한 회원의 UserId 가져오기
            var userIdValue =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!long.TryParse(userIdValue, out var userId))
            {
                return RedirectToAction("Login", "Account");
            }

            // 현재 로그인한 회원 조회
            var user = await _context.Users
                .SingleOrDefaultAsync(u => u.UserId == userId);

            if (user is null)
            {
                return RedirectToAction("Login", "Account");
            }

            // 현재 비밀번호 확인
            var passwordResult =
                _passwordHasher.VerifyHashedPassword(
                    user,
                    user.PasswordHash,
                    model.CurrentPassword);

            if (passwordResult == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(
                    nameof(model.CurrentPassword),
                    "현재 비밀번호가 올바르지 않습니다.");

                return View(model);
            }

            // 기존 비밀번호와 새 비밀번호가 같은지 확인
            var newPasswordCheck =
                _passwordHasher.VerifyHashedPassword(
                    user,
                    user.PasswordHash,
                    model.NewPassword);

            if (newPasswordCheck != PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(
                    nameof(model.NewPassword),
                    "현재 비밀번호와 다른 비밀번호를 입력해주세요.");

                return View(model);
            }

            // 새 비밀번호 암호화 후 저장
            user.PasswordHash =
                _passwordHasher.HashPassword(
                    user,
                    model.NewPassword);

            user.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["PasswordChangeNotice"] =
                "비밀번호가 변경되었습니다.";

            return RedirectToAction(nameof(Index));
        }

        // 포인트 충전 화면
        [HttpGet]
        public async Task<IActionResult> PointCharge()
        {
            // 현재 로그인한 회원의 UserId 가져오기
            var userIdValue =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!long.TryParse(userIdValue, out var userId))
            {
                return RedirectToAction("Login", "Account");
            }

            // 현재 회원 조회
            var user = await _context.Users
                .SingleOrDefaultAsync(u => u.UserId == userId);

            if (user is null)
            {
                return RedirectToAction("Login", "Account");
            }

            var model = new PointChargeViewModel
            {
                CurrentPointBalance = user.AvailablePointBalance
            };

            return View(model);
        }


        // 포인트 충전 처리
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PointCharge(
            PointChargeViewModel model)
        {
            // 현재 로그인한 회원의 UserId 가져오기
            var userIdValue =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!long.TryParse(userIdValue, out var userId))
            {
                return RedirectToAction("Login", "Account");
            }

            // 현재 회원 조회
            var user = await _context.Users
                .SingleOrDefaultAsync(u => u.UserId == userId);

            if (user is null)
            {
                return RedirectToAction("Login", "Account");
            }

            // 입력값 오류가 있으면 현재 포인트를 다시 넣어 화면 표시
            if (!ModelState.IsValid)
            {
                model.CurrentPointBalance =
                    user.AvailablePointBalance;

                return View(model);
            }

            // 현재는 기본 충전 비율
            // 1원 = 1P
            long paymentAmount = model.ChargeAmount;
            long chargePoint = model.ChargeAmount;

            // 충전 주문번호 생성
            string orderNumber =
                $"PC{DateTime.Now:yyyyMMddHHmmss}" +
                Guid.NewGuid().ToString("N").Substring(0, 8);

            // DB 작업을 한 번에 처리
            using var dbTransaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // 1. 포인트 충전 주문 생성
                var chargeOrder = new PointChargeOrder
                {
                    UserId = userId,
                    OrderNumber = orderNumber,

                    PaymentAmount = paymentAmount,
                    ChargePoint = chargePoint,

                    // 실제 PG 연동 전 개발용 값
                    PaymentProvider = "Test",
                    PaymentMethod = "Test",

                    OrderStatus = "Paid",
                    CreatedAt = DateTime.Now,
                    PaidAt = DateTime.Now
                };

                _context.PointChargeOrders.Add(chargeOrder);

                // 주문번호를 먼저 생성하기 위해 저장
                await _context.SaveChangesAsync();


                // 2. 회원 포인트 증가
                user.AvailablePointBalance += chargePoint;
                user.UpdatedAt = DateTime.Now;


                // 3. 포인트 변동 내역 저장
                var pointTransaction = new PointTransaction
                {
                    UserId = userId,

                    PointChargeOrderId =
                        chargeOrder.PointChargeOrderId,

                    ParticipationId = null,

                    TransactionType = "Charge",

                    AvailablePointChange = chargePoint,
                    FrozenPointChange = 0,

                    AvailableBalanceAfter =
                        user.AvailablePointBalance,

                    FrozenBalanceAfter =
                        user.FrozenPointBalance,

                    Description =
                        $"{chargePoint:N0}P 포인트 충전",

                    CreatedAt = DateTime.Now
                };

                _context.PointTransactions.Add(pointTransaction);

                await _context.SaveChangesAsync();

                // 전체 처리 확정
                await dbTransaction.CommitAsync();
            }
            catch
            {
                // 중간에 오류가 생기면 모두 원래대로 되돌림
                await dbTransaction.RollbackAsync();
                throw;
            }

            TempData["PointChargeNotice"] =
                $"{chargePoint:N0}P가 충전되었습니다.";

            return RedirectToAction(nameof(Index));
        }

        // 포인트 내역 화면
        [HttpGet]
        public async Task<IActionResult> PointHistory()
        {
            var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!long.TryParse(userIdValue, out var userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var user = await _context.Users
                .SingleOrDefaultAsync(u => u.UserId == userId);

            if (user is null)
            {
                return RedirectToAction("Login", "Account");
            }

            var transactions = await _context.PointTransactions
                .Where(p => p.UserId == userId)
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new PointHistoryItemViewModel
                {
                    TransactionType = p.TransactionType,
                    AvailablePointChange = p.AvailablePointChange,
                    FrozenPointChange = p.FrozenPointChange,
                    AvailableBalanceAfter = p.AvailableBalanceAfter,
                    FrozenBalanceAfter = p.FrozenBalanceAfter,
                    Description = p.Description,
                    CreatedAt = p.CreatedAt
                })
                .ToListAsync();

            var model = new PointHistoryViewModel
            {
                AvailablePointBalance = user.AvailablePointBalance,
                FrozenPointBalance = user.FrozenPointBalance,
                Transactions = transactions
            };

            return View(model);
        }
    }
}
