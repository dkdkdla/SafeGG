# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build & Run

```powershell
# Run dev server (from repo root)
cd SafeGG
dotnet run

# Build only
dotnet build

# EF Core migrations
dotnet ef migrations add <MigrationName>
dotnet ef database update
```

No test project in repo.

## Architecture

ASP.NET Core 8.0 MVC monolith. Business logic lives in controllers; the service layer is thin and only for cross-cutting concerns.

**Request flow:** Cookie auth middleware → Controller → EF Core (`SafeGGDbContext`) → SQL Server

**Auth:** Custom cookie auth (`CookieAuthenticationDefaults`). No ASP.NET Identity — custom `User` table with `PasswordHasher<User>`. Session expires 2h sliding. User ID stored as `ClaimTypes.NameIdentifier` (long). Controllers read it via `User.FindFirstValue(ClaimTypes.NameIdentifier)`.

**Database:** EF Core + SQL Server. Models in `SafeGG/Models/` are partially scaffold-generated (partial classes, XML doc comments). `SafeGGDbContext` in `SafeGG/Data/` holds all DbSets and Fluent API config. Raw SQL migration scripts in `SafeGG/Database/`. Financial operations (point settlement, auction close) use `IsolationLevel.Serializable` transactions.

**Services:**
- `EmailService` — MailKit SMTP. Config under `Email:` in `appsettings.json`.
- `CommentModerationService` — OpenAI Moderation API (`omni-moderation-latest`). API key from User Secrets (`OpenAI:ApiKey`) or `OPENAI_API_KEY` / `OpenAI__ApiKey` env var — never in appsettings. **Fail-closed**: blocks saves on API error or missing key. Toggle off for local dev via `OpenAI:ModerationEnabled = false` in appsettings. Multiple fields are concatenated into one API call via `CheckFieldsAsync`.
- `AuctionLifecycleService` — Scoped. Handles auction state transitions (Scheduled→Active→Completed) and deposit settlement. Injected into controllers and the background service.
- `AuctionBackgroundService` — Hosted service, calls `AuctionLifecycleService.SyncAllAsync()` every 30s. Controllers also call `SyncAuctionAsync(id)` on detail/bid page load for immediate sync.

## Key Domain Concepts

**Status strings (not enums)** — stored as `string` columns, compared by literal:
- `Item.ItemStatus`: `"OnSale"`, `"InTrade"`, `"Sold"`, `"Cancelled"`, `"Hidden"`
- `Item.SaleType`: `"Fixed"`, `"Auction"`
- `Auction.AuctionStatus`: `"Scheduled"`, `"Active"`, `"Completed"`, `"Cancelled"` — `"Completed"` covers both awarded (`WinnerId != null`) and failed (`WinnerId == null`). The previous `"Awarded"` / `"Failed"` values exist in the CLAUDE.md history but the code writes `"Completed"` for both outcomes.
- `AuctionParticipant.DepositStatus`: `"Frozen"`, `"Returned"`, `"Forfeited"`
- `Trade.TradeStatus`: `"Requested"`, `"Accepted"`, `"Delivering"`, `"PendingConfirmation"`, `"Completed"`, `"Cancelled"`
- `Trade.TradeType`: `"Fixed"`, `"Auction"`
- `PointTransaction.TransactionType`: `"Charge"`, `"Freeze"`, `"Return"`, `"Forfeit"`, `"Refund"`, `"AdminAdjust"`
- `PointChargeOrder.OrderStatus`: `"Pending"`, `"Completed"`, `"Failed"`, `"Cancelled"`, `"Refunded"`
- `Penalty.PenaltyStatus`: `"Active"`, `"Expired"`, `"Cancelled"`
- `Report.ReportStatus`: `"Received"`, `"UnderReview"`, `"Resolved"`, `"Rejected"`
- `User.Role`: `"User"`, `"Admin"`
- `User.UserStatus`: `"Active"`, `"Suspended"`, `"Withdrawn"`

**Trade lifecycle:** Fixed-price purchase → Trade created (`Requested`) → seller accepts → `Delivering` → buyer confirms → `Completed`. Auction win auto-creates Trade via `AuctionLifecycleService` starting at `"Accepted"` (seller consent is implicit in listing an auction).

**Points system:** `User` carries two balance fields: `AvailablePointBalance` (spendable) and `FrozenPointBalance` (locked for auction deposits). `PointTransaction` records every movement with before/after snapshots of both balances.

**Auction deposit:** `DepositAmount = DepositRate (%) × StartPrice`. Frozen from participant points on join, returned to losers on auction close, held for winner until trade `Completed` (returned automatically by `ReturnCompletedWinnerDepositsAsync` in next background sync).

**Auction auto-extend:** Bids placed when ≤ 10 minutes remain automatically extend `Auction.EndAt` by 10 minutes (constants `AutoExtendThresholdMinutes` / `AutoExtendMinutes` in `AuctionsController`).

**Soft delete:** `Item.DeletedAt` — items are never hard-deleted. All item queries must filter `DeletedAt == null`.

**Content moderation scope:** item comments, item listings (name + description), support inquiries (title + content), trade reports (reason + description). Checked via `CommentModerationService` before every DB write.

**Image fallback:** `ItemImageHelper.GetDefaultImagePath(category)` maps Korean `CategoryName` substrings to `/images/categories/*.png`. Used when `Item.ImagePath` is null.

**Merchant grades:** `MerchantGrade` table defines thresholds (`MinimumCompletedTrades`, `MinimumTradeAmount`). `User.MerchantGradeId` is a FK; grade promotion is manual or admin-driven (no automatic recalculation in background).

## Secrets & Config

- DB connection string: `appsettings.json` → `ConnectionStrings:DefaultConnection` (SQL Server at `hsr.doowon.ac.kr,14330`)
- OpenAI API key: User Secrets `OpenAI:ApiKey` or env var `OPENAI_API_KEY` / `OpenAI__ApiKey` — never in appsettings
- Email SMTP config: `appsettings.json` → `Email:`
- `SiteSettings:BaseUrl` used for email links

## ViewModels & Views

ViewModels in `SafeGG/ViewModels/` map controller data to views. Views in `SafeGG/Views/<ControllerName>/`. `ViewComponents/` has `MerchantRankingViewComponent` and `PopularItemsViewComponent` rendered in the shared layout.

`TempData["TradeError"]` / `TempData["TradeSuccess"]` pattern for cross-redirect flash messages.
