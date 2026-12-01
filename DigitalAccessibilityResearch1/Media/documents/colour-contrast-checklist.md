# Colour and contrast checklist

## Minimum contrast ratios (WCAG 2.2, Level AA)

| What | Minimum ratio | Success criterion |
|---|---|---|
| Normal text | **4.5:1** | 1.4.3 Contrast (Minimum) |
| Large text: at least 18 pt (about 24 px), or 14 pt bold (about 18.66 px bold) | **3:1** | 1.4.3 Contrast (Minimum) |
| Icons, input borders, focus indicators and other parts needed to understand or use a control | **3:1** against adjacent colours | 1.4.11 Non-text Contrast |

Logos and text that is purely decorative or part of an inactive (disabled) control are exempt from 1.4.3.

## Checklist

- [ ] Body text, links and button labels meet 4.5:1.
- [ ] Placeholder text that carries information meets 4.5:1 (better: use a visible label instead).
- [ ] Text over images or gradients is readable at every point (add a solid background if needed).
- [ ] Form field borders and focus outlines meet 3:1.
- [ ] **Colour is not the only way information is shown** (1.4.1 Use of Color, Level A): errors also have text or an icon, links in text are also underlined, charts also use labels or patterns.
- [ ] The page still works in the browser's high-contrast or forced-colours mode.

## How to measure

1. Use a contrast checker (for example the colour picker in the browser developer tools, which shows the ratio).
2. Measure the actual colours in the page, including hover and focus states.
3. Record the two colours and the ratio, for example `#63738a on #ffffff = 4.6:1 (pass for normal text)`.

Automated tools find many contrast problems, but not text over images; check those by eye.
