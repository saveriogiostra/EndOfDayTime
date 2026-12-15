using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using EndOfDayTime.AspNet;
using EodtCore = EndOfDayTime.Core;

namespace EndOfDayTime.AspNet.Tests
{
    public class ShiftFormModel
    {
        public EodtCore.EndOfDayTime Start { get; set; }
        public EodtCore.EndOfDayTime? End { get; set; }
    }

    /// <summary>
    /// Renders <see cref="EndOfDayTimeHtmlHelperExtensions.EndOfDayTimeInputFor"/> through a
    /// real <see cref="IHtmlHelper{TModel}"/> from the MVC service container.
    /// </summary>
    public class EndOfDayTimeInputForTests
    {
        private sealed class NullView : IView
        {
            public string Path => "Test";
            public Task RenderAsync(ViewContext context) => Task.CompletedTask;
        }

        private sealed class NullTempDataProvider : ITempDataProvider
        {
            public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
            public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
        }

        private static IHtmlHelper<ShiftFormModel> CreateHtmlHelper(
            ShiftFormModel model, ModelStateDictionary modelState, string htmlFieldPrefix = "")
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton(new DiagnosticListener("EndOfDayTime.AspNet.Tests"));
            services.AddSingleton<DiagnosticSource>(sp => sp.GetRequiredService<DiagnosticListener>());
            services.AddControllersWithViews();
            var provider = services.BuildServiceProvider();

            var httpContext = new DefaultHttpContext { RequestServices = provider };
            var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor(), modelState);
            var viewData = new ViewDataDictionary<ShiftFormModel>(
                provider.GetRequiredService<IModelMetadataProvider>(), modelState) { Model = model };
            viewData.TemplateInfo.HtmlFieldPrefix = htmlFieldPrefix;
            var viewContext = new ViewContext(
                actionContext, new NullView(), viewData,
                new TempDataDictionary(httpContext, new NullTempDataProvider()),
                TextWriter.Null, new HtmlHelperOptions());

            var html = provider.GetRequiredService<IHtmlHelper<ShiftFormModel>>();
            ((IViewContextAware)html).Contextualize(viewContext);
            return html;
        }

        private static string Render(IHtmlContent content)
        {
            using var writer = new StringWriter();
            content.WriteTo(writer, System.Text.Encodings.Web.HtmlEncoder.Default);
            return writer.ToString();
        }

        [Fact]
        public void RendersModelValue()
        {
            var html = CreateHtmlHelper(new ShiftFormModel { End = EodtCore.EndOfDayTime.EndOfDay }, new ModelStateDictionary());
            var result = Render(html.EndOfDayTimeInputFor(m => m.End));
            Assert.Contains("name=\"End\"", result);
            Assert.Contains("value=\"24:00\"", result);
        }

        [Fact]
        public void AfterFailedPost_ShowsPostedText()
        {
            var modelState = new ModelStateDictionary();
            modelState.SetModelValue("Start", "25:00", "25:00");
            modelState.AddModelError("Start", "Invalid time.");

            var html = CreateHtmlHelper(new ShiftFormModel { Start = new EodtCore.EndOfDayTime(9, 0) }, modelState);
            var result = Render(html.EndOfDayTimeInputFor(m => m.Start));
            Assert.Contains("value=\"25:00\"", result);
        }

        [Fact]
        public void AfterFailedPost_InsideEditorTemplate_ReadsFullName()
        {
            var modelState = new ModelStateDictionary();
            modelState.SetModelValue("Shift.End", "12:", "12:");
            modelState.AddModelError("Shift.End", "Invalid time.");

            var html = CreateHtmlHelper(new ShiftFormModel(), modelState, htmlFieldPrefix: "Shift");
            var result = Render(html.EndOfDayTimeInputFor(m => m.End));
            Assert.Contains("name=\"Shift.End\"", result);
            Assert.Contains("value=\"12:\"", result);
        }
    }
}
