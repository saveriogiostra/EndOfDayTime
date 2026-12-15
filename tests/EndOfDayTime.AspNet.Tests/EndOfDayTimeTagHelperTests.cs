using System.Collections.Generic;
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
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.AspNetCore.Routing;
using Xunit;
using EndOfDayTime.AspNet;
using EodtCore = EndOfDayTime.Core;

namespace EndOfDayTime.AspNet.Tests
{
    public class EndOfDayTimeTagHelperTests
    {
        private TagHelperOutput CreateOutput()
        {
            return new TagHelperOutput(
                "eodt-input",
                new TagHelperAttributeList(),
                (_, __) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));
        }

        private TagHelperContext CreateContext()
        {
            return new TagHelperContext(
                "eodt-input",
                new TagHelperAttributeList(),
                new Dictionary<object, object>(),
                "test-id");
        }

        // ── Rendering ────────────────────────────────────────────────────

        [Fact]
        public void Process_RendersInputElement()
        {
            var helper = new EndOfDayTimeInputTagHelper();
            var output = CreateOutput();
            helper.Process(CreateContext(), output);
            Assert.Equal("input", output.TagName);
        }

        [Fact]
        public void Process_SetsDataAttribute()
        {
            var helper = new EndOfDayTimeInputTagHelper();
            var output = CreateOutput();
            helper.Process(CreateContext(), output);
            Assert.True(output.Attributes.ContainsName("data-eodt-input"));
        }

        [Fact]
        public void Process_SetsMaxLength5()
        {
            var helper = new EndOfDayTimeInputTagHelper();
            var output = CreateOutput();
            helper.Process(CreateContext(), output);
            Assert.Equal("5", output.Attributes["maxlength"].Value.ToString());
        }

        [Fact]
        public void Process_SetsPlaceholder()
        {
            var helper = new EndOfDayTimeInputTagHelper();
            var output = CreateOutput();
            helper.Process(CreateContext(), output);
            Assert.Equal("HH:mm", output.Attributes["placeholder"].Value.ToString());
        }

        [Fact]
        public void Process_CustomPlaceholder()
        {
            var helper = new EndOfDayTimeInputTagHelper()
            {
                Placeholder = "Enter time"
            };
            var output = CreateOutput();
            helper.Process(CreateContext(), output);
            Assert.Equal("Enter time", output.Attributes["placeholder"].Value.ToString());
        }

        [Fact]
        public void Process_SetsTypeText()
        {
            var helper = new EndOfDayTimeInputTagHelper();
            var output = CreateOutput();
            helper.Process(CreateContext(), output);
            Assert.Equal("text", output.Attributes["type"].Value.ToString());
        }

        [Fact]
        public void Process_SelfClosingTag()
        {
            var helper = new EndOfDayTimeInputTagHelper();
            var output = CreateOutput();
            helper.Process(CreateContext(), output);
            Assert.Equal(TagMode.SelfClosing, output.TagMode);
        }

        [Fact]
        public void Process_WithCssClass_SetsClass()
        {
            var helper = new EndOfDayTimeInputTagHelper()
            {
                Class = "my-input"
            };
            var output = CreateOutput();
            helper.Process(CreateContext(), output);
            Assert.Equal("my-input", output.Attributes["class"].Value.ToString());
        }

        private static ModelExpression CreateExpression<T>(string name, T value)
        {
            var provider = new EmptyModelMetadataProvider();
            var explorer = new ModelExplorer(provider, provider.GetMetadataForType(typeof(T)), value);
            return new ModelExpression(name, explorer);
        }

        [Fact]
        public void Process_ForMidnight_SetsValue()
        {
            var helper = new EndOfDayTimeInputTagHelper()
            {
                For = CreateExpression("Start", new EodtCore.EndOfDayTime(0, 0))
            };
            var output = CreateOutput();
            helper.Process(CreateContext(), output);
            Assert.Equal("00:00", output.Attributes["value"].Value.ToString());
        }

        [Fact]
        public void Process_ForNull_NoValueAttribute()
        {
            var helper = new EndOfDayTimeInputTagHelper()
            {
                For = CreateExpression<EodtCore.EndOfDayTime?>("Start", null)
            };
            var output = CreateOutput();
            helper.Process(CreateContext(), output);
            Assert.False(output.Attributes.ContainsName("value"));
        }

        private static ViewContext CreateViewContext(string htmlFieldPrefix)
        {
            var viewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary());
            viewData.TemplateInfo.HtmlFieldPrefix = htmlFieldPrefix;
            return new ViewContext { ViewData = viewData };
        }

        [Fact]
        public void Process_ForInsideEditorTemplate_IncludesFieldPrefix()
        {
            var helper = new EndOfDayTimeInputTagHelper()
            {
                For = CreateExpression("Start", new EodtCore.EndOfDayTime(9, 0)),
                ViewContext = CreateViewContext("Shift")
            };
            var output = CreateOutput();
            helper.Process(CreateContext(), output);
            Assert.Equal("Shift.Start", output.Attributes["name"].Value.ToString());
            Assert.Equal("Shift_Start", output.Attributes["id"].Value.ToString());
        }

        [Fact]
        public void Process_ForCollectionItem_SanitizesIdLikeAspNet()
        {
            var helper = new EndOfDayTimeInputTagHelper()
            {
                For = CreateExpression("Shifts[0].Start", new EodtCore.EndOfDayTime(9, 0)),
                ViewContext = CreateViewContext(string.Empty)
            };
            var output = CreateOutput();
            helper.Process(CreateContext(), output);
            Assert.Equal("Shifts[0].Start", output.Attributes["name"].Value.ToString());
            Assert.Equal("Shifts_0__Start", output.Attributes["id"].Value.ToString());
        }

        // ── Posted value after a failed POST ─────────────────────────────

        private static EndOfDayTimeInputTagHelper CreatePostedHelper(
            string prefix, string name, EodtCore.EndOfDayTime? model, string modelStateKey, string attempted)
        {
            var viewContext = CreateViewContext(prefix);
            viewContext.ViewData.ModelState.SetModelValue(modelStateKey, attempted, attempted);
            viewContext.ViewData.ModelState.AddModelError(modelStateKey, "Invalid time.");
            return new EndOfDayTimeInputTagHelper
            {
                For = CreateExpression(name, model),
                ViewContext = viewContext
            };
        }

        [Fact]
        public void Process_AfterFailedPost_ShowsPostedText()
        {
            var helper = CreatePostedHelper("", "End", new EodtCore.EndOfDayTime(9, 0), "End", "25:00");
            var output = CreateOutput();
            helper.Process(CreateContext(), output);
            Assert.Equal("25:00", output.Attributes["value"].Value.ToString());
        }

        [Fact]
        public void Process_AfterFailedPost_EmptyPostedText_RendersEmpty()
        {
            var helper = CreatePostedHelper("", "End", new EodtCore.EndOfDayTime(9, 0), "End", "");
            var output = CreateOutput();
            helper.Process(CreateContext(), output);
            Assert.False(output.Attributes.ContainsName("value"));
        }

        [Fact]
        public void Process_AfterFailedPost_InsideEditorTemplate_ReadsFullName()
        {
            var helper = CreatePostedHelper("Shift", "End", null, "Shift.End", "12:");
            var output = CreateOutput();
            helper.Process(CreateContext(), output);
            Assert.Equal("12:", output.Attributes["value"].Value.ToString());
        }

        [Fact]
        public void Process_OtherFieldPosted_ShowsModelValue()
        {
            var helper = CreatePostedHelper("", "End", new EodtCore.EndOfDayTime(17, 0), "Start", "25:00");
            var output = CreateOutput();
            helper.Process(CreateContext(), output);
            Assert.Equal("17:00", output.Attributes["value"].Value.ToString());
        }

        [Fact]
        public void Process_WithoutCssClass_NoClassAttribute()
        {
            var helper = new EndOfDayTimeInputTagHelper();
            var output = CreateOutput();
            helper.Process(CreateContext(), output);
            Assert.False(output.Attributes.ContainsName("class"));
        }
    }
}