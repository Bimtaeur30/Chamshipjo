# 만점의 요정 타이틀

씬은 `Assets/KIJ/PencilTitle/PencilTitle.unity`입니다. 같은 폴더의 이미지 6종은 16 PPU 및 Point 필터를 사용합니다.

## 요정과 손

내장 이미지 생성 도구로 만든 `Cast.png`에는 표정 두 가지, 상의, 팔, 날개 두 종류, 장화, 신발 밑창이 있습니다. `FairyPuppet.cs`에서 각 부위의 움직임을 합친 다음 한 층은 8방향, 다음 층은 4방향으로 외곽선을 확장합니다. 실시간으로 픽셀을 읽으므로 이 텍스처의 Read/Write 설정은 켜 두세요.

손은 `Grip.png` 하나를 사용합니다. `GripThumb.cs`가 엄지 부분만 연필 앞에 다시 그립니다. `Pencil.png`는 심부터 지우개까지 한 직선에 맞춰 그린 가로 스프라이트입니다.

## 배경과 글자

`Desk.png`의 시험지에는 Mona12TextKR, 흰색 `Logo.png`에는 DNFBitBitv2를 사용했습니다. 청록색 안내판은 `Continue.png`이고 안내 문구는 Unity에서 Galmuri11-Bold로 표시합니다.

## Cast.png 생성 프롬프트

Make a cutout animation parts atlas on a TRANSPARENT background. Use ONLY the brown-haired flying fairy in the LOWER ROW of the reference. Keep exactly this lovable chunky 16-bit pixel art style, thick dark chocolate outlines, large visible pixel squares, flat shades, chibi proportions and the same color palette. No student, no pencil, no large human hand. Repaint as a sprite sheet of detached components, NOT assembled characters, each component entirely isolated with clear transparent gaps. Square canvas. 
TOP HALF: two large standalone floating HEADS ONLY in a row, including full hat and hair, no neck, no wings, no bodies. The same exact character in two expressions. Rich deep red floppy witch hat with orange gold square buckle, chestnut brown curls, peach face, pointed elf ears. Left head squeezed-shut > < eyes and wide open shouting mouth like lower left of reference, right head simple black dot eyes open and startled O mouth like lower right. FRONT VIEW. 
BOTTOM HALF has two rows. MIDDLE ROW: exactly three separated components, left to right: 1. the isolated red tunic torso with gold trim and brown belt & square gold buckle, no limbs or head, 2. a single peach cartoon outstretched arm with open splayed hand, horizontal shoulder on left, fingertips to the right, 3. a single horizontal mint green translucent dragonfly wing with a dark teal pixel outline tapering to a thin root on left with rounded outer tip at right.
BOTTOM ROW: exactly three separated components, 1. large chunky brown BOOT SOLE seen from below, facing directly at viewer with toe up, dark horizontal tread marks as in reference lower left, 2. side view of the same short brown boot with gold buckle and leg stub pointing straight up as in the reference lower right, 3. a small extra single green dragonfly wing with root on the left, rounded tip on right. Transparent padding between ALL the parts, do not touch or overlap. Sharp pixel art, no labels, no outlines around cells, no shadows, no captions, no borders, no extra objects.

## Grip.png 생성 프롬프트

Edit this sprite for a 2D game rig to show just the right hand in the exact same pencil holding gesture with the pencil REMOVED. Keep a pinched closed writing grip, the thumb pad meeting the curled index finger on the left. No gap between thumb and fingers. Maintain the whole curled hand, wrist and forearm exiting off top right. Redraw what was hidden by the pencil in natural peach skin. Absolutely no pencil, no yellow, no red eraser, no object in hand, just the gripping hand in same pose. Simplify into a cute chunky 16-bit pixel sprite with completely smooth featureless rounded peach fingertips. REMOVE ALL NAILS and nail lines, absolutely no highlights on thumb or fingertips, the thumb and fingers must be plain flat peach color, 2 tone flat coral shadows under the curled fingers only. Use the same blocky low resolution retro pixel art, thick dark brown pixel-stepped outline, pale peach hand with simple flat color shading. Single asset centered, transparent background, no other body parts. Keep the orientation, bare arm running diagonally up and out through the upper right corner of the picture, full uninterrupted wrist extending to the image boundary, fist in the middle left. Portrait of a hand only.
