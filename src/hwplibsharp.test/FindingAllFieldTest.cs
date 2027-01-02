using HwpLib.Object;
using HwpLib.Object.BodyText;
using HwpLib.Object.BodyText.Control;
using HwpLib.Object.BodyText.Paragraph;
using HwpLib.Reader;
using HwpLib.Tool.BlankFileMaker;
using HwpLib.Tool.ObjectFinder;
using HwpLib.Tool.TextExtractor;
using HwpLib.Writer;

namespace HwpLibSharp.Test;

/// <summary>
/// 파일에 있는 모든 필드 컨트롤의 텍스트를 찾는 테스트
/// </summary>
[TestClass]
public class FindingAllFieldTest
{
    private const string ApplicantField = "신청자";

    [TestMethod]
    public void SetClickHereText_UpdatesAllSameParagraphOccurrencesInOrderAfterSaveAndRead()
    {
        var file = MakeApplicantFile();
        string[] original = ["김하늘", "", "이봄"];
        CollectionAssert.AreEqual(original, FieldFinder.GetAllClickHereText(file, ApplicantField));
        var beforePath = TestHelper.GetResultPath("applicants-before-edit.hwp");
        HWPWriter.ToFile(file, beforePath);
        var document = HWPReader.FromFile(beforePath);
        CollectionAssert.AreEqual(original, FieldFinder.GetAllClickHereText(document, ApplicantField));

        string[] replacements = ["남궁가을", "박", "최"];
        var result = FieldFinder.SetClickHereText(document, ApplicantField, replacements.ToList());
        var actual = FieldFinder.GetAllClickHereText(document, ApplicantField);
        Console.WriteLine($"{result}: [{string.Join(", ", actual.Select(value => $"\"{value}\""))}]");
        Assert.AreEqual(SetFieldResult.SetAllText, result);
        CollectionAssert.AreEqual(replacements, actual);

        var afterPath = TestHelper.GetResultPath("applicants-after-edit.hwp");
        HWPWriter.ToFile(document, afterPath);
        var reopened = HWPReader.FromFile(afterPath);
        CollectionAssert.AreEqual(replacements, FieldFinder.GetAllClickHereText(reopened, ApplicantField));
        AssertApplicantParagraph(reopened, "신청 [남궁가을] [서울] [박] [최] 확인");
    }

    [TestMethod]
    public void SetClickHereText_ConsumesEmptyReplacementAndKeepsOtherFieldsAndFormatting()
    {
        var document = MakeApplicantFile();

        var result = FieldFinder.SetClickHereText(document, ApplicantField, ["", "서아", "한"]);

        Assert.AreEqual(SetFieldResult.SetAllText, result);
        CollectionAssert.AreEqual(new[] { "", "서아", "한" }, FieldFinder.GetAllClickHereText(document, ApplicantField));
        AssertApplicantParagraph(document, "신청 [] [서울] [서아] [한] 확인");
    }

    [TestMethod]
    [DataRow(0, SetFieldResult.ETCError)]
    [DataRow(1, SetFieldResult.NotEnoughText)]
    [DataRow(2, SetFieldResult.NotEnoughText)]
    [DataRow(4, SetFieldResult.TextRemains)]
    public void SetClickHereText_ReturnsExistingStatusWhenValueCountDiffers(int count, SetFieldResult expected)
    {
        var file = MakeApplicantFile();
        string[] replacements = ["한가람", "서아", "유나", "남는 값"];
        string[] original = ["김하늘", "", "이봄"];

        Assert.AreEqual(expected, FieldFinder.SetClickHereText(file, ApplicantField, replacements.Take(count).ToList()));
        var expectedValues = replacements.Take(Math.Min(count, original.Length)).Concat(original.Skip(count)).ToArray();
        CollectionAssert.AreEqual(expectedValues, FieldFinder.GetAllClickHereText(file, ApplicantField));
    }

    [TestMethod]
    public void SetClickHereText_ReturnsNotFoundForUnknownName()
    {
        var file = MakeApplicantFile();

        Assert.AreEqual(SetFieldResult.NotFound, FieldFinder.SetClickHereText(file, "없는 필드", ["한가람"]));
        CollectionAssert.AreEqual(new[] { "김하늘", "", "이봄" }, FieldFinder.GetAllClickHereText(file, ApplicantField));
    }

    [TestMethod]
    public void SetClickHereText_UpdatesOccurrencesInsideAnUnmatchedFieldAndInTheNextParagraph()
    {
        var file = BlankFileMaker.Make();
        var section = file.BodyText.SectionList[0];
        var first = AddTextParagraph(section);
        StartClickHereField(first, "바깥");
        AddClickHereField(first, ApplicantField, "첫째");
        AddClickHereField(first, ApplicantField, "둘째");
        EndClickHereField(first);
        first.Text!.AddString("뒤");
        var second = AddTextParagraph(section);
        AddClickHereField(second, ApplicantField, "셋째");

        var result = FieldFinder.SetClickHereText(file, ApplicantField, ["하나", "", "세 번째"]);

        Assert.AreEqual(SetFieldResult.SetAllText, result);
        CollectionAssert.AreEqual(new[] { "하나", "", "세 번째" }, FieldFinder.GetAllClickHereText(file, ApplicantField));
        CollectionAssert.AreEqual(new[] { "[하나] [] " }, FieldFinder.GetAllClickHereText(file, "바깥"));
        Assert.AreEqual("[하나] [] 뒤", first.GetNormalString().TrimEnd('\r'));
        Assert.AreEqual("[세 번째] ", second.GetNormalString().TrimEnd('\r'));
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void SetClickHereText_ResumesAfterOuterFieldWithNestedField(bool spansParagraphs)
    {
        var file = BlankFileMaker.Make();
        var section = file.BodyText.SectionList[0];
        var first = AddTextParagraph(section);
        first.Text!.AddString("앞 ");
        StartClickHereField(first, ApplicantField);
        first.Text.AddString("바깥 ");
        StartClickHereField(first, "안쪽");
        first.Text.AddString("안쪽");

        if (spansParagraphs)
        {
            var middle = AddTextParagraph(section);
            middle.Text!.AddString(" 내용");
            EndClickHereField(middle);
            middle.Text.AddString(" 중간");
        }
        else
        {
            EndClickHereField(first);
            first.Text.AddString(" 중간");
        }

        var end = spansParagraphs ? AddTextParagraph(section) : first;
        if (spansParagraphs)
        {
            AddClickHereField(end, "안쪽", "끝 문단");
        }
        end.Text!.AddString(" 끝");
        // 필드 안의 마지막 글자 모양이 필드 뒤까지 이어지는 경우를 검증한다.
        end.CharShape!.AddParaCharShape(end.Text.GetCharSize() - 2, 1);
        EndClickHereField(end);
        AddClickHereField(end, ApplicantField, "다음");
        end.Text.AddString("뒤");
        var last = AddTextParagraph(section);
        AddClickHereField(last, ApplicantField, "마지막");

        var result = FieldFinder.SetClickHereText(file, ApplicantField, ["하나", "둘", "셋"]);

        Assert.AreEqual(SetFieldResult.SetAllText, result);
        CollectionAssert.AreEqual(new[] { "하나", "둘", "셋" }, FieldFinder.GetAllClickHereText(file, ApplicantField));
        Assert.IsEmpty(FieldFinder.GetAllClickHereText(file, "안쪽"));
        Assert.AreEqual("앞 하나[둘] 뒤", first.GetNormalString().TrimEnd('\r'));
        Assert.AreEqual("[셋] ", last.GetNormalString().TrimEnd('\r'));
        Assert.AreEqual(3, section.ParagraphCount);
        Assert.AreSame(first, section.GetParagraph(1));
        Assert.AreSame(last, section.GetParagraph(2));
        var trailingShape = first.CharShape!.PositionShapeIdPairList.Last();
        Assert.AreEqual("앞 하나".Length + 8L, trailingShape.Position);
        Assert.AreEqual(1L, trailingShape.ShapeId);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void SetClickHereText_VisitsTableBeforeFieldsInTheMergedParagraphSuffix(bool replaceFollowingField)
    {
        var file = BlankFileMaker.Make();
        var section = file.BodyText.SectionList[0];
        var first = AddTextParagraph(section);
        first.Text!.AddExtendCharForTable();
        var table = (ControlTable)first.AddNewControl(ControlType.Table)!;
        var cellParagraph = table.AddNewRow().AddNewCell().ParagraphList.AddNewParagraph();
        cellParagraph.CreateText();
        AddClickHereField(cellParagraph, ApplicantField, "표 원본");

        StartClickHereField(first, ApplicantField);
        first.Text.AddString("본문 시작");
        var end = AddTextParagraph(section);
        end.Text!.AddString("본문 끝");
        EndClickHereField(end);
        AddClickHereField(end, ApplicantField, "후속 원본");

        CollectionAssert.AreEqual(new[] { "본문 시작본문 끝", "표 원본", "후속 원본" },
            FieldFinder.GetAllClickHereText(file, ApplicantField));
        List<string> replacements = ["새 본문", "새 표"];
        if (replaceFollowingField)
            replacements.Add("새 후속");

        var result = FieldFinder.SetClickHereText(file, ApplicantField, replacements);

        Assert.AreEqual(replaceFollowingField ? SetFieldResult.SetAllText : SetFieldResult.NotEnoughText, result);
        Assert.AreEqual("[새 표] ", cellParagraph.GetNormalString().TrimEnd('\r'));
        var expectedText = replaceFollowingField ? "새 본문[새 후속] " : "새 본문[후속 원본] ";
        Assert.AreEqual(expectedText, first.GetNormalString().TrimEnd('\r'));
    }

    private static HWPFile MakeApplicantFile()
    {
        var file = BlankFileMaker.Make();
        var paragraph = AddTextParagraph(file.BodyText.SectionList[0]);
        paragraph.Text!.AddString("신청 ");
        AddClickHereField(paragraph, ApplicantField, "김하늘");
        AddClickHereField(paragraph, "지역", "서울");
        AddClickHereField(paragraph, ApplicantField, "");
        AddClickHereField(paragraph, ApplicantField, "이봄");
        // 뒤쪽 문구에 별도 글자 모양을 적용한다.
        var trailingPosition = paragraph.Text.GetCharSize() - 1;
        const int trailingShapeId = 1;
        file.DocInfo.CharShapeList[trailingShapeId].Property.IsBold = true;
        paragraph.CharShape!.AddParaCharShape(trailingPosition, trailingShapeId);
        paragraph.Text.AddString("확인");
        return file;
    }

    private static void AssertApplicantParagraph(HWPFile file, string expectedText)
    {
        CollectionAssert.AreEqual(new[] { "서울" }, FieldFinder.GetAllClickHereText(file, "지역"));
        var paragraph = file.BodyText.SectionList[0].GetParagraph(1);
        Assert.AreEqual(expectedText, paragraph.GetNormalString().TrimEnd('\r'));
        var trailingShape = paragraph.CharShape!.PositionShapeIdPairList.Last();
        Assert.AreEqual(paragraph.Text!.GetCharSize() - "확인".Length - 1L, trailingShape.Position);
        Assert.IsTrue(file.DocInfo.CharShapeList[(int)trailingShape.ShapeId].Property.IsBold);
    }

    [TestMethod]
    public void GetAllClickHereText_ReturnsSameParagraphOccurrencesInOrder()
    {
        var file = MakeClickHereFile();

        CollectionAssert.AreEqual(new[] { "First", "", "Third", "First", "" },
            FieldFinder.GetAllClickHereText(file, "repeated"));
    }

    [TestMethod]
    public void GetAllClickHereText_DistinguishesOtherEmptyAndMissingFields()
    {
        var file = MakeClickHereFile();

        CollectionAssert.AreEqual(new[] { "Other" }, FieldFinder.GetAllClickHereText(file, "other"));
        CollectionAssert.AreEqual(new[] { "" }, FieldFinder.GetAllClickHereText(file, "empty"));
        Assert.IsEmpty(FieldFinder.GetAllClickHereText(file, "missing"));
    }

    [TestMethod]
    public void GetAllClickHereText_PreservesSameParagraphOccurrencesAfterSaveAndRead()
    {
        var file = MakeClickHereFile();
        var path = TestHelper.GetResultPath("result-clickhere-duplicates.hwp");
        HWPWriter.ToFile(file, path);

        var reopened = HWPReader.FromFile(path);

        CollectionAssert.AreEqual(new[] { "First", "", "Third", "First", "" },
            FieldFinder.GetAllClickHereText(reopened, "repeated"));
        CollectionAssert.AreEqual(new[] { "Other" }, FieldFinder.GetAllClickHereText(reopened, "other"));
        CollectionAssert.AreEqual(new[] { "" }, FieldFinder.GetAllClickHereText(reopened, "empty"));
        Assert.IsEmpty(FieldFinder.GetAllClickHereText(reopened, "missing"));
    }

    [TestMethod]
    public void GetAllClickHereText_ReturnsNestedSpanningFieldAndFollowingOccurrence()
    {
        var file = BlankFileMaker.Make();
        var section = file.BodyText.SectionList[0];
        var first = AddTextParagraph(section);
        StartClickHereField(first, "repeated");
        first.Text!.AddString("Outer ");
        StartClickHereField(first, "inner");
        first.Text.AddString("inner");

        var second = AddTextParagraph(section);
        second.Text!.AddString(" text");
        EndClickHereField(second);
        second.Text.AddString(" middle");

        var third = AddTextParagraph(section);
        third.Text!.AddString(" end");
        EndClickHereField(third);
        AddClickHereField(third, "repeated", "Next");

        CollectionAssert.AreEqual(new[] { "Outer inner text middle end", "Next" },
            FieldFinder.GetAllClickHereText(file, "repeated"));
        CollectionAssert.AreEqual(new[] { "inner text" }, FieldFinder.GetAllClickHereText(file, "inner"));
    }

    private static HWPFile MakeClickHereFile()
    {
        var file = BlankFileMaker.Make();
        var paragraph = AddTextParagraph(file.BodyText.SectionList[0]);

        AddClickHereField(paragraph, "repeated", "First");
        AddClickHereField(paragraph, "other", "Other");
        AddClickHereField(paragraph, "repeated", "");
        AddClickHereField(paragraph, "repeated", "Third");
        AddClickHereField(paragraph, "repeated", "First");
        AddClickHereField(paragraph, "repeated", "");
        AddClickHereField(paragraph, "empty", "");
        return file;
    }

    private static Paragraph AddTextParagraph(Section section)
    {
        var paragraph = section.AddNewParagraph();
        paragraph.CreateText();
        paragraph.CreateCharShape();
        paragraph.CharShape!.AddParaCharShape(0, 0);
        return paragraph;
    }

    private static void AddClickHereField(Paragraph paragraph, string name, string value)
    {
        var text = paragraph.Text!;
        text.AddString("[");
        StartClickHereField(paragraph, name);
        text.AddString(value);
        EndClickHereField(paragraph);
        text.AddString("] ");
    }

    private static void StartClickHereField(Paragraph paragraph, string name)
    {
        var field = (ControlField)paragraph.AddNewControl(ControlType.FIELD_CLICKHERE)!;
        field.SetName(name);

        var fieldStart = paragraph.Text!.AddNewExtendControlChar();
        fieldStart.Code = 3;
        fieldStart.SetAddition(CreateClickHereControlData());
    }

    private static void EndClickHereField(Paragraph paragraph)
    {
        var fieldEnd = paragraph.Text!.AddNewInlineControlChar();
        fieldEnd.Code = 4;
        fieldEnd.SetAddition(CreateClickHereControlData());
    }

    private static byte[] CreateClickHereControlData() =>
        [(byte)'k', (byte)'l', (byte)'c', (byte)'%', 0, 0, 0, 0, 0, 0, 0, 0];

    [TestMethod]
    public void FindAllClickHereField_ShouldSucceed()
    {
        // Arrange
        var filePath = TestHelper.GetSamplePath("finding-all-field.hwp");
        var hwpFile = HWPReader.FromFile(filePath);

        Assert.IsNotNull(hwpFile);

        // Act - 필드A의 모든 누름틀 텍스트 찾기
        var result = FieldFinder.GetAllClickHereText(hwpFile, "필드A"/*, TextExtractMethod.OnlyMainParagraph*/);

        // Assert
        Assert.IsNotNull(result);
        foreach (var text in result)
        {
            Console.WriteLine($"\"필드A\"= {text}");
        }
    }

    [TestMethod]
    public void FindAllFieldByControlType_ShouldSucceed()
    {
        // Arrange
        var filePath = TestHelper.GetSamplePath("finding-all-field.hwp");
        var hwpFile = HWPReader.FromFile(filePath);

        Assert.IsNotNull(hwpFile);

        // Act - 필드B의 모든 누름틀 텍스트 찾기
        var result = FieldFinder.GetAllFieldText(hwpFile, ControlType.FIELD_CLICKHERE, "필드B"/*, TextExtractMethod.OnlyMainParagraph*/);

        // Assert
        Assert.IsNotNull(result);
        foreach (var text in result)
        {
            Console.WriteLine($"\"필드B\" = {text}");
        }
    }
}
