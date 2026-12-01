# Keyboard testing checklist

Use this checklist to test one page with the keyboard only. Put the mouse away before you start.

## Keys you need

| Key | What it does |
|---|---|
| Tab | Move focus to the next link, button or form field |
| Shift+Tab | Move focus back |
| Enter | Follow a link, press a button, submit a form |
| Space | Press a button, tick a checkbox |
| Arrow keys | Move inside radio groups, menus, tabs and sliders |
| Esc | Close a dialog or menu |

## Checklist

- [ ] **Everything works by keyboard** (WCAG 2.1.1 Keyboard, Level A). Every link, button, field and custom control can be reached and used.
- [ ] **No keyboard trap** (2.1.2, Level A). Focus never gets stuck; you can always Tab out, or the page tells you which key to use.
- [ ] **Logical focus order** (2.4.3, Level A). Focus moves in the same order as the content is read.
- [ ] **Focus is always visible** (2.4.7, Level AA). You can see where you are at every step.
- [ ] **Focus is not hidden** (2.4.11, Level AA). Sticky headers, cookie banners or chat buttons do not completely cover the focused element.
- [ ] **Skip link** (2.4.1, Level A). The first Tab shows a "Skip to main content" link that works.
- [ ] **Dialogs** move focus into the dialog when it opens, keep it there while open, and return it to the button that opened it.
- [ ] **No surprises on focus** (3.2.1, Level A). Moving focus never opens a new page or submits a form by itself.
- [ ] **Single-key shortcuts** (2.1.4, Level A) can be turned off or changed, or only work when the component has focus.

## How to record a problem

Write down: the page, the element, the key you pressed, what happened and what you expected.
Example: *Lesson page, "Next question" control, pressed Enter, nothing happened; expected the next question to load. The control is a `div`, not a `button`.*
