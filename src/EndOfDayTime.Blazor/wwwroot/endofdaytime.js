export function initEndOfDayTimeInput(element, dotNetRef) {
  let digits = "";

  function digitsFrom(text) {
    let result = "";
    for (const c of text) {
      if (/\d/.test(c) && result.length < 4) result += c;
    }
    return result;
  }

  function render() {
    const rendered =
      digits.length >= 2
        ? digits.substring(0, 2) + ":" + digits.substring(2)
        : digits;
    element.value = rendered;
    element.setSelectionRange(rendered.length, rendered.length);
    dotNetRef.invokeMethodAsync("OnDigitsChanged", rendered);
  }

  element.addEventListener("keydown", function (e) {
    // Allow Ctrl+V, Ctrl+C, Ctrl+X, Ctrl+A etc.
    if (e.ctrlKey || e.metaKey) return;

    if (e.key === "Backspace" || e.key === "Delete") {
      e.preventDefault();
      digits = "";
      render();
      return;
    }

    if (e.key === "Enter") {
      e.preventDefault();
      dotNetRef.invokeMethodAsync("OnCommit");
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

  element.addEventListener("blur", function () {
    dotNetRef.invokeMethodAsync("OnBlur");
  });

  // Cut, undo, drag-and-drop and mobile keyboards (key "Unidentified") change the
  // text without a keydown handled above: take the digits from what is there now.
  element.addEventListener("input", function () {
    digits = digitsFrom(element.value);
    render();
  });

  return {
    setValue: function (value) {
      digits = value ? digitsFrom(value) : "";
      render();
    },
  };
}
