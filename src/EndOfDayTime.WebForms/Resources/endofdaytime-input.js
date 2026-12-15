(function () {
  function initEndOfDayTimeInput(element) {
    var digits = "";

    function digitsFrom(text) {
      var result = "";
      for (var i = 0; i < text.length && result.length < 4; i++) {
        if (/\d/.test(text[i])) result += text[i];
      }
      return result;
    }

    function render() {
      var rendered =
        digits.length >= 2
          ? digits.substring(0, 2) + ":" + digits.substring(2)
          : digits;
      element.value = rendered;
      element.setSelectionRange(rendered.length, rendered.length);
    }

    element.addEventListener("keydown", function (e) {
      if (e.ctrlKey || e.metaKey) return;

      if (e.key === "Backspace" || e.key === "Delete") {
        e.preventDefault();
        digits = "";
        render();
        return;
      }

      if (e.key === "Enter") {
        e.preventDefault();
        element.blur();
        return;
      }

      if (e.key.length === 1 && !/\d/.test(e.key)) {
        e.preventDefault();
        return;
      }

      if (e.key.length === 1 && /\d/.test(e.key)) {
        e.preventDefault();
        if (digits.length < 4) {
          digits += e.key;
          render();
        }
      }
    });

    element.addEventListener("paste", function (e) {
      e.preventDefault();
      digits = digitsFrom((e.clipboardData || window.clipboardData).getData("text"));
      render();
    });

    // Cut, undo, drag-and-drop and mobile keyboards (key "Unidentified") change the
    // text without a keydown handled above: take the digits from what is there now.
    element.addEventListener("input", function () {
      digits = digitsFrom(element.value);
      render();
    });

    // Initialize from existing value
    if (element.value) {
      digits = digitsFrom(element.value);
      render();
    }
  }

  function initAll() {
    var elements = document.querySelectorAll("[data-eodt-input]");
    for (var i = 0; i < elements.length; i++) {
      initEndOfDayTimeInput(elements[i]);
    }
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", initAll);
  } else {
    initAll();
  }

  window.EndOfDayTime = window.EndOfDayTime || {};
  window.EndOfDayTime.init = initEndOfDayTimeInput;
  window.EndOfDayTime.initAll = initAll;
})();
