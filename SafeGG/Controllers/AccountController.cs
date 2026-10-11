using SafeGG.Services;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SafeGG.Data;
using SafeGG.Models;
using SafeGG.ViewModels;


namespace SafeGG.Controllers;

public class AccountController : Controller
{
    private readonly SafeGGDbContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly EmailService _emailService;

    public AccountController(
        SafeGGDbContext context,
        IPasswordHasher<User> passwordHasher,
        EmailService emailService)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _emailService = emailService;
    }

    // 로그인 화면 표시
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        // 이미 로그인한 회원은 메인 화면으로 이동
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new LoginViewModel
        {
            ReturnUrl = returnUrl
        });
    }

    // 로그인 정보 처리
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string email = model.Email.Trim();

        // 입력한 이메일과 일치하는 회원 조회
        var user = await _context.Users
            .SingleOrDefaultAsync(user => user.Email == email);

        if (user is null)
        {
            ModelState.AddModelError(
                string.Empty,
                "이메일 또는 비밀번호가 올바르지 않습니다.");

            return View(model);
        }

        // 저장된 암호화 비밀번호와 입력한 비밀번호 비교
        var passwordResult = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            model.Password);

        if (passwordResult == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(
                string.Empty,
                "이메일 또는 비밀번호가 올바르지 않습니다.");

            return View(model);
        }

        // 이메일 인증 완료 여부 확인
        var emailVerification = await _context.UserVerifications
            .SingleOrDefaultAsync(v =>
                v.UserId == user.UserId &&
                v.VerificationType == "Email");

        if (emailVerification is null || !emailVerification.IsVerified)
        {
            ViewBag.ShowEmailVerificationLink = true;

            ModelState.AddModelError(
                string.Empty,
                "가입 절차가 완료되지 않은 계정입니다. 이메일 인증을 완료해주세요.");

            return View(model);
        }

        // 정지·탈퇴 회원은 로그인 제한
        if (!string.Equals(
                user.UserStatus,
                "Active",
                StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(
                string.Empty,
                "현재 로그인할 수 없는 계정입니다.");

            return View(model);
        }

        // 이전 방식으로 암호화된 비밀번호는 로그인 시 새 방식으로 갱신
        if (passwordResult == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash =
                _passwordHasher.HashPassword(user, model.Password);
        }

        user.LastLoginAt = DateTime.Now;
        await _context.SaveChangesAsync();

        // 로그인 쿠키에 저장할 회원 정보
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Name, user.Nickname),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role)
        };

        var claimsIdentity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme);

        var authenticationProperties = new AuthenticationProperties
        {
            IsPersistent = model.RememberMe,
            AllowRefresh = true
        };

        if (model.RememberMe)
        {
            authenticationProperties.ExpiresUtc =
                DateTimeOffset.UtcNow.AddDays(7);
        }

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(claimsIdentity),
            authenticationProperties);

        // 로그인 전 접근하려던 내부 페이지가 있으면 해당 페이지로 이동
        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) &&
            Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    // 로그아웃 처리
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);

        return RedirectToAction("Index", "Home");
    }

    // 이메일 인증 화면 표시
    [HttpGet]
    public async Task<IActionResult> VerifyEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return RedirectToAction(nameof(Register));
        }

        var user = await _context.Users
            .SingleOrDefaultAsync(user => user.Email == email);

        if (user is null)
        {
            return RedirectToAction(nameof(Register));
        }

        var model = new VerifyEmailViewModel
        {
            Email = user.Email
        };

        return View(model);
    }

    // 이메일 인증번호 확인
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyEmail(VerifyEmailViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _context.Users
            .SingleOrDefaultAsync(user => user.Email == model.Email);

        if (user is null)
        {
            ModelState.AddModelError(
                string.Empty,
                "회원정보를 찾을 수 없습니다.");

            return View(model);
        }

        var verification = await _context.UserVerifications
            .SingleOrDefaultAsync(v =>
                v.UserId == user.UserId &&
                v.VerificationType == "Email");

        if (verification is null)
        {
            ModelState.AddModelError(
                string.Empty,
                "이메일 인증정보를 찾을 수 없습니다.");

            return View(model);
        }

        // 인증번호 유효시간 확인
        if (verification.ExpiresAt is null ||
            verification.ExpiresAt <= DateTime.Now)
        {
            ModelState.AddModelError(
                nameof(model.VerificationCode),
                "인증번호의 유효시간이 만료되었습니다.");

            return View(model);
        }

        // 인증번호 일치 여부 확인
        if (verification.VerificationCode != model.VerificationCode)
        {
            ModelState.AddModelError(
                nameof(model.VerificationCode),
                "인증번호가 올바르지 않습니다.");

            return View(model);
        }

        // 이메일 인증 완료 처리
        verification.IsVerified = true;
        verification.VerifiedAt = DateTime.Now;
        verification.VerificationCode = null;
        verification.ExpiresAt = null;

        await _context.SaveChangesAsync();

        TempData["LoginNotice"] =
            "이메일 인증이 완료되었습니다. 가입한 계정으로 로그인해주세요.";

        return RedirectToAction(nameof(Login));
    }

    // 이메일 인증번호 재발송
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendVerificationCode(string email)
    {
        var user = await _context.Users
            .SingleOrDefaultAsync(user => user.Email == email);

        if (user is null)
        {
            return RedirectToAction(nameof(Register));
        }

        var verification = await _context.UserVerifications
            .SingleOrDefaultAsync(v =>
                v.UserId == user.UserId &&
                v.VerificationType == "Email");

        if (verification is null)
        {
            return RedirectToAction(nameof(Register));
        }

        // 이미 인증된 계정이면 로그인 화면으로 이동
        if (verification.IsVerified)
        {
            TempData["LoginNotice"] =
                "이미 이메일 인증이 완료된 계정입니다.";

            return RedirectToAction(nameof(Login));
        }

        // 새로운 6자리 인증번호 생성
        string newVerificationCode =
            RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

        // 기존 인증정보를 새 번호로 갱신
        verification.VerificationCode = newVerificationCode;
        verification.ExpiresAt = DateTime.Now.AddMinutes(5);

        await _context.SaveChangesAsync();

        // 새로운 인증번호 이메일 재발송
        await _emailService.SendVerificationEmailAsync(
            user.Email,
            newVerificationCode);

        TempData["VerificationNotice"] =
            "새로운 인증번호를 이메일로 발송했습니다.";

        return RedirectToAction(
            nameof(VerifyEmail),
            new { email = user.Email });
    }

    // 회원가입 화면 표시
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Register()
    {
        return View();
    }

    // 회원가입 정보 처리
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        // 필수 약관 동의 확인
        if (!model.AcceptTerms)
        {
            ModelState.AddModelError(
                nameof(model.AcceptTerms),
                "서비스 이용약관 및 개인정보처리방침에 동의해주세요.");
        }

        // 입력값 유효성 검사
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string email = model.Email.Trim();
        string nickname = model.Nickname.Trim();

        string? phoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber)
            ? null
            : model.PhoneNumber.Trim();

        // 이메일 중복 확인
        bool emailExists = await _context.Users
            .AnyAsync(user => user.Email == email);

        if (emailExists)
        {
            ModelState.AddModelError(
                nameof(model.Email),
                "이미 사용 중인 이메일입니다.");
        }

        // 닉네임 중복 확인
        bool nicknameExists = await _context.Users
            .AnyAsync(user => user.Nickname == nickname);

        if (nicknameExists)
        {
            ModelState.AddModelError(
                nameof(model.Nickname),
                "이미 사용 중인 닉네임입니다.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // 신규 회원에게 적용할 기본 상인등급 조회
        var defaultMerchantGrade = await _context.MerchantGrades
            .Where(grade =>
                grade.GradeName == "삼류상인" &&
                grade.IsActive)
            .OrderBy(grade => grade.DisplayOrder)
            .FirstOrDefaultAsync();

        if (defaultMerchantGrade is null)
        {
            ModelState.AddModelError(
                string.Empty,
                "기본 상인등급을 찾을 수 없습니다.");

            return View(model);
        }

        // DB에 저장할 회원 데이터 생성
        var user = new User
        {
            MerchantGradeId = defaultMerchantGrade.MerchantGradeId,
            Email = email,
            PasswordHash = string.Empty,
            Nickname = nickname,
            PhoneNumber = phoneNumber,
            Role = "User",
            TrustScore = 0,
            AvailablePointBalance = 0,
            FrozenPointBalance = 0,
            UserStatus = "Active",
            CreatedAt = DateTime.Now
        };

        // 비밀번호 암호화
        user.PasswordHash =
            _passwordHasher.HashPassword(user, model.Password);

        // Users 테이블에 회원정보 저장
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // 6자리 이메일 인증번호 생성
        string verificationCode =
            RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

        // 이메일 인증정보 생성
        var verification = new UserVerification
        {
            UserId = user.UserId,
            VerificationType = "Email",
            IsVerified = false,
            VerificationCode = verificationCode,
            ExpiresAt = DateTime.Now.AddMinutes(5),
            CreatedAt = DateTime.Now
        };

        // UserVerifications 테이블에 인증정보 저장
        _context.UserVerifications.Add(verification);
        await _context.SaveChangesAsync();

        // 실제 이메일로 인증번호 발송
        await _emailService.SendVerificationEmailAsync(
            user.Email,
            verificationCode);

        //이메일 인증 화면으로 이동
        return RedirectToAction(
        nameof(VerifyEmail),
        new { email = user.Email });
    }
}
