using System.Net;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace SafeGG.Services
{
    public class EmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendVerificationEmailAsync(
            string receiverEmail,
            string verificationCode,
            CancellationToken cancellationToken = default)
        {
            string subject = "[SafeGG] 이메일 인증번호 안내";

            string plainText =
                $"SafeGG 이메일 인증번호는 {verificationCode} 입니다.\n\n" +
                "인증번호는 5분 동안 유효합니다.";

            await SendEmailAsync(
                receiverEmail,
                subject,
                plainText,
                htmlBody: null,
                cancellationToken: cancellationToken);
        }

        // =====================================================
        // 경매 종료 결과 이메일
        // =====================================================
        public async Task SendAuctionResultEmailAsync(
            string receiverEmail,
            string nickname,
            string itemName,
            long auctionId,
            bool isWinner,
            bool isFailedAuction,
            long? finalPrice,
            CancellationToken cancellationToken = default)
        {
            string safeNickname = WebUtility.HtmlEncode(nickname);
            string safeItemName = WebUtility.HtmlEncode(itemName);

            string baseUrl =
                (_configuration["SiteSettings:BaseUrl"]
                    ?? "https://localhost:7035")
                .TrimEnd('/');

            string auctionUrl =
                $"{baseUrl}/Auctions/Details/{auctionId}";

            string resultTitle;
            string resultMessage;
            string subject;

            if (isFailedAuction)
            {
                resultTitle = "경매 유찰";
                resultMessage =
                    "입찰이 성립되지 않아 이번 경매가 유찰되었습니다.";
                subject = $"[SafeGG] 경매 종료 안내 - {itemName}";
            }
            else if (isWinner)
            {
                resultTitle = "낙찰 성공";
                resultMessage =
                    "축하합니다. 해당 경매의 최종 낙찰자로 선정되었습니다.";
                subject = $"[SafeGG] 경매 낙찰 안내 - {itemName}";
            }
            else
            {
                resultTitle = "낙찰 실패";
                resultMessage =
                    "아쉽게도 이번 경매에서는 최종 낙찰자로 선정되지 않았습니다.";
                subject = $"[SafeGG] 경매 결과 안내 - {itemName}";
            }

            string finalPriceText =
                finalPrice.HasValue
                    ? $"{finalPrice.Value:N0} P"
                    : "-";

            string plainText =
                $"{nickname}님, 참여하신 경매가 종료되었습니다.\n\n" +
                $"상품: {itemName}\n" +
                $"결과: {resultTitle}\n" +
                $"최종 낙찰가: {finalPriceText}\n\n" +
                $"{resultMessage}\n\n" +
                $"경매 상세 보기: {auctionUrl}";

            string htmlBody = $"""
                <!doctype html>
                <html lang="ko">
                <body style="margin:0;padding:0;background:#f4f6f8;font-family:Arial,'Noto Sans KR',sans-serif;color:#222;">
                  <div style="max-width:620px;margin:32px auto;background:#ffffff;border-radius:12px;overflow:hidden;border:1px solid #e6e8eb;">
                    <div style="padding:24px 28px;background:#111827;color:#ffffff;">
                      <div style="font-size:22px;font-weight:700;">SafeGG</div>
                      <div style="margin-top:6px;font-size:14px;opacity:.85;">경매 종료 결과 안내</div>
                    </div>
                    <div style="padding:30px 28px;">
                      <p style="margin:0 0 20px;font-size:16px;">{safeNickname}님, 참여하신 경매가 종료되었습니다.</p>

                      <div style="padding:18px;border:1px solid #e5e7eb;border-radius:10px;background:#f9fafb;">
                        <div style="font-size:14px;color:#6b7280;margin-bottom:6px;">상품</div>
                        <div style="font-size:18px;font-weight:700;margin-bottom:16px;">{safeItemName}</div>
                        <div style="font-size:14px;color:#6b7280;margin-bottom:6px;">결과</div>
                        <div style="font-size:20px;font-weight:800;margin-bottom:16px;">{resultTitle}</div>
                        <div style="font-size:14px;color:#6b7280;margin-bottom:6px;">최종 낙찰가</div>
                        <div style="font-size:17px;font-weight:700;">{finalPriceText}</div>
                      </div>

                      <p style="margin:22px 0;line-height:1.65;">{resultMessage}</p>

                      <a href="{WebUtility.HtmlEncode(auctionUrl)}"
                         style="display:inline-block;padding:13px 22px;background:#111827;color:#ffffff;text-decoration:none;border-radius:8px;font-weight:700;">
                        경매 상세 페이지 바로가기
                      </a>

                      <p style="margin:24px 0 0;font-size:12px;color:#9ca3af;line-height:1.5;">
                        버튼이 열리지 않으면 아래 주소를 브라우저에 붙여넣어 주세요.<br>
                        {WebUtility.HtmlEncode(auctionUrl)}
                      </p>
                    </div>
                  </div>
                </body>
                </html>
                """;

            await SendEmailAsync(
                receiverEmail,
                subject,
                plainText,
                htmlBody,
                cancellationToken);
        }

        // =====================================================
        // SMTP 공통 전송
        // =====================================================
        private async Task SendEmailAsync(
            string receiverEmail,
            string subject,
            string plainText,
            string? htmlBody,
            CancellationToken cancellationToken)
        {
            string smtpServer =
                _configuration["EmailSettings:SmtpServer"]
                ?? throw new InvalidOperationException(
                    "EmailSettings:SmtpServer 설정이 없습니다.");

            if (!int.TryParse(
                    _configuration["EmailSettings:Port"],
                    out int port))
            {
                throw new InvalidOperationException(
                    "EmailSettings:Port 설정이 올바르지 않습니다.");
            }

            string senderName =
                _configuration["EmailSettings:SenderName"]
                ?? "SafeGG";

            string senderEmail =
                _configuration["EmailSettings:SenderEmail"]
                ?? throw new InvalidOperationException(
                    "EmailSettings:SenderEmail 설정이 없습니다.");

            string appPassword =
                _configuration["EmailSettings:AppPassword"]
                ?? throw new InvalidOperationException(
                    "EmailSettings:AppPassword 설정이 없습니다.");

            var message = new MimeMessage();

            message.From.Add(
                new MailboxAddress(senderName, senderEmail));

            message.To.Add(
                MailboxAddress.Parse(receiverEmail));

            message.Subject = subject;

            if (string.IsNullOrWhiteSpace(htmlBody))
            {
                message.Body = new TextPart("plain")
                {
                    Text = plainText
                };
            }
            else
            {
                var bodyBuilder = new BodyBuilder
                {
                    TextBody = plainText,
                    HtmlBody = htmlBody
                };

                message.Body = bodyBuilder.ToMessageBody();
            }

            using var client = new SmtpClient();

            await client.ConnectAsync(
                smtpServer,
                port,
                SecureSocketOptions.StartTls,
                cancellationToken);

            await client.AuthenticateAsync(
                senderEmail,
                appPassword,
                cancellationToken);

            await client.SendAsync(
                message,
                cancellationToken);

            await client.DisconnectAsync(
                true,
                cancellationToken);
        }
    }
}
