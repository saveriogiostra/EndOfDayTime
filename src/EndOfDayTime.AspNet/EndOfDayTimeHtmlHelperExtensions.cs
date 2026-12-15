using System;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using EodtCore = EndOfDayTime.Core;

namespace EndOfDayTime.AspNet
{
    /// <summary>
    /// HtmlHelper extensions for EndOfDayTime input fields.
    /// </summary>
    public static class EndOfDayTimeHtmlHelperExtensions
    {
        /// <summary>
        /// Renders an EndOfDayTime input field for the specified model expression.
        /// The property may be an EndOfDayTime or a nullable EndOfDayTime; null renders an empty field.
        /// After a failed POST the posted text is shown, so the user can correct it.
        /// </summary>
        public static IHtmlContent EndOfDayTimeInputFor<TModel, TResult>(
            this IHtmlHelper<TModel> html,
            Expression<Func<TModel, TResult>> expression,
            string? cssClass = null)
        {
            var name  = html.NameFor(expression);
            var model = EodtCore.EndOfDayTime.TryParse(html.ValueFor(expression), out var parsed)
                ? parsed
                : (EodtCore.EndOfDayTime?)null;
            return BuildInput(name, GetDisplayText(html.ViewData.ModelState, name, model), cssClass);
        }

        /// <summary>
        /// Renders an EndOfDayTime input field by name. A null value renders an empty field.
        /// </summary>
        public static IHtmlContent EndOfDayTimeInput(
            this IHtmlHelper html,
            string name,
            EodtCore.EndOfDayTime? value = null,
            string? cssClass = null)
        {
            return BuildEndOfDayTimeInput(name, value, cssClass);
        }

        /// <summary>
        /// Builds the TagBuilder for an EndOfDayTime input.
        /// </summary>
        internal static IHtmlContent BuildEndOfDayTimeInput(
            string name,
            EodtCore.EndOfDayTime? value = null,
            string? cssClass = null)
            => BuildInput(name, value?.ToString(), cssClass);

        /// <summary>
        /// The text to show in the input: the posted text when the field is in ModelState,
        /// so an invalid entry comes back with its error as in ASP.NET's own inputs;
        /// otherwise the model value.
        /// </summary>
        internal static string? GetDisplayText(ModelStateDictionary? modelState, string fullName, object? model)
        {
            if (modelState != null &&
                modelState.TryGetValue(fullName, out var entry) &&
                entry?.AttemptedValue != null)
                return entry.AttemptedValue;
            return model is EodtCore.EndOfDayTime t ? t.ToString() : null;
        }

        private static IHtmlContent BuildInput(string name, string? text, string? cssClass)
        {
            var input = new TagBuilder("input");
            input.Attributes["type"]            = "text";
            input.Attributes["id"]              = TagBuilder.CreateSanitizedId(name, "_");
            input.Attributes["name"]            = name;
            input.Attributes["maxlength"]       = "5";
            input.Attributes["placeholder"]     = "HH:mm";
            input.Attributes["data-eodt-input"] = "true";
            input.Attributes["autocomplete"]    = "off";
            input.Attributes["style"]           = "width:70px; text-align:center; font-family:Consolas;";

            if (!string.IsNullOrEmpty(text))
                input.Attributes["value"] = text;

            if (!string.IsNullOrEmpty(cssClass))
                input.Attributes["class"] = cssClass;

            input.TagRenderMode = TagRenderMode.SelfClosing;
            return input;
        }
    }
}