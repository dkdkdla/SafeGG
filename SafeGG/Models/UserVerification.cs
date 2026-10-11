namespace SafeGG.Models
{
    public class UserVerification
    {
        public long VerificationId { get; set; }

        public long UserId { get; set; }

        public string VerificationType { get; set; } = string.Empty;

        public bool IsVerified { get; set; }

        public string? VerificationCode { get; set; }

        public DateTime? ExpiresAt { get; set; }

        public DateTime? VerifiedAt { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}