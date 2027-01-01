using Markdown.Core;

using System.Linq;
using System.Reflection;
using System.Text;

using Xunit;

namespace Markdown.Core.Tests
{
  /// <summary>
  /// Тесты ограничения глубины инлайн-разбора в <see cref="MarkdownParser"/>.
  /// Жадный поиск первого валидного закрывающего разделителя на практике держит
  /// реальную глубину рекурсии небольшой, поэтому лимит — защита в глубину
  /// (defense-in-depth) от патологических входов. Он проверяется напрямую
  /// (reflection по приватному ParseInlines), плюс smoke-тест на патологическом
  /// входе и тест неизменности нормальной вложенности.
  /// </summary>
  public class MarkdownParserDepthTests
  {
    /// <summary>
    /// Патологический вход: 5000 открывающих «*a » и 5000 закрывающих «a*».
    /// Разбор должен завершиться без исключения и без переполнения стека.
    /// </summary>
    [Fact]
    public void Deep_Nesting_Attempt_Completes_WithoutException()
    {
      var text = BuildRepeated("*a ", 5000) + BuildRepeated("a*", 5000);

      // Если Parse бросит исключение (в том числе StackOverflowException), тест упадёт.
      var doc = MarkdownParser.Parse(text);

      Assert.NotNull(doc);
    }

    /// <summary>
    /// Нормальная вложенность (жирный → курсив) должна разбираться как раньше:
    /// StrongRun внутри которого EmphasisRun с текстом «важно». Лимит не меняет
    /// поведение на корректных входах.
    /// </summary>
    [Fact]
    public void Normal_Nesting_IsUnchanged()
    {
      var doc = MarkdownParser.Parse("***важно***");

      var paragraph = Assert.IsType<ParagraphBlock>(Assert.Single(doc.Blocks));
      var strong = Assert.IsType<StrongRun>(Assert.Single(paragraph.Inlines));
      var emphasis = Assert.IsType<EmphasisRun>(Assert.Single(strong.Inlines));

      Assert.Equal("важно", Assert.IsType<TextRun>(emphasis.Inlines[0]).Text);
    }

    /// <summary>
    /// Прямая проверка guard'а глубины: ParseInlines с depth в пределах лимита
    /// разбирает акцент как обычно, а с depth &gt; MaxNestingDepth (32) возвращает
    /// литеральный TextRun без разбора разделителей (graceful degradation).
    /// Без guard'а тест падает — это регрессия на отсутствие защиты.
    /// </summary>
    [Fact]
    public void InlineDepthLimit_Degrades_ToLiteral()
    {
      var method = typeof(MarkdownParser).GetMethod(
        "ParseInlines", BindingFlags.NonPublic | BindingFlags.Static);
      Assert.NotNull(method);

      // Словарь определений ссылок: словарь типов-записей приватен, собираем его через reflection.
      var refDefType = typeof(MarkdownParser)
        .GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Public).First(t => t.Name == "ReferenceDefinition");
      var dictType = typeof(Dictionary<,>).MakeGenericType(typeof(string), refDefType);
      var references = (object)Activator.CreateInstance(dictType)!;

      // В пределах лимита (depth 0): обычный акцент.
      var normal = (IReadOnlyList<MarkdownInline>)method!.Invoke(null, new object[] { "*a*", 0, references })!;
      Assert.IsType<EmphasisRun>(Assert.Single(normal));

      // За лимитом (depth 33 > MaxNestingDepth=32): литерал, разделители не разбираются.
      var deep = (IReadOnlyList<MarkdownInline>)method.Invoke(null, new object[] { "*a*", 33, references })!;
      var literal = Assert.IsType<TextRun>(Assert.Single(deep));
      Assert.Equal("*a*", literal.Text);
    }

    private static string BuildRepeated(string fragment, int count)
    {
      var sb = new StringBuilder();
      for (var i = 0; i < count; i++)
        sb.Append(fragment);
      return sb.ToString();
    }
  }
}
