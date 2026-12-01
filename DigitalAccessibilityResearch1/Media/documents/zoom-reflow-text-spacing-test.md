# Zoom, reflow and text spacing: test steps

## 1. Resize text to 200% (1.4.4 Resize Text, Level AA)

1. Press **Ctrl** and **+** until the browser zoom is 200%.
2. Check: all text is larger, nothing is cut off or overlaps, and every function still works.

## 2. Reflow at 400% (1.4.10 Reflow, Level AA)

1. Set the browser window to 1280 CSS pixels wide and zoom to **400%** (this equals a 320 CSS pixel wide screen).
2. Check: the page shows in one column and you only scroll **up and down**, not sideways.
3. Exceptions: content that needs two dimensions, such as data tables, maps and diagrams.

## 3. Text spacing (1.4.12 Text Spacing, Level AA)

Apply these settings (for example with a "text spacing" bookmarklet or browser extension) and check that no text is cut off or overlaps:

| Property | Value |
|---|---|
| Line height | at least 1.5 × font size |
| Space after paragraphs | at least 2 × font size |
| Letter spacing | at least 0.12 × font size |
| Word spacing | at least 0.16 × font size |

## 4. Content on hover or focus (1.4.13, Level AA)

Tooltips and pop-ups that appear on hover or focus can be dismissed (for example with Esc), can be hovered over themselves, and stay visible until the user moves away.

## 5. Orientation (1.3.4 Orientation, Level AA)

On a phone or tablet, the page works in both portrait and landscape, unless one orientation is essential.

## Record the result

| Test | Page | Pass / fail | Notes |
|---|---|---|---|
| 200% text | | | |
| 400% reflow | | | |
| Text spacing | | | |
| Hover / focus content | | | |
| Orientation | | | |
