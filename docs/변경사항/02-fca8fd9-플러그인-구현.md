# Docker 모니터 플러그인 구현

커밋 `fca8fd9` (2026-11-14) · 첫 릴리스 `v0.0.1`의 바탕

SSH로 접속한 서버의 도커 컨테이너와 호스트 CPU·메모리·디스크를 한 창에서 보는 플러그인의 첫 구현입니다. 서버에는 아무것도 설치하지 않습니다.

![메인 화면 (실제 서버)](../images/monitor.png)

## 기능

| 영역 | 내용 |
|---|---|
| 컨테이너 표 | 이름·상태·상세·CPU(호스트 전체=100%, 사용 코어 수)·메모리·네트워크·디스크 I/O·이미지·포트. 상태 색, unhealthy 강조, CPU·메모리 80% 이상 강조 |
| 추이 그래프 | 호스트 CPU(사용률·iowait)·메모리, 컨테이너 CPU·메모리(전체 합계 + 선택한 컨테이너). 구간 5·10·30·60분 |
| 디스크 | 마운트별 사용률 막대(75% 주황, 90% 빨강) |
| 상태줄 | 호스트 요약, 조회 시간, **맺은 SSH 연결 수**(재사용 확인용) |
| 우클릭 | 로그 보기(최근 200줄), start·stop·restart(stop·restart는 확인) |

## 호스트 설정 팝업

![호스트 설정](../images/host-settings.png)

- 서버 목록 추가·삭제, `~/.ssh/config`의 `Host` 별칭 가져오기, 개인키 찾아보기
- [연결 시험]: 접속 후 `docker.sock` 접근과 Docker 버전까지 확인
- 키 인증만 지원, 서버 키는 `~/.ssh/known_hosts`에 있어야 함

## 동작 방식

- **SSH 연결 하나를 유지**(SSH.NET)하고 갱신·로그·조작은 그 연결에서 채널만 새로 엽니다. 끊기면 다음 갱신 때 한 번 다시 연결하고, 창을 닫으면 연결도 끊습니다.
- 컨테이너 정보는 `curl --unix-socket /var/run/docker.sock`으로 Docker Engine API를 부릅니다. `stats?one-shot=true` 덕분에 컨테이너 10여 개 조회가 0.3초 안팎입니다.
- 호스트 값은 `/proc/stat`·`/proc/meminfo`·`/proc/loadavg`·`df`에서 읽습니다.

## 시험

- 단위 시험(`tests/DockerMonitor.Tests`): `~/.ssh/config`·`known_hosts` 해석, API 응답 파싱, CPU 차이 계산, 설정 저장
- 화면 시험(`tests/DockerMonitor.UiTests`): 배치, 호스트 설정 팝업 검증·저장, 테마 7종, `DOCKER_MONITOR_LIVE_HOST`를 주면 실제 서버에서 연결 1회 재사용 확인
