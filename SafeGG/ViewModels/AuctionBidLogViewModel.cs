namespace SafeGG.ViewModels
{
    public class AuctionBidLogViewModel
    {
        public long BidId { get; set; }

        public string BidderNickname { get; set; } = "-";

        public long BidAmount { get; set; }

        public DateTime CreatedAt { get; set; }

        public string CreatedAtText =>
            CreatedAt.ToString("MM-dd HH:mm:ss");
    }
}
