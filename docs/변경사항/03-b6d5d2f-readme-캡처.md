# README 화면 캡처, ui-test.ps1 한글 깨짐 수정

커밋 `b6d5d2f` (2026-11-14)

- README에 메인 화면(`docs/images/monitor.png`)과 호스트 설정 팝업(`docs/images/host-settings.png`) 캡처를 넣었습니다.
- `scripts/ui-test.ps1`을 Windows PowerShell에서 돌리면 `dotnet build` 출력(빌드했습니다·경고 0개·오류 0개)이 깨져 에러처럼 보였습니다. `dotnet`은 UTF-8로 쓰는데 콘솔이 CP949로 읽었기 때문입니다. 스크립트 앞에서 `[Console]::OutputEncoding`을 UTF-8로 맞췄습니다.

기능 변화는 없습니다.
