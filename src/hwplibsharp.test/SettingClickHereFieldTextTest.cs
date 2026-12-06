using HwpLib.Object;
using HwpLib.Object.BodyText.Control;
using HwpLib.Reader;
using HwpLib.Tool.ObjectFinder;
using HwpLib.Writer;

namespace HwpLibSharp.Test;

/// <summary>
/// 누름틀 필드 컨트롤의 텍스트를 설정하는 테스트
/// </summary>
[TestClass]
public class SettingClickHereFieldTextTest
{
    [TestMethod]
    [DataRow("x")]
    [DataRow("길게\U000F0854")]
    public void SetClickHereText_MovesFollowingCharShapeByUtf16Length(string replacement)
    {
        const string fieldName = "field";
        const string fieldText = "old";
        var file = new HWPFile();
        var paragraph = file.BodyText.AddNewSection().AddNewParagraph();
        paragraph.CreateText();
        paragraph.CreateCharShape();
        var text = paragraph.Text!;
        var shapes = paragraph.CharShape!;
        var field = (ControlField)paragraph.AddNewControl(ControlType.FIELD_CLICKHERE)!;
        field.SetName(fieldName);

        text.AddNewNormalChar().Code = 'A';
        text.AddNewExtendControlChar().Code = 3;
        int middleOfField = text.GetCharSize() + 1;
        foreach (char codeUnit in fieldText)
        {
            text.AddNewNormalChar().Code = codeUnit;
        }
        text.AddNewInlineControlChar().Code = 4;
        int followingPosition = text.GetCharSize();
        text.AddString("Z");

        shapes.AddParaCharShape(0, 0);
        shapes.AddParaCharShape(middleOfField, 1);
        shapes.AddParaCharShape(followingPosition, 2);

        var result = FieldFinder.SetClickHereText(file, fieldName, new List<string> { replacement });

        Assert.AreEqual(SetFieldResult.SetAllText, result);
        Assert.AreEqual(replacement, FieldFinder.GetClickHereText(file, fieldName));
        var runs = shapes.PositionShapeIdPairList;
        Assert.HasCount(2, runs);
        Assert.AreEqual(0L, runs[0].Position);
        Assert.AreEqual(2L, runs[1].ShapeId);
        Assert.AreEqual((long)followingPosition - fieldText.Length + replacement.Length, runs[1].Position);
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
