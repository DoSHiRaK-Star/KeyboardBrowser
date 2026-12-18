namespace KeyboardBrowser
{
    public static class KeyboardScript
    {
        public const string Script = @"
(() => {
  if (window.__kbNavInstalled) return;
  window.__kbNavInstalled = true;
  window.__kbNavEnabled = true;

  const STEP = 80;
  const ACTIVE_CLASS = '__kb-nav-active-link';
  let currentIndex = -1;
  let currentLink = null;

  const style = document.createElement('style');
  style.textContent = `
    .${ACTIVE_CLASS} {
      outline: 3px solid #ff6b00 !important;
      outline-offset: 2px !important;
      background-color: rgba(255, 196, 0, 0.35) !important;
      border-radius: 3px !important;
      transition: background-color 0.12s ease;
    }
  `;
  (document.head || document.documentElement).appendChild(style);

  function isEditable(el) {
    if (!el) return false;
    const tag = el.tagName ? el.tagName.toLowerCase() : '';
    if (tag === 'input' || tag === 'textarea' || tag === 'select') return true;
    if (el.isContentEditable) return true;
    return Boolean(el.closest && el.closest('[contenteditable=""true""], [contenteditable=""""]'));
  }

  function getLinks() {
    return Array.from(document.querySelectorAll('a[href]')).filter(a => {
      const rect = a.getBoundingClientRect();
      const cs = window.getComputedStyle(a);
      return rect.width > 0 && rect.height > 0 &&
             cs.visibility !== 'hidden' && cs.display !== 'none';
    });
  }

  function clearSelection() {
    if (currentLink) {
      currentLink.classList.remove(ACTIVE_CLASS);
      currentLink = null;
    }
    currentIndex = -1;
  }

  function selectLink(delta) {
    const links = getLinks();
    if (links.length === 0) {
      clearSelection();
      return;
    }

    if (currentLink) {
      currentIndex = links.indexOf(currentLink);
      currentLink.classList.remove(ACTIVE_CLASS);
    }

    if (currentIndex === -1) {
      currentIndex = delta > 0 ? 0 : links.length - 1;
    } else {
      currentIndex = (currentIndex + delta + links.length) % links.length;
    }

    currentLink = links[currentIndex];
    currentLink.classList.add(ACTIVE_CLASS);
    currentLink.scrollIntoView({ behavior: 'smooth', block: 'nearest', inline: 'nearest' });
  }

  window.__setKbNavEnabled = function (enabled) {
    window.__kbNavEnabled = Boolean(enabled);
    if (!window.__kbNavEnabled) {
      clearSelection();
    }
  };

  window.addEventListener('keydown', function (e) {
    if (!window.__kbNavEnabled) return;
    if (e.ctrlKey || e.altKey || e.metaKey) return;
    if (isEditable(document.activeElement) || isEditable(e.target)) return;

    const code = e.code;

    if (code === 'KeyW') {
      e.preventDefault();
      e.stopPropagation();
      window.scrollBy({ top: -STEP, left: 0, behavior: 'smooth' });
    } else if (code === 'KeyS') {
      e.preventDefault();
      e.stopPropagation();
      window.scrollBy({ top: STEP, left: 0, behavior: 'smooth' });
    } else if (code === 'KeyA') {
      e.preventDefault();
      e.stopPropagation();
      window.scrollBy({ top: 0, left: -STEP, behavior: 'smooth' });
    } else if (code === 'KeyD') {
      e.preventDefault();
      e.stopPropagation();
      window.scrollBy({ top: 0, left: STEP, behavior: 'smooth' });
    } else if (code === 'Space') {
      e.preventDefault();
      e.stopPropagation();
      window.scrollBy({ top: window.innerHeight, left: 0, behavior: 'smooth' });
    } else if (code === 'KeyE') {
      e.preventDefault();
      e.stopPropagation();
      selectLink(1);
    } else if (code === 'KeyQ') {
      e.preventDefault();
      e.stopPropagation();
      selectLink(-1);
    } else if (code === 'Enter' && currentLink) {
      e.preventDefault();
      e.stopPropagation();
      const href = currentLink.href;
      clearSelection();
      if (href) {
        window.location.assign(href);
      }
    } else if (code === 'Escape' && currentLink) {
      e.preventDefault();
      e.stopPropagation();
      clearSelection();
    }
  }, true);
})();
";
    }
}
