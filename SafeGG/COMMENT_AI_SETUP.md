# SafeGG 사용자 작성 콘텐츠 AI 검열 설정

## 적용 범위
- 상품 댓글 등록
- 대댓글 등록
- 댓글 / 대댓글 수정
- 상품 게시글 등록: 상품명 + 상세 설명
- 상품 게시글 수정: 상품명 + 상세 설명
- 경매 상품 등록: 상품명 + 상세 설명 (상품 등록 흐름을 공통 사용)
- 1:1 문의 등록: 제목 + 내용
- 거래 신고 등록: 신고 사유 + 상세 설명

사용자가 작성한 텍스트는 DB 저장 직전에 OpenAI Moderation API로 검사합니다.
부적절한 것으로 판정되면 DB에 저장하지 않습니다.
검열 API가 실패하거나 API Key가 설정되지 않은 경우에도 우회 저장하지 않습니다.
여러 입력 필드는 `CheckFieldsAsync`에서 하나의 문자열로 묶어 1회 요청하므로 제목/설명마다 API를 따로 호출하지 않습니다.

## 1. API Key 설정 (권장: Visual Studio User Secrets)
이 프로젝트는 이미 UserSecretsId가 설정되어 있습니다.

Visual Studio에서 SafeGG 프로젝트를 우클릭한 뒤 **사용자 암호 관리(Manage User Secrets)** 를 열고 아래처럼 설정합니다.

```json
{
  "OpenAI": {
    "ApiKey": "여기에_본인의_OpenAI_API_Key"
  }
}
```

또는 프로젝트 폴더의 터미널에서:

```powershell
dotnet user-secrets set "OpenAI:ApiKey" "여기에_본인의_OpenAI_API_Key"
```

API Key를 appsettings.json이나 Git에 직접 넣지 마세요.

## 2. 환경 변수 방식
운영 서버에서는 다음 환경 변수로도 설정할 수 있습니다.

```text
OPENAI_API_KEY=여기에_API_Key
```

ASP.NET Core 설정 방식으로는 다음도 사용할 수 있습니다.

```text
OpenAI__ApiKey=여기에_API_Key
```

## 3. 현재 설정
`appsettings.json`

```json
"OpenAI": {
  "ModerationEnabled": true,
  "ModerationModel": "omni-moderation-latest",
  "ModerationEndpoint": "https://api.openai.com/v1/moderations"
}
```

테스트 중 AI 검열을 임시로 끄려면 `ModerationEnabled`를 false로 변경할 수 있습니다.
실서비스에서는 true 사용을 권장합니다.

## 동작 순서
1. 사용자가 댓글, 상품 게시글, 문의, 신고 내용을 작성 또는 수정
2. 서버에서 필수값/권한/파일 형식 등 기존 검증 수행
3. `CommentModerationService`가 OpenAI `/v1/moderations` 호출
4. 통과 -> 각 대상 테이블에 저장/수정
5. 차단 -> DB 저장 없이 기존 입력 화면으로 복귀하고 오류 메시지 출력
6. API 오류/타임아웃/API Key 누락 -> 저장 차단
