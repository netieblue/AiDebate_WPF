# AiDebate

ChatGPT와 Gemini가 주어진 주제로 다대다 토론을 펼치고, Claude가 최종 결론을 내리는 WPF 데스크톱 애플리케이션입니다.

## 개요

사용자가 토론 주제와 라운드 수를 입력하면, ChatGPT와 Gemini가 서로의 이전 답변을 참고하며 라운드마다 반론을 이어갑니다. 모든 라운드가 끝나면 Claude가 양측 주장을 분석하여 최종 요약과 결론을 제시합니다.

```
[사용자 입력] → Round 1 → Round 2 → ... → [Claude 최종 결론]
                ChatGPT ↔ Gemini (병렬 호출, 상대방 이전 답변 참고)
```

## 주요 기능

- **다라운드 AI 토론** — ChatGPT와 Gemini가 번갈아 반론하며 지정한 라운드 수만큼 토론 진행
- **병렬 API 호출** — 각 라운드에서 두 AI를 동시에 호출하여 대기 시간 최소화
- **Fault Tolerance** — 한 AI가 오류 발생 시 나머지 AI로 토론 계속, 둘 다 실패 시에만 중단
- **Claude 결론 요약** — 전체 라운드 내용을 바탕으로 Claude가 중립적 최종 결론 작성
- **실시간 상태 표시** — 라운드별 진행 상황, 로딩 인디케이터, 오류 배지 실시간 반영
- **토론 취소** — 진행 중 언제든 취소 가능 (CancellationToken 연동)

## 기술 스택

| 분류 | 사용 기술 |
|------|-----------|
| 플랫폼 | .NET 10, WPF |
| 아키텍처 | MVVM (CommunityToolkit.Mvvm 8.4) |
| AI — ChatGPT | OpenAI SDK 2.1 (`gpt-4o-mini`) |
| AI — Gemini | Mscc.GenerativeAI 3.1 (`gemini-2.5-flash`) |
| AI — Claude | Anthropic REST API (`claude-opus-4-5`) |
| DI / 설정 | Microsoft.Extensions.DependencyInjection, Configuration.Json |
| HTTP | Microsoft.Extensions.Http |

## 프로젝트 구조

```
AiDebate/
├── Models/
│   ├── AiRole.cs            # ChatGpt / Gemini / Claude 열거형
│   ├── DebateRound.cs       # 라운드별 응답·오류 데이터
│   └── DebateSession.cs     # 전체 세션 (질문, 라운드 목록, Claude 요약)
├── Services/
│   ├── Interfaces/          # IChatGptService, IGeminiService, IClaudeService, IDebateService
│   ├── ChatGptService.cs    # OpenAI SDK 래퍼
│   ├── GeminiService.cs     # Mscc.GenerativeAI 래퍼
│   ├── ClaudeService.cs     # Anthropic REST API 래퍼
│   └── DebateService.cs     # 라운드 오케스트레이션 (병렬 호출, Fault Tolerance)
├── ViewModels/
│   ├── Base/ViewModelBase.cs
│   ├── MainViewModel.cs     # 토론 시작/취소, 상태 바인딩
│   ├── AiPanelViewModel.cs  # AI 패널별 로딩·오류·라운드 목록
│   └── DebateRoundViewModel.cs
├── Views/Controls/
│   ├── AiPanel.xaml         # ChatGPT / Gemini 패널 공용 컨트롤
│   └── RoundEntry.xaml      # 라운드별 답변 표시
├── Converters/              # BoolToVisibility 등 XAML 변환기
├── Helpers/AppSettings.cs   # appsettings.json 바인딩
└── MainWindow.xaml          # 레이아웃 루트
```

## 시작하기

### 사전 요구사항

- Windows 10 이상
- .NET 10 SDK
- OpenAI, Google AI Studio, Anthropic API 키

### 설정

`appsettings.json`에 API 키를 입력합니다.

```json
{
  "OpenAiApiKey": "sk-proj-...",
  "GeminiApiKey": "AIzaSy...",
  "AnthropicKey": "sk-ant-api03-...",
  "OpenAiModel":  "gpt-4o-mini",
  "GeminiModel":  "gemini-2.5-flash",
  "ClaudeModel":  "claude-opus-4-5"
}
```

> **주의:** `appsettings.json`을 `.gitignore`에 추가하여 API 키가 저장소에 노출되지 않도록 하세요.

### 빌드 및 실행

```bash
dotnet build
dotnet run
```

또는 Visual Studio에서 `AiDebate.sln`을 열고 실행합니다.

## 동작 흐름

1. 토론 주제와 라운드 수 입력 후 **토론 시작** 클릭
2. 각 라운드마다 ChatGPT와 Gemini가 병렬로 호출되며, 각자 상대의 직전 답변을 컨텍스트로 받음
3. 패널에 라운드별 답변이 실시간으로 표시되고, 오류 발생 시 해당 AI에 "토론 제외됨" 배지 표시
4. 모든 라운드 완료 후 Claude가 전체 내용을 분석하여 최종 결론 출력

## 스크린샷

> _(스크린샷 추가 예정)_

## 라이선스

MIT
