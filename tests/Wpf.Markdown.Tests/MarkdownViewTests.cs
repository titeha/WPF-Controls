using System.Windows;
using System.Windows.Controls;
using TiSoft.Wpf.Controls;
using Xunit;

namespace Wpf.Markdown.Tests;

/// <summary>
/// Интеграционные тесты контрола MarkdownView: привязка свойства Markdown, перерисовка,
/// применение шаблона и fallback-контейнер. Работают headless (STA).
/// </summary>
public class MarkdownViewTests
{
    [Fact]
    public void Empty_Markdown_Uses_Fallback_Container()
    {
        Sta.Run(() =>
        {
            var view = new MarkdownView();
            Assert.NotNull(view.RenderTarget);
            Assert.Empty(view.RenderTarget.Children);
        });
    }

    [Fact]
    public void Setting_Markdown_Populates_Content()
    {
        Sta.Run(() =>
        {
            var view = new MarkdownView { Markdown = "# Привет" };
            Assert.Single(view.RenderTarget.Children);
        });
    }

    [Fact]
    public void Reassigning_Markdown_Replaces_Old_Content()
    {
        Sta.Run(() =>
        {
            var view = new MarkdownView();
            view.Markdown = "# Первый";
            var firstCount = view.RenderTarget.Children.Count;
            Assert.NotEqual(0, firstCount);

            view.Markdown = "# Второй\n\nАбзац.";
            Assert.Equal(2, view.RenderTarget.Children.Count);
            Assert.NotEqual(firstCount, view.RenderTarget.Children.Count);
        });
    }

    [Fact]
    public void Reassigning_Markdown_Updates_Content()
    {
        Sta.Run(() =>
        {
            var view = new MarkdownView();
            view.Markdown = "Один";
            Assert.Single(view.RenderTarget.Children);

            view.Markdown = "Два\n\nТри";
            Assert.Equal(2, view.RenderTarget.Children.Count);
        });
    }

    [Fact]
    public void Render_Target_Is_NonNull_After_Set()
    {
        Sta.Run(() =>
        {
            var view = new MarkdownView();
            view.Markdown = "Текст";
            Assert.NotNull(view.RenderTarget);
            Assert.NotEmpty(view.RenderTarget.Children);
        });
    }
}
