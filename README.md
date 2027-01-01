# HwpLibSharp

[![NuGet](https://img.shields.io/nuget/v/HwpLibSharp.svg)](https://www.nuget.org/packages/HwpLibSharp/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/HwpLibSharp.svg)](https://www.nuget.org/packages/HwpLibSharp/)
[![CI](https://github.com/rkttu/libhwpsharp/actions/workflows/ci.yml/badge.svg)](https://github.com/rkttu/libhwpsharp/actions/workflows/ci.yml)
[![Release to NuGet](https://github.com/rkttu/libhwpsharp/actions/workflows/release.yml/badge.svg)](https://github.com/rkttu/libhwpsharp/actions/workflows/release.yml)

.NET용 HWP(한글) 파일 라이브러리

> ⚠️ **주의**: 이 프로젝트는 원본 프로젝트의 변경 사항을 추적하면서 지속적으로 업데이트될 예정이며, API가 예고 없이 변경될 수 있습니다. 프로덕션 환경에서 사용 시 발생하는 문제에 대해서는 책임을 지지 않습니다. 이 소프트웨어는 **있는 그대로(AS-IS)** 제공됩니다.

## 소개

![HwpLibSharp Hero Image](./docs/hero_image.jpg)

이 프로젝트는 [neolord0/hwplib](https://github.com/neolord0/hwplib)의 Java 코드를 .NET으로 포팅한 것입니다. AI 코딩 어시스턴트를 활용하여 [@rkttu](https://github.com/rkttu)가 .NET 개발자들을 위해 포팅 작업을 진행하였습니다.

## 기술적 특징

- **다중 프레임워크 지원**: .NET Standard 2.0, .NET Framework 4.7.2, .NET 8.0을 동시에 타겟으로 빌드됩니다.
- **Native AOT 호환**: .NET 8 이상에서 Native AOT 컴파일을 지원합니다. 리플렉션 의존성을 최소화하여 AOT 친화적으로 구현되었습니다.
- **OpenMcdf 사용**: 원본 Java 프로젝트에서 사용하던 Apache POI 대신, .NET 네이티브 라이브러리인 [OpenMcdf](https://github.com/ironfede/openmcdf)를 사용하여 OLE 복합 문서를 처리합니다.
- **Nullable 참조 형식 지원**: C# 8.0의 Nullable 참조 형식을 지원하여, null 관련 버그를 컴파일 타임에 방지할 수 있습니다.
- **AnyCPU 지원**: 32비트 및 64비트 환경 모두에서 동작합니다.

## 시스템 요구 사항

이 라이브러리는 다음 런타임 환경에서 사용할 수 있습니다:

| 플랫폼 | 최소 버전 | 타겟 | 비고 |
| -------- | ----------- | ------ | ------ |
| .NET | 8.0+ | `net8.0` | Native AOT 지원 |
| .NET | 5.0 ~ 7.0 | `netstandard2.0` | 크로스 플랫폼 |
| .NET Core | 2.0+ | `netstandard2.0` | 크로스 플랫폼 |
| .NET Framework | 4.7.2+ | `net472` | Windows 전용 |
| Mono | 5.4+ | `netstandard2.0` | 크로스 플랫폼 |
| Xamarin.iOS | 10.14+ | `netstandard2.0` | iOS |
| Xamarin.Android | 8.0+ | `netstandard2.0` | Android |
| Unity | 2018.1+ | `netstandard2.0` | 게임 엔진 |

### Blazor 지원

| 플랫폼 | 지원 여부 | 비고 |
| -------- | ----------- | ------ |
| Blazor Server | ✅ 완전 지원 | 모든 API 사용 가능 |
| Blazor WebAssembly | ⚠️ 부분 지원 | `FromFile`/`ToFile` 사용 불가, Stream 기반 API 사용 필요 |

**Blazor WebAssembly 사용 예시:**

```csharp
// JavaScript interop으로 파일 읽기 후 Stream으로 전달
var hwpFile = HWPReader.FromStream(memoryStream);

// 저장 시에도 Stream 사용
using var outputStream = new MemoryStream();
HWPWriter.ToStream(hwpFile, outputStream);
var bytes = outputStream.ToArray();
// JavaScript interop으로 파일 다운로드 처리
```

> ⚠️ **.NET Framework 4.6.1 ~ 4.7.1**: .NET Standard 2.0 호환 모드로 동작하지만, 일부 기능이 제한될 수 있습니다. 가능하면 .NET Framework 4.7.2 이상으로 업그레이드 하는 것을 권장합니다.

## 원본 프로젝트

- **원본 리포지터리**: [neolord0/hwplib](https://github.com/neolord0/hwplib)
- **원작자**: [@neolord0](https://github.com/neolord0)
- **원본 언어**: Java

### 라이선스, 거버넌스 및 기술 지원 범위

본 프로젝트는 [neolord0/hwplib](https://github.com/neolord0/hwplib) 프로젝트를 C#으로 이식한 구현체이며, 원작자의 거버넌스와 [Apache-2.0](LICENSE) 라이선스를 준수합니다. 이에 이 프로젝트의 의사결정 및 판단 우선권은 원본 프로젝트의 작성자인 **[@neolord0](https://github.com/neolord0)** 님의 의사를 우선으로 합니다.

- **프로젝트 정체성**: `libhwpsharp`은 `hwplib`의 C# 포팅 버전입니다.
  - 기능 추가, 버그 수정, API 설계 등 주요 결정 사항에 대해서는 원본 프로젝트의 방향성을 따릅니다.
  - 원본 프로젝트와의 호환성 및 일관성을 유지하는 것을 목표로 합니다.
  - .NET 특화 기능이나 개선 사항은 원본 프로젝트의 철학을 존중하는 범위 내에서 추가됩니다.
- **업스트림 반영**: 원본 프로젝트(`hwplib`)에서 발생하는 변경 사항이나 기능 추가는 **Best Effort**를 원칙으로 하여, 일정 간격을 두고 본 프로젝트에도 반영(Catch-up)할 예정입니다.
- **버그 제보**: 라이브러리 자체의 결함이나 .NET 런타임 관련 문제는 이곳의 Issue Tracker를 이용해 주십시오.
- **비즈니스 문의**:
  - HWP 파일 포맷 구조에 대한 전문적인 컨설팅
  - 원천 로직과 관련된 상용 수준의 유지보수 계약
  - 위와 같은 사항은 원작자이신 **neolord0**님께 문의해 주시기 바랍니다.

## 코드 사용법

### 다양한 불러오기 방법

다양한 소스로부터 HWP 파일을 불러올 수 있습니다.

```csharp
// 파일에서 읽기
var hwpFile = HWPReader.FromFile("document.hwp");

// URL에서 읽기
var hwpFile = HWPReader.FromUrl("https://example.com/document.hwp");

// URL에서 비동기로 읽기
var hwpFile = await HWPReader.FromUrlAsync("https://example.com/document.hwp");

// Stream에서 읽기
using var stream = new FileStream("document.hwp", FileMode.Open);
var hwpFile = HWPReader.FromStream(stream);

// Base64 문자열에서 읽기
var hwpFile = HWPReader.FromBase64String(base64EncodedHwp);
```

### 다양한 저장 방법

다양한 대상으로 HWP 파일을 저장할 수 있습니다.

```csharp
// 파일로 저장
HWPWriter.ToFile(hwpFile, "output.hwp");

// Stream으로 저장
using var outputStream = new MemoryStream();
HWPWriter.ToStream(hwpFile, outputStream);
```

### 비어있는 HWP 파일 생성

비어있는 HWP 파일을 생성할 수 있습니다.

```csharp
using HwpLib.Tool.BlankFileMaker;

var hwpFile = BlankFileMaker.Make();
HWPWriter.ToFile(hwpFile, "blank.hwp");
```

### RAG를 위한 텍스트 추출

다음과 같이 HWP 파일에서 RAG를 위한 용도로 텍스트를 추출할 수 있습니다.

```csharp
var url = "https://raw.githubusercontent.com/rkttu/libhwpsharp/refs/heads/main/sample_hwp/source.hwp";
var hwpFile = HWPReader.FromUrl(url);

var option = new TextExtractOption();
option.SetMethod(TextExtractMethod.InsertControlTextBetweenParagraphText);
option.SetWithControlChar(false);
option.SetAppendEndingLF(true);

var extractedText = TextExtractor.Extract(hwpFile, option);
Console.WriteLine(extractedText);
```

### 문단별 텍스트 추출

다음과 같이 HWP 파일에서 문단별로 텍스트를 추출할 수 있습니다.

```csharp
foreach (var section in hwpFile.BodyText.SectionList)
{
    for (int i = 0; i < section.ParagraphCount; i++)
    {
        var paragraph = section.GetParagraph(i);
        var text = paragraph.GetNormalString();
        Console.WriteLine(text);
    }
}
```

### 표 찾기

다음과 같이 HWP 파일에서 표를 찾을 수 있습니다.

```csharp
using HwpLib.Tool.ObjectFinder;
using HwpLib.Object.BodyText.Control;

// 커스텀 필터 정의
class TableFilter : IControlFilter
{
    public bool IsMatched(Control control, Paragraph paragraph, Section section)
    {
        return control.Type == ControlType.Table;
    }
}

var tables = ControlFinder.Find(hwpFile, new TableFilter());
Console.WriteLine($"발견된 표 개수: {tables.Count}");
```

### 셀 내용 읽기

다음과 같이 HWP 파일에서 표의 셀 내용을 읽을 수 있습니다.

```csharp
using HwpLib.Object.BodyText.Control.Table;

// 표 컨트롤을 찾은 후
var table = (ControlTable)control;

foreach (var row in table.RowList)
{
    foreach (var cell in row.CellList)
    {
        var cellText = cell.ParagraphList.GetNormalString();
        Console.Write($"[{cellText}] ");
    }
    Console.WriteLine();
}
```

### 필드 및 누름틀 찾기

다음과 같이 HWP 파일에서 필드 및 누름틀을 찾을 수 있습니다.

```csharp
using HwpLib.Tool.ObjectFinder;

// 필드 텍스트 읽기
var fieldTexts = FieldFinder.GetAllClickHereText(hwpFile, "필드명");

// 필드 텍스트 쓰기
var textList = new List<string> { "값1", "값2", "값3" };
var result = FieldFinder.SetFieldText(
    hwpFile, 
    ControlType.FIELD_CLICKHERE, 
    "필드명", 
    textList);
```

`GetAllClickHereText`는 같은 문단에 있는 누름틀도 나타나는 순서대로 반환합니다.
내용이 없는 누름틀은 빈 문자열로 포함되며, 이름이 일치하는 누름틀이 없으면 빈 리스트를 반환합니다.

## 개발자 노트

### 서브모듈(hwplib) 빌드 시 `target/` 디렉터리 변경 사항 처리

원본 Java 프로젝트(`hwplib`)를 빌드하면 서브모듈 디렉터리 아래에 `target/` 디렉터리가 생성되며, 이 산출물이 상위 Git 리포지터리(VSCode의 Source Control 등)에 변경 사항으로 잡히는 경우가 있습니다.

로컬에서 이를 깔끔하게 숨기고 싶다면, 서브모듈 디렉터리(`hwplib/`)에 다음과 같은 `.gitignore`를 추가하면 됩니다.

```gitignore
# Maven build output
target/
```

> ⚠️ **중요**: 위 `.gitignore` 추가는 **본 포팅 프로젝트의 작업 환경 편의**를 위한 로컬 설정입니다. 원본 프로젝트([neolord0/hwplib](https://github.com/neolord0/hwplib))의 빌드/리포지터리 운용 정책과 무관하므로, 이 변경 사항을 원본 리포지터리에 PR로 제출하지 말아 주십시오. 원작자의 의사결정 영역을 침해하지 않도록 협조 부탁드립니다.

## 감사의 말

이 프로젝트가 가능하도록 훌륭한 hwplib 라이브러리를 만들어주신 [@neolord0](https://github.com/neolord0) 님께 깊은 감사를 드립니다.
