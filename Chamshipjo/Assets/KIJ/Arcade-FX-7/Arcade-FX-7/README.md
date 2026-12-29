# Arcade FX

preview.html을 열면 설치 없이 속도와 배경을 바꾸거나 한 프레임씩 볼 수 있습니다.
모든 PNG에는 이펙트만 들어 있습니다. 게임에서는 보간을 끄고 30fps로 한 번 재생하세요.
좌표는 각 프레임 왼쪽 위에서 잰 픽셀 단위입니다. 마지막 빈 프레임에서 입자가 사라집니다.
GIF에는 미리보기용으로 반복 사이에 짧은 대기 시간이 있습니다.

| 파일 | 한 칸 | 기준점 | 프레임 | 사용법 |
| --- | --- | --- | --- | --- |
| clone-smoke-flight | 192×80 | 45,49 | 30 | 분신이 오른쪽 위로 날아가는 연기 전체 |
| clone-smoke | 96×80 | 64,40 | 12 | 크림색 연기 한 묶음 |
| glove-combo | 96×80 | 48,40 | 24 | 글러브 5연타 전체 |
| glove-tap-variants | 96×80 | 48,40 | 40 | 8프레임짜리 단타 5개. JSON의 jab-1 ~ jab-5 중 하나를 선택 |
| plunger-wave | 96×96 | 48,48 | 12 | 뚫어뻥이 닿는 순간 흰 원이 팽창 |
| gear-snap | 96×80 | 48,40 | 8 | 발사 방향이 오른쪽일 때, 접점에서 재생. 3번째 프레임이 부착 순간 |
| suit-smoke-flight | 192×80 | 45,49 | 30 | 작은 하늘색 입자로 만든 비행 궤적 전체 |
| suit-smoke | 96×80 | 64,40 | 12 | 하늘색 배기 입자 한 묶음 |
| fairy-grow | 112×112 | 56,56 | 16 | 손 중심에 맞추고 7번째 프레임에서 손을 최대로 키운 뒤 밀기 시작 |
| fairy-grow-variants | 112×112 | 56,56 | 64 | 16프레임씩 4종. grow-1 ~ grow-4 중 하나를 재생 |
| chalk-scatter | 192×144 | 96,72 | 36 | 야구배트 강타 4종. 한 줄에 9프레임씩 hit-1 ~ hit-4 중 하나를 재생 |

PNG와 같은 이름의 JSON에 Aseprite 형식의 프레임 좌표와 재생 시간이 들어 있습니다. 오른쪽 방향이 기본이며 왼쪽으로 갈 때는 좌우를 뒤집어 주세요.
단타는 0, 4, 8, 12, 16프레임에 한 번씩 시작합니다. 이미 5연타로 합친 glove-combo는 한 번만 실행하세요.
자유롭게 움직이는 캐릭터에는 비행 궤적 전체 대신 연기 한 묶음을 이동 중 2프레임마다 새로 만드세요. 이전 묶음은 생성한 자리에 남깁니다.
미리보기의 비행은 매 2프레임마다 오른쪽 12px, 위로 2px 이동했습니다.

## JavaScript

src/core는 pixelfx 실행 코드입니다. 출처는 https://github.com/patch-gg/pixelfx 이며 라이선스는 LICENSE에 있습니다.
src/fx/impacts에는 7가지 개별 이펙트가 있습니다. 조합형 연기와 연타 파일은 JSON의 meta.pixelfx.events에 각 시작 프레임, 위치, 시드를 기록했습니다.
아래 예시는 이 폴더 기준이며 seed를 바꾸면 단타의 파편 방향이 달라집니다.

```js
import { createFrame, clearFrame, createFx, composite } from './src/core/index.js';
import * as glove from './src/fx/impacts/glove-tap.js';

const frame = createFrame(96, 80);
const fx = createFx(glove, {x: 48, y: 40, seed: 7});
const rgba = new Uint8ClampedArray(96 * 80 * 4);

// 30fps에서 호출하고 fx.done()이 참이 되면 제거합니다.
function renderFrame() {
  clearFrame(frame);
  fx.draw(frame);
  composite(frame, rgba, null);
  fx.update(1/30);
  return rgba;
}
```

## 요정손 무작위 재생

06-fairy-grow의 fairy-grow-variants.png와 JSON은 16프레임씩 4개 동작입니다. 손의 중심은 (56, 56), 최대 크기는 각 동작의 7번째 프레임입니다.
한 번 시전할 때 grow-1(0~15), grow-2(16~31), grow-3(32~47), grow-4(48~63) 중 하나를 고릅니다.
GIF는 비교하기 위해 순서대로 보여주며, preview.html은 직전 동작을 제외하고 다른 동작을 무작위로 고릅니다.
기본 동작 하나만 필요하면 fairy-grow.png와 짝이 되는 JSON을 사용하세요.

JavaScript에서 시전할 때마다 아래 함수를 한 번 호출하세요. 이펙트가 끝날 때까지 같은 인스턴스를 사용합니다.

```js
import { spawnFairy } from './src/fairy-random.js';
const fx = spawnFairy({x: 56, y: 56});
```

스프라이트 시트를 직접 재생하는 경우 같은 모듈의 nextFairyVariant().tag로 무작위 동작 이름을 받을 수 있습니다.
