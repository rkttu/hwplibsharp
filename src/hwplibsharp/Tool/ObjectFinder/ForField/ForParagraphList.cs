// =====================================================================
// Java Original: kr/dogfoot/hwplib/tool/objectfinder/forfield/ForParagraphList.java
// Repository: https://github.com/neolord0/hwplib
// =====================================================================

using HwpLib.Object.BodyText;
using HwpLib.Object.BodyText.Control;
using HwpLib.Object.BodyText.Paragraph;
using HwpLib.Object.BodyText.Paragraph.Text;
using HwpLib.Tool.ObjectFinder.ForField.GetText;
using HwpLib.Tool.ObjectFinder.ForField.SetText;
using HwpLib.Tool.ParagraphAdder;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Para = HwpLib.Object.BodyText.Paragraph.Paragraph;

namespace HwpLib.Tool.ObjectFinder.ForField
{
    /// <summary>
    /// 문단 리스트에 대해 필드 객체를 찾거나 텍스트를 가져오거나 설정하는 기능을 포함한 클래스
    /// </summary>
    public class ForParagraphList
    {
        /// <summary>
        /// 찾기 위치 정보
        /// </summary>
        public class FindPosition
        {
            /// <summary>
            /// 필드의 시작 문단 인덱스입니다.
            /// </summary>
            public int StartParaIndex { get; set; }

            /// <summary>
            /// 필드의 시작 문자 인덱스입니다.
            /// </summary>
            public int StartCharIndex { get; set; }

            /// <summary>
            /// 필드의 끝 문단 인덱스입니다.
            /// </summary>
            public int EndParaIndex { get; set; }

            /// <summary>
            /// 필드의 끝 문자 인덱스입니다.
            /// </summary>
            public int EndCharIndex { get; set; }

            /// <summary>
            /// <see cref="FindPosition"/> 클래스의 새 인스턴스를 초기화합니다.
            /// </summary>
            public FindPosition()
            {
                StartParaIndex = -1;
                StartCharIndex = -1;
                EndParaIndex = -1;
                EndCharIndex = -1;
            }

            /// <summary>
            /// 필드의 시작 위치를 찾았는지 여부를 나타냅니다.
            /// </summary>
            public bool FindStartPosition => StartParaIndex != -1 && StartCharIndex != -1;

            /// <summary>
            /// 필드의 끝 위치를 찾았는지 여부를 나타냅니다.
            /// </summary>
            public bool FindEndPosition => EndParaIndex != -1 && EndCharIndex != -1;
        }

        /// <summary>
        /// 문단 리스트에서 필드 객체를 찾아 텍스트를 반환한다.
        /// </summary>
        /// <param name="paraList">문단 리스트</param>
        /// <param name="fieldType">필드 타입</param>
        /// <param name="fieldName">필드 이름</param>
        /// <returns>필드 텍스트</returns>
        public static string? GetFieldText(IParagraphList paraList, ControlType fieldType, string fieldName)
        {
            StringBuilder sb = new StringBuilder();

            if (paraList == null)
                return null;

            FindPosition findPosition = new FindPosition();

            int paraCount = paraList.ParagraphCount;
            for (int paraIndex = 0; paraIndex < paraCount; paraIndex++)
            {
                Para? para = paraList.GetParagraph(paraIndex);
                if (para == null) continue;

                if (!findPosition.FindStartPosition)
                {
                    FindStartPosition(para, fieldType, fieldName, findPosition, paraIndex);
                }

                if (findPosition.FindStartPosition)
                {
                    FindEndPosition(para, findPosition, paraIndex);

                    if (findPosition.FindEndPosition)
                    {
                        AppendText(paraList, sb, findPosition);
                        findPosition = new FindPosition();
                    }
                }

                ForControlGetText.GetFieldText(para.ControlList?.ToList(), fieldType, fieldName, sb);
            }

            return sb.Length > 0 ? sb.ToString() : null;
        }

        /// <summary>
        /// 시작 위치를 찾는다.
        /// </summary>
        private static void FindStartPosition(Paragraph para, ControlType fieldType, string fieldName, FindPosition findPosition, int paraIndex, int minCharIndex = 0)
        {
            foreach (int charIndex in FindFieldStartIndices(para, fieldType, fieldName, minCharIndex))
            {
                findPosition.StartParaIndex = paraIndex;
                findPosition.StartCharIndex = charIndex;
                return;
            }
        }

        private static IEnumerable<int> FindFieldStartIndices(Paragraph para, ControlType fieldType, string fieldName, int minCharIndex = 0)
        {
            ParaText? pt = para.Text;
            var controlList = para.ControlList;
            if (pt == null || controlList == null)
                yield break;

            var charList = pt.CharList;
            int controlIndex = 0;
            for (int charIndex = 0; charIndex < charList.Count && controlIndex < controlList.Count; charIndex++)
            {
                if (charList[charIndex].Type != HWPCharType.ControlExtend)
                    continue;

                Control ctrl = controlList[controlIndex++];
                if (charIndex >= minCharIndex && ctrl.Type == fieldType && IsMatchFieldName(ctrl, fieldName))
                {
                    yield return charIndex;
                }
            }
        }

        /// <summary>
        /// 필드 이름이 일치하는지 확인한다.
        /// </summary>
        private static bool IsMatchFieldName(Control ctrl, string fieldName)
        {
            if (ctrl is ControlField field)
            {
                string? ctrlFieldName = field.GetName();
                return fieldName.Equals(ctrlFieldName, StringComparison.OrdinalIgnoreCase);
            }
            return false;
        }

        /// <summary>
        /// 현재 문단에서 끝 위치를 찾고, 열린 내부 필드의 깊이를 반환한다.
        /// </summary>
        private static int FindEndPosition(Paragraph para, FindPosition findPosition, int paraIndex, int depth = 0)
        {
            ParaText? pt = para.Text;
            if (pt == null)
                return depth;

            var charList = pt.CharList;
            int startCharIndex = (paraIndex == findPosition.StartParaIndex) ? findPosition.StartCharIndex + 1 : 0;

            for (int charIndex = startCharIndex; charIndex < charList.Count; charIndex++)
            {
                var hwpChar = charList[charIndex];
                int code = hwpChar.Code;
                if (code == 0x3) // field start
                {
                    depth++;
                }
                else if (code == 0x4) // field end
                {
                    if (depth == 0)
                    {
                        findPosition.EndParaIndex = paraIndex;
                        findPosition.EndCharIndex = charIndex;
                        break;
                    }
                    depth--;
                }
            }
            return depth;
        }

        private static bool FindFieldEndPosition(IParagraphList paraList, FindPosition findPosition)
        {
            int depth = 0;
            for (int paraIndex = findPosition.StartParaIndex; paraIndex < paraList.ParagraphCount; paraIndex++)
            {
                Para? para = paraList.GetParagraph(paraIndex);
                if (para == null) continue;

                depth = FindEndPosition(para, findPosition, paraIndex, depth);
                if (findPosition.FindEndPosition)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// 필드의 텍스트를 추가한다.
        /// </summary>
        private static void AppendText(IParagraphList paraList, StringBuilder sb, FindPosition findPosition)
        {
            for (int paraIndex = findPosition.StartParaIndex; paraIndex <= findPosition.EndParaIndex; paraIndex++)
            {
                Para para = paraList.GetParagraph(paraIndex);
                ParaText? pt = para.Text;
                if (pt == null)
                    continue;

                var charList = pt.CharList;
                int startIndex = (paraIndex == findPosition.StartParaIndex) ? findPosition.StartCharIndex + 1 : 0;
                int endIndex = (paraIndex == findPosition.EndParaIndex) ? findPosition.EndCharIndex : charList.Count;

                for (int charIndex = startIndex; charIndex < endIndex; charIndex++)
                {
                    var hwpChar = charList[charIndex];
                    if (hwpChar is HWPCharNormal normal)
                    {
                        int code = normal.Code;
                        if (code >= 32) // 일반 문자
                        {
                            sb.Append((char)code);
                        }
                        else if (code == 10) // 줄바꿈
                        {
                            sb.Append('\n');
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 문단 리스트에서 모든 필드 객체를 찾아 텍스트를 반환한다.
        /// </summary>
        /// <param name="paraList">문단 리스트</param>
        /// <param name="fieldType">필드 타입</param>
        /// <param name="fieldName">필드 이름</param>
        /// <param name="results">결과를 저장할 리스트</param>
        public static void GetAllFieldText(IParagraphList paraList, ControlType fieldType, string fieldName, List<string> results)
        {
            if (paraList == null)
                return;

            int paraCount = paraList.ParagraphCount;
            for (int paraIndex = 0; paraIndex < paraCount; paraIndex++)
            {
                Para? para = paraList.GetParagraph(paraIndex);
                if (para == null) continue;

                foreach (int charIndex in FindFieldStartIndices(para, fieldType, fieldName))
                {
                    var findPosition = new FindPosition { StartParaIndex = paraIndex, StartCharIndex = charIndex };
                    if (FindFieldEndPosition(paraList, findPosition))
                    {
                        var sb = new StringBuilder();
                        AppendText(paraList, sb, findPosition);
                        results.Add(sb.ToString());
                    }
                }

                ForControlWithAllField.GetFieldText(para.ControlList?.ToList(), fieldType, fieldName, results);
            }
        }

        /// <summary>
        /// 문단 리스트에서 필드 객체를 찾아 텍스트를 설정한다.
        /// </summary>
        /// <param name="paraList">문단 리스트</param>
        /// <param name="fieldType">필드 타입</param>
        /// <param name="fieldName">필드 이름</param>
        /// <param name="textBuffer">설정할 텍스트 버퍼</param>
        /// <returns>설정 결과</returns>
        public static SetFieldResult SetFieldText(IParagraphList paraList, ControlType fieldType, string fieldName, TextBuffer textBuffer)
        {
            if (paraList == null)
                return SetFieldResult.InProcess;

            for (int paraIndex = 0; paraIndex < paraList.ParagraphCount; paraIndex++)
            {
                Para? para = paraList.GetParagraph(paraIndex);
                if (para == null) continue;

                int nextCharIndex = 0;
                int nextControlIndex = 0;
                while (true)
                {
                    var findPosition = new FindPosition();
                    FindStartPosition(para, fieldType, fieldName, findPosition, paraIndex, nextCharIndex);
                    if (!findPosition.FindStartPosition)
                        break;

                    if (!FindFieldEndPosition(paraList, findPosition))
                    {
                        nextCharIndex = findPosition.StartCharIndex + 1;
                        continue;
                    }

                    string? text = textBuffer.HasNext() ? textBuffer.NextText() : null;
                    if (text == null)
                        return SetFieldResult.NotEnoughText;

                    nextCharIndex = ChangeText(paraList, findPosition, text, out int? mergedControlIndex);
                    if (mergedControlIndex is int boundary)
                    {
                        // 병합 전 시작 문단의 컨트롤을 끝 문단의 필드보다 먼저 처리한다.
                        var startControls = para.ControlList?.Skip(nextControlIndex).Take(boundary - nextControlIndex).ToList();
                        if (ForControlSetText.SetFieldText(startControls, fieldType, fieldName, textBuffer) == SetFieldResult.NotEnoughText)
                            return SetFieldResult.NotEnoughText;

                        nextControlIndex = boundary;
                    }
                }

                var remainingControls = para.ControlList?.Skip(nextControlIndex).ToList();
                SetFieldResult result = ForControlSetText.SetFieldText(remainingControls, fieldType, fieldName, textBuffer);
                if (result == SetFieldResult.NotEnoughText)
                {
                    return SetFieldResult.NotEnoughText;
                }
            }

            return SetFieldResult.InProcess;
        }

        /// <summary>
        /// 텍스트를 변경하고 새 필드 끝 바로 뒤의 문자 인덱스를 반환한다.
        /// </summary>
        /// <param name="paraList">문단 리스트</param>
        /// <param name="findPosition">필드의 시작과 끝 위치</param>
        /// <param name="text">설정할 텍스트</param>
        /// <param name="mergedControlIndex">병합할 때 끝 문단의 컨트롤이 시작하는 인덱스</param>
        private static int ChangeText(IParagraphList paraList, FindPosition findPosition, string text, out int? mergedControlIndex)
        {
            mergedControlIndex = null;
            Para startPara = paraList.GetParagraph(findPosition.StartParaIndex);
            Para endPara = paraList.GetParagraph(findPosition.EndParaIndex);
            // 교체하거나 문단을 병합해도 필드 끝 뒤의 문자 수는 유지된다.
            int trailingCharCount = endPara.Text!.CharList.Count - findPosition.EndCharIndex - 1;
            int contentStart = findPosition.StartCharIndex + 1;

            if (findPosition.StartParaIndex == findPosition.EndParaIndex)
            {
                RemoveControlsInRange(startPara, contentStart, findPosition.EndCharIndex);
                ParaTextSetter.ChangeText(startPara, contentStart, findPosition.EndCharIndex - 1, text);
            }
            else
            {
                ParaTextSetter.DeleteParaTextFrom(startPara, contentStart);
                mergedControlIndex = startPara.ControlList?.Count ?? 0;
                startPara.Text!.AddString(text);
                ParaTextSetter.DeleteParaTextTo(endPara, findPosition.EndCharIndex - 1);
                ParaTextSetter.MergeParagraph(startPara, endPara);

                for (int paraIndex = findPosition.EndParaIndex; paraIndex > findPosition.StartParaIndex; paraIndex--)
                {
                    paraList.DeleteParagraph(paraIndex);
                }
                startPara.DeleteLineSeg();
            }

            return startPara.Text!.CharList.Count - trailingCharCount;
        }

        private static void RemoveControlsInRange(Para para, int startCharIndex, int endCharIndex)
        {
            var controls = para.ControlList;
            if (controls == null) return;

            // 지워지는 확장 제어 문자에 대응하는 컨트롤도 함께 제거한다.
            var chars = para.Text!.CharList;
            int controlIndex = 0;
            for (int charIndex = 0; charIndex < endCharIndex && controlIndex < controls.Count; charIndex++)
            {
                if (chars[charIndex].Type != HWPCharType.ControlExtend)
                    continue;

                if (charIndex < startCharIndex)
                    controlIndex++;
                else
                    para.RemoveControlAt(controlIndex);
            }
        }
    }
}
