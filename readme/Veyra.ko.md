# PS5 디아블로 IV와 Veyra 연결

Veyra에서 PS5 게임 영상을 전체 화면으로 띄우면 D4Companion이 Windows에 보이는 화면을 읽어 장비 옵션 옆에 색상 표시를 그립니다. Veyra에 플러그인을 설치하거나 PS5를 별도로 연결할 필요는 없습니다.

## 시작하기

1. 압축 파일을 받았다면 새 폴더에 전부 풀고 `D4Companion.exe`를 실행합니다. Windows용 .NET 10 Desktop Runtime이 필요합니다.
2. 이 패치의 실행용 패키지에는 아래 설정이 적용되어 있습니다. 소스에서 직접 빌드했다면 **Settings**에서 **Veyra Capture**를 켜고 **System preset**에서 `2160p_Veyra`를 선택합니다. **Affixes**에서 옵션 언어를 **Korean**으로 맞춥니다.
3. **Affixes → Gear Affix Presets**에서 사용할 프리셋을 선택합니다. 소환 강령용 패키지에는 **소환 강령 - 육성**, **소환 강령 - 엔드게임**, 빈 **Veyra** 필터가 들어 있습니다. 소환 강령 프리셋의 초록색은 핵심 옵션, 하늘색은 보조 옵션, 빨간색은 해당 부위에 등록하지 않은 옵션입니다.
4. **Affixes**의 언어 선택 왼쪽에 있는 전원 아이콘을 확인합니다. 회색으로 깜박이면 한 번 눌러 빨간색으로 켭니다. **Veyra Capture**가 켜져 있으면 다음 실행 시 마지막 전원 상태를 복원합니다. Veyra의 인벤토리에서 패드로 장비를 선택합니다.

## 시즌 16 소환 강령 프리셋

Seroc Ifkre의 [Maxroll 소환 강령 공략](https://maxroll.gg/d4/build-guides/minion-necromancer-guide)에 연결된 [장비 플래너](https://maxroll.gg/d4/planner/iy14dd03#3)에서 2026년 12월 12일 버전의 70레벨 세팅을 가져왔습니다.

1. [초반](../downloads/affixpresets/Maxroll-S16-Minions/Maxroll-S16-Minions-Starter-koKR.json), [중반](../downloads/affixpresets/Maxroll-S16-Minions/Maxroll-S16-Minions-Midgame-koKR.json), [엔드게임](../downloads/affixpresets/Maxroll-S16-Minions/Maxroll-S16-Minions-Endgame-koKR.json) 중 원하는 단계의 JSON 파일을 준비합니다.
2. **Affixes**에서 사이트 선택란 오른쪽 **Import preset** 버튼을 누르고 **Local** 탭에서 파일을 불러옵니다.
3. **Done**을 누르고 **Gear Affix Presets** 목록에서 해당 단계를 선택합니다.

이 세 프리셋에서 초록색은 플래너에 등록된 옵션을 뜻합니다. 부적과 인장은 컴패니언의 Maxroll 가져오기 기능에서 지원하지 않아 제외했습니다.

### 나중에 쓸 장비 표시

**Affixes**에서 현재 프리셋을 초반이나 중반으로 두고, 가져오기 버튼 아래의 **★ 보관 추천**에서 엔드게임을 선택합니다. Veyra에서 장비 설명을 열면 현재 프리셋의 점은 그대로 유지됩니다. 다음 중 하나에 해당하면 설명 옆에 보라색 별과 **보관 추천**이 표시됩니다.

- 보관 대상으로 지정한 고유 장비의 고유 효과를 인식한 경우
- 일반 장비에서 해당 부위의 추천 옵션이 서로 다른 세 종류 이상인 경우. 상급 옵션도 포함하고, 위상과 담금질 옵션은 제외합니다.

**끄기**로 해제할 수 있습니다. 보관 대상과 현재 프리셋이 같거나 여러 빌드를 동시에 표시할 때는 별이 뜨지 않습니다. 아이템 위력 필터도 적용됩니다. 표시만 제공하며 게임에서 장비를 잠그거나 이동하지 않습니다.

## 화면과 인식 설정

- 다른 창을 클릭해도 Veyra 화면이 보이면 옵션을 계속 읽습니다. 다른 창이 겹치면 가려진 부분은 읽지 않고 표시도 그리지 않습니다. 장비 설명과 하단의 패드 버튼 안내가 보이게 두세요. Veyra를 최소화하거나 전부 가리면 일시 정지하고 다시 보이면 재개합니다.
- `2160p_Veyra`는 Veyra 2.2.5의 3840×2160 전체 화면과 한국어 PS5 장비 설명으로 조정했습니다. 기존 `2160p_SSF` 이미지에 밝기 기준 75, 툴팁 너비 750을 사용합니다. 다른 해상도, HDR, 글꼴 크기에서는 인식률이 달라질 수 있습니다.
- 한국어 장비 부위를 읽지 못하면 아이템 위력과 부위가 있는 부분만 다른 밝기 기준으로 다시 읽습니다. 이때 옵션 위치를 찾는 밝기 기준은 그대로 유지합니다.
- 두 장비를 비교할 때는 아래쪽에 버튼 안내가 있는 선택 장비에 점이 표시됩니다. 왼쪽에 함께 나온 장착 장비를 확인하려면 캐릭터의 해당 부위를 직접 선택하세요.
- Veyra에서 오버레이 아이콘을 숨기면 마우스를 화면 모서리에 오래 두어도 전원 상태가 바뀌지 않습니다.
- Veyra 창에서는 마우스 위치와 관계없이 화면 전체를 검색합니다. **Controller Mode**를 따로 켤 필요가 없습니다. 버튼 이미지를 이미 지정했다면 그 선택을 우선합니다. 장착한 장비가 인식되지 않으면 **Controller Mode** 옆 톱니바퀴에서 □ 이미지가 포함되어 있는지 확인합니다.
- 창 인식 여부는 `Logging/Diablo4Companion.log`의 `Veyra window detected`와 해상도로 확인할 수 있습니다. Windows 배율은 유지해도 됩니다. 다른 창이 게임을 덮거나 Veyra 메뉴가 장비 설명을 가리면 인식이 어려울 수 있습니다.
- Veyra의 게임 종류는 자동으로 구분하지 않습니다. 다른 영상이나 게임을 볼 때는 오버레이 또는 **Veyra Capture**를 끄세요. 이 설정은 Veyra의 프레임 생성 및 영상 프리셋을 변경하지 않습니다.

## 소스에서 확인하기

```powershell
dotnet build D4Companion.sln -c Release
dotnet test D4Companion.Tests -c Release --filter 'FullyQualifiedName~VeyraTests&FullyQualifiedName!~LiveVeyraWindow'
```

실제 창 테스트는 Veyra를 앞에 띄운 상태에서 `dotnet test D4Companion.Tests -c Release --filter 'FullyQualifiedName=D4Companion.Tests.VeyraTests.LiveVeyraWindow'`로 별도 실행합니다. 이 테스트는 화면을 파일로 저장하지 않습니다.
