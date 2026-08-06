// BlazeUI.Core interop module.
// Loaded lazily via `import("./_content/BlazeUI.Core/blazeui-core.js")` — only in
// interactive render modes, never during prerendering.

// ---------------------------------------------------------------------------
// Focus trap + scroll lock (modal overlays)
// ---------------------------------------------------------------------------

let nextTrapId = 1;
// Stack of active traps: only the topmost trap handles Tab, so stacked dialogs
// don't fight over focus. A single capturing keydown listener serves them all.
const trapStack = [];
let trapListenerInstalled = false;

const FOCUSABLE =
  'a[href], button:not([disabled]), textarea:not([disabled]), ' +
  'input:not([disabled]):not([type="hidden"]), select:not([disabled]), ' +
  '[tabindex]:not([tabindex="-1"])';

function focusables(root) {
  return [...root.querySelectorAll(FOCUSABLE)].filter(
    el => el.offsetWidth > 0 || el.offsetHeight > 0 || el === document.activeElement);
}

function lockScroll() {
  const gap = window.innerWidth - document.documentElement.clientWidth;
  if (gap > 0) {
    document.body.style.paddingInlineEnd = `${gap}px`;
  }
  document.body.style.overflow = 'hidden';
}

function unlockScroll() {
  document.body.style.overflow = '';
  document.body.style.paddingInlineEnd = '';
}

function onTrapKeydown(e) {
  if (e.key !== 'Tab' || trapStack.length === 0) {
    return;
  }

  const { container } = trapStack[trapStack.length - 1];
  if (!document.contains(container)) {
    return;
  }

  const items = focusables(container);
  if (items.length === 0) {
    e.preventDefault();
    container.focus();
    return;
  }

  const first = items[0];
  const last = items[items.length - 1];
  const active = document.activeElement;
  if (e.shiftKey && (active === first || !container.contains(active))) {
    e.preventDefault();
    last.focus();
  } else if (!e.shiftKey && (active === last || !container.contains(active))) {
    e.preventDefault();
    first.focus();
  }
}

export function activateFocusTrap(container) {
  if (!container) {
    return 0;
  }

  const previous = document.activeElement instanceof HTMLElement ? document.activeElement : null;

  if (!trapListenerInstalled) {
    document.addEventListener('keydown', onTrapKeydown, true);
    trapListenerInstalled = true;
  }
  if (trapStack.length === 0) {
    lockScroll();
  }

  const id = nextTrapId++;
  trapStack.push({ id, container, previous });

  const items = focusables(container);
  (items[0] ?? container).focus();
  return id;
}

export function deactivateFocusTrap(id) {
  const index = trapStack.findIndex(t => t.id === id);
  if (index < 0) {
    return;
  }

  const [trap] = trapStack.splice(index, 1);
  const wasTopmost = index === trapStack.length;

  if (trapStack.length === 0) {
    unlockScroll();
    if (trapListenerInstalled) {
      document.removeEventListener('keydown', onTrapKeydown, true);
      trapListenerInstalled = false;
    }
  }

  // Restore focus only when the top trap is released (e.g. the top dialog of a
  // stack closes). Releasing a buried trap must not steal focus from the one
  // still open above it.
  if (wasTopmost && trap.previous && document.contains(trap.previous)) {
    trap.previous.focus();
  }
}

// ---------------------------------------------------------------------------
// Native element helpers
// ---------------------------------------------------------------------------

// `indeterminate` is an IDL-only property on <input type=checkbox>; it cannot
// be expressed as an HTML attribute, so Blazor components set it through here.
export function setIndeterminate(element, value) {
  if (element) {
    element.indeterminate = value === true;
  }
}

// ---------------------------------------------------------------------------
// Slider pointer positioning
// ---------------------------------------------------------------------------

// Maps a pointer position to a 0..1 fraction along a slider track. Blazor's
// pointer events expose clientX/clientY but not the element rect, so the value
// components hand the track element here to read its bounding box. For vertical
// tracks the bottom edge is 0 and the top edge is 1. The caller snaps and clamps
// the resulting value to the slider's step and range.
//
// RTL: the thumb is positioned with the logical `inset-inline-start`, which the
// browser resolves to the right edge under `direction: rtl`. The pointer math is
// physical (measured from the track's left edge), so for a horizontal RTL track we
// invert the fraction (1 - fraction) to match the logical thumb placement.
// Vertical tracks are unaffected by text direction and stay physical.
export function sliderValueFromPointer(trackEl, clientX, clientY, vertical) {
  if (!trackEl) {
    return 0;
  }

  const rect = trackEl.getBoundingClientRect();
  if (vertical) {
    const height = rect.height || 1;
    return Math.min(1, Math.max(0, (rect.bottom - clientY) / height));
  }

  const width = rect.width || 1;
  const fraction = Math.min(1, Math.max(0, (clientX - rect.left) / width));
  const rtl = getComputedStyle(trackEl).direction === 'rtl';
  return rtl ? 1 - fraction : fraction;
}

// ---------------------------------------------------------------------------
// Trigger ARIA stamping (tooltips, popovers)
// ---------------------------------------------------------------------------

// Components that wrap arbitrary trigger content (Tooltip, Popover) cannot
// inject attributes into that content from Razor, yet screen readers only
// announce aria-describedby / aria-expanded from the focused element itself.
// These helpers stamp the attributes on the first focusable element inside
// the wrapper, falling back to the wrapper when there is none.
function triggerTarget(wrapper) {
  return wrapper.querySelector(FOCUSABLE) ?? wrapper;
}

export function setTriggerDescribedBy(wrapper, describedById) {
  if (!wrapper) {
    return;
  }

  const target = triggerTarget(wrapper);
  if (describedById) {
    target.setAttribute('aria-describedby', describedById);
  } else {
    target.removeAttribute('aria-describedby');
  }
}

export function setPopoverTriggerState(wrapper, expanded, controlsId) {
  if (!wrapper) {
    return;
  }

  const target = triggerTarget(wrapper);
  target.setAttribute('aria-haspopup', 'dialog');
  target.setAttribute('aria-expanded', expanded ? 'true' : 'false');
  if (controlsId) {
    target.setAttribute('aria-controls', controlsId);
  } else {
    target.removeAttribute('aria-controls');
  }
}

// ---------------------------------------------------------------------------
// Theme: OS preference detection + persistence
// ---------------------------------------------------------------------------

const STORAGE_KEY = 'blaze-theme';
let nextWatchId = 1;
// Keyed by numeric handle: .NET object proxies are not reference-stable across
// interop calls, so the caller holds the handle and passes it back to unwatch.
const themeWatchers = new Map();

export function getSystemTheme() {
  return window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
}

export function watchSystemTheme(dotnetRef) {
  const query = window.matchMedia('(prefers-color-scheme: dark)');
  const handler = e => dotnetRef.invokeMethodAsync('OnSystemThemeChangedAsync', e.matches ? 'dark' : 'light');
  query.addEventListener('change', handler);
  const id = nextWatchId++;
  themeWatchers.set(id, { query, handler });
  return id;
}

export function unwatchSystemTheme(id) {
  const watcher = themeWatchers.get(id);
  if (watcher) {
    themeWatchers.delete(id);
    watcher.query.removeEventListener('change', watcher.handler);
  }
}

export function getStoredTheme() {
  try {
    return localStorage.getItem(STORAGE_KEY);
  } catch {
    return null;
  }
}

export function setStoredTheme(value) {
  try {
    if (value) {
      localStorage.setItem(STORAGE_KEY, value);
    } else {
      localStorage.removeItem(STORAGE_KEY);
    }
  } catch {
    // Storage may be unavailable (privacy mode); theming still works in-memory.
  }
}

// ---------------------------------------------------------------------------
// Anchored positioning (tooltips, popovers, menus)
// ---------------------------------------------------------------------------

const VIEWPORT_PADDING = 8;
const OPPOSITE_SIDE = { top: 'bottom', bottom: 'top', left: 'right', right: 'left' };

// Positions `floating` (position:fixed, already rendered) next to `anchor`.
// Flips to the opposite side when the preferred side would overflow the
// viewport and the opposite side has more room; shifts along the alignment
// axis to stay inside the viewport. Returns the side actually used, which is
// also stamped on the element as `data-actual-side` for arrow/animation CSS.
export function positionFloating(anchor, floating, side, align, offset) {
  if (!anchor || !floating) {
    return side;
  }

  const a = anchor.getBoundingClientRect();
  const f = floating.getBoundingClientRect();
  const viewWidth = document.documentElement.clientWidth || window.innerWidth;
  const viewHeight = document.documentElement.clientHeight || window.innerHeight;

  // Free room between the anchor and each viewport edge.
  const room = {
    top: a.top,
    bottom: viewHeight - a.bottom,
    left: a.left,
    right: viewWidth - a.right,
  };

  let actualSide = side;
  const needed = (side === 'top' || side === 'bottom' ? f.height : f.width) + offset;
  const opposite = OPPOSITE_SIDE[side] ?? side;
  if (room[side] < needed && room[opposite] > room[side]) {
    actualSide = opposite;
  }

  let left = 0;
  let top = 0;
  if (actualSide === 'top' || actualSide === 'bottom') {
    top = actualSide === 'top' ? a.top - f.height - offset : a.bottom + offset;
    left = align === 'start' ? a.left
      : align === 'end' ? a.right - f.width
      : a.left + (a.width - f.width) / 2;
    left = Math.max(VIEWPORT_PADDING, Math.min(left, viewWidth - f.width - VIEWPORT_PADDING));
  } else {
    left = actualSide === 'left' ? a.left - f.width - offset : a.right + offset;
    top = align === 'start' ? a.top
      : align === 'end' ? a.bottom - f.height
      : a.top + (a.height - f.height) / 2;
    top = Math.max(VIEWPORT_PADDING, Math.min(top, viewHeight - f.height - VIEWPORT_PADDING));
  }

  floating.style.left = `${Math.round(left)}px`;
  floating.style.top = `${Math.round(top)}px`;
  floating.setAttribute('data-actual-side', actualSide);
  // Floating elements start visibility:hidden so they never flash at (0,0).
  floating.style.visibility = 'visible';
  return actualSide;
}

let nextPositionId = 1;
// Keyed by numeric handle, mirroring the trap stack pattern: the caller holds
// the handle and passes it back to stop the auto-updater.
const positionWatchers = new Map();

export function autoUpdatePosition(anchor, floating, side, align, offset) {
  if (!anchor || !floating) {
    return 0;
  }

  const update = () => positionFloating(anchor, floating, side, align, offset);
  update();
  // Capture-phase scroll catches scrolling in any ancestor container, not just
  // the window; resize re-measures both rects.
  window.addEventListener('scroll', update, true);
  window.addEventListener('resize', update);

  const id = nextPositionId++;
  positionWatchers.set(id, update);
  return id;
}

export function stopAutoUpdate(id) {
  const update = positionWatchers.get(id);
  if (update) {
    positionWatchers.delete(id);
    window.removeEventListener('scroll', update, true);
    window.removeEventListener('resize', update);
  }
}

// ---------------------------------------------------------------------------
// Global hotkeys (e.g. Ctrl/Cmd+K to open a command palette)
// ---------------------------------------------------------------------------

let nextHotkeyId = 1;
// Keyed by numeric handle, not by the .NET reference: object proxies are not
// reference-stable across interop calls, so the caller holds the handle and
// passes it back to unregister (mirrors the theme-watcher map).
const hotkeys = new Map();

// Registers a document-level keydown listener that invokes `OnHotKeyAsync` on
// `dotnetRef` when `key` is pressed (case-insensitive). When `ctrlOrMeta` is
// true it additionally requires Ctrl (Windows/Linux) or Meta (macOS Cmd), and
// the default action is suppressed so the browser's own shortcut does not fire.
export function registerHotkey(dotnetRef, key, ctrlOrMeta) {
  if (!dotnetRef || !key) {
    return 0;
  }

  const wanted = key.toLowerCase();
  const handler = e => {
    if (ctrlOrMeta && !(e.ctrlKey || e.metaKey)) {
      return;
    }
    if ((e.key || '').toLowerCase() !== wanted) {
      return;
    }
    e.preventDefault();
    dotnetRef.invokeMethodAsync('OnHotKeyAsync');
  };
  document.addEventListener('keydown', handler);

  const id = nextHotkeyId++;
  hotkeys.set(id, handler);
  return id;
}

export function unregisterHotkey(id) {
  const handler = hotkeys.get(id);
  if (handler) {
    hotkeys.delete(id);
    document.removeEventListener('keydown', handler);
  }
}

// Scrolls the element with the given id (the active listbox option in a command
// palette) just into view within its scroll container, keeping keyboard-driven
// active-option movement visible. No-op when the id is missing.
export function scrollOptionIntoView(optionId) {
  if (!optionId) {
    return;
  }

  const el = document.getElementById(optionId);
  if (el && typeof el.scrollIntoView === 'function') {
    el.scrollIntoView({ block: 'nearest', inline: 'nearest' });
  }
}

// ---------------------------------------------------------------------------
// Outside-click detection (light dismiss for popovers/menus)
// ---------------------------------------------------------------------------

let nextOutsideId = 1;
const outsideWatchers = new Map();

// Calls back into .NET when a pointerdown lands outside every element in
// `elements`. Capture phase so the notification fires even when the target
// stops propagation. The caller owns (and disposes) `dotnetRef`.
export function onOutsideClick(elements, dotnetRef) {
  const targets = (elements ?? []).filter(el => el);
  const handler = e => {
    if (!targets.some(el => el.contains(e.target))) {
      dotnetRef.invokeMethodAsync('OnOutsidePointerDownAsync');
    }
  };
  document.addEventListener('pointerdown', handler, true);

  const id = nextOutsideId++;
  outsideWatchers.set(id, handler);
  return id;
}

export function offOutsideClick(id) {
  const handler = outsideWatchers.get(id);
  if (handler) {
    outsideWatchers.delete(id);
    document.removeEventListener('pointerdown', handler, true);
  }
}

// ---------------------------------------------------------------------------
// DataGrid: cell focus + column resize helpers
// ---------------------------------------------------------------------------

// Moves DOM focus to the roving-tabindex active cell and scrolls it into view
// (respecting scroll-margin) without disturbing focus. Cells are addressed by
// their data-blaze-row / data-blaze-col coordinates within the grid table.
export function focusGridCell(table, row, col) {
  if (!table) {
    return;
  }

  const cell = table.querySelector(`[data-blaze-row="${row}"][data-blaze-col="${col}"]`);
  if (cell) {
    cell.focus();
    if (typeof cell.scrollIntoView === 'function') {
      cell.scrollIntoView({ block: 'nearest', inline: 'nearest' });
    }
  }
}

// Grid keyboard guard: a single keydown listener on the grid table that
// (1) calls preventDefault for the navigation keys so moving the roving cell does
// not also scroll the viewport (and Space does not page-scroll), while leaving Tab
// untouched so the grid stays a normal tab stop; and (2) stops Enter/Space that
// originate from interactive cell content (a button/link/field) from bubbling to
// Blazor's grid keydown handler, which would otherwise also toggle the row's
// selection. Keys pressed while an interactive control is focused are left to that
// control. Returns a numeric handle for removeGridKeyGuard.
let nextGridGuardId = 1;
const gridGuards = new Map();

const GRID_NAV_KEYS = new Set([
  'ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight',
  'Home', 'End', 'PageUp', 'PageDown', ' ', 'Spacebar',
]);
const GRID_ACTIVATE_KEYS = new Set(['Enter', ' ', 'Spacebar']);
const GRID_INTERACTIVE = 'input, textarea, select, button, a[href], [contenteditable="true"]';

export function installGridKeyGuard(table) {
  if (!table) {
    return 0;
  }

  const handler = e => {
    const interactive = e.target && e.target.closest
      ? e.target.closest(GRID_INTERACTIVE)
      : null;

    if (interactive && interactive !== table) {
      // The event came from a control inside a cell: don't let Enter/Space reach
      // the grid handler (it would double-toggle the row); let the control keep
      // its own default behaviour.
      if (GRID_ACTIVATE_KEYS.has(e.key)) {
        e.stopPropagation();
      }
      return;
    }

    // Focus is on a plain cell: suppress the browser scroll for the nav keys but
    // let the event bubble to Blazor so the roving cell still moves.
    if (GRID_NAV_KEYS.has(e.key)) {
      e.preventDefault();
    }
  };

  table.addEventListener('keydown', handler);
  const id = nextGridGuardId++;
  gridGuards.set(id, { table, handler });
  return id;
}

export function removeGridKeyGuard(id) {
  const guard = gridGuards.get(id);
  if (guard) {
    gridGuards.delete(id);
    guard.table.removeEventListener('keydown', guard.handler);
  }
}

// Begins a column resize drag: captures the pointer on the column's resize
// handle so the drag keeps tracking off the thin handle, and returns the
// header cell's current rendered width so the caller seeds the drag from the
// real measured size. Returns 0 when the column cannot be located.
export function beginColumnResize(table, columnKey, pointerId) {
  if (!table) {
    return 0;
  }

  const header = table.querySelector(`th[data-blaze-colkey="${(window.CSS && CSS.escape ? CSS.escape(columnKey) : columnKey)}"]`);
  if (!header) {
    return 0;
  }

  const handle = header.querySelector('.blaze-grid__resizer');
  if (handle && pointerId != null) {
    try {
      handle.setPointerCapture(pointerId);
    } catch {
      // Pointer may already be released; the drag still works via move events.
    }
  }

  return header.getBoundingClientRect().width;
}
