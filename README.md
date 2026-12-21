# SafeGG

게임 디지털 자산(아이템 등)을 안전하게 거래하기 위한 중개 플랫폼입니다. ASP.NET Core 8 MVC로 만든 팀 프로젝트입니다.

## 담당

경매와 포인트 정산 백엔드, 전체 화면 디자인과 프론트엔드, AI API(댓글 검수) 연동을 맡았습니다.

## 주요 기능

- 고정가 판매와 경매 (입찰, 종료 임박 시 자동 연장, 보증금 동결/반환)
- 거래 진행 단계 관리 (요청, 수락, 배송, 구매 확정, 완료)
- 포인트 충전과 정산 (잔액과 동결 잔액 분리, 모든 변동 이력 기록)
- 거래 기반 신고와 증거 이미지 첨부, 분쟁 처리
- 댓글 AI 검수 (OpenAI Moderation API)
- 공지, 랭킹, 문의, 이메일 알림

## 구조

- ASP.NET Core 8 MVC, EF Core, SQL Server
- 쿠키 인증, `PasswordHasher` 기반 비밀번호 해시
- 포인트 정산과 경매 종료는 `Serializable` 트랜잭션으로 처리
- 경매 상태 전환은 백그라운드 서비스가 30초마다 동기화

```
SafeGG/
  Controllers/   Items, Auctions, Trades, Disputes, Reports, MyPage ...
  Services/      AuctionLifecycle, AuctionBackground, CommentModeration, Email
  Models/        EF Core 모델
  Database/      SQL 스크립트
```

## 실행

```powershell
cd SafeGG
dotnet ef database update
dotnet run
```

`appsettings.json`(DB 연결, 이메일)과 OpenAI API 키(User Secrets 또는 환경 변수 `OPENAI_API_KEY`)는 저장소에 포함되어 있지 않아 직접 설정해야 합니다.

## 기술 스택

C#, ASP.NET Core 8 MVC, Entity Framework Core, SQL Server, MailKit
