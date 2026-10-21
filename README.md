# Folderss 플러그인 템플릿

[Folderss](https://github.com/zaruous/Folderss) 파일 관리자의 플러그인을 바로 만들 수 있는 기본 틀입니다.
이 저장소를 복사해 이름만 바꾸고 빌드하면, Folderss에 등록할 수 있는 플러그인 zip이 만들어집니다.

```
빌드 결과: src/MyPlugin/bin/Debug/net8.0-windows/MyPlugin.zip
├── plugin.json     ← 메뉴 이름, 진입점 정보
└── MyPlugin.dll    ← 플러그인 코드
```

Folderss에서 `⋯ 메뉴 > 플러그인 > My Plugin`을 누르면 플러그인 화면이 팝업 창으로 뜹니다.

---

## 요구 사항

| 항목 | 내용 |
|---|---|
| OS | Windows 10/11 (실행). 컴파일은 Linux·macOS에서도 됩니다 |
| SDK | [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) |
| Folderss | 플러그인 기능이 들어간 버전 (계약 1.0.0) |
| IDE (선택) | Visual Studio 2022 또는 VS Code + C# Dev Kit |

---

## 빠른 시작 (5분)

### 1. 저장소 복사

GitHub에서 **Use this template**를 누르거나, 직접 복제합니다.

```powershell
git clone https://github.com/zaruous/FolderssPLuginTemplate.git MyFolderssPlugin
cd MyFolderssPlugin
```

### 2. 이름 바꾸기

처음에는 **`plugin.json`의 `id`와 `name`만** 바꿔도 동작합니다.

```json
{
  "id": "yourname.my-plugin",
  "name": "My Plugin",
  ...
}
```

| 키 | 바꿀 값 | 규칙 |
|---|---|---|
| `id` | 예: `hong.order-form` | 영문·숫자로 시작, 영문·숫자·`.`·`_`·`-`만, 최대 64자. 다른 플러그인과 겹치면 안 되고, **배포한 뒤에는 바꾸지 마세요**(설정이 이어지지 않음) |
| `name` | 예: `주문서` | `⋯ 메뉴 > 플러그인`에 보이는 메뉴 이름이자 팝업 창 제목 |

프로젝트·클래스 이름까지 바꾸려면 [이름 전체 바꾸기](#이름-전체-바꾸기)를 보세요.

### 3. 빌드

```powershell
dotnet build
```

마지막 줄 근처에 zip 경로가 나옵니다.

```
Folderss 플러그인: bin/Debug/net8.0-windows/MyPlugin.zip
```

### 4. Folderss에 등록하고 실행

1. Folderss에서 `⋯ 메뉴 > 설정 > 플러그인 > 플러그인 찾기…`를 누릅니다.
2. 3단계의 `MyPlugin.zip`을 고르고, 권한 경고를 확인한 뒤 `예`를 누릅니다.
3. `⋯ 메뉴 > 플러그인 > My Plugin`을 누르면 "My Plugin" 타이틀이 있는 팝업이 뜹니다.

### 5. 코드를 고친 뒤

1. `dotnet build`
2. `플러그인 찾기…`로 같은 zip을 다시 등록합니다(같은 `id`라 교체됩니다).
3. **Folderss를 재시작합니다.** 한 번 로드한 플러그인 DLL은 종료할 때까지 내릴 수 없어서, 재시작해야 새 버전이 로드됩니다.

화면을 확인하거나 중단점을 걸 때마다 이 과정을 거칠 필요는 없습니다. Folderss 없이 플러그인을 띄우는 시험 호스트가 들어 있습니다([화면 시험과 디버깅](#화면-시험과-디버깅)).

---

## 폴더 구조

```
.
├── FolderssPluginTemplate.sln
├── LICENSE                      ← MIT
├── .github/workflows/build.yml  ← 빌드·릴리스 자동화
├── src/
│   └── MyPlugin/
│       ├── MyPlugin.csproj      ← 빌드하면 zip까지 만든다 (PackPlugin 타깃)
│       ├── plugin.json          ← 플러그인 정보
│       └── MyPlugin.cs          ← 진입점 (IFolderssPlugin 구현)
├── tests/
│   └── MyPlugin.UiTests/        ← 화면 시험·디버깅용 시험 호스트 (Folderss 없이 플러그인을 띄움)
│       ├── MyPluginHeadlessTests.cs ← 시험 예시. 화면을 바꾸면 여기를 고친다
│       ├── Headless/            ← 시험 호스트 (zip 로드, 시험용 IPluginManager, 화면 조작·캡처)
│       └── Themes/              ← Folderss 테마 사본 (색 7종 + 컨트롤 스타일)
├── scripts/
│   └── ui-test.ps1              ← 화면 시험을 숨은 데스크톱에서 실행
└── contract/
    └── Folderss.PluginContract/ ← Folderss 계약(인터페이스) 사본. 컴파일용이며 zip에 넣지 않음
        ├── Folderss.PluginContract.csproj
        └── PluginContracts.cs
```

**여러분이 고칠 곳은 `src/MyPlugin/`과, 화면을 바꿀 때 함께 고치는 `tests/MyPlugin.UiTests/MyPluginHeadlessTests.cs`입니다.** `contract/`는 Folderss가 계약을 갱신할 때만 교체합니다([계약 사본 관리](#계약-사본-관리)).

---

## 플러그인이 동작하는 방식

| 시점 | 일어나는 일 |
|---|---|
| 등록 | Folderss가 `plugin.json`을 검사하고 zip을 `%LOCALAPPDATA%\Folderss\plugins\<id>.zip`으로 복사합니다. 코드는 실행되지 않습니다 |
| `⋯ 메뉴 > 플러그인` 열기 | `plugin.json`의 `name`으로 메뉴를 만듭니다. 코드는 실행되지 않습니다 |
| **처음 실행** | zip 해제 → DLL 로드 → `Initialize(manager)` → `CreateView()` → 팝업 |
| 다시 실행 | `CreateView()` → 새 팝업 (창이 하나 더 뜹니다) |

```csharp
public sealed class MyPlugin : IFolderssPlugin
{
    public void Initialize(IPluginManager manager) { ... }   // 처음 한 번
    public FrameworkElement CreateView() { ... }             // 실행할 때마다, 매번 새 요소를 돌려줌
}
```

팝업 창은 Folderss가 만듭니다. 제목은 `name`, 크기는 900×600이고 비모달입니다. 배경·글자색·글꼴은 현재 테마를 따릅니다.

---

## 자주 쓰는 기능

`Initialize`에서 받은 `IPluginManager`로 본체 기능을 씁니다.

### 플러그인 설정 저장·읽기

```csharp
_manager.SetSetting("lastOrderNo", "A-0001");      // 바로 파일에 저장. 실패하면 예외
var last = _manager.GetSetting("lastOrderNo");      // 없으면 null
```

저장 위치는 `%LOCALAPPDATA%\Folderss\plugin-data\<id>\settings.json`입니다. 파일을 직접 쓰려면 `_manager.DataDirectory` 폴더를 쓰세요.

### 본체 설정 읽기 (읽기 전용)

```csharp
string theme;
_manager.GetAppSettings().TryGetValue("theme", out theme);   // "Black", "Light", ...
```

키 목록: `theme`, `git.*`, `diff.*`, `console.*`. 전체 목록은 `contract/Folderss.PluginContract/PluginContracts.cs`의 `GetAppSettings` 주석에 있습니다. 다른 플러그인의 설정은 들어 있지 않습니다.

### 폴더 패널 넣기

```csharp
var panel = _manager.CreateFolderPanel(@"C:\work");
root.Children.Add(panel.View);
panel.PathChanged += (s, e) => title.Text = panel.CurrentPath;
```

파일을 더블클릭하면 Folderss 메인 창의 뷰어 탭에서 열립니다.

### 설정 창에 탭 추가

`src/MyPlugin/MySettingsPage.cs`를 새로 만듭니다.

```csharp
using Folderss.Plugins;
using System.Windows;
using System.Windows.Controls;

namespace MyPlugin
{
    public sealed class MySettingsPage : IPluginSettingsPage
    {
        private readonly IPluginManager _manager;
        private TextBox _greeting;

        public MySettingsPage(IPluginManager manager) { _manager = manager; }

        public string Title { get { return "My Plugin"; } }

        public FrameworkElement CreateView()          // 설정 창을 열 때마다 새로 만든다
        {
            _greeting = new TextBox { Text = _manager.GetSetting("greeting") ?? "" };
            return _greeting;
        }

        public void Save()                            // 설정 창 [저장]을 누를 때
        {
            _manager.SetSetting("greeting", _greeting.Text);
        }
    }
}
```

그런 다음 두 곳을 고칩니다.
- `MyPlugin.cs`의 `Initialize`에 있는 `manager.AddSettingsPage(...)` 주석을 풉니다.
- `plugin.json`의 `"hasSettings"`를 `true`로 바꿉니다. 그러면 플러그인을 실행하기 전에도 설정 창에 안내 탭이 보입니다.

설정 탭은 **플러그인을 한 번 실행한 뒤** 설정 창을 열어야 나타납니다. 플러그인은 사용자가 메뉴에서 실행할 때만 로드되기 때문입니다.

### 테마 색 맞추기

색을 고정값으로 넣지 말고 Folderss 테마 리소스 키에 연결하세요.

```csharp
grid.SetResourceReference(Control.BackgroundProperty, "PanelBackground");
grid.SetResourceReference(Control.ForegroundProperty, "PrimaryText");
```

| 용도 | 키 |
|---|---|
| 배경 | `WindowBackground`, `PanelBackground`, `SurfaceBackground`, `ControlBackground` |
| 글자 | `PrimaryText`, `SecondaryText`, `DisabledTextBrush` |
| 테두리·강조·선택 | `BorderBrush`, `AccentBrush`, `AccentHoverBrush`, `SelectionBrush`, `RowHoverBrush` |
| 마우스 상태 | `ControlHoverBrush`, `ControlPressedBrush` |
| 글꼴 | `AppFontFamily` |

`DataGrid`는 Folderss 테마에 스타일이 없어서, 연결하지 않으면 어두운 테마에서도 흰 배경으로 나옵니다.

---

## 꼭 지켜야 할 것

플러그인은 Folderss와 **같은 프로세스**에서 실행됩니다. 플러그인이 잘못하면 Folderss 전체가 종료될 수 있습니다.

| 하지 마세요 | 이유 / 대신 |
|---|---|
| `Task.Run`, `Thread`, 타이머 안에서 예외를 던진 채 두기 | **Folderss가 종료됩니다.** 반드시 `try/catch`로 감싸세요. `async void` 이벤트 처리기도 마찬가지입니다 |
| `Application.Current.Shutdown()`, `Environment.Exit()` | Folderss가 종료됩니다(막을 수 없음). 원인은 로그에 남고, 다음 시작 때 사용자에게 알려집니다 |
| `CreateView()`에서 같은 요소를 다시 돌려주기 | WPF 예외가 납니다. 매번 새로 만드세요 |
| `PluginDirectory`(압축을 푼 폴더)에 파일 쓰기 | zip을 교체하면 새 폴더에 풀려서 쓴 파일이 사라집니다. 쓰기는 `DataDirectory`에 하세요 |
| Folderss 본체 DLL(`Folderss.exe`) 참조 | 본체가 바뀌면 깨집니다. `Folderss.Plugins` 인터페이스만 쓰세요 |

UI 스레드에서 난 예외와 `Initialize`/`CreateView`의 예외는 Folderss가 잡아서 메시지로 보여 주고 계속 실행합니다.
팝업을 코드로 닫으려면 `Window.GetWindow(view)?.Close()`를 쓰세요.

플러그인은 사용자 권한으로 파일을 읽고 쓰고 프로그램을 실행할 수 있습니다. 사용자는 등록할 때 이 경고를 봅니다. 필요한 일만 하도록 만들어 주세요.

---

## 이름 전체 바꾸기

`MyPlugin` 대신 원하는 이름(예: `OrderForm`)을 쓰려면 아래를 모두 바꿉니다. **하나라도 어긋나면 실행할 때 "플러그인을 열지 못했습니다"가 뜹니다.**

| 바꿀 곳 | 예 |
|---|---|
| 폴더 `src/MyPlugin/` → `src/OrderForm/` | |
| 파일 `MyPlugin.csproj` → `OrderForm.csproj` | 어셈블리 이름(DLL·zip 이름)이 이 파일 이름을 따릅니다 |
| `FolderssPluginTemplate.sln`의 프로젝트 경로 | `dotnet sln remove src/MyPlugin/MyPlugin.csproj` 후 `dotnet sln add src/OrderForm/OrderForm.csproj` |
| `MyPlugin.cs`의 `namespace MyPlugin`, `class MyPlugin` | `namespace OrderForm`, `class OrderFormPlugin` |
| `plugin.json`의 `"assembly"` | `"OrderForm.dll"` |
| `plugin.json`의 `"type"` | `"OrderForm.OrderFormPlugin"` (네임스페이스.클래스) |
| `tests/MyPlugin.UiTests/MyPlugin.UiTests.csproj`의 `<PluginName>` | `<PluginName>OrderForm</PluginName>` — 화면 시험이 빌드하고 불러올 플러그인. 시험 프로젝트 자체 이름은 그대로 둬도 됩니다 |

---

## 계약 사본 관리

`contract/Folderss.PluginContract/PluginContracts.cs`는 Folderss 저장소의
[`Folderss.PluginContract/PluginContracts.cs`](https://github.com/zaruous/Folderss/blob/master/Folderss.PluginContract/PluginContracts.cs) 사본입니다.

- **컴파일용**입니다. 실행할 때는 Folderss에 들어 있는 같은 이름의 DLL이 쓰이므로 zip에 넣지 않습니다(`Private="false"`).
- 어셈블리 이름(`Folderss.PluginContract`), 네임스페이스(`Folderss.Plugins`), 형식 이름은 **절대 바꾸지 마세요.** 바꾸면 Folderss가 플러그인을 인식하지 못합니다.
- **Folderss가 계약을 갱신하면** 이 파일을 원본으로 교체하고 `.csproj`의 `<Version>`도 맞추세요.
  - 사본이 사용자의 Folderss보다 **새 버전**이면, 새 기능을 쓰는 플러그인은 구버전 Folderss에서 로드되지 않거나 `MissingMethodException`이 납니다.
  - 사본이 **구버전**이면 문제없습니다. 새 기능만 못 쓸 뿐입니다.

사본 대신 설치된 Folderss의 DLL을 직접 참조해도 됩니다. `MyPlugin.csproj`의 `ProjectReference`를 아래로 바꾸세요(경로는 설치 위치에 맞게).

```xml
<ItemGroup>
  <Reference Include="Folderss.PluginContract">
    <HintPath>C:\Program Files\Folderss\Folderss.PluginContract.dll</HintPath>
    <Private>false</Private>
  </Reference>
</ItemGroup>
```

---

## 릴리스 (GitHub Actions)

`.github/workflows/build.yml`이 빌드와 배포를 자동으로 합니다.

| 언제 | 하는 일 |
|---|---|
| `main` 푸시, PR | 빌드하고 플러그인 zip을 Actions 실행 결과의 **Artifacts**에 올린다 (확인용) |
| `v*` 태그 푸시 | `plugin.json`의 `version`과 태그가 같은지 확인한 뒤, **GitHub 릴리스**를 만들고 `<id>-<version>.zip`을 첨부한다 |

릴리스 순서:

```powershell
# 1. plugin.json의 "version"을 올린다 (예: 1.1.0) → 커밋·푸시
# 2. 같은 버전으로 태그
git tag v1.1.0
git push origin v1.1.0
```

- 태그와 `version`이 다르면 빌드가 실패하고 릴리스는 만들어지지 않습니다. `plugin.json`을 고친 뒤 태그를 다시 붙이세요.
- 플러그인 폴더 이름을 바꿔도(`src/<이름>/`) 그대로 동작합니다. 다만 `src` 아래 `plugin.json`은 하나만 있어야 합니다.
- 빌드는 Ubuntu 러너에서 합니다. WPF 플러그인이지만 `EnableWindowsTargeting` 설정 덕분에 컴파일은 Linux에서도 됩니다. 실행은 Windows에서만 됩니다.
- CI는 플러그인 프로젝트만 빌드합니다. 화면 시험(`tests/MyPlugin.UiTests`)은 Windows 데스크톱이 있어야 돌아서 CI에서 실행하지 않습니다. 릴리스 전에 직접 `scripts/ui-test.ps1`을 돌리세요.

---

## 화면 시험과 디버깅

`tests/MyPlugin.UiTests`는 Folderss 대신 플러그인을 띄우는 **시험 호스트**입니다. 빌드한 zip을 풀어 Folderss와 같은 방식(플러그인 전용 로드 컨텍스트, 계약 DLL은 공유)으로 불러 `Initialize` → `CreateView`를 Folderss 팝업과 같은 창(900×600, 제목은 `name`, 테마 연결)에 담습니다. Folderss 테마 7종과 컨트롤 스타일 사본을 입혀서 버튼·콤보·목록 모양도 Folderss와 같습니다.

시험 프로젝트를 빌드하면 플러그인도 같은 구성으로 빌드되어 zip이 새로 만들어집니다. Folderss에 다시 등록하거나 재시작할 필요가 없습니다.

### 자동 시험 (숨은 데스크톱)

```powershell
pwsh scripts/ui-test.ps1                                         # 빌드 → 숨은 데스크톱에서 시험
pwsh scripts/ui-test.ps1 -Filter "FullyQualifiedName~Themes"     # 일부만
pwsh scripts/ui-test.ps1 -Configuration Release                  # 배포할 Release 빌드로
```

- 숨은 데스크톱(Windows `CreateDesktop`, 화면 전환 없음)에서 돌아서 **작업 중인 화면에 창이 뜨지 않고** 마우스·키보드·포커스를 건드리지 않습니다. 시험 창이 사용자 화면에 하나라도 뜨면 실패로 알립니다.
- 캡처(PNG)는 마지막에 출력되는 `…\folderss-uitest\MyPlugin\run-<시각>\shots` 폴더에, 전체 기록은 그 위 폴더의 `ui-test-<시각>.log`에 남습니다.
- 디버거 없이 `dotnet test`나 테스트 탐색기 **[실행]** 으로 돌리면 화면 시험은 모두 건너뜁니다(작업 중인 화면에 창을 띄우지 않으려고).
- PowerShell 7(`pwsh`)이 없으면 `powershell -ExecutionPolicy Bypass -File scripts/ui-test.ps1`로 실행합니다.

### Visual Studio에서 디버깅

1. 테스트 탐색기에서 `MyPluginHeadlessTests.OpenView`를 오른쪽 클릭 → **디버그**.
2. 플러그인 창이 화면에 뜹니다. `src/MyPlugin`에 건 중단점에 걸리고, 창을 직접 조작해 볼 수 있습니다.
3. 창을 닫으면 시험이 끝납니다.

다른 시험도 **디버그**로 실행하면 화면에 창을 띄우고 돕니다(창은 시험이 끝나면 닫힘).

### 시험 쓰기

예시는 `tests/MyPlugin.UiTests/MyPluginHeadlessTests.cs`입니다. 화면을 바꾸면 그 흐름을 시험에 넣으세요.

```csharp
[UiFact]
public async Task Search_ShowsResults()
{
    var ui = UiThread.Instance;                     // WPF UI 스레드(시험 코드는 다른 스레드에서 돈다)
    var plugin = PluginUnderTest.Load(ui);          // zip 로드 + Initialize (프로세스에 한 번, Folderss처럼)
    plugin.Manager.SetSetting("lastQuery", "abc");  // 필요하면 설정을 미리 넣는다
    var window = ui.Run(() => plugin.OpenView());   // ⋯ 메뉴 > 플러그인으로 연 것과 같다
    try
    {
        var button = await ui.WaitFor(() => Ui.ById<Button>(window, "SearchButton"), TimeSpan.FromSeconds(30), "검색 버튼");
        ui.Run(() => Ui.Click(button));
        await ui.WaitUntil(() => Ui.ById<ListBox>(window, "ResultList").Items.Count > 0, TimeSpan.FromSeconds(30), "검색 결과");
        ui.Run(() => Ui.Snap(window, plugin.ShotFolder, "search"));
        Assert.Empty(ui.TakeErrors());              // UI 스레드에서 처리되지 않은 예외가 없어야 한다
    }
    finally
    {
        ui.Run(() => Ui.Close(window));
    }
}
```

| 규칙 | 이유 |
|---|---|
| 화면 요소에 `AutomationProperties.SetAutomationId(요소, "이름")`을 주고 `Ui.ById`로 찾는다 | 문구를 바꿔도 시험이 깨지지 않습니다. 플러그인 형식은 다른 로드 컨텍스트에 있어 시험이 직접 쓸 수 없습니다(Folderss 안과 같은 조건) |
| UI 요소는 `ui.Run(...)` 안에서만 만진다 | WPF 요소를 UI 스레드 밖에서 읽거나 바꾸면 예외가 납니다 |
| 누른 결과는 `ui.WaitUntil`/`ui.WaitFor`로 기다린다 | 자동화 Invoke는 디스패처에 맡겨져서 같은 `ui.Run` 안에서는 아직 반영되지 않습니다 |
| 모달 창(`ShowDialog`, 파일 대화상자)을 여는 버튼은 `ui.Post`로 누른다 | `ui.Run`으로 누르면 모달이 닫힐 때까지 시험이 멈춥니다. Windows 파일 대화상자는 `NativeDialogs.Open`/`SaveAs`로 채웁니다 |
| 키는 `Ui.Focus` 후 `Ui.Press`(Ctrl·Shift·Alt 포함)·`Ui.TypeText` | 키 입력을 보내지 않고 요소에 키 이벤트를 냅니다. Ctrl+C·X·V는 사용자 클립보드를 덮으므로 시험하지 않습니다 |
| 체크 상자는 `Ui.ClickToggle` | 값만 바꾸면 `Click` 처리기가 돌지 않습니다 |
| 테마를 바꾼 시험은 끝에 `plugin.ApplyTheme("Black")` | 시험들이 UI 스레드와 테마를 같이 씁니다 |

시험 호스트(`TestPluginManager`)가 `IPluginManager`를 대신하는 방식:

| API | 시험 호스트 |
|---|---|
| `GetSetting`·`SetSetting` | 실행 폴더의 `plugin-data\settings.json` (실행마다 빈 상태에서 시작) |
| `GetAppSettings` | `Manager.AppSettings` — 기본은 `theme`=`Black`이고 `plugin.ApplyTheme(...)`가 바꿉니다. 다른 키는 시험에서 넣습니다 |
| `CreateFolderPanel` | 폴더 안 항목 이름만 보이는 목록(AutomationId `FolderPanelList`). 시험은 `Manager.FolderPanels[0].NavigateTo(...)`나 목록 선택으로 조작합니다 |
| `AddSettingsPage` | `Manager.SettingsPages`에 모아 둡니다 |

Folderss 본체 기능(메인 창, 폴더 패널의 파일 열기, 본체 단축키 등)은 없습니다. 최종 확인은 Folderss에 등록해서 합니다.

### Folderss 안에서 디버깅

1. 빌드하고 zip을 등록합니다.
2. Visual Studio에서 **디버그 > 프로세스에 연결 > `Folderss.exe`** 를 고릅니다.
3. `⋯ 메뉴 > 플러그인`에서 실행하면 중단점에 걸립니다. 심볼이 안 잡히면 `MyPlugin.csproj`의 `Copy SourceFiles`에 `$(OutDir)$(AssemblyName).pdb`를 추가하세요.

로그와 파일 위치(`%LOCALAPPDATA%\Folderss\` 기준):

| 경로 | 내용 |
|---|---|
| `plugin-log.txt` | 플러그인 오류, 비정상 종료 기록 |
| `plugins\<id>.zip` | 등록된 플러그인 |
| `plugins\extracted\<id>-<해시>\` | 압축을 푼 폴더 |
| `plugin-data\<id>\` | 플러그인 설정·데이터 |

---

## 문제 해결

| 증상 | 확인할 것 |
|---|---|
| 등록할 때 "플러그인 파일이 아닙니다" | zip 루트에 `plugin.json`이 있는지, JSON 형식, `assembly`의 DLL이 zip에 있는지 |
| "플러그인을 열지 못했습니다 … TypeLoadException" | `plugin.json`의 `type`이 `네임스페이스.클래스`와 정확히 같은지 |
| "… IFolderssPlugin을 구현하지 않습니다" | 클래스가 `IFolderssPlugin`을 구현하는지, 계약 사본의 어셈블리 이름·버전을 바꾸지 않았는지 |
| 메뉴에 플러그인이 안 보임 | 설정 > 플러그인 목록. "읽지 못한 zip n개"가 있으면 툴팁에 이유가 있음 |
| 고친 코드가 반영되지 않음 | zip을 다시 등록하고 **Folderss를 재시작**했는지 |
| 어두운 테마에서 일부 컨트롤만 흰색 | 테마 리소스 키를 연결했는지 ([테마 색 맞추기](#테마-색-맞추기)) |
| 화면 시험이 모두 "건너뜀" | `dotnet test`나 테스트 탐색기 [실행]으로 돌렸는지. `scripts/ui-test.ps1`로 돌리거나 **디버그**로 실행하세요 |
| 화면 시험이 "플러그인 zip이 없습니다"로 건너뜀 | 시험 프로젝트의 `<PluginName>`이 `src/<이름>/<이름>.csproj`와 같은지 ([이름 전체 바꾸기](#이름-전체-바꾸기)) |

---

## 더 읽을거리

- [Folderss 플러그인 개발 가이드](https://github.com/zaruous/Folderss/blob/master/docs/plugin-development.md): plugin.json 전체, API 표, 오류 처리 범위
- [튜토리얼: 주문서 플러그인 만들기](https://github.com/zaruous/Folderss/blob/master/docs/plugin-tutorial-order-form.md): 타이틀 + 그리드 화면을 단계별로
- [예제: HelloPlugin](https://github.com/zaruous/Folderss/tree/master/samples/HelloPlugin): 폴더 패널, 본체 설정, 설정 탭

---

## 라이선스

[MIT](LICENSE)

이 템플릿으로 만든 플러그인은 원하는 라이선스로 배포해도 됩니다. 새 저장소를 만들면 `LICENSE`의 저작권자(`Copyright (c) 2026 zaruous`)를 본인으로 바꾸거나, 다른 라이선스로 교체하세요.
