using AutoClickSelector.Models;
using Microsoft.Playwright;

namespace AutoClickSelector.Core;

public sealed partial class BrowserController
{
    /// <summary>
    /// Tạo các Selector ứng viên cho phần tử đang khớp Selector hiện tại, kèm số phần tử mỗi ứng viên khớp.
    /// Chỉ xét trang chính, vì ClickAsync cũng tìm phần tử ở trang chính.
    /// </summary>
    private const string SelectorSuggestionScript = """
        (sel) => {
          const el = document.querySelector(sel);
          if (!el) return [];
          const tag = el.tagName.toLowerCase();
          const quote = (v) => '"' + v.replace(/\\/g, '\\\\').replace(/"/g, '\\"') + '"';
          const out = [];
          const add = (selector, priority) => out.push({ selector, priority, matches: 0 });

          if (el.id && /^[A-Za-z][\w-]{1,60}$/.test(el.id) && !/\d{4,}/.test(el.id)) {
            add('#' + CSS.escape(el.id), 0);
          }
          for (const a of Array.from(el.attributes)) {
            if (a.name.startsWith('data-') && a.value && a.value.length <= 60) {
              add(tag + '[' + a.name + '=' + quote(a.value) + ']', 1);
            }
          }
          for (const name of ['aria-label', 'name', 'title', 'placeholder']) {
            const v = el.getAttribute(name);
            if (v && v.length <= 60) add(tag + '[' + name + '=' + quote(v) + ']', name === 'aria-label' ? 2 : 3);
          }
          const classes = Array.from(el.classList)
            .filter((c) => /^[A-Za-z][\w-]{2,40}$/.test(c) && !/\d{3,}/.test(c) && !/^(css|sc|jsx)-/.test(c))
            .slice(0, 2);
          if (classes.length) add(tag + classes.map((c) => '.' + CSS.escape(c)).join(''), 4);

          for (const c of out) {
            try { c.matches = document.querySelectorAll(c.selector).length; } catch (e) { c.matches = -1; }
          }
          return out;
        }
        """;

    public async Task<List<SelectorCandidate>> GetSelectorSuggestionsAsync(string selector)
    {
        IPage currentPage = RequireSelectedPage();

        if (string.IsNullOrWhiteSpace(selector))
            return [];

        try
        {
            List<SelectorCandidate>? candidates = await currentPage.MainFrame
                .EvaluateAsync<List<SelectorCandidate>?>(SelectorSuggestionScript, selector);
            return candidates ?? [];
        }
        catch (PlaywrightException)
        {
            return [];
        }
    }
}
