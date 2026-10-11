using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SafeGG.Data;
using SafeGG.Models;
using SafeGG.Services;

var builder = WebApplication.CreateBuilder(args);


// =====================================================
// MVC
// =====================================================
builder.Services.AddControllersWithViews();


// =====================================================
// DB 연결
// =====================================================
var connectionString =
    builder.Configuration.GetConnectionString(
        "DefaultConnection"
    )
    ?? throw new InvalidOperationException(
        "DefaultConnection 연결 문자열을 찾을 수 없습니다."
    );


builder.Services.AddDbContext<SafeGGDbContext>(
    options =>
        options.UseSqlServer(
            connectionString
        )
);


// =====================================================
// 기존 서비스
// =====================================================
builder.Services.AddScoped<EmailService>();


// =====================================================
// 댓글 AI 검열 (OpenAI Moderation API)
// =====================================================
builder.Services.AddHttpClient<CommentModerationService>(
    client =>
    {
        client.Timeout = TimeSpan.FromSeconds(10);
    }
);


builder.Services.AddScoped<
    IPasswordHasher<User>,
    PasswordHasher<User>
>();


// =====================================================
// 경매 자동 처리 서비스
// =====================================================

// Scheduled -> Active
// 종료 -> 낙찰자 / 최종가 결정
// 패찰자 보증금 반환
// Auction Trade 자동 생성
// 거래 완료 후 낙찰자 보증금 반환
builder.Services.AddScoped<
    AuctionLifecycleService
>();


// 서버 실행 중 30초마다 경매 상태 확인
builder.Services.AddHostedService<
    AuctionBackgroundService
>();


// =====================================================
// 쿠키 로그인
// =====================================================
builder.Services
    .AddAuthentication(
        CookieAuthenticationDefaults
            .AuthenticationScheme
    )
    .AddCookie(options =>
    {
        options.LoginPath =
            "/Account/Login";

        options.AccessDeniedPath =
            "/Account/Login";

        options.ExpireTimeSpan =
            TimeSpan.FromHours(2);

        options.SlidingExpiration =
            true;
    });


var app =
    builder.Build();


// =====================================================
// 오류 처리
// =====================================================
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler(
        "/Home/Error"
    );

    app.UseHsts();
}


app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();

app.UseAuthorization();


app.MapControllerRoute(
    name: "default",
    pattern:
        "{controller=Home}/{action=Index}/{id?}"
);


app.Run();
