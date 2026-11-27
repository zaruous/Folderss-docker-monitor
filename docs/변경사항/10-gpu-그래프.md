# NVIDIA GPU 사용률·메모리 추이 그래프

릴리스 `v0.0.3` (2026-11-28) · podman 모니터 PR #3을 옮긴 것

- 갱신 스크립트에 `nvidia-smi --query-gpu=index,name,utilization.gpu,memory.used,memory.total --format=csv,noheader,nounits` 구획(`@@GPU@@`)을 더했습니다.
  - 서버에 `nvidia-smi`가 없으면 구획이 없고 GPU 카드도 숨깁니다.
  - 드라이버 문제로 `nvidia-smi`가 멈출 수 있어 `timeout 5`로 자릅니다(갱신 전체가 막히지 않게).
  - 실패하면 갱신은 그대로 되고 상태줄에 `⚠ GPU 정보를 읽지 못했습니다: …`가 붙습니다. 이를 위해 상태줄 경고(`@@WARN@@`)를 새로 넣었습니다.
- 오른쪽 열: GPU가 있으면 위 GPU 그래프 / 아래 디스크, 없으면 디스크만. GPU가 여럿이면 `GPU0 사용률`·`GPU0 메모리`처럼 GPU마다 선 두 개.
- 상태줄 요약에 GPU 사용률·메모리, 그래프 툴팁에 GPU 이름.
- 범위: NVIDIA만, 호스트 전체 기준(컨테이너별 GPU 사용량 아님), GPU 알림 없음.
- 시험: 파싱(`[N/A]`, 쉼표 들어간 이름, 오류 문구 줄)·이력·경고, 갱신 스크립트의 GPU 부분을 가짜 `nvidia-smi`로 실제 `sh`에서 실행(정상·실패·없음). 화면 시험 예시 데이터에 GPU 하나.
- 실제 NVIDIA 서버에서는 확인하지 않았습니다.
