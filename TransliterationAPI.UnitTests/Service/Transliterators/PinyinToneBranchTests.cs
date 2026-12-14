using System;

using NuciLog.Core;

using NUnit.Framework;

using TransliterationAPI.Service.Entities;
using TransliterationAPI.Service.Transliterators;

namespace TransliterationAPI.UnitTests.Service.Transliterators
{
    [TestFixture]
    public class PinyinToneBranchTests
    {
        PinyinTransliterator transliterator;

        [SetUp]
        public void SetUp()
        {
            transliterator = new(new NullLogger());
        }

        [TestCase("水", "Shuǐ")]
        [TestCase("女", "Nǚ")]
        [TestCase("旅", "Lǚ")]
        [TestCase("率", "Lǜ")]
        [TestCase("六", "Liù")]
        [TestCase("雪", "Xuě")]
        [TestCase("月", "Yuè")]
        [TestCase("中国", "Zhōngguó")]
        [TestCase("北京", "Běijīng")]
        [TestCase("上海", "Shǎnghǎi")]
        [TestCase("学习", "Xuéxí")]
        [TestCase("谢谢", "Xièxiè")]
        [TestCase("您好", "Nínhǎo")]
        [TestCase("学生", "Xuéshēng")]
        [TestCase("老师", "Lǎoshī")]
        [TestCase("美国", "Měiguó")]
        [TestCase("英国", "Yīngguó")]
        [TestCase("法国", "Fǎguó")]
        [TestCase("日本", "Rìběn")]
        [TestCase("韩国", "Hánguó")]
        [TestCase("时间", "Shíjiān")]
        [TestCase("今天", "Jīntiān")]
        [TestCase("明天", "Míngtiān")]
        [TestCase("昨天", "Zuótiān")]
        [TestCase("朋友", "Péngyŏu")]
        [TestCase("山", "Shān")]
        [TestCase("川", "Chuān")]
        [TestCase("风", "Fēng")]
        [TestCase("雨", "Yǔ")]
        [TestCase("云", "Yún")]
        [TestCase("天", "Tiān")]
        [TestCase("地", "De")]
        [TestCase("人", "Rén")]
        [TestCase("口", "Kŏu")]
        [TestCase("手", "Shŏu")]
        [TestCase("足", "Zú")]
        [TestCase("目", "Mù")]
        [TestCase("耳", "Ěr")]
        [TestCase("心", "Xīn")]
        public void GivenATextInChineseScript_WhenTransliteratingIntoLatin_ThenTheCorrectTextIsReturned(
            string chineseText,
            string expectedTransliteratedText)
            => Assert.That(
                transliterator.Transliterate(chineseText, Language.Chinese),
                Is.EqualTo(expectedTransliteratedText));

        [Test]
        public void GivenASimplifiedChineseLanguage_WhenTransliterating_ThenTheSamePinyinIsReturned()
        {
            Assert.That(
                transliterator.Transliterate("北京", Language.SimplifiedChinese),
                Is.EqualTo("Běijīng"));
        }

        [TestCase("")]
        public void GivenAnEmptyText_WhenTransliterating_ThenAnEmptyStringIsReturned(string text)
            => Assert.That(transliterator.Transliterate(text, Language.Chinese), Is.EqualTo(string.Empty));

        [Test]
        public void GivenALatinText_WhenTransliterating_ThenAnExceptionIsThrown()
        {
            Assert.Throws<NotSupportedException>(() => transliterator.Transliterate("hello", Language.Chinese));
        }
    }
}
