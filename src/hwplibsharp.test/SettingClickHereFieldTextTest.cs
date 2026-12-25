using HwpLib.Object;
using HwpLib.Object.BodyText.Control;
using HwpLib.Object.BodyText.Paragraph;
using HwpLib.Reader;
using HwpLib.Tool.BlankFileMaker;
using HwpLib.Tool.ObjectFinder;
using HwpLib.Writer;

namespace HwpLibSharp.Test;

/// <summary>
/// 누름틀 필드 컨트롤의 텍스트를 설정하는 테스트
/// </summary>
[TestClass]
public class SettingClickHereFieldTextTest
{
    private const string FieldName = "field";
    private const string OriginalFieldText = "old";
    // 'A'와 8개 코드 단위를 차지하는 필드 시작 컨트롤 뒤의 위치
    private const int FieldContentStart = 9;
    private const int FieldContentEnd = FieldContentStart + 3;
    // 필드 끝 컨트롤과 'Z' 뒤에 오는 두 번째 후행 문자의 위치
    private const int SecondTrailingCharPosition = FieldContentEnd + 8 + 1;

    [TestMethod]
    [DataRow("new")]
    [DataRow("길게\U000F0854")]
    [DataRow("x")]
    [DataRow("")]
    public void SetClickHereText_PreservesCharShapeInheritedByTrailingText(string replacement)
    {
        var file = BlankFileMaker.Make();
        var paragraph = AddClickHereParagraph(file, "Z");

        var result = FieldFinder.SetClickHereText(file, FieldName, new List<string> { replacement });

        Assert.AreEqual(SetFieldResult.SetAllText, result);
        Assert.AreEqual(replacement, FieldFinder.GetClickHereText(file, FieldName) ?? string.Empty);
        Assert.AreEqual("A" + replacement + "Z", paragraph.GetNormalString().TrimEnd('\r'));
        AssertCharShapes(paragraph, (0, 0), (FieldContentStart + replacement.Length, 1));
    }

    [TestMethod]
    [DataRow("x")]
    [DataRow("길게\U000F0854")]
    public void SetClickHereText_MovesFollowingCharShapeByUtf16Length(string replacement)
    {
        var file = BlankFileMaker.Make();
        var paragraph = AddClickHereParagraph(file, "ZY");
        var shapes = paragraph.CharShape!;
        shapes.AddParaCharShape(FieldContentEnd, 2);
        shapes.AddParaCharShape(SecondTrailingCharPosition, 3);

        var result = FieldFinder.SetClickHereText(file, FieldName, new List<string> { replacement });

        Assert.AreEqual(SetFieldResult.SetAllText, result);
        Assert.AreEqual(replacement, FieldFinder.GetClickHereText(file, FieldName));
        int delta = replacement.Length - OriginalFieldText.Length;
        AssertCharShapes(paragraph, (0, 0), (FieldContentEnd + delta, 2), (SecondTrailingCharPosition + delta, 3));
    }

    [TestMethod]
    public void SetClickHereText_PreservesInheritedAndLaterCharShapesAfterRoundTrip()
    {
        const string replacement = "길게\U000F0854";
        var file = BlankFileMaker.Make();
        var paragraph = AddClickHereParagraph(file, "ZY");
        var shapes = paragraph.CharShape!;
        shapes.AddParaCharShape(FieldContentEnd - 1, 2);
        shapes.AddParaCharShape(SecondTrailingCharPosition, 3);

        var result = FieldFinder.SetClickHereText(file, FieldName, new List<string> { replacement });
        Assert.AreEqual(SetFieldResult.SetAllText, result);

        using var stream = new MemoryStream();
        HWPWriter.ToStream(file, stream);
        stream.Position = 0;
        var reopened = HWPReader.FromStream(stream);
        var reopenedParagraph = reopened.BodyText.SectionList[0].GetParagraph(1);

        Assert.AreEqual(replacement, FieldFinder.GetClickHereText(reopened, FieldName));
        Assert.AreEqual("A" + replacement + "ZY", reopenedParagraph.GetNormalString().TrimEnd('\r'));
        int delta = replacement.Length - OriginalFieldText.Length;
        AssertCharShapes(reopenedParagraph, (0, 0), (FieldContentEnd + delta, 2), (SecondTrailingCharPosition + delta, 3));
    }

    private static Paragraph AddClickHereParagraph(HWPFile file, string trailingText)
    {
        var paragraph = file.BodyText.SectionList[0].AddNewParagraph();
        paragraph.CreateText();
        paragraph.CreateCharShape();
        var text = paragraph.Text!;
        var shapes = paragraph.CharShape!;
        var field = (ControlField)paragraph.AddNewControl(ControlType.FIELD_CLICKHERE)!;
        field.SetName(FieldName);

        text.AddNewNormalChar().Code = 'A';
        byte[] fieldControlData = [(byte)'k', (byte)'l', (byte)'c', (byte)'%', 0, 0, 0, 0, 0, 0, 0, 0];
        var fieldStart = text.AddNewExtendControlChar();
        fieldStart.Code = 3;
        fieldStart.SetAddition(fieldControlData);
        text.AddString(OriginalFieldText);
        var fieldEnd = text.AddNewInlineControlChar();
        fieldEnd.Code = 4;
        fieldEnd.SetAddition(fieldControlData);
        text.AddString(trailingText);

        shapes.AddParaCharShape(0, 0);
        shapes.AddParaCharShape(FieldContentStart + 1, 1);
        return paragraph;
    }

    private static void AssertCharShapes(Paragraph paragraph, params (long Position, long ShapeId)[] expected)
    {
        var actual = paragraph.CharShape!.PositionShapeIdPairList.Select(pair => (pair.Position, pair.ShapeId)).ToArray();
        CollectionAssert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void SetClickHereFieldText_ShouldSucceed()
    {
        // Arrange
        var filePath = TestHelper.GetBasicSamplePath("필드-누름틀.hwp");
        var hwpFile = HWPReader.FromFile(filePath);

        Assert.IsNotNull(hwpFile);

        // Act
        {
            var textList = new List<string> { "필드1 값1" };
            var sfr = FieldFinder.SetClickHereText(hwpFile, "필드1", textList);
            Console.WriteLine($"필드1 설정결과 = {sfr}");
        }
        {
            var textList = new List<string> { "필드2 값1" };
            var sfr = FieldFinder.SetClickHereText(hwpFile, "필드2", textList);
            Console.WriteLine($"필드2 설정결과 = {sfr}");
        }

        var writePath = TestHelper.GetBasicSamplePath("result-setting-필드-누름틀.hwp");
        HWPWriter.ToFile(hwpFile, writePath);

        // Assert
        Assert.IsTrue(File.Exists(writePath), "누름틀 필드 텍스트 설정 성공");
    }
}
