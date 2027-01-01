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
